using System;
using System.Collections.Generic;
using Echo.Menus;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Metadata describing the optional collectibles / Easter eggs present in a single stage so
    /// <see cref="Echo.UI.StageSummaryPanel"/> always displays the accurate collectible label and
    /// <c>found / total</c> ratio (and never falsely implies missing collectibles when a stage has none).
    /// </summary>
    public readonly struct StageCollectibleInfo
    {
        public StageCollectibleInfo(string stageScene, string stageTitle, string collectibleName, int expectedCount)
        {
            StageScene = stageScene ?? string.Empty;
            StageTitle = stageTitle ?? string.Empty;
            CollectibleName = string.IsNullOrEmpty(collectibleName) ? "Golden hares" : collectibleName;
            ExpectedCount = Mathf.Max(0, expectedCount);
        }

        public string StageScene { get; }
        public string StageTitle { get; }
        public string CollectibleName { get; }
        public int ExpectedCount { get; }
        public bool HasCollectibles => ExpectedCount > 0;
    }

    /// <summary>
    /// Authoritative catalog mapping every campaign stage (01 Awakening through 10 Old Capital) and practice
    /// scene to its collectible name and expected total count.
    /// </summary>
    public static class StageCollectiblesCatalog
    {
        public const string DefaultCollectibleName = "Golden hares";

        static readonly StageCollectibleInfo[] CampaignEntries =
        {
            new StageCollectibleInfo(SceneNames.Awakening, "Awakening", "Golden hares", 3),
            new StageCollectibleInfo(SceneNames.WarFront, "War Front & Saltcoast", "Harbor hares", 1),
            new StageCollectibleInfo(SceneNames.SaltPans, "The Salt Pans", "Tide hares", 1),
            new StageCollectibleInfo(SceneNames.Highmarch, "Highmarch's Road", "Ridge hares", 1),
            new StageCollectibleInfo(SceneNames.BuriedPass, "The Buried Pass", "Pass hares", 1),
            new StageCollectibleInfo(SceneNames.Ashforge, "Ashforge", "Kiln relics", 1),
            new StageCollectibleInfo(SceneNames.Fenlight, "Fenlight", "Marsh hares", 1),
            new StageCollectibleInfo(SceneNames.Greenwood, "Greenwood", "Grove hares", 1),
            new StageCollectibleInfo(SceneNames.LostValley, "The Lost Valley", "Valley hares", 1),
            new StageCollectibleInfo(SceneNames.OldCapital, "The Old Capital", "Crown relics", 1),
        };

        static readonly StageCollectibleInfo[] PracticeEntries =
        {
            new StageCollectibleInfo(SceneNames.Arena, "Combat Arena", "Stage relics", 0),
            new StageCollectibleInfo(SceneNames.Training, "Training Ground", "Stage relics", 0),
            new StageCollectibleInfo(SceneNames.TideLock, "Twin Bells", "Stage relics", 0),
        };

        /// <summary>All 10 campaign stages in campaign journey order.</summary>
        public static IReadOnlyList<StageCollectibleInfo> CampaignStages => CampaignEntries;

        /// <summary>Looks up collectible metadata for <paramref name="sceneName"/>.</summary>
        public static StageCollectibleInfo ForStage(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return new StageCollectibleInfo(string.Empty, string.Empty, DefaultCollectibleName, 0);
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

            return new StageCollectibleInfo(sceneName, sceneName, DefaultCollectibleName, 0);
        }

        /// <summary>True when <paramref name="sceneName"/> is one of the 10 campaign stages.</summary>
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
