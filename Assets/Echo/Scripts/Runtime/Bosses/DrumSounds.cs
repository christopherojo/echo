using System;
using Echo.Audio;
using UnityEngine;

namespace Echo.Bosses
{
    public enum DrumSound
    {
        Right,
        Left,
        Both,

        /// <summary>Tired, before the fight.</summary>
        Faint,

        /// <summary>One of the many of a roll.</summary>
        Tap,

        /// <summary>A skin struck in the wrong moment.</summary>
        Wrong,

        /// <summary>A blade thrown back by a tight skin.</summary>
        Tight,
        Lost,
        Boot,

        /// <summary>The company's boots.</summary>
        Rank,
        Blast,

        /// <summary>The drum is set down at the end.</summary>
        Down,

        // The people on the stands.
        CrowdCheer,
        CrowdRoar,
        CrowdGasp,

        /// <summary>All of them on the beat.</summary>
        CrowdClap,

        /// <summary>The few who begin to clap again.</summary>
        CrowdHands,
        CrowdBoo,
        CrowdStamp,
        CrowdThrow,

        /// <summary>It goes round the stands.</summary>
        CrowdWave,

        /// <summary>Those who are on the players' side.</summary>
        CrowdAnswer,
        CrowdSigh,

        // What the captain has learnt since (make_bosses.py). New ones go to the end: the asset counts them.

        /// <summary>One breath of the gale, on the beat.</summary>
        Gust,

        /// <summary>The beaters knocked together: what comes now is shown with them.</summary>
        Beaters,
        SnowThrow,
        SnowBurst,

        /// <summary>A snowball met with a blade.</summary>
        SnowBack,

        /// <summary>A call without a word.</summary>
        Taunt,
        Rage,

        /// <summary>The drum rolls over the ground by itself.</summary>
        Rolls,

        /// <summary>Down from the leap, without the drum.</summary>
        LeapLand,
    }

    /// <summary>The Drum Captain's own sounds (Art/Audio/Claude/make_drum.py and make_bosses.py). The same take never plays twice running.</summary>
    [CreateAssetMenu(menuName = "Echo/Drum Sounds", fileName = "DrumCaptainSounds")]
    public sealed class DrumSounds : ScriptableObject
    {
        [Serializable]
        public struct Voice
        {
            public DrumSound Sound;
            public AudioClip[] Takes;
        }

        public Voice[] Voices = new Voice[0];

        [NonSerialized] int _turn;

        public SoundHandle Play(DrumSound which, Vector3 at, float volume = 1f, float pitch = 1f, SoundRank rank = SoundRank.Warning)
        {
            foreach (Voice voice in Voices)
            {
                if (voice.Sound == which && voice.Takes.Length > 0)
                {
                    return SoundPlayer.Play(voice.Takes[_turn++ % voice.Takes.Length], volume, pitchJitter: 0f, cooldown: 0.02f, worldPos: at, rank: rank, pitch: pitch);
                }
            }

            return default;
        }
    }
}
