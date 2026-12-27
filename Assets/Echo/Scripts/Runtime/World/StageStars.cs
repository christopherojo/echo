using System;
using System.Collections.Generic;
using Echo.Progression;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Which stages have a star: everything there was to find in them has been found, on this journey or an earlier one.
    /// Kept in the save as one line for every find. The golden hares of older saves count for the finds of the same number.
    /// </summary>
    public static class StageStars
    {
        const string Find = "Find ";
        const string OldHare = "Golden Hare ";

        /// <param name="number">From 0, in the order of <see cref="StageCollectiblesCatalog"/>.</param>
        public static string IdOf(string scene, int number) => $"{scene}:{Find}{number + 1}";

        public static bool Has(string scene) => Has(scene, JourneySave.Current.CaughtHareIds);

        public static bool Has(string scene, IReadOnlyCollection<string> ids)
        {
            int total = StageCollectiblesCatalog.ForStage(scene).ExpectedCount;
            return total > 0 && EverFound(scene, ids) >= total;
        }

        /// <summary>How many of a stage's things have been found so far, over all journeys.</summary>
        public static int EverFound(string scene, IReadOnlyCollection<string> ids)
        {
            int found = 0;
            var known = new HashSet<string>(ids ?? Array.Empty<string>(), StringComparer.Ordinal);
            for (int i = 0; i < StageCollectiblesCatalog.ForStage(scene).ExpectedCount; i++)
            {
                if (known.Contains(IdOf(scene, i)) || known.Contains($"{scene}:{OldHare}{i + 1}"))
                {
                    found++;
                }
            }

            return found;
        }

        /// <summary>Stages with a star.</summary>
        public static int Count() => Count(JourneySave.Current.CaughtHareIds);

        public static int Count(IReadOnlyCollection<string> ids)
        {
            int stars = 0;
            foreach (StageCollectibleInfo stage in StageCollectiblesCatalog.CampaignStages)
            {
                stars += Has(stage.StageScene, ids) ? 1 : 0;
            }

            return stars;
        }

        /// <summary>Puts a stage's star on something of the menus: full and gold, or only its outline. Nothing for a stage without things to find.</summary>
        /// <param name="x">Its middle, from the left edge of the parent.</param>
        public static Image Show(Transform parent, string scene, float x, float size)
        {
            if (!StageCollectiblesCatalog.ForStage(scene).HasCollectibles)
            {
                return null;
            }

            ThingsToFindConfig config = ThingsToFindConfig.Load();
            bool full = Has(scene);
            Color color = full ? InkUi.Gold : InkUi.Cream;
            color.a = full ? 1f : 0.28f;
            Image star = InkUi.Picture("Star", parent, full ? config.StarFull : config.StarOpen, color, 0f, 0f, size, size);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            star.rectTransform.anchoredPosition = new Vector2(x, 0f);
            return star;
        }
    }
}
