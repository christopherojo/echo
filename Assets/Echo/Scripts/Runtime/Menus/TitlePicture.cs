using System;
using Echo.Progression;
using UnityEngine;

namespace Echo.Menus
{
    /// <summary>
    /// What is painted behind the title. Once a party has stood in the hall until they were stone, their town stands there, and they in its middle:
    /// as many as they were.
    /// </summary>
    public static class TitlePicture
    {
        /// <summary>The usual one, in <c>Resources/Menus</c>.</summary>
        public const string Usual = "Title";

        /// <summary>One for each number of statues: <c>TitleStatues1</c> to <c>TitleStatues4</c>.</summary>
        public const string Statues = "TitleStatues";

        /// <summary>The one to show now.</summary>
        public static string Now => For(JourneySave.Statues, picture => Resources.Load<Texture2D>($"Menus/{picture}") != null);

        /// <param name="statues">How many there are; 0: none.</param>
        /// <param name="isThere">Whether a picture has been painted. If not, the nearest number is taken, rather one too few than one too many.</param>
        public static string For(int statues, Func<string, bool> isThere)
        {
            for (int off = 0; statues > 0 && off < Session.PlayerDeviceRoster.MaxPlayers; off++)
            {
                foreach (int number in new[] { statues - off, statues + off })
                {
                    if (number > 0 && isThere(Statues + number))
                    {
                        return Statues + number;
                    }
                }
            }

            return Usual;
        }
    }
}
