using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// The Hookhand's throw: its hook flies out along a line on a chain, hurts whoever it meets on the way out, and is hauled
    /// back harmlessly. Parry it and the chain goes the other way: the thrower comes flying to you.
    /// </summary>
    public sealed partial class Enemy
    {
        // Hauled in over this share of its recovery; when something interrupts it, it is back this fast (m/s).
        const float HaulShare = 0.55f;
        const float SnapBack = 38f;

        /// <summary>A parried thrower lands this far from whoever parried (m).</summary>
        const float YankShort = 1.5f;

        /// <summary>Whoever it catches lands this far from it (m).</summary>
        const float HaulShort = 1.8f;

        /// <summary>It aims no steeper than this, up or down (degrees).</summary>
        const float SteepestCast = 25f;

        [Tooltip("Casters only: what it throws, held in its hand.")]
        [SerializeField] Transform _hook;

        [Tooltip("Casters only: one link of the chain, about 0.13 m long, lying along Z.")]
        [SerializeField] Mesh _link;
        [SerializeField] Material _linkMaterial;

        HookChain _chain;
        Vector3 _castFrom;
        Vector3 _castWay;
        float _castLength;
        float _castBefore;
        int _castId;

        /// <summary>Where the thrown hook is now; its hand when it holds it.</summary>
        public Vector3 HookPosition => _chain != null && _chain.IsOut ? _chain.Tip : _hook != null ? _hook.position : transform.position;
        public bool IsHookOut => _chain != null && _chain.IsOut;

        void CreateChain()
        {
            if (_hook != null && _link != null)
            {
                _chain = new HookChain(transform, _hook, _link, _linkMaterial);
            }
        }

        /// <summary>One tick of the hook on its way out.</summary>
        void Cast(in MeleeAttack attack)
        {
            var config = (MeleeEnemyConfig)_config;
            if (_castId != _melee.AttackId)
            {
                _castId = _melee.AttackId;
                Aim(attack, config);
            }

            float gone = Mathf.Min(_castLength, attack.StepDistance * _melee.StrikeProgress);
            Vector3 from = _castFrom + _castWay * _castBefore, tip = _castFrom + _castWay * gone;
            _castBefore = gone;
            _chain?.Fly(tip);

            int count = Physics.OverlapCapsuleNonAlloc(from, tip, config.CastRadius, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                // A hook hauls them right up to its thrower, however far that is.
                Vector3 level = Vector3.ProjectOnPlane(_castWay, Vector3.up).normalized;
                float far = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up).magnitude;
                float speed = config.Hooks ? Mathf.Min(attack.PlayerKnockbackSpeed, player.SpeedToSend(far - HaulShort)) : attack.PlayerKnockbackSpeed;
                _yankedBy = player;
                player.ReceiveHit(new IncomingHit(attack.Damage, config.Hooks ? -level : level, speed,
                    parryable: true, parried: OnParried, drags: config.Hooks));
                _yankedBy = null;
                if (_melee.State == MeleeState.Stagger)
                {
                    return;
                }
            }
        }

        PlayerController _yankedBy;

        void Aim(in MeleeAttack attack, MeleeEnemyConfig config)
        {
            // From in front of its chest, so that a wall at its shoulder doesn't stop it.
            _castFrom = transform.position + Vector3.up * 1f + transform.forward * 0.4f;
            float rise = 0f;
            if (_target != null)
            {
                Vector3 to = _target.transform.position + Vector3.up * 0.85f - _castFrom;
                rise = Mathf.Clamp(Mathf.Atan2(to.y, Mathf.Max(1f, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg, -SteepestCast, SteepestCast);
            }

            _castWay = transform.rotation * Quaternion.Euler(-rise, 0f, 0f) * Vector3.forward;
            _castLength = LaserBeam.Reach(_castFrom, _castWay, attack.StepDistance, out _);
            _castBefore = 0f;
        }

        /// <summary>Its own chain pulls it off its place, to the feet of whoever parried the hook.</summary>
        void YankIn()
        {
            if (_yankedBy == null || !_melee.IsCasting)
            {
                return;
            }

            Vector3 to = _yankedBy.transform.position - transform.position;
            to.y = 0f;
            float far = Mathf.Max(0f, to.magnitude - YankShort);
            _knockback = new Vector2(to.x, to.z).normalized * Mathf.Sqrt(2f * _config.KnockbackDeceleration * far);
        }

        /// <summary>Called after the animation has posed its hands this frame.</summary>
        void ShowChain()
        {
            if (_chain == null)
            {
                return;
            }

            if (!InHitStop && !(_melee.IsCasting && !IsDead))
            {
                bool hauls = _melee.State == MeleeState.Recover;
                _chain.Haul(hauls ? _castLength / (HaulShare * ((MeleeEnemyConfig)_config).RecoverTime) : SnapBack, Time.deltaTime);
            }

            _chain.Show();
        }
    }
}
