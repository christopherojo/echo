using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum HarePhase
    {
        /// <summary>Waiting for the fight to start.</summary>
        Dormant,
        Idle,
        Tell,
        Leap,
        Recover,
        BackKick,
        Defeated,
    }

    public enum HareEventKind
    {
        /// <summary>Touchdown: <see cref="HareEvent.Hits"/> are the players inside the landing circle.</summary>
        Landing,
        Kick,

        /// <summary>A violet echo of this landing is waiting to repeat the impact.</summary>
        EchoPlaced,
        EchoImpact,
    }

    /// <summary>A player as the Hare sees them.</summary>
    public readonly struct HareTarget
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly bool Alive;

        public HareTarget(int id, Vector3 position, bool alive)
        {
            Id = id;
            Position = position;
            Alive = alive;
        }
    }

    public readonly struct HareEvent
    {
        public readonly HareEventKind Kind;
        public readonly Vector3 Centre;

        /// <summary>Ids of the players this resolves against, each once.</summary>
        public readonly IReadOnlyList<int> Hits;

        public HareEvent(HareEventKind kind, Vector3 centre, IReadOnlyList<int> hits)
        {
            Kind = kind;
            Centre = centre;
            Hits = hits;
        }
    }

    /// <summary>
    /// The Mill Hare's timing and decisions, engine-free. Every attempt opens with the standard leap: Idle (pick a player),
    /// Tell (the marker follows them, then locks, clamped inside the court), Leap (a parabola), one landing resolved at
    /// touchdown, then a safe Recover. Only after a recovery may it BackKick, once, at a player still close behind it,
    /// and it must leap again before another kick. Below half health every second leap leaves an echo that repeats the
    /// impact after a delay, with a longer recovery. Defeat, a wipe or a reset clears everything pending.
    /// </summary>
    public sealed class MillHareBrain
    {
        readonly MillHareConfig _config;
        readonly Vector3 _centre;
        readonly Vector3 _home;
        readonly Vector3 _homeFacing;
        readonly List<HareEvent> _events = new List<HareEvent>();

        int _targetCursor;
        int _targetId = -1;
        Vector3 _launchFrom;
        bool _echoThisLeap;
        bool _kickReady;
        int _leapsBelowHalf;
        bool _kickResolved;
        float _recoverLength;

        public MillHareBrain(MillHareConfig config, Vector3 arenaCentre, Vector3 home, Vector3 homeFacing)
        {
            _config = config;
            _centre = Flat(arenaCentre);
            _home = Flat(home);
            _homeFacing = Flat(homeFacing).normalized;
            Reset();
        }

        public HarePhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Ground position (Y 0); <see cref="Height"/> is the arc above it.</summary>
        public Vector3 Position { get; private set; }

        public float Height { get; private set; }
        public Vector3 Facing { get; private set; }

        /// <summary>Where the landing warning is drawn while <see cref="MarkerVisible"/>.</summary>
        public Vector3 MarkerCentre { get; private set; }

        public bool MarkerVisible => Phase == HarePhase.Tell || Phase == HarePhase.Leap;
        public bool TargetLocked { get; private set; }

        /// <summary>The rear wedge is drawn from the kick's start until it lands.</summary>
        public bool KickWarningVisible => Phase == HarePhase.BackKick && !_kickResolved;

        public bool EchoPending { get; private set; }
        public Vector3 EchoCentre { get; private set; }

        /// <summary>Seconds until the pending echo repeats the impact.</summary>
        public float EchoRemaining { get; private set; }

        /// <summary>Set by the owner from the Hare's health.</summary>
        public bool BelowHalf { get; set; }

        public int Leaps { get; private set; }
        public int Kicks { get; private set; }

        /// <summary>Length of the current recovery (longer after a leap that left an echo).</summary>
        public float RecoverLength => _recoverLength;

        /// <summary>Back to the start: dormant at home, nothing pending.</summary>
        public void Reset()
        {
            Phase = HarePhase.Dormant;
            PhaseTime = 0f;
            Position = _home;
            Height = 0f;
            Facing = _homeFacing;
            MarkerCentre = _home;
            TargetLocked = false;
            EchoPending = false;
            EchoRemaining = 0f;
            BelowHalf = false;
            Leaps = 0;
            Kicks = 0;
            _leapsBelowHalf = 0;
            _kickReady = false;
            _kickResolved = false;
            _echoThisLeap = false;
            _targetId = -1;
            _targetCursor = 0;
            _recoverLength = _config.RecoverDuration;
        }

        /// <summary>Starts the fight (from dormant only).</summary>
        public void Begin()
        {
            if (Phase == HarePhase.Dormant)
            {
                Enter(HarePhase.Idle);
            }
        }

        /// <summary>Ends the fight for good: nothing pending, nothing drawn, no more hits.</summary>
        public void Defeat()
        {
            EchoPending = false;
            TargetLocked = false;
            Height = 0f;
            Enter(HarePhase.Defeated);
        }

        /// <summary>Advances by <paramref name="dt"/>; returns what resolved this tick (valid until the next call).</summary>
        public IReadOnlyList<HareEvent> Tick(float dt, IReadOnlyList<HareTarget> players)
        {
            _events.Clear();
            if (Phase == HarePhase.Dormant || Phase == HarePhase.Defeated)
            {
                if (Phase == HarePhase.Defeated)
                {
                    PhaseTime += dt;
                }

                return _events;
            }

            TickEcho(dt, players);
            PhaseTime += dt;
            switch (Phase)
            {
                case HarePhase.Idle:
                    if (PhaseTime >= _config.IdlePause && PickTarget(players))
                    {
                        Enter(HarePhase.Tell);
                        TrackTarget(players);
                    }

                    break;

                case HarePhase.Tell:
                    if (!TargetLocked)
                    {
                        TrackTarget(players);
                        if (PhaseTime >= _config.LockTime)
                        {
                            TargetLocked = true;
                        }
                    }

                    if (PhaseTime >= _config.TellDuration)
                    {
                        Launch();
                    }

                    break;

                case HarePhase.Leap:
                    float t = Mathf.Clamp01(PhaseTime / _config.LeapDuration);
                    Position = Vector3.Lerp(_launchFrom, MarkerCentre, t);
                    Height = 4f * _config.LeapHeight * t * (1f - t);
                    if (PhaseTime >= _config.LeapDuration)
                    {
                        Touchdown(players);
                    }

                    break;

                case HarePhase.Recover:
                    if (PhaseTime >= _recoverLength)
                    {
                        if (_kickReady && AnyoneBehind(players))
                        {
                            _kickReady = false;
                            _kickResolved = false;
                            Kicks++;
                            Enter(HarePhase.BackKick);
                        }
                        else
                        {
                            Enter(HarePhase.Idle);
                        }
                    }

                    break;

                case HarePhase.BackKick:
                    if (!_kickResolved && PhaseTime >= _config.KickHitTime)
                    {
                        _kickResolved = true;
                        _events.Add(new HareEvent(HareEventKind.Kick, Position, Behind(players)));
                    }

                    if (PhaseTime >= _config.KickDuration)
                    {
                        Enter(HarePhase.Idle);
                    }

                    break;
            }

            return _events;
        }

        void TickEcho(float dt, IReadOnlyList<HareTarget> players)
        {
            if (!EchoPending)
            {
                return;
            }

            EchoRemaining -= dt;
            if (EchoRemaining <= 0f)
            {
                EchoPending = false;
                _events.Add(new HareEvent(HareEventKind.EchoImpact, EchoCentre, Inside(players, EchoCentre)));
            }
        }

        void Enter(HarePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        bool PickTarget(IReadOnlyList<HareTarget> players)
        {
            // Take turns between the living players, so neither is ignored in co-op.
            for (int step = 0; step < players.Count; step++)
            {
                int index = (_targetCursor + step) % players.Count;
                if (players[index].Alive)
                {
                    _targetId = players[index].Id;
                    _targetCursor = index + 1;
                    TargetLocked = false;
                    return true;
                }
            }

            return false;
        }

        void TrackTarget(IReadOnlyList<HareTarget> players)
        {
            foreach (HareTarget player in players)
            {
                if (player.Id == _targetId && player.Alive)
                {
                    MarkerCentre = ClampToCourt(player.Position);
                    break;
                }
            }

            Vector3 toward = MarkerCentre - Position;
            if (toward.sqrMagnitude > 0.01f)
            {
                Facing = toward.normalized;
            }
        }

        /// <summary>Keeps a landing point (and its whole warning) inside the court.</summary>
        public Vector3 ClampToCourt(Vector3 point)
        {
            Vector3 offset = Flat(point) - _centre;
            float limit = Mathf.Max(0f, _config.ArenaRadius - _config.ArenaMargin);
            if (offset.magnitude > limit)
            {
                offset = offset.normalized * limit;
            }

            return _centre + offset;
        }

        void Launch()
        {
            TargetLocked = true;
            _launchFrom = Position;
            Vector3 toward = MarkerCentre - Position;
            if (toward.sqrMagnitude > 0.01f)
            {
                Facing = toward.normalized;
            }

            Leaps++;
            _kickReady = true;
            _echoThisLeap = false;
            if (BelowHalf)
            {
                _leapsBelowHalf++;
                _echoThisLeap = _leapsBelowHalf % _config.EchoEvery == 0;
            }

            Enter(HarePhase.Leap);
        }

        void Touchdown(IReadOnlyList<HareTarget> players)
        {
            Position = MarkerCentre;
            Height = 0f;
            TargetLocked = false;
            _events.Add(new HareEvent(HareEventKind.Landing, Position, Inside(players, Position)));
            _recoverLength = _config.RecoverDuration;
            if (_echoThisLeap)
            {
                EchoPending = true;
                EchoCentre = Position;
                EchoRemaining = _config.EchoDelay;
                _recoverLength += _config.EchoRecoveryBonus;
                _events.Add(new HareEvent(HareEventKind.EchoPlaced, Position, System.Array.Empty<int>()));
            }

            Enter(HarePhase.Recover);
        }

        List<int> Inside(IReadOnlyList<HareTarget> players, Vector3 centre)
        {
            var hits = new List<int>();
            foreach (HareTarget player in players)
            {
                if (player.Alive && (Flat(player.Position) - centre).magnitude <= _config.LandingRadius)
                {
                    hits.Add(player.Id);
                }
            }

            return hits;
        }

        bool AnyoneBehind(IReadOnlyList<HareTarget> players) => Behind(players).Count > 0;

        /// <summary>Players within kick range inside the rear cone; the flanks and the front are safe.</summary>
        public List<int> Behind(IReadOnlyList<HareTarget> players)
        {
            var hits = new List<int>();
            Vector3 back = -Facing;
            foreach (HareTarget player in players)
            {
                Vector3 offset = Flat(player.Position) - Position;
                if (!player.Alive || offset.magnitude > _config.KickRange)
                {
                    continue;
                }

                if (offset.sqrMagnitude < 0.0001f || Vector3.Angle(back, offset) <= _config.KickHalfAngle)
                {
                    hits.Add(player.Id);
                }
            }

            return hits;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
