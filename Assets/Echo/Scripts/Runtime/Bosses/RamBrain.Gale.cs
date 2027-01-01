using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Clockhorn Ram's wind (N411): its horns spin up like the wheels of a clock and draw everybody in, then they let go, and a
    /// blast of snow throws whoever is near away from it. One runs from it, rolls through the blast, or stands behind a wall.
    /// </summary>
    public sealed partial class RamBrain
    {
        /// <summary>It draws nobody closer than this (m), and pushes nobody nearer to the court's edge than that (m).</summary>
        const float DrawnTo = 2.6f, FromEdge = 1.4f;

        float _galeRest;

        /// <summary>How hard it draws now, 0 to 1.</summary>
        public float Draws => Phase == RamPhase.Gale && PhaseTime < _config.GaleAt ? Mathf.Clamp01((PhaseTime - _config.GaleFrom) / _config.GaleRise) : 0f;

        /// <summary>How hard the blast still pushes, 1 to 0.</summary>
        public float Throws => Phase == RamPhase.Gale && PhaseTime >= _config.GaleAt ? Mathf.Clamp01(1f - (PhaseTime - _config.GaleAt) / _config.GaleThrowTime) : 0f;

        void ForgetGale() => _galeRest = 0f;

        void Gale()
        {
            Count(RamAttack.Gale);
            _near.Clear();
            _temper.Clear();
            _speed = 0f;
            _events.Add(new RamEvent(RamEventKind.GaleRises, Position));
            Enter(RamPhase.Gale);
        }

        void TickGale(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < _config.GaleAt && Find(players, out BossTarget target))
            {
                Turn(Flat(target.Position) - Position, 90f, dt);
            }

            if (Passed(_config.GaleAt, dt))
            {
                _events.Add(new RamEvent(RamEventKind.Blast, Position));
                foreach (BossTarget player in players)
                {
                    Vector2 at = Flat(player.Position), off = at - Position;
                    if (player.Alive && Blasts(at))
                    {
                        _hits.Add(new RamHit(player.Id, RamBlow.Blast, off.sqrMagnitude > 0.01f ? off.normalized : Forward));
                    }
                }
            }

            if (PhaseTime >= _config.GaleAt + _config.GaleEnd)
            {
                _galeRest = _config.GaleRest;
                Over(players);
            }
        }

        bool Blasts(Vector2 at) => (at - Position).magnitude < _config.GaleRadius && !_court.Between(Position, at);

        /// <summary>How fast its wind moves somebody who stands there (m/s): in, then out. Nobody in the lee of a wall, and nobody over the edge.</summary>
        public Vector2 Drift(Vector2 at)
        {
            Vector2 off = at - Position;
            float far = off.magnitude;
            if (Draws <= 0f && Throws <= 0f || far < 0.01f || _court.Between(Position, at))
            {
                return Vector2.zero;
            }

            if (Draws > 0f)
            {
                return off / -far * (_config.GalePull * Draws * Mathf.Clamp01(far - DrawnTo));
            }

            float room = _court.Radius - FromEdge - (at - _court.Middle).magnitude;
            return off / far * (_config.GaleThrow * Throws * Mathf.Clamp01(room));
        }
    }
}
