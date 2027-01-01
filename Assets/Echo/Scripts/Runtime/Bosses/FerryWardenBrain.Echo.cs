using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the world remembers of the Ferry Warden near the broken crown: a violet copy of her that does a blow of hers once more, from
    /// where she did it. It is as heavy as she is, and one of the players' echoes breaks it.
    /// </summary>
    public sealed class FerryEcho
    {
        /// <summary>It stands there and has nothing to do yet (s).</summary>
        internal const float NotYet = 1e6f;

        internal readonly HashSet<int> Struck = new HashSet<int>();

        internal FerryEcho(int id) => Id = id;

        /// <summary>0: the one that stamps. 1: the one that runs.</summary>
        public int Id { get; }
        public bool IsThere { get; internal set; }
        public Vector2 At { get; internal set; }
        public Vector2 Facing { get; internal set; }

        /// <summary>Until its foot comes down or it runs (s); below nought: so long ago.</summary>
        public float Left { get; internal set; }

        /// <summary>It has been there for so long (s).</summary>
        public float Age { get; internal set; }

        /// <summary>How far it has run, and how far she had (m).</summary>
        public float Run { get; internal set; }
        internal float Length { get; set; }

        internal void Appear(Vector2 at, Vector2 facing, float left)
        {
            IsThere = true;
            At = at;
            Facing = facing;
            Left = left;
            Age = Run = 0f;
            Struck.Clear();
        }
    }

    /// <summary>
    /// The Ferry Warden and her echoes, from the second stage on. After each of her runs across the deck one runs the same line again, so that
    /// her lane isn't safe just because she has passed. And the two of them rock the ferry: she comes down hard at one end, leaps over to the
    /// other, and what stays behind stamps in between her stamps, always the same time apart, so that the deck goes up and down like a
    /// seesaw and every load runs to and fro. Both players on her side as she stamps throw her off her feet, and so does an echo of theirs that
    /// breaks hers: then nothing is left to hold up her end. It ends in one of two ways, by where the players are.
    /// </summary>
    public sealed partial class FerryWardenBrain
    {
        // Her echo is still seen for so long after its last stamp (s), and she doesn't rock the deck in two ways one right after the other (s).
        const float Lingers = 0.5f, AfterRock = 8f;

        // 0 no. 1: she comes down at the first end. 2: over at the second. From 3 on: she stamps there.
        int _pair, _pairs;
        float _sincePair;

        /// <summary>The one that stays behind and stamps.</summary>
        public FerryEcho Stamper { get; } = new FerryEcho(0);

        /// <summary>The one that runs her lance again.</summary>
        public FerryEcho Runner { get; } = new FerryEcho(1);

        /// <summary>She and her echo rock the ferry.</summary>
        public bool RocksTogether => _pair > 1;

        /// <summary>So far her echo alone would make the deck lean at the very edge (degrees).</summary>
        public float EchoWeight => Stamper.IsThere ? _config.Weight(HasYoke ? 2 : 0) * _config.PairWeight : 0f;

        bool PairIsDue => Cunning && Stage > 0 && !Chain.IsRunning && _sinceRock > AfterRock && (_pairs == 0 || _sincePair > _config.PairEvery);

        /// <summary>One of the players' echoes has broken this one.</summary>
        public void Lose(FerryEcho echo)
        {
            if (echo.IsThere)
            {
                echo.IsThere = false;
                _events.Add(new FerryHappening(FerryEvent.EchoBroke, echo.At, echo.Id));
            }
        }

        /// <summary>How soon this echo's blow reaches a player where they stand now (s); -1 for not at all.</summary>
        public float TimeToEcho(FerryEcho echo, BossTarget player)
        {
            if (!echo.IsThere || !player.Alive || echo.Struck.Contains(player.Id))
            {
                return -1f;
            }

            Vector2 at = Flat(player);
            if (echo == Stamper)
            {
                return echo.Left > 0f && echo.Left <= _config.PairBeat && Vector2.Distance(at, echo.At) <= _config.StampReach + 0.8f ? echo.Left : -1f;
            }

            float gap = Vector2.Dot(at - echo.At, echo.Facing) - _config.LanceReach.x;
            return InStrip(at, echo.At, echo.Facing, echo.Length - echo.Run + _config.LanceReach.x, _config.LanceReach.y + 0.3f)
                ? Mathf.Max(0f, echo.Left) + Mathf.Max(0f, gap) / _config.LanceSpeed : -1f;
        }

        void Remember(float dt)
        {
            _sincePair += _pair == 0 ? dt : 0f;
            if (Stamper.IsThere)
            {
                bool comes = Stamper.Left > 0f;
                Stamper.Age += dt;
                Stamper.Left -= dt;
                if (comes && Stamper.Left <= 0f)
                {
                    Comes(FerryEvent.EchoLanded, Stamper.At, _config.PairKick, _config.StampPull);
                    StrikeRound(FerryBlow.EchoStamp, _config.StampReach, Stamper.At, Stamper.Struck);
                }

                Stamper.IsThere = _pair > 0 || Stamper.Left > -Lingers && Stamper.Left <= _config.PairBeat;
            }

            if (Runner.IsThere)
            {
                Runner.Age += dt;
                if (Runner.Left > 0f)
                {
                    Runner.Left -= dt;
                    if (Runner.Left <= 0f)
                    {
                        _events.Add(new FerryHappening(FerryEvent.EchoRuns, Runner.At, Runner.Id));
                    }

                    return;
                }

                float goes = _config.LanceSpeed * dt;
                Runner.At += Runner.Facing * goes;
                Runner.Run += goes;
                foreach (BossTarget one in _targets)
                {
                    if (one.Alive && one.Position.y < TallBlow - 0.6f && InStrip(Flat(one), Runner.At, Runner.Facing, _config.LanceReach.x, _config.LanceReach.y) && Runner.Struck.Add(one.Id))
                    {
                        _strikes.Add(new FerryStrike(one.Id, FerryBlow.EchoLance, Aside(Flat(one) - Runner.At, Runner.Facing), Runner.At));
                    }
                }

                // Where she stopped, it is her again.
                Runner.IsThere = Runner.Run < Runner.Length;
            }
        }

        /// <summary>She runs off: what stays behind will run the same line.</summary>
        void LeavesRunner()
        {
            if (Cunning && Stage > 0)
            {
                Runner.Appear(Position, Facing, _config.EchoLag);
                Runner.Length = _config.LanceMost;
                _events.Add(new FerryHappening(FerryEvent.EchoComes, Position, Runner.Id));
            }
        }

        /// <summary>A place at the edge of the middle, that way: one of the two ends.</summary>
        Vector2 EndOf(Vector2 way)
        {
            Vector2 at = _deck.Keep(way.normalized * _config.PairFar, _config.EdgeSelf, _config.BodyRadius);
            return Position + Vector2.ClampMagnitude(at - Position, _config.LeapMost);
        }

        void StartsPair(BossTarget target)
        {
            if (_deck.Outness(Position).magnitude >= _config.PairOut)
            {
                Start(FerryPhase.Stamp);
            }
            else
            {
                Vector2 to = EndOf(Flat(target).magnitude > 1f ? Flat(target) : Facing);
                Start(FerryPhase.Leap, away: true);
                _to = to;
            }

            _pair = 1;
        }

        /// <summary>A blow of hers is over that belongs to rocking the ferry together: what comes next of it.</summary>
        /// <returns>False if nothing does, and she goes on as after any other.</returns>
        bool GoesOnTogether()
        {
            if (_pair == 0 || Stage < 2 && HealthLeft <= Threshold(Stage))
            {
                return false;
            }

            if (_pair == 1)
            {
                Vector2 to = EndOf(-Position);
                Start(FerryPhase.Leap, away: true, again: true);
                _to = to;
                _pair = 2;
                return true;
            }

            if (_pair < 2 + _config.Stamps(Stage))
            {
                Start(FerryPhase.Stamp, again: true);
                _pair++;
                return true;
            }

            _pair = 0;
            if (!TryNearest(out BossTarget near))
            {
                return false;
            }

            // Whoever came over to her gets the oar, which a blade can meet; whoever stayed away is run down, which none can.
            Vector2 off = Flat(near) - Position;
            _target = near.Id;
            Start(off.magnitude <= _config.Near + 1.5f ? FerryPhase.Chop : LaneClear(off) ? FerryPhase.Lance : FerryPhase.Leap, again: true);
            return true;
        }

        /// <summary>She has come down at her end: at the other one it is the echo's turn next.</summary>
        void PassesOn()
        {
            if (_pair > 1 && Stamper.IsThere)
            {
                Stamper.Left = _config.PairBeat;
                Stamper.Struck.Clear();
            }
        }

        bool TryNearest(out BossTarget nearest)
        {
            float least = float.MaxValue;
            nearest = default;
            foreach (BossTarget one in _targets)
            {
                float far = Vector2.Distance(Flat(one), Position);
                if (one.Alive && far < least)
                {
                    least = far;
                    nearest = one;
                }
            }

            return least < float.MaxValue;
        }
    }
}
