using Echo.Progression;

namespace Echo.Menus
{
    /// <summary>What is lost, in plain words, when a stage or a journey is left. As the save has it, nothing nicer.</summary>
    public static class LostWords
    {
        public const string Restart = "This stage begins again from its start. Your level, your upgrades and what you found stay.";

        /// <summary>A whole journey is deleted.</summary>
        public static string Journey(JourneySaveData save) =>
            $"{LevelsPanel.TitleOf(save.CurrentStageScene)}, level {save.SharedLevel}: this journey is deleted for good, with its stars and all you found on it. The other journeys and your settings stay.";

        public static string NewJourney(JourneySaveData save) =>
            $"Your journey is lost: {LevelsPanel.TitleOf(save.CurrentStageScene)}, level {save.SharedLevel}. Your stars and what you found stay.";

        /// <param name="onJourney">Whether what is played now is the saved journey.</param>
        public static string Quit(string scene, bool onJourney, JourneySaveData save)
        {
            if (JourneySaveData.StageIndexFor(scene) < 0)
            {
                return "Nothing is lost here.";
            }

            if (!onJourney)
            {
                return "Your journey stays as it was. What you found here stays yours.";
            }

            return save.HasActiveRun
                ? "You go on later from the last checkpoint. What you gained since then is lost."
                : "Nothing is saved yet: the journey will begin again from its first morning. What you found stays.";
        }
    }
}
