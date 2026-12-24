using Echo.Combat;
using Echo.Progression;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class EchoFlaskTests
    {
        [Test]
        public void TryStartDrink_RequiresChargesNotDrinkingAndHurt()
        {
            var flask = new EchoFlaskState(startingCharges: 2, maxCharges: 5, checkpointRefillTo: 2);

            Assert.That(flask.TryStartDrink(1.0f), Is.False, "Should not waste a flask at full health.");
            Assert.That(flask.TryStartDrink(0.9995f), Is.False, "Near-full threshold should prevent waste.");
            Assert.That(flask.TryStartDrink(0.6f), Is.True);
            Assert.That(flask.IsDrinking, Is.True);
            Assert.That(flask.TryStartDrink(0.5f), Is.False, "Cannot start a second drink while already sipping.");

            var empty = new EchoFlaskState(startingCharges: 0, maxCharges: 5, checkpointRefillTo: 2);
            Assert.That(empty.TryStartDrink(0.3f), Is.False, "Cannot drink with zero charges.");
        }

        [Test]
        public void Tick_ConsumesAndHealsAtHealAtTime_OncePerDrink()
        {
            var flask = new EchoFlaskState(
                startingCharges: 2,
                maxCharges: 5,
                checkpointRefillTo: 2,
                healFraction: 0.45f,
                drinkDuration: 0.72f,
                healAtTime: 0.42f,
                moveSpeedScale: 0.35f);

            Assert.That(flask.TryStartDrink(0.5f), Is.True);
            Assert.That(flask.Tick(0.20f), Is.False);
            Assert.That(flask.Charges, Is.EqualTo(2), "Charge is preserved until HealAtTime.");
            Assert.That(flask.Tick(0.21f), Is.False);
            Assert.That(flask.IsDrinking, Is.True);

            // Crosses 0.42 s -> consumes 1 charge and returns true once.
            Assert.That(flask.Tick(0.02f), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(1));
            Assert.That(flask.HealTriggeredThisDrink, Is.True);
            Assert.That(flask.IsDrinking, Is.True, "Drink recovery continues until 0.72 s.");

            // Remaining drink ticks never trigger a second heal.
            Assert.That(flask.Tick(0.20f), Is.False);
            Assert.That(flask.Tick(0.10f), Is.False);
            Assert.That(flask.IsDrinking, Is.False);
            Assert.That(flask.Charges, Is.EqualTo(1));
        }

        [Test]
        public void Interrupt_BeforeHealAtTime_CancelsWithoutLosingCharge()
        {
            var flask = new EchoFlaskState(startingCharges: 2, maxCharges: 5, checkpointRefillTo: 2, drinkDuration: 0.72f, healAtTime: 0.42f);

            Assert.That(flask.TryStartDrink(0.4f), Is.True);
            Assert.That(flask.Tick(0.30f), Is.False);
            flask.Interrupt();

            Assert.That(flask.IsDrinking, Is.False);
            Assert.That(flask.DrinkElapsed, Is.EqualTo(0f));
            Assert.That(flask.Charges, Is.EqualTo(2), "Early stagger should not unfairly waste the flask charge.");
            Assert.That(flask.Tick(0.50f), Is.False);
        }

        [Test]
        public void Interrupt_AfterHealAtTime_DoesNotRefundAlreadyDrankCharge()
        {
            var flask = new EchoFlaskState(startingCharges: 2, maxCharges: 5, checkpointRefillTo: 2, drinkDuration: 0.72f, healAtTime: 0.42f);

            Assert.That(flask.TryStartDrink(0.4f), Is.True);
            Assert.That(flask.Tick(0.45f), Is.True);
            flask.Interrupt();

            Assert.That(flask.IsDrinking, Is.False);
            Assert.That(flask.Charges, Is.EqualTo(1));
        }

        [Test]
        public void AddCharge_AndCheckpointRefill_RespectCapAndPreserveBankedCharges()
        {
            var flask = new EchoFlaskState(startingCharges: 2, maxCharges: 5, checkpointRefillTo: 2);

            Assert.That(flask.AddCharge(2), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(4));
            Assert.That(flask.RefillAtCheckpoint(), Is.False, "Checkpoints must never reduce banked charges above CheckpointRefillTo.");
            Assert.That(flask.Charges, Is.EqualTo(4));

            Assert.That(flask.AddCharge(3), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(5), "Charges must cap at MaxCharges.");
            Assert.That(flask.AddCharge(1), Is.False);

            flask.SetCharges(0);
            Assert.That(flask.RefillAtCheckpoint(), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(2), "Empty flask refills to CheckpointRefillTo.");
            Assert.That(flask.RefillAtCheckpoint(), Is.False);
        }

        [Test]
        public void HealthOrbDropChance_ScalesWithWoundsAndGuaranteesHeavyOrBoss()
        {
            Assert.That(EchoFlaskConfig.ComputeHealthOrbDropChance(0.35f, 0.40f, 1.0f, isHeavyOrBoss: false),
                Is.EqualTo(0.35f).Within(1e-4f));
            Assert.That(EchoFlaskConfig.ComputeHealthOrbDropChance(0.35f, 0.40f, 0.5f, isHeavyOrBoss: false),
                Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(EchoFlaskConfig.ComputeHealthOrbDropChance(0.35f, 0.40f, 0.0f, isHeavyOrBoss: false),
                Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(EchoFlaskConfig.ComputeHealthOrbDropChance(0.35f, 0.40f, 1.0f, isHeavyOrBoss: true),
                Is.EqualTo(1.0f).Within(1e-4f));
        }

        [Test]
        public void Health_Heal_ClampsToMaxAndIgnoresDead()
        {
            var health = new Health(100f);
            health.Damage(30f);

            Assert.That(health.Heal(20f), Is.EqualTo(20f).Within(1e-4f));
            Assert.That(health.Current, Is.EqualTo(90f).Within(1e-4f));
            Assert.That(health.Heal(50f), Is.EqualTo(10f).Within(1e-4f));
            Assert.That(health.Current, Is.EqualTo(100f).Within(1e-4f));

            health.Damage(100f);
            Assert.That(health.IsDead, Is.True);
            Assert.That(health.Heal(50f), Is.EqualTo(0f));
            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void JourneyFlasks_PersistsAndClearsCleanly()
        {
            JourneyFlasks.Clear();
            Assert.That(JourneyFlasks.TryGet(0, out _), Is.False);
            Assert.That(JourneyFlasks.GetOrDefault(0, 2), Is.EqualTo(2));

            JourneyFlasks.Set(0, 4);
            JourneyFlasks.Set(1, 3);
            Assert.That(JourneyFlasks.TryGet(0, out int p1), Is.True);
            Assert.That(p1, Is.EqualTo(4));
            Assert.That(JourneyFlasks.GetOrDefault(1, 2), Is.EqualTo(3));

            JourneyFlasks.Clear();
            Assert.That(JourneyFlasks.TryGet(0, out _), Is.False);
        }

        [Test]
        public void StrategicDefaults_CapAtThree_AndRequire1500msContinuousHold()
        {
            var flask = new EchoFlaskState();
            Assert.That(flask.MaxCharges, Is.EqualTo(3));
            Assert.That(flask.Charges, Is.EqualTo(2));
            Assert.That(flask.CheckpointRefillTo, Is.EqualTo(2));
            Assert.That(flask.DrinkDuration, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(flask.HealAtTime, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(flask.MoveSpeedMultiplier, Is.EqualTo(0.42f).Within(1e-4f));

            // Releasing early at 1.0 s cancels cleanly without consuming a charge.
            Assert.That(flask.TryStartDrink(0.4f), Is.True);
            Assert.That(flask.Tick(1.0f, held: true), Is.False);
            Assert.That(flask.IsDrinking, Is.True);
            Assert.That(flask.Charges, Is.EqualTo(2));

            Assert.That(flask.Tick(0.05f, held: false), Is.False);
            Assert.That(flask.IsDrinking, Is.False, "Releasing early must cancel the flask channel.");
            Assert.That(flask.Charges, Is.EqualTo(2), "Releasing early must not consume a charge.");

            // Holding continuously for 1.5 s consumes 1 charge and triggers the heal.
            Assert.That(flask.TryStartDrink(0.4f), Is.True);
            Assert.That(flask.Tick(0.75f, held: true), Is.False);
            Assert.That(flask.DrinkProgress, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(flask.Tick(0.75f, held: true), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(1));
            Assert.That(flask.IsDrinking, Is.False);

            // Adding charges caps strictly at 3.
            Assert.That(flask.AddCharge(5), Is.True);
            Assert.That(flask.Charges, Is.EqualTo(3));
            Assert.That(flask.AddCharge(1), Is.False);
        }
    }
}
