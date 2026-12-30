using System;

namespace Echo.Arena
{
    /// <summary>How far a party got in the endless arena.</summary>
    [Serializable]
    public struct ArenaRecord
    {
        public int Wave;
        public int Foes;
        public int Bosses;

        public ArenaRecord(int wave, int foes, int bosses)
        {
            Wave = wave;
            Foes = foes;
            Bosses = bosses;
        }

        public bool IsNone => Wave <= 0;

        /// <summary>A later wave is better; in the same wave whoever has beaten more foes.</summary>
        public bool IsBetterThan(ArenaRecord other) => Wave > other.Wave || Wave == other.Wave && Foes > other.Foes;
    }
}
