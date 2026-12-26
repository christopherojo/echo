using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Progression
{
    /// <summary>
    /// Lightweight JSON persistence for Echo's journey progress and Golden Hare trophy count.
    /// Stores data at <c>Application.persistentDataPath/echo-save.json</c> unless <see cref="CustomPath"/> is set.
    /// Tests should set <see cref="DisableDiskIO"/> (or redirect <see cref="CustomPath"/>) so user saves are untouched.
    /// </summary>
    public static class JourneySave
    {
        public const string FileName = "echo-save.json";

        static JourneySaveData _current;

        /// <summary>Whether what is being played is the saved journey; null until that has been settled.</summary>
        static bool? _onJourney;

        /// <summary>Continue was chosen, and the stage it leads to hasn't begun yet.</summary>
        static bool _goingOn;

        /// <summary>A stage from the level list is being played with the party of the saved journey: what they grow to there is theirs.</summary>
        static bool _savedParty;

        /// <summary>Disables reading from and writing to disk completely (for automated tests).</summary>
        public static bool DisableDiskIO { get; set; }

        /// <summary>Optional path override used instead of <c>Application.persistentDataPath/echo-save.json</c>.</summary>
        public static string CustomPath { get; set; }

        /// <summary>Resolved save file path.</summary>
        public static string SavePath => !string.IsNullOrEmpty(CustomPath)
            ? CustomPath
            : Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>True when disk I/O is permitted (blocked automatically in batchmode unless <see cref="CustomPath"/> is set).</summary>
        public static bool CanUseDisk => !DisableDiskIO && (!Application.isBatchMode || !string.IsNullOrEmpty(CustomPath));

        public static JourneySaveData Current
        {
            get
            {
                if (_current == null)
                {
                    _current = Load();
                    Echo.Session.JourneyTally.Current = _current.Run;
                }

                return _current;
            }
        }

        public static bool HasActiveRun => Current.HasActiveRun;

        /// <summary>
        /// Whether what is being played is the saved journey. A stage chosen from the level list, or started on its own in the
        /// Editor, is not: it leaves the journey's stage, level, choices and numbers alone. Only where there is no journey yet does it become one.
        /// </summary>
        public static bool IsOnJourney
        {
            get
            {
                if (!_onJourney.HasValue)
                {
                    SetOut(Current.IsBlank);
                }

                return _onJourney.Value;
            }
        }

        /// <summary>
        /// The party is on its way to the last checkpoint of its journey, not to a stage's beginning: what is told before that
        /// stage has been told.
        /// </summary>
        public static bool GoesToCheckpoint => _goingOn && Current.Checkpoint.IsWhole;

        /// <summary>Goes on with the saved journey, with everything the party had, from the last checkpoint they lit.</summary>
        public static void ContinueJourney(SharedProgression progression)
        {
            SetOut(true);
            _goingOn = true;
            ApplyToProgression(progression);
        }

        /// <summary>
        /// A stage from the level list, with what the party of the saved journey has grown to. Nothing of it goes back into that
        /// journey but what is found and what they grow to (N239), unless there is no journey yet.
        /// </summary>
        public static void PlayStage(SharedProgression progression)
        {
            _goingOn = false;
            SetOut(Current.IsBlank);
            _savedParty = true;
            ApplyToProgression(progression);
        }

        /// <summary>
        /// A stage begins. Straight after Continue this is the checkpoint it goes on from; null for its beginning. A stage of the
        /// journey that is begun in any other way (after "Restart") begins anew in the save as well.
        /// </summary>
        public static SavedCheckpoint EnterStage(string stageScene)
        {
            if (!_goingOn && _onJourney != true)
            {
                return null;
            }

            bool goingOn = _goingOn;
            _goingOn = false;
            if (Current.CurrentStageScene != stageScene || !Current.Checkpoint.IsWhole)
            {
                return null;
            }

            if (goingOn)
            {
                return Current.Checkpoint.Copy();
            }

            if (_onJourney == true)
            {
                Current.Checkpoint = new SavedCheckpoint();
                Save();
            }

            return null;
        }

        static void SetOut(bool onJourney)
        {
            JourneySaveData save = Current;
            _onJourney = onJourney;
            _savedParty = false;
            // Off the journey the numbers are written on a copy, which nobody keeps.
            Echo.Session.JourneyTally.Current = onJourney ? save.Run : save.Run.Copy();
        }

        /// <summary>The party has seen how it ends: that journey can't be continued any more.</summary>
        public static void OnEnding()
        {
            if (IsOnJourney)
            {
                Current.Finished = true;
                Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterHooks()
        {
            ResetCache();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || !CanUseDisk)
            {
                return;
            }

            if (JourneySaveData.StageIndexFor(scene.name) >= 0 && Session.PartyHandoff.For(scene.name) != null)
            {
                OnPartyHandoff(scene.name);
            }
        }

        /// <summary>Called by <see cref="Session.PartyHandoff"/> when transitioning to the next campaign stage. Off the journey only that they got there counts.</summary>
        public static void OnPartyHandoff(string stageScene)
        {
            if (!CanUseDisk || JourneySaveData.StageIndexFor(stageScene) < 0)
            {
                return;
            }

            if (IsOnJourney)
            {
                Record(stageScene, JourneyProgression.Current);
            }
            else if (Current.Reach(stageScene))
            {
                Save();
            }
        }

        /// <summary>
        /// A checkpoint was lit: what the party has grown to is kept, so that leaving the game doesn't cost it. Only for the
        /// stage the journey stands at, and never less than is saved: a stage played again from the list isn't the journey.
        /// </summary>
        /// <param name="checkpoint">Where Continue leads to from now on; null leaves the place as it was.</param>
        public static void OnCheckpoint(string stageScene, SharedProgression progression, SavedCheckpoint checkpoint = null)
        {
            if (!CanUseDisk || JourneySaveData.StageIndexFor(stageScene) < 0 || !IsOnJourney || Current.CurrentStageScene != stageScene)
            {
                return;
            }

            if (checkpoint != null)
            {
                Current.Checkpoint = checkpoint;
            }

            bool less = progression.Level < Current.SharedLevel
                || progression.Level == Current.SharedLevel && progression.Memory < Current.SharedMemory;
            if (!less)
            {
                Record(stageScene, progression);
            }
            else if (checkpoint != null)
            {
                Save();
            }
        }

        /// <summary>
        /// A new level, a chosen upgrade, or the stage is left: levels, memory and upgrades are kept at once, whether a checkpoint
        /// was lit or not (N239). Where the journey stands isn't touched. A stage that was started on its own in the Editor keeps nothing.
        /// </summary>
        public static void OnGrown(string stageScene, SharedProgression progression)
        {
            if (!CanUseDisk || JourneySaveData.StageIndexFor(stageScene) < 0 || !_savedParty && (_onJourney != true || Current.CurrentStageScene != stageScene))
            {
                return;
            }

            if (Current.Grow(progression.Level, progression.Memory, progression.Remember().Picks))
            {
                Save();
            }
        }

        static void Record(string stageScene, SharedProgression progression)
        {
            if (Current.RecordStageReached(stageScene, progression.Level, progression.Memory, progression.Remember().Picks))
            {
                Save();
            }
        }

        public static JourneySaveData Load()
        {
            if (!CanUseDisk)
            {
                return new JourneySaveData();
            }

            try
            {
                string path = SavePath;
                if (!File.Exists(path))
                {
                    return new JourneySaveData();
                }

                return JourneySaveData.FromJson(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Echo] Could not read save file: {exception.Message}");
                return new JourneySaveData();
            }
        }

        public static void Save()
        {
            if (!CanUseDisk)
            {
                return;
            }

            try
            {
                string path = SavePath;
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(path, Current.ToJson());
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Echo] Could not write save file: {exception.Message}");
            }
        }

        /// <summary>As when the game starts: read again, and not settled yet what is being played.</summary>
        public static void ResetCache()
        {
            _current = null;
            _onJourney = null;
            _goingOn = _savedParty = false;
        }

        public static void ClearAll()
        {
            _current = new JourneySaveData();
            _onJourney = null;
            _goingOn = _savedParty = false;
            Echo.Session.JourneyTally.Current = _current.Run;
            if (!CanUseDisk)
            {
                return;
            }

            try
            {
                string path = SavePath;
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Echo] Could not delete save file: {exception.Message}");
            }
        }

        public static void StartNewJourney()
        {
            Current.ResetActiveRun();
            _goingOn = false;
            SetOut(true);
            Save();
        }

        public static bool RecordStageReached(string sceneName, int sharedLevel, int sharedMemory)
        {
            if (!Current.RecordStageReached(sceneName, sharedLevel, sharedMemory))
            {
                return false;
            }

            Save();
            return true;
        }

        public static bool RecordHareCaught(string hareId)
        {
            if (!Current.RecordHareCaught(hareId))
            {
                return false;
            }

            Save();
            return true;
        }

        public static void ApplyToProgression(SharedProgression progression)
        {
            if (progression == null)
            {
                return;
            }

            progression.GoBackTo(Current.Progress());
        }
    }
}
