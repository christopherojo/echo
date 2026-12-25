using System;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>On both players while they fight each other over the last choice: the partner's blows reach them, and can be parried.</summary>
    public sealed class DuelBody : MonoBehaviour, IHittable
    {
        PlayerController _self, _other;
        CapitalConfig _config;

        public static DuelBody Give(PlayerController self, PlayerController other, CapitalConfig config)
        {
            DuelBody body = self.gameObject.AddComponent<DuelBody>();
            body._self = self;
            body._other = other;
            body._config = config;
            return body;
        }

        public bool IsHitBy(in HitInfo hit) => hit.AttackerIndex == _other.PlayerIndex && !_self.IsDead && !_other.IsDead;

        public bool ReceiveHit(in HitInfo hit)
        {
            bool attacked = _self.IsAttacking;
            Vector3 back = -hit.Direction;
            Action parried = null;
            if (!hit.IsEcho)
            {
                parried = () => _other.ReceiveHit(new IncomingHit(_config.DuelParryDamage, back, _config.DuelPush, drags: true));
            }

            _self.ReceiveHit(new IncomingHit(hit.Damage * _config.DuelShare, hit.Direction, _config.DuelPush, true, parried, hit.IsChargedHeavy || hit.Kind == AttackKind.AerialHeavy));
            return attacked && !_self.IsAttacking;
        }
    }
}
