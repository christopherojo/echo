using System;
using System.Collections.Generic;

namespace Echo.Arena
{
    /// <summary>What one wave of the endless arena brings, and how.</summary>
    public sealed class EndlessWave
    {
        public int Number;

        /// <summary>Its boss, by its place among the guests; -1: none.</summary>
        public int Boss = -1;

        /// <summary>The small foes, in the order in which they come.</summary>
        public IReadOnlyList<FoeList.Foe> Foes = Array.Empty<FoeList.Foe>();

        /// <summary>So many of them stand at the same time, and so many who strike from afar.</summary>
        public int AtOnce;
        public int Shooters;

        /// <summary>So many have to fall before the next follow, and those come this much later (s).</summary>
        public int FallenFirst = 2;
        public float Follow;

        /// <summary>How dense the fight is, as <see cref="Session.Difficulty.Pressure"/>: 0 to 2.</summary>
        public int Pressure;

        /// <summary>What each gives of its memory: together they give as much as those for two would.</summary>
        public float MemoryShare = 1f;

        public bool HasBoss => Boss >= 0;
    }
}
