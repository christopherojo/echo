using System;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>How far something steps back, and for how long.</summary>
    [Serializable]
    public struct DuckShape
    {
        [Tooltip("How much is taken away: 0 nothing, 1 silence.")]
        [Range(0f, 1f)] public float Depth;

        [Tooltip("Down to there within this time (s).")]
        [Min(0f)] public float Attack;

        [Tooltip("Stays there this long (s).")]
        [Min(0f)] public float Hold;

        [Tooltip("Back within this time (s).")]
        [Min(0f)] public float Release;

        public DuckShape(float depth, float attack, float hold, float release)
        {
            Depth = depth;
            Attack = attack;
            Hold = hold;
            Release = release;
        }
    }
}
