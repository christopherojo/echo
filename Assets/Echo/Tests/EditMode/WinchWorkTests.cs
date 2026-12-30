using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The winch's two levers: struck in turn, a race against the wheel for two players and a plain chore for one.</summary>
    public class WinchWorkTests
    {
        const float Step = 0.01f;

        HighmarchConfig _config;
        WinchWork _work;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HighmarchConfig>();
            _config.WinchStrokes = 4;
            _config.WinchStrokesTogether = 10;
            _config.WinchHold = 1f;
            _config.WinchRunBack = 2f;
            _work = new WinchWork(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Wait(float seconds, bool together)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                _work.Tick(Step, together);
            }
        }

        [Test]
        public void TheyGoInTurn_AndOnlyTheOneThatIsNextCounts()
        {
            Assert.That(_work.IsUp(0) && _work.IsUp(1), Is.True);
            Assert.That(_work.Next, Is.Zero, "The left one is the first.");
            Assert.That(_work.Strike(1, false), Is.False, "It stands up, but it isn't its turn.");
            Assert.That(_work.Strokes, Is.Zero);
            Assert.That(_work.Next, Is.Zero, "A wrong blow changes nothing.");
            Assert.That(_work.Strike(0, false), Is.True);
            Assert.That(_work.Next, Is.EqualTo(1));
            Assert.That(_work.Strike(0, false), Is.False, "It is down.");
            Assert.That(_work.Strokes, Is.EqualTo(1f));
            Assert.That(_work.IsUp(0), Is.False);
            Assert.That(_work.Strike(1, false), Is.True);
            Assert.That(_work.IsUp(0), Is.True, "Throwing one lifts the other.");
            Assert.That(_work.Next, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExactlyOneIsNext_UntilItIsWoundUp(bool together)
        {
            for (int stroke = 0; !_work.IsDone; stroke++)
            {
                Assert.That(stroke, Is.LessThan(20));
                Assert.That(_work.Next, Is.EqualTo(stroke % 2), $"Before stroke {stroke + 1}.");
                Assert.That(_work.IsUp(_work.Next), Is.True, "What is next can be thrown.");
                Assert.That(_work.Strike(_work.Next, together), Is.True);
                Wait(0.3f, together);
            }

            Assert.That(_work.Next, Is.EqualTo(-1), "Nothing is left to strike.");
        }

        [Test]
        public void WhenTheWheelRunsBack_TheOneThatWasNextStillIs()
        {
            _work.Strike(0, true);
            for (float t = 0f; t < 3f; t += Step)
            {
                _work.Tick(Step, true);
                Assert.That(_work.Next, Is.EqualTo(1), $"After {t:0.00} s.");
            }

            Assert.That(_work.Strokes, Is.Zero);
            Assert.That(_work.Strike(0, true), Is.False);
            Assert.That(_work.Strike(1, true), Is.True);
        }

        [Test]
        public void WoundByAnyMeans_NothingIsNext()
        {
            _work.Strike(0, false);
            _work.Finish();
            Assert.That(_work.IsDone, Is.True);
            Assert.That(_work.Next, Is.EqualTo(-1));
            Assert.That(_work.LoadsDown, Is.EqualTo(2));
            Assert.That(_work.Strike(1, false), Is.False);
        }

        [Test]
        public void Alone_ItTakesAFewStrokes_AndNeverRunsBack()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.That(_work.IsDone, Is.False);
                Wait(20f, false);
                _work.Strike(i % 2, false);
            }

            Assert.That(_work.IsDone, Is.True);
            Assert.That(_work.Share(false), Is.EqualTo(1f));
            Assert.That(_work.Strike(0, false), Is.False, "Wound for good.");
        }

        [Test]
        public void Together_AQuickPairWindsIt_WithoutLosingAStroke()
        {
            for (int i = 0; i < 10; i++)
            {
                Assert.That(_work.IsDone, Is.False);
                _work.Strike(i % 2, true);
                Wait(0.8f, true);
            }

            Assert.That(_work.IsDone, Is.True);
        }

        [Test]
        public void Together_ItRunsBackOnceLeft_AndComesToRestWithBothLeversUp()
        {
            _work.Strike(0, true);
            _work.Strike(1, true);
            Wait(1f, true);
            Assert.That(_work.Strokes, Is.EqualTo(2f).Within(0.05f), "Holds for a moment.");
            Wait(0.5f, true);
            Assert.That(_work.Strokes, Is.EqualTo(1f).Within(0.05f));
            Wait(1f, true);
            Assert.That(_work.Strokes, Is.Zero);
            Assert.That(_work.IsUp(0) && _work.IsUp(1), Is.True);
        }

        [Test]
        public void Together_OnePlayerRunningBetweenTheLevers_GetsNowhere()
        {
            var real = ScriptableObject.CreateInstance<HighmarchConfig>();
            var work = new WinchWork(real);
            for (int i = 0; i < 40; i++)
            {
                // 5 m to run between them at 7 m/s, and a swing at each end.
                work.Strike(i % 2, true);
                for (float t = 0f; t < 1.1f; t += Step)
                {
                    work.Tick(Step, true);
                }
            }

            Object.DestroyImmediate(real);
            Assert.That(work.IsDone, Is.False);
        }

        [Test]
        public void HalfTheSnowComesDownHalfWay_TheRestAtTheEnd_AndNoneGoesBackUp()
        {
            for (int i = 0; i < 5; i++)
            {
                Assert.That(_work.LoadsDown, Is.Zero);
                _work.Strike(i % 2, true);
            }

            Assert.That(_work.LoadsDown, Is.EqualTo(1));
            Wait(20f, true);
            Assert.That(_work.Strokes, Is.Zero);
            Assert.That(_work.LoadsDown, Is.EqualTo(1), "The wheel has run back, the snow lies there.");
            for (int i = 0; i < 10; i++)
            {
                _work.Strike(_work.Next, true);
            }

            Assert.That(_work.LoadsDown, Is.EqualTo(2));
        }

        [Test]
        public void WhatIsWoundCounts_WhenAPartnerJoinsOrLeaves()
        {
            _work.Strike(0, false);
            _work.Strike(1, false);
            Assert.That(_work.Share(false), Is.EqualTo(0.5f));
            Assert.That(_work.Share(true), Is.EqualTo(0.2f));
            Wait(0.5f, true);
            _work.Strike(0, true);
            Assert.That(_work.IsDone, Is.False);
            _work.Strike(1, false);
            Assert.That(_work.IsDone, Is.True);
        }
    }
}
