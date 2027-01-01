using System;

namespace Echo.Mile
{
    public enum HammerPhase
    {
        /// <summary>Nobody stands on the plate.</summary>
        Hanging,

        /// <summary>Both swing back: the warning.</summary>
        Raising,

        /// <summary>They have struck, and nobody held both.</summary>
        Down,

        /// <summary>Both were held: they stay up.</summary>
        Held,
    }

    /// <summary>Two hammers that swing at the same moment from two sides at whoever stands on the plate between them.</summary>
    public sealed class HammerState
    {
        readonly float _raises;
        readonly float _rests;
        float _time;

        /// <param name="raises">From the first move to the blow (s).</param>
        /// <param name="rests">After a blow that wasn't held (s).</param>
        public HammerState(float raises, float rests)
        {
            _raises = Math.Max(0.1f, raises);
            _rests = Math.Max(0f, rests);
        }

        public HammerPhase Phase { get; private set; }

        /// <summary>They strike on this step; <see cref="Land"/> says what came of it.</summary>
        public bool Strikes { get; private set; }

        /// <summary>Until they strike (s); 0 when no blow is on its way.</summary>
        public float TimeToBlow => Phase == HammerPhase.Raising ? Math.Max(0f, _raises - _time) : 0f;

        /// <summary>How far they have swung back, 0 to 1.</summary>
        public float Raised => Phase == HammerPhase.Raising ? Math.Min(1f, _time / _raises) : Phase == HammerPhase.Held ? 1f : 0f;

        public float Since => _time;

        /// <param name="somebody">Somebody living stands on the plate.</param>
        public void Tick(float deltaTime, bool somebody)
        {
            Strikes = false;
            _time += deltaTime;
            switch (Phase)
            {
                case HammerPhase.Hanging when somebody:
                    Begin(HammerPhase.Raising);
                    break;
                case HammerPhase.Raising when _time >= _raises:
                    Strikes = true;
                    Begin(HammerPhase.Down);
                    break;
                case HammerPhase.Down when _time >= _rests:
                    Begin(HammerPhase.Hanging);
                    break;
            }
        }

        /// <param name="own">One player held one of them with their own blade.</param>
        /// <param name="echo">And their echo held the other.</param>
        /// <returns>True if that was it.</returns>
        public bool Land(bool own, bool echo)
        {
            if (!own || !echo || Phase == HammerPhase.Held)
            {
                return false;
            }

            Hold();
            return true;
        }

        public void Hold()
        {
            Strikes = false;
            Begin(HammerPhase.Held);
        }

        void Begin(HammerPhase phase)
        {
            Phase = phase;
            _time = 0f;
        }
    }
}
