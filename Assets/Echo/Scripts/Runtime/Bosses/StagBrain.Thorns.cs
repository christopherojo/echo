using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What the earth does for the Belfry Stag, and whom it answers with it.</summary>
    public sealed partial class StagBrain
    {
        /// <summary>When its rack is in the earth and that begins to heave, and when it comes up again and the first thorns break out (s).</summary>
        public const float SnareDown = 0.5f, SnareUp = 1.1f;

        /// <summary>The rack is this far before it when it goes through the earth (m).</summary>
        const float RipsAt = 3.4f;

        /// <summary>So many ways out of a ring it looks at.</summary>
        const int Ways = 16;

        readonly HashSet<int> _drinking = new HashSet<int>();
        int _minded = -1;
        bool _guards;
        bool _leaves;

        // ---- Sow ----------------------------------------------------------------------------------------------------------------

        void Sow()
        {
            Begin(StagAttack.Sow, StagPhase.Rake);
            _twice = _done > 0;
            _digs = false;
            _holds = 0f;
        }

        /// <summary>As its rack passes before it, the earth breaks open there. The second swing is for somebody else, if there is one.</summary>
        void Rip(float dt, IReadOnlyList<BossTarget> players)
        {
            for (int i = 0; i < SwingsNow; i++)
            {
                if (Passed(StagSwing.When(i, 0f), dt))
                {
                    Furrow(Find(players, out BossTarget target) ? target : default);
                    if (Pressure > 0 && Another(players, 0, out BossTarget other))
                    {
                        Furrow(other);
                    }

                    Next(players);
                }
            }

            void Furrow(BossTarget one)
            {
                Vector2 from = Position + Forward * RipsAt;
                float way = one.Alive ? Mathf.MoveTowardsAngle(Heading, Toward(Flat(one.Position) - from), 50f) : Heading;
                _thorns.Sow(from, Way(way), one.Alive ? one.Id : -1);
                _events.Add(new StagEvent(StagEventKind.Sown, from));
            }
        }

        // ---- Snare --------------------------------------------------------------------------------------------------------------

        void Snare() => Begin(StagAttack.Snare, StagPhase.Snare);

        void TickSnare(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < SnareDown)
            {
                Turn(Aim(players, 0f) - Position, 300f, dt);
            }

            if (Passed(SnareDown, dt))
            {
                _events.Add(new StagEvent(StagEventKind.Dug, Position + Forward * RipsAt));
                Vector2 centre = _court.Inside(Aim(players, _config.SnareLead), _config.SnareRadius * 0.75f);
                _going.TryGetValue(_targetId, out Vector2 going);
                _thorns.Close(centre, WayOut(centre, going));
            }

            if (Passed(SnareUp, dt))
            {
                _events.Add(new StagEvent(StagEventKind.Heaved, Position + Forward * RipsAt));
            }

            if (PhaseTime >= SnareUp && PhaseTime - dt < SnareUp + TossTo - TossFrom)
            {
                Heave(players);
            }

            Over(SnareUp + TossTime - TossFrom, players);
        }

        /// <summary>
        /// Where the ring leaves its gap: never against the court's edge, a post or a hedge. If there is a choice, not the way they are running
        /// anyway, and to the side of the stag's own line.
        /// </summary>
        Vector2 WayOut(Vector2 centre, Vector2 going)
        {
            Vector2 line = (centre - Position).normalized, best = (_court.Middle - centre).normalized;
            float least = float.MaxValue;
            for (int i = 0; i < Ways; i++)
            {
                Vector2 way = Way(i * 360f / Ways), beyond = centre + way * (_config.SnareRadius + 1.4f);
                float cost = Vector2.Dot(way, Vector2.ClampMagnitude(going / 5f, 1f)) + Mathf.Abs(Vector2.Dot(way, line)) * 0.6f;
                cost += (beyond - _court.Middle).magnitude > _court.Radius - 0.6f ? 10f : 0f;
                cost += _thorns.HedgeNear(beyond, 1.8f) || _thorns.HedgeNear(centre + way * _config.SnareRadius, 1.6f) ? 5f : 0f;
                for (int post = 0; post < _court.Posts; post++)
                {
                    cost += _court.IsStanding(post) && (_court.Post(post) - centre - way * _config.SnareRadius).magnitude < _court.PostRadius + 1.4f ? 5f : 0f;
                }

                if (cost < least)
                {
                    least = cost;
                    best = way;
                }
            }

            return best;
        }

        // ---- Its rack comes up from below ---------------------------------------------------------------------------------------

        /// <summary>They stand where its rack comes up, or over its neck.</summary>
        bool IsOverItsRack(Vector2 at)
        {
            Vector2 off = at - Position;
            float along = Vector2.Dot(off, Forward);
            return along > -_config.BodyBack && along < _config.TossReach && Mathf.Abs(off.x * Forward.y - off.y * Forward.x) < _config.TossHalfWidth;
        }

        void Heave(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 at = Flat(player.Position), off = at - Position;
                if (player.Alive && IsOverItsRack(at) && _struck.Add(player.Id))
                {
                    _hits.Add(new StagHit(player.Id, StagBlow.Toss, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                }
            }
        }

        // ---- Whoever drinks -----------------------------------------------------------------------------------------------------

        /// <summary>Somebody puts a flask to their lips: it makes up its mind once whether it minds.</summary>
        void Mind(BossTarget player, float far)
        {
            if (!player.Drinking || !player.Alive)
            {
                _drinking.Remove(player.Id);
                _minded = _minded == player.Id ? -1 : _minded;
            }
            else if (_drinking.Add(player.Id) && far < _config.DrinkReach && _rng.NextDouble() < _config.DrinkChance)
            {
                _minded = player.Id;
            }
        }

        /// <summary>Near it, its rack; further off a leap. Both with their whole warning: whoever began early enough is done by then.</summary>
        bool StrikesADrinker(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                Vector2 off = Flat(player.Position) - Position;
                bool near = off.magnitude < _config.RakeReach - 0.4f && Vector2.Angle(Forward, off) < 50f;
                if (player.Id != _minded || !near && off.magnitude <= 4f)
                {
                    continue;
                }

                _minded = -1;
                _targetId = player.Id;
                if (near)
                {
                    Rake();
                }
                else
                {
                    Leap();
                }

                return true;
            }

            return false;
        }
    }
}
