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

            float hitStop = _combo.HitboxKind == AttackKind.Heavy ? _config.HeavyHitStopDuration : _config.HitStopDuration;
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
                target.ReceiveHit(new HitInfo(step.Damage, _combo.HitboxKind, _combo.HitboxStepIndex, direction.normalized, hitStop));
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

            float yaw = SwordRestYaw;
            AttackStep step = _combo.CurrentStep;
            if (step != null)
            {
                float t = _combo.Elapsed;
                switch (_combo.Phase)
                {
                    case AttackPhase.Startup:
                        yaw = Mathf.Lerp(SwordRestYaw, step.SwingStartYaw, step.Startup > 0f ? t / step.Startup : 1f);
                        break;
                    case AttackPhase.Active:
                        yaw = Mathf.Lerp(step.SwingStartYaw, step.SwingEndYaw, (t - step.Startup) / step.Active);
                        break;
                    case AttackPhase.Recovery:
                        yaw = Mathf.Lerp(step.SwingEndYaw, SwordRestYaw, step.Recovery > 0f ? (t - step.ActiveEnd) / step.Recovery : 1f);
                        break;
                }
            }

            _swordPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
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
