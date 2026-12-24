using System.Collections.Generic;

namespace Echo.Session
{
    /// <summary>What the page between two stages compares, in its order.</summary>
    public enum StageFeat
    {
        Dealt,
        Taken,
        Beaten,
        Falls,
        Helped,
        Hares,
    }

    /// <summary>The numbers of a stage side by side: the rows of the comparison page, and who comes out ahead.</summary>
    public sealed class StageComparison
    {
        public readonly struct Row
        {
            public Row(StageFeat feat, int left, int right, int better)
            {
                Feat = feat;
                Left = left;
                Right = right;
                Better = better;
            }

            public StageFeat Feat { get; }
            public int Left { get; }
            public int Right { get; }

            /// <summary>0 for the left, 1 for the right, -1 if neither is better.</summary>
            public int Better { get; }

            public int Of(int side) => side == 0 ? Left : Right;

            /// <summary>How long that side's bar is, against the longer of the two.</summary>
            public float Share(int side) => Left == 0 && Right == 0 ? 0f : Of(side) / (float)System.Math.Max(Left, Right);
        }

        readonly List<Row> _rows = new List<Row>();

        public StageComparison(StageStatsSnapshot snapshot)
        {
            Two = snapshot.TwoPlayers;
            Left = 0;
            if (!Two)
            {
                for (int i = 0; i < snapshot.Players.Length; i++)
                {
                    if (snapshot.Players[i].Participated)
                    {
                        Left = i;
                        break;
                    }
                }
            }

            Add(snapshot, StageFeat.Dealt, player => player.DamageDone, false);
            Add(snapshot, StageFeat.Taken, player => player.DamageTaken, true);
            Add(snapshot, StageFeat.Beaten, player => player.EnemiesBeaten, false);
            Add(snapshot, StageFeat.Falls, player => player.TimesDown, true);
            if (Two)
            {
                // Alone there is nobody to help up.
                Add(snapshot, StageFeat.Helped, player => player.PartnersHelpedUp, false);
            }

            Add(snapshot, StageFeat.Hares, player => player.GoldenHares, false);
        }

        public bool Two { get; }

        /// <summary>The player on the left side (the only one, alone).</summary>
        public int Left { get; }

        public IReadOnlyList<Row> Rows => _rows;

        /// <summary>Whether that side is better in as many rows as the other, or more.</summary>
        public bool Ahead(int side)
        {
            int lead = 0;
            foreach (Row row in _rows)
            {
                lead += row.Better < 0 ? 0 : row.Better == side ? 1 : -1;
            }

            return lead >= 0;
        }

        void Add(StageStatsSnapshot snapshot, StageFeat feat, System.Func<PlayerStageStats, int> of, bool lowerIsBetter)
        {
            int left = snapshot.Players.Length > Left ? of(snapshot.Players[Left]) : 0;
            int right = Two ? of(snapshot.Players[1]) : 0;
            _rows.Add(new Row(feat, left, right, snapshot.Leader(of, lowerIsBetter)));
        }
    }
}
