using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEditor;

namespace Echo.Tests
{
    public class ParryCueTests
    {
        const float Lead = 0.3f;

        [Test]
        public void HiddenUntilItIsTime_AndOnceTheBlowLands()
        {
            Assert.That(ParryCue.Size(Lead + 0.01f, Lead), Is.EqualTo(0f));
            Assert.That(ParryCue.Size(0f, Lead), Is.EqualTo(0f));
            Assert.That(ParryCue.Size(-0.1f, Lead), Is.EqualTo(0f));
            Assert.That(ParryCue.Size(0.1f, 0f), Is.EqualTo(0f), "No lead, no glint.");
        }

        [Test]
        public void SnapsOpen_ThenDrawsInUntilTheBlowLands()
        {
            float open = ParryCue.Size(Lead - 0.05f, Lead);
            Assert.That(open, Is.GreaterThan(0.8f), "Plain to see within three frames.");
            Assert.That(ParryCue.Size(0.1f, Lead), Is.LessThan(open));
            Assert.That(ParryCue.Size(0.001f, Lead), Is.GreaterThan(0.4f), "Still there as it lands.");
        }

        /// <summary>The lesson is only true if every blade that can be parried warns at the same time.</summary>
        [Test]
        public void TheLessonAndTheEnemies_GlintEquallyEarly()
        {
            var lesson = Load<TutorialConfig>("Tutorial");
            Assert.That(Load<MeleeEnemyConfig>("Lunger").ParryCueTime, Is.EqualTo(lesson.ParryCueTime));
            Assert.That(Load<BossConfig>("Bulwark").ParryCueTime, Is.EqualTo(lesson.ParryCueTime));
            var vitals = Load<PlayerVitalsConfig>("PlayerVitals");
            Assert.That(lesson.ParryCueTime, Is.GreaterThan(vitals.ParryWindow), "Pressing the instant it shows is too early, so there is time to react.");
        }

        static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"Assets/Echo/Config/{name}.asset");
            Assert.That(asset, Is.Not.Null, name);
            return asset;
        }
    }
}
