using System.Linq;
using Echo.Capital;
using Echo.Story;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>What comes after the last choice, and in which order.</summary>
    public class EndingsTests
    {
        [Test]
        public void TheThrone_HasTheNumbersFirst_ThenTheCredits_ThenTheEyes()
        {
            Ending ending = Endings.Of(CapitalChoice.PageOf(Side.HoldOn));
            Assert.That(ending.Page, Is.EqualTo(Endings.HoldOn));
            Assert.That(ending.Order, Is.EqualTo(new[] { EndPart.Pages, EndPart.Comparison, EndPart.Journey, EndPart.Credits, EndPart.Eyes }));
            Assert.That(ending.EndsInBlack, Is.False);
            Assert.That(ending.Then, Is.Null);
            Assert.That(ending.Grows, Is.EqualTo(Growth.None));
        }

        [TestCase(Endings.LetGo, Endings.Forest, Growth.Plants)]
        [TestCase(Endings.Stone, Endings.Town, Growth.Houses)]
        public void TheDarkOnes_HaveTheCreditsAtOnce_AndTheNumbersOnlyOnceItIsGreen(string page, string then, Growth grows)
        {
            Ending ending = Endings.Of(page);
            Assert.That(ending.Order, Is.EqualTo(new[] { EndPart.Pages, EndPart.Credits, EndPart.Comparison, EndPart.Journey }));
            Assert.That(ending.EndsInBlack, Is.True);
            Assert.That(ending.Then, Is.EqualTo(then));
            Assert.That(ending.Grows, Is.EqualTo(grows));
        }

        [TestCase(null)]
        [TestCase("SomethingElse")]
        public void WithoutAnEnding_ItIsAsItWas(string page)
        {
            Assert.That(Endings.Of(page).Page, Is.Null);
            Assert.That(Endings.Of(page).Order, Is.EqualTo(new[] { EndPart.Pages, EndPart.Comparison, EndPart.Journey, EndPart.Credits }));
        }

        [Test]
        public void EveryEnding_TellsItsPagesFirst_AndLeavesNothingOut()
        {
            Assert.That(Endings.All.Select(ending => ending.Page), Is.Unique);
            foreach (Ending ending in Endings.All)
            {
                Assert.That(ending.Order[0], Is.EqualTo(EndPart.Pages), ending.Page);
                Assert.That(ending.Order, Is.Unique);
                Assert.That(ending.Order, Is.SupersetOf(new[] { EndPart.Credits, EndPart.Comparison, EndPart.Journey }));
                Assert.That(ending.Then != null, Is.EqualTo(ending.Grows != Growth.None), "What is told in the middle of the names is what grows at them.");
            }
        }
    }
}
