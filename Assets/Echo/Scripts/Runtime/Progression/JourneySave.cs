using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Progression
{
    /// <summary>
    /// Lightweight JSON persistence for Echo's journeys: up to three of them (N280), each in a file of its own with everything that
    /// belongs to it, also what was found and which stages were reached. All that is asked and written here is about the one of
    /// <see cref="Slot"/>; the settings are nobody's in particular (<see cref="Echo.Menus.SettingsService"/>).
    /// The first lies at <c>Application.persistentDataPath/echo-save.json</c> unless <see cref="CustomPath"/> is set.
    /// Tests should set <see cref="DisableDiskIO"/> (or redirect <see cref="CustomPath"/>) so user saves are untouched.
    /// </summary>
    public static class JourneySave
    {
        public const string FileName = "echo-save.json";

        /// <summary>How many journeys can be kept beside each other.</summary>
        public const int Slots = 3;

        const string SlotKey = "Echo.Journey";
        const string AutomatedSlotKey = "Echo.Journey.Automated";

        static JourneySaveData _current;
        static int? _slot;
        static string _customPath;

        /// <summary>Whether what is being played is the saved journey; null until that has been settled.</summary>
        static bool? _onJourney;

        /// <summary>Continue was chosen, and the stage it leads to hasn't begun yet.</summary>
        static bool _goingOn;

        /// <summary>A stage from the level list is being played with the party of the saved journey: what they grow to there is theirs.</summary>
        static bool _savedParty;

        /// <summary>The boss that is being tried from the testing page, until something else is played; and whether its stage hasn't begun yet.</summary>
        static BossStart _boss;
        static bool _goingToBoss;

        /// <summary>Disables reading from and writing to disk completely (for automated tests).</summary>
        public static bool DisableDiskIO { get; set; }

        /// <summary>Optional path of the first journey, used instead of <c>Application.persistentDataPath/echo-save.json</c>; the others lie beside it. It begins with the first one.</summary>
        public static string CustomPath
        {
            get => _customPath;
            set
            {
                _customPath = value;
                _slot = null;
                PlayerPrefs.DeleteKey(AutomatedSlotKey);
            }
        }

        /// <summary>Which journey was played last, from 0; kept from one start of the game to the next. Automated runs remember their own.</summary>
        public static int Slot => _slot ??= Mathf.Clamp(PlayerPrefs.GetInt(SlotPrefsKey, 0), 0, Slots - 1);

        static string SlotPrefsKey => Application.isBatchMode || !string.IsNullOrEmpty(CustomPath) ? AutomatedSlotKey : SlotKey;

        /// <summary>Where the journey lies that is played now.</summary>
        public static string SavePath => PathOf(Slot);

        /// <summary>The first is the file there has always been, the others are called <c>-2</c> and <c>-3</c>.</summary>
        public static string PathOf(int slot)
        {
            string first = !string.IsNullOrEmpty(CustomPath) ? CustomPath : Path.Combine(Application.persistentDataPath, FileName);
            return slot <= 0
                ? first
                : Path.Combine(Path.GetDirectoryName(first) ?? string.Empty, $"{Path.GetFileNameWithoutExtension(first)}-{slot + 1}{Path.GetExtension(first)}");
        }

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

        /// <summary>What is in one of them, only to look at.</summary>
        public static JourneySaveData Peek(int slot) => slot == Slot ? Current : Read(PathOf(slot));

        /// <summary>Whether there is any journey at all.</summary>
        public static bool AnyUsed
        {
            get
            {
                for (int i = 0; i < Slots; i++)
                {
                    if (Peek(i).IsUsed)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// From now on it is this journey, also after the game was closed. Nothing of the one before is left in memory; what is
        /// done with it is for <see cref="ContinueJourney"/> or <see cref="StartNewJourney"/> to say.
        /// </summary>
        public static void Choose(int slot)
        {
            PlayerPrefs.SetInt(SlotPrefsKey, Mathf.Clamp(slot, 0, Slots - 1));
            PlayerPrefs.Save();
            ResetCache();
            Echo.Session.JourneyTally.Current = Current.Run;
        }

        /// <summary>
        /// One journey is gone for good, with its stars and everything found on it; the others stay as they are. If it was the one
        /// played last, another one takes its place (<see cref="LeaveEmpty"/>).
        /// </summary>
        public static void Delete(int slot)
        {
            DeleteFile(PathOf(slot));
            if (slot == Slot)
            {
                ResetCache();
                LeaveEmpty();
            }
        }

        /// <summary>
        /// If there is nothing in the journey that was played last (it is deleted, or was left before anything of it was saved), the
        /// last one is another: one that can be gone on with, or else one there is, or else the first.
        /// </summary>
        public static void LeaveEmpty()
        {
            if (Current.IsUsed)
            {
                return;
            }

            int next = 0;
            int best = 0;
            for (int i = 0; i < Slots; i++)
            {
                JourneySaveData save = Peek(i);
                int worth = save.HasActiveRun ? 2 : save.IsUsed ? 1 : 0;
                if (worth > best)
                {
                    best = worth;
                    next = i;
                }
            }

            if (next != Slot)
            {
                Choose(next);
            }
        }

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
        public static bool GoesToCheckpoint => _goingToBoss || _goingOn && Current.Checkpoint.IsWhole;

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
            if (_boss != null)
            {
                // What they became while trying a boss was only for that.
                progression ??= JourneyProgression.Current;
            }

            _goingOn = false;
            SetOut(Current.IsBlank);
            _savedParty = true;
            ApplyToProgression(progression);
        }

        /// <summary>
        /// Straight to the beginning of a boss fight, from the testing page, with what the party of the saved journey has grown to.
        /// Nothing at all of it goes back into that journey, nor does it open a stage.
        /// </summary>
        /// <param name="progression">Null: they stay as they are now.</param>
        public static void PlayBoss(BossStart boss, SharedProgression progression)
        {
            _goingOn = false;
            SetOut(false);
            _boss = boss;
            _goingToBoss = true;
            ApplyToProgression(progression);
        }

        /// <summary>
        /// A stage begins. Straight after Continue this is the checkpoint it goes on from; null for its beginning. A stage of the
        /// journey that is begun in any other way (after "Restart") begins anew in the save as well.
        /// </summary>
        public static SavedCheckpoint EnterStage(string stageScene)
        {
            if (_goingToBoss)
            {
                _goingToBoss = false;
                return _boss.Scene == stageScene ? _boss.Checkpoint() : null;
            }

            if (!_goingOn && _onJourney != true)
            {
                return null;
            }

            bool goingOn = _goingOn;
            _goingOn = false;
            if (_onJourney == true)
            {
                Current.Meet(stageScene);
            }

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
            _savedParty = _goingToBoss = false;
            _boss = null;
            // Off the journey the numbers are written on a copy, which nobody keeps.
            Echo.Session.JourneyTally.Current = onJourney ? save.Run : save.Run.Copy();
        }

        /// <summary>The party has seen how it ends: that journey can't be continued any more.</summary>
        /// <param name="page">The page that told it, to be looked at again.</param>
        /// <param name="left">Who is in its pictures, as <see cref="Echo.Capital.WhoIsLeft.Only"/>; null: just that.</param>
        public static void OnEnding(string page = null, int? left = null)
        {
            if (IsOnJourney)
            {
                Current.Finished = true;
                Current.Ending = page ?? string.Empty;
                Current.EndingAlone = left ?? Echo.Capital.WhoIsLeft.Only;
                if (page == Echo.Story.Endings.Stone)
                {
                    Current.Statues = Math.Max(1, Echo.Story.StoryCast.Count(Current.EndingAlone));
                }

                Save();
            }
        }

        /// <summary>
        /// How many statues the title shows (<see cref="JourneySaveData.Statues"/>): those of the journey that was played last, or else of another; 0: there are none.
        /// </summary>
        public static int Statues
        {
            get
            {
                int statues = Current.Statues;
                for (int i = 0; i < Slots && statues == 0; i++)
                {
                    statues = Peek(i).Statues;
                }

                return statues;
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
            if (!CanUseDisk || JourneySaveData.StageIndexFor(stageScene) < 0 || _boss != null && _boss.Scene == stageScene)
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
            if (!KeepsWhatTheyAre(stageScene))
            {
                return;
            }

            if (Current.Grow(progression.Level, progression.Memory, progression.Remember().Picks))
            {
                Save();
            }
        }

        /// <summary>All upgrades were taken or given back on the testing page: that is kept as well, though it may be fewer than before.</summary>
        public static void OnChosenAnew(string stageScene, SharedProgression progression)
        {
            if (KeepsWhatTheyAre(stageScene))
            {
                Current.SetPicks(progression.Remember().Picks);
                Save();
            }
        }

        /// <summary>Whether it is the party of the saved journey that plays here.</summary>
        static bool KeepsWhatTheyAre(string stageScene) =>
            CanUseDisk && JourneySaveData.StageIndexFor(stageScene) >= 0 && (_savedParty || _onJourney == true && Current.CurrentStageScene == stageScene);

        static void Record(string stageScene, SharedProgression progression)
        {
            if (Current.RecordStageReached(stageScene, progression.Level, progression.Memory, progression.Remember().Picks))
            {
                Save();
            }
        }

        public static JourneySaveData Load() => Read(SavePath);

        static JourneySaveData Read(string path)
        {
            if (!CanUseDisk)
            {
                return new JourneySaveData();
            }

            try
            {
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
            _slot = null;
            _current = null;
            _onJourney = null;
            _goingOn = _savedParty = _goingToBoss = false;
            _boss = null;
        }

        static void DeleteFile(string path)
        {
            if (!CanUseDisk)
            {
                return;
            }

            try
            {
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
