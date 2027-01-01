using System;

namespace Echo.Mile
{
    public enum LampStep
    {
        None,

        /// <summary>Another one burns.</summary>
        Lit,

        /// <summary>Somebody stepped out: all of them are dark again.</summary>
        Out,

        /// <summary>The gate drops.</summary>
        Go,
    }

    /// <summary>The three lamps over the start: they light one after the other while everybody stands in the gate, and then it drops.</summary>
    public sealed class StartLamps
    {
        public const int Count = 3;

        readonly float _every;
        float _time;

        /// <param name="every">From one lamp to the next, and from the last to the start (s).</param>
        public StartLamps(float every)
        {
            _every = Math.Max(0.05f, every);
        }

        public int Lit { get; private set; }

        /// <param name="everybody">All who can run stand in the gate, and nobody is still on the course.</param>
        public LampStep Tick(float deltaTime, bool everybody)
        {
            if (!everybody)
            {
                bool burned = Lit > 0;
                Reset();
                return burned ? LampStep.Out : LampStep.None;
            }

            _time += deltaTime;
            if (_time < _every)
            {
                return LampStep.None;
            }

            _time -= _every;
            if (Lit < Count)
            {
                Lit++;
                return LampStep.Lit;
            }

            Reset();
            return LampStep.Go;
        }

        public void Reset()
        {
            Lit = 0;
            _time = 0f;
        }
    }
}
