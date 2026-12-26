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
    /// parried. A blow looks and throws them back as an enemy's does, but what it costs is counted by the <see cref="DuelBout"/>. A parry costs
    /// nobody anything: it leaves whoever struck open for a moment.
    /// </summary>
    public sealed class DuelBody : MonoBehaviour, IHittable
    {
        static readonly Color Red = new Color(1f, 0.3f, 0.3f);

        PlayerController _self, _other;
        CapitalConfig _config;
        DuelBout _bout;
        int _seat;
        bool _parried;
        float _open;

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
            Action parried = () => _parried = true;
            if (!hit.IsEcho)
            {
                parried = () =>
                {
                    _parried = true;
                    if (_other != null && _other.TryGetComponent(out DuelBody other))
                    {
                        other.Open();
                    }
                };
            }

            Take(hit.Damage, hit.Direction, parried, hit.IsChargedHeavy || hit.Kind == AttackKind.AerialHeavy);
            return attacked && !_self.IsAttacking;
        }

        /// <summary>Their blow was turned away.</summary>
        void Open()
        {
            _open = _config.DuelParryOpens;
            Reel();
        }

        void Update()
        {
            _open = Mathf.Max(0f, _open - Time.deltaTime);

            // A stagger is shorter than that: the next one begins before it ends, so that there is no gap to get away in.
            if (_open > 0f && !_self.IsDead && !_self.IsThrown && _self.Life.StunLeft < 0.1f)
            {
                Reel();
            }
        }

        /// <summary>They stagger, hurt by nothing, and without the shelter that a stagger from a blow leaves.</summary>
        void Reel()
        {
            _self.CutShort();
            _self.Life.EndProtection();
            _self.Life.TakeHit(0f, committed: true);
            _self.Life.EndProtection();
        }

        void Take(float damage, Vector3 direction, Action parried, bool throws)
        {
            float usual = TestingCheats.For(_self.PlayerIndex).DamageTaken, scale = TestingCheats.For(_self.PlayerIndex).EffectiveDamageTaken;
            Health health = _self.Life.Health;
            float share = DuelBout.ShareOf(_config, damage, health.Max, usual), costs = share * health.Max;

            // It never kills by itself: two blows in one frame would each find somebody dead already.
            if (health.Current <= costs + 1f)
            {
                health.Set(costs + 1f);
            }

            _parried = false;
            int before = _self.HitsTaken;
            bool untouchable = scale <= 0f;
            _self.ReceiveHit(new IncomingHit(untouchable ? costs : costs / scale, direction, _config.DuelPush, true, parried, throws));
            bool landed = _self.HitsTaken != before;
            if (!landed && untouchable && !_parried && !_self.IsRolling)
            {
                // Nothing touches somebody who can't be hurt by a cheat. Here it has to, or it would never end.
                HitResult result = _self.Life.TakeHit(costs, _self.IsAttacking, throws);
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

                // Whoever drinks has to make room for it first.
                _self.Flask?.Interrupt();
                _open = _self.IsThrown ? 0f : _open;
            }
        }
    }
}
