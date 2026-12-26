namespace Echo.World
{
    /// <summary>How a thing to find is kept.</summary>
    public enum FindKind
    {
        /// <summary>It hovers where it was lost: behind a house, a tree, at the end of a jetty.</summary>
        Open,

        /// <summary>In a box somebody has to break.</summary>
        Boxed,

        /// <summary>Somebody holds it, and hands it over to whoever stays with them for a moment.</summary>
        Given,

        /// <summary>Under the great valve of Ashforge: it comes up once the bottom main is opened.</summary>
        Sealed,
    }
}
