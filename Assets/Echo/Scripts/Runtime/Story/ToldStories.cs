using System.Collections.Generic;
using Echo.Capital;
using Echo.Menus;
using Echo.Progression;

namespace Echo.Story
{
    /// <summary>
    /// Which story pages the party of a journey has seen and may look at again (N278): those before every stage the journey has
    /// come to, and those of its end once it has ended. A page is called as in <c>Resources/Story</c>; a stage's is its scene.
    /// </summary>
    public static class ToldStories
    {
        public const string LastWatch = "LastWatch";
        public const string LastChoice = "LastChoice";

        /// <summary>In the order they are told.</summary>
        /// <param name="playing">The stage that is played now.</param>
        /// <param name="onJourney">Whether that is the journey itself, not a stage played again or only to test it.</param>
        public static IReadOnlyList<string> Of(JourneySaveData save, string playing, bool onJourney)
        {
            var pages = new List<string>();
            foreach (string scene in JourneySaveData.CampaignStages)
            {
                if (StoryPageLink.IsTold(scene) && (save.StagesMet.Contains(scene) || scene == playing && (onJourney || save.IsBlank)))
                {
                    pages.Add(scene);
                }
            }

            if (save.Finished)
            {
                pages.Add(LastWatch);
                pages.Add(LastChoice);
                // Saves from before version 4 don't know which end it was, but there were only two then.
                bool known = Endings.Of(save.Ending).Page != null;
                foreach (Ending ending in Endings.All)
                {
                    if (known ? save.Ending == ending.Page : ending.Page != Endings.Stone)
                    {
                        pages.AddRange(PagesOf(ending));
                    }
                }
            }

            return pages;
        }

        /// <summary>An ending is told in one or two pages; one that isn't drawn yet is left out.</summary>
        static IEnumerable<string> PagesOf(Ending ending)
        {
            if (StoryPageLink.IsTold(ending.Page))
            {
                yield return ending.Page;
            }

            if (ending.Then != null && StoryPageLink.IsTold(ending.Then))
            {
                yield return ending.Then;
            }
        }

        public static string TitleOf(string page)
        {
            if (page == LastWatch)
            {
                return "The Lantern Man";
            }

            if (page == LastChoice)
            {
                return "The Last Choice";
            }

            foreach (Ending ending in Endings.All)
            {
                if (page == ending.Page || ending.Then != null && page == ending.Then)
                {
                    return page == ending.Page ? ending.Title : ending.ThenTitle;
                }
            }

            return LevelsPanel.TitleOf(page);
        }

        /// <summary>Who is in the pictures of a page, as <see cref="WhoIsLeft.Only"/>: 0 everybody. Only an ending may be without some of them.</summary>
        public static int AloneIn(string page, JourneySaveData save) =>
            page == save.Ending || page == Endings.Of(save.Ending).Then ? save.EndingAlone : 0;

        /// <summary>Every page there can be, for whoever has to look after all of them.</summary>
        public static IEnumerable<string> All()
        {
            foreach (string scene in JourneySaveData.CampaignStages)
            {
                if (StoryPageLink.IsTold(scene))
                {
                    yield return scene;
                }
            }

            yield return LastWatch;
            yield return LastChoice;
            foreach (Ending ending in Endings.All)
            {
                foreach (string page in PagesOf(ending))
                {
                    yield return page;
                }
            }
        }
    }
}
