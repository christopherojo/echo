using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Capital
{
    public enum RunnerState
    {
        Runs,

        /// <summary>Somebody stands in its way: it stops short, looks at them and turns round.</summary>
        Baulks,

        /// <summary>It has had enough of running and comes at one of them.</summary>
        Comes,

        /// <summary>Before them it draws back for a blow of its own.</summary>
        Draws,

        /// <summary>That blow, with a leap at them. A parry stops it, and the last one of a row staggers it.</summary>
        Lunges,

        /// <summary>It holds up its sword as if to strike, and doesn't: no parry sign comes.</summary>
        Feints,

        /// <summary>It rolls through them, to strike from behind. The roll itself hurts nobody.</summary>
        Rolls,
        AtBay,
        Strikes,
        Open,
        Reels,
        Leaps,
        Held,
    }

    /// <summary>How the runner comes to a blow of its row.</summary>
    public enum RunnerWay
    {
        Straight,

        /// <summary>Through them, and from behind.</summary>
        Through,

        /// <summary>The sword goes up, no blow comes, and then it is through them.</summary>
        Feint,

        /// <summary>Through them, and through them again: from the side it came from.</summary>
        Twice,
    }

    /// <summary>
    /// The runner on the ring of the round bridge. It flees from whoever is nearest and is faster than they are, but every few seconds it
    /// turns on them with a row of blows: the last one parried staggers it, the ones before are only stopped (N305), and when the last one
    /// meets nobody it stands open. In a long row it comes from behind as well (N315). Between two it stands at bay. Blows count whenever
    /// they reach it; so many of them take a coil off, and whoever strikes it on the run has it at their throat (N253).
    /// When its way is barred it stops short before it turns. Everything is measured in degrees round the ring's middle; <see cref="Way"/> is +1 or -1.
    /// </summary>
    public sealed class RunnerChase
    {
        /// <summary>Somebody on the ring who is after it.</summary>
        public readonly struct Hunter
        {
            public Hunter(float angle, float still)
            {
                Angle = angle;
                Still = still;
            }

            public float Angle { get; }

            /// <summary>Hasn't moved for so long (s).</summary>
            public float Still { get; }
        }

        /// <summary>At bay its blow takes so long (s). It lands at this share of it, and at this one of a leap at somebody.</summary>
        const float StrikeTime = 0.18f;
        public const float StrikesAt = 0.35f, LungesAt = 0.5f;

        /// <summary>Up to this share of a roll it follows them; then the place where it ends is settled.</summary>
        const float RollAims = 0.7f;

        readonly CapitalConfig _config;
        readonly float _radius;
        readonly System.Random _random;
        readonly System.Random _rowDice;
        RunnerWay[] _ways = { RunnerWay.Straight };
        string _lastRow = "";
        int _rolls;
        float _left;
        float _whole;
        float _from;
        float _to;
        float _breath;
        float _patience;
        float _comes;
        bool _crossed;
        bool _landed;
        bool _turnsRound;
        int _taken;

        public RunnerChase(CapitalConfig config, float radius, float angle, int seed = 17)
        {
            _config = config;
            _radius = radius;
            _random = new System.Random(seed);
            _rowDice = new System.Random(seed ^ 0x2F5B);
            Angle = angle;
            Coils = config.Coils;
            _breath = config.BreathEvery;
            _patience = config.TurnsAfter;
        }

        public RunnerState State { get; private set; }

        public float Angle { get; private set; }

        public int Way { get; private set; } = 1;

        /// <summary>How fast it runs, positive the way the angles grow (m/s). It gathers and loses speed like anybody.</summary>
        public float Pace { get; private set; }

        /// <summary>Whom it has turned on: where they are on the ring.</summary>
        public float Aim { get; private set; }

        /// <summary>Which blow in a row this is, from 0.</summary>
        public int Blow { get; private set; }

        /// <summary>How much longer its rows are than listed, and how much longer it stands open after them (N351). If nobody has set it, they are as listed.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>The row it is in or was in last: how it comes to each blow.</summary>
        public IReadOnlyList<RunnerWay> Row => _ways;

        /// <summary>All its rolls so far.</summary>
        public int Rolled { get; private set; }

        /// <summary>While two of light show how it is caught, it only runs.</summary>
        public bool OnlyRuns { get; set; }

        /// <summary>Coils of the root still round the bollard.</summary>
        public int Coils { get; private set; }

        /// <summary>This leap goes straight over the middle and not along the ring.</summary>
        public bool Crosses { get; private set; }

        /// <summary>0 to 1 through the state it is in.</summary>
        public float Share { get; private set; }

        /// <summary>So long this state lasts (s); 0 for those that end by themselves.</summary>
        public float Whole => _whole;

        /// <summary>It stands and gets its breath back.</summary>
        public bool Breathes => State == RunnerState.Runs && _breath < 0f;

        /// <summary>For how many the fight is meant: more blows to a coil (<see cref="Session.Difficulty.Fighters"/>).</summary>
        public int Fighters { get; set; } = 2;

        /// <summary>So many blows take one coil off.</summary>
        public int BlowsEach => Mathf.Max(1, Mathf.RoundToInt((_config.CoilBlows + _config.CoilBlowsMore * (Mathf.Max(1, Fighters) - 1)) / BossNumbers.Taken(1f)));

        /// <summary>How loose the next coil already is (0 to 1).</summary>
        public float Loosened => Mathf.Clamp01((float)_taken / BlowsEach);

        /// <summary>How long the wind-up that runs now takes (s), 0 if there is none.</summary>
        public float Tell => State == RunnerState.Draws || State == RunnerState.AtBay ? _whole : 0f;

        /// <summary>It stands where it is, and one can go on striking it: at bay, open after a miss, or staggered.</summary>
        public bool CanBeCaught => State == RunnerState.AtBay || State == RunnerState.Strikes || State == RunnerState.Open || State == RunnerState.Reels;

        /// <summary>A blow counts: always, but not in the middle of a leap or a roll.</summary>
        public bool CanBeStruck => State != RunnerState.Lunges && State != RunnerState.Rolls && State != RunnerState.Leaps && State != RunnerState.Held;

        /// <summary>Until its next blow lands (s); 0 when none is on its way.</summary>
        public float TimeToBlow
        {
            get
            {
                switch (State)
                {
                    case RunnerState.Draws:
                        return _left + _config.LungeTime * LungesAt;
                    case RunnerState.Lunges:
                        return Mathf.Max(0f, _left - _config.LungeTime * (1f - LungesAt));
                    case RunnerState.AtBay:
                        return _left + StrikeTime * StrikesAt;
                    case RunnerState.Strikes:
                        return Mathf.Max(0f, _left - StrikeTime * (1f - StrikesAt));
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>It is about to strike, or strikes.</summary>
        public bool IsAngry => State == RunnerState.Comes || State == RunnerState.Draws || State == RunnerState.Lunges || State == RunnerState.Feints || State == RunnerState.Rolls || State == RunnerState.AtBay || State == RunnerState.Strikes;

        /// <summary>Metres along the ring from the runner to a place, positive the way the angles grow.</summary>
        public float Along(float angle) => Mathf.DeltaAngle(Angle, angle) * Mathf.Deg2Rad * _radius;

        /// <param name="alone">Only one is really there and on their feet: nobody can close in from the other side, so it runs out of breath now and then.</param>
        public void Tick(float dt, IReadOnlyList<Hunter> hunters, bool alone, bool bell)
        {
            if (State == RunnerState.Held)
            {
                return;
            }

            if (_turnsRound)
            {
                _turnsRound = false;
                if (hunters.Count > 0)
                {
                    TurnOnNearest(hunters);
                    Begin();
                    Enter(RunnerState.Draws, _config.DrawTime);
                }
            }

            if (State == RunnerState.Runs || State == RunnerState.Baulks && IsBetween(hunters))
            {
                Run(dt, hunters, alone, bell);
                return;
            }

            if (State == RunnerState.Comes || State == RunnerState.Draws || State == RunnerState.Feints)
            {
                Follow(hunters);
            }

            _left -= dt;
            float was = Share;
            Share = _whole <= 0f ? 1f : Mathf.Clamp01(1f - _left / _whole);
            switch (State)
            {
                case RunnerState.Comes:
                    Come(dt, hunters);
                    return;
                case RunnerState.Leaps:
                    Angle = Mathf.Repeat(Mathf.Lerp(_from, _to, Share), 360f);
                    break;
                case RunnerState.Lunges:
                    Angle = Mathf.Repeat(Mathf.Lerp(_from, _to, 1f - (1f - Share) * (1f - Share)), 360f);
                    break;
                case RunnerState.Rolls:
                    Roll(hunters, was);
                    break;
                default:
                    Move(dt, 0f);
                    break;
            }

            if (_left > 0f)
            {
                return;
            }

            switch (State)
            {
                case RunnerState.Draws:
                    Lunge();
                    break;
                case RunnerState.Lunges:
                    Struck(hunters);
                    break;
                case RunnerState.Feints:
                    RollThrough(1);
                    break;
                case RunnerState.Rolls when --_rolls > 0:
                    RollThrough(_rolls);
                    break;
                case RunnerState.Rolls:
                    Enter(RunnerState.Draws, _config.DrawTurnedTime);
                    break;
                case RunnerState.AtBay:
                    Enter(RunnerState.Strikes, StrikeTime);
                    break;
                case RunnerState.Strikes:
                    Enter(RunnerState.Open, _config.OpenTime);
                    break;
                case RunnerState.Open:
                case RunnerState.Reels:
                    Leap(hunters, false);
                    break;
                case RunnerState.Leaps:
                    Pace = Way * _config.RunnerSpeed;
                    Calm();
                    // Once it has lost a coil it doesn't run far: it lands, turns round and comes back at them.
                    _patience *= Coils < _config.Coils ? 0.35f : 1f;
                    Enter(RunnerState.Runs, 0f);
                    break;
                default:
                    Enter(RunnerState.Runs, 0f);
                    break;
            }
        }

        /// <summary>A blow reached it, or somebody parried one of its own.</summary>
        /// <param name="blows">For how many it counts.</param>
        /// <returns>Whether it counted. The coil is off if <see cref="Coils"/> is one less.</returns>
        public bool Catch(bool parried = false, int blows = 1)
        {
            bool stopped = parried && (State == RunnerState.Lunges || State == RunnerState.Strikes);
            if (!CanBeStruck && !stopped)
            {
                return false;
            }

            if (stopped && State == RunnerState.Lunges && !IsLast)
            {
                // It costs them nothing, and it goes on. The coil gets looser, but it only comes off at the end of the row.
                _taken = Mathf.Max(_taken, Mathf.Min(BlowsEach - 1, _taken + _config.StoppedCounts));
                return true;
            }

            _taken += stopped ? _config.ParryCounts : Mathf.Max(1, blows);
            if (_taken >= BlowsEach)
            {
                _taken = 0;
                Coils--;
                _crossed = false;
                Pace = 0f;
                Enter(Coils == 0 ? RunnerState.Held : RunnerState.Reels, Coils == 0 ? 0f : _config.ReelTime);
            }
            else if (stopped)
            {
                Pace = 0f;
                Enter(RunnerState.Reels, _config.ParriedTime);
            }
            else if (!OnlyRuns && (State == RunnerState.Runs || State == RunnerState.Baulks || State == RunnerState.Comes))
            {
                // Awake: whoever strikes it on the run has it at their throat.
                _turnsRound = true;
            }

            return true;
        }

        /// <summary>It was caught for the last time long ago.</summary>
        public void Finish()
        {
            Coils = 0;
            Pace = 0f;
            Enter(RunnerState.Held, 0f);
        }

        /// <summary>No blow comes after this one: parried, it staggers.</summary>
        public bool IsLast => Blow + 1 >= _ways.Length;

        /// <summary>Its blow has hurt somebody: then it doesn't stand open after it.</summary>
        public void Land() => _landed = true;

        /// <summary>Somebody is near on both sides.</summary>
        bool IsBetween(IReadOnlyList<Hunter> hunters)
        {
            bool before = false, behind = false;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle);
                before |= along >= 0f && along < _config.BayReach;
                behind |= along < 0f && -along < _config.BayReach;
            }

            return before && behind;
        }

        void Move(float dt, float wanted)
        {
            Pace = Mathf.MoveTowards(Pace, wanted, _config.RunnerGathers * dt);
            Angle = Mathf.Repeat(Angle + Pace * dt / _radius * Mathf.Rad2Deg, 360f);
        }

        /// <summary>How far the nearest one is before it and behind it (m), and for how long the one before it has stood still (s).</summary>
        void Look(IReadOnlyList<Hunter> hunters, out float before, out float behind, out float still)
        {
            before = behind = float.MaxValue;
            still = 0f;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle) * Way;
                if (along >= 0f && along < before)
                {
                    before = along;
                    still = hunter.Still;
                }
                else if (along < 0f)
                {
                    behind = Mathf.Min(behind, -along);
                }
            }
        }

        void Run(float dt, IReadOnlyList<Hunter> hunters, bool alone, bool bell)
        {
            Look(hunters, out float before, out float behind, out float still);
            _breath -= alone ? dt : 0f;
            // With nobody near it has nothing to run from, and turns the sooner.
            _patience -= OnlyRuns ? 0f : Mathf.Min(before, behind) > _config.AtEase ? dt * 3f : dt;
            if (Breathes)
            {
                Share = Mathf.Clamp01(-_breath / Mathf.Max(0.01f, _config.BreathTime));
                Move(dt, 0f);
                if (Mathf.Min(before, behind) < _config.BayReach * 0.6f)
                {
                    _breath = _config.BreathEvery;
                    Enter(RunnerState.AtBay, _config.BayTime);
                }
                else if (_breath < -_config.BreathTime)
                {
                    _breath = _config.BreathEvery;
                }

                return;
            }

            if (Cornered(hunters, before, behind, still))
            {
                return;
            }

            float nearest = Mathf.Min(before, behind);
            if (_patience <= 0f && hunters.Count > 0 && !OnlyRuns)
            {
                Aim = Angle + Way * (before <= behind ? before : -behind) / _radius * Mathf.Rad2Deg;
                _comes = _config.ComesSpeed;
                Enter(RunnerState.Comes, 0f);
                return;
            }

            if (before < _config.ShyOf && before < behind)
            {
                Way = -Way;
                Enter(RunnerState.Baulks, _config.BaulkTime);
                return;
            }

            Move(dt, Way * (nearest > _config.AtEase ? _config.EasySpeed : bell ? _config.RunnerSpeedInBell : _config.RunnerSpeed));
            Share = 0f;
        }

        /// <summary>Somebody near on both sides: at bay; but it learns, and gets out of it over whoever only stands there, or over the middle.</summary>
        bool Cornered(IReadOnlyList<Hunter> hunters, float before, float behind, float still)
        {
            if (before >= _config.BayReach || behind >= _config.BayReach)
            {
                return false;
            }

            int caught = _config.Coils - Coils;
            if (caught > 0 && still > _config.TooStill)
            {
                Leap(hunters, false);
            }
            else if (caught > 1 && !_crossed)
            {
                _crossed = true;
                Leap(hunters, true);
            }
            else
            {
                Enter(RunnerState.AtBay, _config.BayTime);
            }

            return true;
        }

        // ---- Its own blows ----------------------------------------------------------------------------------------------

        void TurnOnNearest(IReadOnlyList<Hunter> hunters)
        {
            float nearest = float.MaxValue;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle);
                if (Mathf.Abs(along) < nearest)
                {
                    nearest = Mathf.Abs(along);
                    Aim = hunter.Angle;
                    Way = along >= 0f ? 1 : -1;
                }
            }
        }

        /// <summary>Whom it has turned on goes on moving, and it goes on looking at them.</summary>
        void Follow(IReadOnlyList<Hunter> hunters)
        {
            Aim = Near(hunters, Aim);
            Way = Along(Aim) >= 0f ? 1 : -1;
        }

        /// <summary>Where somebody who was there a moment ago is now.</summary>
        static float Near(IReadOnlyList<Hunter> hunters, float angle)
        {
            float nearest = float.MaxValue, at = angle;
            foreach (Hunter hunter in hunters)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(angle, hunter.Angle));
                if (off < nearest)
                {
                    nearest = off;
                    at = hunter.Angle;
                }
            }

            return at;
        }

        void Come(float dt, IReadOnlyList<Hunter> hunters)
        {
            Look(hunters, out float before, out float behind, out float still);
            if (Cornered(hunters, before, behind, still))
            {
                return;
            }

            float left = Mathf.Abs(Along(Aim)) - _config.ComesNear;
            if (left < 0f)
            {
                Begin();
                Enter(RunnerState.Draws, _config.DrawTime);
                return;
            }

            // Wherever they are on the ring, and however they run: it gets there, but not past them.
            _comes = Mathf.Min(_config.ComesMost, _comes + _config.ComesGathers * dt);
            Move(dt, Way * Mathf.Min(_comes, Mathf.Sqrt(_config.ComesSpeed * _config.ComesSpeed + 2f * _config.RunnerGathers * left)));
            if (hunters.Count == 0)
            {
                // They left the ring: then it has won that.
                _patience = _config.TurnsAfter * 0.5f;
                Enter(RunnerState.Runs, 0f);
            }
        }

        /// <summary>A row begins. It is settled here how it comes to each of its blows: never a whole row the same way as the one before.</summary>
        void Begin()
        {
            int[] rows = Fighters < 2 ? _config.BlowsAlone : _config.Blows;
            int blows = rows.Length == 0 ? 1 : Mathf.Max(1, rows[Mathf.Clamp(_config.Coils - Coils, 0, rows.Length - 1)]);
            if (Chain.Beat > 0f)
            {
                // Two blows are the least; from three on the difficulty's rows make its own longer, never shorter: whoever parries a whole one is to have a coil for it.
                Chain.Attack((float)_rowDice.NextDouble());
                blows = Mathf.Clamp(blows + Chain.Length - 2, Mathf.Max(2, blows), Mathf.Max(BossChain.Longest, blows));
                while (Chain.GoesOn)
                {
                    Chain.Attack(0f);
                }
            }

            Blow = 0;
            string row;
            int tries = 0;
            do
            {
                _ways = new RunnerWay[blows];
                for (int i = 2; i < blows; i++)
                {
                    _ways[i] = i < 4 ? Third(_ways[i - 1]) : Fifth();
                }

                row = string.Join(" ", _ways);
            }
            while (blows > 2 && row == _lastRow && ++tries < 20);
            _lastRow = row;
        }

        float Chance() => (float)_random.NextDouble();

        /// <summary>The third and the fourth. Not two in a row from behind.</summary>
        RunnerWay Third(RunnerWay before) => before == RunnerWay.Straight && Chance() < _config.RollsThrough ? RunnerWay.Through : RunnerWay.Straight;

        RunnerWay Fifth()
        {
            float chance = Chance();
            return chance < _config.Feints ? RunnerWay.Feint : chance < _config.Feints + _config.RollsTwice ? RunnerWay.Twice : RunnerWay.Straight;
        }

        /// <param name="rolls">So many are still to come, with this one.</param>
        void RollThrough(int rolls)
        {
            _rolls = rolls;
            Rolled++;
            Pace = 0f;
            Way = Along(Aim) >= 0f ? 1 : -1;
            _from = Angle;
            Enter(RunnerState.Rolls, _config.RollTime);
        }

        /// <summary>Through whoever it is at, wherever they go in most of that time, and out behind them.</summary>
        void Roll(IReadOnlyList<Hunter> hunters, float was)
        {
            if (was < RollAims)
            {
                Aim = Near(hunters, Aim);
                float there = Mathf.DeltaAngle(_from, Aim) * Mathf.Deg2Rad * _radius * Way + _config.RollPast;
                _to = _from + Way * Mathf.Clamp(there, 0f, _config.RollFar) / _radius * Mathf.Rad2Deg;
            }

            float gone = Mathf.SmoothStep(0f, 1f, Share), before = Mathf.SmoothStep(0f, 1f, was);
            Angle = Mathf.Repeat(Angle + Mathf.DeltaAngle(Angle, _to) * Mathf.Clamp01((gone - before) / Mathf.Max(0.001f, 1f - before)), 360f);
        }

        void Lunge()
        {
            float along = Along(Aim), far = Mathf.Clamp(Mathf.Abs(along) - _config.LungeShort, 0f, _config.LungeFar);
            _landed = false;
            _from = Angle;
            _to = Angle + Mathf.Sign(along) * far / _radius * Mathf.Rad2Deg;
            Pace = 0f;
            Enter(RunnerState.Lunges, _config.LungeTime);
        }

        /// <summary>What comes after its blow: another one, at the other of the two if it can; after the last one it stands open, or runs from whom it has hurt.</summary>
        void Struck(IReadOnlyList<Hunter> hunters)
        {
            if (!IsLast && hunters.Count > 0)
            {
                Blow++;
                Next(hunters);
                switch (_ways[Blow])
                {
                    case RunnerWay.Feint:
                        Enter(RunnerState.Feints, _config.FeintTime);
                        break;
                    case RunnerWay.Through:
                        RollThrough(1);
                        break;
                    case RunnerWay.Twice:
                        RollThrough(2);
                        break;
                    default:
                        Enter(RunnerState.Draws, _config.DrawAgainTime);
                        break;
                }
            }
            else if (_landed)
            {
                Look(hunters, out float before, out float behind, out _);
                Way = before <= behind ? -Way : Way;
                Calm();
                Enter(RunnerState.Runs, 0f);
            }
            else
            {
                Enter(RunnerState.Open, _config.MissedTime * Chain.OpenShare);
            }
        }

        /// <summary>The next blow is for the other one, if its leap would reach them.</summary>
        void Next(IReadOnlyList<Hunter> hunters)
        {
            float last = Aim, most = -1f;
            foreach (Hunter hunter in hunters)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(last, hunter.Angle));
                if (off > most && Mathf.Abs(Along(hunter.Angle)) < _config.LungeFar + _config.LungeShort)
                {
                    most = off;
                    Aim = hunter.Angle;
                }
            }
        }

        void Calm() => _patience = BossNumbers.Rest(Fighters < 2 ? _config.TurnsAfterAlone : _config.TurnsAfter);

        /// <summary>Over the nearest one, or over the middle; and on from there, away from them.</summary>
        void Leap(IReadOnlyList<Hunter> hunters, bool across)
        {
            float nearest = float.MaxValue;
            foreach (Hunter hunter in hunters)
            {
                float along = Along(hunter.Angle);
                if (Mathf.Abs(along) < nearest)
                {
                    nearest = Mathf.Abs(along);
                    Way = along >= 0f ? 1 : -1;
                }
            }

            Crosses = across;
            _from = Angle;
            _to = Angle + Way * (across ? 180f : _config.LeapFar / _radius * Mathf.Rad2Deg);
            Enter(RunnerState.Leaps, across ? _config.LeapTime * 1.8f : _config.LeapTime);
        }

        void Enter(RunnerState state, float whole)
        {
            State = state;
            Share = 0f;
            _left = _whole = whole;
        }
    }
}
