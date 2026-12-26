using System.Linq;
using Echo.Story;
using NUnit.Framework;
using UnityEditor;

namespace Echo.Tests.EditMode
{
    /// <summary>The pages before Awakening tell one thing after the other: king, crown broken, years of echo, the world remembers, they wake.</summary>
    public class OpeningStoryTests
    {
        [Test]
        public void TheOpening_TellsItsStoryInOrder_AndEveryPictureIsThere()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryPageConfig>("Assets/Echo/Config/Story/Awakening.asset");
            Assert.That(story, Is.Not.Null);
            string[] panels = story.Pages.SelectMany(page => page.Panels).Select(panel => panel.Name).ToArray();
            string[] order = { "king", "blow", "bursts", "loose", "reaches", "age1", "age4", "kept", "remembers", "eyes1", "eyes2", "wakes" };
            Assert.That(panels.Where(order.Contains), Is.EqualTo(order), "Built from page.json by StoryPageBuilder.");
            Assert.That(panels.Last(), Is.EqualTo("wakes"));
            EveryPictureIsThere(story);
        }

        [TestCase("WarFront", "memory")]
        [TestCase("SaltPans", "memory")]
        [TestCase("Greenwood", "memory")]
        [TestCase("Highmarch", "memory")]
        [TestCase("BuriedPass", "won")]
        [TestCase("Ashforge", "memory")]
        [TestCase("Fenlight", "memory")]
        [TestCase("LostValley", "memory")]
        [TestCase("OldCapital", "memory")]
        public void EveryWay_ShowsWhatWas_ThenTheMap_TheLand_AndWhoWaits(string stage, string past)
        {
            StoryPageConfig story = Story(stage);
            string[] order = { past, "map", "land", "waits" };
            Assert.That(Names(story).Where(order.Contains), Is.EqualTo(order));
            EveryPictureIsThere(story);
        }

        [TestCase("LastWatch", new[] { "remembered", "truly", "why", "now" })]
        [TestCase("LastChoice", new[] { "out", "keep", "give" })]
        [TestCase("EndHoldOn", new[] { "crowned", "back", "again1", "again2", "again3", "bound" })]
        public void TheEnd_TellsItselfInOrder(string page, string[] order)
        {
            StoryPageConfig story = Story(page);
            Assert.That(Names(story), Is.EqualTo(order));
            EveryPictureIsThere(story);
        }

        [Test]
        public void TheLie_AndTheTruth_AreTheSamePicture_AndBothWaysAreEquallyLarge()
        {
            Assert.That(Size(Story("LastWatch"), "remembered"), Is.EqualTo(Size(Story("LastWatch"), "truly")).Within(0.01f));
            Assert.That(Size(Story("LastChoice"), "keep"), Is.EqualTo(Size(Story("LastChoice"), "give")).Within(0.01f));
        }

        [Test]
        public void BothPlayers_WearTheirOwnColours_OnTheWay()
        {
            int[] dyes = Story("WarFront").Pages.SelectMany(page => page.Panels).SelectMany(panel => panel.Layers).Select(layer => layer.Dye).ToArray();
            Assert.That(dyes, Has.Some.EqualTo(1).And.Some.EqualTo(2));
            Assert.That(dyes, Is.All.InRange(0, 2));
        }

        static StoryPageConfig Story(string page)
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryPageConfig>($"Assets/Echo/Config/Story/{page}.asset");
            Assert.That(story, Is.Not.Null, $"{page} is built by StoryPageBuilder.");
            return story;
        }

        static string[] Names(StoryPageConfig story)
        {
            return story.Pages.SelectMany(page => page.Panels).Select(panel => panel.Name).ToArray();
        }

        /// <summary>Share of the page the panel takes up.</summary>
        static float Size(StoryPageConfig story, string name)
        {
            UnityEngine.Vector2[] shape = story.Pages.SelectMany(page => page.Panels).First(panel => panel.Name == name).Shape;
            float twice = 0f;
            for (int i = 0; i < shape.Length; i++)
            {
                UnityEngine.Vector2 next = shape[(i + 1) % shape.Length];
                twice += shape[i].x * next.y - next.x * shape[i].y;
            }

            return UnityEngine.Mathf.Abs(twice) * 0.5f;
        }

        static void EveryPictureIsThere(StoryPageConfig story)
        {
            foreach (StoryPageConfig.Panel panel in story.Pages.SelectMany(page => page.Panels))
            {
                Assert.That(panel.Layers.All(layer => layer.Picture != null), Is.True, $"{story.name}/{panel.Name} lacks a picture.");
            }
        }
    }
}
