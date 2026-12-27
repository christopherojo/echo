namespace Echo.Audio
{
    /// <summary>Original stereo looping biome and boss music themes.</summary>
    public enum MusicTrack
    {
        None,
        Menu,
        Awakening,
        Snow,
        Fire,
        Grass,
        Coast,
        Dusk,
        Boss,

        /// <summary>Before anybody is awake: hollow notes in the fog.</summary>
        Waking,

        /// <summary>Instead of <see cref="Boss"/> in the last stage.</summary>
        LastFight,

        /// <summary>After the last page; played once, from its beginning to its end.</summary>
        Credits,

        /// <summary>Instead of <see cref="Boss"/> at the Last Span: the Cablewright's hauling song.</summary>
        Wright,
    }
}
