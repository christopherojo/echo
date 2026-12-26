using Echo.Audio;
using UnityEngine;

namespace Echo.World
{
    /// <summary>The Salt Pans: he points out over the field, and lamps light one after another on ground the waves don't reach. They flare up before each wave.</summary>
    public sealed class LampPathHelp : FriendHelp
    {
        /// <summary>His arm is out (frame 14 of "Point").</summary>
        const float Points = 14 / 30f;

        [SerializeField] WarmLight[] _lamps = new WarmLight[0];
        [SerializeField] PansTide _tide;

        int _lit;

        public override bool Help(float time, float dt)
        {
            Friend.PlayOnce("Point");
            while (_lit < _lamps.Length && time >= Points + _lit * By.Config.LampEvery)
            {
                WarmLight lamp = _lamps[_lit];
                lamp.Kindle();
                Sparks(lamp.transform.position, 14);
                float pitch = LampGreeting.NotePitches[_lit % LampGreeting.NotePitches.Length];
                SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.4f, pitchJitter: 0f, cooldown: 0f, worldPos: lamp.transform.position, pitch: pitch);
                _lit++;
            }

            IsGiven = _lit == _lamps.Length;
            return IsGiven && Friend.IsOver;
        }

        public override void Restore()
        {
            base.Restore();
            for (; _lit < _lamps.Length; _lit++)
            {
                _lamps[_lit].Kindle();
            }
        }

        public override void Go(float dt)
        {
            FieldTide tide = _tide.Tide;
            bool soon = tide != null && tide.UntilNext > 0f && tide.UntilNext < By.Config.LampWarning;
            foreach (WarmLight lamp in _lamps)
            {
                lamp.Flare = Mathf.MoveTowards(lamp.Flare, soon ? 1f : 0f, dt * 2.5f);
            }
        }
    }
}
