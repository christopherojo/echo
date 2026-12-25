using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>Pure-C# sample of a checkpoint shrine ground halo ring at normalized progress [0..1].</summary>
    public readonly struct CheckpointHaloSample
    {
        public readonly float Radius;
        public readonly float Width;
        public readonly float Alpha;
        public readonly Color Tint;

        public CheckpointHaloSample(float radius, float width, float alpha, Color tint)
        {
            Radius = radius;
            Width = width;
            Alpha = alpha;
            Tint = tint;
        }
    }

    /// <summary>
    /// Serene *Dark Souls* Bonfire / *Hob* Shrine sanctuary aura for checkpoints and Echo Flask refills:
    /// 1) Warm ascending golden mote spire rising buoyantly from a soft ground circle.
    /// 2) Soft expanding warm-gold (and jade-gold when flasks refill) dual ground halo rings.
    /// Self-attaching, pooled, zero colliders, zero shadows, clean teardown on destroy, zero scene edits needed.
    /// </summary>
    public sealed class CheckpointRefugeVfx : MonoBehaviour
    {
        public const float RefugeHaloDuration = 1.45f;
        public const float FlaskHaloDuration = 1.05f;
        public const float RefugeStartRadius = 0.65f;
        public const float RefugeEndRadius = 3.65f;
        public const float FlaskStartRadius = 0.45f;
        public const float FlaskEndRadius = 2.35f;
        public const float GroundClearance = 0.08f;

        const int HaloPoolSize = 4;
        const int RingSegments = 56;
        const int RefugeMoteBurst = 34;
        const int FlaskMoteBurst = 20;

        static readonly Color WarmGold = new Color(1.00f, 0.83f, 0.38f, 1f);
        static readonly Color SunlitIvory = new Color(1.00f, 0.96f, 0.80f, 1f);
        static readonly Color SoftAmber = new Color(0.95f, 0.66f, 0.24f, 1f);
        static readonly Color FlaskJadeGold = new Color(0.54f, 0.96f, 0.72f, 1f);

        static CheckpointRefugeVfx _current;

        sealed class HaloSlot
        {
            public LineRenderer OuterRing;
            public LineRenderer InnerRing;
            public Vector3 Center;
            public float StartRadius;
            public float EndRadius;
            public float Elapsed;
            public float Duration;
            public bool FlaskRefilled;
            public bool DualRing;
            public bool Active;
        }

        readonly Gradient _ringGradient = new Gradient();
        readonly GradientColorKey[] _colorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[2];

        GameObject _poolRoot;
        HaloSlot[] _halos;
        ParticleSystem _moteSpire;
        ParticleSystem.EmitParams _moteParams;
        Texture2D _glowTexture;
        Material _ringMaterial;
        Material _moteMaterial;
        int _nextHalo;

        public static CheckpointRefugeVfx Current => _current;
        public int RefugeTriggerCount { get; private set; }
        public int FlaskRefillTriggerCount { get; private set; }
        public Vector3 LastTriggerPosition { get; private set; }

        public int ActiveHaloCount
        {
            get
            {
                if (_halos == null)
                {
                    return 0;
                }

                int count = 0;
                for (int i = 0; i < _halos.Length; i++)
                {
                    if (_halos[i] != null && _halos[i].Active)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _current = null;
        }

        /// <summary>Ensures a single <see cref="CheckpointRefugeVfx"/> lives on <paramref name="host"/>.</summary>
        public static CheckpointRefugeVfx Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out CheckpointRefugeVfx vfx))
            {
                vfx = host.AddComponent<CheckpointRefugeVfx>();
            }

            _current = vfx;
            return vfx;
        }

        /// <summary>Samples the expanding sanctuary ground halo radius, line width, opacity, and warm tint.</summary>
        public static CheckpointHaloSample SampleHaloRing(
            float normalizedProgress,
            bool flaskRefilled,
            float startRadius = RefugeStartRadius,
            float endRadius = RefugeEndRadius)
        {
            float t = float.IsNaN(normalizedProgress) ? 0f : Mathf.Clamp01(normalizedProgress);
            float eased = 1f - (1f - t) * (1f - t);
            float radius = Mathf.Lerp(startRadius, endRadius, eased);
            float width = Mathf.Lerp(0.18f, 0.03f, t);

            // Soft rise in the first 12% then serene fade-out.
            float fadeIn = Mathf.Clamp01(t / 0.12f);
            float fadeOut = (1f - t) * (1f - t * 0.35f);
            float alpha = fadeIn * fadeOut * 0.88f;

            Color baseTint = flaskRefilled
                ? Color.Lerp(SunlitIvory, FlaskJadeGold, 0.45f)
                : Color.Lerp(SunlitIvory, WarmGold, 0.55f);
            Color tint = Color.Lerp(baseTint, SoftAmber, t * 0.65f);
            return new CheckpointHaloSample(radius, width, alpha, tint);
        }

        /// <summary>Spawns the full checkpoint sanctuary aura (ascending golden mote spire + dual expanding ground halo).</summary>
        public static void SpawnRefuge(Vector3 position, bool flaskRefilled = false)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CheckpointRefugeVfx vfx = EnsureCurrent();
            vfx?.TriggerRefuge(position, flaskRefilled);
        }

        /// <summary>Spawns a serene golden-jade mote spire and ground halo around a player whose Echo Flasks refilled.</summary>
        public static void SpawnFlaskRefill(Vector3 position)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CheckpointRefugeVfx vfx = EnsureCurrent();
            vfx?.TriggerFlaskRefill(position);
        }

        static CheckpointRefugeVfx EnsureCurrent()
        {
            if (_current != null)
            {
                return _current;
            }

            var host = new GameObject("Checkpoint Refuge VFX");
            return host.AddComponent<CheckpointRefugeVfx>();
        }

        void Awake()
        {
            _current = this;
            BuildAssetsAndPools();
        }

        void BuildAssetsAndPools()
        {
            if (_halos != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");

            _glowTexture = CreateSoftGlowTexture();
            _ringMaterial = new Material(shader)
            {
                name = "CheckpointHaloRing",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };

            _moteMaterial = new Material(shader)
            {
                name = "CheckpointGoldenMote",
                color = Color.white,
                mainTexture = _glowTexture,
                hideFlags = HideFlags.DontSave,
            };

            _poolRoot = new GameObject("Checkpoint Refuge Pool");
            Scene hostScene = gameObject.scene;
            if (hostScene.IsValid() && _poolRoot.scene != hostScene)
            {
                SceneManager.MoveGameObjectToScene(_poolRoot, hostScene);
            }

            Transform poolRoot = _poolRoot.transform;

            _halos = new HaloSlot[HaloPoolSize];
            for (int i = 0; i < HaloPoolSize; i++)
            {
                _halos[i] = new HaloSlot
                {
                    OuterRing = CreateRingRenderer($"Refuge Outer Halo {i + 1}", poolRoot, _ringMaterial),
                    InnerRing = CreateRingRenderer($"Refuge Inner Halo {i + 1}", poolRoot, _ringMaterial),
                };
            }

            var spireGo = new GameObject("Refuge Golden Spire");
            spireGo.transform.SetParent(poolRoot, false);
            _moteSpire = spireGo.AddComponent<ParticleSystem>();
            _moteSpire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _moteSpire.main;
            main.loop = true;
            main.duration = 2f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.14f;
            main.maxParticles = 140;
            main.startLifetime = 1.45f;
            main.startSpeed = 0f;
            main.startSize = 0.22f;

            ParticleSystem.EmissionModule emission = _moteSpire.emission;
            emission.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = _moteSpire.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(SunlitIvory, 0f), new GradientColorKey(WarmGold, 0.55f), new GradientColorKey(SoftAmber, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.18f), new GradientAlphaKey(0.65f, 0.65f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule size = _moteSpire.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.28f, 1.0f),
                new Keyframe(1f, 0.12f)));

            var renderer = spireGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _moteMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _moteSpire.Play();
        }

        static LineRenderer CreateRingRenderer(string name, Transform parent, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = RingSegments;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            line.enabled = false;
            return line;
        }

        /// <summary>Triggers the sanctuary bonfire spire and dual ground halo directly (EditMode & PlayMode safe).</summary>
        public void TriggerRefuge(Vector3 position, bool flaskRefilled = false)
        {
            if (_halos == null)
            {
                BuildAssetsAndPools();
            }

            RefugeTriggerCount++;
            LastTriggerPosition = position;

            ActivateHalo(position, RefugeStartRadius, RefugeEndRadius, RefugeHaloDuration, flaskRefilled, dualRing: true);
            EmitAscendingSpire(position, ringRadius: 0.95f, count: RefugeMoteBurst, flaskRefilled: flaskRefilled);
        }

        /// <summary>Triggers a serene player-centered golden-jade refill halo and ascending mote spire.</summary>
        public void TriggerFlaskRefill(Vector3 position)
        {
            if (_halos == null)
            {
                BuildAssetsAndPools();
            }

            FlaskRefillTriggerCount++;
            LastTriggerPosition = position;

            ActivateHalo(position, FlaskStartRadius, FlaskEndRadius, FlaskHaloDuration, flaskRefilled: true, dualRing: false);
            EmitAscendingSpire(position, ringRadius: 0.62f, count: FlaskMoteBurst, flaskRefilled: true);
        }

        void ActivateHalo(Vector3 position, float startRadius, float endRadius, float duration, bool flaskRefilled, bool dualRing)
        {
            HaloSlot slot = _halos[_nextHalo % _halos.Length];
            _nextHalo++;
            slot.Center = position;
            slot.StartRadius = startRadius;
            slot.EndRadius = endRadius;
            slot.Elapsed = 0f;
            slot.Duration = duration;
            slot.FlaskRefilled = flaskRefilled;
            slot.DualRing = dualRing;
            slot.Active = true;
            slot.OuterRing.enabled = true;
            slot.InnerRing.enabled = dualRing;
            ApplyHaloVisual(slot, 0f);
        }

        void EmitAscendingSpire(Vector3 center, float ringRadius, int count, bool flaskRefilled)
        {
            if (_moteSpire == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float r = ringRadius * Mathf.Sqrt(Random.Range(0.18f, 1.0f));
                Vector3 pos = new Vector3(
                    center.x + Mathf.Sin(angle) * r,
                    center.y + GroundClearance + Random.Range(0.02f, 0.45f),
                    center.z + Mathf.Cos(angle) * r);

                // Gentle tangential swirl + serene buoyant ascent.
                Vector3 tangent = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle)) * Random.Range(0.18f, 0.48f);
                Vector3 vel = tangent + Vector3.up * Random.Range(1.35f, 2.85f);

                Color moteColor = flaskRefilled && (i % 3 == 0)
                    ? Color.Lerp(FlaskJadeGold, SunlitIvory, Random.Range(0.25f, 0.65f))
                    : Color.Lerp(WarmGold, SunlitIvory, Random.value);

                _moteParams.position = pos;
                _moteParams.velocity = vel;
                _moteParams.startLifetime = Random.Range(1.05f, 1.85f);
                _moteParams.startSize = Random.Range(0.14f, 0.30f);
                _moteParams.startColor = moteColor;
                _moteSpire.Emit(_moteParams, 1);
            }
        }

        void LateUpdate()
        {
            Step(Time.deltaTime);
        }

        /// <summary>Advances all active checkpoint ground halos cleanly (EditMode & PlayMode safe).</summary>
        public void Step(float dt)
        {
            if (_halos == null || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            for (int i = 0; i < _halos.Length; i++)
            {
                HaloSlot slot = _halos[i];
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

                ApplyHaloVisual(slot, slot.Elapsed / slot.Duration);
            }
        }

        void ApplyHaloVisual(HaloSlot slot, float progress)
        {
            CheckpointHaloSample outer = SampleHaloRing(progress, slot.FlaskRefilled, slot.StartRadius, slot.EndRadius);
            ApplyRing(slot.OuterRing, slot.Center, outer, heightOffset: GroundClearance + progress * 0.14f);

            if (!slot.DualRing)
            {
                slot.InnerRing.enabled = false;
                return;
            }

            float innerProgress = Mathf.Clamp01(progress * 1.25f);
            if (innerProgress >= 1f)
            {
                slot.InnerRing.enabled = false;
                return;
            }

            slot.InnerRing.enabled = true;
            CheckpointHaloSample inner = SampleHaloRing(
                innerProgress,
                flaskRefilled: false,
                startRadius: slot.StartRadius * 0.68f,
                endRadius: slot.EndRadius * 0.66f);
            ApplyRing(slot.InnerRing, slot.Center, inner, heightOffset: GroundClearance + 0.04f + innerProgress * 0.24f);
        }

        void ApplyRing(LineRenderer ring, Vector3 center, in CheckpointHaloSample sample, float heightOffset)
        {
            ring.startWidth = sample.Width;
            ring.endWidth = sample.Width;

            _colorKeys[0] = new GradientColorKey(SunlitIvory, 0f);
            _colorKeys[1] = new GradientColorKey(sample.Tint, 1f);
            _alphaKeys[0] = new GradientAlphaKey(sample.Alpha, 0f);
            _alphaKeys[1] = new GradientAlphaKey(sample.Alpha, 1f);
            _ringGradient.SetKeys(_colorKeys, _alphaKeys);
            ring.colorGradient = _ringGradient;

            float y = center.y + heightOffset;
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                ring.SetPosition(i, new Vector3(
                    center.x + Mathf.Sin(angle) * sample.Radius,
                    y,
                    center.z + Mathf.Cos(angle) * sample.Radius));
            }
        }

        static Texture2D CreateSoftGlowTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CheckpointMoteGlowTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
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
            DestroySafe(_glowTexture);
            DestroySafe(_ringMaterial);
            DestroySafe(_moteMaterial);
            _glowTexture = null;
            _ringMaterial = null;
            _moteMaterial = null;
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
