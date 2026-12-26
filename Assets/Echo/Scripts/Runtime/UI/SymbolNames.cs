using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// Whether the signs of the pages between and beside the game (the stage's numbers, upgrades) have their names written by
    /// them. On until someone turns it off in the settings; kept from one start of the game to the next.
    /// </summary>
    public static class SymbolNames
    {
        public const string PrefsKey = "Echo.ShowNames";

        public static bool Shown
        {
            get => PlayerPrefs.GetInt(PrefsKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>A name in the pen's letters, on one line that never gets wider than <paramref name="width"/>.</summary>
        public static PenText Write(Transform parent, string words, Color color, float x, float y, float width, int size)
        {
            PenText text = PenText.Create("Sign Name", parent, words, size, TextAnchor.MiddleCenter, color);
            text.StaysOnOneLine = true;
            InkUi.Place(text, x, y, width, size * 1.2f);
            return text;
        }
    }
}
