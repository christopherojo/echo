using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests
{
    public class ParryCueTests
    {
        [Test]
        public void HiddenUntilItIsTime_AndOnceTheBlowLands()
        {
            Assert.That(ParryCue.At(ParryCue.Lead + 0.01f).Shows, Is.False);
            Assert.That(ParryCue.At(0f).Shows, Is.False);
            Assert.That(ParryCue.At(-0.1f).Shows, Is.False);
        }

        [Test]
        public void TheSplintersRunTogetherAtAnEvenSpeed_AndMeetAsTheStarFlashes()
        {
            float before = -1f, step = -1f;
            for (float left = ParryCue.Lead - 0.001f; left > ParryCue.StarLead + 0.0001f; left -= 0.01f)
            {
                ParryPose pose = ParryCue.At(left);
                Assert.That(pose.Star, Is.EqualTo(0f), "No star before it is time to press.");
                Assert.That(pose.Gather, Is.GreaterThan(before));
                Assert.That(step < 0f || Mathf.Abs(pose.Gather - before - step) < 0.001f, Is.True, "One can see it coming.");
                step = before >= 0f ? pose.Gather - before : step;
                before = pose.Gather;
            }

            Assert.That(before, Is.GreaterThan(0.95f));
            ParryPose flash = ParryCue.At(ParryCue.StarLead - 0.03f);
            Assert.That(flash.Gather, Is.LessThan(0f));
            Assert.That(flash.Star, Is.GreaterThan(1.2f), "Largest within two frames,");
            Assert.That(flash.White, Is.GreaterThan(0.9f), "and white.");
            Assert.That(ParryCue.At(0.001f).Star, Is.GreaterThan(0.8f), "It burns until the blow lands.");
        }

        [Test]
        public void ABlowNoParryHolds_BurstsApart_AndNeverShowsAStar()
        {
            float before = 2f;
            for (float left = ParryCue.Lead - 0.001f; left > 0.001f; left -= 0.01f)
            {
                ParryPose pose = ParryCue.HeavyAt(left);
                Assert.That(pose.Star, Is.EqualTo(0f));
                Assert.That(pose.Gather, Is.LessThan(before), "The other way round than a parry's.");
                before = pose.Gather;
            }

            Assert.That(ParryCue.HeavyAt(ParryCue.Lead + 0.01f).Shows, Is.False);
            Assert.That(ParryCue.HeavyAt(0f).Shows, Is.False);
        }

        [Test]
        public void TheStarIsAsLargeOnTheScreen_FromFarAway()
        {
            // A lens of 40 degrees: this much of the picture's height, centre to tip.
            float Share(float distance) => ParryCue.SizeAt(distance) / (2f * distance * Mathf.Tan(20f * Mathf.Deg2Rad));
            foreach (float distance in new[] { 12f, 16f, 25f, 38f })
            {
                Assert.That(Share(distance), Is.InRange(0.06f, 0.1f), $"{distance} m");
            }
        }

        /// <summary>Whoever presses as the star flashes is right, and so is anybody a little early or late.</summary>
        [Test]
        public void PressingOnTheStar_Holds_AndSoDoesALittleEarlyOrLate()
        {
            var vitals = Load<PlayerVitalsConfig>("PlayerVitals");
            Assert.That(vitals.ParryWindow, Is.GreaterThanOrEqualTo(ParryCue.StarLead + 0.06f), "A press just before the flash still holds when the blow lands.");
            Assert.That(ParryCue.StarLead, Is.GreaterThanOrEqualTo(0.15f), "Time to press once it is seen.");
            Assert.That(vitals.ParryWindow, Is.LessThanOrEqualTo(0.3f), "Still something to get right.");
        }

        [Test]
        public void TheLessonAndTheEnemies_ShowTheSameSign()
        {
            Assert.That(Load<TutorialConfig>("Tutorial").ParryCueTime, Is.GreaterThan(0f));
            Assert.That(Load<MeleeEnemyConfig>("Lunger").ParryCueTime, Is.GreaterThan(0f));
            Assert.That(Load<BossConfig>("Bulwark").ParryCueTime, Is.GreaterThan(0f));
        }

        static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"Assets/Echo/Config/{name}.asset");
            Assert.That(asset, Is.Not.Null, name);
            return asset;
        }
    }
}
