using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// The recent sword positions a swing trail is drawn from: when to record them, how long they last, and the ribbon
    /// they make, smoothed between samples so a fast cut still draws a round arc.
    /// </summary>
    public sealed class SwordTrailBuffer
    {
        /// <summary>The trail starts this long before a swing's hitbox goes live, as the blade speeds up (s).</summary>
        public const float Lead = 0.04f;

        /// <summary>And keeps drawing this long after it ends, through the follow-through (s).</summary>
        public const float Tail = 0.05f;

        /// <summary>Ribbon points drawn per recorded sample.</summary>
        public const int Subdivisions = 4;

        readonly List<(Vector3 basePoint, Vector3 tip, float time)> _samples = new List<(Vector3, Vector3, float)>();
        readonly float _lifetime;

        public SwordTrailBuffer(float lifetime)
        {
            _lifetime = lifetime;
        }

        public int Count => _samples.Count;

        /// <summary>
        /// Whether the sword should be leaving a trail: around a swing's cut, and for a plunge from its swing in the
        /// hang, through the dive, to the landing.
        /// </summary>
        public static bool ShouldEmit(ComboState combo)
        {
            AttackStep step = combo.CurrentStep;
            if (step == null || combo.IsCharging || combo.Phase == AttackPhase.None)
            {
                return false;
            }

            if (combo.Kind == AttackKind.AerialHeavy)
            {
                return combo.Phase != AttackPhase.Recovery && combo.Elapsed >= step.Startup * 0.45f;
            }

            return combo.Elapsed >= step.Startup - Lead && combo.Elapsed <= step.ActiveEnd + Tail;
        }

        public void Add(Vector3 basePoint, Vector3 tip, float time)
        {
            _samples.Add((basePoint, tip, time));
        }

        /// <summary>Forgets samples older than the lifetime.</summary>
        public void Prune(float now)
        {
            int old = 0;
            while (old < _samples.Count && now - _samples[old].time >= _lifetime)
            {
                old++;
            }

            _samples.RemoveRange(0, old);
        }

        public void Clear()
        {
            _samples.Clear();
        }

        /// <summary>
        /// Fills the ribbon: a base and a tip point per row, oldest first, with each row's alpha (1 fresh, 0 at the
        /// end of its life). Returns the number of rows.
        /// </summary>
        public int Build(float now, List<Vector3> bases, List<Vector3> tips, List<float> alphas)
        {
            bases.Clear();
            tips.Clear();
            alphas.Clear();
            for (int i = 0; i < _samples.Count; i++)
            {
                int steps = i == _samples.Count - 1 ? 1 : Subdivisions;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)Subdivisions;
                    bases.Add(Spline(i, t, true));
                    tips.Add(Spline(i, t, false));
                    float time = i == _samples.Count - 1 ? _samples[i].time : Mathf.Lerp(_samples[i].time, _samples[i + 1].time, t);
                    alphas.Add(Mathf.Clamp01(1f - (now - time) / _lifetime));
                }
            }

            return bases.Count;
        }

        /// <summary>Catmull-Rom between sample i and i + 1.</summary>
        Vector3 Spline(int i, float t, bool basePoint)
        {
            Vector3 P(int k)
            {
                k = Mathf.Clamp(k, 0, _samples.Count - 1);
                return basePoint ? _samples[k].basePoint : _samples[k].tip;
            }

            Vector3 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }
    }
}
