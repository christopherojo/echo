using Echo.Enemies;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    public class AttackTurnsTests
    {
        [Test]
        public void OnlyOneEnemyAttacksAtATime_ThenAGapBeforeTheNext()
        {
            var turns = new AttackTurns();
            object first = new object();
            object second = new object();

            Assert.That(turns.MayAttack(first, 0f), Is.True);
            turns.Claim(first);
            Assert.That(turns.MayAttack(second, 0f), Is.False);
            Assert.That(turns.MayAttack(first, 0f), Is.True);

            turns.Release(first, 1f, 0.5f);
            Assert.That(turns.MayAttack(second, 1.4f), Is.False);
            Assert.That(turns.MayAttack(second, 1.5f), Is.True);
        }

        [Test]
        public void AnotherEnemy_CannotTakeOrEndTheTurn()
        {
            var turns = new AttackTurns();
            object first = new object();
            object second = new object();
            turns.Claim(first);

            turns.Claim(second);
            turns.Release(second, 0f, 0f);

            Assert.That(turns.MayAttack(second, 10f), Is.False);
        }
    }
}
