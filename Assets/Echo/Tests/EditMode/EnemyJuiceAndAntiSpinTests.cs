using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Verifies anti-spin caps, Customs Machine ratchet turning, and enemy death-style classification.</summary>
    public class EnemyJuiceAndAntiSpinTests
    {
        const float Dt = 1f / 120f;

        [Test]
        public void Bulwark_SlamWindup_LocksFacingAndCapsWindupTurnRate()
        {
            var config = ScriptableObject.CreateInstance<BossConfig>();
            try
            {
                var brain = new BossBrain(config, Vector2.up);
                // Put Bulwark directly into SlamWindup via mid-range chase pause.
                var front = new EnemySenses(true, new Vector2(0f, 8f));
                for (float t = 0f; t < 2f && brain.State != BossState.SlamWindup; t += Dt)
                {
                    brain.Tick(Dt, front, 1f);
                }

                Assert.That(brain.State, Is.EqualTo(BossState.SlamWindup));
                Assert.That(BossBrain.SlamLockTime, Is.GreaterThan(0f));

                // Early windup: target behind right; turn rate must be capped to <= 35% of TurnSpeed.
                var flank = new EnemySenses(true, new Vector2(8f, -1f));
                Vector2 startFacing = brain.Facing;
                float earlyWindow = config.SlamWindup - BossBrain.SlamLockTime - 2f * Dt;
                for (float t = 0f; t < earlyWindow; t += Dt)
                {
                    brain.Tick(Dt, flank, 1f);
                }

                float turned = Vector2.Angle(startFacing, brain.Facing);
                Assert.That(turned, Is.LessThanOrEqualTo(config.TurnSpeed * BossBrain.WindupTurnMultiplier * (earlyWindow + 2f * Dt) + 0.5f),
                    "SlamWindup tracking should be capped to 35% of TurnSpeed.");

                // Enter lock window and advance to leap: facing must remain locked.
                brain.Tick(0.03f, flank, 1f);
                Vector2 lockedFacing = brain.Facing;
                for (float t = 0f; t < BossBrain.SlamLockTime + 0.05f && brain.State == BossState.SlamWindup; t += Dt)
                {
                    brain.Tick(Dt, new EnemySenses(true, new Vector2(-8f, -8f)), 1f);
                }

                Assert.That(Vector2.Angle(lockedFacing, brain.Facing), Is.LessThan(0.01f),
                    "SlamWindup must hold a real lock window before leaping.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Bulwark_SweepAndChargeWindups_CapTurnRateToThirtyFivePercent()
        {
            var config = ScriptableObject.CreateInstance<BossConfig>();
            try
            {
                // Sweep windup.
                var sweep = new BossBrain(config, Vector2.up);
                sweep.Tick(Dt, new EnemySenses(true, new Vector2(0f, 2f)), 1f);
                Assert.That(sweep.State, Is.EqualTo(BossState.SweepWindup));
                Vector2 beforeSweep = sweep.Facing;
                float measure = 0.25f;
                for (float t = 0f; t < measure; t += Dt)
                {
                    sweep.Tick(Dt, new EnemySenses(true, new Vector2(2f, 0f)), 1f);
                }

                Assert.That(Vector2.Angle(beforeSweep, sweep.Facing),
                    Is.LessThanOrEqualTo(config.TurnSpeed * BossBrain.WindupTurnMultiplier * (measure + 2f * Dt) + 0.5f));

                // Charge windup.
                var charge = new BossBrain(config, Vector2.up);
                var far = new EnemySenses(true, new Vector2(0f, config.SlamMaxDistance + config.SweepRange + 2f));
                for (float t = 0f; t < 2f && charge.State != BossState.ChargeWindup; t += Dt)
                {
                    charge.Tick(Dt, far, 1f);
                }

                Assert.That(charge.State, Is.EqualTo(BossState.ChargeWindup));
                Vector2 beforeCharge = charge.Facing;
                for (float t = 0f; t < measure; t += Dt)
                {
                    charge.Tick(Dt, new EnemySenses(true, new Vector2(12f, 0f)), 1f);
                }

                Assert.That(Vector2.Angle(beforeCharge, charge.Facing),
                    Is.LessThanOrEqualTo(config.TurnSpeed * BossBrain.WindupTurnMultiplier * (measure + 2f * Dt) + 0.5f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void CustomsMachineBrain_PerformsSteppedRatchetTurnsWhileGuarding()
        {
            var config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            try
            {
                const float step = 1f / 60f;
                var brain = new CustomsMachineBrain(config, 95f, Vector3.zero, Vector3.back);
                var players = new List<BossTarget> { new BossTarget(0, new Vector3(8f, 0f, 0f), true) };
                brain.Wake();
                for (float t = 0f; t < config.WakeTime + step; t += step)
                {
                    brain.Tick(step, players);
                }

                Assert.That(brain.Phase, Is.EqualTo(MachinePhase.Guarding));
                int pauseFrames = 0;
                int turnFrames = 0;
                Vector2 prev = brain.Facing;
                float maxSingleBurst = 0f;
                float currentBurst = 0f;

                for (float t = 0f; t < 1.2f; t += step)
                {
                    brain.Tick(step, players);
                    float delta = Vector2.Angle(prev, brain.Facing);
                    prev = brain.Facing;
                    if (delta < 0.01f)
                    {
                        pauseFrames++;
                        if (currentBurst > maxSingleBurst)
                        {
                            maxSingleBurst = currentBurst;
                        }

                        currentBurst = 0f;
                    }
                    else
                    {
                        turnFrames++;
                        currentBurst += delta;
                    }
                }

                if (currentBurst > maxSingleBurst)
                {
                    maxSingleBurst = currentBurst;
                }

                Assert.That(brain.RatchetSteps, Is.GreaterThanOrEqualTo(3), "Should execute discrete ratchet steps.");
                Assert.That(pauseFrames, Is.GreaterThan(turnFrames), "Most of guarding turn time should be locked between ratchets.");
                Assert.That(maxSingleBurst, Is.InRange(CustomsMachineBrain.RatchetStepDegrees - 3f, CustomsMachineBrain.RatchetStepDegrees + 0.5f));
                Assert.That(Vector2.Angle(brain.Facing, Vector2.right), Is.LessThan(1f), "Still completes the 90° turn promptly.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void RangedEnemyBrain_CapsStationaryAndAimTurnSpeed()
        {
            var config = ScriptableObject.CreateInstance<RangedEnemyConfig>();
            try
            {
                config.TurnSpeed = 200f;
                config.AimTime = 0.9f;
                config.AimLockTime = 0.25f;
                float midDist = (config.PreferredMinDistance + config.PreferredMaxDistance) * 0.5f;
                const float window = 0.2f;

                var stationary = new RangedEnemyBrain(config, Vector2.up);
                Vector2 start = stationary.Facing;
                for (float t = 0f; t < window; t += Dt)
                {
                    stationary.Tick(Dt, new EnemySenses(true, new Vector2(midDist, 0f), mayAttack: false));
                }

                Assert.That(stationary.Velocity, Is.EqualTo(Vector2.zero));
                Assert.That(Vector2.Angle(start, stationary.Facing),
                    Is.LessThanOrEqualTo(config.TurnSpeed * RangedEnemyBrain.StationaryTurnMultiplier * (window + 2f * Dt) + 0.5f));

                var aiming = new RangedEnemyBrain(config, Vector2.up);
                for (float t = 0f; t < 3f && aiming.State != RangedState.Aim; t += Dt)
                {
                    aiming.Tick(Dt, new EnemySenses(true, new Vector2(0f, midDist)));
                }

                Assert.That(aiming.State, Is.EqualTo(RangedState.Aim));
                Vector2 aimStart = aiming.Facing;
                for (float t = 0f; t < window; t += Dt)
                {
                    aiming.Tick(Dt, new EnemySenses(true, new Vector2(midDist, 0f)));
                }

                Assert.That(Vector2.Angle(aimStart, aiming.Facing),
                    Is.LessThanOrEqualTo(config.TurnSpeed * RangedEnemyBrain.AimTurnMultiplier * (window + 2f * Dt) + 0.5f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void MeleeEnemyBrain_CapsStationaryAndWindupTurnSpeed()
        {
            var config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            try
            {
                config.TurnSpeed = 200f;
                config.WindupTime = 0.9f;
                config.WindupLockTime = 0.25f;

                // Waiting (stationary/circling without attacking) <= 45% TurnSpeed.
                var waiting = new MeleeEnemyBrain(config, Vector2.up);
                float window = 0.2f;
                var flankWait = new EnemySenses(true, new Vector2(config.WaitDistance, 0f), mayAttack: false);
                Vector2 waitStart = waiting.Facing;
                for (float t = 0f; t < window; t += Dt)
                {
                    waiting.Tick(Dt, flankWait);
                }

                float waitTurn = Vector2.Angle(waitStart, waiting.Facing);
                Assert.That(waitTurn, Is.LessThanOrEqualTo(config.TurnSpeed * MeleeEnemyBrain.StationaryTurnMultiplier * (window + 2f * Dt) + 0.5f));

                // Windup <= 35% TurnSpeed.
                var winding = new MeleeEnemyBrain(config, Vector2.up);
                winding.Tick(Dt, new EnemySenses(true, new Vector2(0f, config.AttackRange * 0.8f)));
                Assert.That(winding.State, Is.EqualTo(MeleeState.Windup));
                Vector2 windupStart = winding.Facing;
                for (float t = 0f; t < window; t += Dt)
                {
                    winding.Tick(Dt, new EnemySenses(true, new Vector2(config.AttackRange * 0.8f, 0f)));
                }

                float windupTurn = Vector2.Angle(windupStart, winding.Facing);
                Assert.That(windupTurn, Is.LessThanOrEqualTo(config.TurnSpeed * MeleeEnemyBrain.WindupTurnMultiplier * (window + 2f * Dt) + 0.5f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void MeleeEnemyBrain_AfterCatch_SmoothlyEasesTurnInsteadOfSnapping()
        {
            var config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            try
            {
                config.TurnSpeed = 200f;
                config.CatchTime = 0.45f;
                var brain = new MeleeEnemyBrain(config, Vector2.up);
                brain.Catch();
                Assert.That(brain.State, Is.EqualTo(MeleeState.Catch));

                for (float t = 0f; t < config.CatchTime + Dt; t += Dt)
                {
                    brain.Tick(Dt, new EnemySenses(true, new Vector2(3f, 0f), mayAttack: false));
                }

                Assert.That(brain.State, Is.EqualTo(MeleeState.Chase));
                Vector2 afterCatch = brain.Facing;
                brain.Tick(Dt, new EnemySenses(true, new Vector2(3f, 0f), mayAttack: false));
                float firstFrameTurn = Vector2.Angle(afterCatch, brain.Facing);
                float unEasedMax = config.TurnSpeed * MeleeEnemyBrain.StationaryTurnMultiplier * Dt;
                Assert.That(firstFrameTurn, Is.LessThan(unEasedMax * 0.5f), "Turn should ease in right after Catch.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

#if UNITY_EDITOR
        [Test]
        public void EnemyConfigs_ClassifyGuardsAsKneel_AndOthersAsExplode()
        {
            string[] kneelNames = { "Wayguard", "Bulwark" };
            string[] explodeNames =
            {
                "Lunger", "Spitter", "Rimebell", "Stumplash", "Tollbell", "Falselight",
                "Leafwing", "Snuffwing", "Cinderfin", "PanSkate", "QuayCrab", "Ramkin",
                "Slagtoad", "Hookhand", "Wakeblade", "Raker",
            };

            foreach (string name in kneelNames)
            {
                var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Echo/Config/{name}.asset");
                Assert.That(config, Is.Not.Null, $"Missing config {name}.asset");
                Assert.That(config.DeathStyle, Is.EqualTo(EnemyDeathStyle.Kneel), $"{name} should kneel on defeat.");
            }

            foreach (string name in explodeNames)
            {
                var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Echo/Config/{name}.asset");
                Assert.That(config, Is.Not.Null, $"Missing config {name}.asset");
                Assert.That(config.DeathStyle, Is.EqualTo(EnemyDeathStyle.Explode), $"{name} should explode on defeat.");
            }
        }
#endif
    }
}
