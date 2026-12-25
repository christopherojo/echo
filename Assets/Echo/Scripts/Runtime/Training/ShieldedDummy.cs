using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A practice target behind a shield that keeps turning to the nearest player. Get a blow in from behind (an echo's, or a
    /// partner's), or break the shield with heavy ones. The dummy inside takes the blows that get past it.
    /// </summary>
    public sealed class ShieldedDummy : MonoBehaviour, IHittable
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingDummy _dummy;
        [SerializeField] ShieldConfig _config;
        [SerializeField] Transform _shield;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("It only turns to players this close (m).")]
        [SerializeField] float _noticeRange = 7f;

        static readonly Color ShieldColor = new Color(0.2f, 0.32f, 0.6f);
        static readonly Color ShieldChip = new Color(0.55f, 0.65f, 0.9f);

        ShieldGuard _guard;

        public ShieldGuard Guard => _guard;
        public int Blocked { get; private set; }

        /// <summary>Blows that got past the shield.</summary>
        public int Landed => _dummy.HitCount;

        Vector2 Facing => new Vector2(transform.forward.x, transform.forward.z);

        void Awake()
        {
            _guard = new ShieldGuard(_config);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            int heavyPower = hit.IsHeavy ? (hit.IsChargedHeavy ? 2 : 1) : 0;
            GuardResult result = _guard.Take(Facing, new Vector2(hit.Direction.x, hit.Direction.z), heavyPower);
            if (result == GuardResult.Through)
            {
                return _dummy.ReceiveHit(hit);
            }

            Blocked++;
            bool broken = result == GuardResult.Broken;
            FloatingText.Spawn(transform.position + Vector3.up * 2.2f,
                broken ? "BREAK!" : result == GuardResult.Cracked ? $"crack {_guard.Cracks}/{_config.HeaviesToBreak}" : "blocked",
                result == GuardResult.Blocked ? new Color(0.75f, 0.75f, 0.75f) : new Color(1f, 0.85f, 0.3f));
            if (result != GuardResult.Blocked)
            {
                Vector3 hitPos = _shield != null ? _shield.position : transform.position + Vector3.up * 1.1f;
                if (_debrisMaterial != null)
                {
                    ShardBurst.Spawn(_debrisMaterial, hitPos, transform.forward + Vector3.up * 0.4f, ShieldColor, ShieldChip,
                        broken ? 26 : 8, broken ? 7f : 4.5f, broken ? 0.3f : 0.16f);
                }

                if (broken)
                {
                    CombatImpactVfx.SpawnGuardBreak(hitPos, hit.Direction, playAudio: true);
                    CameraShake.Add(0.38f);
                }
            }

            return false;
        }

        void Update()
        {
            _guard.Tick(Time.deltaTime);
            _shield.gameObject.SetActive(!_guard.IsBroken);
            // Each crack knocks it further askew.
            _shield.localRotation = Quaternion.Euler(0f, 0f, -14f * _guard.Cracks);
            if (_guard.IsBroken)
            {
                return;
            }

            Vector2 nearest = Vector2.zero;
            float best = _noticeRange;
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 offset = player.transform.position - transform.position;
                var flat = new Vector2(offset.x, offset.z);
                if (!player.IsDead && flat.magnitude < best)
                {
                    best = flat.magnitude;
                    nearest = flat;
                }
            }

            if (nearest != Vector2.zero)
            {
                Vector2 facing = EnemySenses.TurnToward(Facing, nearest, _config.TurnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y));
            }
        }
    }
}
