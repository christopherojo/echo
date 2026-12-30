using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The lamps of a practice place: a row for each player who is there or has been, in their colour. As many burn as they got right
    /// in a row, as many glow as their best was. The longest streak of all stands over them as a number, once it is longer than a row.
    /// </summary>
    public sealed class StreakRack : MonoBehaviour
    {
        const float Apart = 0.46f, RowStep = 0.4f, Size = 0.26f, StaysFor = 1.5f;

        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] WorldNumber _number;

        HandLight[,] _lamps;
        readonly float[] _seen = new float[PlayerDeviceRoster.MaxPlayers];

        public Streak Streak { get; private set; }

        void Awake()
        {
            Streak = new Streak(_config.GoodStreak);
            _lamps = new HandLight[PlayerDeviceRoster.MaxPlayers, Streak.Good];
            for (int player = 0; player < PlayerDeviceRoster.MaxPlayers; player++)
            {
                _seen[player] = float.NegativeInfinity;
                for (int i = 0; i < Streak.Good; i++)
                {
                    _lamps[player, i] = new HandLight(transform, Size);
                }
            }
        }

        /// <summary>This player practises here now.</summary>
        public void See(int player)
        {
            if (player >= 0 && player < _seen.Length)
            {
                _seen[player] = Time.time;
            }
        }

        /// <param name="at">Where they did it.</param>
        public void Right(int player, Vector3 at)
        {
            See(player);
            bool good = Streak.Right(player);
            int row = (Streak.Now(player) - 1) % Streak.Good;
            PracticeCheer.Show(at, player, good ? 3f : 1.7f, 1f + 0.12f * row);
            if (good)
            {
                PracticeCheer.Show(transform.position, player, 2f, 1.5f);
            }
        }

        public void Wrong(int player)
        {
            See(player);
            Streak.Wrong(player);
        }

        void Update()
        {
            int shown = 0;
            for (int player = 0; player < PlayerDeviceRoster.MaxPlayers; player++)
            {
                bool shows = Time.time - _seen[player] < StaysFor || Streak.Best(player) > 0;
                Color color = PracticeCheer.ColourOf(player);
                for (int i = 0; i < Streak.Good; i++)
                {
                    Vector3 at = HandLight.InRow(transform.position + Vector3.up * (shown * RowStep), i, Streak.Good, Apart);
                    Color? best = i < Streak.Best(player) ? color : (Color?)null;
                    _lamps[player, i].Tick(Time.deltaTime, shows, at, i < Streak.Now(player) ? color : (Color?)null, best);
                }

                shown += shows ? 1 : 0;
            }

            int leader = Streak.Leader;
            if (_number != null && leader >= 0 && Streak.Best(leader) > Streak.Good)
            {
                _number.transform.position = transform.position + Vector3.up * (shown * RowStep + 0.35f);
                _number.ShowNumber(Streak.Best(leader), Color.Lerp(PracticeCheer.ColourOf(leader), InkUi.Cream, 0.2f));
            }
        }
    }
}
