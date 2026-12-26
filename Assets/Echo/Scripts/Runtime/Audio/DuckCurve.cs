using System;

namespace Echo.Audio
{
    /// <summary>
    /// Steps back for a moment and comes again: down to the depth of a <see cref="DuckShape"/>, held, and back. A deeper moment takes over
    /// from a shallower one; a shallower one never lifts what a deeper one holds down.
    /// </summary>
    public sealed class DuckCurve
    {
        DuckShape _shape;
        float _down;
        float _hold;
        bool _held;

        /// <summary>What is left: 1 all, 0 nothing.</summary>
        public float Gain => 1f - _down;

        public void Press(in DuckShape shape)
        {
            if (shape.Depth <= 0f || shape.Depth < (_held ? _shape.Depth : _down))
            {
                return;
            }

            _shape = shape;
            _hold = shape.Attack + shape.Hold;
            _held = true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || _down <= 0f && !_held)
            {
                return;
            }

            if (_held)
            {
                float step = _shape.Attack > 0f ? _shape.Depth * deltaTime / _shape.Attack : 1f;
                _down = Math.Min(Math.Max(_down, _shape.Depth), _down + step);
                _hold -= deltaTime;
                _held = _hold > 0f;
                return;
            }

            _down = _shape.Release > 0f ? Math.Max(0f, _down - _shape.Depth * deltaTime / _shape.Release) : 0f;
        }
    }
}
