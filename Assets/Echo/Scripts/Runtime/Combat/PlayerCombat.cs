using System.Collections.Generic;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// One player's sword: runs the <see cref="ComboState"/>, checks the swing hitbox while it is live, hits each
    /// target once per swing and animates the placeholder sword. Driven by PlayerController so it ticks in order with
    /// movement.
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        const float SwordRestYaw = 35f;

        /// <summary>How long a plunge takes to bring the raised sword down to the strike pose (s).</summary>
        const float PlungeSwingTime = 0.1f;

        [SerializeField] ComboConfig _config;

        [Tooltip("Placeholder sword pivot (at the hand). Its yaw follows the swing.")]
        [SerializeField] Transform _swordPivot;

        readonly Collider[] _overlaps = new Collider[16];
        readonly HashSet<IHittable> _hitThisSwing = new HashSet<IHittable>();
        ComboState _combo;
        int _lastSwingId = -1;

        public ComboState Combo => _combo;
        public bool IsAttacking => _combo.IsAttacking;

        void Awake()
        {
            _combo = new ComboState(_config);
        }

        /// <summary>Stops any attack at once (e.g. when the player is hit).</summary>
        public void Interrupt()
        {
            _combo.Cancel();
            UpdateSword();
        }

        /// <summary>Advances the attacks. Returns the hit-stop duration to apply if a hit landed this tick, else 0.</summary>
        public float Tick(float deltaTime, in ComboInput input)
        {
            _combo.Tick(deltaTime, input);
            if (_combo.DroppedThisTick)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.3f, "too early", new Color(0.75f, 0.75f, 0.75f));
            }

            float hitStop = 0f;
            if (_combo.HitboxLiveThisTick)
            {
                if (_combo.HitboxSwingId != _lastSwingId)
                {
                    _lastSwingId = _combo.HitboxSwingId;
                    _hitThisSwing.Clear();
                }

                hitStop = DetectHits();
            }

            UpdateSword();
            return hitStop;
        }

        float DetectHits()
        {
            AttackStep step = _combo.HitboxStep;
            Vector3 center = transform.TransformPoint(step.HitboxCenter);
            int count = Physics.OverlapBoxNonAlloc(center, step.HitboxSize * 0.5f, _overlaps, transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Collide);

            AttackKind kind = _combo.HitboxKind;
            bool heavy = kind == AttackKind.Heavy || kind == AttackKind.AerialHeavy || kind == AttackKind.DashHeavy;
            float hitStop = heavy ? _config.HeavyHitStopDuration : _config.HitStopDuration;
            bool landed = false;
            for (int i = 0; i < count; i++)
            {
                var target = _overlaps[i].GetComponentInParent<IHittable>();
                if (target == null || !_hitThisSwing.Add(target))
                {
                    continue;
                }

                Vector3 direction = transform.forward;
                direction.y = 0f;
                target.ReceiveHit(new HitInfo(step.Damage * _combo.HitboxDamageScale, _combo.HitboxKind, _combo.HitboxStepIndex, direction.normalized, hitStop));
                landed = true;
            }

            return landed ? hitStop : 0f;
        }

        void UpdateSword()
        {
            if (_swordPivot == null)
            {
                return;
            }

            _swordPivot.localRotation = SwordPose(_combo);
        }

        /// <summary>
        /// Placeholder sword pose: eased wind-up to the start pose, a fast-then-settling strike to the end pose, and an
        /// eased return to rest. A plunge brings the sword down as it starts to dive and holds it there until landing.
        /// </summary>
        static Quaternion SwordPose(ComboState combo)
        {
            Quaternion rest = Quaternion.Euler(0f, SwordRestYaw, 0f);
            AttackStep step = combo.CurrentStep;
            if (step == null)
            {
                return rest;
            }

            Quaternion start = Quaternion.Euler(step.SwingStartPitch, step.SwingStartYaw, 0f);
            Quaternion end = Quaternion.Euler(step.SwingEndPitch, step.SwingEndYaw, 0f);
            float t = combo.Elapsed;
            if (combo.IsPlunging)
            {
                return Quaternion.Slerp(start, end, EaseOut(combo.PlungeTime / PlungeSwingTime));
            }

            switch (combo.Phase)
            {
                case AttackPhase.Startup:
                    return Quaternion.Slerp(rest, start, Mathf.SmoothStep(0f, 1f, step.Startup > 0f ? t / step.Startup : 1f));
                case AttackPhase.Active:
                    if (combo.Kind == AttackKind.AerialHeavy)
                    {
                        // The smash already swung down during the dive.
                        return end;
                    }

                    return Quaternion.Slerp(start, end, EaseOut((t - step.Startup) / step.Active));
                case AttackPhase.Recovery:
                    return Quaternion.Slerp(end, rest, Mathf.SmoothStep(0f, 1f, step.Recovery > 0f ? (t - step.ActiveEnd) / step.Recovery : 1f));
                default:
                    return rest;
            }
        }

        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        void OnDrawGizmosSelected()
        {
            if (_config == null || _config.Steps == null || _config.Steps.Length == 0)
            {
                return;
            }

            AttackStep step = Application.isPlaying && _combo != null && _combo.CurrentStep != null
                ? _combo.CurrentStep
                : _config.Steps[0];
            bool live = Application.isPlaying && _combo != null && _combo.IsHitboxActive;
            Gizmos.color = live ? new Color(1f, 0.2f, 0.2f, 0.6f) : new Color(1f, 0.8f, 0.2f, 0.4f);
            Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(step.HitboxCenter), transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, step.HitboxSize);
        }
    }
}
