using System;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>One stone in the floor: trembles first, then rises or sinks to where it shall be. If somebody rests on a high one for too long, it goes down.</summary>
    public sealed class EndlessStoneMove
    {
        /// <summary>It starts and stops softly over this much of its way (m), but never slower than this share of its speed.</summary>
        const float Soft = 0.35f, Slowest = 0.25f;

        /// <summary>Who hops off for a moment is still resting there: it takes this many times as long to forget them as to notice them.</summary>
        const float Forgets = 0.5f;

        float _from;
        float _tremble;
        float _rested;

        public float Height { get; private set; }
        public float Target { get; private set; }
        public bool Trembles => _tremble > 0f;
        public bool IsStill => _tremble <= 0f && Mathf.Approximately(Height, Target);
        public bool Rises => Target > Height;

        public void GoTo(float height, float tremble)
        {
            height = Math.Max(0f, height);
            if (Mathf.Approximately(height, Target))
            {
                return;
            }

            Target = height;
            _from = Height;
            _tremble = tremble;
            _rested = 0f;
        }

        /// <returns>How far it has moved (m): up is more than 0.</returns>
        public float Tick(float deltaTime, float speed)
        {
            if (_tremble > 0f)
            {
                _tremble -= deltaTime;
                return 0f;
            }

            if (IsStill)
            {
                Height = Target;
                return 0f;
            }

            float edge = Math.Min(Math.Abs(Height - _from), Math.Abs(Target - Height)) / Soft;
            float before = Height;
            Height = Mathf.MoveTowards(Height, Target, speed * Mathf.Clamp(edge, Slowest, 1f) * deltaTime);
            return Height - before;
        }

        /// <param name="somebody">Somebody stands on it while there are foes who could not reach them.</param>
        /// <returns>True once it has been enough: it should go down now.</returns>
        public bool Rest(bool somebody, float deltaTime, float higherThan, float after)
        {
            if (Height < higherThan || !IsStill)
            {
                _rested = 0f;
                return false;
            }

            _rested = Math.Max(0f, _rested + (somebody ? deltaTime : -deltaTime * Forgets));
            return _rested >= after;
        }

        /// <summary>
        /// Out of the way of a stone that comes up beside them: how far somebody has to go so that they touch neither its side nor its edge.
        /// </summary>
        /// <param name="off">From the middle of the stone to them, on the ground (m).</param>
        /// <param name="half">Half its width either way (m).</param>
        /// <param name="room">So much room they need round their middle (m).</param>
        public static Vector2 Aside(Vector2 off, Vector2 half, float room)
        {
            var nearest = new Vector2(Mathf.Clamp(off.x, -half.x, half.x), Mathf.Clamp(off.y, -half.y, half.y));
            Vector2 way = off - nearest;
            float far = way.magnitude;
            if (far >= room)
            {
                return Vector2.zero;
            }

            if (far > 1e-4f)
            {
                return way / far * (room - far);
            }

            // Over the corner of a round one, where there is no stone: straight out over the nearest side.
            float outX = half.x + room - Math.Abs(off.x), outY = half.y + room - Math.Abs(off.y);
            return outX < outY ? new Vector2(off.x < 0f ? -outX : outX, 0f) : new Vector2(0f, off.y < 0f ? -outY : outY);
        }
    }
}
