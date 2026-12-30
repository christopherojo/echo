using System.Linq;
using Echo.Progression;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>The bosses' small round pictures, by the bosses' titles. They were made for the stages, one for each.</summary>
    public static class EndlessSigns
    {
        /// <summary>Where two or more fight in one stage: whose picture that stage has.</summary>
        static readonly string[] Pictured = { "Guard-lord", "Lantern Keeper" };

        /// <summary>Null for a boss that has none of its own.</summary>
        public static Sprite Of(string title)
        {
            BossStart own = BossStart.All.FirstOrDefault(start => start.Title == title);
            BossSigns signs = BossSigns.Load();
            if (own == null || signs == null || !Pictured.Contains(title) && BossStart.All.Count(start => start.Scene == own.Scene) > 1)
            {
                return null;
            }

            return signs.Of(own.Scene);
        }

        /// <summary>The picture in its golden ring; for a boss without one the sign for a last blow.</summary>
        public static void Draw(Transform at, string title, float size)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Sprite picture = Of(title);
            InkUi.Picture("Blot", at, glyphs.Blot, Color.Lerp(InkUi.Night, InkUi.Cream, 0.22f), 0f, 0f, size, size);
            if (picture == null)
            {
                InkUi.Picture("Picture", at, ThingsToFindConfig.Load().LastBlow, InkUi.Gold, 0f, 0f, size * 0.7f, size * 0.7f);
                return;
            }

            InkUi.Picture("Picture", at, picture, Color.white, 0f, 0f, size * 0.92f, size * 0.92f);
            InkUi.Picture("Ring", at, glyphs.Ring, InkUi.Gold, 0f, 0f, size, size);
        }
    }
}
