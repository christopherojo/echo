using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>A weak board: it holds whoever runs over it, warns whoever stops, and breaks under whoever stays.</summary>
    public class PlankWearTests
    {
        const float Step = 0.01f;

        HighmarchConfig _config;
        PlankWear _board;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HighmarchConfig>();
            _config.BoardHold = 1f;
            _config.BoardMend = 0.5f;
            _config.BoardCreakFrom = 0.2f;
            _board = new PlankWear(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>How many times it broke meanwhile.</summary>
        int For(float seconds, int standing)
        {
            int broke = 0;
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                broke += _board.Tick(standing, Step) ? 1 : 0;
            }

            return broke;
        }

        [Test]
        public void RunningOver_LeavesItWhole()
        {
            For(0.25f, 1);
            Assert.That(_board.Wear, Is.EqualTo(0.25f).Within(0.01f));
            Assert.That(_board.IsBroken, Is.False);
        }

        [Test]
        public void Standing_ShakesItFirst_ThenBreaksItOnce()
        {
            For(0.1f, 1);
            Assert.That(_board.IsCreaking, Is.False);
            For(0.2f, 1);
            Assert.That(_board.IsCreaking, Is.True);
            Assert.That(For(0.6f, 1), Is.Zero);
            Assert.That(For(1f, 1), Is.EqualTo(1), "Reports the break on one tick only.");
            Assert.That(_board.IsBroken, Is.True);
            Assert.That(_board.IsCreaking, Is.False, "Gone, not shaking.");
        }

        [Test]
        public void Two_WearItOutTwiceAsFast()
        {
            For(0.4f, 2);
            Assert.That(_board.Wear, Is.EqualTo(0.8f).Within(0.01f));
            Assert.That(For(0.15f, 2), Is.EqualTo(1));
        }

        [Test]
        public void SteppingOff_MendsIt_ButNeverABrokenOne()
        {
            For(0.6f, 1);
            For(0.4f, 0);
            Assert.That(_board.Wear, Is.EqualTo(0.4f).Within(0.01f));
            For(5f, 0);
            Assert.That(_board.Wear, Is.Zero);
            Assert.That(_board.IsCreaking, Is.False);

            For(1.2f, 1);
            For(5f, 0);
            Assert.That(_board.IsBroken, Is.True);
        }

        [Test]
        public void Restoring_MakesItWholeAgain()
        {
            For(1.2f, 1);
            _board.Restore();
            Assert.That(_board.IsBroken, Is.False);
            Assert.That(_board.Wear, Is.Zero);
            Assert.That(For(0.5f, 1), Is.Zero);
        }

        [Test]
        public void OneShotTriggered_DropsAfterHalfSecond_EvenIfPlayerLeaves()
        {
            var cfg = ScriptableObject.CreateInstance<HighmarchConfig>();
            cfg.OneShotTrigger = true;
            cfg.OneShotDropTime = 0.5f;
            var board = new PlankWear(cfg);

            Assert.That(board.Tick(0, 1f), Is.False, "Untouched board stays whole.");
            Assert.That(board.Tick(1, 0.05f), Is.False, "Brief step triggers countdown.");
            Assert.That(board.IsTriggered, Is.True);
            Assert.That(board.IsCreaking, Is.True);

            bool broke = false;
            for (int i = 0; i < 40; i++)
            {
                broke |= board.Tick(0, 0.01f);
            }

            Assert.That(broke, Is.False, "Has not reached 0.5 s yet.");
            for (int i = 0; i < 10; i++)
            {
                broke |= board.Tick(0, 0.01f);
            }

            Assert.That(broke && board.IsBroken, Is.True, "Drops at 0.5 s even after stepping off.");
            board.Restore();
            Assert.That(board.IsTriggered || board.IsBroken, Is.False);
            Object.DestroyImmediate(cfg);
        }

        [TestCase(1, 0, ExpectedResult = 0)]
        [TestCase(2, 1, ExpectedResult = 0)]
        [TestCase(3, 2, ExpectedResult = 1)]
        [TestCase(3, 0, ExpectedResult = 0)]
        [TestCase(4, 3, ExpectedResult = 2)]
        [TestCase(4, 1, ExpectedResult = 1)]
        public int OneShot_LastsLonger_OnlyForThoseBeyondTwoWhoAreStillBehind(int living, int behind) => PlankWear.Late(living, behind);

        [TestCase(0, 0.5f)]
        [TestCase(1, 0.9f)]
        [TestCase(2, 1.3f)]
        public void OneShot_FallsLater_ForEachWhoIsLate_FromItsFirstTouchOn(int late, float falls)
        {
            _config.OneShotTrigger = true;
            _config.OneShotDropTime = 0.5f;
            _config.OneShotForEach = 0.4f;
            Assert.That(_board.Tick(1, Step, late), Is.False);
            float time = Step;
            while (!_board.IsBroken && time < 3f)
            {
                // Whoever else comes onto it changes nothing any more.
                _board.Tick(2, Step, 2 - late);
                time += Step;
            }

            Assert.That(time, Is.EqualTo(falls).Within(1.5f * Step));

            // Whole again it counts anew.
            _board.Restore();
            Assert.That(For(0.45f, 1), Is.Zero);
            Assert.That(For(0.1f, 1), Is.EqualTo(1));
        }
    }
}
