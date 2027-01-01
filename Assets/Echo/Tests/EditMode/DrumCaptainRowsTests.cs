using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Drum Captain's moves in rows, the breath she gets after them, and what is different for three and four.</summary>
    public class DrumCaptainRowsTests
    {
        const float Dt = 1f / 60f, Radius = 15.5f;

        static readonly float[] Threes = { 0f, 0f, 1f };

        DrumCaptainConfig _config;
        DrumCaptainBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<DrumStrike> _strikes = new List<DrumStrike>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DrumCaptainConfig>();
            Make(7);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Make(int seed)
        {
            // What came to her later is in DrumCaptainTricksTests and DrumCaptainEchoTests.
            _brain = new DrumCaptainBrain(_config, Vector2.zero, Radius, new Vector2(0f, 9f), Vector2.up, seed) { Plain = true };
            _targets.Clear();
            _strikes.Clear();
        }

        void Stand(params Vector2[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, On(at[i]), true));
            }
        }

        static Vector3 On(Vector2 at) => new Vector3(at.x, 0f, at.y);

        void Run(float seconds, Action each)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                each();
                _strikes.AddRange(_brain.Tick(Dt, _targets));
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
                _strikes.AddRange(_brain.Tick(Dt, _targets));
            }

            Assert.Fail($"{what}: not within {most} s (in {_brain.Phase}, {_brain.Move}, beat {_brain.Clock.Beats:0.00})");
        }

        void ToStage(int stage)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Begin();
            Until(() => _brain.Phase == DrumPhase.Marching, 8f, "The first bar");
        }

        /// <summary>One before her and one who walks round her, so that most of what she has suits.</summary>
        void WalkAbout()
        {
            float t = (float)_brain.Clock.Beats * 0.21f;
            Stand(_brain.Position + _brain.Facing * 2.4f, _brain.Position + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * 3.4f);
        }

        Vector2 Beside(bool left) => _brain.Position + new Vector2(_brain.Facing.y, -_brain.Facing.x) * (left ? -2f : 2f);

        // ---- rows ---------------------------------------------------------------------------------------------------------------

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void InARow_TheNextMoveComesOnTheBeatWhereItBelongs_AndAfterItSheGetsHerBreath(int stage)
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Chain.Set(Threes, 0.2f, 0.2f);
            ToStage(stage);
            DrumMove move = DrumMove.None;
            bool breathless = false;
            int breaths = 0, longest = 0;
            double over = 0d, breathFrom = 0d;
            Run(150f, () =>
            {
                WalkAbout();
                double now = _brain.Clock.Beats;
                if (_brain.Move != move)
                {
                    if (move != DrumMove.None)
                    {
                        over = now;
                    }
                    else if (_brain.Chain.Begun > 1)
                    {
                        Assert.That(now - over, Is.LessThan(_config.RowWaits + 0.2d), "No bar of marching within a row.");
                    }

                    move = _brain.Move;
                }

                longest = Mathf.Max(longest, _brain.Chain.Begun);
                if (breathless && _brain.IsBreathless)
                {
                    Assert.That(_brain.Move, Is.EqualTo(DrumMove.None), "She only marks time.");
                    Assert.That(_brain.IsStepping, Is.False);
                    Assert.That(!_brain.Events.Contains(DrumEvent.Stroke) || now % BeatClock.BeatsInBar < 0.1d, Is.True, "Only the first beat of the bar is left.");
                }

                if (_brain.IsBreathless != breathless)
                {
                    breaths += breathless ? 0 : 1;
                    Assert.That(!breathless || now - breathFrom > (_config.BreathBeats - _config.BreathLess * stage) * 1.2f - 0.6f, Is.True, "Longer than after a single move.");
                    breathFrom = now;
                    breathless = _brain.IsBreathless;
                }
            });
            Assert.That(longest, Is.EqualTo(3));
            Assert.That(breaths, Is.GreaterThan(2));
        }

        [Test]
        public void Alone_AnAttackCostsHerNoBreath()
        {
            Stand(Vector2.zero, Vector2.one);
            ToStage(1);
            int moves = 0;
            DrumMove before = DrumMove.None;
            Run(60f, () =>
            {
                WalkAbout();
                Assert.That(_brain.IsBreathless, Is.False);
                Assert.That(_brain.Chain.GoesOn, Is.False);
                moves += _brain.Move != before && _brain.Move != DrumMove.None ? 1 : 0;
                before = _brain.Move;
            });
            Assert.That(moves, Is.GreaterThan(5));
        }

        [Test]
        public void TheLongerTheRow_TheLongerSheIsOpen_AndTakingTheBeatEndsIt()
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Chain.Set(Threes, 0.2f, 0.2f);
            ToStage(0);
            Until(() => _brain.IsBreathless, 90f, "A row is over", WalkAbout);
            float share = _brain.Chain.OpenShare;
            Assert.That(share, Is.GreaterThan(1.1f));
            bool left = false;
            Until(() => _brain.IsOpen, 4f, "The beat can be taken from her within one breath", () =>
            {
                WalkAbout();
                if (_brain.IsLoose(left) && !_brain.IsTight && _brain.Struck(Beside(left), out _) == DrumAnswer.WrongNote)
                {
                    left = !left;
                }
            });
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.LostTime * share).Within(0.001f));
            Assert.That(_brain.Chain.IsRunning, Is.False);
            Until(() => _brain.Move == DrumMove.Find, 8f, "She looks for the beat", WalkAbout);
            Assert.That(_brain.IsBreathless, Is.False);
        }

        [Test]
        public void ANewStage_EndsTheRow()
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Chain.Set(new[] { 0f, 0f, 0f, 0f, 1f }, 0.2f, 0.2f);
            ToStage(0);
            Until(() => _brain.Chain.Begun == 2, 60f, "In the middle of a row", WalkAbout);
            _brain.HealthLeft = _config.Stages[0] - 0.01f;
            DrumMove running = _brain.Move;
            Until(() => _brain.Move != running, 12f, "The move ends", WalkAbout);
            Assert.That(_brain.Move, Is.EqualTo(DrumMove.Gather), "She gathers at once.");
            Assert.That(_brain.Chain.Length, Is.Zero);
        }

        // ---- the doubled stroke -------------------------------------------------------------------------------------------------

        [TestCase(false)]
        [TestCase(true)]
        public void TheDoubledStroke_IsHeldWithTheOneBeforeIt(bool held)
        {
            Stand(Vector2.zero);
            ToStage(2);
            void Before() => Stand(_brain.Position + _brain.Facing * 2.2f);
            bool OnTheFourth() => _strikes.Any(one => one.Blow == DrumBlow.Stroke) && _brain.Clock.Beats % 4d > 2.95d && _brain.Clock.Beats % 4d < 3.2d;
            Until(OnTheFourth, 90f, "The fourth stroke", () =>
            {
                Before();
                _strikes.Clear();
            });
            if (held)
            {
                _brain.Parried(DrumBlow.Stroke);
            }

            _strikes.Clear();
            float told = 0f;
            Until(() => _brain.Clock.Beats % 4d > 3.8d, 2f, "The bar ends", () =>
            {
                Before();
                told = Mathf.Max(told, _brain.TimeToParry);
            });
            Assert.That(_strikes.Count(one => one.Blow == DrumBlow.Stroke), Is.EqualTo(held ? 0 : 1));
            Assert.That(told > 0f, Is.EqualTo(!held), "And it has a sign only while it still comes.");
        }

        [Test]
        public void TheDoubledStroke_IsForTheSamePlayer()
        {
            Stand(Vector2.zero, Vector2.one);
            ToStage(2);
            int first = -1, doubles = 0;
            Run(90f, () =>
            {
                Vector2 right = new Vector2(_brain.Facing.y, -_brain.Facing.x);
                Stand(_brain.Position + _brain.Facing * 3f + right * 1.6f, _brain.Position + _brain.Facing * 3f - right * 1.6f);
                if (_brain.Move != DrumMove.Strokes || _brain.Cue.Take != DrumTake.Stroke)
                {
                    first = -1;
                    return;
                }

                bool half = _brain.Cue.Land - _brain.Cue.Start < 0.75d;
                if (half && first >= 0)
                {
                    doubles++;
                    Assert.That(_brain.Target, Is.EqualTo(first));
                }

                first = half ? first : _brain.Target;
            });
            Assert.That(doubles, Is.GreaterThan(0));
        }

        // ---- three and four -------------------------------------------------------------------------------------------------------

        [Test]
        public void ForThreeAndFour_ItTakesMoreNotes_AndTheCompanyComesAtOnce()
        {
            _brain.Together = true;
            int two = _brain.NotesNeeded;
            _brain.BeyondTwo = 2;
            Assert.That(_brain.NotesNeeded, Is.EqualTo(two + 2 * _config.NotesForEach));
            Stand(Vector2.zero, Vector2.one);
            ToStage(0);
            Until(() => _brain.Ranks.Count > 0, 60f, "The company, in the first stage", WalkAbout);
            DrumRank rank = _brain.Ranks[0];
            for (int i = 0; i < _config.CompanyTrips; i++)
            {
                Assert.That(_brain.Notes, Is.Zero);
                Assert.That(_brain.BreakOne(rank, i), Is.True);
            }

            Assert.That(_brain.Notes, Is.EqualTo(1), "She stumbles over the broken row.");
            _brain.BreakOne(rank, _config.CompanyTrips);
            Assert.That(_brain.Notes, Is.EqualTo(1), "Once a row.");
        }

        [Test]
        public void ForTwo_ABrokenRowIsOnlyARow()
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Together = true;
            ToStage(1);
            Until(() => _brain.Ranks.Count > 0, 60f, "The company", WalkAbout);
            DrumRank rank = _brain.Ranks[0];
            for (int i = 0; i < rank.Count; i++)
            {
                _brain.BreakOne(rank, i);
            }

            Assert.That(_brain.Notes, Is.Zero);
            Assert.That(rank.AnyStands, Is.False);
        }

        [Test]
        public void OfFour_SheLeavesNobodyAlone()
        {
            Vector2[] places = { new Vector2(-9f, -7f), new Vector2(9f, -7f), new Vector2(-8f, 7f), new Vector2(8f, 7f) };
            Stand(places);
            _brain.Together = true;
            ToStage(0);
            var meant = new HashSet<int>();
            Run(160f, () =>
            {
                Stand(places);
                foreach (DrumStrike strike in _strikes)
                {
                    // The ground is for everybody, and the company for whoever stands in its way.
                    if (strike.Blow != DrumBlow.Ground && strike.Blow != DrumBlow.Company)
                    {
                        meant.Add(strike.Id);
                    }
                }

                _strikes.Clear();
            });
            Assert.That(meant, Is.EquivalentTo(new[] { 0, 1, 2, 3 }), "Each of them, though one is always nearer.");
        }
    }
}
