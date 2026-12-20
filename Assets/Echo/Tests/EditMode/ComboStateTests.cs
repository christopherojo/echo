using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class ComboStateTests
    {
        const float Dt = 1f / 240f;
        static readonly Vector2 Facing = Vector2.up;

        ComboConfig _config;
        ComboState _combo;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ComboConfig>();
            _combo = new ComboState(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        AttackStep Step(int index) => _config.Steps[index];

        void Press(bool canStart = true, Vector2 move = default) => _combo.Tick(Dt, true, canStart, move, Facing);

        void Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _combo.Tick(Dt, false, true, Vector2.zero, Facing);
            }
        }

        /// <summary>Waits until the current swing's elapsed time reaches <paramref name="elapsed"/>.</summary>
        void WaitUntilElapsed(float elapsed)
        {
            while (_combo.IsAttacking && _combo.Elapsed < elapsed)
            {
                _combo.Tick(Dt, false, true, Vector2.zero, Facing);
            }
        }

        [Test]
        public void Press_StartsFirstSwing()
        {
            Press();

            Assert.That(_combo.IsAttacking, Is.True);
            Assert.That(_combo.StepIndex, Is.EqualTo(0));
            Assert.That(_combo.Phase, Is.EqualTo(AttackPhase.Startup));
        }

        [Test]
        public void Press_WhenNotAllowed_DoesNothing()
        {
            Press(canStart: false);

            Assert.That(_combo.IsAttacking, Is.False);
        }

        [Test]
        public void Swing_AimsAtStickOrFacing()
        {
            Press(move: Vector2.right);
            Assert.That(_combo.AttackDirection, Is.EqualTo(Vector2.right));

            Wait(2f);
            Press(move: new Vector2(_config.AttackInputDeadzone * 0.5f, 0f));
            Assert.That(_combo.AttackDirection, Is.EqualTo(Facing));
        }

        [Test]
        public void Swing_PhasesFollowConfiguredTimes()
        {
            Press();

            WaitUntilElapsed(Step(0).Startup * 0.5f);
            Assert.That(_combo.Phase, Is.EqualTo(AttackPhase.Startup));
            Assert.That(_combo.IsHitboxActive, Is.False);

            WaitUntilElapsed(Step(0).Startup + Step(0).Active * 0.5f);
            Assert.That(_combo.IsHitboxActive, Is.True);

            WaitUntilElapsed(Step(0).ActiveEnd + 0.01f);
            Assert.That(_combo.Phase, Is.EqualTo(AttackPhase.Recovery));

            Wait(Step(0).Total);
            Assert.That(_combo.IsAttacking, Is.False);
        }

        [Test]
        public void HitboxLiveThisTick_SetEvenWhenALongFrameSkipsTheActiveWindow()
        {
            Press();
            _combo.Tick(Step(0).Startup * 0.5f, false, true, Vector2.zero, Facing);
            Assume.That(_combo.HitboxLiveThisTick, Is.False);

            // One long frame jumps from startup straight into recovery.
            _combo.Tick(Step(0).Active + Step(0).Startup, false, true, Vector2.zero, Facing);

            Assert.That(_combo.Phase, Is.EqualTo(AttackPhase.Recovery));
            Assert.That(_combo.HitboxLiveThisTick, Is.True);
            Assert.That(_combo.HitboxStepIndex, Is.EqualTo(0));

            _combo.Tick(Dt, false, true, Vector2.zero, Facing);
            Assert.That(_combo.HitboxLiveThisTick, Is.False, "Only once per swing.");
        }

        [Test]
        public void Lunge_OnlyDuringStartupAndActive_CoversConfiguredDistance()
        {
            Press();
            float distance = 0f;
            while (_combo.IsAttacking && _combo.StepIndex == 0)
            {
                distance += _combo.LungeSpeed * Dt;
                _combo.Tick(Dt, false, true, Vector2.zero, Facing);
            }

            Assert.That(distance, Is.EqualTo(Step(0).LungeDistance).Within(0.02f));
        }

        [Test]
        public void PressInChainWindow_StartsNextSwingImmediately()
        {
            Press();
            WaitUntilElapsed(Step(0).ChainWindowOpen + 0.02f);

            Press();

            Assert.That(_combo.StepIndex, Is.EqualTo(1));
            Assert.That(_combo.Elapsed, Is.EqualTo(0f));
        }

        [Test]
        public void PressJustBeforeWindow_IsBufferedUntilWindowOpens()
        {
            Press();
            WaitUntilElapsed(Step(0).ChainWindowOpen - _config.EarlyPressBuffer * 0.5f);

            Press();
            Assert.That(_combo.StepIndex, Is.EqualTo(0), "Should wait for the window.");

            WaitUntilElapsed(Step(0).ChainWindowOpen);
            Wait(Dt);
            Assert.That(_combo.StepIndex, Is.EqualTo(1));
        }

        [Test]
        public void PressTooEarly_DropsCombo()
        {
            Press();
            WaitUntilElapsed(Step(0).Startup);

            Press();
            Assert.That(_combo.IsDropped, Is.True);

            WaitUntilElapsed(Step(0).ChainWindowOpen + 0.02f);
            Press();
            Assert.That(_combo.StepIndex, Is.EqualTo(0), "A dropped combo cannot be rescued by a later press.");

            Wait(Step(0).Total + _config.DropStumbleTime);
            Assume.That(_combo.IsAttacking, Is.False);
            Press();
            Assert.That(_combo.StepIndex, Is.EqualTo(0), "After a drop the next combo starts from the first swing.");
        }

        [Test]
        public void PressTooEarly_FlagsDropOnlyOnThatTick()
        {
            Press();
            WaitUntilElapsed(Step(0).Startup);

            Press();
            Assert.That(_combo.DroppedThisTick, Is.True);

            Wait(Dt);
            Assert.That(_combo.DroppedThisTick, Is.False);
        }

        [Test]
        public void PressTooEarly_AddsStumbleToRecovery()
        {
            Press();
            WaitUntilElapsed(Step(0).Startup);
            Press();

            WaitUntilElapsed(Step(0).Total + 0.01f);
            Assert.That(_combo.IsAttacking, Is.True, "A dropped swing should stumble past its normal end.");

            Wait(_config.DropStumbleTime);
            Assert.That(_combo.IsAttacking, Is.False);
        }

        [Test]
        public void Mashing_IsSlowerThanTimedPresses()
        {
            int MashedSwings(float seconds)
            {
                int swings = 0;
                int lastId = _combo.SwingId;
                for (float t = 0f; t < seconds; t += Dt)
                {
                    bool press = Mathf.FloorToInt(t / 0.05f) != Mathf.FloorToInt((t - Dt) / 0.05f);
                    _combo.Tick(Dt, press, true, Vector2.zero, Facing);
                    if (_combo.SwingId != lastId)
                    {
                        lastId = _combo.SwingId;
                        swings++;
                    }
                }

                return swings;
            }

            // Mashing: each cycle is a full first swing plus the stumble.
            int mashed = MashedSwings(2f);
            float cycle = Step(0).Total + _config.DropStumbleTime;
            Assert.That(mashed, Is.LessThanOrEqualTo(Mathf.CeilToInt(2f / cycle)));

            // Timed: the first two swings chain at their windows, far faster than a mash cycle.
            float timedTwoSwings = Step(0).ChainWindowOpen + Step(1).ChainWindowOpen;
            Assert.That(timedTwoSwings, Is.LessThan(cycle));
        }

        [Test]
        public void PressTooEarly_WithoutMashLockout_IsBuffered()
        {
            _config.MashLockout = false;
            Press();
            WaitUntilElapsed(Step(0).Startup);

            Press();
            WaitUntilElapsed(Step(0).ChainWindowOpen);
            Wait(Dt);

            Assert.That(_combo.StepIndex, Is.EqualTo(1));
        }

        [Test]
        public void PressDuringGraceAfterSwing_ContinuesCombo()
        {
            Press();
            WaitUntilElapsed(Step(0).Total);
            Wait(_config.ComboResetGrace * 0.5f);
            Assume.That(_combo.IsAttacking, Is.False);

            Press();

            Assert.That(_combo.StepIndex, Is.EqualTo(1));
        }

        [Test]
        public void PressAfterGrace_StartsOver()
        {
            Press();
            WaitUntilElapsed(Step(0).Total);
            Wait(_config.ComboResetGrace * 1.5f);

            Press();

            Assert.That(_combo.StepIndex, Is.EqualTo(0));
        }

        [Test]
        public void Finisher_CannotChain_AndNextComboStartsOver()
        {
            for (int i = 0; i < _config.Steps.Length; i++)
            {
                if (i > 0)
                {
                    WaitUntilElapsed(Step(i - 1).ChainWindowOpen + 0.02f);
                }

                Press();
                Assert.That(_combo.StepIndex, Is.EqualTo(i));
            }

            WaitUntilElapsed(Step(2).Recovery);
            Press();
            Assert.That(_combo.StepIndex, Is.EqualTo(2), "The finisher cannot be chained from.");

            Wait(Step(2).Total + _config.ComboResetGrace);
            Press();
            Assert.That(_combo.StepIndex, Is.EqualTo(0));
        }

        [Test]
        public void SwingId_ChangesWithEverySwing()
        {
            Press();
            int first = _combo.SwingId;
            WaitUntilElapsed(Step(0).ChainWindowOpen + 0.02f);
            Press();

            Assert.That(_combo.SwingId, Is.Not.EqualTo(first));
        }

        [Test]
        public void Mashing_LandsOnlyTheFirstSwing()
        {
            int highestStep = 0;
            int swings = 0;
            int lastSwingId = _combo.SwingId;
            for (float t = 0f; t < 1.5f; t += Dt)
            {
                bool press = Mathf.FloorToInt(t / 0.05f) != Mathf.FloorToInt((t - Dt) / 0.05f); // every 50 ms
                _combo.Tick(Dt, press, true, Vector2.zero, Facing);
                if (_combo.SwingId != lastSwingId)
                {
                    lastSwingId = _combo.SwingId;
                    swings++;
                    highestStep = Mathf.Max(highestStep, _combo.StepIndex);
                }
            }

            Assert.That(highestStep, Is.EqualTo(0), "Mashing should never reach the second swing.");
            Assert.That(swings, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void TimedPresses_LandTheFullCombo()
        {
            int highestStep = -1;
            Press();
            highestStep = Mathf.Max(highestStep, _combo.StepIndex);
            for (int i = 1; i < _config.Steps.Length; i++)
            {
                WaitUntilElapsed(Step(i - 1).ChainWindowOpen + 0.03f);
                Press();
                highestStep = Mathf.Max(highestStep, _combo.StepIndex);
            }

            Assert.That(highestStep, Is.EqualTo(_config.Steps.Length - 1));
        }
    }
}
