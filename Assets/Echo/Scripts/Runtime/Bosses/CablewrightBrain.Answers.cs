using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How the Cablewright takes notice of the players: it looks round at them before the fight, throws ahead of whoever runs, flies after
    /// whoever stays far away, and throws at whoever drinks. And what one opening may cost it.
    /// </summary>
    public sealed partial class CablewrightBrain
    {
        // In its entrance the head turns first, and the body once the bridge's cable has left its shoulders (s).
        const float LooksFrom = 0.25f, TurnsFrom = 2.4f;
        const float LooksAside = 78f;

        /// <summary>Nobody runs faster than this (m/s): they were put somewhere else.</summary>
        const float NotRunning = 12f;

        /// <summary>Slower than this they are only strolling (m/s).</summary>
        const float Strolling = 2f;

        /// <summary>With less than this left of it after an opening, the opening may finish it (share).</summary>
        const float NothingLeft = 0.06f;

        /// <summary>The health of a stage ends a hair below its mark, so that no rounding keeps the next one waiting (share).</summary>
        const float Under = 0.0005f;

        sealed class Seen
        {
            public Vector2 At, Speed;
            public bool Known, Drinks;
            public float Far;
        }

        readonly Dictionary<int, Seen> _players = new Dictionary<int, Seen>();
        int _drinker = -1;
        bool _hunts;
        float _sinceHunt = 99f;

        /// <summary>It has its echo, and holds a blow back now and then. Off, every attack is as plain as a test wants it.</summary>
        public bool Sly { get; set; }

        /// <summary>How far its head is turned from where its body looks (degrees, right is positive).</summary>
        public float HeadTurn { get; private set; }

        /// <summary>So many times as fast as its takes were made does the move run that it makes now.</summary>
        public float Pace => TryMove(out WrightMove move) ? Mathf.Clamp(move.Tell / (Chain.Begun > 1 ? RowTell : FirstTell), 1f, At(_config.Pace)) : 1f;

        /// <summary>It stands there wound up and lets them wait.</summary>
        public bool HoldsBack => Phase == WrightPhase.Cuff && _held > 0f && PhaseTime >= _config.HoldAt;

        /// <summary>An opening is over before its time: it is tearing itself loose.</summary>
        public bool TearsLoose { get; private set; }

        /// <summary>One of its two pins is nailed fast, and the other has to be as well.</summary>
        public bool HalfNailed => Fighting && !IsOpen && !IsUp && !AllNailed && (_pins[0].State == PinState.Nailed || _pins[1].State == PinState.Nailed);

        /// <summary>Echoes that have worn it down can open it now: not up between its cables, not while it changes, and not twice.</summary>
        public bool CanBeStrained => Fighting && !IsOpen && !IsUp && Phase != WrightPhase.Gather && !Due;

        /// <summary>The players' echoes have worn it down: it lets go of its line and stands open, as after a parry.</summary>
        public bool Strain()
        {
            if (!CanBeStrained)
            {
                return false;
            }

            Reel();
            return true;
        }

        /// <summary>
        /// A blow would take this much of its whole health (share). No stage is skipped: it stops at the mark until the next one has begun.
        /// And one opening costs it only so much: then it tears itself loose.
        /// </summary>
        /// <returns>What the blow really takes.</returns>
        public float Take(float share)
        {
            float least = _stageShown < _config.Stages.Length ? _config.Stages[_stageShown] - Under : 0f;
            if (IsOpen)
            {
                float most = _openFrom - _config.OpeningMost;
                least = Mathf.Max(least, most > NothingLeft ? most : 0f);
            }

            float taken = Mathf.Min(share, Mathf.Max(0f, HealthLeft - least));
            HealthLeft -= taken;
            if (IsOpen && !TearsLoose && least > 0f && HealthLeft <= least + Under)
            {
                TearsLoose = true;
                OpenLength = Mathf.Min(OpenLength, PhaseTime + _config.TearTime);
            }

            return taken;
        }

        /// <summary>So much of its own time passes; none while it holds a blow back.</summary>
        float Passes(float deltaTime)
        {
            if (HoldsBack)
            {
                _held -= deltaTime;
                return 0f;
            }

            return deltaTime * Pace;
        }

        /// <summary>First its head goes round to whoever is nearest, then its body.</summary>
        void LookRound(float deltaTime)
        {
            float wanted = 0f;
            if (Phase == WrightPhase.Entrance && PhaseTime > LooksFrom && Nearest(Position) is BossTarget near)
            {
                Vector2 way = Flat(near) - Position;
                if (PhaseTime > TurnsFrom)
                {
                    Turn(way, 330f * Mathf.Clamp01((PhaseTime - TurnsFrom) / 0.35f), deltaTime);
                }

                float angle = -Vector2.SignedAngle(Facing, way);
                // Whoever is right behind it is on the side it looks to already.
                angle = Mathf.Abs(angle) > 140f && Mathf.Abs(HeadTurn) > 5f ? Mathf.Abs(angle) * Mathf.Sign(HeadTurn) : angle;
                wanted = Mathf.Clamp(angle, -LooksAside, LooksAside);
            }

            HeadTurn = Mathf.Lerp(HeadTurn, wanted, 1f - Mathf.Exp(-7f * deltaTime));
        }

        void ForgetPlayers()
        {
            _players.Clear();
            _drinker = -1;
            _hunts = false;
            _sinceHunt = 99f;
            HeadTurn = 0f;
            TearsLoose = false;
        }

        void WatchPlayers(float deltaTime)
        {
            _sinceHunt += deltaTime;
            TearsLoose &= IsOpen;
            foreach (BossTarget target in _targets)
            {
                if (!_players.TryGetValue(target.Id, out Seen seen))
                {
                    _players[target.Id] = seen = new Seen();
                }

                Vector2 at = Flat(target), speed = seen.Known && deltaTime > 0f ? (at - seen.At) / deltaTime : Vector2.zero;
                seen.Speed = speed.magnitude > NotRunning ? Vector2.zero : Vector2.Lerp(seen.Speed, speed, 1f - Mathf.Exp(-12f * deltaTime));
                seen.At = at;
                seen.Known = target.Alive;
                bool far = target.Alive && target.Position.y < 1.6f && Vector2.Distance(at, Position) > _config.FarAway;
                seen.Far = far ? seen.Far + deltaTime : 0f;

                // Once for each flask, and not every time: whoever drinks early or far away gets away with it.
                bool drinks = target.Alive && target.Drinking;
                if (drinks && !seen.Drinks && Vector2.Distance(at, Position) <= _config.DrinkReach && Chance(_config.DrinkShare))
                {
                    _drinker = target.Id;
                }

                _drinker = _drinker == target.Id && !drinks ? -1 : _drinker;
                seen.Drinks = drinks;
            }
        }

        /// <summary>How far somebody gets in this time if they go on as they do.</summary>
        Vector2 Lead(int id, float seconds)
        {
            return _players.TryGetValue(id, out Seen seen) && seen.Speed.magnitude > Strolling
                ? Vector2.ClampMagnitude(seen.Speed * seconds, _config.LeadMost)
                : Vector2.zero;
        }

        /// <summary>Somebody drinks, or keeps away from it: it goes for them with what it has anyway.</summary>
        bool Answers(float gap)
        {
            if (_drinker >= 0)
            {
                int id = _drinker;
                _drinker = -1;
                if (!IsOut)
                {
                    ThrowAt(id);
                    return true;
                }

                if ((_pins[0].State == PinState.Stuck || _pins[1].State == PinState.Stuck) && SomebodyOnTheLine(id))
                {
                    _plan.Clear();
                    Start(WrightPhase.Zip);
                    return true;
                }
            }

            if (IsOut || PhaseTime < _pause || _sinceHunt < _config.HuntEvery || gap <= _config.CuffRange)
            {
                return false;
            }

            int farthest = -1;
            float longest = _config.FarTime;
            foreach (BossTarget target in _targets)
            {
                if (_players.TryGetValue(target.Id, out Seen seen) && seen.Far >= longest)
                {
                    farthest = target.Id;
                    longest = seen.Far;
                }
            }

            if (farthest < 0)
            {
                return false;
            }

            _sinceHunt = 0f;
            ThrowAt(farthest);
            _hunts = true;
            return true;
        }

        void ThrowAt(int id)
        {
            _cuffs = 0;
            _hunts = false;
            _target = id;
            _meantAt[id] = _time;
            Start(WrightPhase.Cast);
        }
    }
}
