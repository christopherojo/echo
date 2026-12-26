using System.Collections.Generic;

namespace Echo.Audio
{
    /// <summary>Finds the voice for a new sound: a free one, else the oldest of the least important. Never one that matters more than the new sound.</summary>
    public static class VoiceChooser
    {
        /// <returns>The place in <paramref name="voices"/>, or -1: everything that plays matters more.</returns>
        public static int Choose(IReadOnlyList<VoiceSlot> voices, SoundRank rank)
        {
            int chosen = -1;
            for (int i = 0; i < voices.Count; i++)
            {
                VoiceSlot voice = voices[i];
                if (!voice.Plays)
                {
                    return i;
                }

                if (voice.Rank > rank)
                {
                    continue;
                }

                if (chosen < 0 || voice.Rank < voices[chosen].Rank || voice.Rank == voices[chosen].Rank && voice.Since < voices[chosen].Since)
                {
                    chosen = i;
                }
            }

            return chosen;
        }
    }
}
