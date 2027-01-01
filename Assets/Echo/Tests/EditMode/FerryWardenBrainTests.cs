using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Echo.Tests.EditMode
{
    /// <summary>The Ferry Warden's fight without a scene: what her moves do, when the deck takes her with it, and what the loads are good for.</summary>
    public class FerryWardenBrainTests
    {
        const float Dt = 1f / 60f;

        static readonly Vector2[] Loads =
        {
            new Vector2(-8f, 5.5f), new Vector2(0f, 7.4f), new Vector2(8f, 5.5f), new Vector2(8f, -5.5f), new Vector2(0f, -7.4f), new Vector2(-8f, -5.5f),
        };

        FerryWardenConfig _config;
        FerryBoat _boat;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<FerryStrike> _strikes = new List<FerryStrike>();
        readonly List<FerryHappening> _events = new List<FerryHappening>();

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
            _targets.Clear();
            _strikes.Clear();
            _events.Clear();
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
            _strikes.AddRange(_boat.Tick(Dt, Dt, _targets));
            _events.AddRange(_boat.Events);
        }

        void Run(float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                each?.Invoke();
                Step();
            }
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

        int Count(FerryEvent what) => _events.Count(one => one.What == what);

        /// <summary>She stands at a place and has been there long enough for the deck to have settled.</summary>
        void Settle(Vector2 at, Vector2 facing)
        {
            Warden.Force(FerryPhase.Reel);
            Warden.Place(at, facing);
            for (int i = 0; i < 240; i++)
            {
                Warden.Force(FerryPhase.Reel);
                Step();
            }

            _strikes.Clear();
            _events.Clear();
        }

        // ---- her blows ------------------------------------------------------------------------------------------------------

        [Test]
        public void She_waits_until_the_fight_begins_and_turns_round_first()
        {
            Stand(new Vector2(-11f, 0f));
            Run(3f);
            Assert.That(Warden.Phase, Is.EqualTo(FerryPhase.Waiting));

            Warden.Begin();
            Until(() => Warden.Phase == FerryPhase.Stalk, _config.EntranceTime + 0.2f, "on her feet");

            Assert.That(Warden.Facing.x, Is.LessThan(-0.99f), "towards them");
            Assert.That(Count(FerryEvent.Stomped), Is.EqualTo(2));
            Assert.That(_strikes, Is.Empty);
        }

        [TestCase(FerryPhase.Chop, FerryBlow.Chop, 2.5f)]
        [TestCase(FerryPhase.Butt, FerryBlow.Butt, 2.2f)]
        [TestCase(FerryPhase.Scoop, FerryBlow.Scoop, 3f)]
        [TestCase(FerryPhase.Stamp, FerryBlow.Stamp, 2.5f)]
        [TestCase(FerryPhase.Leap, FerryBlow.Leap, 9f)]
        [TestCase(FerryPhase.Lance, FerryBlow.Lance, 8f)]
        public void Each_move_hits_who_stays_where_they_are_and_only_once(FerryPhase phase, FerryBlow blow, float gap)
        {
            Settle(new Vector2(-4f, -3f), Vector2.right);
            Stand(new Vector2(-4f + gap, -3f));
            Warden.Force(phase);
            Until(() => Warden.Phase != phase, 5f, "over");

            Assert.That(_strikes.Select(one => one.Blow), Is.EqualTo(new[] { blow }));
        }

        /// <summary>The oar as it is drawn (measured on the model), and a player's own half width.</summary>
        [TestCase(FerryPhase.Chop, 3.9f, 0f, true)]
        [TestCase(FerryPhase.Chop, 4.3f, 0f, false)]
        [TestCase(FerryPhase.Chop, 2.5f, 0.55f, true)]
        [TestCase(FerryPhase.Chop, 2.5f, -0.85f, false)]
        [TestCase(FerryPhase.Butt, 2.6f, 0f, true)]
        [TestCase(FerryPhase.Butt, 3f, 0f, false)]
        [TestCase(FerryPhase.Butt, 1.8f, 0.9f, false)]
        [TestCase(FerryPhase.Scoop, 3.8f, 0.33f, true)]
        [TestCase(FerryPhase.Scoop, 2.5f, 1.05f, true)]
        [TestCase(FerryPhase.Scoop, 2.5f, -0.7f, false)]
        [TestCase(FerryPhase.Stamp, 0f, -2.8f, true)]
        [TestCase(FerryPhase.Stamp, 0f, 3.1f, false)]
        [TestCase(FerryPhase.Shove, 3.6f, 0f, true)]
        [TestCase(FerryPhase.Shove, 3f, 1.1f, false)]
        public void A_blow_reaches_as_far_as_the_oar_does_and_no_further(FerryPhase phase, float ahead, float right, bool caught)
        {
            Warden.Force(FerryPhase.Rise);
            Warden.Place(new Vector2(-4f, -3f), Vector2.right);
            Warden.Force(phase);
            float tell = Warden.Move.Tell;
            Until(() => Warden.Phase != phase, 4f, "over", () =>
            {
                // The first keeps her where she is; the second steps in just before it lands.
                Vector2 late = Warden.Position + Warden.Facing * ahead + FerryWardenBrainRight(Warden.Facing) * right;
                Stand(new Vector2(-2.5f, -3f), Warden.PhaseTime > tell - 0.05f ? late : new Vector2(9f, 8f));
                _boat.Lean.Reset();
            });

            Assert.That(_strikes.Count(one => one.Id == 1), Is.EqualTo(caught ? 1 : 0));
        }

        [Test]
        public void The_scoop_throws_over_her_shoulder_and_passes_under_a_jump()
        {
            Settle(new Vector2(-4f, -3f), Vector2.right);
            Stand(new Vector2(-1.5f, -3f));
            Warden.Force(FerryPhase.Scoop);
            Run(1.2f);
            Assert.That(_strikes.Single().Way.x, Is.LessThan(-0.9f));

            _strikes.Clear();
            _targets[0] = new BossTarget(0, new Vector3(-1.5f, 1f, -3f), true);
            Warden.Place(new Vector2(-4f, -3f), Vector2.right);
            Warden.Force(FerryPhase.Scoop);
            Run(1.2f);
            Assert.That(_strikes, Is.Empty);
        }

        [Test]
        public void A_step_aside_after_she_has_made_up_her_mind_is_enough()
        {
            Settle(new Vector2(-4f, -3f), Vector2.right);
            Stand(new Vector2(-1.5f, -3f));
            Warden.Force(FerryPhase.Chop);
            Until(() => Warden.PhaseTime >= _config.Chop.Lock, 1f, "made up");
            Stand(new Vector2(-1.5f, -4.6f));
            Run(1f);

            Assert.That(_strikes, Is.Empty);
        }

        [Test]
        public void A_parried_chop_opens_her_but_a_parried_butt_only_stops()
        {
            Settle(new Vector2(-4f, -3f), Vector2.right);
            Stand(new Vector2(-1.8f, -3f));
            Warden.Force(FerryPhase.Chop);
            Until(() => _strikes.Count > 0, 2f, "the chop");
            Assert.That(Warden.Parried(), Is.True);
            Assert.That(Warden.Phase, Is.EqualTo(FerryPhase.Reel));
            Assert.That(Warden.Share, Is.EqualTo(_config.OpenShare));

            Warden.Force(FerryPhase.Butt);
            _strikes.Clear();
            Until(() => _strikes.Count > 0, 2f, "the butt");
            Assert.That(Warden.Parried(), Is.False);
            Assert.That(Warden.IsOpen, Is.False);
        }

        [Test]
        public void The_blade_tells_of_a_blow_that_can_be_parried_and_of_no_other()
        {
            foreach (FerryPhase phase in new[] { FerryPhase.Chop, FerryPhase.Butt, FerryPhase.Scoop, FerryPhase.Stamp, FerryPhase.Leap, FerryPhase.Lance })
            {
                Settle(new Vector2(-4f, -3f), Vector2.right);
                Stand(new Vector2(-1.5f, -3f));
                Warden.Force(phase);
                Step();
                bool parry = phase == FerryPhase.Chop || phase == FerryPhase.Butt;
                Assert.That(Warden.TimeToParry < 2f, Is.EqualTo(parry), $"{phase}: the glint");
                Assert.That(Warden.TimeToHeavy(_targets[0]) >= 0f, Is.EqualTo(!parry), $"{phase}: the red sign");
            }
        }

        // ---- the lean -------------------------------------------------------------------------------------------------------

        [Test]
        public void Both_players_at_her_side_make_a_chop_there_carry_her_off_her_feet_and_into_the_rail()
        {
            Stand(new Vector2(-1f, 9.3f), new Vector2(1f, 9.3f));
            Settle(new Vector2(0f, 6.9f), Vector2.up);
            Warden.Force(FerryPhase.Chop);
            Until(() => Warden.Phase == FerryPhase.Crashed, 5f, "into the rail");

            Assert.That(Count(FerryEvent.Slips), Is.EqualTo(1));
            Assert.That(Count(FerryEvent.RailBroke), Is.EqualTo(1));
            Assert.That(_boat.Deck.Rails.Count(rail => rail.Broken), Is.EqualTo(1));
            Assert.That(Warden.Share, Is.EqualTo(_config.OpenShare));
            Assert.That(_boat.Deck.ToEdge(Warden.Position), Is.GreaterThan(0.9f), "on board");
        }

        [Test]
        public void One_who_stands_across_from_her_holds_the_deck_and_so_her()
        {
            Stand(new Vector2(0f, 9.3f), new Vector2(0f, -9.3f));
            Settle(new Vector2(0f, 6.9f), Vector2.up);
            Warden.Force(FerryPhase.Chop);
            Run(2.3f);

            Assert.That(Count(FerryEvent.Slips), Is.Zero);
        }

        [Test]
        public void Alone_one_is_heavy_enough_too()
        {
            Stand(new Vector2(0f, 9.4f));
            Settle(new Vector2(0f, 7.1f), Vector2.up);
            Warden.Force(FerryPhase.Chop);
            Until(() => Warden.IsOpen, 5f, "open");
            Assert.That(Count(FerryEvent.Slips), Is.EqualTo(1));
        }

        [Test]
        public void With_her_feet_set_she_stands_even_there()
        {
            Stand(new Vector2(-1f, 9.3f), new Vector2(1f, 9.3f));
            Settle(new Vector2(0f, 6.9f), Vector2.up);
            Warden.Force(FerryPhase.Butt);
            Run(1f);

            Assert.That(_boat.Lean.Steepness, Is.GreaterThan(_config.GripUnset));
            Assert.That(Count(FerryEvent.Slips), Is.Zero);
        }

        [Test]
        public void At_the_same_side_a_third_time_she_braces_herself_and_then_trusts_her_feet_again()
        {
            var seen = new List<FerryPhase>();
            for (int i = 0; i < 4; i++)
            {
                Stand(new Vector2(-1f, 9.3f), new Vector2(1f, 9.3f));
                Settle(new Vector2(0f, 6.9f), Vector2.up);
                Warden.Force(FerryPhase.Chop);
                Until(() => Warden.IsOpen && Warden.Phase != FerryPhase.Slide || Warden.Phase == FerryPhase.Brace, 5f, $"time {i + 1}");
                seen.Add(Warden.Phase);
                if (Warden.Phase == FerryPhase.Brace)
                {
                    Until(() => Warden.Phase == FerryPhase.Stalk, _config.BraceTime + 0.2f, "lets go");
                }
            }

            Assert.That(seen, Is.EqualTo(new[] { FerryPhase.Crashed, FerryPhase.Brink, FerryPhase.Brace, FerryPhase.Brink }));
            Assert.That(_config.BrinkTime, Is.LessThan(_config.CrashTime), "a rail that is gone is worth less");
        }

        [Test]
        public void In_the_air_she_weighs_nothing_and_comes_down_hard()
        {
            Stand(new Vector2(-9f, 0f));
            Settle(new Vector2(10f, 0f), Vector2.left);
            float before = _boat.Lean.Angle.x;
            Warden.Force(FerryPhase.Leap);
            Until(() => Warden.Flying, 2f, "off");
            Until(() => !Warden.Flying, 2f, "down", () => Assert.That(Warden.Weight, Is.Zero));
            Run(0.6f);

            Assert.That(before, Is.GreaterThan(1.2f), "her end was down");
            Assert.That(_boat.Lean.Angle.x, Is.LessThan(-2f), "now the other one is");
        }

        [Test]
        public void She_can_only_slide_into_the_mast_when_it_lies_below_her_and_that_opens_her_too()
        {
            Stand(new Vector2(-12.4f, 0f), new Vector2(-12.4f, 1f));
            Settle(new Vector2(3.5f, 0f), Vector2.left);
            _boat.Lean.Reset(new Vector2(-6f, 0f));
            Warden.Force(FerryPhase.Chop);
            Until(() => Warden.Phase == FerryPhase.Crashed, 6f, "into the mast", () => _boat.Lean.Reset(new Vector2(-6f, 0f)));

            Assert.That(Warden.AtMast, Is.True);
            Assert.That(_boat.Deck.Rails.Any(rail => rail.Broken), Is.False);
        }

        // ---- the loads ------------------------------------------------------------------------------------------------------

        [Test]
        public void A_load_stays_tied_down_until_somebody_strikes_it()
        {
            Make(7, new Vector2(0f, 3f));
            _boat.Lean.Reset(new Vector2(0f, -6f));
            Run(1f, () => _boat.Lean.Reset(new Vector2(0f, -6f)));
            Assert.That(_boat.Loads[0].Position, Is.EqualTo(new Vector2(0f, 3f)));

            _boat.StrikeLoad(0, Vector2.left, heavy: false);
            Run(1.5f, () => _boat.Lean.Reset(new Vector2(0f, -6f)));

            Assert.That(Count(FerryEvent.LoadLoose), Is.EqualTo(1));
            Assert.That(_boat.Loads[0].Velocity.y, Is.LessThan(-1f), "down the deck");
        }

        [Test]
        public void A_load_at_speed_from_behind_takes_her_feet_away_and_breaks()
        {
            Make(7, new Vector2(4f, 6f));
            Settle(new Vector2(4f, -5f), Vector2.down);
            Warden.Force(FerryPhase.Rise); // she just stands there
            _boat.StrikeLoad(0, Vector2.down, heavy: true);
            Until(() => Warden.Phase == FerryPhase.Down, 6f, "felled", () =>
            {
                Warden.Force(FerryPhase.Stalk);
                Warden.Place(new Vector2(4f, -5f), Vector2.down);
                _boat.Lean.Reset(new Vector2(0f, -5f));
            });

            Assert.That(_boat.Loads[0].State, Is.EqualTo(FerryLoadState.Gone));
            Assert.That(Count(FerryEvent.LoadBroke), Is.EqualTo(1));
            Assert.That(Warden.Share, Is.EqualTo(_config.OpenShare));
        }

        [Test]
        public void One_that_she_sees_coming_she_stops_and_sends_back()
        {
            Make(7, new Vector2(4f, 6f));
            Warden.Force(FerryPhase.Rise);
            _boat.StrikeLoad(0, Vector2.down, heavy: true);
            Until(() => Warden.Phase == FerryPhase.Shove, 6f, "stopped", () =>
            {
                Warden.Force(FerryPhase.Stalk);
                Warden.Place(new Vector2(4f, -5f), Vector2.up);
                _boat.Lean.Reset(new Vector2(0f, -5f));
            });
            Stand(new Vector2(-6f, -5f));
            Run(0.55f);
            Assert.That(Warden.TimeToHeavy(_targets[0]), Is.Positive, "the red sign");
            Until(() => _strikes.Count > 0, 3f, "hit");

            Assert.That(_strikes[0].Blow, Is.EqualTo(FerryBlow.Shoved));
            Assert.That(Count(FerryEvent.Felled), Is.Zero);
        }

        [Test]
        public void A_load_at_speed_hurts_whoever_stands_in_its_way_once_and_nobody_above_it()
        {
            Make(7, new Vector2(4f, 6f));
            Stand(new Vector2(4f, -2f));
            Warden.Force(FerryPhase.Reel);
            Warden.Place(new Vector2(-10f, 0f), Vector2.right);
            _boat.StrikeLoad(0, Vector2.down, heavy: true);
            void Steep() => _boat.Lean.Reset(new Vector2(0f, -5f));
            Until(() => _strikes.Count > 0, 6f, "hit", Steep);
            Run(0.5f, Steep);
            Assert.That(_strikes.Count(one => one.Blow == FerryBlow.Load), Is.EqualTo(1));

            Make(7, new Vector2(4f, 6f));
            Warden.Force(FerryPhase.Reel);
            Warden.Place(new Vector2(-10f, 0f), Vector2.right);
            _targets.Add(new BossTarget(0, new Vector3(4f, 1.3f, -2f), true));
            _boat.StrikeLoad(0, Vector2.down, heavy: true);
            Run(4f, Steep);
            Assert.That(_strikes.Where(one => one.Blow == FerryBlow.Load), Is.Empty);
        }

        [Test]
        public void A_loose_load_stops_at_a_whole_rail_and_goes_overboard_where_it_is_broken()
        {
            Make(7, new Vector2(-6f, 5f));
            _boat.StrikeLoad(0, Vector2.up, heavy: true);
            void Steep() => _boat.Lean.Reset(new Vector2(0f, 6f));
            Run(3f, Steep);
            Assert.That(_boat.Loads[0].State, Is.EqualTo(FerryLoadState.Loose));
            Assert.That(_boat.Deck.ToEdge(_boat.Loads[0].Position), Is.GreaterThan(_config.LoadRadius - 0.05f));

            // She takes that piece of rail with her.
            Vector2 at = _boat.Loads[0].Position;
            FerryRail rail = _boat.Deck.RailAt(at, 0);
            Warden.Place(new Vector2(rail.Middle.x, 6f), Vector2.up);
            Warden.Force(FerryPhase.Chop);
            Until(() => rail.Broken || _boat.Loads[0].State == FerryLoadState.Gone, 4f, "the rail or the load", Steep);
            if (_boat.Loads[0].State != FerryLoadState.Gone)
            {
                Until(() => Count(FerryEvent.LoadOver) == 1, 4f, "overboard", Steep);
            }
        }

        // ---- the stages -----------------------------------------------------------------------------------------------------

        [Test]
        public void At_two_thirds_every_lashing_bursts_and_at_one_third_she_takes_the_ballast_and_rocks_the_deck()
        {
            Make(3, Loads);
            Stand(new Vector2(-9f, 0f));
            Warden.Force(FerryPhase.Reel);
            Warden.Place(new Vector2(5f, 0f), Vector2.left);
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() => Warden.Phase == FerryPhase.Burst, 8f, "strikes the deck");
            Until(() => Count(FerryEvent.LashingsBurst) == 1, 2f, "burst");
            Assert.That(_boat.Loads.Any(load => load.State == FerryLoadState.Lashed), Is.False);
            Assert.That(Warden.Stage, Is.EqualTo(1));

            Warden.HealthLeft = _config.Stages[1] - 0.01f;
            Until(() => Warden.HasYoke, 25f, "the ballast");
            Assert.That(Warden.Weight, Is.EqualTo(_config.Weight(2)));
            Until(() => Warden.Phase == FerryPhase.Rock, 4f, "rocks it");
            float least = 0f, most = 0f;
            Until(() => Warden.Phase != FerryPhase.Rock, 6f, "done", () =>
            {
                least = Mathf.Min(least, _boat.Lean.Angle.x);
                most = Mathf.Max(most, _boat.Lean.Angle.x);
            });
            Assert.That(most, Is.GreaterThan(1.5f), "one way");
            Assert.That(least, Is.LessThan(-1.5f), "and the other");
        }

        [Test]
        public void With_the_lashings_burst_she_shows_at_once_what_a_loose_load_is_for()
        {
            Make(3, Loads);
            Stand(new Vector2(-3f, -3f));
            Warden.Force(FerryPhase.Reel);
            Warden.Place(new Vector2(5f, 3f), Vector2.left);
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() => Count(FerryEvent.LashingsBurst) == 1, 8f, "burst");
            Until(() => Warden.Phase == FerryPhase.Shove, 6f, "sends one");
            Until(() => _strikes.Any(one => one.Blow == FerryBlow.Shoved), 3f, "and it hits who stays there");
        }

        [Test]
        public void Nobody_strikes_her_past_a_stage_she_gets_up_for_it_at_once_and_nothing_keeps_her_from_the_ballast()
        {
            Make(3, Loads);
            Stand(new Vector2(-9f, 0f));
            Assert.That(Warden.Floor, Is.EqualTo(_config.Stages[0]).Within(0.02f));

            // Wide open, and struck down to where the lashings are due.
            Warden.HealthLeft = 0.8f;
            Warden.Force(FerryPhase.Chop);
            Warden.Place(new Vector2(5f, 3f), Vector2.left);
            Run(0.3f);
            Assert.That(Warden.Parried(), Is.True);
            Warden.HealthLeft = Warden.Floor;
            float open = 0f;
            Until(() => Warden.Phase == FerryPhase.ToMast, 3f, "up", () => open += Warden.IsOpen ? Dt : 0f);
            Until(() => Warden.Phase == FerryPhase.Burst, 6f, "burst");
            Assert.That(open, Is.LessThan(1f), "she doesn't lie there while blows do nothing");
            Until(() => Warden.Phase == FerryPhase.Stalk, 4f, "up again");
            Assert.That(Warden.Floor, Is.EqualTo(_config.Stages[1]).Within(0.02f));

            // On her way to the mast: neither the deck nor a load takes her off her feet.
            Warden.HealthLeft = Warden.Floor;
            Until(() => Warden.Phase == FerryPhase.ToMast, 6f, "to the mast");
            Assert.That(Warden.Floor, Is.GreaterThan(0f), "not beaten before she has it");
            Until(() => Warden.HasYoke, 12f, "the ballast", () =>
            {
                _boat.Lean.Kick(new Vector2(0.4f, 0f));
                Assert.That(Warden.Phase, Is.EqualTo(FerryPhase.ToMast).Or.EqualTo(FerryPhase.TakeYoke));
            });
            Assert.That(Warden.Floor, Is.Zero, "from here on she can be beaten");
        }

        [Test]
        public void Both_at_the_side_she_rocks_down_last_make_her_lose_her_feet()
        {
            _config.RockSwings = 3;
            Warden.Force(FerryPhase.Reel);
            Warden.HealthLeft = 0.2f;
            Stand(new Vector2(-8f, 3f), new Vector2(-8f, -3f));
            Until(() => Warden.Phase == FerryPhase.Rock, 20f, "rocks it");
            Until(() => Warden.Swing == _config.RockSwings - 1, 6f, "the last swing");
            float side = Warden.SwingsRight ? FerryWardenBrainRight(Warden.Facing).x : -FerryWardenBrainRight(Warden.Facing).x;
            Stand(new Vector2(12f * Mathf.Sign(side), 2f), new Vector2(12f * Mathf.Sign(side), -2f));
            Until(() => Warden.IsOpen, 4f, "off her feet");
        }

        [Test]
        public void While_she_rocks_the_deck_the_lead_comes_down_beside_her_on_the_side_that_goes_down()
        {
            Warden.Force(FerryPhase.Reel);
            Warden.HealthLeft = 0.2f;
            Stand(new Vector2(-8f, 3f), new Vector2(-8f, -3f));
            Until(() => Warden.Phase == FerryPhase.Rock, 20f, "rocks it");
            Until(() => Warden.Swing == 1, 3f, "the second swing");
            _strikes.Clear();
            Vector2 down = FerryWardenBrainRight(Warden.Facing) * (Warden.SwingsRight ? 1f : -1f);
            Stand(Warden.Position + down * 2f, Warden.Position - down * 2f, Warden.Position + down * 6f, Warden.Position + down * 1.5f + Warden.Facing * 1.6f);
            Assert.That(Warden.TimeToHeavy(_targets[0]), Is.GreaterThan(0.5f), "the red sign has time");
            Assert.That(Warden.TimeToHeavy(_targets[1]), Is.Negative, "not behind it");
            Assert.That(Warden.TimeToHeavy(_targets[2]), Is.Negative, "nor further out, where one weighs most");
            Assert.That(Warden.TimeToHeavy(_targets[3]), Is.Negative, "nor before her");
            Until(() => Warden.Swing == 2, 3f, "the third swing");
            Assert.That(_strikes.Count(one => one.Blow == FerryBlow.Ballast), Is.EqualTo(1));
            Assert.That(_strikes.Single(one => one.Blow == FerryBlow.Ballast).Id, Is.Zero);
        }

        static Vector2 FerryWardenBrainRight(Vector2 way) => new Vector2(way.y, -way.x);

        // ---- the whole fight ------------------------------------------------------------------------------------------------

        [Test]
        public void Who_camps_or_holds_a_charged_blow_far_from_her_is_run_down()
        {
            foreach (bool charges in new[] { false, true })
            {
                Make(5);
                float t = 0f;
                void Stay()
                {
                    t += Dt;
                    Stand(new Vector2(-9f, charges ? -4f + Mathf.PingPong(t * 4f, 6f) : -4f));
                    Warden.Charging(0, charges ? t : 0f);
                }

                // Kept busy far away from them for a while.
                for (float busy = 0f; busy < _config.CampTime + 0.5f; busy += Dt)
                {
                    Stay();
                    Warden.Force(FerryPhase.Rise);
                    Warden.Place(new Vector2(9f, -4f), Vector2.left);
                    Step();
                }

                Until(() => Warden.Phase == FerryPhase.Lance, 2.5f, charges ? "at the charger" : "at the camper", Stay);
            }
        }

        [Test]
        public void Just_up_again_she_minds_her_feet_for_a_while()
        {
            Stand(new Vector2(11f, 2f));
            Warden.Force(FerryPhase.Rise);
            Warden.Place(new Vector2(9f, 0f), Vector2.right);
            Until(() => Warden.Phase != FerryPhase.Rise, 2f, "up");
            Until(() => Warden.Grip > 0f && Warden.IsBare, 6f, "a blow of hers");
            Assert.That(Warden.Grip, Is.GreaterThanOrEqualTo(_config.GripSet), "sets them well");
            Run(_config.WaryTime);
            Warden.Force(FerryPhase.Scoop);
            Run(_config.Scoop.Tell + 0.1f);
            Assert.That(Warden.Grip, Is.EqualTo(_config.GripUnset), "and then forgets it again");
        }

        [Test]
        public void Whoever_only_strikes_while_she_stands_firm_gets_a_stamp()
        {
            Stand(new Vector2(2f, -3f));
            Warden.Force(FerryPhase.Rise);
            Warden.Place(new Vector2(-0.5f, -3f), Vector2.right);
            Until(() => Warden.Phase == FerryPhase.Stalk, 2f, "stands");
            Warden.Hurt(_config.Patience + 5f);
            Until(() => Warden.Phase == FerryPhase.Stamp, 0.5f, "enough");
        }

        /// <summary>Minutes of play against somebody who runs about: nothing goes overboard that shouldn't, and she never stops.</summary>
        [Test]
        public void Through_a_long_fight_she_stays_on_board_uses_every_move_and_never_gets_stuck([Values(1, 2)] int players, [Values(1, 2, 3)] int seed, [Values(false, true)] bool cunning)
        {
            Make(seed, Loads);
            Warden.Cunning = cunning;
            var dice = new Random(seed * 77);
            var at = new Vector2[players];
            var to = new Vector2[players];
            for (int i = 0; i < players; i++)
            {
                at[i] = to[i] = new Vector2(-11f, i * 2f - 1f);
            }

            Warden.Begin();
            var seen = new HashSet<FerryPhase>();
            FerryPhase phase = Warden.Phase;
            float inPhase = 0f, time = 0f, open = 0f;
            int shoves = 0;
            const float length = 240f;
            for (; time < length; time += Dt)
            {
                Warden.HealthLeft = 1f - time / length;
                for (int i = 0; i < players; i++)
                {
                    if (Vector2.Distance(at[i], to[i]) < 0.3f || dice.Next(90) == 0)
                    {
                        // Mostly near her, on the side the deck goes down.
                        Vector2 wish = Warden.Position + new Vector2(dice.Next(-3, 4), dice.Next(-3, 4)) + _boat.Lean.Downhill * 2f;
                        to[i] = _boat.Deck.Keep(dice.Next(4) == 0 ? new Vector2(dice.Next(-12, 13), dice.Next(-9, 10)) : wish, 0.6f, 0.4f);
                        if (dice.Next(Warden.Stage == 0 ? 60 : 12) == 0)
                        {
                            _boat.StrikeLoad(dice.Next(Loads.Length), Warden.Position - at[i], true);
                        }
                    }

                    at[i] = Vector2.MoveTowards(at[i], to[i], 6f * Dt);
                }

                Stand(at);
                Step();
                seen.Add(Warden.Phase);
                open += Warden.IsOpen ? Dt : 0f;
                shoves += Warden.Phase == FerryPhase.Shove && phase != FerryPhase.Shove ? 1 : 0;
                inPhase = Warden.Phase == phase ? inPhase + Dt : 0f;
                phase = Warden.Phase;
                Assert.That(inPhase, Is.LessThan(9f), $"stuck in {phase} at {time:F0} s");
                Assert.That(_boat.Deck.ToEdge(Warden.Position), Is.GreaterThan(0.8f), $"on board in {phase} at {time:F0} s");
                Assert.That(Warden.Position.magnitude, Is.GreaterThan(_config.MastRadius), $"not in the mast, in {phase}");
                Assert.That(Warden.Facing.magnitude, Is.EqualTo(1f).Within(0.01f));
                foreach (FerryEcho echo in new[] { Warden.Stamper, Warden.Runner })
                {
                    Assert.That(!echo.IsThere || cunning && _boat.Deck.ToEdge(echo.At) > 0.8f, $"echo {echo.Id} at {echo.At}");
                }

                foreach (FerryLoad load in _boat.Loads)
                {
                    Assert.That(load.State == FerryLoadState.Gone || _boat.Deck.ToEdge(load.Position) > -0.8f, $"load {load.Id} at {load.Position}");
                    Assert.That(load.Velocity.magnitude, Is.LessThan(16f));
                }
            }

            FerryPhase[] all = { FerryPhase.Chop, FerryPhase.Butt, FerryPhase.ButtAgain, FerryPhase.Scoop, FerryPhase.Stamp, FerryPhase.Leap, FerryPhase.Lance, FerryPhase.Burst, FerryPhase.TakeYoke, FerryPhase.Rock, FerryPhase.Slide };
            TestContext.WriteLine($"open {open / length:P0}; {shoves} shoves; {string.Join(", ", _events.GroupBy(one => one.What).Select(one => $"{one.Key} {one.Count()}"))}; strikes {string.Join(", ", _strikes.GroupBy(one => one.Blow).Select(one => $"{one.Key} {one.Count()}"))}");
            // The second thrust is for who stays before her after the first, and nobody here does that on purpose.
            Assert.That(all.Where(one => !seen.Contains(one) && !(cunning && one == FerryPhase.ButtAgain)), Is.Empty, "never seen");
            Assert.That(open / length, Is.InRange(0.05f, 0.5f), "share of the time she is wide open");
        }
    }
}
