using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Stage-scoped tally of tiny golden hares (D63): tracks how many exist in the active stage, how many have been
    /// caught overall, and how many each player caught so end-of-stage comparisons can read them cleanly.
    /// </summary>
    public static class GoldenHareTracker
    {
        static readonly Dictionary<int, int> Counts = new Dictionary<int, int>();
        static readonly HashSet<int> RegisteredIds = new HashSet<int>();
        static readonly HashSet<int> CaughtIds = new HashSet<int>();
        static int s_sceneHandle = -1;

        /// <summary>Raised once per hare caught, passing the catching player's index (0 or 1) and the hare.</summary>
        public static event Action<int, GoldenHare> Caught;

        /// <summary>Total golden hares registered in the current stage.</summary>
        public static int TotalInStage { get; private set; }

        /// <summary>Total golden hares caught in the current stage across all players.</summary>
        public static int TotalCaught { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Reset();
            Caught = null;
            s_sceneHandle = -1;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && scene.handle != s_sceneHandle)
            {
                Reset();
                s_sceneHandle = scene.handle;
            }
        }

        /// <summary>How many golden hares <paramref name="playerIndex"/> has caught in the current stage.</summary>
        public static int CountFor(int playerIndex)
        {
            return Counts.TryGetValue(playerIndex, out int count) ? count : 0;
        }

        /// <summary>Registers a hare in the current stage (idempotent per instance).</summary>
        public static void Register(GoldenHare hare)
        {
            if (hare == null)
            {
                return;
            }

            Scene scene = hare.gameObject.scene;
            if (scene.IsValid() && scene.handle != s_sceneHandle)
            {
                Reset();
                s_sceneHandle = scene.handle;
            }

            if (RegisteredIds.Add(hare.GetInstanceID()))
            {
                TotalInStage++;
            }
        }

        /// <summary>Records that <paramref name="playerIndex"/> caught <paramref name="hare"/>.</summary>
        public static void RecordCatch(int playerIndex, GoldenHare hare)
        {
            if (hare != null)
            {
                int id = hare.GetInstanceID();
                if (!CaughtIds.Add(id))
                {
                    return;
                }

                if (RegisteredIds.Add(id))
                {
                    TotalInStage++;
                }
            }

            if (playerIndex >= 0)
            {
                Counts[playerIndex] = CountFor(playerIndex) + 1;
            }

            TotalCaught++;
            Caught?.Invoke(playerIndex, hare);
        }

        /// <summary>Clears all per-stage counts and registrations (keeps external event subscribers intact).</summary>
        public static void Reset()
        {
            Counts.Clear();
            RegisteredIds.Clear();
            CaughtIds.Clear();
            TotalInStage = 0;
            TotalCaught = 0;
        }
    }
}
