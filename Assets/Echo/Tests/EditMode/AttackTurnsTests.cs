using Echo.Enemies;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class AttackTurnsTests
    {
        readonly object _first = new object();
        readonly object _second = new object();
        readonly object _third = new object();

        [Test]
        public void OnlyOneEnemyAttacksAtATime_ThenAGapBeforeTheNext()
        {
            var turns = new AttackTurns();

            Assert.That(turns.MayAttack(_first, 0f), Is.True);
            turns.Claim(_first, 0f);
            Assert.That(turns.MayAttack(_second, 0f), Is.False);
            Assert.That(turns.MayAttack(_first, 0f), Is.True);

            turns.Release(_first, 1f, 0.5f);
            Assert.That(turns.MayAttack(_second, 1.4f), Is.False);
            Assert.That(turns.MayAttack(_second, 1.5f), Is.True);
        }

        [Test]
        public void AnotherEnemy_CannotEndTheTurn()
        {
            var turns = new AttackTurns();
            turns.Claim(_first, 0f);

            turns.Release(_second, 0f, 0f);

            Assert.That(turns.MayAttack(_second, 10f), Is.False);
        }

        [Test]
        public void TwoMayAttackAtOnce_StartingApart_AndAThirdWaits()
        {
            var turns = new AttackTurns();
            turns.Claim(_first, 0f);
            Assert.That(turns.MayAttack(_second, 0.2f, 2, 0.3f), Is.False, "Too soon after the first.");
            Assert.That(turns.MayAttack(_second, 0.3f, 2, 0.3f), Is.True);
            turns.Claim(_second, 0.3f);
            Assert.That(turns.MayAttack(_third, 5f, 2, 0.3f), Is.False);

            turns.Release(_first, 5f, 0.5f);
            Assert.That(turns.MayAttack(_third, 5.4f, 2, 0.3f), Is.False, "The gap belongs to the turn that ended.");
            Assert.That(turns.MayAttack(_third, 5.5f, 2, 0.3f), Is.True);
        }
    }
}
