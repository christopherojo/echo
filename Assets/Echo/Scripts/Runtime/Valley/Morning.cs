using System.Collections.Generic;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// The valley's last morning: homes come to rest in any order, and each gives back a stretch of the bridge, always the next one,
    /// and the colour of its own slope. Shares run from 0 to 1.
    /// </summary>
    public sealed class Morning
    {
        readonly ValleyConfig _config;
        readonly int _homes, _archesEach;
        readonly List<int> _order = new List<int>();
        readonly List<float> _since = new List<float>();

        public Morning(ValleyConfig config, int homes, int arches)
        {
            _config = config;
            _homes = homes;
            _archesEach = arches / homes;
        }

        public int AtRest => _order.Count;
        public bool Finished => _order.Count == _homes;
        public bool IsAtRest(int home) => _order.Contains(home);

        /// <summary>When its arches begin to rise after the home has what it needs (s).</summary>
        public float ArchesFrom => _config.FinishTime + _config.StreamTime;

        /// <summary>False if it already was.</summary>
        public bool Rest(int home)
        {
            if (_order.Contains(home))
            {
                return false;
            }

            _order.Add(home);
            _since.Add(0f);
            return true;
        }

        /// <summary>As if this home had had what it needs for a long time.</summary>
        public void Settle(int home)
        {
            if (Rest(home))
            {
                _since[_since.Count - 1] = 3600f;
            }
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < _since.Count; i++)
            {
                _since[i] += dt;
            }
        }

        /// <summary>How long ago this home got what it needed (s); below 0: not yet.</summary>
        public float Since(int home)
        {
            int i = _order.IndexOf(home);
            return i < 0 ? -1f : _since[i];
        }

        /// <summary>Which stretch of the bridge this home gives: 0 is the nearest. -1: none yet.</summary>
        public int Stretch(int home) => _order.IndexOf(home);

        /// <summary>How far this arch has risen.</summary>
        public float Arch(int arch)
        {
            int stretch = arch / _archesEach;
            return stretch >= _since.Count ? 0f : Mathf.Clamp01((_since[stretch] - ArchesFrom - arch % _archesEach * _config.ArchGap) / _config.ArchTime);
        }

        /// <summary>How far the haze has gone from this home's slope.</summary>
        public float Clear(int home) => Mathf.Clamp01(Since(home) / _config.ClearTime);

        /// <summary>The kite's way up: 1 for each home.</summary>
        public float Kite
        {
            get
            {
                float sum = 0f;
                foreach (float since in _since)
                {
                    sum += Mathf.SmoothStep(0f, 1f, (since - _config.FinishTime) / 2.5f);
                }

                return sum;
            }
        }
    }
}
