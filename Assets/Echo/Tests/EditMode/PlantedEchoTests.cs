using System.Collections.Generic;
using Echo.Combat;
using Echo.Echoes;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The planted echo's rules: when recording starts and ends, playback, and aim help.</summary>
    public class PlantedEchoTests
    {
        const float Dt = 0.1f;

        EchoConfig _config;
        EchoRecorder _recorder;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EchoConfig>();
            _config.RecordTime = 2f;
            _config.FinishAttackTime = 0.8f;
            _recorder = new EchoRecorder(_config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        void Tick(bool pressed = false, bool acting = false, bool attacking = false, bool interrupted = false)
        {
            _recorder.Tick(Dt, pressed, acting, attacking, interrupted);
        }

        void StartRecording()
        {
            Tick(pressed: true);
            Tick(acting: true);
            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Recording));
        }

        [Test]
        public void Recording_WaitsForTheFirstMove()
        {
            Tick(pressed: true);
            for (int i = 0; i < 50; i++)
            {
                Tick();
            }

            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Armed), "Standing still uses no time.");
            Tick(acting: true);
            Assert.That(_recorder.BeganThisTick && _recorder.CaptureThisTick, Is.True);
            Assert.That(_recorder.Time, Is.Zero);
        }

        [Test]
        public void PressingWhileMoving_RecordsAtOnce_AndPressingAgainWhileArmed_Cancels()
        {
            Tick(pressed: true);
            Tick(pressed: true);
            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Idle));

            Tick(pressed: true, acting: true);
            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Recording));
        }

        [Test]
        public void Recording_EndsWhenTimeIsUp()
        {
            StartRecording();
            int ticks = 0;
            while (!_recorder.FinishedThisTick && ticks < 100)
            {
                Tick(acting: true);
                ticks++;
            }

            Assert.That(ticks * Dt, Is.EqualTo(2f).Within(Dt * 1.5f));
            Assert.That(_recorder.CaptureThisTick, Is.True, "The last moment is part of the recording.");
        }

        [Test]
        public void AttackInProgress_MayFinish_ButNotForever()
        {
            StartRecording();
            for (int i = 0; i < 23; i++)
            {
                Tick(acting: true, attacking: true);
            }

            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Recording), "2.3 s: still swinging.");
            Tick(acting: true);
            Assert.That(_recorder.FinishedThisTick, Is.True, "The swing ended.");

            StartRecording();
            for (int i = 0; i < 30; i++)
            {
                Tick(acting: true, attacking: true);
            }

            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Idle), "Endless attacks are cut at 2.8 s.");
        }

        [Test]
        public void OnceAFoeIsStruck_AndTheyOnlyWalk_TheRecordingEndsSoon()
        {
            _config.QuietTime = 0.6f;
            StartRecording();
            for (int i = 0; i < 3; i++)
            {
                Tick(acting: true, attacking: true);
            }

            // A pause between two blows doesn't end it: the time starts again.
            for (int i = 0; i < 4; i++)
            {
                _recorder.Tick(Dt, false, true, false, false, quiet: true);
            }

            Tick(acting: true, attacking: true);
            int ticks = 0;
            while (!_recorder.FinishedThisTick && ticks < 100)
            {
                _recorder.Tick(Dt, false, true, false, false, quiet: true);
                ticks++;
            }

            Assert.That(ticks * Dt, Is.EqualTo(0.6f).Within(Dt * 1.5f), "N222: no waiting for the two seconds.");
        }

        [Test]
        public void AnEchosFirstBlowOnAFoe_FallsWithinPointEightSeconds_HoweverLongTheWayToItWas()
        {
            var real = ScriptableObject.CreateInstance<EchoConfig>();
            try
            {
                foreach (float first in new[] { 0.1f, 0.35f, 0.9f, 1.9f, 2.7f })
                {
                    float speed = EchoRecording.RushSpeed(first, real.RushKeeps, real.RushTime, out float until);
                    float falls = real.ReplayDelay + until / speed + (first - until);
                    Assert.That(speed, Is.GreaterThanOrEqualTo(1f));
                    Assert.That(falls, Is.LessThanOrEqualTo(0.801f), $"First blow recorded at {first} s");
                    Assert.That(first - until, Is.GreaterThanOrEqualTo(Mathf.Min(first, real.RushKeeps) - 0.001f), "The swing itself is as fast as theirs.");
                }
            }
            finally
            {
                Object.DestroyImmediate(real);
            }
        }

        [Test]
        public void BeingStaggered_EndsTheRecording_WithoutThatMoment()
        {
            StartRecording();
            Tick(acting: true);
            Tick(interrupted: true);

            Assert.That(_recorder.FinishedThisTick, Is.True);
            Assert.That(_recorder.CaptureThisTick, Is.False);
        }

        [Test]
        public void PressingWhileRecording_EndsItEarly()
        {
            StartRecording();
            Tick(pressed: true, acting: true);
            Assert.That(_recorder.FinishedThisTick, Is.True);
            Assert.That(_recorder.Phase, Is.EqualTo(EchoPhase.Idle));
        }

        [Test]
        public void Refill_GivesOneToAPlayerWithNone_AndKeepsWhatTheyHadEarned()
        {
            _config.StartCharges = 1;
            _config.MaxCharges = 2;
            _config.PartsPerCharge = 3;
            var charges = new EchoCharges(_config);
            Assert.That(charges.Refill(), Is.False, "They still have one.");
            Assert.That(charges.Parts, Is.EqualTo(3));

            charges.TrySpend();
            charges.Earn(2);
            Assert.That(charges.Refill(), Is.True);
            Assert.That(charges.Parts, Is.EqualTo(5));
            Assert.That(charges.Refill(), Is.False);
        }

        [Test]
        public void Charges_ThreeThirdsMakeOne_AndStopAtTheLimit()
        {
            _config.StartCharges = 0;
            _config.MaxCharges = 2;
            _config.PartsPerCharge = 3;
            var charges = new EchoCharges(_config);
            Assert.That(charges.TrySpend(), Is.False, "Nothing to spend yet.");

            Assert.That(charges.Earn(1), Is.False);
            Assert.That(charges.Earn(1), Is.False);
            Assert.That(charges.FillOf(0), Is.EqualTo(2f / 3f).Within(0.001f));
            Assert.That(charges.Earn(1), Is.True, "The third part completes a charge.");
            Assert.That(charges.Ready, Is.EqualTo(1));

            charges.Earn(30);
            Assert.That(charges.Ready, Is.EqualTo(2), "Never more than the limit.");
            Assert.That(charges.Earn(3), Is.False);
        }

        [Test]
        public void SpendingACharge_KeepsTheStartedOne()
        {
            _config.StartCharges = 1;
            var charges = new EchoCharges(_config);
            charges.Earn(1);
            Assert.That(charges.TrySpend(), Is.True);
            Assert.That(charges.Ready, Is.Zero);
            Assert.That(charges.Parts, Is.EqualTo(1));
            Assert.That(charges.TrySpend(), Is.False);
        }

        [Test]
        public void Playback_BlendsBetweenMoments_AndHoldsTheEnds()
        {
            var recording = new EchoRecording(1);
            recording.AddFrame(0f, new[] { Vector3.zero }, new[] { Quaternion.identity });
            recording.AddFrame(1f, new[] { Vector3.forward * 4f }, new[] { Quaternion.Euler(0f, 90f, 0f) });
            var positions = new Vector3[1];
            var rotations = new Quaternion[1];

            recording.Sample(0.25f, positions, rotations);
            Assert.That(positions[0].z, Is.EqualTo(1f).Within(0.001f));
            Assert.That(rotations[0].eulerAngles.y, Is.EqualTo(22.5f).Within(0.1f));
            recording.Sample(-1f, positions, rotations);
            Assert.That(positions[0].z, Is.Zero);
            recording.Sample(5f, positions, rotations);
            Assert.That(positions[0].z, Is.EqualTo(4f).Within(0.001f));
        }

        [Test]
        public void EveryRecordedHitbox_IsReplayedExactlyOnce_AtAnyFrameRate()
        {
            var recording = new EchoRecording(1);
            var hit = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);
            for (int i = 0; i <= 20; i++)
            {
                recording.AddHit(i * 0.05f, new SwingHitbox(i, Vector3.zero, Quaternion.identity, Vector3.one, hit));
            }

            foreach (float step in new[] { 0.011f, 0.033f, 0.25f })
            {
                var found = new List<SwingHitbox>();
                int total = 0;
                float before = -1f;
                for (float time = 0f; before < 1.1f; time += step)
                {
                    recording.GetHits(before, time, found);
                    total += found.Count;
                    before = time;
                }

                Assert.That(total, Is.EqualTo(21), $"Step {step}");
            }
        }

        [Test]
        public void AimHelp_SlidesToAPushedEnemy_ButNeverFarOrForNothing()
        {
            var size = new Vector3(1.6f, 1.2f, 1.4f);
            Assert.That(EchoAim.Slide(Vector3.zero, size, new Vector3(0f, 1f, 0.2f), 1.5f), Is.EqualTo(Vector3.zero), "Already inside.");

            Vector3 slide = EchoAim.Slide(Vector3.zero, size, new Vector3(0f, 1f, 1.5f), 1.5f);
            Assert.That(slide.z, Is.EqualTo(1.15f).Within(0.001f));
            Assert.That(slide.y, Is.Zero);

            Assert.That(EchoAim.Slide(Vector3.zero, size, Vector3.forward * 2f, 1.5f).magnitude, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(EchoAim.Slide(Vector3.zero, size, Vector3.forward * 5f, 1.5f), Is.EqualTo(Vector3.zero), "Out of reach.");
        }
    }
}
