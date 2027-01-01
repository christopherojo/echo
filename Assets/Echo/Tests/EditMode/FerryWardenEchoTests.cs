using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Ferry Warden with her echoes, what she has against habits, and how the players' echoes open her.</summary>
    public class FerryWardenEchoTests
    {
        const float Dt = 1f / 60f;

        static readonly Vector2[] Loads =
        {
            new Vector2(-8f, 5.5f), new Vector2(0f, 7.4f), new Vector2(8f, 5.5f), new Vector2(8f, -5.5f), new Vector2(0f, -7.4f), new Vector2(-8f, -5.5f),
        };

        FerryWardenConfig _config;
        FerryBoat _boat;
        float _time;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<(float Time, FerryStrike Strike)> _strikes = new List<(float, FerryStrike)>();
        readonly List<(float Time, FerryHappening Event)> _events = new List<(float, FerryHappening)>();

        FerryWardenBrain Warden => _boat.Warden;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<FerryWardenConfig>();
            Make(7);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Make(int seed, params Vector2[] loads)
        {
            _boat = new FerryBoat(_config, loads, new Vector2(11.3f, 0f), Vector2.right, seed);
            Warden.Cunning = true;
            _targets.Clear();
            _strikes.Clear();
            _events.Clear();
            _time = 0f;
        }

        void Stand(params Vector2[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, new Vector3(at[i].x, 0f, at[i].y), true));
            }
        }

        void Step()
        {
            _time += Dt;
            _strikes.AddRange(_boat.Tick(Dt, Dt, _targets).Select(one => (_time, one)));
            _events.AddRange(_boat.Events.Select(one => (_time, one)));
        }

        void Until(Func<bool> done, float most, string what, Action each = null)
        {
            for (float t = 0f; t < most; t += Dt)
            {
                if (done())
                {
                    return;
                }

                each?.Invoke();
                Step();
            }

            Assert.Fail($"{what}: not within {most} s (in {Warden.Phase}, lean {_boat.Lean.Angle})");
        }

        void Level() => _boat.Lean.Reset();
        int Count(FerryEvent what) => _events.Count(one => one.Event.What == what);
        int Count(FerryBlow what) => _strikes.Count(one => one.Strike.Blow == what);

        /// <summary>The lashings are due, and she sees it: her second stage has begun.</summary>
        void ToSecondStage()
        {
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            Warden.Force(FerryPhase.Rise);
            Until(() => Warden.Stage == 1, 2f, "the second stage");
        }

        void Begin(FerryPhase phase, Vector2 at, Vector2 facing)
        {
            Warden.Place(at, facing);
            Warden.Force(phase);
        }

        // ---- the two of them rock the ferry -------------------------------------------------------------------------------------

        /// <summary>Two by the mast, one on each side of it, until her echo stands at the first end and she flies to the second.</summary>
        void UntilTheyRock()
        {
            Stand(new Vector2(0f, -4f), new Vector2(0f, 4f));
            ToSecondStage();
            Until(() => Warden.Stamper.IsThere, 15f, "her echo stays behind");
            _strikes.Clear();
            _events.Clear();
        }

        [Test]
        public void With_the_lashings_burst_her_echo_soon_shows_itself([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            Make(seed, Loads);
            Warden.Chain.Set(new[] { 0f, 0f, 1f }, 0.2f, 0.2f);
            Stand(new Vector2(-9f, 0f));
            ToSecondStage();
            Until(() => Count(FerryEvent.LashingsBurst) == 1, 10f, "burst");
            int moves = Warden.Moves;
            Until(() => Warden.Stamper.IsThere, 45f, "her echo", () =>
            {
                Stand(Warden.Position + Warden.Facing * 2.3f, Warden.Position - Warden.Facing * 2.3f);
                Level();
            });

            Assert.That(Count(FerryEvent.EchoComes), Is.GreaterThan(0));
            Assert.That(Warden.Moves - moves, Is.LessThanOrEqualTo(9), "within the first rows");
            Assert.That(Vector2.Distance(Warden.Stamper.At, Warden.Position), Is.LessThan(1.5f), "it steps out of her");
        }

        [Test]
        public void She_and_her_echo_stamp_by_turns_at_two_ends_and_the_deck_goes_up_and_down()
        {
            UntilTheyRock();
            float most = 0f, least = 0f;
            Until(() => !Warden.Stamper.IsThere, 12f, "over", () =>
            {
                if (Count(FerryEvent.Landed) > 0)
                {
                    float hers = Vector2.Dot(_boat.Lean.Angle, Warden.Position.normalized);
                    most = Mathf.Max(most, hers);
                    least = Mathf.Min(least, hers);
                }
            });

            var stamps = _events.Where(one => one.Event.What == FerryEvent.Landed || one.Event.What == FerryEvent.EchoLanded).ToList();
            Assert.That(stamps.Select(one => one.Event.What), Is.EqualTo(new[] { FerryEvent.Landed, FerryEvent.EchoLanded, FerryEvent.Landed, FerryEvent.EchoLanded }));
            for (int i = 1; i < stamps.Count; i++)
            {
                Assert.That(stamps[i].Time - stamps[i - 1].Time, Is.EqualTo(_config.PairBeat).Within(0.15f), "one rhythm");
                Assert.That(Vector2.Distance(stamps[i].Event.At, stamps[i - 1].Event.At), Is.GreaterThan(10f), "two ends");
            }

            Assert.That(most, Is.GreaterThan(1.2f), "her end down");
            Assert.That(least, Is.LessThan(-0.8f), "and up again");
            Assert.That(Count(FerryEvent.Slips), Is.Zero, "with nobody on her side her echo holds the deck for her");
        }

        [TestCase(true, FerryPhase.Chop)]
        [TestCase(false, FerryPhase.Lance)]
        public void It_ends_in_the_oar_for_who_came_over_and_in_a_run_for_who_stayed_away(bool near, FerryPhase ends)
        {
            UntilTheyRock();
            Until(() => Warden.Phase != FerryPhase.Leap && Warden.Phase != FerryPhase.Stamp, 8f, "the end of it", () =>
            {
                if (Count(FerryEvent.Landed) > 0)
                {
                    Vector2 her = Warden.Position;
                    Stand(near ? her - her.normalized * 2.5f : new Vector2(9f, her.y * 0.5f));
                    Level();
                }
            });

            Assert.That(Warden.Phase, Is.EqualTo(ends));
        }

        [Test]
        public void Her_echos_stamp_is_told_in_time_catches_who_stays_there_and_passes_under_a_jump()
        {
            UntilTheyRock();
            Vector2 by = Warden.Stamper.At - Warden.Stamper.At.normalized * 1.5f;
            float told = -1f;
            Until(() => !Warden.Stamper.IsThere, 12f, "over", () =>
            {
                Stand(by);
                _targets.Add(new BossTarget(1, new Vector3(by.x, 1f, by.y), true));
                told = told < 0f && Warden.TimeToEcho(Warden.Stamper, _targets[0]) > 0f ? _time : told;
            });

            var caught = _strikes.Where(one => one.Strike.Blow == FerryBlow.EchoStamp).ToList();
            Assert.That(caught.Select(one => one.Strike.Id), Is.EqualTo(new[] { 0, 0 }), "once with each stamp");
            Assert.That(caught[0].Time - told, Is.GreaterThan(0.6f));
        }

        [Test]
        public void Whoever_breaks_it_takes_the_weight_from_the_other_end_and_she_slides()
        {
            UntilTheyRock();
            Assert.That(Warden.EchoWeight, Is.EqualTo(_config.Weight(0) * _config.PairWeight));
            Until(() => Count(FerryEvent.Landed) == 1, 3f, "she comes down");
            Warden.Lose(Warden.Stamper);
            Assert.That(Warden.EchoWeight, Is.Zero);
            float side = Mathf.Sign(Warden.Position.y) * 9.3f;
            Stand(new Vector2(-1f, side), new Vector2(1f, side));
            Until(() => Count(FerryEvent.Slips) > 0, 6f, "off her feet");

            Assert.That(Count(FerryEvent.EchoBroke), Is.EqualTo(1));
            Assert.That(Count(FerryBlow.EchoStamp), Is.Zero, "a broken one strikes nobody");
        }

        // ---- the run again ------------------------------------------------------------------------------------------------------

        [Test]
        public void Her_echo_runs_the_same_line_a_moment_after_her()
        {
            ToSecondStage();
            Stand(new Vector2(0f, -3f), new Vector2(-4f, 1f), new Vector2(-4f, 0.5f));
            Begin(FerryPhase.Lance, new Vector2(-9f, -3f), Vector2.right);
            Until(() => Warden.Runner.IsThere, 2f, "she is off", Level);
            Assert.That(Vector2.Distance(Warden.Runner.At, new Vector2(-9f, -3f)), Is.LessThan(0.5f), "from where she stood");
            Assert.That(Warden.TimeToEcho(Warden.Runner, _targets[0]), Is.GreaterThan(0.6f), "told in time");
            Vector2 stopped = Vector2.zero;
            Until(() => !Warden.Runner.IsThere, 6f, "it is over", () =>
            {
                Level();
                stopped = Warden.Running ? Warden.Position : stopped;
                if (Warden.Position.x > 0f)
                {
                    // She is past: one of them thinks the lane is safe now.
                    Stand(new Vector2(0f, -3f), new Vector2(-4f, -3f), new Vector2(-4f, 0.5f));
                }
            });

            float first = _strikes.First(one => one.Strike.Blow == FerryBlow.Lance).Time;
            var again = _strikes.Where(one => one.Strike.Blow == FerryBlow.EchoLance).ToList();
            Assert.That(again.Select(one => one.Strike.Id), Is.EquivalentTo(new[] { 0, 1 }), "each once, and nobody beside the lane");
            Assert.That(again.Single(one => one.Strike.Id == 0).Time - first, Is.EqualTo(_config.EchoLag).Within(0.1f));
            Assert.That(Vector2.Distance(Warden.Runner.At, stopped), Is.LessThan(1f), "as far as she ran");
        }

        [Test]
        public void In_the_first_stage_and_without_her_tricks_she_has_no_echo([Values(false, true)] bool cunning)
        {
            Warden.Cunning = cunning;
            if (!cunning)
            {
                ToSecondStage();
            }

            Stand(new Vector2(0f, -3f));
            Begin(FerryPhase.Lance, new Vector2(-9f, -3f), Vector2.right);
            Until(() => Warden.Phase != FerryPhase.Lance, 8f, "over", () =>
            {
                Level();
                Assert.That(Warden.Runner.IsThere || Warden.Stamper.IsThere, Is.False);
            });
        }

        [Test]
        public void Whatever_opens_her_breaks_her_echo_too()
        {
            ToSecondStage();
            Stand(new Vector2(0f, 3f));
            Begin(FerryPhase.Lance, new Vector2(-9f, -3f), Vector2.right);
            Until(() => Warden.Running, 2f, "she is off", Level);
            Step();
            Assert.That(Warden.Overcome(), Is.False, "not while she runs");
            Until(() => !Warden.Running, 4f, "she stops", Level);
            Assert.That(Warden.Runner.IsThere, Is.True);
            Assert.That(Warden.Overcome(), Is.True);
            Assert.That(Warden.Runner.IsThere, Is.False);
            Step();
            Assert.That(Count(FerryEvent.EchoBroke), Is.EqualTo(1));
            Assert.That(Count(FerryBlow.EchoLance), Is.Zero);
        }

        // ---- what the players' echoes leave on her --------------------------------------------------------------------------------

        [TestCase(FerryPhase.Stalk)]
        [TestCase(FerryPhase.Chop)]
        [TestCase(FerryPhase.Butt)]
        [TestCase(FerryPhase.Scoop)]
        [TestCase(FerryPhase.Stamp)]
        [TestCase(FerryPhase.Leap)]
        [TestCase(FerryPhase.Lance)]
        [TestCase(FerryPhase.Shove)]
        [TestCase(FerryPhase.Rock)]
        [TestCase(FerryPhase.Brace)]
        public void Enough_of_the_players_echoes_open_her_whatever_she_is_about(FerryPhase phase)
        {
            Begin(phase, new Vector2(-4f, -3f), Vector2.right);
            Assert.That(Warden.Overcome(), Is.True);
            Assert.That(Warden.Phase, Is.EqualTo(FerryPhase.Reel));
            Assert.That(Warden.OpenLength, Is.EqualTo(_config.StrainTime));
            Assert.That(Warden.Share, Is.EqualTo(_config.OpenShare));
        }

        [TestCase(FerryPhase.Rise)]
        [TestCase(FerryPhase.ToMast)]
        [TestCase(FerryPhase.Burst)]
        [TestCase(FerryPhase.TakeYoke)]
        [TestCase(FerryPhase.Reel)]
        [TestCase(FerryPhase.Down)]
        [TestCase(FerryPhase.Crashed)]
        [TestCase(FerryPhase.Slide)]
        public void But_not_while_she_is_open_already_gets_up_or_is_busy_with_the_ferry(FerryPhase phase)
        {
            Begin(phase, new Vector2(-4f, -3f), Vector2.right);
            Assert.That(Warden.Overcome(), Is.False);
            Assert.That(Warden.Phase, Is.EqualTo(phase));
        }

        [Test]
        public void Nor_before_the_fight_in_the_air_with_a_stage_due_or_beaten()
        {
            Assert.That(Warden.Overcome(), Is.False, "she waits");
            Stand(new Vector2(5f, -3f));
            Begin(FerryPhase.Leap, new Vector2(-4f, -3f), Vector2.right);
            Until(() => Warden.Flying, 2f, "off", Level);
            Step();
            Assert.That(Warden.Overcome(), Is.False, "in the air");
            Until(() => !Warden.Flying, 2f, "down", Level);
            Assert.That(Warden.Overcome(), Is.True, "and down again");

            Begin(FerryPhase.Stamp, new Vector2(-4f, -3f), Vector2.right);
            Until(() => Warden.Height > 0.3f, 2f, "up", Level);
            Assert.That(Warden.Overcome(), Is.False, "with both feet off the deck");

            Begin(FerryPhase.Stalk, new Vector2(-4f, -3f), Vector2.right);
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            Assert.That(Warden.Overcome(), Is.False, "the lashings are due");
            Warden.Beat();
            Assert.That(Warden.Overcome(), Is.False, "beaten");
        }

        [Test]
        public void One_opening_costs_her_no_more_than_its_share_then_she_tears_herself_loose()
        {
            Stand(new Vector2(-2f, -3f));
            Begin(FerryPhase.Stalk, new Vector2(-4f, -3f), Vector2.right);
            Assert.That(Warden.Overcome(), Is.True);
            Assert.That(Warden.Floor, Is.EqualTo(1f - _config.OpeningCosts).Within(0.001f));
            Warden.HealthLeft = Warden.Floor;
            Until(() => Warden.Phase == FerryPhase.Rise, 0.5f, "up", Level);
            Assert.That(Count(FerryEvent.TearsLoose), Is.EqualTo(1));
            Assert.That(Warden.Floor, Is.LessThan(_config.Stages[0]), "from now on it is the stage that counts again");
        }

        // ---- against habits -----------------------------------------------------------------------------------------------------

        [Test]
        public void One_chop_in_four_is_held_back_and_the_sign_knows_it()
        {
            Stand(new Vector2(-1.5f, -3f));
            ToSecondStage();
            int held = 0;
            const int chops = 400;
            for (int i = 0; i < chops; i++)
            {
                Begin(FerryPhase.Chop, new Vector2(-4f, -3f), Vector2.right);
                float longer = Warden.Tell - _config.Chop.Tell;
                held += longer > 0.01f ? 1 : 0;
                Assert.That(longer, Is.EqualTo(0f).Within(0.001f).Or.InRange(_config.HoldTime.x - 0.001f, _config.HoldTime.y + 0.001f));
            }

            Assert.That(held / (float)chops, Is.EqualTo(_config.HeldChops).Within(0.09f));

            for (int i = 0; i < 100 && Warden.Tell < _config.Chop.Tell + 0.01f; i++)
            {
                Begin(FerryPhase.Chop, new Vector2(-4f, -3f), Vector2.right);
            }

            _strikes.Clear();
            _events.Clear();
            float tell = Warden.Tell, began = _time, left = Warden.TimeToParry;
            Assert.That(left, Is.EqualTo(tell).Within(0.001f));
            Until(() => _strikes.Count > 0, 3f, "it comes down", () =>
            {
                Level();
                float now = Warden.TimeToParry;
                Assert.That(now, Is.EqualTo(tell - (_time - began)).Within(0.005f), "no jump in it");
            });
            Assert.That(_strikes[0].Time - began, Is.EqualTo(tell).Within(0.04f));
            Assert.That(Count(FerryEvent.HoldsBack), Is.EqualTo(1));
        }

        [TestCase(2.5f, FerryPhase.Chop, true)]
        [TestCase(9f, FerryPhase.Leap, true)]
        [TestCase(10.6f, FerryPhase.Leap, false)]
        public void Drinking_within_her_reach_is_answered_about_every_second_time(float gap, FerryPhase answer, bool reaches)
        {
            int answered = 0;
            for (int i = 0; i < 80; i++)
            {
                Make(i);
                var at = new Vector2(-4f + gap, -3f);
                Stand(at);
                Begin(FerryPhase.Rise, new Vector2(-4f, -3f), Vector2.right);
                Until(() => Warden.Phase == FerryPhase.Stalk, 2f, "up");
                _targets[0] = new BossTarget(0, new Vector3(at.x, 0f, at.y), true, drinking: true);
                Step();
                Step();
                answered += Warden.Phase == answer ? 1 : 0;
            }

            Assert.That(answered, Is.InRange(reaches ? 24 : 0, reaches ? 56 : 0));
        }

        [Test]
        public void She_leaps_to_where_somebody_who_runs_is_going_to_be()
        {
            var at = new Vector2(3f, -7f);
            void Runs()
            {
                at += Vector2.up * (5f * Dt);
                Stand(at);
                Level();
            }

            Stand(at);
            Begin(FerryPhase.Brace, new Vector2(-6f, 0f), Vector2.right);
            for (int i = 0; i < 36; i++)
            {
                Runs();
                Step();
            }

            Begin(FerryPhase.Leap, new Vector2(-6f, 0f), Vector2.right);
            Until(() => Warden.PhaseTime >= _config.Leap.Lock, 1f, "made up her mind", Runs);
            Assert.That(Warden.LandsAt.y - at.y, Is.InRange(2.5f, 4.2f));
            Assert.That(Warden.LandsAt.x, Is.EqualTo(at.x).Within(0.3f));
        }
    }
}
