using System.Linq;
using Echo.Session;
using Echo.Story;
using NUnit.Framework;
using UnityEditor;

namespace Echo.Tests.EditMode
{
    /// <summary>The pages before Awakening tell one thing after the other: the king grows old and his light with him, he gives the valley up while it is only a little ill and draws the ring in, only then it is lost, the murder, everybody points at them,
    /// the masks, the flight, their death, the crown that held the echoes back broken on his head, years of echo, the world remembers, they wake.</summary>
    public class OpeningStoryTests
    {
        [Test]
        public void TheOpening_TellsItsStoryInOrder_AndEveryPictureIsThere()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryPageConfig>("Assets/Echo/Config/Story/Awakening.asset");
            Assert.That(story, Is.Not.Null);
            string[] panels = story.Pages.SelectMany(page => page.Panels).Select(panel => panel.Name).ToArray();
            string[] order = 
            {
                "young", "reign1", "reign2", "reign3", "reign4", "before", "worse", "cross", "given", "draws", "leaves", "gone", "blow", "stolen", "accused", "look", "masked", "flee", "follows", "stand", "battle", "felled", "dead", "graves",
                "tries", "worn", "cracks", "bursts", "scatter", "loose", "reaches", "age1", "age4", "kept", "remembers", "eyes1", "eyes2", "wakes",
            };
            Assert.That(panels.Where(order.Contains), Is.EqualTo(order), "Built from page.json by StoryPageBuilder.");
            Assert.That(panels.Last(), Is.EqualTo("wakes"));
            EveryPictureIsThere(story);
        }

        [Test]
        public void TheKingsLife_IsTheSamePictureFourTimes_AndTheWholeOpeningIsNoLongerThanTwoMinutes()
        {
            StoryPageConfig story = Story("Awakening");
            float[] sizes = { Size(story, "reign1"), Size(story, "reign2"), Size(story, "reign3"), Size(story, "reign4") };
            Assert.That(sizes, Is.All.EqualTo(sizes[0]).Within(0.01f));
            Assert.That(Size(story, "young"), Is.EqualTo(Size(story, "draws")).Within(0.01f), "the ring round everything, and the ring drawn in");
            Assert.That(story.Pages.SelectMany(page => page.Panels).Sum(panel => panel.Seconds), Is.LessThanOrEqualTo(120.5f));
        }

        [Test]
        public void TheValley_IsLostOnlyAfterTheKingHasGivenItUp()
        {
            string[] panels = Story("Awakening").Pages.SelectMany(page => page.Panels).Select(panel => panel.Name).ToArray();
            int ill = System.Array.IndexOf(panels, "worse");
            Assert.That(panels.Skip(ill).Take(6), Is.EqualTo(new[] { "worse", "cross", "given", "draws", "leaves", "gone" }));
        }

        [Test]
        public void TheCrown_BreaksOnOnePage_AndWhatItHeldBackComesOnTheNext()
        {
            string[][] pages = Story("Awakening").Pages.Select(page => page.Panels.Select(panel => panel.Name).ToArray()).ToArray();
            int breaks = System.Array.FindIndex(pages, page => page.Contains("bursts"));
            Assert.That(pages[breaks], Is.EqualTo(new[] { "tries", "worn", "cracks", "bursts" }));
            Assert.That(pages[breaks + 1], Is.EqualTo(new[] { "scatter", "loose", "reaches" }));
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

        [TestCase("LastWatch", new[] { "remembered", "truly", "refused", "strikes", "made", "well", "splits", "gone", "now" })]
        [TestCase("LastChoice", new[] { "out", "keep", "give" })]
        [TestCase("EndHoldOn", new[] { "crowned", "back", "again1", "again2", "again3", "bound" })]
        [TestCase("EndLetGo", new[] { "laid", "dark", "goes", "rest", "year1", "year2", "year3", "morning" })]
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

        [Test]
        public void NobodysCloak_HasTheVioletOfTheDouble()
        {
            var violet = new UnityEngine.Vector3(0.62f, 0.4f, 1f);
            for (int i = 0; i < CloakColours.Count; i++)
            {
                UnityEngine.Color worn = CloakColours.At(i);
                float apart = UnityEngine.Vector3.Distance(new UnityEngine.Vector3(worn.r, worn.g, worn.b), violet);
                Assert.That(apart, Is.GreaterThan(0.25f), CloakColours.NameOf(i));
            }
        }

        [TestCase(0, true, true, true)]
        [TestCase(1, true, false, true)]
        [TestCase(2, false, true, true)]
        [TestCase(3, false, false, true)]
        [TestCase(4, true, false, false)]
        [TestCase(5, false, true, false)]
        public void ALayer_IsThere_ForThoseWhoAreLeft(int only, bool firstAlone, bool secondAlone, bool both)
        {
            var layer = new StoryPageConfig.Layer { Only = only };
            Assert.That(layer.IsFor(true, false), Is.EqualTo(firstAlone), "the first alone");
            Assert.That(layer.IsFor(false, true), Is.EqualTo(secondAlone), "the second alone");
            Assert.That(layer.IsFor(true, true), Is.EqualTo(both), "both");
        }

        [TestCase("EndHoldOn", "crowned")]
        [TestCase("EndHoldOn", "back")]
        [TestCase("EndHoldOn", "bound")]
        [TestCase("EndLetGo", "laid")]
        public void TheEndings_ShowOnlyWhoIsLeft_InTheirOwnColour(string page, string name)
        {
            StoryPageConfig.Layer[] layers = Story(page).Pages.SelectMany(one => one.Panels).First(panel => panel.Name == name).Layers;
            int[] first = layers.Where(layer => layer.IsFor(true, false)).Select(layer => layer.Dye).ToArray();
            int[] second = layers.Where(layer => layer.IsFor(false, true)).Select(layer => layer.Dye).ToArray();
            int[] both = layers.Where(layer => layer.IsFor(true, true)).Select(layer => layer.Dye).ToArray();
            Assert.That(first, Has.Some.EqualTo(1).And.None.EqualTo(2), "the first alone");
            Assert.That(second, Has.Some.EqualTo(2).And.None.EqualTo(1), "the second alone");
            Assert.That(both, Has.Some.EqualTo(1).And.Some.EqualTo(2), "both");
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
