using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>
    /// Gives a player who stands at it with no echo charge one more, so a puzzle can always be tried again without a fight.
    /// Nothing for a player who still has one.
    /// </summary>
    public sealed class EchoSpring : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TideLockConfig _config;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 offset = player.transform.position - transform.position;
                offset.y = 0f;
                if (player.IsDead || offset.magnitude > _config.SpringRadius)
                {
                    continue;
                }

                var caster = player.GetComponent<EchoCaster>();
                if (caster.Charges.Refill())
                {
                    SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
                    Combat.FloatingText.Spawn(player.transform.position + Vector3.up * 2.8f, "+1 echo", player.Color);
                }
            }
        }
    }
}
