using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Progression
{
    /// <summary>Gives the players who chose Lifeblood some health back for every enemy they beat.</summary>
    public sealed class Lifeblood : MonoBehaviour
    {
        PlayerJoinManager _party;
        readonly int[] _beaten = new int[PlayerDeviceRoster.MaxPlayers];

        public void Init(PlayerJoinManager party)
        {
            _party = party;
        }

        void Update()
        {
            if (_party == null)
            {
                return;
            }

            for (int i = 0; i < _party.Players.Count; i++)
            {
                PlayerController player = _party.Players[i];
                if (player == null)
                {
                    continue;
                }

                int beaten = _party.Stats.For(player.PlayerIndex).EnemiesBeaten;
                int fresh = beaten - _beaten[player.PlayerIndex];
                _beaten[player.PlayerIndex] = beaten;
                float each = JourneyProgression.Current.UpgradesFor(player.PlayerIndex).HealthPerEnemy;
                if (fresh > 0 && each > 0f)
                {
                    player.ReceiveHeal(fresh * each);
                }
            }
        }
    }
}
