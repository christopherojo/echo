using System;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// Each player's best time over a course, and the best medal anybody won there. It belongs to the game, not to a journey, and is kept
    /// beside the settings, each course under a key of its own.
    /// </summary>
    [Serializable]
    public sealed class CourseRecords
    {
        /// <summary>The training ground's obstacle course.</summary>
        public const string TrainingKey = "Echo.TrainingCourse";

        /// <summary>The race over the Tangled Mile.</summary>
        public const string MileKey = "Echo.TangledMile";

        /// <summary>Seconds, by player; 0 for nobody's yet.</summary>
        public float[] Best = new float[PlayerDeviceRoster.MaxPlayers];

        /// <summary>The best medal anybody won there: 0 none, then bronze, silver, gold. A course without medals leaves it at 0.</summary>
        public int Medal;

        public bool Has(int player) => player >= 0 && player < Best.Length && Best[player] > 0f;

        /// <summary>Who is the fastest of all; -1 as long as nobody has rung the bell.</summary>
        public int Fastest
        {
            get
            {
                int fastest = -1;
                for (int i = 0; i < Best.Length; i++)
                {
                    if (Best[i] > 0f && (fastest < 0 || Best[i] < Best[fastest]))
                    {
                        fastest = i;
                    }
                }

                return fastest;
            }
        }

        /// <returns>True if it is this player's best.</returns>
        public bool Enter(int player, float time)
        {
            if (player < 0 || player >= Best.Length || time <= 0f || (Has(player) && Best[player] <= time))
            {
                return false;
            }

            Best[player] = time;
            return true;
        }

        /// <returns>True if nobody had one as good.</returns>
        public bool EnterMedal(int medal)
        {
            if (medal <= Medal)
            {
                return false;
            }

            Medal = medal;
            return true;
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>What was kept; nothing at all if it can't be read.</summary>
        public static CourseRecords From(string json)
        {
            CourseRecords read = null;
            try
            {
                read = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<CourseRecords>(json);
            }
            catch (ArgumentException)
            {
                // Not ours: begin again.
            }

            read ??= new CourseRecords();
            read.Medal = Mathf.Clamp(read.Medal, 0, 3);
            float[] kept = read.Best ?? Array.Empty<float>();
            read.Best = new float[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < read.Best.Length && i < kept.Length; i++)
            {
                read.Best[i] = float.IsNaN(kept[i]) || float.IsInfinity(kept[i]) ? 0f : Mathf.Max(0f, kept[i]);
            }

            return read;
        }

        public static CourseRecords Load(string key = TrainingKey) => From(PlayerPrefs.GetString(key, string.Empty));

        public void Keep(string key = TrainingKey)
        {
            PlayerPrefs.SetString(key, ToJson());
            PlayerPrefs.Save();
        }
    }
}
