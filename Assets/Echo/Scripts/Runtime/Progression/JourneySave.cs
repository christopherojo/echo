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
                }

                return _current;
            }
        }

        public static bool HasActiveRun => Current.HasActiveRun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterHooks()
        {
            _current = null;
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
                SharedProgression progression = JourneyProgression.Current;
                RecordStageReached(scene.name, progression.Level, progression.Memory);
            }
        }

        /// <summary>Called by <see cref="Session.PartyHandoff"/> when transitioning to the next campaign stage.</summary>
        public static void OnPartyHandoff(string stageScene)
        {
            if (!CanUseDisk || JourneySaveData.StageIndexFor(stageScene) < 0)
            {
                return;
            }

            SharedProgression progression = JourneyProgression.Current;
            RecordStageReached(stageScene, progression.Level, progression.Memory);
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

        public static void ResetCache()
        {
            _current = null;
        }

        public static void ClearAll()
        {
            _current = new JourneySaveData();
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

            JourneySaveData data = Current;
            progression.RestoreProgress(data.SharedLevel, data.SharedMemory);
        }
    }
}
