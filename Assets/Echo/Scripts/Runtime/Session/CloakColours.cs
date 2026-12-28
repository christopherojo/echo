using System;
using Echo.Menus;
using UnityEngine;

namespace Echo.Session
{
    /// <summary>
    /// The colours a player can wear. Which one each of them does is in the settings; whatever shows a player's colour, their
    /// cloak, their echo or their part of the screen, gets it here through <see cref="PartyConfig.ColorFor"/>.
    /// Violet is not among them: it belongs to the double, the tangle and what is remembered. New ones go to the end: settings keep the number.
    /// </summary>
    public static class CloakColours
    {
        static readonly Color[] All =
        {
            new Color(0.95f, 0.55f, 0.2f),
            new Color(0.2f, 0.7f, 0.85f),
            new Color(0.8f, 0.88f, 0.25f),
            new Color(0.95f, 0.45f, 0.66f),
            new Color(0.45f, 0.8f, 0.36f),
            new Color(0.84f, 0.89f, 1f),
            new Color(0.3f, 0.46f, 1f),
            new Color(0.8f, 0.14f, 0.3f),
            new Color(0.4f, 0.96f, 0.74f),
            new Color(0.98f, 0.84f, 0.62f),
            new Color(0.6f, 0.36f, 0.22f),
            new Color(0.1f, 0.5f, 0.42f),
        };

        static readonly string[] Names = { "Amber", "Teal", "Citron", "Rose", "Leaf", "Moon", "Cobalt", "Garnet", "Mint", "Sand", "Copper", "Pine" };

        /// <summary>Somebody chose another one.</summary>
        public static event Action Changed;

        public static int Count => All.Length;

        public static Color At(int index) => All[Wrap(index)];

        public static string NameOf(int index) => Names[Wrap(index)];

        /// <summary>What this player wears.</summary>
        public static Color For(int player) => At(SettingsService.Current.CloakOf(player));

        /// <summary>The next one in that direction which none of the others wears.</summary>
        public static int Step(int current, int direction, params int[] taken)
        {
            int way = direction < 0 ? -1 : 1;
            int next = Wrap(current + way);
            for (int i = 0; i < All.Length && Array.Exists(taken, one => Wrap(one) == next); i++)
            {
                next = Wrap(next + way);
            }

            return next;
        }

        internal static void Tell() => Changed?.Invoke();

        static int Wrap(int index) => ((index % All.Length) + All.Length) % All.Length;
    }
}
