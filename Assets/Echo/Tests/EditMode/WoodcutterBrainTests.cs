using System;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Greenwood;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The woodcutter works at the origin and looks south (-Z), in a court of three overlapping discs.</summary>
    public class WoodcutterBrainTests
    {
        const float Step = 1f / 60f;

        /// <summary>x, z, radius.</summary>
        static readonly Vector3[] Court = { new Vector3(0f, 0f, 4f), new Vector3(3f, -2f, 4f), new Vector3(1f, 4f, 2.5f) };

        WoodcutterConfig _config;
        WoodcutterBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<WoodcutterConfig>();
            _brain = NewBrain();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        WoodcutterBrain NewBrain() => new WoodcutterBrain(_config, Vector3.zero, Vector3.back, Court);

        /// <summary>Before him, a sword's length away.</summary>
        static readonly Vector3 Close = new Vector3(0f, 0f, -1.6f);

        /// <summary>Near enough for him to come, off his ground and out of his sight.</summary>
        static readonly Vector3 Watching = new Vector3(0f, 0f, -11f);

        /// <summary>At his back, out of the corner of his eye.</summary>
        static readonly Vector3 Behind = new Vector3(0.5f, 0f, 3f);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        List<int> Run(float seconds, List<BossTarget> players) => Run(seconds, () => players);

        List<int> Run(float seconds, Func<List<BossTarget>> players)
        {
            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players()));
            }

            return struck;
        }

        void RunTo(WoodcutterPhase phase, List<BossTarget> players) => RunTo(() => _brain.Phase == phase, players, phase.ToString());

        void RunTo(Func<bool> done, List<BossTarget> players, string what)
        {
            for (float t = 0f; t < 12f && !done(); t += Step)
            {
                _brain.Tick(Step, players);
            }

            Assert.That(done(), Is.True, what);
        }

        /// <summary>Until he draws back at somebody.</summary>
        void RunToHisStroke(List<BossTarget> players) => RunTo(() => _brain.Phase == WoodcutterPhase.Stroke && _brain.Hunting && _brain.TargetId >= 0, players, "He strikes at them");

        // ---- At work ----------------------------------------------------------------------------------------------

        [Test]
        public void TakesShapeWhenSomebodyComesNear_AndIsHarmlessUntilHeStands()
        {
            Assert.That(Run(3f, Players(new Vector3(0f, 0f, -_config.AppearRange - 1f))), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Away));
            Assert.That(Run(_config.FormTime - 2f * Step, Players(Close)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Forming));
            Assert.That(_brain.AxeUp || _brain.TryStartle(), Is.False);
            RunToHisStroke(Players(Close));
        }

        [Test]
        public void LeftAlone_HeGoesOnCuttingAtHisStump()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Assert.That(Run(12f, Players(Watching)), Is.Empty);
            Assert.That(_brain.Strokes, Is.GreaterThanOrEqualTo(2));
            Assert.That(_brain.Hunting, Is.False);
            Assert.That(_brain.AtHome, Is.True);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(0.1f));
        }

        [Test]
        public void SeesWhoeverComesFromTheFront_ButNotWhoeverComesFromBehind()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Run(1.5f, Players(Behind));
            Assert.That(_brain.Hunting, Is.False, "Not yet: they are at his back.");
            Run(2f * Step, Players(new Vector3(2f, 0f, -4f)));
            Assert.That(_brain.Hunting, Is.True, "Before his eyes.");
        }

        [Test]
        public void TurnsRoundToWhoeverStaysAtHisBack()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            float before = 0f;
            while (!_brain.Hunting && before < 20f)
            {
                _brain.Tick(Step, Players(Behind));
                before += Step;
            }

            Assert.That(before, Is.EqualTo(_config.LingerTime).Within(0.1f));
        }

        [Test]
        public void ABlowHeDidntSeeComing_BreaksHim_ButOnlyThatOne()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Run(0.5f, Players(Behind));
            Assert.That(_brain.TryCatch(Vector2.down), Is.False, "He doesn't guard his back.");
            Assert.That(_brain.TryStartle(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Broken));
            Assert.That(_brain.TryStartle(), Is.False);
            Assert.That(Run(_config.BrokenTime - 2f * Step, Players(Behind)), Is.Empty);
            Run(4f * Step, Players(Behind));
            Assert.That(_brain.Hunting && _brain.AxeUp, Is.True, "Now he knows.");
            Assert.That(_brain.TryStartle(), Is.False);
            Assert.That(_brain.TryCatch(Vector2.down), Is.True);
        }

        // ---- On the hunt ------------------------------------------------------------------------------------------

        [Test]
        public void ComesAfterSomebodyOnHisGround_AndStrikes()
        {
            var far = Players(new Vector3(5f, 0f, -3.5f));
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            List<int> struck = Run(5f, far);
            Assert.That(struck, Is.EqualTo(new[] { 0 }));
            Assert.That(_brain.Position.magnitude, Is.GreaterThan(2.5f), "He walked there.");
        }

        /// <summary>D49: nobody who stands still is safe, wherever it is. He gets them again and again.</summary>
        [Test]
        public void NoSpotOnHisGroundIsSafe()
        {
            int spots = 0;
            for (float x = -4f; x <= 7f; x += 0.75f)
            {
                for (float z = -6f; z <= 6.5f; z += 0.75f)
                {
                    var here = new Vector3(x, 0f, z);
                    if (!Array.Exists(Court, disc => new Vector2(x - disc.x, z - disc.y).magnitude <= disc.z + 0.6f))
                    {
                        continue;
                    }

                    spots++;
                    _brain = NewBrain();
                    RunTo(() => _brain.Hunting, Players(Close), "He has seen them");
                    int struck = Run(18f, Players(here)).Count;
                    Assert.That(struck, Is.GreaterThanOrEqualTo(3), $"Standing still at {here}.");
                }
            }

            Assert.That(spots, Is.GreaterThan(100));
        }

        /// <summary>Nor is staying right beside him while he moves.</summary>
        [Test]
        public void StayingRightBesideHim_IsNotSafe([Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float bearing)
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Vector3 side = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * 1.2f;
            // Out of his sight he takes his time to notice them, at worst in the middle of a stroke at his stump.
            int struck = Run(_config.LingerTime + 8f, () => Players(new Vector3(_brain.Position.x, 0f, _brain.Position.y) + side)).Count;
            Assert.That(struck, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void CirclesBetweenTwoStrokes_WithHisEyesOnThem()
        {
            List<BossTarget> near = Players(Close);
            RunToHisStroke(near);
            RunTo(() => _brain.Phase != WoodcutterPhase.Stroke, near, "The stroke ends");
            var target = new Vector2(Close.x, Close.z);
            Vector2 last = _brain.Position - target;
            float round = 0f, furthest = 0f;
            for (float t = 0f; t < _config.CircleTime; t += Step)
            {
                _brain.Tick(Step, near);
                Vector2 now = _brain.Position - target;
                round += Vector2.Angle(last, now);
                furthest = Mathf.Max(furthest, now.magnitude);
                last = now;
            }

            Assert.That(round, Is.GreaterThan(25f));
            Assert.That(furthest, Is.GreaterThan(_config.StrikeRange));
            Assert.That(Vector2.Angle(_brain.Facing, target - _brain.Position), Is.LessThan(20f));
        }

        [Test]
        public void NeverLeavesHisGround_NorWalksIntoAnybody()
        {
            float time = 0f;
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            for (; time < 60f; time += Step)
            {
                // Two who lead him along the edge and beyond it.
                Vector3 a = Quaternion.Euler(0f, time * 40f, 0f) * new Vector3(0f, 0f, -5.4f), b = Quaternion.Euler(0f, -time * 25f, 0f) * new Vector3(5f, 0f, 0f);
                _brain.Tick(Step, Players(a, b));
                Vector2 now = _brain.Position;
                Assert.That(Array.Exists(Court, disc => new Vector2(now.x - disc.x, now.y - disc.y).magnitude <= disc.z + 0.02f), Is.True, $"At {now}");
                Assert.That(_brain.Velocity.magnitude, Is.LessThan(_config.StalkSpeed + 0.01f));
            }

            _brain = NewBrain();
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Run(20f, () =>
            {
                Assert.That((_brain.Position - new Vector2(3f, -3f)).magnitude, Is.GreaterThan(0.9f));
                return Players(new Vector3(3f, 0f, -3f));
            });
        }

        [Test]
        public void WithNobodyLeft_HeGoesBackToWork_AndIsUnawareAgain()
        {
            var away = Players(new Vector3(5f, 0f, -3.5f));
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Run(5f, away);
            Assert.That(_brain.AtHome, Is.False);
            RunTo(() => _brain.Returns == 1, Players(Watching), "Back at his stump");
            Assert.That(_brain.Hunting, Is.False);
            Run(4f, Players(Watching));
            Assert.That(_brain.AtHome, Is.True);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(1f));
            Assert.That(_brain.TryStartle(), Is.True);
        }

        [Test]
        public void TakesTwoPlayersInTurn()
        {
            List<BossTarget> both = Players(Close, new Vector3(1.8f, 0f, -0.4f));
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            var turnedTo = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                RunToHisStroke(both);
                turnedTo.Add(_brain.TargetId);
                RunTo(() => _brain.Phase != WoodcutterPhase.Stroke, both, "The stroke ends");
            }

            Assert.That(turnedTo, Is.EqualTo(new[] { 0, 1, 0, 1 }));
        }

        [Test]
        public void HavingGoneFarForOne_HeTakesTheOtherNext()
        {
            // Both out of his turning range, the first one nearer to him.
            List<BossTarget> apart = Players(new Vector3(5.4f, 0f, -3f), new Vector3(6f, 0f, -3.4f));
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            var turnedTo = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                RunToHisStroke(apart);
                turnedTo.Add(_brain.TargetId);
                RunTo(() => _brain.Phase != WoodcutterPhase.Stroke, apart, "The stroke ends");
            }

            Assert.That(turnedTo.Contains(0) && turnedTo.Contains(1), Is.True, string.Join(", ", turnedTo));
        }

        [Test]
        public void HisBladePassesWood_InFrontOfHim_NotBehind_NorOutOfReach()
        {
            RunToHisStroke(Players(Close));
            Vector3 him = new Vector3(_brain.Position.x, 0f, _brain.Position.y), ahead = new Vector3(_brain.Facing.x, 0f, _brain.Facing.y);
            bool front = false, back = false, far = false, before = _brain.Passes(him + ahead, 0.5f);
            for (float t = 0f; t < 2f && _brain.Phase == WoodcutterPhase.Stroke; t += Step)
            {
                _brain.Tick(Step, Players(Close));
                him = new Vector3(_brain.Position.x, 0f, _brain.Position.y);
                front |= _brain.Passes(him + ahead * (_config.Reach + 0.4f) + Vector3.up * 1.3f, 0.5f);
                back |= _brain.Passes(him - ahead, 0.5f);
                far |= _brain.Passes(him + ahead * (_config.Reach + 0.7f), 0.5f);
            }

            Assert.That((before, front, back, far), Is.EqualTo((false, true, false, false)));
        }

        [Test]
        public void IgnoresTheFallen()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            var fallen = new List<BossTarget> { new BossTarget(0, Close, false) };
            Assert.That(Run(8f, fallen), Is.Empty);
            Assert.That(_brain.Hunting, Is.False);
        }

        // ---- The stroke -------------------------------------------------------------------------------------------

        [Test]
        public void GivesTimeToReadTheStroke()
        {
            RunToHisStroke(Players(Close));
            float drawn = _brain.PhaseTime;
            while (_brain.Tick(Step, Players(Close)).Count == 0 && drawn < 3f)
            {
                drawn += Step;
            }

            Assert.That(drawn, Is.InRange(0.85f, 1.15f), "From the first move to the blow.");
        }

        [Test]
        public void StepsIntoHisStroke_SoASmallStepBackIsNotEnough()
        {
            RunToHisStroke(Players(Close));
            Assert.That(Run(_config.StrokeTime, Players(Close + Vector3.back * 0.9f)), Is.EqualTo(new[] { 0 }));
        }

        [TestCase(-3.9f, 0f, TestName = "GettingAway_IsOutOfReach")]
        [TestCase(-1.6f, 1.3f, TestName = "AJump_GoesOverTheBlade")]
        public void MissesWhoeverIsOutOfTheWay(float z, float height)
        {
            RunToHisStroke(Players(Close));
            Assert.That(Run(_config.StrokeTime, Players(new Vector3(0f, height, z))), Is.Empty);
        }

        [Test]
        public void NeverReachesBehindHim()
        {
            RunToHisStroke(Players(Close));
            Run(_config.TurnUntil + Step, Players(Close));
            Vector2 back = _brain.Position - _brain.Facing * 1.4f;
            Assert.That(Run(_config.StrokeTime - _config.TurnUntil - 3f * Step, Players(new Vector3(back.x, 0f, back.y))), Is.Empty);
        }

        [Test]
        public void HangsOverTheStroke_LongEnoughToStrikeBack()
        {
            RunToHisStroke(Players(Close));
            Run(_config.SwingTo + Step, Players(Watching));
            float open = 0f;
            while (_brain.Phase == WoodcutterPhase.Stroke && open < 5f)
            {
                Assert.That(_brain.TryCatch(Vector2.up), Is.False, "His axe is down: a heavy blow lands.");
                _brain.Tick(Step, Players(Watching));
                open += Step;
            }

            Assert.That(open, Is.GreaterThan(1.1f));
        }

        [Test]
        public void AxeUp_CatchesAHeavyBlow_AndAnswersBeforeTheStrikerCanMove()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            RunTo(() => _brain.Hunting, Players(Close), "He has seen them");
            Run(0.2f, Players(Close));

            // Struck from the north, his back: he comes right round.
            var striker = Players(new Vector3(0f, 0f, 1.4f));
            Assert.That(_brain.TryCatch(Vector2.down), Is.True);
            Assert.That(_brain.Answering, Is.True);
            float after = 0f;
            IReadOnlyList<int> struck = _brain.Tick(Step, striker);
            while (struck.Count == 0 && after < 2f)
            {
                struck = _brain.Tick(Step, striker);
                after += Step;
            }

            Assert.That(struck, Is.EqualTo(new[] { 0 }));

            // A plunging smash holds its striker for 0.42 s after the blow, an uncharged heavy for longer.
            Assert.That(after, Is.InRange(0.2f, 0.42f));
            Assert.That(_brain.Answers, Is.EqualTo(1));
        }

        [Test]
        public void AHeavyBlowWhileHeDrawsBack_OnlyHurriesHim()
        {
            RunToHisStroke(Players(Close));
            Run(0.5f, Players(Close));
            int strokes = _brain.Strokes;
            float left = _brain.TimeToBlow;
            Assert.That(_brain.TryCatch(Vector2.up), Is.True);
            Assert.That(_brain.TimeToBlow, Is.LessThan(left));
            Assert.That(_brain.Strokes, Is.EqualTo(strokes), "The same stroke.");
        }

        [Test]
        public void AParryBreaksHisLoop_AndThenHeavyBlowsLand()
        {
            List<BossTarget> near = Players(Close);
            RunToHisStroke(near);
            while (_brain.Tick(Step, near).Count == 0)
            {
            }

            _brain.Break();
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Broken));
            Assert.That(Run(_config.BrokenTime - 2f * Step, near), Is.Empty);
            Assert.That(_brain.TryCatch(Vector2.up), Is.False);
            Run(3f * Step, near);
            Assert.That(_brain.AxeUp, Is.True);
        }

        [Test]
        public void TheGlintCountsDownToTheBlow_AlsoWhenHeAnswers([Values(false, true)] bool answer)
        {
            List<BossTarget> near = Players(Close);
            RunToHisStroke(near);
            if (answer)
            {
                Run(0.2f, near);
                _brain.TryCatch(Vector2.up);
            }

            float said = _brain.TimeToBlow, real = 0f;
            while (_brain.Tick(Step, near).Count == 0 && real < 3f)
            {
                real += Step;
            }

            Assert.That(said, Is.EqualTo(real).Within(0.05f));
        }

        [Test]
        public void AtRest_HeStaysAtRest()
        {
            RunToHisStroke(Players(Close));
            _brain.Rest();
            Assert.That(Run(10f, Players(Close)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Resting));
        }
    }
}
