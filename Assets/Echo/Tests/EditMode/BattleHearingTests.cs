using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class BattleHearingTests
    {
        static readonly Rect Field = Rect.MinMaxRect(5f, 232f, 21f, 261f);

        [Test]
        public void TheBattleIsSilentFarOff_AndGrowsWithEveryStepTowardIt()
        {
            var config = ScriptableObject.CreateInstance<WarFrontConfig>();
            float Heard(float z) => BattleHearing.Loudness(BattleHearing.Distance(Field, new Vector2(13f, z)), config.HearFull, config.HearFrom);
            Assert.That(Heard(100f), Is.Zero);
            Assert.That(Heard(Field.yMin - config.HearFrom), Is.EqualTo(0f).Within(0.001f));
            float before = 0f;
            for (float z = Field.yMin - config.HearFrom + 1f; z <= Field.yMin; z += 1f)
            {
                float now = Heard(z);
                Assert.That(now, Is.GreaterThanOrEqualTo(before));
                Assert.That(now - before, Is.LessThan(0.1f), "No step in it.");
                before = now;
            }

            Assert.That(before, Is.EqualTo(1f));
            Assert.That(Heard(245f), Is.EqualTo(1f), "In the middle of it.");
            Object.DestroyImmediate(config);
        }
    }
}
