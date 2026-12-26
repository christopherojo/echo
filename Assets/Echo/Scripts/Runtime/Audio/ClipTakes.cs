using System;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>The takes of one sound: Light1.wav and with it Light1_2.wav, Light1_3.wav ... Whoever asks for the first gets any of them.</summary>
    [Serializable]
    public struct ClipTakes
    {
        public AudioClip[] Clips;
    }
}
