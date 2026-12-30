namespace Echo.Arena
{
    /// <summary>What a boss that was called is up to.</summary>
    public enum GuestStage
    {
        /// <summary>Nobody has called it, or it has gone again.</summary>
        Away,

        /// <summary>It is seen, and does nothing yet.</summary>
        Arriving,
        Fighting,

        /// <summary>Beaten, and still to be seen for a moment.</summary>
        Falling,
    }
}
