using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Vfx
{
    /// <summary>
    /// Diegetic world-space revive ring drawn flat on the ground around a downed co-op player.
    /// Shows a gently pulsing warm-gold/teal guide ring while waiting on a living partner, fills a crisp inner
    /// radial arc from 0° to 360° with rising light motes as <see cref="PlayerLife.ReviveProgress"/> advances,
    /// and bursts into an expanding golden-teal shockwave ring with shards and a chime when revived.
    /// Auto-attached from <see cref="PlayerController"/> with zero scene/prefab changes.
    /// </summary>
    public sealed class ReviveRingVfx : MonoBehaviour
    {
        public const float DefaultRadius = 1.85f;
        public const float GroundClearance = 0.06f;
        public const int RingSegments = 64;
        public const float ShockwaveDuration = 0.55f;

        const float InnerRadiusScale = 0.88f;
        const float MinVisibleArcDegrees = 1.5f;

        static readonly Color WarmGold = new Color(1f, 0.78f, 0.30f, 1f);
        static readonly Color SoftTeal = new Color(0.28f, 0.94f, 0.90f, 1f);
        static readonly Color BrightEmerald = new Color(0.45f, 1f, 0.78f, 1f);
        static readonly Color TipFlash = new Color(1f, 0.97f, 0.82f, 1f);

        PlayerController _player;
        Transform _root;
        LineRenderer _outerRing;
        LineRenderer _progressArc;
        LineRenderer _shockwaveRing;
        ParticleSystem _spireParticles;
        ParticleSystem.EmissionModule _spireEmission;
        ParticleSystem.ShapeModule _spireShape;
        Material _lineMaterial;
        Material _particleMaterial;
        Texture2D _glowTexture;

        readonly Gradient _outerGradient = new Gradient();
        readonly Gradient _arcGradient = new Gradient();
        readonly Gradient _shockwaveGradient = new Gradient();
        readonly GradientColorKey[] _outerColorKeys = new GradientColorKey[3];
        readonly GradientAlphaKey[] _outerAlphaKeys = new GradientAlphaKey[2];
        readonly GradientColorKey[] _arcColorKeys = new GradientColorKey[3];
        readonly GradientAlphaKey[] _arcAlphaKeys = new GradientAlphaKey[2];
        readonly GradientColorKey[] _shockColorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _shockAlphaKeys = new GradientAlphaKey[2];

        float _shockwaveTimer;
        float _shockwaveBaseRadius = DefaultRadius;
        Vector3 _shockwaveCenter;

        /// <summary>Converts normalized revive progress [0..1] into a clamped sweep angle [0°..360°].</summary>
        public static float ComputeArcAngle(float progress)
        {
            if (float.IsNaN(progress))
            {
                return 0f;
            }

            return Mathf.Clamp01(progress) * 360f;
        }

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            BuildVisuals();
        }

        /// <summary>Triggers the celebratory expanding shockwave, shard pop, and chime upon partner revive.</summary>
        public void OnRevived()
        {
            if (_outerRing == null)
            {
                BuildVisuals();
            }

            _shockwaveCenter = transform.position;
            _shockwaveBaseRadius = CurrentRadius();
            _shockwaveTimer = ShockwaveDuration;
            SetRingVisible(false);
            StopSpire();

            if (_shockwaveRing != null)
            {
                _shockwaveRing.enabled = true;
            }

            Material shardMat = _player != null && _player.DebrisMaterial != null
                ? _player.DebrisMaterial
                : ShardBurst.DefaultMaterial;
            if (shardMat != null)
            {
                ShardBurst.Spawn(shardMat, _shockwaveCenter + Vector3.up * 0.55f, Vector3.up, WarmGold, SoftTeal, 18, 5.2f, 0.14f);
            }

            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.55f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: _shockwaveCenter);
        }

        void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (_shockwaveTimer > 0f)
            {
                UpdateShockwave(deltaTime);
            }

            if (_player == null || _player.Life == null)
            {
                SetRingVisible(false);
                StopSpire();
                return;
            }

            bool show = _player.IsDowned && _player.HasLivingPartner();
            if (!show)
            {
                SetRingVisible(false);
                StopSpire();
                return;
            }

            PlayerLife life = _player.Life;
            float progress = Mathf.Clamp01(life.ReviveProgress);
            float baseRadius = CurrentRadius();
            Vector3 center = transform.position;
            float time = Time.time;

            UpdateOuterRing(center, baseRadius, progress, life.IsBeingRevived, time);
            UpdateProgressArc(center, baseRadius * InnerRadiusScale, progress, time);
            UpdateSpire(center, baseRadius * InnerRadiusScale, progress, life.IsBeingRevived);
        }

        float CurrentRadius()
        {
            if (_player != null && _player.ReviveRadius > 0.1f)
            {
                return _player.ReviveRadius;
            }

            return DefaultRadius;
        }

        void UpdateOuterRing(Vector3 center, float baseRadius, float progress, bool reviving, float time)
        {
            if (_outerRing == null)
            {
                return;
            }

            _outerRing.enabled = true;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * (reviving ? 6.5f : 3.2f));
            float radius = baseRadius + (reviving ? 0.02f * pulse : 0.04f * pulse);
            float width = reviving ? Mathf.Lerp(0.085f, 0.125f, progress) : Mathf.Lerp(0.065f, 0.09f, pulse);
            _outerRing.startWidth = width;
            _outerRing.endWidth = width;

            Color tint = Color.Lerp(WarmGold, SoftTeal, reviving ? 0.35f + 0.45f * progress : 0.25f * pulse);
            Color opposite = Color.Lerp(SoftTeal, WarmGold, reviving ? 0.2f * (1f - progress) : 0.35f * (1f - pulse));
            float alpha = reviving ? Mathf.Lerp(0.62f, 0.90f, progress) : Mathf.Lerp(0.36f, 0.64f, pulse);

            _outerColorKeys[0] = new GradientColorKey(tint, 0f);
            _outerColorKeys[1] = new GradientColorKey(opposite, 0.5f);
            _outerColorKeys[2] = new GradientColorKey(tint, 1f);
            _outerAlphaKeys[0] = new GradientAlphaKey(alpha, 0f);
            _outerAlphaKeys[1] = new GradientAlphaKey(alpha, 1f);
            _outerGradient.SetKeys(_outerColorKeys, _outerAlphaKeys);
            _outerRing.colorGradient = _outerGradient;

            float y = center.y + GroundClearance;
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                _outerRing.SetPosition(i, new Vector3(
                    center.x + Mathf.Sin(angle) * radius,
                    y,
                    center.z + Mathf.Cos(angle) * radius));
            }
        }

        void UpdateProgressArc(Vector3 center, float innerRadius, float progress, float time)
        {
            if (_progressArc == null)
            {
                return;
            }

            float arcAngle = ComputeArcAngle(progress);
            if (arcAngle < MinVisibleArcDegrees)
            {
                _progressArc.enabled = false;
                return;
            }

            _progressArc.enabled = true;
            int pointCount = Mathf.Clamp(Mathf.CeilToInt(arcAngle / 360f * RingSegments) + 1, 2, RingSegments + 1);
            _progressArc.positionCount = pointCount;

            float pulse = 0.88f + 0.12f * Mathf.Sin(time * 10f);
            float width = Mathf.Lerp(0.11f, 0.17f, progress) * pulse;
            _progressArc.startWidth = width;
            _progressArc.endWidth = width * 1.15f;

            _arcColorKeys[0] = new GradientColorKey(WarmGold, 0f);
            _arcColorKeys[1] = new GradientColorKey(Color.Lerp(SoftTeal, BrightEmerald, progress), 0.72f);
            _arcColorKeys[2] = new GradientColorKey(TipFlash, 1f);
            float alpha = Mathf.Lerp(0.75f, 0.98f, progress);
            _arcAlphaKeys[0] = new GradientAlphaKey(alpha * 0.85f, 0f);
            _arcAlphaKeys[1] = new GradientAlphaKey(alpha, 1f);
            _arcGradient.SetKeys(_arcColorKeys, _arcAlphaKeys);
            _progressArc.colorGradient = _arcGradient;

            float y = center.y + GroundClearance + 0.015f;
            float maxRadians = arcAngle * Mathf.Deg2Rad;
            for (int i = 0; i < pointCount; i++)
            {
                float t = i / (float)(pointCount - 1);
                float angle = t * maxRadians;
                _progressArc.SetPosition(i, new Vector3(
                    center.x + Mathf.Sin(angle) * innerRadius,
                    y,
                    center.z + Mathf.Cos(angle) * innerRadius));
            }
        }

        void UpdateSpire(Vector3 center, float radius, float progress, bool reviving)
        {
            if (_spireParticles == null)
            {
                return;
            }

            _spireParticles.transform.position = new Vector3(center.x, center.y + GroundClearance + 0.02f, center.z);
            if (!reviving || progress <= 0.001f)
            {
                StopSpire();
                return;
            }

            _spireShape.radius = Mathf.Max(0.25f, radius * 0.82f);
            _spireEmission.rateOverTime = Mathf.Lerp(10f, 44f, progress);
            if (!_spireParticles.isPlaying)
            {
                _spireParticles.Play();
            }
        }

        void StopSpire()
        {
            if (_spireParticles != null && _spireParticles.isPlaying)
            {
                _spireParticles.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        void UpdateShockwave(float deltaTime)
        {
            _shockwaveTimer = Mathf.Max(0f, _shockwaveTimer - deltaTime);
            if (_shockwaveRing == null)
            {
                return;
            }

            if (_shockwaveTimer <= 0f)
            {
                _shockwaveRing.enabled = false;
                return;
            }

            float t = 1f - _shockwaveTimer / ShockwaveDuration;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float radius = Mathf.Lerp(_shockwaveBaseRadius, _shockwaveBaseRadius * 2.35f, eased);
            float alpha = (1f - t) * 0.95f;
            float width = Mathf.Lerp(0.24f, 0.02f, t);

            _shockwaveRing.enabled = true;
            _shockwaveRing.startWidth = width;
            _shockwaveRing.endWidth = width;

            _shockColorKeys[0] = new GradientColorKey(Color.Lerp(TipFlash, WarmGold, t), 0f);
            _shockColorKeys[1] = new GradientColorKey(Color.Lerp(SoftTeal, BrightEmerald, 0.5f), 1f);
            _shockAlphaKeys[0] = new GradientAlphaKey(alpha, 0f);
            _shockAlphaKeys[1] = new GradientAlphaKey(alpha, 1f);
            _shockwaveGradient.SetKeys(_shockColorKeys, _shockAlphaKeys);
            _shockwaveRing.colorGradient = _shockwaveGradient;

            float y = _shockwaveCenter.y + GroundClearance + 0.04f + eased * 0.25f;
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                _shockwaveRing.SetPosition(i, new Vector3(
                    _shockwaveCenter.x + Mathf.Sin(angle) * radius,
                    y,
                    _shockwaveCenter.z + Mathf.Cos(angle) * radius));
            }
        }

        void SetRingVisible(bool visible)
        {
            if (_outerRing != null)
            {
                _outerRing.enabled = visible;
            }

            if (_progressArc != null && !visible)
            {
                _progressArc.enabled = false;
            }
        }

        void BuildVisuals()
        {
            if (_root != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color");

            _lineMaterial = new Material(shader) { name = "ReviveRingLine", color = Color.white, hideFlags = HideFlags.DontSave };

            _root = new GameObject("Revive Ring VFX").transform;
            _root.SetParent(transform, false);

            _outerRing = CreateRingRenderer("Outer Guide", loop: true, RingSegments, _lineMaterial);
            _progressArc = CreateRingRenderer("Progress Arc", loop: false, RingSegments + 1, _lineMaterial);
            _progressArc.numCapVertices = 4;
            _shockwaveRing = CreateRingRenderer("Shockwave Ring", loop: true, RingSegments, _lineMaterial);

            BuildSpireParticles(shader);

            _outerRing.enabled = false;
            _progressArc.enabled = false;
            _shockwaveRing.enabled = false;
        }

        LineRenderer CreateRingRenderer(string childName, bool loop, int pointCount, Material material)
        {
            var obj = new GameObject(childName);
            obj.transform.SetParent(_root, false);
            var line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = pointCount;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            line.textureMode = LineTextureMode.Stretch;
            return line;
        }

        void BuildSpireParticles(Shader shader)
        {
            _glowTexture = CreateSoftGlowTexture();
            _particleMaterial = new Material(shader)
            {
                name = "ReviveSpireParticle",
                color = Color.white,
                mainTexture = _glowTexture,
                hideFlags = HideFlags.DontSave,
            };

            var spireObj = new GameObject("Revive Spire");
            spireObj.transform.SetParent(_root, false);
            spireObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            _spireParticles = spireObj.AddComponent<ParticleSystem>();
            _spireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _spireParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(WarmGold, SoftTeal);
            main.gravityModifier = -0.18f;
            main.maxParticles = 64;

            _spireEmission = _spireParticles.emission;
            _spireEmission.rateOverTime = 0f;

            _spireShape = _spireParticles.shape;
            _spireShape.shapeType = ParticleSystemShapeType.Circle;
            _spireShape.radius = DefaultRadius * InnerRadiusScale * 0.82f;
            _spireShape.radiusThickness = 0.25f;

            ParticleSystem.ColorOverLifetimeModule col = _spireParticles.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(WarmGold, 0f), new GradientColorKey(BrightEmerald, 0.6f), new GradientColorKey(TipFlash, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule size = _spireParticles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

            var renderer = spireObj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Texture2D CreateSoftGlowTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                name = "ReviveGlowDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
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
            if (_lineMaterial != null)
            {
                Destroy(_lineMaterial);
            }

            if (_particleMaterial != null)
            {
                Destroy(_particleMaterial);
            }

            if (_glowTexture != null)
            {
                Destroy(_glowTexture);
            }
        }
    }
}
