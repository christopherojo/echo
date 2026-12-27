using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Something heavy on the ferry's deck.</summary>
    public readonly struct FerryWeight
    {
        /// <summary>Where it stands, from the middle of the deck (m).</summary>
        public readonly Vector2 At;

        /// <summary>So far it alone would make the deck lean if it stood at the very edge (degrees).</summary>
        public readonly float Degrees;

        public FerryWeight(Vector2 at, float degrees)
        {
            At = at;
            Degrees = degrees;
        }
    }

    /// <summary>
    /// How far a ferry leans, and which way. Every weight counts by how far out it stands. The deck follows slowly, like something
    /// big on water: it swings a little past where it wants to be, and has a limit. Engine-free but for its vectors.
    /// </summary>
    public sealed class FerryLean
    {
        // The finest step it is worked out in (s), so that a slow frame doesn't throw it about.
        const float Step = 1f / 120f;

        readonly Vector2 _half;
        readonly float _follow, _damping, _most;
        Vector2 _speed;

        /// <param name="half">Half the deck's length and width (m).</param>
        /// <param name="follow">It gets to where it wants to be in about this long (s).</param>
        /// <param name="damping">1: it never swings past. Less: it does.</param>
        /// <param name="most">It never leans further than this (degrees).</param>
        public FerryLean(Vector2 half, float follow, float damping, float most)
        {
            _half = half;
            _follow = Mathf.Max(0.05f, follow);
            _damping = damping;
            _most = most;
        }

        /// <summary>In degrees along the deck's two axes: x above nought, its eastern end is down; y above nought, its northern side.</summary>
        public Vector2 Angle { get; private set; }

        /// <summary>Where the weights on it want it to be (degrees).</summary>
        public Vector2 Wanted { get; private set; }

        /// <summary>How steep it is (degrees).</summary>
        public float Steepness => Angle.magnitude;

        /// <summary>The way down, or nothing when it is level.</summary>
        public Vector2 Downhill => Angle.sqrMagnitude > 1e-4f ? Angle.normalized : Vector2.zero;

        public void Reset(Vector2 angle = default)
        {
            Angle = Wanted = angle;
            _speed = Vector2.zero;
        }

        /// <summary>A blow on the deck: it begins to go down that way (degrees per second).</summary>
        public void Kick(Vector2 speed) => _speed += speed;

        /// <summary>Where so many weights would hold it, without its limit (degrees).</summary>
        public Vector2 Balance(IReadOnlyList<FerryWeight> weights)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < weights.Count; i++)
            {
                sum += new Vector2(weights[i].At.x / _half.x, weights[i].At.y / _half.y) * weights[i].Degrees;
            }

            return sum;
        }

        /// <param name="push">What else presses on it: somebody rocking it (degrees).</param>
        public void Tick(float deltaTime, IReadOnlyList<FerryWeight> weights, Vector2 push = default)
        {
            Wanted = Vector2.ClampMagnitude(Balance(weights) + push, _most);
            float pull = 3.2f / _follow;
            for (float left = Mathf.Min(deltaTime, 0.25f); left > 0f; left -= Step)
            {
                float dt = Mathf.Min(left, Step);
                _speed += ((Wanted - Angle) * (pull * pull) - _speed * (2f * _damping * pull)) * dt;
                Vector2 angle = Angle + _speed * dt;
                if (angle.magnitude > _most)
                {
                    // It is as far down as it goes: what drives it further is gone.
                    angle = angle.normalized * _most;
                    float further = Vector2.Dot(_speed, angle.normalized);
                    _speed -= angle.normalized * Mathf.Max(0f, further);
                }

                Angle = angle;
            }
        }
    }
}
