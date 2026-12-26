using System;
using Echo.Audio;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What every boss does alike when it is heard: a warning always gets through and the rest steps aside for it, a blow doesn't.</summary>
    public static class BossSounds
    {
        /// <summary>A blow is coming: heard over everything else.</summary>
        public static void Warn(Func<AudioLibrary, AudioClip> which, Vector3 at, float volume = 1f, float pitch = 1f) =>
            SoundPlayer.PlayCue(which, volume: volume, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: at, rank: SoundRank.BossWarning, pitch: pitch);

        /// <summary>The blow itself, and whatever else its body does.</summary>
        public static void Do(Func<AudioLibrary, AudioClip> which, Vector3 at, float volume = 0.95f, float pitch = 1f) =>
            SoundPlayer.PlayCue(which, volume: volume, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at, pitch: pitch);
    }
}
