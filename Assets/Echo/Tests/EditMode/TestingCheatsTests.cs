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
        public void AsMade_NothingIsChanged()
        {
            for (int player = 0; player < 2; player++)
            {
                PlayerCheats one = TestingCheats.For(player);
                Assert.That(one.Invincible || one.Lucky || one.InstantHeal || one.EndlessEcho || one.EndlessFlasks || one.NoCooldown, Is.False);
                Assert.That(one.EchoDelay, Is.LessThan(0f), "As usual.");
                Assert.That(new[] { one.EffectiveDamageDealt, one.EffectiveDamageTaken, one.EffectiveMoveSpeed, one.EffectiveAttackSpeed }, Is.All.EqualTo(1f));
            }

            Assert.That(TestingCheats.InstantRespawn || TestingCheats.AllStages || TestingCheats.KeepBossProgress, Is.False);
            Assert.That(TestingCheats.BossResistance, Is.EqualTo(1f));
            Assert.That(TestingCheats.BossDamage, Is.EqualTo(1f));
            Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
            Assert.That(TestingCheats.EffectiveMaxLevel(10), Is.EqualTo(10));
        }

        [Test]
        public void EachPlayerHasTheirOwn_AndResetTakesAllBack()
        {
            TestingCheats.For(1).Invincible = true;
            TestingCheats.For(1).NoCooldown = true;
            Assert.That(TestingCheats.For(0).NoCooldown, Is.False);
            TestingCheats.For(1).StepMoveSpeed(1);
            TestingCheats.For(1).StepEchoDelay(1);
            Assert.That(TestingCheats.For(1).EchoDelay, Is.EqualTo(PlayerCheats.EchoDelayOptions[1]));
            Assert.That(TestingCheats.For(0).EchoDelay, Is.LessThan(0f));
            Assert.That(TestingCheats.For(1).EffectiveDamageTaken, Is.Zero);
            Assert.That(TestingCheats.For(1).MoveSpeed, Is.EqualTo(1.25f));
            Assert.That(TestingCheats.For(0).EffectiveDamageTaken, Is.EqualTo(1f), "The other one's stays.");
            Assert.That(TestingCheats.For(0).MoveSpeed, Is.EqualTo(1f));

            TestingCheats.ForBoth(one => one.EndlessFlasks = true);
            Assert.That(TestingCheats.For(0).EndlessFlasks && TestingCheats.For(1).EndlessFlasks, Is.True);
            TestingCheats.BossDamage = 3f;
            TestingCheats.Reset();
            AsMade_NothingIsChanged();
        }

        [Test]
        public void Numbers_RightIsMore_AndStopAtBothEnds()
        {
            PlayerCheats one = TestingCheats.For(0);
            one.StepDamageTaken(1);
            Assert.That(one.DamageTaken, Is.EqualTo(1.5f));
            for (int i = 0; i < 20; i++)
            {
                one.StepDamageTaken(-1);
                one.StepDamageDealt(1);
                TestingCheats.StepBossResistance(1);
                TestingCheats.StepBossDamage(-1);
            }

            Assert.That(one.DamageTaken, Is.Zero);
            Assert.That(one.DamageDealt, Is.EqualTo(25f));
            Assert.That(TestingCheats.BossResistance, Is.EqualTo(3f));
            Assert.That(TestingCheats.BossDamage, Is.EqualTo(0.25f));
        }

        [Test]
        public void Lucky_OnlyTheBlowThatWouldKillMisses()
        {
            PlayerCheats one = TestingCheats.For(0);
            Assert.That(one.Misses(100f, 40f), Is.False, "Without luck everything hits.");
            one.Lucky = true;
            Assert.That(one.EffectiveDamageTaken, Is.EqualTo(1f));
            Assert.That(one.Misses(30f, 40f), Is.False);
            Assert.That(one.Misses(39f, 40f), Is.False, "One is left.");
            Assert.That(one.Misses(40f, 40f), Is.True);
            Assert.That(one.Misses(39.8f, 40f), Is.True, "What is left would be shown as nothing.");
            Assert.That(one.Misses(0f, 0.3f), Is.False);
        }

        [Test]
        public void LevelUp_GoesOnPastTheCapOfTheWay_AndToTheHighest()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                config.MaxLevel = 9;
                config.FirstCap = 3;
                config.Caps = new[] { new LevelCap() };
                var progress = new SharedProgression(config);
                for (int level = 1; level <= 5; level++)
                {
                    TestingCheats.LevelUp(progress);
                    Assert.That(progress.Level, Is.EqualTo(level), "One each time.");
                }

                TestingCheats.LevelUpToHighest(progress);
                Assert.That(progress.Level, Is.EqualTo(9));
                TestingCheats.LevelUp(progress);
                Assert.That(progress.Level, Is.EqualTo(9), "There is nothing above it.");

                TestingCheats.LevelCapOverride = -1;
                TestingCheats.LevelUpToHighest(progress);
                Assert.That(progress.Level, Is.EqualTo(9), "Without a cap it still ends somewhere.");
                TestingCheats.LevelUp(progress);
                Assert.That(progress.Level, Is.EqualTo(10));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        /// <summary>N301.</summary>
        [Test]
        public void AllUpgrades_AndNone_AreOnesOwn_AndNoneGivesThePointsBack()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                var progress = new SharedProgression(config);
                progress.RaiseCap(5);
                TestingCheats.LevelUpToHighest(progress);
                int points = progress.PendingCountFor(0);
                Assert.That(points, Is.EqualTo(progress.Level).And.GreaterThan(1));
                Assert.That(progress.TryPick(1, 0, out _), Is.True);

                progress.ChooseAll(0);
                foreach (UpgradeKind kind in PlayerUpgrades.All)
                {
                    Assert.That(progress.UpgradesFor(0).CountOf(kind), Is.EqualTo(config.MostOf(kind)), $"{kind}");
                }

                Assert.That(progress.PendingCountFor(0), Is.Zero);
                Assert.That(progress.CurrentOfferFor(0), Is.Null);
                Assert.That(progress.UpgradesFor(1).TotalPicked, Is.EqualTo(1), "The other one's stay.");

                progress.ChooseAnew(0);
                Assert.That(progress.UpgradesFor(0).TotalPicked, Is.Zero);
                Assert.That(progress.UpgradesFor(0).DamageMultiplier, Is.EqualTo(1f));
                Assert.That(progress.PendingCountFor(0), Is.EqualTo(points));
                Assert.That(progress.TryPick(0, 0, out _), Is.True, "They can be chosen anew.");
                Assert.That(progress.PendingCountFor(1), Is.EqualTo(points - 1));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void LevelCapOverride_StepsBidirectionallyAndControlsSharedProgression()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            try
            {
                config.MaxLevel = 10;
                config.FirstLevelMemory = config.BaseMemoryPerLevel = 20;
                config.MemoryPerLevelStep = 0;

                // Stepping backward from Default (0) wraps directly to Unlimited (-1).
                TestingCheats.StepLevelCap(-1);
                Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(-1));
                Assert.That(TestingCheats.LevelCapLabel(), Is.EqualTo("Unlimited"));
                Assert.That(TestingCheats.EffectiveMaxLevel(config.MaxLevel), Is.EqualTo(int.MaxValue));

                var unlimitedProg = new SharedProgression(config);
                unlimitedProg.AddMemory(20 * 15);
                Assert.That(unlimitedProg.Level, Is.EqualTo(15), "Unlimited cap allows levelling past default cap 10.");
                Assert.That(unlimitedProg.IsMaxLevel, Is.False);

                // Stepping forward wraps back to Default (0), then explicit cap 5.
                TestingCheats.StepLevelCap(1);
                Assert.That(TestingCheats.LevelCapOverride, Is.EqualTo(0));
                Assert.That(TestingCheats.LevelCapLabel(), Is.EqualTo("Default"));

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
