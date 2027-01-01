using System;

namespace Echo.Mile
{
    public enum SnatcherPhase
    {
        /// <summary>It lurks beside the way.</summary>
        Open,

        /// <summary>Somebody is between the roots: they are about to snap.</summary>
        Coiling,

        /// <summary>They have snapped and are about to snap again.</summary>
        Between,

        /// <summary>Done snapping; they draw back.</summary>
        Resting,

        /// <summary>They have an echo and hold on to it.</summary>
        Holding,

        /// <summary>They have let go of the way for good.</summary>
        Gone,
    }

    /// <summary>
    /// Roots that snap at whoever comes between them. Those of the lesson snap twice, quicker than one roll lasts, and keep the far end
    /// of their way barred until they have hold of an echo; those on the course snap once, and nothing is barred behind them.
    /// </summary>
    public sealed class SnatcherState
    {
        readonly int _snaps;
        readonly float _first;
        readonly float _between;
        readonly float _rests;
        readonly float _holds;
        int _left;
        float _time;

        /// <param name="first">From the step between them to the first snap (s).</param>
        /// <param name="between">From one snap to the next (s).</param>
        /// <param name="rests">Until they lurk again (s).</param>
        /// <param name="holds">So long do they hold on to an echo (s).</param>
        public SnatcherState(int snaps, float first, float between, float rests, float holds)
        {
            _snaps = Math.Max(1, snaps);
            _first = Math.Max(0f, first);
            _between = Math.Max(0f, between);
            _rests = Math.Max(0f, rests);
            _holds = Math.Max(0f, holds);
        }

        public SnatcherPhase Phase { get; private set; }

        /// <summary>They snapped on this step.</summary>
        public bool Bites { get; private set; }

        /// <summary>How long they still hold their echo (s).</summary>
        public float HoldLeft => Phase == SnatcherPhase.Holding ? Math.Max(0f, _time) : 0f;

        /// <summary>The roots at the far end lie across the way.</summary>
        public bool IsBarred => Phase != SnatcherPhase.Holding && Phase != SnatcherPhase.Gone;

        /// <param name="inside">Somebody living stands between them.</param>
        /// <param name="echo">An echo that somebody left behind stands there: it is caught first of all.</param>
        /// <returns>True at the moment they catch one.</returns>
        public bool Tick(float deltaTime, bool inside, bool echo)
        {
            Bites = false;
            if (Phase == SnatcherPhase.Gone)
            {
                return false;
            }

            _time -= deltaTime;
            if (Phase == SnatcherPhase.Holding)
            {
                // Nobody is shut in: as long as somebody is still on the way through they hold on.
                if (_time <= 0f && !inside)
                {
                    Begin(SnatcherPhase.Resting, _rests);
                }

                return false;
            }

            if (echo)
            {
                Begin(SnatcherPhase.Holding, _holds);
                return true;
            }

            switch (Phase)
            {
                case SnatcherPhase.Open when inside:
                    _left = _snaps;
                    Begin(SnatcherPhase.Coiling, _first);
                    break;
                case SnatcherPhase.Coiling when _time <= 0f:
                case SnatcherPhase.Between when _time <= 0f:
                    Bites = true;
                    _left--;
                    Begin(_left > 0 ? SnatcherPhase.Between : SnatcherPhase.Resting, _left > 0 ? _between : _rests);
                    break;
                case SnatcherPhase.Resting when _time <= 0f:
                    Phase = SnatcherPhase.Open;
                    break;
            }

            return false;
        }

        public void LetGo()
        {
            Phase = SnatcherPhase.Gone;
            Bites = false;
        }

        void Begin(SnatcherPhase phase, float time)
        {
            Phase = phase;
            _time = time;
        }
    }
}
