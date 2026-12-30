using System;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// How far a bridge has been hauled out by a winch with one lever. Every blow brings the same part of it, and while that is on
    /// its way the lever is down and takes no other. What has come out stays out. Engine-free for tests.
    /// </summary>
    public sealed class BridgeHaul
    {
        readonly float _haulTime;

        /// <param name="needed">So many blows bring all of it.</param>
        /// <param name="haulTime">One blow's part takes so long (s).</param>
        public BridgeHaul(int needed, float haulTime)
        {
            Needed = Mathf.Max(1, needed);
            _haulTime = haulTime > 0f ? haulTime : throw new ArgumentOutOfRangeException(nameof(haulTime));
        }

        public int Needed { get; }

        /// <summary>Blows that counted.</summary>
        public int Strokes { get; private set; }

        /// <summary>0: none of it is out. 1: all of it.</summary>
        public float Out { get; private set; }

        /// <summary>Part of it is on its way.</summary>
        public bool IsMoving => Out < (float)Strokes / Needed;

        /// <summary>No blow is missing any more.</summary>
        public bool IsHauled => Strokes >= Needed;

        /// <summary>It lies there from end to end.</summary>
        public bool IsOut => IsHauled && !IsMoving;

        /// <summary>The lever is up and there is something left to bring.</summary>
        public bool CanStrike => !IsHauled && !IsMoving;

        /// <summary>A blow on the lever. True if it counted.</summary>
        public bool Strike()
        {
            if (!CanStrike)
            {
                return false;
            }

            Strokes++;
            return true;
        }

        /// <summary>All that is missing comes now, one part after the other.</summary>
        public void HaulAll() => Strokes = Needed;

        /// <summary>That much of it was brought long ago.</summary>
        public void Finish(int strokes)
        {
            Strokes = Mathf.Clamp(strokes, Strokes, Needed);
            Out = (float)Strokes / Needed;
        }

        public void Tick(float deltaTime) => Out = Mathf.MoveTowards(Out, (float)Strokes / Needed, deltaTime / (_haulTime * Needed));

        /// <summary>How far the planks of this row have come (0 to 1); one row after the other, from the near end.</summary>
        public float Row(int row, int rows) => Mathf.Clamp01(Out * rows - row);

        /// <summary>So many rows lie where they belong and carry somebody.</summary>
        public int RowsLying(int rows) => Mathf.Min(rows, Mathf.FloorToInt(Out * rows + 0.0001f));
    }
}
