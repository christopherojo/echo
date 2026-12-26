using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Ashforge: he hauls on a chain and the first press stays up, until everybody is by or he can't hold it any longer. Then it goes on as before.</summary>
    public sealed class PressHelp : FriendHelp
    {
        /// <summary>His hands are down (frame 20 of "Haul").</summary>
        const float Tightens = 20 / 30f;

        /// <summary>It is caught this long before its blow, so that much time is left when he lets go (s).</summary>
        const float Spare = 1.2f;

        [SerializeField] PressWalk _presses;
        [SerializeField] StretchedRope _chain;
        [SerializeField] Vector3 _bed;

        [Tooltip("Who is in here is still coming.")]
        [SerializeField] Vector3 _comingFrom;
        [SerializeField] Vector3 _comingTo;

        float _held;

        public bool IsHolding { get; private set; }

        PressCycle Press => _presses.Cycle(0);

        public override bool Help(float time, float dt)
        {
            Friend.Play(time < Tightens ? "Haul" : "Hold", fade: 0.2f);
            if (!IsHolding)
            {
                if (time < Tightens || Press.Phase != PressPhase.Up || Press.TimeToBlow < Spare)
                {
                    return false;
                }

                IsHolding = true;
                IsGiven = true;
                Sparks(_bed + Vector3.up * 4.6f, 26);
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.9f, worldPos: _bed);
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.7f, worldPos: _bed);
            }

            _held += dt;
            if (_held < By.Config.PressLeast || _held < By.Config.PressMost && By.Anyone(IsComing))
            {
                return false;
            }

            IsHolding = false;
            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.6f, worldPos: _bed);
            return true;
        }

        public override void Go(float dt)
        {
            _chain.Hold = Friend.Now == "Haul" || Friend.Now == "Hold" ? Friend.LeftHand : (Vector3?)null;
            if (IsHolding && Press.Phase == PressPhase.Up)
            {
                // The walk has just let it go on by as much.
                Press.Tick(-dt);
            }
        }

        bool IsComing(Vector3 at) => at.x > _comingFrom.x && at.x < _comingTo.x && at.z > _comingFrom.z && at.z < _comingTo.z;
    }
}
