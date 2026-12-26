using System.Collections.Generic;
using Echo.Awakening;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class AwakeningProgressTests
    {
        const float Dt = 1f / 60f;
        const int One = 1;
        const int Two = 2;

        AwakeningConfig _config;
        AwakeningProgress _progress;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<AwakeningConfig>();
            _progress = new AwakeningProgress(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        static PlayerSample At(int id, float z, bool moving = false, bool teleported = false, float x = 0f) =>
            new PlayerSample(id, new Vector3(x, 0f, z), teleported, moving);

        void Tick(params PlayerSample[] players) => _progress.Tick(Dt, players);

        void Run(float seconds, params PlayerSample[] players)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _progress.Tick(Dt, players);
            }
        }

        [Test]
        public void GuideWaitsAtTheSeal_ThenSetsOffAfterTheIdleDelay()
        {
            Run(_config.IdleStartDelay - 0.1f, At(One, -2f));
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Waiting));
            Assert.That(_progress.GuidePosition, Is.EqualTo(_config.GuidePath[0]));

            Run(0.2f, At(One, -2f));
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Running));
            Assert.That(_progress.CueStarted, Is.True);
        }

        [Test]
        public void FirstDeliberateMovement_StartsTheGuideAtOnce()
        {
            Tick(At(One, -2f, moving: true));

            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Running));
        }

        [Test]
        public void Guide_JogsAtItsSpeed_AndHoldsAtTheArch()
        {
            Tick(At(One, -2f, moving: true));
            Run(1f, At(One, -2f));
            Assert.That(_progress.Distance, Is.EqualTo(_config.GuideSpeed).Within(0.2f));

            Run(2f, At(One, -2f));
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Holding));
            Assert.That(_progress.GuidePosition.z, Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void RunningPastTheGuide_DissolvesItIntoTheArchPose()
        {
            Tick(At(One, 0f, moving: true));
            Tick(At(One, _progress.GuidePosition.z + _config.PassMargin + 0.5f, moving: true));

            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Holding));
            Assert.That(_progress.GuidePosition.z, Is.EqualTo(10f).Within(0.001f), "Waits at the arch, not behind the leader.");
        }

        [Test]
        public void CrossingInOneLongFrame_StillCounts_AndCompletesOnce()
        {
            Tick(At(One, -2f));
            _progress.Tick(0.5f, new[] { At(One, 14f) });
            Assert.That(_progress.CompletedThisTick, Is.True);
            Assert.That(_progress.IsComplete, Is.True);
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Done));

            Tick(At(One, 15f));
            Assert.That(_progress.CompletedThisTick, Is.False, "Completion fires once.");
            Assert.That(_progress.IsComplete, Is.True);
        }

        [Test]
        public void OnePlayerThrough_DoesNotComplete_UntilThePartnerCrosses()
        {
            Tick(At(One, -2f), At(Two, -2f));
            Tick(At(One, 12f), At(Two, -2f));
            Assert.That(_progress.HasCrossed(One), Is.True);
            Assert.That(_progress.IsComplete, Is.False);

            Tick(At(One, 12f), At(Two, 11f));
            Assert.That(_progress.IsComplete, Is.True);
        }

        [Test]
        public void WalkingBack_BeforeCompletion_ClearsThatCrossing()
        {
            Tick(At(One, 9f), At(Two, -2f));
            Tick(At(One, 11f), At(Two, -2f));
            Tick(At(One, 8f), At(Two, -2f));

            Assert.That(_progress.HasCrossed(One), Is.False);
        }

        [Test]
        public void JoinAlreadyBeyondTheLine_CountsAsThrough()
        {
            Tick(At(One, 12f), At(Two, -2f));
            Tick(At(One, 12f), At(Two, -2f), At(3, 13f));

            Assert.That(_progress.HasCrossed(3), Is.True);
        }

        [Test]
        public void LaggingPartnerLeaves_TheRestOfThePartyCompletes()
        {
            Tick(At(One, 12f), At(Two, -2f));
            Assert.That(_progress.IsComplete, Is.False);

            Tick(At(One, 12f));

            Assert.That(_progress.IsComplete, Is.True);
            Assert.That(_progress.PlayerCount, Is.EqualTo(1));
        }

        [Test]
        public void FallBeforeCompletion_ClearsThatPlayersCrossing()
        {
            Tick(At(One, 9f), At(Two, -2f));
            Tick(At(One, 11f), At(Two, -2f));
            Assume.That(_progress.HasCrossed(One), Is.True);

            Tick(At(One, -2f, teleported: true), At(Two, -2f));

            Assert.That(_progress.HasCrossed(One), Is.False);
            Assert.That(_progress.TrailingProgress, Is.EqualTo(-2f));
        }

        [Test]
        public void JoinAfterCompletion_NeverResetsIt()
        {
            Tick(At(One, 9f));
            Tick(At(One, 11f));
            Assume.That(_progress.IsComplete, Is.True);

            Tick(At(One, 11f), At(Two, -2f));
            Run(10f, At(One, 11f), At(Two, -2f));

            Assert.That(_progress.IsComplete, Is.True);
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Done));
            Assert.That(_progress.Repeats, Is.Zero);
        }

        [Test]
        public void StandingStill_RepeatsTheRun_ThenShowsTheHint_WithoutCompleting()
        {
            // Two full passes missed.
            float firstRun = _config.IdleStartDelay + _progress.PathLength / _config.GuideSpeed;
            Run(firstRun + _config.RepeatDelay - 0.5f, At(One, -2f));
            Assert.That(_progress.Repeats, Is.Zero);

            Run(1f, At(One, -2f));
            Assert.That(_progress.Repeats, Is.EqualTo(1));
            Assert.That(_progress.Mode, Is.EqualTo(GuideMode.Running));
            Assert.That(_progress.HintVisible, Is.False, "One missed repeat: no hint yet.");

            Run(_progress.PathLength / _config.GuideSpeed + _config.RepeatDelay + 0.5f, At(One, -2f));
            Assert.That(_progress.Repeats, Is.EqualTo(2));
            Assert.That(_progress.HintVisible, Is.True);
            Assert.That(_progress.IsComplete, Is.False);
        }

        [Test]
        public void WhoeverStaysWhereTheyWoke_SeesTheKeys_UntilTheyWalk()
        {
            const int Two = 2;
            Run(_config.KeysAfter - 0.2f, At(One, -2f), At(Two, -2f, x: 2f));
            Assert.That(_progress.NeedsKeys(One), Is.False, "Not at once.");
            Run(0.4f, At(One, 0f, moving: true), At(Two, -2f, x: 2f));
            Assert.That(_progress.NeedsKeys(One), Is.False, "They know.");
            Assert.That(_progress.NeedsKeys(Two), Is.True, "Their partner doesn't.");
            Run(0.2f, At(One, 0f), At(Two, -2f, moving: true, x: 3f));
            Assert.That(_progress.NeedsKeys(Two), Is.False);
            Run(20f, At(One, 0f), At(Two, -2f, x: 3f));
            Assert.That(_progress.NeedsKeys(Two), Is.False, "Never again.");
        }

        [Test]
        public void Repeat_StartsAheadOfTheTrailingPlayer_AndProgressHidesTheHint()
        {
            Tick(At(One, 5f, moving: true));
            Run(_config.RepeatDelay * 3f + 3f, At(One, 5f));
            Assume.That(_progress.HintVisible, Is.True);

            // Only the remaining route: from just ahead of the player, not from the seal.
            Assert.That(_progress.Repeats, Is.GreaterThanOrEqualTo(2));

            Tick(At(One, 5f + _config.ProgressStep + 0.1f));
            Assert.That(_progress.HintVisible, Is.False);
        }

        [Test]
        public void RepeatPosition_IsAheadOfTheTrailingPlayer()
        {
            Tick(At(One, 4f, moving: true));
            float untilRepeat = _progress.PathLength / _config.GuideSpeed + _config.RepeatDelay + 0.2f;
            for (float t = 0f; t < untilRepeat && !_progress.RepeatedThisTick; t += Dt)
            {
                Tick(At(One, 4f));
            }

            Assert.That(_progress.RepeatedThisTick, Is.True);
            Assert.That(_progress.GuidePosition.z, Is.EqualTo(4f + _config.RepeatLead).Within(0.2f));
        }

        [Test]
        public void StickNoise_IsNotProgress()
        {
            Tick(At(One, 0f, moving: true));
            float untilRepeat = _progress.PathLength / _config.GuideSpeed + _config.RepeatDelay + 0.5f;
            for (float t = 0f; t < untilRepeat; t += Dt)
            {
                Tick(At(One, Mathf.Sin(t * 20f) * 0.3f, moving: true));
            }

            Assert.That(_progress.Repeats, Is.EqualTo(1));
        }

        [Test]
        public void Pause_FreezesTheDemonstration()
        {
            Tick(At(One, -2f, moving: true));
            float distance = _progress.Distance;

            for (int i = 0; i < 100; i++)
            {
                _progress.Tick(0f, new List<PlayerSample> { At(One, -2f) });
            }

            Assert.That(_progress.Distance, Is.EqualTo(distance));
        }
    }
}
