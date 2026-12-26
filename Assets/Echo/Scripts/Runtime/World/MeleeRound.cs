namespace Echo.World
{
    public enum MeleePhase
    {
        /// <summary>Shield against shield. Nobody gets past.</summary>
        Locked,

        /// <summary>Both sides draw apart for the blow.</summary>
        Drawing,

        /// <summary>They crash together; it strikes on the step it begins.</summary>
        Clash,

        /// <summary>They have broken each other: the way is open.</summary>
        Broken,

        /// <summary>New fighters take shape. Still open.</summary>
        Forming,
    }

    /// <summary>
    /// One knot of remembered soldiers who fight each other in the way: some clashes, then they break and leave a gap for a
    /// moment. Blows from outside break them sooner. Plain logic; <see cref="MeleeKnot"/> shows it.
    /// </summary>
    public sealed class MeleeRound
    {
        readonly WarFrontConfig _config;

        /// <param name="ahead">How far into its first round it starts (s), so that several knots don't break together.</param>
        public MeleeRound(WarFrontConfig config, float ahead)
        {
            _config = config;
            const float step = 0.05f;
            for (float t = 0f; t < ahead; t += step)
            {
                Tick(step, true);
            }
        }

        public MeleePhase Phase { get; private set; }

        /// <summary>Seconds into the phase.</summary>
        public float Age { get; private set; }

        /// <summary>Clashes in this round.</summary>
        public int Clashes { get; private set; }

        /// <summary>Blows from outside in this round.</summary>
        public int Blows { get; private set; }

        public bool Solid => Phase != MeleePhase.Broken && Phase != MeleePhase.Forming;

        /// <param name="clear">Nobody stands in the gap.</param>
        /// <returns>True on the step on which a new phase begins.</returns>
        public bool Tick(float deltaTime, bool clear)
        {
            Age += deltaTime;
            switch (Phase)
            {
                case MeleePhase.Locked when Age >= _config.LockTime:
                    return Enter(MeleePhase.Drawing);
                case MeleePhase.Drawing when Age >= _config.SwingTime:
                    Clashes++;
                    return Enter(MeleePhase.Clash);
                case MeleePhase.Clash when Age >= _config.ClashTime:
                    return Enter(Clashes >= _config.Clashes ? MeleePhase.Broken : MeleePhase.Locked);
                case MeleePhase.Broken when Age >= _config.OpenTime:
                    return Enter(MeleePhase.Forming);
                case MeleePhase.Forming when Age >= _config.FormTime && clear:
                    Clashes = 0;
                    Blows = 0;
                    return Enter(MeleePhase.Locked);
                default:
                    return false;
            }
        }

        /// <summary>A blow from outside. True if it broke them.</summary>
        public bool Strike()
        {
            return Solid && ++Blows >= _config.BlowsToBreak && Break();
        }

        /// <summary>They come apart now. False if they already had.</summary>
        public bool Break() => Solid && Enter(MeleePhase.Broken);

        bool Enter(MeleePhase phase)
        {
            Phase = phase;
            Age = 0f;
            return true;
        }
    }
}
