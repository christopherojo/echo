namespace Echo.World
{
    public enum CrownPiecePhase
    {
        Hidden,

        /// <summary>Its boss has just fallen; the word that says so has the screen.</summary>
        Waiting,

        /// <summary>Light gathers, it rises and settles.</summary>
        Rising,

        /// <summary>It hangs there until somebody comes.</summary>
        There,

        /// <summary>It closes to a light in somebody's hand.</summary>
        Going,

        Gone,
    }

    /// <summary>When a piece of the crown comes, when it can be taken, and when it is gone. No engine in it.</summary>
    public sealed class CrownPieceState
    {
        public const float GatherTime = 0.45f;
        public const float RiseTime = 1.5f;

        /// <summary>From here on it can be taken, before it has quite settled.</summary>
        public const float TakeFrom = 1f;

        public const float GoTime = 0.5f;

        float _delay;

        public CrownPiecePhase Phase { get; private set; }

        /// <summary>Since the phase began (s).</summary>
        public float Time { get; private set; }

        /// <summary>Since it began to rise (s).</summary>
        public float Age { get; private set; }

        public bool CanBeTaken => Phase == CrownPiecePhase.There || (Phase == CrownPiecePhase.Rising && Time >= TakeFrom);
        public bool IsSeen => Phase == CrownPiecePhase.Rising || Phase == CrownPiecePhase.There || Phase == CrownPiecePhase.Going;

        /// <param name="delay">At least this long after its boss fell (s).</param>
        public void Call(float delay)
        {
            _delay = delay;
            Enter(CrownPiecePhase.Waiting);
            Age = 0f;
        }

        /// <summary>It has come long ago, and nobody took it.</summary>
        public void Stand() => Enter(CrownPiecePhase.There);

        public void Hide() => Enter(CrownPiecePhase.Hidden);

        public void Take() => Enter(IsSeen ? CrownPiecePhase.Going : CrownPiecePhase.Gone);

        /// <param name="screenTaken">Something else is being told at this moment: it waits for its turn.</param>
        /// <returns>True when the phase has changed.</returns>
        public bool Tick(float deltaTime, bool screenTaken)
        {
            CrownPiecePhase before = Phase;
            Time += deltaTime;
            if (IsSeen)
            {
                Age += deltaTime;
            }

            switch (Phase)
            {
                case CrownPiecePhase.Waiting when Time >= _delay && !screenTaken:
                    Enter(CrownPiecePhase.Rising);
                    break;
                case CrownPiecePhase.Rising when Time >= RiseTime:
                    Enter(CrownPiecePhase.There);
                    break;
                case CrownPiecePhase.Going when Time >= GoTime:
                    Enter(CrownPiecePhase.Gone);
                    break;
            }

            return Phase != before;
        }

        /// <summary>How much of it is there, 0 to 1.</summary>
        public float Whole => Phase switch
        {
            CrownPiecePhase.Rising => Smooth((Time - GatherTime * 0.6f) / 0.5f),
            CrownPiecePhase.There => 1f,
            CrownPiecePhase.Going => 1f - Smooth(Time / (GoTime * 0.7f)),
            _ => 0f,
        };

        /// <summary>How strong its light is: there before the piece, and still there after it.</summary>
        public float Light => Phase switch
        {
            CrownPiecePhase.Rising => Smooth(Time / GatherTime),
            CrownPiecePhase.There => 1f,
            CrownPiecePhase.Going => 1f - Smooth((Time - GoTime * 0.5f) / (GoTime * 0.5f)),
            _ => 0f,
        };

        /// <summary>Its height: 0 on the ground, 1 where it hangs.</summary>
        /// <param name="leap">How far it goes beyond that on the way, as a share of it.</param>
        public float Height(float leap)
        {
            if (Phase != CrownPiecePhase.Rising)
            {
                return Phase == CrownPiecePhase.There || Phase == CrownPiecePhase.Going ? 1f : 0f;
            }

            float t = Clamp((Time - GatherTime * 0.5f) / (RiseTime - GatherTime * 0.5f));
            // Up fast, then down a little to where it stays.
            const float top = 0.45f;
            return t < top ? (1f + leap) * (1f - Square(1f - t / top)) : 1f + leap * (1f - Smooth((t - top) / (1f - top)));
        }

        void Enter(CrownPiecePhase phase)
        {
            Phase = phase;
            Time = 0f;
        }

        static float Clamp(float t) => t < 0f ? 0f : t > 1f ? 1f : t;

        static float Square(float t) => t * t;

        static float Smooth(float t)
        {
            t = Clamp(t);
            return t * t * (3f - 2f * t);
        }
    }
}
