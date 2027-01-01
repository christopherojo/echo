using System;
using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>One player's upgrades as saved: how often each kind was chosen.</summary>
    [Serializable]
    public sealed class SavedPicks
    {
        public int[] Counts = Array.Empty<int>();
    }

    /// <summary>
    /// Serializable snapshot of Echo's persistent journey state and cross-run Golden Hare trophy tally.
    /// Plain data using <see cref="JsonUtility"/> so it has no scene or asset dependencies.
    /// </summary>
    [Serializable]
    public sealed class JourneySaveData
    {
        public const int CurrentVersion = 7;

        /// <summary>Campaign stages in journey order, matching <see cref="LevelsPanel.Stages"/>.</summary>
        public static readonly string[] CampaignStages =
        {
            SceneNames.Awakening,
            SceneNames.WarFront,
            SceneNames.SaltPans,
            SceneNames.Greenwood,
            SceneNames.Highmarch,
            SceneNames.MusterGround,
            SceneNames.BuriedPass,
            SceneNames.TangledMile,
            SceneNames.Ashforge,
            SceneNames.LastSpan,
            SceneNames.Fenlight,
            SceneNames.FenFerry,
            SceneNames.LostValley,
            SceneNames.OldCapital,
        };

        /// <summary>The ten stages from before version 6, when no guards waited between them.</summary>
        static readonly string[] BeforeTheGuards =
        {
            SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.Greenwood, SceneNames.Highmarch, SceneNames.BuriedPass,
            SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.LostValley, SceneNames.OldCapital,
        };

        public int Version = CurrentVersion;
        public string CurrentStageScene = SceneNames.Awakening;

        /// <summary>The furthest stage ever reached, on this journey or an earlier one: up to here the level list is open.</summary>
        public int FurthestStageIndex;

        /// <summary>The journey has come to its end: there is nothing left to go on with.</summary>
        public bool Finished;
        public int SharedLevel;
        public int SharedMemory;

        /// <summary>Everyone's upgrades. Saves from before version 2 have none: those players choose again.</summary>
        public List<SavedPicks> Picks = new List<SavedPicks>();
        public int GoldenHaresCaughtTotal;
        public List<string> CaughtHareIds = new List<string>();

        /// <summary>What each of them did on the way so far, for the last page of the journey.</summary>
        public JourneyTally Run = new JourneyTally();

        /// <summary>The last checkpoint lit in <see cref="CurrentStageScene"/>. Saves from before version 3 have none: they go on from the stage's beginning.</summary>
        public SavedCheckpoint Checkpoint = new SavedCheckpoint();

        /// <summary>The stages this journey has come to, by scene: what was told before them can be looked at again. Older saves have every stage up to where they stand.</summary>
        public List<string> StagesMet = new List<string>();

        /// <summary>The page that told the end of this journey; empty while it goes on, and in saves from before version 4.</summary>
        public string Ending = string.Empty;

        /// <summary>
        /// Who was left at that end, as <see cref="Echo.Capital.WhoIsLeft.Only"/>: 0 everybody, otherwise the sum of 1, 2, 4 and 8 for each player who
        /// was. The name is from when it could only be one, 1 or 2, which means the same in both.
        /// </summary>
        public int EndingAlone;

        /// <summary>
        /// How many stood in the hall until they were stone (<see cref="Echo.Story.Endings.Stone"/>); 0: nobody ever did. Their town has grown and stays,
        /// also when another journey begins here: the title shows it.
        /// </summary>
        public int Statues;

        /// <summary>True only when the saved run has got to a checkpoint or to a campaign stage beyond Awakening, and hasn't ended.</summary>
        public bool HasActiveRun => !Finished && (StageIndexFor(CurrentStageScene) > 0 || Checkpoint.Lit);

        /// <summary>No journey that has got anywhere: whatever is played now is one.</summary>
        public bool IsBlank => !Finished && !HasActiveRun;

        /// <summary>Whether there is anything in it that somebody would miss: a journey, a stage reached, or something found.</summary>
        public bool IsUsed => !IsBlank || FurthestStageIndex > 0 || CaughtHareIds.Count > 0;

        /// <summary>The journey has come to this stage.</summary>
        public void Meet(string sceneName)
        {
            if (StageIndexFor(sceneName) >= 0 && !StagesMet.Contains(sceneName))
            {
                StagesMet.Add(sceneName);
            }
        }

        /// <summary>Whether somebody has been to this stage before. The first is always open; what is no stage has nothing to reach.</summary>
        public bool HasReached(string sceneName) => StageIndexFor(sceneName) <= FurthestStageIndex;

        /// <summary>Somebody got to this stage, whether on the journey or not. True if it is news.</summary>
        public bool Reach(string sceneName)
        {
            int index = StageIndexFor(sceneName);
            if (index <= FurthestStageIndex)
            {
                return false;
            }

            FurthestStageIndex = index;
            return true;
        }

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
            bool fromLevelOne = Version < 5;
            if (Version < 6)
            {
                FurthestStageIndex = StageIndexFor(BeforeTheGuards[Math.Max(0, Math.Min(BeforeTheGuards.Length - 1, FurthestStageIndex))]);
            }
            else if (Version < 7 && FurthestStageIndex >= StageIndexFor(SceneNames.TangledMile))
            {
                // The Tangled Mile has come between the pass and Ashforge: everything from there on stands one further.
                FurthestStageIndex = Math.Min(FurthestStageIndex, CampaignStages.Length - 2) + 1;
            }

            Version = CurrentVersion;
            if (StageIndexFor(CurrentStageScene) < 0)
            {
                CurrentStageScene = SceneNames.Awakening;
            }

            int currentIndex = StageIndexFor(CurrentStageScene);
            FurthestStageIndex = Math.Max(currentIndex, Math.Min(CampaignStages.Length - 1, Math.Max(0, FurthestStageIndex)));
            SharedLevel = Math.Max(0, SharedLevel);
            SharedMemory = Math.Max(0, SharedMemory);

            Run ??= new JourneyTally();
            Checkpoint ??= new SavedCheckpoint();
            Checkpoint.Sanitize();
            Ending ??= string.Empty;
            EndingAlone = EndingAlone < 0 || EndingAlone >= Echo.Capital.WhoIsLeft.Most ? 0 : EndingAlone;
            Statues = Math.Max(0, Math.Min(PlayerDeviceRoster.MaxPlayers, Statues));
            StagesMet ??= new List<string>();
            StagesMet.RemoveAll(scene => StageIndexFor(scene) < 0);
            if (StagesMet.Count == 0 && !IsBlank)
            {
                // From before version 4: the journey goes from stage to stage, so it has been to all of them that there were.
                for (int i = 0; i <= currentIndex; i++)
                {
                    if (Array.IndexOf(BeforeTheGuards, CampaignStages[i]) >= 0)
                    {
                        StagesMet.Add(CampaignStages[i]);
                    }
                }
            }

            if (Picks == null)
            {
                Picks = new List<SavedPicks>();
            }

            if (fromLevelOne && IsBlank && SharedLevel == 1 && SharedMemory == 0 && Chosen(Progress().Picks) == 0)
            {
                // Before version 5 a journey began at level 1. One that has got nowhere yet begins like a new one.
                SharedLevel = 0;
            }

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

            // Older saves forgot how far the last journey had got: whoever found something in a stage has been there.
            foreach (string id in CaughtHareIds)
            {
                int end = id.IndexOf(':');
                if (end > 0)
                {
                    Reach(id.Substring(0, end));
                }
            }

            GoldenHaresCaughtTotal = CaughtHareIds.Count;
        }

        /// <summary>Updates the active stage and shared progression. Ignores non-campaign scenes. Another stage than before begins at its beginning.</summary>
        /// <param name="picks">Everyone's upgrades; null leaves the saved ones.</param>
        public bool RecordStageReached(string sceneName, int sharedLevel, int sharedMemory, int[][] picks = null)
        {
            int index = StageIndexFor(sceneName);
            if (index < 0)
            {
                return false;
            }

            if (CurrentStageScene != CampaignStages[index])
            {
                Checkpoint = new SavedCheckpoint();
            }

            CurrentStageScene = CampaignStages[index];
            Reach(sceneName);
            Meet(sceneName);
            SharedLevel = Math.Max(0, sharedLevel);
            SharedMemory = Math.Max(0, sharedMemory);
            if (picks != null)
            {
                Picks = CopyPicks(picks);
            }

            return true;
        }

        /// <summary>
        /// The party has grown: levels, memory and upgrades, wherever they stand. Never less than is saved. True if it is news.
        /// </summary>
        public bool Grow(int sharedLevel, int sharedMemory, int[][] picks)
        {
            if (sharedLevel < SharedLevel || sharedLevel == SharedLevel && sharedMemory < SharedMemory || Chosen(picks) < Chosen(Progress().Picks))
            {
                return false;
            }

            if (sharedLevel == SharedLevel && sharedMemory == SharedMemory && Chosen(picks) == Chosen(Progress().Picks))
            {
                return false;
            }

            SharedLevel = sharedLevel;
            SharedMemory = sharedMemory;
            Picks = CopyPicks(picks);
            return true;
        }

        /// <summary>From the testing page: these are the upgrades now, also if they are fewer. Otherwise <see cref="Grow"/> would never take a choice made anew.</summary>
        public void SetPicks(int[][] picks) => Picks = CopyPicks(picks);

        /// <summary>How many upgrades all of them have chosen.</summary>
        static int Chosen(int[][] picks)
        {
            int chosen = 0;
            foreach (int[] counts in picks)
            {
                foreach (int count in counts ?? Array.Empty<int>())
                {
                    chosen += count;
                }
            }

            return chosen;
        }

        /// <summary>What a journey that goes on from here starts with.</summary>
        public ProgressSave Progress()
        {
            var picks = new int[Picks.Count][];
            for (int i = 0; i < picks.Length; i++)
            {
                picks[i] = Picks[i]?.Counts;
            }

            return new ProgressSave(SharedLevel, SharedMemory, 0, picks);
        }

        static List<SavedPicks> CopyPicks(int[][] picks)
        {
            var copy = new List<SavedPicks>(picks.Length);
            foreach (int[] counts in picks)
            {
                copy.Add(new SavedPicks { Counts = counts != null ? (int[])counts.Clone() : Array.Empty<int>() });
            }

            return copy;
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

        /// <summary>Starts a fresh journey from Awakening. What was ever found, which stages were ever reached, and the statues stay.</summary>
        public void ResetActiveRun()
        {
            CurrentStageScene = SceneNames.Awakening;
            Finished = false;
            SharedLevel = 0;
            SharedMemory = 0;
            Picks.Clear();
            Run = new JourneyTally();
            Checkpoint = new SavedCheckpoint();
            StagesMet.Clear();
            Ending = string.Empty;
            EndingAlone = 0;
        }

        public JourneySaveData Clone()
        {
            var copy = new JourneySaveData
            {
                Version = Version,
                CurrentStageScene = CurrentStageScene,
                FurthestStageIndex = FurthestStageIndex,
                Finished = Finished,
                SharedLevel = SharedLevel,
                SharedMemory = SharedMemory,
                Picks = CopyPicks(Progress().Picks),
                GoldenHaresCaughtTotal = GoldenHaresCaughtTotal,
                Run = Run != null ? Run.Copy() : new JourneyTally(),
                Checkpoint = Checkpoint != null ? Checkpoint.Copy() : new SavedCheckpoint(),
                StagesMet = StagesMet != null ? new List<string>(StagesMet) : new List<string>(),
                Ending = Ending,
                EndingAlone = EndingAlone,
                Statues = Statues,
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
