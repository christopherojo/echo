using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Ferry Warden's blows in rows, how she loses her breath after them, and what is different for three and four.</summary>
    public class FerryWardenRowsTests
    {
        const float Dt = 1f / 60f;

        static readonly float[] Threes = { 0f, 0f, 1f };
        static readonly FerryPhase[] Blows = { FerryPhase.Chop, FerryPhase.Butt, FerryPhase.ButtAgain, FerryPhase.Scoop, FerryPhase.Stamp, FerryPhase.Leap, FerryPhase.Lance, FerryPhase.Shove };

        FerryWardenConfig _config;
        FerryBoat _boat;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<FerryStrike> _strikes = new List<FerryStrike>();

        FerryWardenBrain Warden => _boat.Warden;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<FerryWardenConfig>();
            _boat = new FerryBoat(_config, new Vector2[0], new Vector2(11.3f, 0f), Vector2.right);
            _targets.Clear();
            _strikes.Clear();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Stand(params Vector2[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, new Vector3(at[i].x, 0f, at[i].y), true));
            }
        }

        void Step() => _strikes.AddRange(_boat.Tick(Dt, Dt, _targets));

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

        /// <summary>One before her and one behind her wherever she goes, on a deck that lies level.</summary>
        void StayNear()
        {
            Stand(Warden.Position + Warden.Facing * 2.3f, Warden.Position - Warden.Facing * 2.3f);
            _boat.Lean.Reset();
        }

        void Fight()
        {
            Warden.Force(FerryPhase.Rise);
            Warden.Place(new Vector2(-4f, -3f), Vector2.right);
        }

        // ---- rows ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void In_a_row_the_next_blow_follows_after_a_short_beat_and_after_it_she_is_out_of_breath()
        {
            Fight();
            Warden.Chain.Set(Threes, 0.2f, 0.2f);
            bool struck = false, winded = false;
            int longest = 0, breaths = 0;
            float time = 0f, over = 0f, from = 0f;
            for (; time < 60f; time += Dt)
            {
                StayNear();
                Step();
                bool strikes = Blows.Contains(Warden.Phase);
                longest = Mathf.Max(longest, Warden.Chain.Begun);
                if (strikes && !struck && Warden.Chain.Begun > 1)
                {
                    Assert.That(time - over, Is.InRange(0.15f, 0.5f), "Only a short beat.");
                }

                over = struck && !strikes ? time : over;
                struck = strikes;
                if (Warden.IsWinded && !winded)
                {
                    breaths++;
                    from = time;
                }
                else if (winded && !Warden.IsWinded)
                {
                    Assert.That(time - from, Is.EqualTo(_config.WindedTime * Warden.Chain.OpenShare).Within(0.05f));
                }

                winded = Warden.IsWinded;
                if (winded)
                {
                    Assert.That(Warden.IsBare, Is.True);
                    Assert.That(Warden.Share, Is.EqualTo(1f));
                    Assert.That(Warden.Walking, Is.EqualTo(Vector2.zero));
                }
            }

            Assert.That(longest, Is.EqualTo(3));
            Assert.That(breaths, Is.GreaterThan(2));
        }

        [Test]
        public void Alone_a_blow_doesnt_take_her_breath()
        {
            Fight();
            int blows = 0;
            bool struck = false;
            for (float time = 0f; time < 40f; time += Dt)
            {
                StayNear();
                Step();
                bool strikes = Blows.Contains(Warden.Phase);
                blows += strikes && !struck ? 1 : 0;
                struck = strikes;
                Assert.That(Warden.IsWinded, Is.False);
            }

            Assert.That(blows, Is.GreaterThan(5));
        }

        [Test]
        public void Out_of_breath_the_deck_takes_her_and_the_longer_the_row_the_longer_she_lies_there()
        {
            Fight();
            Warden.Chain.Set(Threes, 0.2f, 0.2f);
            float time = 0f;
            Until(() => time > _config.WaryTime + 2f && !Warden.IsWinded, 20f, "she trusts her feet again", () =>
            {
                StayNear();
                time += Dt;
            });
            Until(() => Warden.IsWinded, 40f, "out of breath", StayNear);
            Assert.That(Warden.Grip, Is.EqualTo(_config.GripUnset), "her feet aren't set");
            float share = Warden.Chain.OpenShare;
            Assert.That(share, Is.EqualTo(1.4f).Within(0.001f), "after three");
            Until(() => Warden.IsOpen && Warden.Phase != FerryPhase.Slide, 5f, "down the deck and into something", () => _boat.Lean.Reset(new Vector2(0f, 5f)));
            float usual = Warden.Phase == FerryPhase.Brink ? _config.BrinkTime : _config.CrashTime;
            Assert.That(Warden.OpenLength, Is.EqualTo(usual * share).Within(0.001f));
            Assert.That(Warden.Chain.IsRunning, Is.False);
        }

        [Test]
        public void A_parried_chop_ends_the_row()
        {
            Fight();
            Warden.Chain.Set(new[] { 0f, 0f, 0f, 0f, 1f }, 0.2f, 0.2f);
            Until(() => Warden.Phase == FerryPhase.Chop && Warden.PhaseTime > _config.Chop.Tell, 60f, "a chop", StayNear);
            Assert.That(Warden.Parried(), Is.True);
            Assert.That(Warden.Chain.IsRunning, Is.False);
            Assert.That(Warden.OpenLength, Is.EqualTo(_config.ReelTime * Warden.Chain.OpenShare).Within(0.001f));
        }

        [Test]
        public void A_new_stage_ends_the_row_after_the_blow_that_runs()
        {
            Fight();
            Warden.Chain.Set(new[] { 0f, 0f, 0f, 0f, 1f }, 0.2f, 0.2f);
            Until(() => Warden.Chain.Begun == 2, 30f, "in the middle of a row", StayNear);
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() => !Blows.Contains(Warden.Phase), 5f, "the blow is over", StayNear);
            Until(() => Warden.Phase == FerryPhase.ToMast, 0.1f, "to the mast at once", StayNear);
            Assert.That(Warden.Chain.Length, Is.Zero);
        }

        // ---- three and four -------------------------------------------------------------------------------------------------------

        /// <summary>She stands at a place and has been there long enough for the deck to have settled.</summary>
        void Settle(Vector2 at, Vector2 facing)
        {
            for (int i = 0; i < 240; i++)
            {
                Warden.Force(FerryPhase.Reel);
                Warden.Place(at, facing);
                Step();
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Of_four_three_are_heavy_enough_and_one_is_free_for_something_else(bool three)
        {
            // The fourth stands by the mast; or two of them hold the deck from across.
            Stand(new Vector2(-1.4f, 9.3f), new Vector2(0f, 9.3f), three ? new Vector2(1.4f, 9.3f) : new Vector2(-1f, -9.3f), three ? new Vector2(0f, -1.2f) : new Vector2(1f, -9.3f));
            Settle(new Vector2(0f, 6.9f), Vector2.up);
            Warden.Force(FerryPhase.Chop);
            bool slips = false;
            for (float t = 0f; t < 2.3f; t += Dt)
            {
                Step();
                slips |= Warden.Phase == FerryPhase.Slide;
            }

            Assert.That(slips, Is.EqualTo(three));
        }

        [Test]
        public void One_and_two_weigh_what_they_did_and_all_of_four_dont_throw_her_off_set_feet()
        {
            Assert.That(_boat.PlayerWeight(1), Is.EqualTo(_config.WeightAlone));
            Assert.That(_boat.PlayerWeight(2), Is.EqualTo(_config.WeightTogether));
            float place = 6.9f / _config.DeckHalf.y, edge = 9.3f / _config.DeckHalf.y;
            for (int players = 3; players <= 4; players++)
            {
                float all = _config.Weight(0) * place + players * _boat.PlayerWeight(players) * edge;
                Assert.That(all, Is.LessThan(_config.GripSet), $"{players} of them");
                Assert.That(all - _boat.PlayerWeight(players) * edge, Is.GreaterThan(_config.GripUnset), $"{players} but one");
            }
        }

        [Test]
        public void Of_four_she_leaves_nobody_alone()
        {
            Vector2[] places = { new Vector2(-10f, 2f), new Vector2(10f, 2f), new Vector2(-2f, -7f), new Vector2(2f, 7f) };
            Fight();
            Stand(places);
            var struck = new HashSet<int>();
            for (float time = 0f; time < 120f; time += Dt)
            {
                Stand(places);
                _boat.Lean.Reset();
                Step();
                struck.UnionWith(_strikes.Select(one => one.Id));
                _strikes.Clear();
            }

            Assert.That(struck, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
        }

        [Test]
        public void On_the_hardest_she_leaps_from_one_to_the_next()
        {
            // Ever farther away, so that she has a use for it.
            var places = new[] { new Vector2(-11f, 3f), new Vector2(11f, 3f), new Vector2(-11f, -3f), new Vector2(11f, -3f) };
            Warden.Pressure = 2;
            Warden.Tricks = 1.7f;
            Fight();
            Warden.HealthLeft = _config.Stages[0] - 0.01f;
            int leaps = 0, most = 0;
            bool leapt = false;
            for (float time = 0f; time < 120f; time += Dt)
            {
                // Not on the spot: whoever stays put is run down with the lance instead.
                Stand(places.Select(at => time % 4f < 2f ? at : at - new Vector2(0f, Mathf.Sign(at.y) * 2.5f)).ToArray());
                _boat.Lean.Reset();
                Step();
                bool leaping = Warden.Phase == FerryPhase.Leap && Warden.PhaseTime < 0.1f;
                leaps = leaping && !leapt ? leaps + 1 : Warden.Phase == FerryPhase.Leap ? leaps : 0;
                leapt = leaping;
                most = Mathf.Max(most, leaps);
            }

            Assert.That(most, Is.InRange(2, 4), "One after another, but not without end.");
        }
    }
}
