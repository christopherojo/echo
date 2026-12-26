using Echo.Audio;
using Echo.Player;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Awakening: he lights the first shrine from his lamp. The party comes back there anyway; its fire fills flasks and heals a little.</summary>
    public sealed class ShrineHelp : FriendHelp
    {
        /// <summary>The lamp is at the bowl (frame 20 of "Reach").</summary>
        const float Touches = 20 / 30f;

        [SerializeField] WarmLight _flame;

        public override bool Help(float time, float dt)
        {
            Friend.PlayOnce("Reach");
            if (!IsGiven && time >= Touches)
            {
                IsGiven = true;
                Vector3 at = _flame.transform.position;
                _flame.Kindle();
                Sparks(at, 30);
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.85f, pitchJitter: 0f, cooldown: 0.08f, worldPos: at);
                foreach (PlayerController player in By.Players)
                {
                    if (player != null && !player.IsDead)
                    {
                        player.TryRefillFlaskAtCheckpoint();
                    }
                }

                Gift(transform.position, health: true, flask: false);
            }

            return IsGiven && Friend.IsOver;
        }

        public override void Restore()
        {
            base.Restore();
            _flame.Kindle();
        }

        public override void Go(float dt) => _flame.Flare = Mathf.MoveTowards(_flame.Flare, IsGiven && By.Phase == VisitPhase.Helps ? 1f : 0f, dt * 1.6f);
    }
}
