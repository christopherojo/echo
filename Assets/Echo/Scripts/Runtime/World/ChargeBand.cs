using UnityEngine;

namespace Echo.World
{
    public enum ChargePhase
    {
        /// <summary>Formed up at the start edge, spears down: harmless.</summary>
        Waiting,

        /// <summary>Spears raised before any motion: harmless.</summary>
        Warning,

        /// <summary>The formation sweeps across its strip: the only time it hits.</summary>
        Crossing,
    }

    /// <summary>
    /// One remembered formation charging across its own strip of the road on a fixed cycle (First War Front): wait,
    /// raise spears, then cross from one edge to the other. Engine-free so the timing can be tested.
    /// </summary>
    public sealed class ChargeBand
    {
        public ChargeBand(float z, float depth, float fromX, float toX, float delay, float cycle, float warning, float cross, float width)
        {
            Z = z;
            Depth = depth;
            FromX = fromX;
            ToX = toX;
            Delay = delay;
            Cycle = cycle;
            WarningTime = warning;
            CrossTime = cross;
            Width = width;
        }

        public float Z { get; }
        public float Depth { get; }
        public float FromX { get; }
        public float ToX { get; }
        public float Delay { get; }
        public float Cycle { get; }
        public float WarningTime { get; }
        public float CrossTime { get; }

        /// <summary>The formation's own size along X (m).</summary>
        public float Width { get; }

        /// <summary>Seconds into the current cycle (negative before the first, which starts after the delay).</summary>
        public float CycleTime(float time)
        {
            if (time < Delay)
            {
                return time - Delay;
            }

            return (time - Delay) % Cycle;
        }

        /// <summary>Which cycle (0, 1, ...); -1 before the first.</summary>
        public int CycleIndex(float time) => time < Delay ? -1 : Mathf.FloorToInt((time - Delay) / Cycle);

        public ChargePhase PhaseAt(float time)
        {
            float t = CycleTime(time);
            if (t < 0f || t >= WarningTime + CrossTime)
            {
                return ChargePhase.Waiting;
            }

            return t < WarningTime ? ChargePhase.Warning : ChargePhase.Crossing;
        }

        /// <summary>Centre X of the formation: at the start edge until it crosses, at the far edge after.</summary>
        public float FormationX(float time)
        {
            float t = CycleTime(time);
            if (t < WarningTime)
            {
                return FromX;
            }

            float progress = Mathf.Clamp01((t - WarningTime) / CrossTime);
            return Mathf.Lerp(FromX, ToX, progress);
        }

        /// <summary>Whether a player (radius) at <paramref name="position"/> is struck at this moment.</summary>
        public bool Strikes(float time, Vector3 position, float playerRadius)
        {
            if (PhaseAt(time) != ChargePhase.Crossing)
            {
                return false;
            }

            float halfWidth = Width * 0.5f + playerRadius;
            float halfDepth = Depth * 0.5f + playerRadius;
            return Mathf.Abs(position.x - FormationX(time)) <= halfWidth && Mathf.Abs(position.z - Z) <= halfDepth;
        }

        /// <summary>True when the position is clear of the whole strip (the safe ground between strips).</summary>
        public bool IsClearOf(Vector3 position, float playerRadius) => Mathf.Abs(position.z - Z) > Depth * 0.5f + playerRadius;
    }
}
