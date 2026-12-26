using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>The War Front: he hauls up the war's spiked beam that lies across the road, and only then greets. One can always walk round its end.</summary>
    public sealed class GateHelp : FriendHelp
    {
        /// <summary>How it stands in the end, and from where on it bars nobody (degrees).</summary>
        const float Up = -76f, Free = -22f;

        [Tooltip("Lies along -x from its hinge.")]
        [SerializeField] Transform _boom;
        [SerializeField] Collider _block;
        [SerializeField] StretchedRope _chain;

        /// <summary>0 across the road, 1 up.</summary>
        public float Open { get; private set; }

        public override bool Help(float time, float dt)
        {
            if (Open <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.8f, worldPos: _boom.position);
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.6f, worldPos: _boom.position);
            }

            Friend.Play("Haul", fade: 0.2f);
            Lift(Mathf.Clamp01((time + dt) / By.Config.GateTime));
            if (Open >= 1f && !IsGiven)
            {
                IsGiven = true;
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.8f, worldPos: _boom.position);
            }

            return IsGiven;
        }

        public override void Restore()
        {
            base.Restore();
            Lift(1f);
        }

        void Lift(float open)
        {
            Open = open;
            float angle = Up * Mathf.SmoothStep(0f, 1f, Open);
            _boom.localRotation = Quaternion.Euler(0f, 0f, angle);
            _block.enabled = angle > Free;
        }

        public override void Go(float dt) => _chain.Hold = Friend.Now == "Haul" ? Friend.LeftHand : (Vector3?)null;
    }
}
