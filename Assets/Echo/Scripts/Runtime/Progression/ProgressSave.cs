namespace Echo.Progression
{
    /// <summary>How far the party had grown at one moment: level, memory and everyone's choices.</summary>
    public sealed class ProgressSave
    {
        public ProgressSave(int level, int memory, int totalMemory, int[][] picks)
        {
            Level = level;
            Memory = memory;
            TotalMemory = totalMemory;
            Picks = picks ?? new int[0][];
        }

        public int Level { get; }
        public int Memory { get; }
        public int TotalMemory { get; }

        /// <summary>For each player, how often each upgrade was chosen.</summary>
        public int[][] Picks { get; }
    }
}
