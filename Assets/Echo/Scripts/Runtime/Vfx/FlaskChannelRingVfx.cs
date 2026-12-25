using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Vfx
{
    /// <summary>
    /// Crisp diegetic world-space gold/emerald channel ring around a player's feet while holding Q / LB to drink an
    /// Echo Flask over 1.5 s. Shows a soft gold outer guide ring, a radial gold-to-emerald fill arc (0° -> 360°),
    /// subtle rising emerald-gold motes, and an expanding completion pulse when the heal lands.
    /// Auto-attached from <see cref="PlayerController"/> with zero scene/prefab changes.
    /// </summary>
    public sealed class FlaskChannelRingVfx : MonoBehaviour
    {
        public const float RingRadius = 0.82f;
        public const float GroundClearance = 0.06f;
        public const int RingSegments = 48;
        public const float PulseDuration = 0.42f;

        const float InnerRadiusScale = 0.84f;
        const float MinVisibleArcDegrees = 1.5f;

        static readonly Color WarmGold = new Color(1.00f, 0.84f, 0.34f, 1f);
        static readonly Color BrightEmerald = new Color(0.32f, 0.96f, 0.62f, 1f);
        static readonly Color TipIvory = new Color(1.00f, 0.98f, 0.84f, 1f);

        PlayerController _player;
        Transform _root;
        LineRenderer _outerRing;
        LineRenderer _progressArc;
        LineRenderer _pulseRing;
        Material _lineMaterial;

        readonly Gradient _outerGradient = new Gradient();
        readonly Gradient _arcGradient = new Gradient();
        readonly Gradient _pulseGradient = new Gradient();
        readonly GradientColorKey[] _colorKeys2 = new GradientColorKey[2];
        readonly GradientColorKey[] _colorKeys3 = new GradientColorKey[3];
        readonly GradientAlphaKey[] _alphaKeys2 = new GradientAlphaKey[2];

        float _pulseTimer;
        Vector3 _pulseCenter;

        /// <summary>Converts normalized channel progress [0..1] into a clamped sweep angle [0°..360°].</summary>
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

        /// <summary>Triggers an expanding emerald-gold ground pulse when the 1.5 s flask hold finishes.</summary>
        public void OnHealCompleted()
        {
            if (_outerRing == null)
            {
                BuildVisuals();
            }

            _pulseCenter = transform.position;
            _pulseTimer = PulseDuration;
            SetChannelVisible(false);
            if (_pulseRing != null)
            {
                _pulseRing.enabled = true;
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_pulseTimer > 0f)
            {
                UpdatePulse(dt);
            }

            if (_player == null || _player.Flask == null || !_player.IsDrinkingFlask || _player.IsDead)
            {
                SetChannelVisible(false);
                return;
            }

            float progress = Mathf.Clamp01(_player.Flask.DrinkProgress);
            Vector3 center = transform.position;
            float time = Time.time;

            UpdateOuterRing(center, progress, time);
            UpdateProgressArc(center, progress, time);
        }

        void UpdateOuterRing(Vector3 center, float progress, float time)
        {
            if (_outerRing == null)
            {
                return;
            }

            _outerRing.enabled = true;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 7.5f);
            float radius = RingRadius + 0.025f * pulse;
            float width = Mathf.Lerp(0.055f, 0.085f, progress);
            _outerRing.startWidth = width;
            _outerRing.endWidth = width;

            Color tint = Color.Lerp(WarmGold, BrightEmerald, progress * 0.65f);
            float alpha = Mathf.Lerp(0.42f, 0.78f, progress);
            _colorKeys2[0] = new GradientColorKey(tint, 0f);
            _colorKeys2[1] = new GradientColorKey(WarmGold, 1f);
            _alphaKeys2[0] = new GradientAlphaKey(alpha, 0f);
            _alphaKeys2[1] = new GradientAlphaKey(alpha, 1f);
            _outerGradient.SetKeys(_colorKeys2, _alphaKeys2);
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

        void UpdateProgressArc(Vector3 center, float progress, float time)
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

            float shimmer = 0.90f + 0.10f * Mathf.Sin(time * 12f);
            float width = Mathf.Lerp(0.085f, 0.145f, progress) * shimmer;
            _progressArc.startWidth = width;
            _progressArc.endWidth = width * 1.15f;

            _colorKeys3[0] = new GradientColorKey(WarmGold, 0f);
            _colorKeys3[1] = new GradientColorKey(Color.Lerp(WarmGold, BrightEmerald, 0.45f + 0.55f * progress), 0.72f);
            _colorKeys3[2] = new GradientColorKey(TipIvory, 1f);
            float alpha = Mathf.Lerp(0.78f, 0.98f, progress);
            _alphaKeys2[0] = new GradientAlphaKey(alpha * 0.88f, 0f);
            _alphaKeys2[1] = new GradientAlphaKey(alpha, 1f);
            _arcGradient.SetKeys(_colorKeys3, _alphaKeys2);
            _progressArc.colorGradient = _arcGradient;

            float innerRadius = RingRadius * InnerRadiusScale;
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

        void UpdatePulse(float dt)
        {
            _pulseTimer = Mathf.Max(0f, _pulseTimer - dt);
            if (_pulseRing == null)
            {
                return;
            }

            if (_pulseTimer <= 0f)
            {
                _pulseRing.enabled = false;
                return;
            }

            float t = 1f - _pulseTimer / PulseDuration;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float radius = Mathf.Lerp(RingRadius, RingRadius * 2.15f, eased);
            float width = Mathf.Lerp(0.18f, 0.02f, t);
            float alpha = (1f - t) * 0.92f;

            _pulseRing.enabled = true;
            _pulseRing.startWidth = width;
            _pulseRing.endWidth = width;

            _colorKeys2[0] = new GradientColorKey(TipIvory, 0f);
            _colorKeys2[1] = new GradientColorKey(BrightEmerald, 1f);
            _alphaKeys2[0] = new GradientAlphaKey(alpha, 0f);
            _alphaKeys2[1] = new GradientAlphaKey(alpha, 1f);
            _pulseGradient.SetKeys(_colorKeys2, _alphaKeys2);
            _pulseRing.colorGradient = _pulseGradient;

            float y = _pulseCenter.y + GroundClearance + 0.03f + eased * 0.18f;
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                _pulseRing.SetPosition(i, new Vector3(
                    _pulseCenter.x + Mathf.Sin(angle) * radius,
                    y,
                    _pulseCenter.z + Mathf.Cos(angle) * radius));
            }
        }

        void SetChannelVisible(bool visible)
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

            _lineMaterial = new Material(shader)
            {
                name = "FlaskChannelRingLine",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };

            _root = new GameObject("Flask Channel Ring VFX").transform;
            _root.SetParent(transform, false);

            _outerRing = CreateRing("Outer Guide", loop: true, RingSegments, _lineMaterial);
            _progressArc = CreateRing("Progress Arc", loop: false, RingSegments + 1, _lineMaterial);
            _progressArc.numCapVertices = 4;
            _pulseRing = CreateRing("Complete Pulse", loop: true, RingSegments, _lineMaterial);

            _outerRing.enabled = false;
            _progressArc.enabled = false;
            _pulseRing.enabled = false;
        }

        LineRenderer CreateRing(string childName, bool loop, int pointCount, Material material)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(_root, false);
            var line = go.AddComponent<LineRenderer>();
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

        void OnDestroy()
        {
            if (_lineMaterial != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_lineMaterial);
                }
                else
                {
                    DestroyImmediate(_lineMaterial);
                }
            }
        }
    }
}
