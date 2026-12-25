using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class TestingCheatsTests
    {
        [SetUp]
        [TearDown]
        public void Reset() => TestingCheats.Reset();

        [Test]
        public void Defaults_AreAllNeutralOff()
        {
            Assert.That(TestingCheats.Invincible, Is.False);
            Assert.That(TestingCheats.AutoFullHeal, Is.False);
            Assert.That(TestingCheats.InstantRespawn, Is.False);
            Assert.That(TestingCheats.NoCooldown, Is.False);
            Assert.That(TestingCheats.Lucky, Is.False);
            Assert.That(TestingCheats.EffectiveDamageDealtMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.EffectiveMoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.EffectiveAttackSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
            Assert.That(TestingCheats.EffectiveMaxLevel(10), Is.EqualTo(10));
        }

        [Test]
        public void MultipliersAndInvincibility_StepBothDirectionsAndResetCleanly()
        {
            TestingCheats.StepDamageDealt(1);
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(2f));
            TestingCheats.StepDamageDealt(1);
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(5f));
            TestingCheats.StepDamageDealt(-1);
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(2f));

            TestingCheats.StepDamageTaken(1);
            Assert.That(TestingCheats.DamageTakenMultiplier, Is.EqualTo(0.5f));
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(0.5f));
            TestingCheats.StepDamageTaken(-1);
            Assert.That(TestingCheats.DamageTakenMultiplier, Is.EqualTo(1f));

            TestingCheats.StepMoveSpeed(1);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(1.25f));
            TestingCheats.StepMoveSpeed(-2);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(1f));
            TestingCheats.StepMoveSpeed(-1);
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(0.75f));

            TestingCheats.StepAttackSpeed(1);
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(1.25f));
            TestingCheats.StepAttackSpeed(-1);
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(1f));
            TestingCheats.StepAttackSpeed(-1);
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(0.75f));

            TestingCheats.Invincible = true;
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(0f));

            TestingCheats.Invincible = false;
            TestingCheats.Lucky = true;
            Assert.That(TestingCheats.EffectiveDamageTakenMultiplier, Is.EqualTo(0f));

            TestingCheats.Reset();
            Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.DamageTakenMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.MoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.AttackSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
            Assert.That(TestingCheats.Invincible, Is.False);
            Assert.That(TestingCheats.Lucky, Is.False);
        }

        [Test]
        public void LevelCapOverride_StepsBidirectionallyAndControlsSharedProgression()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                config.MaxLevel = 10;
                config.BaseMemoryPerLevel = 20;
                config.MemoryPerLevelStep = 0;

                // Stepping backward from Default (0) wraps directly to Unlimited (-1).
                TestingCheats.StepLevelCap(-1);
                Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(-1));
                Assert.That(TestingCheats.LevelCapLabel(), Is.EqualTo("Unlimited"));
                Assert.That(TestingCheats.EffectiveMaxLevel(config.MaxLevel), Is.EqualTo(int.MaxValue));

                var unlimitedProg = new SharedProgression(config);
                unlimitedProg.AddMemory(20 * 14);
                Assert.That(unlimitedProg.Level, Is.EqualTo(15), "Unlimited cap allows levelling past default cap 10.");
                Assert.That(unlimitedProg.IsMaxLevel, Is.False);

                // Stepping forward wraps back to Default (0), then explicit cap 5.
                TestingCheats.StepLevelCap(1);
                Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
                Assert.That(TestingCheats.LevelCapLabel(), Is.EqualTo("Default (10)"));

                TestingCheats.StepLevelCap(1);
                Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(5));
                Assert.That(TestingCheats.LevelCapLabel(), Is.EqualTo("Lv 5"));

                var cappedProg = new SharedProgression(config);
                cappedProg.AddMemory(20 * 10);
                Assert.That(cappedProg.Level, Is.EqualTo(5), "Explicit cap 5 stops progression at level 5.");
                Assert.That(cappedProg.IsMaxLevel, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void CharacterMotor_SpeedMultiplier_ScalesHorizontalRunSpeed()
        {
            var config = ScriptableObject.CreateInstance<MovementConfig>();
            try
            {
                var normalMotor = new CharacterMotor(config) { SpeedMultiplier = 1f };
                var fastMotor = new CharacterMotor(config) { SpeedMultiplier = 2f };
                var slowMotor = new CharacterMotor(config) { SpeedMultiplier = 0.5f };

                var input = new MotorInput(Vector2.up, jumpPressed: false, jumpHeld: false, isGrounded: true,
                    dodgePressed: false, facing: Vector2.up, isLocked: false, lockedHorizontalVelocity: Vector2.zero);

                for (int i = 0; i < 60; i++)
                {
                    normalMotor.Tick(input, 0.016f);
                    fastMotor.Tick(input, 0.016f);
                    slowMotor.Tick(input, 0.016f);
                }

                Assert.That(fastMotor.Velocity.z, Is.EqualTo(normalMotor.Velocity.z * 2f).Within(0.05f));
                Assert.That(slowMotor.Velocity.z, Is.EqualTo(normalMotor.Velocity.z * 0.5f).Within(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
