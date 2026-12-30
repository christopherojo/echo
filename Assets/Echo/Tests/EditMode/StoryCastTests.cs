using System.Linq;
using Echo.Capital;
using Echo.Story;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>Who stands in the pictures for whom, when up to four play and only some may be left.</summary>
    public class StoryCastTests
    {
        const int Nobody = -1;

        static int Sum(params int[] seats) => WhoIsLeft.Of(seats);

        [Test]
        public void WhoIsLeft_IsTheSameAsEver_ForOneOfTwo()
        {
            Assert.That(Sum(0), Is.EqualTo(1));
            Assert.That(Sum(1), Is.EqualTo(2));
            Assert.That(Sum(1, 3), Is.EqualTo(10));
            Assert.That(Enumerable.Range(0, 4).Where(seat => WhoIsLeft.Has(10, seat)), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(Enumerable.Range(0, 4).All(seat => WhoIsLeft.Has(0, seat)), Is.True, "0 is everybody");
        }

        [Test]
        public void APictureOfTwo_ShowsTheTwoOfTheStory_HoweverManyPlay([Range(0, 4)] int players)
        {
            Assert.That(StoryCast.Of(2, 0, players), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void OneOfTwoLeft_IsWhereTheyAlwaysWere()
        {
            Assert.That(StoryCast.Of(2, Sum(0), 2), Is.EqualTo(new[] { 0, Nobody }));
            Assert.That(StoryCast.Of(2, Sum(1), 2), Is.EqualTo(new[] { Nobody, 1 }));
        }

        [Test]
        public void TheThirdAndTheFourth_TakeAPlaceThatIsEmpty_InAPictureOfTwo()
        {
            Assert.That(StoryCast.Of(2, Sum(2), 3), Is.EqualTo(new[] { 2, Nobody }));
            Assert.That(StoryCast.Of(2, Sum(3), 4), Is.EqualTo(new[] { 3, Nobody }));
            Assert.That(StoryCast.Of(2, Sum(2, 3), 4), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(StoryCast.Of(2, Sum(1, 3), 4), Is.EqualTo(new[] { 3, 1 }));
            Assert.That(StoryCast.Of(2, Sum(0, 1, 2), 4), Is.EqualTo(new[] { 0, 1 }), "No place is left for the third");
        }

        [Test]
        public void APictureOfFour_HasAPlaceForEach_AndOnlyForThoseWhoPlay()
        {
            Assert.That(StoryCast.Of(4, 0, 0), Is.EqualTo(new[] { 0, 1, Nobody, Nobody }));
            Assert.That(StoryCast.Of(4, 0, 3), Is.EqualTo(new[] { 0, 1, 2, Nobody }));
            Assert.That(StoryCast.Of(4, Sum(0, 2, 3), 4), Is.EqualTo(new[] { 0, Nobody, 2, 3 }));
        }

        [Test]
        public void AtTheEnd_ThereAreExactlyThoseWhoAreLeft_AndWhoeverPlaysAloneIsAlone()
        {
            Assert.That(Enumerable.Range(1, 4).Select(players => StoryCast.AtTheEnd(0, players)), Is.EqualTo(new[] { 1, 3, 7, 15 }));
            Assert.That(StoryCast.AtTheEnd(Sum(2), 4), Is.EqualTo(Sum(2)), "The king.");
            Assert.That(StoryCast.Count(StoryCast.AtTheEnd(Sum(1, 3), 4)), Is.EqualTo(2));
            Assert.That(StoryCast.Of(4, StoryCast.AtTheEnd(0, 1), 1), Is.EqualTo(new[] { 0, Nobody, Nobody, Nobody }));
        }

        [Test]
        public void OnThePagesOfTheEnd_WhoeverIsLeftIsTheFirstFigure()
        {
            Assert.That(StoryCast.InOrder(4, Sum(1, 3), 4), Is.EqualTo(new[] { 1, 3, Nobody, Nobody }));
            Assert.That(StoryCast.InOrder(2, Sum(1), 2), Is.EqualTo(new[] { 1, Nobody }));
            Assert.That(StoryCast.InOrder(4, 0, 3), Is.EqualTo(new[] { 0, 1, 2, Nobody }), "All who play");
            Assert.That(StoryCast.InOrder(4, 0, 1), Is.EqualTo(new[] { 0, Nobody, Nobody, Nobody }));
            Assert.That(StoryCast.InOrder(4, 0, 0), Is.EqualTo(new[] { 0, 1, Nobody, Nobody }), "Nobody knows how many: the two of the story");
            Assert.That(StoryCast.InOrder(2, Sum(0, 2, 3), 4), Is.EqualTo(new[] { 0, 2 }), "No place for the third");
        }

        [Test]
        public void ALayer_AsksForAnySet()
        {
            var layer = new StoryPageConfig.Layer { Needs = Sum(0, 2), Lacks = Sum(3) };
            Assert.That(layer.IsFor(Sum(0, 2)), Is.True);
            Assert.That(layer.IsFor(Sum(0, 1, 2)), Is.True);
            Assert.That(layer.IsFor(Sum(0, 1)), Is.False);
            Assert.That(layer.IsFor(Sum(0, 2, 3)), Is.False);
            Assert.That(new StoryPageConfig.Layer().IsFor(0), Is.True, "What asks for nobody is always there");
        }

        [Test]
        public void APanel_IsForTwo_UnlessItsLayersSpeakOfMore()
        {
            var two = new StoryPageConfig.Panel { Layers = new[] { new StoryPageConfig.Layer { Only = 4, Dye = 1 } } };
            var three = new StoryPageConfig.Panel { Layers = new[] { new StoryPageConfig.Layer { Needs = Sum(2) } } };
            var four = new StoryPageConfig.Panel { Layers = new[] { new StoryPageConfig.Layer { Dye = 4 } } };
            Assert.That(new[] { two.Figures, three.Figures, four.Figures }, Is.EqualTo(new[] { 2, 3, 4 }));
        }
    }
}
