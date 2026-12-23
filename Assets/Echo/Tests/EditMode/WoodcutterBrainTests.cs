using System.Collections.Generic;
using Echo.Bosses;
using Echo.Greenwood;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The woodcutter stands at the origin with his stump to the west (-X), as in the stump court.</summary>
    public class WoodcutterBrainTests
    {
        const float Step = 1f / 60f;

        WoodcutterConfig _config;
        WoodcutterBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<WoodcutterConfig>();
            _brain = new WoodcutterBrain(_config, Vector3.zero, Vector3.left);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static readonly Vector3 Close = new Vector3(0f, 0f, -1.6f);

        /// <summary>Near enough for him to come, too far for him to turn.</summary>
        static readonly Vector3 Watching = new Vector3(0f, 0f, -5f);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        List<int> Run(float seconds, List<BossTarget> players)
        {
            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            return struck;
        }

        void RunTo(WoodcutterPhase phase, List<BossTarget> players)
        {
            for (float t = 0f; t < 10f && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            Assert.That(_brain.Phase, Is.EqualTo(phase));
        }

        [Test]
        public void TakesShapeWhenSomebodyComesNear_AndIsHarmlessUntilHeStands()
        {
            Assert.That(Run(3f, Players(new Vector3(0f, 0f, -12f))), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Away));
            Assert.That(Run(_config.FormTime - 2f * Step, Players(Close)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Forming));
            Assert.That(_brain.AxeUp, Is.False);
            RunTo(WoodcutterPhase.Stroke, Players(Close));
        }

        [Test]
        public void AloneHeGoesOnCuttingAtHisStump()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            Assert.That(Run(12f, Players(Watching)), Is.Empty);
            Assert.That(_brain.Strokes, Is.GreaterThanOrEqualTo(2));
            Assert.That(_brain.TargetId, Is.EqualTo(-1));
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.left), Is.LessThan(0.1f));
        }

        [Test]
        public void TurnsToWhoeverComesClose_AndTheBladeCatchesThemOnce()
        {
            List<int> struck = Run(_config.FormTime + _config.Pause + _config.SwingTo + 0.8f, Players(Close));
            Assert.That(struck, Is.EqualTo(new[] { 0 }));
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(_config.Aim));
        }

        [Test]
        public void GivesTimeToReadTheStroke()
        {
            RunTo(WoodcutterPhase.Stroke, Players(Close));
            float drawn = 0f;
            while (_brain.Tick(Step, Players(Close)).Count == 0 && drawn < 3f)
            {
                drawn += Step;
            }

            Assert.That(drawn, Is.InRange(0.85f, 1.15f), "From the first move to the blow.");
        }

        [TestCase(-2.6f, 0f, TestName = "AStepBack_IsOutOfReach")]
        [TestCase(-1.6f, 1.3f, TestName = "AJump_GoesOverTheBlade")]
        public void MissesWhoeverIsOutOfTheWay(float z, float height)
        {
            RunTo(WoodcutterPhase.Stroke, Players(Close));
            Assert.That(Run(_config.StrokeTime, Players(new Vector3(0f, height, z))), Is.Empty);
        }

        [Test]
        public void NeverReachesBehindHim()
        {
            RunTo(WoodcutterPhase.Stroke, Players(Close));
            Run(_config.TurnUntil + Step, Players(Close));
            Assert.That(Run(_config.StrokeTime, Players(-Close)), Is.Empty);
        }

        [Test]
        public void HangsOverTheStroke_LongEnoughToStrikeBack()
        {
            RunTo(WoodcutterPhase.Stroke, Players(Close));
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
            Run(0.2f, Players(Watching));

            // Struck from the east, his back: he comes right round.
            var striker = Players(new Vector3(1.4f, 0f, 0f));
            Assert.That(_brain.TryCatch(Vector2.left), Is.True);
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
            RunTo(WoodcutterPhase.Stroke, Players(Close));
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
            RunTo(WoodcutterPhase.Stroke, near);
            while (_brain.Tick(Step, near).Count == 0)
            {
            }

            _brain.Break();
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Broken));
            Assert.That(Run(_config.BrokenTime - 2f * Step, near), Is.Empty);
            Assert.That(_brain.TryCatch(Vector2.up), Is.False);
            Run(3f * Step, near);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Hone));
        }

        [Test]
        public void TheGlintCountsDownToTheBlow_AlsoWhenHeAnswers([Values(false, true)] bool answer)
        {
            List<BossTarget> near = Players(Close);
            RunTo(answer ? WoodcutterPhase.Hone : WoodcutterPhase.Stroke, near);
            if (answer)
            {
                Run(0.6f, near);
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
        public void TakesTwoPlayersInTurn()
        {
            List<BossTarget> both = Players(Close, new Vector3(1.6f, 0f, 0f));
            var turnedTo = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                RunTo(WoodcutterPhase.Stroke, both);
                turnedTo.Add(_brain.TargetId);
                RunTo(WoodcutterPhase.Hone, both);
            }

            Assert.That(turnedTo, Is.EqualTo(new[] { 0, 1, 0, 1 }));
        }

        [Test]
        public void IgnoresTheFallen()
        {
            RunTo(WoodcutterPhase.Hone, Players(Watching));
            var fallen = new List<BossTarget> { new BossTarget(0, Close, false) };
            Assert.That(Run(8f, fallen), Is.Empty);
            Assert.That(_brain.TargetId, Is.EqualTo(-1));
        }

        [Test]
        public void AtRest_HeStaysAtRest()
        {
            RunTo(WoodcutterPhase.Stroke, Players(Close));
            _brain.Rest();
            Assert.That(Run(10f, Players(Close)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(WoodcutterPhase.Resting));
        }
    }
}
