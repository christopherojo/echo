using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Clockhorn Ram and its echo do together, from the second part of the fight on (N411). The first time it steps out of the
    /// ram before everybody's eyes, and they run side by side. After that it runs beside the ram, or the ram's own line back, or from
    /// where a run of this fight began, while the ram stamps. It only repeats runs that were. The two never reach the same player at
    /// the same moment: whichever of them hasn't begun its blow yet waits a little longer.
    /// </summary>
    public sealed partial class RamBrain
    {
        enum EchoMove
        {
            None,
            Beside,
            Back,
            Again,
        }

        /// <summary>As it bellows, its echo steps out after so long (s).</summary>
        const float PartsAt = 0.35f;

        /// <summary>Between a blow of the ram's and one of its echo's at the same player there is at least this long (s); for that it waits no longer than so (s).</summary>
        const float Apart = 0.4f, WaitsMost = 1.2f;

        /// <summary>It does the same thing twice running only if nothing else has come up for this long (s).</summary>
        const float SameAfter = 3f;

        const int Remembers = 8;

        readonly List<Vector2> _ran = new List<Vector2>();
        EchoMove _echoCue;
        EchoMove _echoDid;
        Vector2 _lineFrom;
        float _echoRest;
        float _echoWaited;
        bool _parted;

        public RamEcho Echo { get; }

        /// <summary>
        /// Set by the owner as the fight begins: how often it does what isn't simply an attack (<see cref="Session.Difficulty.BossTricks"/>).
        /// 0: no echo, and no blow is held back.
        /// </summary>
        public float Tricks { get; set; }

        /// <summary>From now on an echo of it is in the fight.</summary>
        public bool HasEcho => Tricks > 0f && _done > 0;

        void ForgetEcho()
        {
            Echo.Break();
            _ran.Clear();
            _echoCue = _echoDid = EchoMove.None;
            _echoRest = _echoWaited = 0f;
            _parted = false;
        }

        /// <summary>Where one of its runs began: from there its echo can run again.</summary>
        void Remember()
        {
            _lineFrom = Position;
            _ran.Add(Position);
            if (_ran.Count > Remembers)
            {
                _ran.RemoveAt(0);
            }
        }

        /// <summary>It bellows, its echo steps out beside it, and they run together.</summary>
        void TickPart(float dt, IReadOnlyList<BossTarget> players)
        {
            Turn(Aim(players) - Position, 160f, dt);
            if (Passed(PartsAt, dt))
            {
                _parted = true;
                _events.Add(new RamEvent(RamEventKind.EchoParted, Position));
                StandBeside(players);
            }

            if (PhaseTime >= _config.PartTime)
            {
                Wind();
            }
        }

        void TickEcho(float dt, IReadOnlyList<BossTarget> players)
        {
            bool waits = Echo.State == RamEchoState.Stands && float.IsInfinity(Echo.Left);
            if (waits && Phase == RamPhase.Drive)
            {
                Echo.RunIn(_config.EchoLag);
            }
            else if (waits && (Phase == RamPhase.Stamp || Phase == RamPhase.Kick))
            {
                Echo.RunIn(_config.EchoStamp); // somebody made the ram think better of it, but not its echo
            }
            else if (waits && Phase != RamPhase.Part && Phase != RamPhase.Wind)
            {
                SendEchoAway();
            }

            if (_echoCue != EchoMove.None)
            {
                Join(_echoCue, players);
                _echoCue = EchoMove.None;
            }

            if (Echo.State == RamEchoState.Away)
            {
                _echoRest -= dt;
                return;
            }

            if (Echo.State == RamEchoState.Stands && Echo.Left <= RamEcho.ClickBefore + dt && _echoWaited < WaitsMost && Collide(players))
            {
                _echoWaited += dt;
                Echo.RunIn(Echo.Left + dt);
            }

            Echo.Tick(dt, players, Find(players, Echo.Hunts, out BossTarget prey) ? Soon(prey) : (Vector2?)null, _hits, _events);
        }

        /// <summary>The ram has begun something its echo can join in, if it is rested.</summary>
        void Join(EchoMove move, IReadOnlyList<BossTarget> players)
        {
            if (!HasEcho || !_parted || Echo.State != RamEchoState.Away || _echoRest > (move == _echoDid ? -SameAfter : 0f))
            {
                return;
            }

            switch (move)
            {
                case EchoMove.Beside:
                    StandBeside(players);
                    break;
                case EchoMove.Back:
                    RunBack();
                    break;
                default:
                    RunAgain(players);
                    break;
            }
        }

        /// <summary>On the far side from whom it is after, so that their lines cross. It runs shortly after the ram.</summary>
        void StandBeside(IReadOnlyList<BossTarget> players)
        {
            int prey = Another(players, out Vector2 at);
            Vector2 right = new Vector2(Forward.y, -Forward.x), beside = right * (Vector2.Dot(at - Position, right) >= 0f ? -_config.EchoAside : _config.EchoAside);
            if ((Position + beside - _court.Middle).magnitude > _court.Radius - _config.EdgeKeep)
            {
                beside = -beside;
            }

            Stand(EchoMove.Beside, Position, _court.KeepOut(Position + beside, _config.BodyRadius, _config.EdgeKeep), Heading, float.PositiveInfinity, prey);
        }

        /// <summary>The ram's run is over, and its echo runs the same line back from its far end.</summary>
        void RunBack()
        {
            float beyond = Mathf.Min(BrakeWay + _config.EchoBeyond, _court.ToEdge(Position, Forward, _config.EdgeKeep));
            if (beyond < BrakeWay + 1f || _court.Ahead(Position, Forward, _config.EchoHalfWidth, beyond + _config.BodyRadius, out _) >= 0)
            {
                return;
            }

            Vector2 end = Position + Forward * beyond;
            Stand(EchoMove.Back, Position, end, Heading + 180f, _config.EchoBack, room: (end - _lineFrom).magnitude);
        }

        /// <summary>From where a run of this fight began, with nothing in between, while the ram stamps.</summary>
        void RunAgain(IReadOnlyList<BossTarget> players)
        {
            int prey = Another(players, out Vector2 at);
            Vector2 from = default;
            float least = float.MaxValue;
            foreach (Vector2 start in _ran)
            {
                float far = (at - start).magnitude;
                bool free = !_court.Between(start, at) && (_court.KeepOut(start, _config.BodyRadius, _config.EdgeKeep) - start).sqrMagnitude < 0.01f;
                if (free && far >= _config.EchoLeast && far < least)
                {
                    least = far;
                    from = start;
                }
            }

            if (prey >= 0 && least < float.MaxValue)
            {
                Stand(EchoMove.Again, from, from, Toward(at - from), _config.EchoStamp, prey);
            }
        }

        void Stand(EchoMove move, Vector2 from, Vector2 at, float heading, float wait, int hunts = -1, float room = 0f)
        {
            _echoDid = move;
            _echoWaited = 0f;
            _echoRest = _done >= _config.Stages.Length ? _config.EchoRestLate : _config.EchoRest;
            Echo.Stand(from, at, heading, wait, hunts, room);
        }

        /// <summary>Whom its echo goes for: somebody the ram is not after, if there is one.</summary>
        int Another(IReadOnlyList<BossTarget> players, out Vector2 at)
        {
            int id = -1;
            at = Position + Forward;
            if (_standing > 2 && _prey.LeftAlone(players, Position, out BossTarget next, but: _targetId))
            {
                at = Flat(next.Position);
                return next.Id;
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && (id < 0 || id == _targetId))
                {
                    id = player.Id;
                    at = Flat(player.Position);
                }
            }

            return id;
        }

        /// <summary>The ram and its echo would reach somebody at about the same moment.</summary>
        bool Collide(IReadOnlyList<BossTarget> players)
        {
            foreach (BossTarget player in players)
            {
                float echo = player.Alive ? Echo.TimeTo(Flat(player.Position)) : -1f;
                if (echo >= 0f && (Meets(TimeToHeavy(player.Position), echo) || Meets(TimeToHorns(player.Position), echo) || Meets(TimeToSecond(Flat(player.Position)), echo)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The second blow of its stamp or its sweep, which comes to those who stand near it whatever the first one did; -1 for none.</summary>
        float TimeToSecond(Vector2 at)
        {
            float second = Phase == RamPhase.Sweep ? (Swings[1].x + Swings[1].y) * 0.5f + _hang : Phase == RamPhase.Stamp && _doubled ? SecondStamp : -1f;
            return (at - Position).magnitude < _config.StampAhead + _config.StampRadius && second > PhaseTime ? second - PhaseTime : -1f;
        }

        /// <summary>Its echo is on its way to whom it is after: it lets that go by before it begins anything itself.</summary>
        bool EchoIsFirst(IReadOnlyList<BossTarget> players) => Find(players, out BossTarget target) && Echo.TimeTo(Flat(target.Position)) >= 0f;

        static bool Meets(float ram, float echo) => ram >= 0f && Mathf.Abs(ram - echo) < Apart;

        /// <summary>It goes out without having run, and may come again at the next chance.</summary>
        void SendEchoAway()
        {
            if (Echo.State == RamEchoState.Stands)
            {
                _echoRest = 0f;
                _echoDid = EchoMove.None;
            }

            Echo.Leave();
        }

        /// <summary>What fells the ram takes its echo with it.</summary>
        void BreakEcho()
        {
            if (Echo.Break())
            {
                _told.Add(new RamEvent(RamEventKind.EchoBroke, Echo.Position, -1));
            }
        }

        /// <summary>An echo of one of the players has struck its echo to pieces (N427): it catches nobody any more.</summary>
        public void EchoStruck() => Echo.Break();
    }
}
