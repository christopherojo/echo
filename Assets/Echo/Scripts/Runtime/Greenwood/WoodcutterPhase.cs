namespace Echo.Greenwood
{
    /// <summary>What the woodcutter's echo is doing.</summary>
    public enum WoodcutterPhase
    {
        /// <summary>Not there: nobody has come near yet, or the whole party fell.</summary>
        Away,

        /// <summary>Taking shape at his stump. Harmless, and nothing hits him.</summary>
        Forming,

        /// <summary>Standing between strokes.</summary>
        Hone,

        /// <summary>On his feet: after somebody, round them, or back to his stump.</summary>
        Walk,

        /// <summary>The felling stroke: draw back, sweep, hang over the follow-through, recover.</summary>
        Stroke,

        /// <summary>Thrown out of his loop by a parry, or by a blow he didn't see coming: he can do nothing.</summary>
        Broken,

        /// <summary>Put to rest, for good.</summary>
        Resting,
    }
}
