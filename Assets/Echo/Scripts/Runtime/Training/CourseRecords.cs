using System;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>Each player's best time over the obstacle course. It belongs to the game, not to a journey, and is kept beside the settings.</summary>
    [Serializable]
    public sealed class CourseRecords
    {
        const string Key = "Echo.TrainingCourse";

        /// <summary>Seconds, by player; 0 for nobody's yet.</summary>
        public float[] Best = new float[PlayerDeviceRoster.MaxPlayers];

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
            float[] kept = read.Best ?? Array.Empty<float>();
            read.Best = new float[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < read.Best.Length && i < kept.Length; i++)
            {
                read.Best[i] = float.IsNaN(kept[i]) || float.IsInfinity(kept[i]) ? 0f : Mathf.Max(0f, kept[i]);
            }

            return read;
        }

        public static CourseRecords Load() => From(PlayerPrefs.GetString(Key, string.Empty));

        public void Keep()
        {
            PlayerPrefs.SetString(Key, ToJson());
            PlayerPrefs.Save();
        }
    }
}
