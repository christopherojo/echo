using System;
using System.Collections.Generic;
using Echo.Menus;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// Serializable snapshot of Echo's persistent journey state and cross-run Golden Hare trophy tally.
    /// Plain data using <see cref="JsonUtility"/> so it has no scene or asset dependencies.
    /// </summary>
    [Serializable]
    public sealed class JourneySaveData
    {
        public const int CurrentVersion = 1;

        /// <summary>Campaign stages in journey order, matching <see cref="LevelsPanel.Stages"/>.</summary>
        public static readonly string[] CampaignStages =
        {
            SceneNames.Awakening,
            SceneNames.WarFront,
            SceneNames.SaltPans,
            SceneNames.Greenwood,
            SceneNames.Highmarch,
            SceneNames.BuriedPass,
            SceneNames.Ashforge,
            SceneNames.Fenlight,
            SceneNames.LostValley,
            SceneNames.OldCapital,
        };

        public int Version = CurrentVersion;
        public string CurrentStageScene = SceneNames.Awakening;
        public int FurthestStageIndex;
        public int SharedLevel = 1;
        public int SharedMemory;
        public int GoldenHaresCaughtTotal;
        public List<string> CaughtHareIds = new List<string>();

        /// <summary>True only when the saved run has progressed into a valid campaign stage beyond Awakening.</summary>
        public bool HasActiveRun => StageIndexFor(CurrentStageScene) > 0;

        /// <summary>Index in <see cref="CampaignStages"/>, or -1 if not a campaign stage.</summary>
        public static int StageIndexFor(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return -1;
            }

            for (int i = 0; i < CampaignStages.Length; i++)
            {
                if (string.Equals(CampaignStages[i], sceneName, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        public void Sanitize()
        {
            Version = CurrentVersion;
            if (StageIndexFor(CurrentStageScene) < 0)
            {
                CurrentStageScene = SceneNames.Awakening;
            }

            int currentIndex = StageIndexFor(CurrentStageScene);
            FurthestStageIndex = Math.Max(currentIndex, Math.Min(CampaignStages.Length - 1, Math.Max(0, FurthestStageIndex)));
            SharedLevel = Math.Max(1, SharedLevel);
            SharedMemory = Math.Max(0, SharedMemory);

            if (CaughtHareIds == null)
            {
                CaughtHareIds = new List<string>();
            }
            else
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var cleaned = new List<string>(CaughtHareIds.Count);
                for (int i = 0; i < CaughtHareIds.Count; i++)
                {
                    string id = CaughtHareIds[i]?.Trim();
                    if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    {
                        cleaned.Add(id);
                    }
                }

                CaughtHareIds = cleaned;
            }

            GoldenHaresCaughtTotal = CaughtHareIds.Count;
        }

        /// <summary>Updates the active stage and shared progression. Ignores non-campaign scenes.</summary>
        public bool RecordStageReached(string sceneName, int sharedLevel, int sharedMemory)
        {
            int index = StageIndexFor(sceneName);
            if (index < 0)
            {
                return false;
            }

            CurrentStageScene = CampaignStages[index];
            if (index > FurthestStageIndex)
            {
                FurthestStageIndex = index;
            }

            SharedLevel = Math.Max(1, sharedLevel);
            SharedMemory = Math.Max(0, sharedMemory);
            return true;
        }

        /// <summary>Records a caught golden hare by stable ID, deduplicating repeats so totals never inflate.</summary>
        public bool RecordHareCaught(string hareId)
        {
            string trimmed = hareId?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return false;
            }

            if (CaughtHareIds == null)
            {
                CaughtHareIds = new List<string>();
            }

            for (int i = 0; i < CaughtHareIds.Count; i++)
            {
                if (string.Equals(CaughtHareIds[i], trimmed, StringComparison.Ordinal))
                {
                    GoldenHaresCaughtTotal = CaughtHareIds.Count;
                    return false;
                }
            }

            CaughtHareIds.Add(trimmed);
            GoldenHaresCaughtTotal = CaughtHareIds.Count;
            return true;
        }

        /// <summary>Starts a fresh journey from Awakening while keeping collected Golden Hare trophies intact.</summary>
        public void ResetActiveRun()
        {
            CurrentStageScene = SceneNames.Awakening;
            FurthestStageIndex = 0;
            SharedLevel = 1;
            SharedMemory = 0;
        }

        public JourneySaveData Clone()
        {
            var copy = new JourneySaveData
            {
                Version = Version,
                CurrentStageScene = CurrentStageScene,
                FurthestStageIndex = FurthestStageIndex,
                SharedLevel = SharedLevel,
                SharedMemory = SharedMemory,
                GoldenHaresCaughtTotal = GoldenHaresCaughtTotal,
                CaughtHareIds = CaughtHareIds != null ? new List<string>(CaughtHareIds) : new List<string>(),
            };
            copy.Sanitize();
            return copy;
        }

        public string ToJson()
        {
            Sanitize();
            return JsonUtility.ToJson(this, true);
        }

        public static JourneySaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new JourneySaveData();
            }

            try
            {
                JourneySaveData data = JsonUtility.FromJson<JourneySaveData>(json);
                if (data == null)
                {
                    return new JourneySaveData();
                }

                data.Sanitize();
                return data;
            }
            catch (Exception)
            {
                return new JourneySaveData();
            }
        }
    }
}
