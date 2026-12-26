using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>
    /// How the journey begins, in plain C#: the fog gathers into a figure, the figure stands up, the fog draws back. From the
    /// moment they stand the players walk by themselves; a press of any button brings that moment at once.
    /// </summary>
    public sealed class WakingClock
    {
        readonly float _gather;
        readonly float _rise;
        readonly float _clear;
        readonly float _hurry;
        float _time;
        float _clearedFrom = -1f;
        float _clearingTime;

        /// <param name="gather">Until the figure is whole (s).</param>
        /// <param name="rise">Until it stands, after that (s).</param>
        /// <param name="clear">How long the fog takes to draw back once they stand (s).</param>
        /// <param name="hurry">The same, when somebody pressed a button (s).</param>
        public WakingClock(float gather, float rise, float clear, float hurry)
        {
            _gather = Mathf.Max(0.01f, gather);
            _rise = Mathf.Max(0.01f, rise);
            _clear = Mathf.Max(0.01f, clear);
            _hurry = Mathf.Max(0.01f, hurry);
            _clearingTime = _clear;
        }

        /// <summary>They still kneel or are getting up: nobody walks yet.</summary>
        public bool Holding => _time < _gather + _rise;

        public bool Rising => Holding && _time >= _gather;

        /// <summary>How far they have got up, 0 to 1.</summary>
        public float Risen => Mathf.Clamp01((_time - _gather) / _rise);

        /// <summary>How much of the figure is there, 0 to 1. Little for a while, then faster.</summary>
        public float Gathered
        {
            get
            {
                float t = Mathf.Clamp01(_time / _gather);
                return t * t * (3f - 2f * t);
            }
        }

        /// <summary>1 while the fog lies thick, 0 once it is gone.</summary>
        public float Fog
        {
            get
            {
                if (Holding)
                {
                    return 1f;
                }

                float t = Mathf.Clamp01((_time - _clearedFrom) / _clearingTime);
                return (1f - t) * (1f - t);
            }
        }

        public bool Over => !Holding && Fog <= 0f;

        /// <summary>True on the tick they came to stand, whether by themselves or because somebody was in a hurry.</summary>
        public bool StoodThisTick { get; private set; }

        public void Tick(float deltaTime)
        {
            StoodThisTick = false;
            bool held = Holding;
            _time += Mathf.Max(0f, deltaTime);
            if (held && !Holding)
            {
                Stand();
            }
        }

        /// <summary>Somebody won't wait: they stand now, and the fog hurries off.</summary>
        public void Skip()
        {
            if (!Holding)
            {
                return;
            }

            _time = _gather + _rise;
            _clearingTime = _hurry;
            Stand();
        }

        void Stand()
        {
            _clearedFrom = _time;
            StoodThisTick = true;
        }
    }
}
