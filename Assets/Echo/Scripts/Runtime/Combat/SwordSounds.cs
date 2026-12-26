using Echo.Audio;
using UnityEngine;

namespace Echo.Combat
{
    /// <summary>The sound of a player's blade going in: light, or heavy for what ends the combo and for every heavy strike.</summary>
    public static class SwordSounds
    {
        const float LightVolume = 0.9f;
        const float HeavyVolume = 0.95f;

        /// <summary>An echo's blow is the same, further away.</summary>
        const float EchoShare = 0.75f;

        public static bool IsWeighty(in HitInfo hit) => hit.IsHeavy || hit.IsFinisher;

        /// <param name="share">Less than 1 for something that hardly gives.</param>
        public static void Hit(in HitInfo hit, Vector3 at, float share = 1f)
        {
            bool heavy = IsWeighty(hit);
            float volume = (heavy ? HeavyVolume : LightVolume) * (hit.IsEcho ? EchoShare : 1f) * share;
            SoundPlayer.PlayCue(lib => heavy ? lib.HitHeavy : lib.BladeHit, volume: volume, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
        }
    }
}
