namespace Echo.Capital
{
    /// <summary>The lake shows the town as it stood that night: some things only its mirror sees, and some it doesn't.</summary>
    public static class CapitalLayers
    {
        /// <summary>User layers of ProjectSettings/TagManager.asset.</summary>
        public const int OnlyMirrored = 10, NotMirrored = 11;

        public static void Move(UnityEngine.GameObject whole, int layer)
        {
            foreach (UnityEngine.Transform part in whole.GetComponentsInChildren<UnityEngine.Transform>(true))
            {
                part.gameObject.layer = layer;
            }
        }
    }
}
