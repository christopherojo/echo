namespace Echo.Audio
{
    /// <summary>How much a sound matters. When there are too many, the least important one makes room; warnings are never cut off by a swing.</summary>
    public enum SoundRank
    {
        /// <summary>Steps, bits, things that lie about.</summary>
        Small,

        /// <summary>Swings and hits.</summary>
        Usual,

        /// <summary>What happens to a player: hurt, parried, echoes answering.</summary>
        Player,

        /// <summary>An enemy is about to strike.</summary>
        Warning,

        /// <summary>A boss is about to strike hard: music and all lesser sounds step back for a moment.</summary>
        BossWarning,
    }
}
