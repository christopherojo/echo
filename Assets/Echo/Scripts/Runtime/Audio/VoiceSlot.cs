namespace Echo.Audio
{
    /// <summary>One voice of <see cref="SoundPlayer"/>, as <see cref="VoiceChooser"/> sees it.</summary>
    public struct VoiceSlot
    {
        public bool Plays;
        public SoundRank Rank;

        /// <summary>When it began (unscaled s).</summary>
        public float Since;
    }
}
