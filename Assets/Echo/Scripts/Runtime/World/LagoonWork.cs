using System;

namespace Echo.World
{
    /// <summary>
    /// Engine-independent rules of the lagoon's sluice: two wheels, far apart. Each turns while somebody stays at it, holds a while,
    /// then runs back. With both home at once the water rises, once and for good.
    /// </summary>
    public sealed class LagoonWork
    {
        /// <summary>A wheel runs back at this share of the speed it was turned with.</summary>
        const float RunBack = 0.6f;

        readonly float _wheelTime, _riseTime;
        readonly float[] _turned, _left;
        float _risen;

        public LagoonWork(int wheels, float wheelTime, float riseTime)
        {
            _turned = new float[wheels];
            _left = new float[wheels];
            _wheelTime = Math.Max(0.01f, wheelTime);
            _riseTime = Math.Max(0.01f, riseTime);
        }

        /// <summary>How long a wheel stays where it is once nobody is at it (s).</summary>
        public float Hold { get; set; }

        /// <summary>The water stops rising while this is set: somebody down there still has to climb out.</summary>
        public bool Waits { get; set; }

        /// <summary>Both wheels were home at once.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>0 low, 1 high; it starts and ends slowly.</summary>
        public float Level => _risen * _risen * (3f - 2f * _risen);
        public bool IsHigh => _risen >= 1f;

        /// <summary>0 to 1.</summary>
        public float Turned(int wheel) => _turned[wheel];

        /// <param name="held">For each wheel, whether as many are at it as it takes to turn it.</param>
        /// <param name="kept">For each wheel, whether somebody at least keeps it where it is.</param>
        /// <returns>True on the tick the sluice opens.</returns>
        public bool Tick(float deltaTime, bool[] held, bool[] kept = null)
        {
            if (IsOpen)
            {
                _risen = Waits ? _risen : Math.Min(1f, _risen + deltaTime / _riseTime);
                return false;
            }

            bool all = true;
            for (int i = 0; i < _turned.Length; i++)
            {
                if (held[i])
                {
                    _turned[i] = Math.Min(1f, _turned[i] + deltaTime / _wheelTime);
                    _left[i] = Hold;
                }
                else if (kept != null && kept[i])
                {
                    _left[i] = Hold;
                }
                else if (_left[i] > 0f)
                {
                    _left[i] -= deltaTime;
                }
                else
                {
                    _turned[i] = Math.Max(0f, _turned[i] - deltaTime / _wheelTime * RunBack);
                }

                all &= _turned[i] >= 1f;
            }

            IsOpen = all;
            return all;
        }

        /// <summary>Both wheels are home at once, whoever is at them. From now on it rises.</summary>
        public void Open()
        {
            IsOpen = true;
            for (int i = 0; i < _turned.Length; i++)
            {
                _turned[i] = 1f;
            }
        }

        /// <summary>High at once, for whoever begins further on.</summary>
        public void Flood()
        {
            IsOpen = true;
            _risen = 1f;
        }
    }
}
