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
        [TestCase("MusterGround", "won")]
        [TestCase("BuriedPass", "won")]
        [TestCase("Ashforge", "memory")]
        [TestCase("LastSpan", "memory")]
        [TestCase("Fenlight", "won")]
        [TestCase("FenFerry", "memory")]
        [TestCase("LostValley", "won")]
        [TestCase("OldCapital", "memory")]
        public void EveryWay_ShowsWhatWas_ThenTheMap_TheLand_AndWhoWaits(string stage, string past)
        {
            StoryPageConfig story = Story(stage);
            string[] order = { past, "map", "land", "waits" };
            Assert.That(Names(story).Where(order.Contains), Is.EqualTo(order));
            EveryPictureIsThere(story);
        }

        [TestCase("LastWatch", new[] { "remembered", "truly", "refused", "strikes", "made", "well", "splits", "gone", "now" })]
        [TestCase("LastChoice", new[] { "keep", "give" })]
        [TestCase("EndHoldOn", new[] { "king", "returns", "chip", "boy", "man", "old", "empty", "asks", "again", "lives", "faster", "bursts", "night", "stone", "eyes" })]
        [TestCase("EndLetGo", new[] { "laid", "stirs", "rises", "fields", "city", "land", "black" })]
        [TestCase("EndForest", new[] { "shoot", "seed", "grown", "land", "rest" })]
        [TestCase("EndStone", new[] { "summer", "autumn", "winter", "spring", "web", "agree", "cant", "closes", "black" })]
        [TestCase("EndTown", new[] { "land", "still", "tent", "huts", "square", "nest" })]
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

        /// <summary>However many are left of however many, and whichever: those stand there, each in their own colour, and nobody else.</summary>
        [TestCase("EndHoldOn", "king", 1)]
        [TestCase("EndHoldOn", "returns", 1)]
        [TestCase("EndHoldOn", "eyes", 1)]
        [TestCase("EndLetGo", "laid", 4)]
        [TestCase("EndLetGo", "rises", 4)]
        [TestCase("EndForest", "rest", 4)]
        [TestCase("EndStone", "summer", 4)]
        [TestCase("EndStone", "web", 2)]
        [TestCase("EndStone", "agree", 2)]
        [TestCase("EndStone", "cant", 4)]
        [TestCase("EndTown", "huts", 4)]
        [TestCase("EndTown", "square", 4)]
        public void TheEndings_ShowOnlyWhoIsLeft_InTheirOwnColour(string page, string name, int room)
        {
            StoryPageConfig.Panel panel = Story(page).Pages.SelectMany(one => one.Panels).First(one => one.Name == name);
            for (int left = 1; left < 16; left++)
            {
                int[] stay = Enumerable.Range(0, 4).Where(seat => (left >> seat & 1) != 0).ToArray();
                int[] cast = StoryCast.For(panel, left, 4);
                int there = Enumerable.Range(0, cast.Length).Where(figure => cast[figure] >= 0).Sum(figure => 1 << figure);
                int[] worn = panel.Layers.Where(layer => layer.IsFor(there) && layer.Dye > 0).Select(layer => cast[layer.Dye - 1]).Distinct().OrderBy(seat => seat).ToArray();
                Assert.That(worn, Is.EqualTo(stay.Take(room)), $"{page}/{name}, left: {string.Join(", ", stay)}");
            }
        }

        [Test]
        public void OnlyTheDyingKing_WaitsForAPress()
        {
            foreach (string page in new[] { "LastWatch", "LastChoice", "EndHoldOn", "EndLetGo", "EndForest", "EndStone", "EndTown" })
            {
                Assert.That(Story(page).Pages.SelectMany(one => one.Panels).Where(panel => panel.Asks).Select(panel => panel.Name), Is.EqualTo(page == "EndHoldOn" ? new[] { "asks" } : new string[0]), page);
            }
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
