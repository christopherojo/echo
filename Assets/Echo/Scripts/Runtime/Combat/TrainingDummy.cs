using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Stationary target for testing attacks. Has no health; it counts hits and reacts with a flash, a wobble away from
    /// the hit, a brief freeze for hit stop and a floating damage number.
    /// </summary>
    public sealed class TrainingDummy : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color[] StepColors = { Color.white, new Color(1f, 0.9f, 0.4f), new Color(1f, 0.45f, 0.3f) };

        [Tooltip("Pivot at the dummy's base that tilts on hit.")]
        [SerializeField] Transform _visual;

        [Tooltip("Peak tilt on hit (degrees).")]
        [SerializeField] float _wobbleAngle = 20f;

        [Tooltip("How long the wobble lasts (s).")]
        [SerializeField] float _wobbleDuration = 0.45f;

        [Tooltip("How long the dummy flashes white (s).")]
        [SerializeField] float _flashDuration = 0.08f;

        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Vector3 _wobbleAxis = Vector3.right;
        float _wobbleTimer;
        float _flashTimer;
        float _hitStopTimer;

        public int HitCount { get; private set; }

        /// <summary>0-based combo step of the most recent hit; -1 before any hit.</summary>
        public int LastStepIndex { get; private set; } = -1;

        /// <summary>Kind of attack of the most recent hit; None before any hit.</summary>
        public AttackKind LastKind { get; private set; }

        public void ReceiveHit(in HitInfo hit)
        {
            HitCount++;
            LastStepIndex = hit.StepIndex;
            LastKind = hit.Kind;
            _wobbleAxis = Vector3.Cross(Vector3.up, hit.Direction).normalized;
            if (_wobbleAxis.sqrMagnitude < 1e-6f)
            {
                _wobbleAxis = Vector3.right;
            }

            _wobbleTimer = _wobbleDuration;
            _flashTimer = _flashDuration;
            _hitStopTimer = hit.HitStop;
            SetFlash(true);

            Color color = ColorFor(hit);
            FloatingText.Spawn(transform.position + Vector3.up * 2.2f, Mathf.RoundToInt(hit.Damage).ToString(), color);
        }

        static Color ColorFor(in HitInfo hit)
        {
            switch (hit.Kind)
            {
                case AttackKind.Heavy: return new Color(1f, 0.25f, 0.2f);
                case AttackKind.Aerial: return new Color(0.45f, 0.85f, 1f);
                case AttackKind.Dash: return new Color(0.55f, 1f, 0.5f);
                default: return StepColors[Mathf.Clamp(hit.StepIndex, 0, StepColors.Length - 1)];
            }
        }

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f)
                {
                    SetFlash(false);
                }
            }

            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= dt;
                return;
            }

            if (_visual == null || _wobbleTimer <= 0f)
            {
                return;
            }

            _wobbleTimer = Mathf.Max(0f, _wobbleTimer - dt);
            float t = 1f - _wobbleTimer / _wobbleDuration;
            // Damped spring: tilts away from the hit, rocks back once, settles.
            float angle = _wobbleAngle * Mathf.Cos(t * Mathf.PI * 2.5f) * (1f - t);
            _visual.localRotation = Quaternion.AngleAxis(angle, transform.InverseTransformDirection(_wobbleAxis));
        }

        void SetFlash(bool on)
        {
            foreach (Renderer meshRenderer in _renderers)
            {
                if (on)
                {
                    _block.SetColor(BaseColorId, Color.white);
                    meshRenderer.SetPropertyBlock(_block);
                }
                else
                {
                    meshRenderer.SetPropertyBlock(null);
                }
            }
        }
    }
}
