using Echo.Menus;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Verifies Wave 8 comic story panel resources, refined editorial StageSummaryPanel layout, and complete
    /// SaltPans -> Highmarch and Fenlight -> Greenwood scene exit links.
    /// </summary>
    public class StoryPanelEditTests
    {
        [Test]
        public void AllEightStoryChapters_HaveValidComicPlatesTitlesAndCaptions()
        {
            Assert.That(StoryPanelOverlay.AllChapters.Count, Is.EqualTo(8));
            foreach (StoryPanelOverlay.ChapterSpec spec in StoryPanelOverlay.AllChapters)
            {
                Assert.That(spec.StageScene, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.ChapterTitle, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.Captions, Is.Not.Null.And.Length.EqualTo(3));
                Texture2D[] plates = StoryPanelOverlay.LoadPlates(spec);
                Assert.That(plates.Length, Is.EqualTo(3), $"{spec.StageScene} should load 3 sequential comic plates.");
                for (int i = 0; i < plates.Length; i++)
                {
                    Assert.That(plates[i], Is.Not.Null);
                    Assert.That(plates[i].width, Is.GreaterThanOrEqualTo(1280), $"{spec.ResourcePrefix}_{i + 1:00} width.");
                    Assert.That(plates[i].height, Is.GreaterThanOrEqualTo(720), $"{spec.ResourcePrefix}_{i + 1:00} height.");
                }
            }
        }

        [Test]
        public void StageSummaryPanel_BuildsUpperLeftEditorialDarkInkAndGoldCard()
        {
            var host = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var snapshot = new StageStatsSnapshot(new[]
                {
                    new PlayerStageStats(0, true, 420, 45, 7, 0, 1, 1, new Color(0.95f, 0.78f, 0.35f)),
                    new PlayerStageStats(1, true, 380, 60, 6, 1, 0, 0, new Color(0.45f, 0.85f, 0.92f)),
                });

                RectTransform card = StageSummaryPanel.Build(host.transform, snapshot);
                Assert.That(card, Is.Not.Null);
                Assert.That(card.anchorMin, Is.EqualTo(new Vector2(0f, 1f)), "Anchored cleanly to upper-left so road below is clear.");
                Assert.That(card.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(card.Find("Gold Border Top"), Is.Not.Null);
                Assert.That(card.Find("Gold Border Bottom"), Is.Not.Null);
                Assert.That(card.Find("Crest Top Left"), Is.Not.Null);
                Assert.That(card.Find("Crest Top Right"), Is.Not.Null);
                Assert.That(card.Find("Header Rule"), Is.Not.Null);

                Image bg = card.GetComponent<Image>();
                Assert.That(bg.raycastTarget, Is.False, "Summary card must never block clicks.");
                Assert.That(bg.color.r, Is.LessThan(0.1f), "Editorial dark-ink backdrop.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SaltPansAndFenlightScenes_LinkStageExitsToHighmarchAndGreenwood()
        {
            Scene saltPans = EditorSceneManager.OpenScene("Assets/Echo/Scenes/SaltPans.unity", OpenSceneMode.Single);
            Assert.That(saltPans.IsValid(), Is.True);
            StageExit spExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(spExit, Is.Not.Null, "SaltPans must have a StageExit.");
            Assert.That(spExit.NextScene, Is.EqualTo(SceneNames.Highmarch), "SaltPans exit must link to Highmarch.");

            Scene fenlight = EditorSceneManager.OpenScene("Assets/Echo/Scenes/Fenlight.unity", OpenSceneMode.Single);
            Assert.That(fenlight.IsValid(), Is.True);
            StageExit flExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(flExit, Is.Not.Null, "Fenlight must have a StageExit.");
            Assert.That(flExit.NextScene, Is.EqualTo(SceneNames.Greenwood), "Fenlight exit must link to Greenwood.");
        }
    }
}
