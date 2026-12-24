using System.Collections.Generic;
using Echo.Bosses;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Wave 9 mid-stage verification tests: downhill avalanche, Lantern Heron lamp opacity curve, and all-stage Golden Hares.</summary>
    public class MidstagesWave9Tests
    {
        [Test]
        public void SnowSlides_SweepTopToBottom_AndShelterOnSouthSideOfBoulder()
        {
            var cfg = ScriptableObject.CreateInstance<RamConfig>();
            cfg.SlideSpeed = 10f;
            cfg.SlideDepth = 3f;
            cfg.LeeDepth = 4f;
            cfg.LeeMargin = 0.5f;

            var court = new RamCourt(new Vector2(30f, 138f), 16.7f,
                new[] { new Vector2(30f, 140f) }, new[] { 3.5f }, new[] { 0f });
            var slides = new SnowSlides(cfg, court);

            Assert.That(slides.Start, Is.GreaterThan(slides.End), "Avalanche must start at north mountain perch and sweep south (top-to-bottom).");
            slides.Send();
            float startFront = slides.Front(0);

            var exposed = new BossTarget(0, new Vector3(20f, 13.5f, 140f), true);
            var shelteredSouth = new BossTarget(1, new Vector3(30f, 13.5f, 137.5f), true); // south side of boulder at z=140
            var caughtNorth = new BossTarget(2, new Vector3(30f, 13.5f, 142.5f), true);    // north side (facing avalanche!)

            var hits = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                foreach (int id in slides.Tick(0.05f, new[] { exposed, shelteredSouth, caughtNorth }))
                {
                    hits.Add(id);
                }
            }

            Assert.That(slides.Count == 0 || slides.Front(0) < startFront, Is.True, "Front moves south (decreasing Z).");
            Assert.That(hits.Contains(0), Is.True, "Player in open is hit by downhill avalanche.");
            Assert.That(hits.Contains(2), Is.True, "Player on uphill (north) side of boulder is exposed and hit.");
            Assert.That(hits.Contains(1), Is.False, "Player hiding on downhill (south) side of boulder is sheltered.");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void LanternHeron_OpacityScalesWithLitLanterns()
        {
            Assert.That(LanternHeron.TargetOpacityForLit(0), Is.EqualTo(0.14f).Within(0.001f));
            Assert.That(LanternHeron.TargetOpacityForLit(1), Is.EqualTo(0.42f).Within(0.001f));
            Assert.That(LanternHeron.TargetOpacityForLit(2), Is.EqualTo(0.70f).Within(0.001f));
            Assert.That(LanternHeron.TargetOpacityForLit(3), Is.EqualTo(1.00f).Within(0.001f));
            Assert.That(LanternHeron.TargetOpacityForLit(4), Is.EqualTo(1.00f).Within(0.001f));
        }

        [TestCase(SceneNames.Awakening)]
        [TestCase(SceneNames.WarFront)]
        [TestCase(SceneNames.SaltPans)]
        [TestCase(SceneNames.TideLock)]
        [TestCase(SceneNames.Highmarch)]
        [TestCase(SceneNames.BuriedPass)]
        [TestCase(SceneNames.Ashforge)]
        [TestCase(SceneNames.Fenlight)]
        [TestCase(SceneNames.Greenwood)]
        [TestCase(SceneNames.LostValley)]
        [TestCase(SceneNames.OldCapital)]
        public void GoldenHareStageCatalog_PopulatesEveryCampaignStage(string sceneName)
        {
            IReadOnlyList<Vector3> spots = GoldenHareStageCatalog.SpotsFor(sceneName);
            Assert.That(spots.Count, Is.GreaterThanOrEqualTo(2), $"{sceneName} must have discoverable Golden Hares.");
        }

        [Test]
        public void LadleRing_ExposesRandomizedRightBearing()
        {
            var cfg = ScriptableObject.CreateInstance<AshforgeConfig>();
            float[] moulds = { 20f, 170f, 225f, 320f };
            for (int i = 0; i < moulds.Length; i++)
            {
                var ring = new LadleRing(cfg, 90f, moulds, i);
                Assert.That(ring.RightIndex, Is.EqualTo(i));
                Assert.That(ring.RightBearing, Is.EqualTo(moulds[i]));
            }

            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void LogPond_WrapLerpAlong_WrapsForwardWithoutTeleportingBackwards()
        {
            const float loop = 72f;
            // Odd lane at along=71 aligning to even lane at alignedAlong=8 (+9m forward across 72->0 wrap, NOT -63m backwards!).
            float half = Echo.Greenwood.LogPond.WrapLerpAlong(71f, 8f, 0.5f, loop);
            Assert.That(half, Is.EqualTo(3.5f).Within(0.01f));
            Assert.That(Echo.Greenwood.LogPond.WrapLerpAlong(71f, 8f, 1f, loop), Is.EqualTo(8f).Within(0.01f));
            Assert.That(Echo.Greenwood.LogPond.WrapLerpAlong(71f, 8f, 0f, loop), Is.EqualTo(71f).Within(0.01f));

            // Reverse wrap: from 2 back to 65 (-9m across 0->72 wrap, NOT +63m forwards!).
            Assert.That(Echo.Greenwood.LogPond.WrapLerpAlong(2f, 65f, 0.5f, loop), Is.EqualTo(69.5f).Within(0.01f));
        }
    }
}
