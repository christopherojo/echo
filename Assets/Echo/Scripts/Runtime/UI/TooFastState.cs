using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// What the sign for swinging too fast looks like at one moment: it is there from the press that came too soon until the sword takes
    /// one again, a ring runs down meanwhile, every further press shakes it, and at the end it turns gold for a moment. Plain C# for tests.
    /// </summary>
    public sealed class TooFastState
    {
        /// <summary>How long it takes to come, to stop shaking, to stay once the sword is ready, and to go (s).</summary>
        public const float Comes = 0.07f, Shakes = 0.32f, Stays = 0.35f, Goes = 0.22f;

        /// <summary>It is red for at least this long, or nobody would see why (s).</summary>
        public const float Least = 0.25f;

        float _whole, _since, _after;

        /// <summary>It is wanted: from the press until a moment after the sword is ready.</summary>
        public bool IsOn { get; private set; }

        /// <summary>A press does something again.</summary>
        public bool IsReady { get; private set; }

        public float Alpha { get; private set; }

        /// <summary>1 at a press, down to 0.</summary>
        public float Shake { get; private set; }

        /// <summary>How much of the wait is left, 1 to 0.</summary>
        public float Left { get; private set; }

        /// <summary>How many presses came too soon since it is there.</summary>
        public int InARow { get; private set; }

        /// <param name="wait">How long until a press does something again (s).</param>
        public void Press(float wait)
        {
            if (!IsOn || IsReady)
            {
                _whole = _since = 0f;
                InARow = 0;
            }

            IsOn = true;
            IsReady = false;
            _after = 0f;
            _whole = Mathf.Max(_whole, wait, Least);
            Left = Mathf.Clamp01(wait / _whole);
            Shake = 1f;
            InARow++;
        }

        /// <param name="wait">How long until a press does something again (s).</param>
        public void Tick(float deltaTime, float wait)
        {
            Shake = Mathf.MoveTowards(Shake, 0f, deltaTime / Shakes);
            _since += deltaTime;
            if (IsOn && !IsReady)
            {
                Left = Mathf.Clamp01(Mathf.Max(wait, Least - _since) / _whole);
                IsReady = Left <= 0f;
            }
            else if (IsOn)
            {
                _after += deltaTime;
                IsOn = _after < Stays;
            }

            Alpha = Mathf.MoveTowards(Alpha, IsOn ? 1f : 0f, deltaTime / (IsOn ? Comes : Goes));
        }

        /// <summary>Gone at once: whoever it hangs beside went down.</summary>
        public void Clear()
        {
            IsOn = IsReady = false;
            Alpha = Shake = Left = 0f;
        }
    }
}
