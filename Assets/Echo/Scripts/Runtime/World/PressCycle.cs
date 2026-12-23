using UnityEngine;

namespace Echo.World
{
    public enum PressPhase
    {
        Up,

        /// <summary>About to fall.</summary>
        Shiver,
        Falling,
        Down,
        Rising,
    }

    /// <summary>One press of the press walk, engine-free: up, a shiver, a blow, a rest on its bed, and up again.</summary>
    public sealed class PressCycle
    {
        readonly AshforgeConfig _config;
        float _time;

        /// <param name="share">Where in its round it begins (0-1), so that a row of them falls one after another.</param>
        public PressCycle(AshforgeConfig config, float share)
        {
            _config = config;
            Period = config.PressPeriod;
            _time = Mathf.Repeat(share, 1f) * Period;
        }

        /// <summary>From one blow to the next (s).</summary>
        public float Period { get; private set; }

        public PressPhase Phase { get; private set; }

        /// <summary>1 is up, 0 is on its bed.</summary>
        public float Height { get; private set; } = 1f;

        /// <summary>What it needs of each round to fall and rise again (s).</summary>
        float Moving => _config.PressShiver + _config.PressFall + _config.PressRest + _config.PressRise;

        /// <summary>Seconds until it next strikes.</summary>
        public float TimeToBlow => Mathf.Repeat(Period - Moving + _config.PressShiver + _config.PressFall - _time, Period);

        /// <summary>It keeps its place in the round.</summary>
        public void SetPeriod(float period)
        {
            _time *= period / Period;
            Period = period;
        }

        /// <returns>True in the tick in which it strikes its bed.</returns>
        public bool Tick(float deltaTime)
        {
            float before = TimeToBlow;
            _time = Mathf.Repeat(_time + deltaTime, Period);
            float t = _time - (Period - Moving);
            if (t < 0f)
            {
                Set(PressPhase.Up, 1f);
            }
            else if (t < _config.PressShiver)
            {
                Set(PressPhase.Shiver, 1f);
            }
            else if (t < _config.PressShiver + _config.PressFall)
            {
                float fallen = (t - _config.PressShiver) / _config.PressFall;
                Set(PressPhase.Falling, 1f - fallen * fallen);
            }
            else if (t < Moving - _config.PressRise)
            {
                Set(PressPhase.Down, 0f);
            }
            else
            {
                Set(PressPhase.Rising, Mathf.SmoothStep(0f, 1f, (t - Moving + _config.PressRise) / _config.PressRise));
            }

            return before > 0f && before <= deltaTime;
        }

        void Set(PressPhase phase, float height)
        {
            Phase = phase;
            Height = height;
        }
    }
}
