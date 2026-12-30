using System;
using System.IO;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The best of the endless arena, for one, two, three and four players each: the best run, and the most bosses in any run. Kept in
    /// a file of its own beside the journeys, which know nothing of it. A broken file counts as none.
    /// </summary>
    public static class ArenaRecords
    {
        public const int Parties = Session.PlayerDeviceRoster.MaxPlayers;
        const string FileName = "arena.json";

        [Serializable]
        sealed class Book
        {
            public ArenaRecord[] Best = new ArenaRecord[Parties];
        }

        static Book _book;
        static string _customPath;

        /// <summary>For tests: another file than the player's own, or null for that again.</summary>
        public static string CustomPath
        {
            get => _customPath;
            set
            {
                _customPath = value;
                _book = null;
            }
        }

        /// <summary>Automated runs never touch the player's own file.</summary>
        static bool CanUseDisk => !Application.isBatchMode || !string.IsNullOrEmpty(_customPath);
        static string FilePath => string.IsNullOrEmpty(_customPath) ? Path.Combine(Application.persistentDataPath, FileName) : _customPath;
        static Book Kept => _book ??= Read();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => CustomPath = null;

        /// <summary>As when the game starts: it is read again.</summary>
        public static void Reload() => _book = null;

        /// <summary>The best of so many players; <see cref="ArenaRecord.IsNone"/> as long as there is none.</summary>
        public static ArenaRecord For(int players) => Kept.Best[IndexOf(players)];

        /// <summary>A run is over. What is better than before is kept.</summary>
        /// <param name="before">What the best was until now.</param>
        /// <returns>Whether it is a better run than any before it.</returns>
        public static bool Report(int players, ArenaRecord run, out ArenaRecord before)
        {
            int index = IndexOf(players);
            before = Kept.Best[index];
            bool better = run.IsBetterThan(before);
            ArenaRecord best = better ? run : before;
            best.Bosses = Math.Max(before.Bosses, run.Bosses);
            if (better || best.Bosses > before.Bosses)
            {
                Kept.Best[index] = best;
                Write();
            }

            return better;
        }

        static int IndexOf(int players) => Math.Clamp(players, 1, Parties) - 1;

        static Book Read()
        {
            var book = new Book();
            if (!CanUseDisk)
            {
                return book;
            }

            try
            {
                if (File.Exists(FilePath) && JsonUtility.FromJson<Book>(File.ReadAllText(FilePath))?.Best is { } best)
                {
                    for (int i = 0; i < Math.Min(best.Length, Parties); i++)
                    {
                        book.Best[i] = new ArenaRecord(Math.Max(0, best[i].Wave), Math.Max(0, best[i].Foes), Math.Max(0, best[i].Bosses));
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Echo] Could not read the arena's records: {exception.Message}");
            }

            return book;
        }

        static void Write()
        {
            if (!CanUseDisk)
            {
                return;
            }

            try
            {
                string path = FilePath, half = path + ".new", folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                // First beside it, then in its place: a game that ends in the middle of it leaves the old one whole.
                File.WriteAllText(half, JsonUtility.ToJson(_book));
                if (File.Exists(path))
                {
                    File.Replace(half, path, null);
                }
                else
                {
                    File.Move(half, path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Echo] Could not write the arena's records: {exception.Message}");
            }
        }
    }
}
