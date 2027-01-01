using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The echo it sends after one of the players (N349). It runs after them and strikes again and again, until they have kept out of its
    /// way for long enough or parry it. Then it goes back into the double; a parried one goes back like a blow, and leaves it open.
    /// Blades only push it away.
    /// </summary>
    public sealed partial class DoubleBrain
    {
        /// <summary>Never more of them at once, whether they wait, play, hunt, help or fight beside it: with more there is no room to move.</summary>
        const int EchoesAtOnce = 2;

        /// <summary>It sets off for its next blow from no further than this (m), and comes no nearer than the second while it gathers itself.</summary>
        const float HuntFrom = 3.4f, HuntNear = 1.7f;

        float _hunts;
        float _hunted;
        bool _caught;

        /// <summary>The echo that hunts somebody; <see cref="DoubleAct.Away"/> while there is none.</summary>
        public DoubleFighter Hunter { get; } = new DoubleFighter(isBody: false);
        public bool IsHunting => Hunter.Act != DoubleAct.Away;

        /// <summary>So much longer it hunts (s).</summary>
        public float HuntLeft => IsHunting && Hunter.Act != DoubleAct.Home ? Mathf.Max(0f, _hunted) : 0f;

        int Room => EchoesAtOnce - _planted.Count - _playing.Count - (IsHunting ? 1 : 0) - (Twin.Act != DoubleAct.Away ? 1 : 0);

        /// <summary>From the second part on, for whoever plays it hard from the first. Never while its other self fights, or while one of them has to help the other up.</summary>
        bool MaySend => Tricks > 0f && _hunts <= 0f && !IsHunting && Room > 0 && (Part >= 2 || Tricks > 1f) && !Twins && Twin.Act == DoubleAct.Away && (!Pair || Several);

        void Send()
        {
            Body.Enter(DoubleAct.Send, _config.SendTime);
            Tell(DoubleEventKind.Sends, Body);
        }

        void Sent()
        {
            Hunter.At = _ground.Inside(Body.At + Body.Forward * 0.9f);
            Hunter.Heading = Body.Heading;
            Hunter.Style = Body.Style;
            Hunter.Target = Several ? Other(Body.Target) : Body.Target;
            _hunted = _config.HunterTime + (2f * Roll() - 1f) * _config.HunterSpread;
            _caught = false;
            Gather(0.15f);
            Tell(DoubleEventKind.Hunts, Hunter);
            Go(Body, Breath);
        }

        /// <summary>Between two of its blows.</summary>
        void Gather(float breath)
        {
            Hunter.Enter(DoubleAct.Stalk);
            Hunter.Breath = breath;
            Hunter.Side = Roll() < 0.5f ? 1f : -1f;
            Hunter.Plan = HuntersMove();
        }

        /// <summary>One of the moves in its hand that can be parried: that is how one gets rid of it.</summary>
        GuardMove HuntersMove()
        {
            IReadOnlyList<GuardMove> attacks = _hands[Hunter.Style].Attacks;
            int first = _dice.Next(attacks.Count);
            for (int i = 0; i < attacks.Count; i++)
            {
                GuardMove move = attacks[(first + i) % attacks.Count];
                if (move != GuardMove.ChargedHeavy && move != GuardMove.JumpingHeavy)
                {
                    return move;
                }
            }

            return GuardMove.LightCombo;
        }

        void Hunt(float dt)
        {
            if (!IsHunting)
            {
                _hunts = Mathf.Max(0f, _hunts - dt);
                return;
            }

            Vector2 before = Hunter.At;
            Hunter.Time += dt;
            _hunted -= dt;
            if (Hunter.Act == DoubleAct.Home)
            {
                GoHome(dt);
            }
            else if (Hunter.Act == DoubleAct.Attack)
            {
                Attack(Hunter, dt);
            }
            else if (_hunted <= 0f || !Alive(Hunter.Target) && !Alive(Other(Hunter.Target)))
            {
                SendHome(caught: false);
            }
            else
            {
                Hunter.Target = Alive(Hunter.Target) ? Hunter.Target : Other(Hunter.Target);
                Chase(dt);
            }

            Hunter.At = _ground.Inside(Hunter.At);
            Hunter.Velocity = dt > 0f ? (Hunter.At - before) / dt : Vector2.zero;
        }

        void Chase(float dt)
        {
            Vector2 target = _foes[Hunter.Target].At, off = target - Hunter.At;
            float distance = off.magnitude, from = Mathf.Min(HuntFrom, _config.For(Hunter.Plan).From);
            Hunter.Breath -= dt;
            Face(Hunter, target, dt);
            if (distance > (Hunter.Breath > 0f ? HuntNear : from * 0.9f))
            {
                Vector2 there = _ground.Inside(target + _runs[Hunter.Target] * Mathf.Min(0.6f, distance / _config.HunterSpeed)) - Hunter.At;
                Hunter.At += there.normalized * Mathf.Min(_config.HunterSpeed * dt, there.magnitude);
            }
            else if (distance > 0.01f)
            {
                Hunter.At += new Vector2(off.y, -off.x) / distance * (Hunter.Side * CircleSpeed * dt);
            }

            if (Hunter.Breath > 0f || distance > from || Vector2.Angle(off, Hunter.Forward) > 35f)
            {
                return;
            }

            if (Yields(Hunter, dt))
            {
                return;
            }

            GuardMove move = Hunter.Plan;
            Hunter.Enter(DoubleAct.Attack);
            Hunter.BlowSeen = -1;
            Hunter.Stroke = new DoubleStroke(_config, move, DoubleRhythm.Plain, Hunter.Style, Hunter.Target, _config.HunterDamage, late: ComesLate(move));
            Hunter.Stroke.Begin(Hunter.At, Hunter.Heading, Hunter.Side);
            _quiet[Hunter.Target] = 0f;
            Tell(DoubleEventKind.Began, Hunter);
        }

        void SendHome(bool caught)
        {
            _caught = caught;
            Hunter.Enter(DoubleAct.Home);
            Tell(DoubleEventKind.GoesHome, Hunter);
        }

        void GoHome(float dt)
        {
            Vector2 off = Body.At - Hunter.At;
            Face(Hunter, Body.At, dt * 3f);
            Hunter.At += Vector2.ClampMagnitude(off, _config.HunterHome * dt);
            if ((Body.At - Hunter.At).magnitude > 0.7f || Body.Height > 0.3f)
            {
                return;
            }

            Hunter.Enter(DoubleAct.Away);
            _hunts = _config.HunterEvery;
            Tell(DoubleEventKind.Joined, Hunter);
            if (!_caught)
            {
                return;
            }

            Tell(DoubleEventKind.StruckByItsEcho, Body);
            if (Body.Act == DoubleAct.Open)
            {
                Body.Lasts = Mathf.Max(Body.Lasts, Body.Time + _config.HunterOpen);
            }
            else if (Body.Act != DoubleAct.Break)
            {
                _second = false;
                Open(Body, _config.HunterOpen, knocked: true);
            }
        }

        /// <summary>It is gone at once: the next part begins, or everything is over.</summary>
        void Recall()
        {
            if (IsHunting)
            {
                Tell(DoubleEventKind.Joined, Hunter);
                Hunter.Enter(DoubleAct.Away);
            }

            _hunts = _config.HunterEvery * 0.5f;
        }

        /// <summary>A blade only drives it back.</summary>
        DoubleWound PushHunter(int player, bool heavy)
        {
            if (Hunter.Act == DoubleAct.Home || !IsFighting)
            {
                return new DoubleWound(DoubleTaken.Missed, BlowRead.Ordinary, 0f);
            }

            Vector2 off = Hunter.At - _foes[player].At;
            Hunter.At = _ground.Inside(Hunter.At + (off.sqrMagnitude > 0.01f ? off.normalized : -Hunter.Forward) * (_config.HunterPushed * (heavy ? 1.6f : 1f)));
            Hunter.Breath = Mathf.Max(Hunter.Breath, 0.25f);
            return new DoubleWound(DoubleTaken.Guarded, BlowRead.Ordinary, 0f);
        }
    }
}
