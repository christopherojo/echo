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
        static readonly string HoldOn = CapitalChoice.PageOf(Side.HoldOn);
        static readonly string LetGo = CapitalChoice.PageOf(Side.LetGo);

        /// <summary>In the order they are told.</summary>
        /// <param name="playing">The stage that is played now.</param>
        /// <param name="onJourney">Whether that is the journey itself, not a stage played again or only to test it.</param>
        public static IReadOnlyList<string> Of(JourneySaveData save, string playing, bool onJourney)
        {
            var pages = new List<string>();
            foreach (string scene in JourneySaveData.CampaignStages)
            {
                if (save.StagesMet.Contains(scene) || scene == playing && (onJourney || save.IsBlank))
                {
                    pages.Add(scene);
                }
            }

            if (save.Finished)
            {
                pages.Add(LastWatch);
                pages.Add(LastChoice);
                // Saves from before version 4 don't know which end it was.
                if (save.Ending != LetGo)
                {
                    pages.Add(HoldOn);
                }

                if (save.Ending != HoldOn)
                {
                    pages.Add(LetGo);
                }
            }

            return pages;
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

            return page == HoldOn ? "Holding On" : page == LetGo ? "Letting Go" : LevelsPanel.TitleOf(page);
        }

        /// <summary>Who is in the pictures of a page: 0 everybody, 1 or 2 only that player. Only an ending may have just one of them.</summary>
        public static int AloneIn(string page, JourneySaveData save) => page == save.Ending ? save.EndingAlone : 0;

        /// <summary>Every page there can be, for whoever has to look after all of them.</summary>
        public static IEnumerable<string> All()
        {
            foreach (string scene in JourneySaveData.CampaignStages)
            {
                yield return scene;
            }

            foreach (string page in new[] { LastWatch, LastChoice, HoldOn, LetGo })
            {
                yield return page;
            }
        }
    }
}
