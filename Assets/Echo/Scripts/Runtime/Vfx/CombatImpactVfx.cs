using Echo.Audio;
using Echo.Combat;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>Tactile combat impact category for blade-slash cross-flashes and spark fans.</summary>
    public enum ImpactKind
    {
        LightHit,
        HeavyHit,
        Finisher,
        Parry,
        GuardBreak,
    }

    /// <summary>Pure-C# sample of an expanding radial guard-break shockwave ring at normalized progress [0..1].</summary>
    public readonly struct GuardBreakRingSample
    {
        public readonly float Radius;
        public readonly float Width;
        public readonly float Alpha;

        public GuardBreakRingSample(float radius, float width, float alpha)
        {
            Radius = radius;
            Width = width;
            Alpha = alpha;
        }
    }

    /// <summary>Pure-C# styling specification for a blade-slash cross-flash flare and spark fan.</summary>
    public readonly struct ImpactStyle
    {
        public readonly Color CoreColor;
        public readonly Color OuterColor;
        public readonly float FlareScale;
        public readonly float FlareDuration;
        public readonly int SparkCount;
        public readonly float SparkSpeed;

        public ImpactStyle(Color coreColor, Color outerColor, float flareScale, float flareDuration, int sparkCount, float sparkSpeed)
        {
            CoreColor = coreColor;
            OuterColor = outerColor;
            FlareScale = flareScale;
            FlareDuration = flareDuration;
            SparkCount = sparkCount;
            SparkSpeed = sparkSpeed;
        }
    }

    /// <summary>
    /// Pooled *Hyper Light Drifter* / *Hades* combat snap VFX:
    /// 1) Ultra-crisp 0.09 s crossed blade-flash flare + directional spark fan on landed melee hits and parries.
    /// 2) Sleek translucent echo dash-ribbon + 3 fading afterimage diamonds colored per player (gold P1, cyan-teal P2).
    /// Zero per-hit GameObject allocations, zero colliders, zero shadows, clean teardown on destroy.
    /// </summary>
    public sealed class CombatImpactVfx : MonoBehaviour
    {
        public const float DefaultFlareDuration = 0.09f;
        public const int AfterimageCount = 3;
        public const float GuardBreakShockwaveDuration = 0.36f;
        public const float GuardBreakStartRadius = 0.45f;
        public const float GuardBreakEndRadius = 3.25f;

        const int FlarePoolSize = 8;
        const int DashPoolSize = 4;
        const int GuardBreakPoolSize = 4;
        const int GuardBreakRingSegments = 48;
        const int AfterimagePoolSize = DashPoolSize * AfterimageCount;
        const int RibbonMaxPoints = 8;
        const float DashRibbonDuration = 0.24f;
        const float AfterimageLifetime = 0.22f;
        const float AfterimageInterval = 0.055f;

        static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        static readonly Color P1DashGold = new Color(1.00f, 0.78f, 0.28f, 1f);
        static readonly Color P2DashCyan = new Color(0.24f, 0.92f, 0.96f, 1f);
        static readonly Color GuardBreakCore = new Color(1.00f, 0.99f, 0.88f, 1f);
        static readonly Color GuardBreakGold = new Color(1.00f, 0.78f, 0.24f, 1f);
        static readonly Color GuardBreakAmber = new Color(1.00f, 0.56f, 0.14f, 1f);

        static CombatImpactVfx _current;

        sealed class GuardBreakSlot
        {
            public LineRenderer OuterRing;
            public LineRenderer InnerRing;
            public Vector3 Center;
            public Quaternion AirTilt;
            public float Elapsed;
            public float Duration;
            public bool Active;
        }

        sealed class FlareSlot
        {
            public Transform Root;
            public Transform PrimaryArm;
            public Transform SecondaryArm;
            public MeshRenderer PrimaryRenderer;
            public MeshRenderer SecondaryRenderer;
            public ImpactStyle Style;
            public float Elapsed;
            public float Duration;
            public float Roll;
            public bool Active;
        }

        sealed class AfterimageSlot
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Color Color;
            public float Elapsed;
            public float Duration;
            public bool Active;
        }

        sealed class DashSlot
        {
            public Transform Runner;
            public LineRenderer Ribbon;
            public readonly Vector3[] Points = new Vector3[RibbonMaxPoints];
            public Color Color;
            public Vector3 FallbackDirection;
            public Vector3 LastPos;
            public float Elapsed;
            public float NextAfterimageTime;
            public int SpawnedAfterimages;
            public bool Active;
        }

        readonly Gradient _ribbonGradient = new Gradient();
        readonly GradientColorKey[] _ribbonColorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _ribbonAlphaKeys = new GradientAlphaKey[3];
        readonly Gradient _guardBreakGradient = new Gradient();
        readonly GradientColorKey[] _guardBreakColorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _guardBreakAlphaKeys = new GradientAlphaKey[2];

        GameObject _poolRoot;
        FlareSlot[] _flares;
        AfterimageSlot[] _afterimages;
        DashSlot[] _dashes;
        GuardBreakSlot[] _guardBreaks;
        ParticleSystem _sparkParticles;
        ParticleSystem.EmitParams _sparkParams;

        Mesh _flareQuadMesh;
        Mesh _diamondMesh;
        Texture2D _flareTexture;
        Texture2D _sparkTexture;
        Material _flareMaterial;
        Material _sparkMaterial;
        Material _afterimageMaterial;
        Material _ribbonMaterial;
        MaterialPropertyBlock _propertyBlock;
        Camera _mainCamera;

        int _nextFlare;
        int _nextAfterimage;
        int _nextDash;
        int _nextGuardBreak;

        public int GuardBreakTriggerCount { get; private set; }

        public int ActiveGuardBreakCount
        {
            get
            {
                if (_guardBreaks == null)
                {
                    return 0;
                }

                int active = 0;
                for (int i = 0; i < _guardBreaks.Length; i++)
                {
                    if (_guardBreaks[i] != null && _guardBreaks[i].Active)
                    {
                        active++;
                    }
                }

                return active;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
        }

        /// <summary>Ensures a single <see cref="CombatImpactVfx"/> lives on <paramref name="host"/>.</summary>
        public static CombatImpactVfx Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out CombatImpactVfx vfx))
            {
                vfx = host.AddComponent<CombatImpactVfx>();
            }

            _current = vfx;
            return vfx;
        }

        /// <summary>Classifies a landed player melee hit for cross-flash intensity and tint.</summary>
        public static ImpactKind ClassifyHit(in HitInfo hit)
        {
            if (hit.IsFinisher)
            {
                return ImpactKind.Finisher;
            }

            if (hit.IsHeavy)
            {
                return ImpactKind.HeavyHit;
            }

            return ImpactKind.LightHit;
        }

        /// <summary>Returns the flare and spark parameters for <paramref name="kind"/>.</summary>
        public static ImpactStyle StyleFor(ImpactKind kind)
        {
            switch (kind)
            {
                case ImpactKind.GuardBreak:
                    return new ImpactStyle(
                        GuardBreakCore,
                        GuardBreakGold,
                        flareScale: 2.05f,
                        flareDuration: 0.14f,
                        sparkCount: 22,
                        sparkSpeed: 12.8f);
                case ImpactKind.Parry:
                    return new ImpactStyle(
                        new Color(0.92f, 1.00f, 1.00f, 1f),
                        new Color(0.20f, 0.96f, 1.00f, 1f),
                        flareScale: 1.85f,
                        flareDuration: 0.11f,
                        sparkCount: 16,
                        sparkSpeed: 11.5f);
                case ImpactKind.Finisher:
                    return new ImpactStyle(
                        new Color(1.00f, 0.94f, 0.62f, 1f),
                        new Color(1.00f, 0.50f, 0.12f, 1f),
                        flareScale: 1.75f,
                        flareDuration: 0.11f,
                        sparkCount: 14,
                        sparkSpeed: 10.8f);
                case ImpactKind.HeavyHit:
                    return new ImpactStyle(
                        new Color(1.00f, 0.88f, 0.44f, 1f),
                        new Color(1.00f, 0.46f, 0.14f, 1f),
                        flareScale: 1.55f,
                        flareDuration: 0.105f,
                        sparkCount: 12,
                        sparkSpeed: 9.8f);
                default:
                    return new ImpactStyle(
                        new Color(1.00f, 0.97f, 0.86f, 1f),
                        new Color(1.00f, 0.80f, 0.36f, 1f),
                        flareScale: 1.0f,
                        flareDuration: DefaultFlareDuration,
                        sparkCount: 7,
                        sparkSpeed: 7.5f);
            }
        }

        /// <summary>Returns the high-contrast co-op echo dash color (gold for P1, cyan-teal for P2).</summary>
        public static Color DashColorFor(int playerIndex, Color fallback)
        {
            if (playerIndex == 0)
            {
                return P1DashGold;
            }

            if (playerIndex == 1)
            {
                return P2DashCyan;
            }

            return Color.Lerp(fallback, Color.white, 0.25f);
        }

        /// <summary>Spawns a pooled crossed blade-flash flare and directional spark fan on a landed melee hit.</summary>
        public static void SpawnHit(Vector3 position, Vector3 direction, in HitInfo hit)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CombatImpactVfx vfx = EnsureCurrent();
            vfx?.TriggerImpact(position, direction, StyleFor(ClassifyHit(hit)));
        }

        /// <summary>Samples the radial guard-break shockwave ring geometry and fade at normalized progress [0..1].</summary>
        public static GuardBreakRingSample SampleGuardBreakRing(float normalizedProgress)
        {
            float t = float.IsNaN(normalizedProgress) ? 0f : Mathf.Clamp01(normalizedProgress);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float radius = Mathf.Lerp(GuardBreakStartRadius, GuardBreakEndRadius, eased);
            float width = Mathf.Lerp(0.28f, 0.025f, t);
            float alpha = (1f - t) * (1f - t * 0.45f) * 0.96f;
            return new GuardBreakRingSample(radius, width, alpha);
        }

        /// <summary>Spawns a brilliant cyan-white parry cross-flash flare and radial spark burst.</summary>
        public static void SpawnParry(Vector3 position, Vector3 direction)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CombatImpactVfx vfx = EnsureCurrent();
            vfx?.TriggerImpact(position, direction, StyleFor(ImpactKind.Parry));
        }

        /// <summary>
        /// Spawns a crisp gold-white radial guard-break / poise-shatter shockwave ring, directional shard fan,
        /// crossed flash flare, and optional resonant metallic audio cue.
        /// </summary>
        public static void SpawnGuardBreak(Vector3 position, Vector3 direction, bool playAudio = true)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CombatImpactVfx vfx = EnsureCurrent();
            vfx?.TriggerGuardBreak(position, direction, playAudio);
        }

        /// <summary>Starts a translucent echo dash-ribbon and 3 fading afterimage diamonds for a dodge roll.</summary>
        public static void SpawnDash(Transform runner, int playerIndex, Vector3 direction, Color playerColor)
        {
            if (!Application.isPlaying || runner == null)
            {
                return;
            }

            CombatImpactVfx vfx = EnsureCurrent();
            vfx?.TriggerDash(runner, DashColorFor(playerIndex, playerColor), direction);
        }

        static CombatImpactVfx EnsureCurrent()
        {
            if (_current != null)
            {
                return _current;
            }

            var host = new GameObject("Combat Impact VFX");
            return host.AddComponent<CombatImpactVfx>();
        }

        void Awake()
        {
            _current = this;
            _propertyBlock = new MaterialPropertyBlock();
            BuildAssetsAndPools();
        }

        void BuildAssetsAndPools()
        {
            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");

            _flareTexture = CreateFlareTexture();
            _sparkTexture = CreateSparkTexture();
            _flareQuadMesh = CreateCenteredQuadMesh();
            _diamondMesh = CreateDiamondMesh();

            _flareMaterial = new Material(shader)
            {
                name = "BladeFlashFlare",
                color = Color.white,
                mainTexture = _flareTexture,
                hideFlags = HideFlags.DontSave,
            };

            _sparkMaterial = new Material(shader)
            {
                name = "CombatSparkStreak",
                color = Color.white,
                mainTexture = _sparkTexture,
                hideFlags = HideFlags.DontSave,
            };

            _afterimageMaterial = new Material(shader)
            {
                name = "EchoDashDiamond",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };

            _ribbonMaterial = new Material(shader)
            {
                name = "EchoDashRibbon",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };

            _poolRoot = new GameObject("Combat Impact Pool");
            Scene hostScene = gameObject.scene;
            if (hostScene.IsValid() && _poolRoot.scene != hostScene)
            {
                SceneManager.MoveGameObjectToScene(_poolRoot, hostScene);
            }

            Transform poolRoot = _poolRoot.transform;

            // Crossed flare pool
            _flares = new FlareSlot[FlarePoolSize];
            for (int i = 0; i < FlarePoolSize; i++)
            {
                var root = new GameObject($"Slash Flare {i + 1}").transform;
                root.SetParent(poolRoot, false);
                MeshRenderer primary = CreateMeshChild("Arm A", root, _flareQuadMesh, _flareMaterial, out Transform armA);
                MeshRenderer secondary = CreateMeshChild("Arm B", root, _flareQuadMesh, _flareMaterial, out Transform armB);
                root.gameObject.SetActive(false);
                _flares[i] = new FlareSlot
                {
                    Root = root,
                    PrimaryArm = armA,
                    SecondaryArm = armB,
                    PrimaryRenderer = primary,
                    SecondaryRenderer = secondary,
                };
            }

            // Shared spark fan particle system
            var sparkGo = new GameObject("Combat Spark Fan");
            sparkGo.transform.SetParent(poolRoot, false);
            _sparkParticles = sparkGo.AddComponent<ParticleSystem>();
            _sparkParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _sparkParticles.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.85f;
            main.maxParticles = 96;
            main.startLifetime = 0.22f;
            main.startSpeed = 0f;
            main.startSize = 0.14f;

            ParticleSystem.EmissionModule emission = _sparkParticles.emission;
            emission.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = _sparkParticles.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule size = _sparkParticles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0.15f)));

            var sparkRenderer = sparkGo.GetComponent<ParticleSystemRenderer>();
            sparkRenderer.sharedMaterial = _sparkMaterial;
            sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sparkRenderer.lengthScale = 2.6f;
            sparkRenderer.velocityScale = 0.08f;
            sparkRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sparkRenderer.receiveShadows = false;
            _sparkParticles.Play();

            // Afterimage diamond pool
            _afterimages = new AfterimageSlot[AfterimagePoolSize];
            for (int i = 0; i < AfterimagePoolSize; i++)
            {
                MeshRenderer renderer = CreateMeshChild($"Dash Diamond {i + 1}", poolRoot, _diamondMesh, _afterimageMaterial, out Transform t);
                t.gameObject.SetActive(false);
                _afterimages[i] = new AfterimageSlot
                {
                    Transform = t,
                    Renderer = renderer,
                };
            }

            // Dash ribbon pool
            _dashes = new DashSlot[DashPoolSize];
            for (int i = 0; i < DashPoolSize; i++)
            {
                var lineGo = new GameObject($"Dash Ribbon {i + 1}");
                lineGo.transform.SetParent(poolRoot, false);
                var line = lineGo.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.loop = false;
                line.positionCount = RibbonMaxPoints;
                line.sharedMaterial = _ribbonMaterial;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.alignment = LineAlignment.View;
                line.numCapVertices = 2;
                line.enabled = false;
                _dashes[i] = new DashSlot { Ribbon = line };
            }

            // Guard-break radial shockwave ring pool (outer ground/waist ring + inner angled air ring)
            _guardBreaks = new GuardBreakSlot[GuardBreakPoolSize];
            for (int i = 0; i < GuardBreakPoolSize; i++)
            {
                LineRenderer outer = CreateRingRenderer($"Guard Break Outer {i + 1}", poolRoot, _ribbonMaterial);
                LineRenderer inner = CreateRingRenderer($"Guard Break Inner {i + 1}", poolRoot, _ribbonMaterial);
                _guardBreaks[i] = new GuardBreakSlot
                {
                    OuterRing = outer,
                    InnerRing = inner,
                };
            }
        }

        static LineRenderer CreateRingRenderer(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = GuardBreakRingSegments;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            line.enabled = false;
            return line;
        }

        /// <summary>Triggers a pooled guard-break shockwave burst directly on this instance (EditMode & PlayMode safe).</summary>
        public void TriggerGuardBreak(Vector3 position, Vector3 direction, bool playAudio = false)
        {
            if (_flares == null || _guardBreaks == null)
            {
                _propertyBlock ??= new MaterialPropertyBlock();
                BuildAssetsAndPools();
            }

            GuardBreakTriggerCount++;
            ImpactStyle style = StyleFor(ImpactKind.GuardBreak);
            TriggerImpact(position, direction, style);

            GuardBreakSlot slot = _guardBreaks[_nextGuardBreak % _guardBreaks.Length];
            _nextGuardBreak++;
            slot.Center = position;
            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            Quaternion yaw = flatDir.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(flatDir.normalized, Vector3.up)
                : Quaternion.identity;
            slot.AirTilt = yaw * Quaternion.Euler(28f, 0f, 18f);
            slot.Elapsed = 0f;
            slot.Duration = GuardBreakShockwaveDuration;
            slot.Active = true;
            slot.OuterRing.enabled = true;
            slot.InnerRing.enabled = true;
            ApplyGuardBreakVisual(slot, 0f);

            if (playAudio && Application.isPlaying)
            {
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.92f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: position);
            }
        }

        void TriggerImpact(Vector3 position, Vector3 direction, in ImpactStyle style)
        {
            if (_flares == null)
            {
                return;
            }

            FlareSlot slot = _flares[_nextFlare % _flares.Length];
            _nextFlare++;
            slot.Style = style;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.05f, style.FlareDuration);
            slot.Roll = Random.Range(-28f, 28f);
            slot.Active = true;
            slot.Root.position = position;
            slot.Root.gameObject.SetActive(true);
            ApplyFlareVisual(slot, 0f);

            EmitSparks(position, direction, style);
        }

        void EmitSparks(Vector3 position, Vector3 direction, in ImpactStyle style)
        {
            if (_sparkParticles == null)
            {
                return;
            }

            Vector3 baseDir = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
            int count = style.SparkCount;
            for (int i = 0; i < count; i++)
            {
                float spread = Mathf.Lerp(-0.78f, 0.78f, count > 1 ? i / (float)(count - 1) : 0.5f);
                Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.06f, 0.65f), Random.Range(-0.22f, 0.22f));
                Vector3 dir = Quaternion.AngleAxis(spread * 68f, Vector3.up) * baseDir + jitter;
                if (dir.sqrMagnitude < 1e-4f)
                {
                    dir = Vector3.up;
                }

                dir.Normalize();
                float speed = style.SparkSpeed * Random.Range(0.55f, 1.15f);
                _sparkParams.position = position;
                _sparkParams.velocity = dir * speed;
                _sparkParams.startLifetime = Random.Range(0.14f, 0.26f);
                _sparkParams.startSize = Random.Range(0.10f, 0.19f) * Mathf.Lerp(1f, 1.25f, (style.FlareScale - 1f) * 0.8f);
                _sparkParams.startColor = Color.Lerp(style.CoreColor, style.OuterColor, Random.value);
                _sparkParticles.Emit(_sparkParams, 1);
            }
        }

        void TriggerDash(Transform runner, Color echoColor, Vector3 direction)
        {
            if (_dashes == null)
            {
                return;
            }

            DashSlot slot = _dashes[_nextDash % _dashes.Length];
            _nextDash++;
            slot.Runner = runner;
            slot.Color = echoColor;
            slot.FallbackDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : runner.forward;
            Vector3 startPos = runner.position + Vector3.up * 0.88f;
            slot.LastPos = startPos;
            slot.Elapsed = 0f;
            slot.NextAfterimageTime = AfterimageInterval;
            slot.SpawnedAfterimages = 1;
            slot.Active = true;

            for (int i = 0; i < RibbonMaxPoints; i++)
            {
                slot.Points[i] = startPos;
            }

            slot.Ribbon.SetPositions(slot.Points);
            slot.Ribbon.enabled = true;
            SpawnAfterimage(startPos, echoColor);
        }

        void SpawnAfterimage(Vector3 position, Color color)
        {
            AfterimageSlot slot = _afterimages[_nextAfterimage % _afterimages.Length];
            _nextAfterimage++;
            slot.Color = color;
            slot.Elapsed = 0f;
            slot.Duration = AfterimageLifetime;
            slot.Active = true;
            slot.Transform.position = position;
            slot.Transform.localScale = new Vector3(0.46f, 0.72f, 0.46f);
            slot.Transform.gameObject.SetActive(true);
            ApplyAfterimageVisual(slot, 0f, 0f);
        }

        void LateUpdate()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances all active impact flares, dash ribbons, afterimages, and guard-break shockwaves.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_flares != null)
            {
                UpdateFlares(dt);
            }

            if (_dashes != null)
            {
                UpdateDashes(dt);
            }

            if (_afterimages != null)
            {
                UpdateAfterimages(dt);
            }

            if (_guardBreaks != null)
            {
                UpdateGuardBreaks(dt);
            }
        }

        void UpdateGuardBreaks(float dt)
        {
            for (int i = 0; i < _guardBreaks.Length; i++)
            {
                GuardBreakSlot slot = _guardBreaks[i];
                if (!slot.Active)
                {
                    continue;
                }

                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.OuterRing.enabled = false;
                    slot.InnerRing.enabled = false;
                    continue;
                }

                ApplyGuardBreakVisual(slot, slot.Elapsed / slot.Duration);
            }
        }

        void ApplyGuardBreakVisual(GuardBreakSlot slot, float progress)
        {
            GuardBreakRingSample outer = SampleGuardBreakRing(progress);
            slot.OuterRing.startWidth = outer.Width;
            slot.OuterRing.endWidth = outer.Width;

            Color outerStart = Color.Lerp(GuardBreakCore, GuardBreakGold, progress * 0.7f);
            Color outerEnd = Color.Lerp(GuardBreakGold, GuardBreakAmber, progress);
            _guardBreakColorKeys[0] = new GradientColorKey(outerStart, 0f);
            _guardBreakColorKeys[1] = new GradientColorKey(outerEnd, 1f);
            _guardBreakAlphaKeys[0] = new GradientAlphaKey(outer.Alpha, 0f);
            _guardBreakAlphaKeys[1] = new GradientAlphaKey(outer.Alpha, 1f);
            _guardBreakGradient.SetKeys(_guardBreakColorKeys, _guardBreakAlphaKeys);
            slot.OuterRing.colorGradient = _guardBreakGradient;

            float step = Mathf.PI * 2f / GuardBreakRingSegments;
            Vector3 center = slot.Center;
            for (int i = 0; i < GuardBreakRingSegments; i++)
            {
                float angle = i * step;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);
                slot.OuterRing.SetPosition(i, new Vector3(
                    center.x + s * outer.Radius,
                    center.y + 0.08f,
                    center.z + c * outer.Radius));
            }

            float innerProgress = Mathf.Clamp01(progress * 1.28f);
            if (innerProgress >= 1f)
            {
                slot.InnerRing.enabled = false;
                return;
            }

            slot.InnerRing.enabled = true;
            GuardBreakRingSample inner = SampleGuardBreakRing(innerProgress);
            float innerRadius = inner.Radius * 0.72f;
            float innerWidth = inner.Width * 0.78f;
            slot.InnerRing.startWidth = innerWidth;
            slot.InnerRing.endWidth = innerWidth;

            _guardBreakColorKeys[0] = new GradientColorKey(GuardBreakCore, 0f);
            _guardBreakColorKeys[1] = new GradientColorKey(GuardBreakGold, 1f);
            _guardBreakAlphaKeys[0] = new GradientAlphaKey(inner.Alpha * 0.88f, 0f);
            _guardBreakAlphaKeys[1] = new GradientAlphaKey(inner.Alpha * 0.88f, 1f);
            _guardBreakGradient.SetKeys(_guardBreakColorKeys, _guardBreakAlphaKeys);
            slot.InnerRing.colorGradient = _guardBreakGradient;

            for (int i = 0; i < GuardBreakRingSegments; i++)
            {
                float angle = i * step;
                Vector3 local = new Vector3(Mathf.Sin(angle) * innerRadius, 0f, Mathf.Cos(angle) * innerRadius);
                slot.InnerRing.SetPosition(i, center + slot.AirTilt * local);
            }
        }

        void UpdateFlares(float dt)
        {
            for (int i = 0; i < _flares.Length; i++)
            {
                FlareSlot slot = _flares[i];
                if (!slot.Active)
                {
                    continue;
                }

                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Root.gameObject.SetActive(false);
                    continue;
                }

                ApplyFlareVisual(slot, slot.Elapsed / slot.Duration);
            }
        }

        void ApplyFlareVisual(FlareSlot slot, float progress)
        {
            if (_mainCamera != null)
            {
                slot.Root.rotation = _mainCamera.transform.rotation * Quaternion.Euler(0f, 0f, slot.Roll);
            }
            else
            {
                slot.Root.rotation = Quaternion.Euler(0f, 0f, slot.Roll);
            }

            // Sharp Hyper Light Drifter snap: long razor-thin cross arms expand rapidly then vanish.
            float easeOut = 1f - (1f - progress) * (1f - progress);
            float scale = slot.Style.FlareScale;
            float longLen = Mathf.Lerp(1.1f, 3.1f, easeOut) * scale;
            float thinWidth = Mathf.Lerp(0.55f, 0.08f, progress) * scale;

            slot.PrimaryArm.localRotation = Quaternion.Euler(0f, 0f, 18f);
            slot.PrimaryArm.localScale = new Vector3(longLen, thinWidth, 1f);
            slot.SecondaryArm.localRotation = Quaternion.Euler(0f, 0f, -72f);
            slot.SecondaryArm.localScale = new Vector3(longLen * 0.72f, thinWidth * 0.85f, 1f);

            Color tint = Color.Lerp(slot.Style.CoreColor, slot.Style.OuterColor, progress * 0.75f);
            float alpha = Mathf.Clamp01(1f - progress * progress);
            _propertyBlock.SetColor(ColorPropertyId, new Color(tint.r, tint.g, tint.b, alpha));
            slot.PrimaryRenderer.SetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(ColorPropertyId, new Color(slot.Style.CoreColor.r, slot.Style.CoreColor.g, slot.Style.CoreColor.b, alpha * 0.92f));
            slot.SecondaryRenderer.SetPropertyBlock(_propertyBlock);
        }

        void UpdateDashes(float dt)
        {
            for (int i = 0; i < _dashes.Length; i++)
            {
                DashSlot slot = _dashes[i];
                if (!slot.Active)
                {
                    continue;
                }

                slot.Elapsed += dt;
                if (slot.Elapsed >= DashRibbonDuration)
                {
                    slot.Active = false;
                    slot.Runner = null;
                    slot.Ribbon.enabled = false;
                    continue;
                }

                Vector3 currentPos = slot.Runner != null
                    ? slot.Runner.position + Vector3.up * 0.88f
                    : slot.LastPos + slot.FallbackDirection * (dt * 12f);
                slot.LastPos = currentPos;

                for (int p = RibbonMaxPoints - 1; p > 0; p--)
                {
                    slot.Points[p] = slot.Points[p - 1];
                }

                slot.Points[0] = currentPos;
                slot.Ribbon.SetPositions(slot.Points);

                if (slot.SpawnedAfterimages < AfterimageCount && slot.Elapsed >= slot.NextAfterimageTime)
                {
                    SpawnAfterimage(currentPos, slot.Color);
                    slot.SpawnedAfterimages++;
                    slot.NextAfterimageTime += AfterimageInterval;
                }

                float t = slot.Elapsed / DashRibbonDuration;
                float alpha = (1f - t) * 0.62f;
                float width = Mathf.Lerp(0.42f, 0.08f, t);
                slot.Ribbon.startWidth = width;
                slot.Ribbon.endWidth = width * 0.15f;

                _ribbonColorKeys[0] = new GradientColorKey(Color.Lerp(slot.Color, Color.white, 0.45f), 0f);
                _ribbonColorKeys[1] = new GradientColorKey(slot.Color, 1f);
                _ribbonAlphaKeys[0] = new GradientAlphaKey(alpha, 0f);
                _ribbonAlphaKeys[1] = new GradientAlphaKey(alpha * 0.55f, 0.5f);
                _ribbonAlphaKeys[2] = new GradientAlphaKey(0f, 1f);
                _ribbonGradient.SetKeys(_ribbonColorKeys, _ribbonAlphaKeys);
                slot.Ribbon.colorGradient = _ribbonGradient;
            }
        }

        void UpdateAfterimages(float dt)
        {
            for (int i = 0; i < _afterimages.Length; i++)
            {
                AfterimageSlot slot = _afterimages[i];
                if (!slot.Active)
                {
                    continue;
                }

                slot.Elapsed += dt;
                if (slot.Elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Transform.gameObject.SetActive(false);
                    continue;
                }

                ApplyAfterimageVisual(slot, slot.Elapsed / slot.Duration, dt);
            }
        }

        void ApplyAfterimageVisual(AfterimageSlot slot, float progress, float dt)
        {
            float shrink = Mathf.Lerp(1f, 0.25f, progress);
            slot.Transform.localScale = new Vector3(0.46f * shrink, 0.78f * shrink, 0.46f * shrink);
            if (dt > 0f)
            {
                slot.Transform.Rotate(0f, 180f * dt, 0f, Space.Self);
            }
            float alpha = (1f - progress) * (1f - progress) * 0.58f;
            Color tint = Color.Lerp(Color.white, slot.Color, 0.35f + 0.65f * progress);
            _propertyBlock.SetColor(ColorPropertyId, new Color(tint.r, tint.g, tint.b, alpha));
            slot.Renderer.SetPropertyBlock(_propertyBlock);
        }

        static MeshRenderer CreateMeshChild(string childName, Transform parent, Mesh mesh, Material material, out Transform child)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            child = go.transform;
            return renderer;
        }

        static Mesh CreateCenteredQuadMesh()
        {
            var mesh = new Mesh
            {
                name = "SlashFlareQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                },
                uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f),
                },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
                hideFlags = HideFlags.DontSave,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateDiamondMesh()
        {
            Vector3 top = new Vector3(0f, 0.55f, 0f);
            Vector3 bottom = new Vector3(0f, -0.55f, 0f);
            Vector3 front = new Vector3(0f, 0f, 0.42f);
            Vector3 back = new Vector3(0f, 0f, -0.42f);
            Vector3 right = new Vector3(0.42f, 0f, 0f);
            Vector3 left = new Vector3(-0.42f, 0f, 0f);

            var mesh = new Mesh
            {
                name = "EchoDashDiamondMesh",
                vertices = new[] { top, bottom, front, back, right, left },
                triangles = new[]
                {
                    0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2,
                    1, 4, 2, 1, 3, 4, 1, 5, 3, 1, 2, 5,
                },
                hideFlags = HideFlags.DontSave,
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Texture2D CreateFlareTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "SlashFlareTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs((y - half) / half);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x - half) / half);
                    // Tapered razor-sharp diamond flare: bright center pin + clean pointed tips.
                    float pinch = Mathf.Clamp01(1f - nx);
                    float yFalloff = Mathf.Clamp01(1f - ny / Mathf.Max(0.08f, pinch));
                    float alpha = pinch * yFalloff;
                    alpha = Mathf.Pow(alpha, 0.72f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        static Texture2D CreateSparkTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CombatSparkTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return tex;
        }

        void OnDestroy()
        {
            if (_current == this)
            {
                _current = null;
            }

            DestroySafe(_poolRoot);
            _poolRoot = null;
            DestroySafe(_flareQuadMesh);
            DestroySafe(_diamondMesh);
            DestroySafe(_flareTexture);
            DestroySafe(_sparkTexture);
            DestroySafe(_flareMaterial);
            DestroySafe(_sparkMaterial);
            DestroySafe(_afterimageMaterial);
            DestroySafe(_ribbonMaterial);
        }

        static void DestroySafe(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
