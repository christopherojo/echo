using UnityEngine;

namespace Echo.World
{
    public enum LavaPhase
    {
        /// <summary>Low in the lake, heaving a little.</summary>
        Rest,

        /// <summary>It climbs.</summary>
        Swell,

        /// <summary>It stands high and spits its first drops to where it will come down.</summary>
        Spit,

        /// <summary>What was in it is in the air, and it sinks.</summary>
        Throw,
    }

    /// <summary>
    /// One column of metal in Ashforge's lake, engine-free: it climbs, a few drops fall ahead of it, and after them comes the rest.
    /// It only climbs while there is somebody to climb for, and never again once the field's main has cooled the channels for good.
    /// </summary>
    public sealed class LavaColumn
    {
        /// <summary>How high it stands while it rests, and how far it heaves (shares of its full height).</summary>
        const float Low = 0.15f, Heave = 0.1f, HeavePace = 1.3f;

        /// <summary>It sinks in this share of the throw's time, and climbs back to its rest this fast (a second).</summary>
        const float SinkShare = 0.75f, Settle = 0.3f;

        readonly AshforgeConfig _config;
        readonly float _offset;
        float _age;
        float _from;

        /// <param name="offset">Its first climb comes this much later (s), so that no two go together.</param>
        public LavaColumn(AshforgeConfig config, float offset)
        {
            _config = config;
            _offset = offset;
            PhaseTime = -offset;
            Height = Low;
        }

        public LavaPhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>0 sunk, 1 as high as it gets.</summary>
        public float Height { get; private set; }

        /// <summary>Set by the last tick, for that tick only: it began to climb, its first drops flew, it threw the rest, and that came down.</summary>
        public bool Climbs { get; private set; }
        public bool Spits { get; private set; }
        public bool Throws { get; private set; }
        public bool Lands { get; private set; }

        /// <summary>Two play: it rests less.</summary>
        public bool Together { get; set; }

        /// <param name="wanted">Somebody is near where it can come down.</param>
        /// <param name="calm">The lake has been tamed.</param>
        public void Tick(float dt, bool wanted, bool calm)
        {
            Climbs = Spits = Throws = Lands = false;
            _age += dt;
            PhaseTime += dt;
            switch (Phase)
            {
                case LavaPhase.Rest:
                    float low = calm ? Low * 0.5f : Low + Heave * Mathf.Sin((_age + _offset) * HeavePace);
                    Height = Mathf.MoveTowards(Height, low, Settle * dt);
                    if (wanted && !calm && PhaseTime >= (Together ? _config.ColumnRest : _config.ColumnRestAlone))
                    {
                        _from = Height;
                        Climbs = true;
                        Enter(LavaPhase.Swell);
                    }

                    break;
                case LavaPhase.Swell:
                    Height = Mathf.Lerp(_from, 1f, Mathf.SmoothStep(0f, 1f, PhaseTime / _config.ColumnSwell));
                    if (PhaseTime >= _config.ColumnSwell)
                    {
                        Spits = true;
                        Enter(LavaPhase.Spit);
                    }

                    break;
                case LavaPhase.Spit:
                    // It trembles, and more so the nearer it is.
                    float near = Mathf.Clamp01(PhaseTime / SpitTime);
                    Height = 1f + 0.05f * near * Mathf.Sin(_age * 34f);
                    if (PhaseTime >= SpitTime)
                    {
                        Throws = true;
                        Enter(LavaPhase.Throw);
                    }

                    break;
                case LavaPhase.Throw:
                    float sunk = Mathf.Clamp01(PhaseTime / (_config.ColumnFlight * SinkShare));
                    Height = Mathf.Lerp(1f, 0.02f, sunk * sunk);
                    if (PhaseTime >= _config.ColumnFlight)
                    {
                        Lands = true;
                        Enter(LavaPhase.Rest);
                    }

                    break;
            }
        }

        /// <summary>From the first drops' flight until it throws: they lie there for <see cref="AshforgeConfig.ColumnWarning"/>, the rest's flight included.</summary>
        float SpitTime => Mathf.Max(0.1f, _config.ColumnDropFlight + _config.ColumnWarning - _config.ColumnFlight);

        void Enter(LavaPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }
    }
}
