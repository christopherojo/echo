using System;
using System.Collections.Generic;
using Echo.Menus;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A stage's things to find: what they are called and where they lie.</summary>
    public readonly struct StageCollectibleInfo
    {
        public StageCollectibleInfo(string stageScene, string stageTitle, string collectibleName, params FindSpot[] spots)
        {
            StageScene = stageScene ?? string.Empty;
            StageTitle = stageTitle ?? string.Empty;
            CollectibleName = string.IsNullOrEmpty(collectibleName) ? StageCollectiblesCatalog.DefaultCollectibleName : collectibleName;
            Spots = spots ?? Array.Empty<FindSpot>();
        }

        public string StageScene { get; }
        public string StageTitle { get; }
        public string CollectibleName { get; }
        public IReadOnlyList<FindSpot> Spots { get; }
        public int ExpectedCount => Spots.Count;
        public bool HasCollectibles => ExpectedCount > 0;
    }

    /// <summary>
    /// What there is to find in every stage, each in its own theme (docs/design/things-to-find.md). The order counts: the
    /// number of a spot is what the save remembers. <see cref="LostParcels"/> puts them out when a stage loads.
    /// </summary>
    public static class StageCollectiblesCatalog
    {
        public const string DefaultCollectibleName = "Things to find";

        static readonly StageCollectibleInfo[] CampaignEntries =
        {
            new StageCollectibleInfo(SceneNames.Awakening, "Awakening", "Whirligigs",
                new FindSpot(5.2f, 0f, -2.5f),                          // the garden's edge, in sight: this is what they look like
                new FindSpot(18f, 1.7f, 73f, FindKind.Boxed),            // the belvedere over the valley, a few steps off the road
                new FindSpot(4.3f, 0f, 141.6f),                         // inside the open cottage
                new FindSpot(-12.6f, -3.9f, 113.6f),                    // down the stairs, where the path ends beside the brook
                new FindSpot(19.2f, 0f, 165f)),                         // the orchard's far corner
            new StageCollectibleInfo(SceneNames.WarFront, "War Front & Saltcoast", "Toy boats",
                new FindSpot(17.5f, 0f, 232f),
                new FindSpot(6.5f, 0f, 240f, FindKind.Boxed),
                new FindSpot(14.2f, 0f, 318.6f, FindKind.Given),        // the porter in the market
                new FindSpot(4.8f, 0f, 326.6f),                         // behind the salt stall
                new FindSpot(64.6f, 0.75f, 386f),                       // the islet's far end, out by the sea
                new FindSpot(18f, 4.4f, 400.5f),                        // the back of the hill, where the road turns away
                new FindSpot(11f, 2.9f, 191.4f)),                       // the old camp on the walk before the front, beside its rack of spears
            new StageCollectibleInfo(SceneNames.SaltPans, "The Salt Pans", "Glass floats",
                new FindSpot(-29.6f, 1.24f, 20.6f),
                new FindSpot(-37f, 1.39f, 27f),
                new FindSpot(-40.6f, 1.35f, 56.4f),
                new FindSpot(29.7f, 5.03f, 51.6f),
                new FindSpot(21.8f, 5.02f, 75.3f),
                new FindSpot(-39.6f, 1.24f, 68f),
                new FindSpot(17.6f, 1.25f, 28f)),
            new StageCollectibleInfo(SceneNames.Greenwood, "Greenwood", "Wooden owls",
                new FindSpot(-10.5f, 6.96f, -10.5f),
                new FindSpot(18f, 2.5f, 32f),
                new FindSpot(-11.5f, 3.3f, 37f),                        // behind the lodge
                new FindSpot(-21.5f, 7f, 113f, FindKind.Boxed),
                new FindSpot(12.4f, 13.5f, 136f),                       // up in the treetops
                new FindSpot(57f, 15.9f, 196f)),
            new StageCollectibleInfo(SceneNames.Highmarch, "Highmarch's Road", "Lost parcels",
                new FindSpot(18.8f, -6.59f, -24f),
                new FindSpot(51.8f, 12.5f, 61.4f),
                new FindSpot(-5.4f, 14.5f, 61.2f),
                new FindSpot(-12.4f, 12.4f, 80.4f),
                new FindSpot(0.9f, 15.06f, 101.4f),
                new FindSpot(22.8f, 25.5f, 128f)),
            new StageCollectibleInfo(SceneNames.MusterGround, "The Muster Ground", null),     // only a fight: nothing to look for
            new StageCollectibleInfo(SceneNames.BuriedPass, "The Buried Pass", "Flock bells",
                new FindSpot(-5.6f, 0.1f, 6f),                          // behind them as they come in
                new FindSpot(27.5f, -1.6f, 35.5f),
                new FindSpot(15.5f, 1.46f, 47f, FindKind.Boxed),
                new FindSpot(5f, 4f, 57.8f),                            // behind the rock in the bend
                new FindSpot(31f, 11.4f, 98f)),
            new StageCollectibleInfo(SceneNames.TangledMile, "The Tangled Mile", "Courier seals",
                new FindSpot(-11.4f, -0.3f, 13.8f),                     // the ledge beside the gap: a second push
                new FindSpot(1.1f, 4f, 19.9f),                          // behind the snatchers, for whoever turns round
                new FindSpot(42.9f, 10.3f, 40.1f),                      // on the court's wall, over the crates
                new FindSpot(-82.3f, 12.8f, 47.5f),                     // behind the tower's wall on the long way
                new FindSpot(-74.3f, 14.2f, 60.4f)),                    // the lost stone beside the long way
            new StageCollectibleInfo(SceneNames.Ashforge, "Ashforge", "Bronze salamanders",
                new FindSpot(-16.2f, -3.2f, 13f),
                new FindSpot(-17.5f, 3f, 47f, FindKind.Boxed),
                new FindSpot(18f, 7.4f, 87f),
                new FindSpot(-5f, 7.6f, 103f),
                new FindSpot(55f, 1.4f, 29.8f, FindKind.Sealed)),       // the bottom main's secret
            new StageCollectibleInfo(SceneNames.LastSpan, "The Last Span", "Little pulleys",
                new FindSpot(-17.4f, 14.2f, -109f),                     // on the first bend, in sight: this is what they look like
                new FindSpot(32.6f, 15.6f, -71.6f, FindKind.Boxed),     // the lookout's far edge
                new FindSpot(16.8f, 3.6f, -18.8f),                      // down the side way, at the cut bridge
                new FindSpot(-22.2f, 9f, 3.2f),                         // beside the old wheel
                new FindSpot(-2.6f, 9.4f, 88.6f)),                      // behind the last shelf, before the bridgehead
            new StageCollectibleInfo(SceneNames.Fenlight, "Fenlight", "Firefly jars",
                new FindSpot(-9.2f, 1f, 39.5f),                         // the end of the broken jetty
                new FindSpot(-22.5f, 1f, 13f),
                new FindSpot(-42.3f, 1f, 48.3f),                        // behind the nets of the net yard: dry at any water
                new FindSpot(20.5f, 1.05f, 92f, FindKind.Boxed),
                new FindSpot(37f, 1f, 96.5f)),
            new StageCollectibleInfo(SceneNames.FenFerry, "The Fen Ferry", null),             // only a fight: nothing to look for
            new StageCollectibleInfo(SceneNames.LostValley, "The Lost Valley", "Paper kites",
                new FindSpot(-5.8f, 16.6f, -7.3f, FindKind.Given),      // the kite maker beside the pear road
                new FindSpot(8.6f, 12f, 31f),
                new FindSpot(-55f, 5f, 72.5f, FindKind.Boxed),
                new FindSpot(58f, 14f, 61.5f),
                new FindSpot(17f, 0f, 111f)),
            new StageCollectibleInfo(SceneNames.OldCapital, "The Old Capital", "King's knights",
                new FindSpot(-26f, 12.96f, 55f),
                new FindSpot(-59f, 13f, 25f),
                new FindSpot(-5f, 7f, 90.5f, FindKind.Boxed),
                new FindSpot(51f, 6.5f, 93.6f),                         // the far side of the ring
                new FindSpot(-25.5f, 0f, 148f)),
        };

        static readonly StageCollectibleInfo[] PracticeEntries =
        {
            new StageCollectibleInfo(SceneNames.CombatArena, "Combat Arena", null),
            new StageCollectibleInfo(SceneNames.TrainingGround, "Training Ground", null),
            new StageCollectibleInfo(SceneNames.Arena, "Combat Arena", null),
            new StageCollectibleInfo(SceneNames.Training, "Training Ground", null),
            new StageCollectibleInfo(SceneNames.TideLock, "Twin Bells", null),
        };

        /// <summary>All stages of the journey. Not every one has something to find (<see cref="StageCollectibleInfo.HasCollectibles"/>).</summary>
        public static IReadOnlyList<StageCollectibleInfo> CampaignStages => CampaignEntries;

        /// <summary>Looks up collectible metadata for <paramref name="sceneName"/>.</summary>
        public static StageCollectibleInfo ForStage(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return new StageCollectibleInfo(string.Empty, string.Empty, DefaultCollectibleName);
            }

            for (int i = 0; i < CampaignEntries.Length; i++)
            {
                if (string.Equals(CampaignEntries[i].StageScene, sceneName, StringComparison.Ordinal))
                {
                    return CampaignEntries[i];
                }
            }

            for (int i = 0; i < PracticeEntries.Length; i++)
            {
                if (string.Equals(PracticeEntries[i].StageScene, sceneName, StringComparison.Ordinal))
                {
                    return PracticeEntries[i];
                }
            }

            return new StageCollectibleInfo(sceneName, sceneName, DefaultCollectibleName);
        }

        /// <summary>True when <paramref name="sceneName"/> is a stage of the journey.</summary>
        public static bool IsCampaignStage(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            for (int i = 0; i < CampaignEntries.Length; i++)
            {
                if (string.Equals(CampaignEntries[i].StageScene, sceneName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Resolves the authoritative collectible total for a stage: when a live scene count is provided
        /// (<paramref name="liveRegisteredCount"/> >= 0), trusts the live scene count directly (so stages with 0
        /// spawned collectibles display <c>None</c> instead of fabricating missing secrets); otherwise falls back
        /// to the catalog's expected count.
        /// </summary>
        public static int ResolveTotal(string sceneName, int liveRegisteredCount = -1)
        {
            if (liveRegisteredCount >= 0)
            {
                return liveRegisteredCount;
            }

            return ForStage(sceneName).ExpectedCount;
        }

        /// <summary>
        /// Formats <paramref name="found"/> out of <paramref name="total"/> cleanly: returns <c>"None"</c> when
        /// the stage has 0 collectibles and none were found so the UI never implies missing secrets.
        /// </summary>
        public static string FormatProgress(int found, int total)
        {
            int clampedFound = Mathf.Max(0, found);
            int clampedTotal = Mathf.Max(0, total);
            if (clampedTotal == 0 && clampedFound == 0)
            {
                return "None";
            }

            return $"{clampedFound} / {Mathf.Max(clampedFound, clampedTotal)}";
        }
    }
}
