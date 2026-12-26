using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Archers who shoot across their own strip of the field, again and again: they rest, draw and let go, and the arrows fly
    /// level from one side to the other. Plain logic; <see cref="ArcherLine"/> shows it.
    /// </summary>
    public sealed class VolleyLane
    {
        float _before;

        /// <param name="wait">Before they draw for the first time (s).</param>
        public VolleyLane(float z, float depth, float fromX, float toX, float wait)
        {
            Z = z;
            Depth = depth;
            FromX = fromX;
            ToX = toX;
            ArrowX = _before = fromX;
            Rest = wait;
        }

        public float Z { get; }
        public float Depth { get; }
        public float FromX { get; }
        public float ToX { get; }

        /// <summary>1 toward greater X, -1 the other way.</summary>
        public float Way => Mathf.Sign(ToX - FromX);

        /// <summary>What is left of the rest (s).</summary>
        public float Rest { get; private set; }

        /// <summary>How long they have been drawing (s). 0 while they rest.</summary>
        public float Drawing { get; private set; }

        /// <summary>Counts the volleys; the first is 1.</summary>
        public int Volley { get; private set; }

        /// <summary>Since the last volley left (s).</summary>
        public float SinceLoosed { get; private set; } = float.MaxValue;

        public bool Flying { get; private set; }

        /// <summary>Where the arrows of this volley are.</summary>
        public float ArrowX { get; private set; }

        /// <summary>True on the step on which the arrows leave.</summary>
        public bool Tick(float deltaTime, float rest, float draw, float speed)
        {
            SinceLoosed = Mathf.Min(float.MaxValue, SinceLoosed + deltaTime);
            _before = ArrowX;
            if (Flying)
            {
                ArrowX = Mathf.MoveTowards(ArrowX, ToX, speed * deltaTime);
                Flying = !Mathf.Approximately(_before, ToX);
            }

            if (Rest > 0f)
            {
                Rest -= deltaTime;
                return false;
            }

            Drawing += deltaTime;
            // They wait with the bow drawn if the last arrows are still on their way.
            if (Drawing < draw || Flying)
            {
                return false;
            }

            Drawing = 0f;
            Rest = Math.Max(0.01f, rest);
            Volley++;
            SinceLoosed = 0f;
            Flying = true;
            ArrowX = _before = FromX;
            return true;
        }

        /// <summary>The arrows went through this place on the last step.</summary>
        public bool Passes(Vector3 at, float radius)
        {
            return Flying && !IsClearOf(at, radius)
                && at.x + radius >= Mathf.Min(_before, ArrowX) && at.x - radius <= Mathf.Max(_before, ArrowX);
        }

        /// <summary>Outside the strip they shoot along.</summary>
        public bool IsClearOf(Vector3 at, float radius) => Mathf.Abs(at.z - Z) > Depth * 0.5f + radius;
    }
}
