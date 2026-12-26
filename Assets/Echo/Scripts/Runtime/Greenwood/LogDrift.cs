using System;

namespace Echo.Greenwood
{
    /// <summary>
    /// Engine-independent rules of the log pond: rafts drift down in lanes, every other lane half a gap behind, and nothing ever
    /// stops them. A raft carries one; under two it goes down.
    /// </summary>
    public sealed class LogDrift
    {
        readonly float _speed, _gap;

        /// <param name="perLane">Rafts in each lane.</param>
        /// <param name="gap">From one raft of a lane to the next (m).</param>
        public LogDrift(int perLane, float gap, float speed)
        {
            _gap = gap;
            Length = perLane * gap;
            _speed = Math.Max(0.01f, speed);
        }

        /// <summary>From a raft's beginning up the river until it is back there (m).</summary>
        public float Length { get; }

        /// <summary>How far everything has come since the beginning (m).</summary>
        public float Travel { get; private set; }

        /// <summary>How far down its lane a raft is (m).</summary>
        public float Along(int lane, int raft) => (Travel + raft * _gap + (lane % 2 == 0 ? 0f : _gap / 2f)) % Length;

        public void Tick(float deltaTime) => Travel = (Travel + _speed * deltaTime) % Length;

        /// <summary>How deep a raft lies after so much time, with so many on it: a little under one, further and further under two.</summary>
        /// <param name="dip">How far one presses it down (m).</param>
        /// <param name="sink">How far two do (m), and how long that takes them (s).</param>
        /// <param name="rise">How fast it comes up again, and goes down under one (m/s).</param>
        public static float Depth(float depth, int riders, float dip, float sink, float sinkTime, float rise, float deltaTime)
        {
            float wanted = riders > 1 ? sink : riders == 1 ? dip : 0f;
            float speed = riders > 1 ? sink / Math.Max(0.05f, sinkTime) : rise;
            float step = speed * deltaTime;
            return Math.Abs(wanted - depth) <= step ? wanted : depth + Math.Sign(wanted - depth) * step;
        }
    }
}
