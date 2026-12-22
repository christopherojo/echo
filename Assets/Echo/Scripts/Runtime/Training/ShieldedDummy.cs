using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A practice target behind a shield that keeps turning to the nearest player, so only a blow from behind counts: an
    /// echo's, or a partner's. The dummy inside takes the blows that get past the shield.
    /// </summary>
    public sealed class ShieldedDummy : MonoBehaviour, IHittable
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingDummy _dummy;

        [Tooltip("How fast it turns (degrees per second).")]
        [SerializeField] float _turnSpeed = 150f;

        [Tooltip("Whole angle the shield covers (degrees).")]
        [SerializeField] float _cover = 160f;

        [Tooltip("It only turns to players this close (m).")]
        [SerializeField] float _noticeRange = 7f;

        public int Blocked { get; private set; }

        /// <summary>Blows that got past the shield.</summary>
        public int Landed => _dummy.HitCount;

        Vector2 Facing => new Vector2(transform.forward.x, transform.forward.z);

        public bool ReceiveHit(in HitInfo hit)
        {
            if (FacingGuard.Stops(Facing, new Vector2(hit.Direction.x, hit.Direction.z), _cover))
            {
                Blocked++;
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "blocked", new Color(0.75f, 0.75f, 0.75f));
                return false;
            }

            return _dummy.ReceiveHit(hit);
        }

        void Update()
        {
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
                Vector2 facing = EnemySenses.TurnToward(Facing, nearest, _turnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.y));
            }
        }
    }
}
