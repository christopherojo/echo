using System;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// On both players while they fight each other over the last choice: the partner's blows and their echoes' reach them, and can be
    /// parried. A blow looks and throws them back as an enemy's does, but what it costs is counted by the <see cref="DuelBout"/>.
    /// </summary>
    public sealed class DuelBody : MonoBehaviour, IHittable
    {
        static readonly Color Red = new Color(1f, 0.3f, 0.3f);

        PlayerController _self, _other;
        CapitalConfig _config;
        DuelBout _bout;
        int _seat;
        bool _parried;

        public static DuelBody Give(PlayerController self, int seat, PlayerController other, DuelBout bout, CapitalConfig config)
        {
            DuelBody body = self.gameObject.AddComponent<DuelBody>();
            body._self = self;
            body._seat = seat;
            body._other = other;
            body._bout = bout;
            body._config = config;
            return body;
        }

        public bool IsHitBy(in HitInfo hit) => !_bout.IsOver && _other != null && hit.AttackerIndex == _other.PlayerIndex && !_self.IsDead && !_other.IsDead;

        public bool ReceiveHit(in HitInfo hit)
        {
            bool attacked = _self.IsAttacking;
            Vector3 back = -hit.Direction;
            Action parried = () => _parried = true;
            if (!hit.IsEcho)
            {
                parried = () =>
                {
                    _parried = true;
                    if (_other != null && _other.TryGetComponent(out DuelBody other))
                    {
                        other.Take(_config.DuelParryDamage / Mathf.Max(0.01f, _config.DuelShare), back, false, null, false, true);
                    }
                };
            }

            Take(hit.Damage, hit.Direction, true, parried, hit.IsChargedHeavy || hit.Kind == AttackKind.AerialHeavy, false);
            return attacked && !_self.IsAttacking;
        }

        void Take(float damage, Vector3 direction, bool parryable, Action parried, bool throws, bool drags)
        {
            float usual = SettingsService.Current.DamageTakenOf(_self.PlayerIndex) / 100f, scale = TestingCheats.EffectiveDamageTakenFor(_self.PlayerIndex);
            Health health = _self.Life.Health;
            float share = DuelBout.ShareOf(_config, damage, health.Max, usual), costs = share * health.Max;

            // It never kills by itself: two blows in one frame would each find somebody dead already.
            if (health.Current <= costs + 1f)
            {
                health.Set(costs + 1f);
            }

            _parried = false;
            int before = _self.HitsTaken;
            bool untouchable = scale <= 0f || TestingCheats.Lucky;
            _self.ReceiveHit(new IncomingHit(untouchable ? costs : costs / scale, direction, _config.DuelPush, parryable, parried, throws, drags));
            bool landed = _self.HitsTaken != before;
            if (!landed && untouchable && !_parried && !_self.IsRolling)
            {
                // Nothing touches somebody who can't be hurt, by the settings or a cheat. Here it has to, or it would never end.
                HitResult result = _self.Life.TakeHit(costs, drags || _self.IsAttacking, throws);
                landed = result != HitResult.Ignored;
                if (landed)
                {
                    if (result != HitResult.Hurt)
                    {
                        _self.CutShort();
                    }

                    CameraShake.Add(0.3f);
                    FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(costs)}", Red);
                }
            }

            if (landed)
            {
                _bout.Hit(_seat, share);
            }
        }
    }
}
