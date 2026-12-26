using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Greenwood: he sits at a fire with a pot over it. He gets up, stirs the fire, and everybody has something out of the pot; then he sits down again.</summary>
    public sealed class FireHelp : FriendHelp
    {
        const float Stirs = 20 / 30f;

        [SerializeField] WarmLight _fire;

        public override string Rest => "Sit";

        public override bool Help(float time, float dt)
        {
            Friend.PlayOnce("Reach");
            if (!IsGiven && time >= Stirs)
            {
                IsGiven = true;
                Vector3 at = _fire.transform.position;
                Sparks(at + Vector3.up * 0.8f, 30);
                SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.7f, pitchJitter: 0f, worldPos: at);
                Gift(transform.position, health: true, flask: true);
            }

            return IsGiven && Friend.IsOver;
        }

        public override void Go(float dt) => _fire.Flare = Mathf.MoveTowards(_fire.Flare, IsGiven && By.Phase == VisitPhase.Helps ? 1f : 0f, dt * 1.6f);
    }
}
