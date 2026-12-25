using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Broken ground: an enemy that is after somebody jumps up a ledge in its way, and drowns in deep water.</summary>
    public sealed partial class Enemy
    {
        // It looks this far ahead of its own radius, and has to find ground this much further on (m).
        const float HopReach = 0.35f;
        const float HopLanding = 0.5f;

        // It clears a ledge by this much (m).
        const float HopOver = 0.3f;

        /// <summary>It is after somebody, or was just now.</summary>
        public bool IsRoused => !IsDead && (_melee != null ? _melee.State != MeleeState.Idle
            : _ranged != null ? _ranged.State != RangedState.Idle
            : _boss != null ? _boss.State != BossState.Idle
            : ValleyIsRoused);

        /// <summary>It went into water it can't stand in.</summary>
        public void Drown()
        {
            if (!IsDead)
            {
                Health.Damage(Health.Current);
                Die();
            }
        }

        /// <summary>Moved along with the platform it stands on.</summary>
        public void Ride(Vector3 delta)
        {
            if (IsDead)
            {
                return;
            }

            if (_characterController.enabled)
            {
                _characterController.Move(delta);
            }
            else
            {
                transform.position += delta; // still arriving
            }
        }

        /// <summary>The speed upward that takes it onto the ledge in its way; 0 if there is none, or none it can jump.</summary>
        float HopSpeed(Vector2 velocity)
        {
            if (_config.HopHeight <= 0f || velocity.sqrMagnitude < 1f || !_characterController.isGrounded || !IsRoused || _melee is { IsCharging: true })
            {
                return 0f;
            }

            Vector3 way = new Vector3(velocity.x, 0f, velocity.y).normalized;
            float reach = _characterController.radius + HopReach;
            Vector3 shin = transform.position + Vector3.up * (_characterController.stepOffset + 0.1f);
            if (!Physics.Raycast(shin, way, out RaycastHit wall, reach, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                || wall.normal.y > 0.6f || wall.collider is CharacterController)
            {
                return 0f;
            }

            Vector3 over = transform.position + Vector3.up * (_config.HopHeight + 0.4f);
            Vector3 beyond = over + way * (reach + HopLanding);
            if (Physics.Linecast(over, beyond, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                || !Physics.Raycast(beyond, Vector3.down, out RaycastHit top, _config.HopHeight + 0.3f, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                || top.normal.y < 0.6f)
            {
                return 0f;
            }

            float height = top.point.y - transform.position.y;
            return height <= _characterController.stepOffset ? 0f : Mathf.Sqrt(2f * Gravity * (height + HopOver));
        }
    }
}
