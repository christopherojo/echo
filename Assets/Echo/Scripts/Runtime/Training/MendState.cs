using UnityEngine;

namespace Echo.Training
{
    /// <summary>Something to practise on: it takes the right blow, is broken for a while, and is whole again by itself.</summary>
    public sealed class MendState
    {
        const float NudgeTime = 0.45f, NudgeSwings = 2f;

        readonly float _after;
        float _sinceNudge = float.PositiveInfinity;

        /// <param name="after">So long does it stay broken (s).</param>
        public MendState(float after)
        {
            _after = Mathf.Max(0.05f, after);
        }

        public bool IsWhole { get; private set; } = true;

        /// <summary>How often it was broken.</summary>
        public int Times { get; private set; }

        /// <summary>Since it broke, or since it was whole again (s).</summary>
        public float Since { get; private set; } = 3600f;

        /// <summary>How far a wrong blow has it swung just now, from -1 to 1; it dies away.</summary>
        public float Nudge
        {
            get
            {
                float t = _sinceNudge / NudgeTime;
                return t >= 1f ? 0f : Mathf.Sin(t * NudgeSwings * 2f * Mathf.PI) * (1f - t) * (1f - t);
            }
        }

        /// <summary>False if it is broken already.</summary>
        public bool Break()
        {
            if (!IsWhole)
            {
                return false;
            }

            IsWhole = false;
            Since = 0f;
            Times++;
            return true;
        }

        /// <summary>Another blow than the one it wants.</summary>
        public void Refuse() => _sinceNudge = 0f;

        /// <param name="inTheWay">Somebody stands where it will be: it waits for them to go.</param>
        /// <returns>True at the moment it is whole again.</returns>
        public bool Tick(float deltaTime, bool inTheWay = false)
        {
            _sinceNudge += deltaTime;
            Since += deltaTime;
            if (IsWhole || Since < _after || inTheWay)
            {
                return false;
            }

            IsWhole = true;
            Since = 0f;
            return true;
        }
    }
}
