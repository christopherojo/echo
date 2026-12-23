using System;
using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Waves that run over a wide field from west to east, engine-free. Each catches a player once, as it passes them, unless
    /// their feet are above it: stand high, or jump it. The front is not a straight line; <see cref="Lag"/> says how it bends.
    /// </summary>
    public sealed class FieldTide
    {
        sealed class Wave
        {
            public int Number;
            public float X;
            public readonly HashSet<int> Struck = new HashSet<int>();
        }

        readonly SaltPansConfig _config;
        readonly Rect _field;
        readonly float _floor;
        readonly List<Wave> _waves = new List<Wave>();
        readonly List<int> _caught = new List<int>();
        int _sent;

        /// <param name="field">The waves' ground (x, z).</param>
        /// <param name="floor">The low ground's height.</param>
        public FieldTide(SaltPansConfig config, Rect field, float floor)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _field = field;
            _floor = floor;
        }

        public int Count => _waves.Count;

        /// <summary>Waves are numbered in the order they set out. The first in the list is the oldest.</summary>
        public int Number(int wave) => _waves[wave].Number;

        /// <summary>Until the next wave sets out (s).</summary>
        public float UntilNext { get; private set; }

        /// <summary>Where a wave's crest is at this <paramref name="z"/>.</summary>
        public float Crest(int wave, float z) => _waves[wave].X - Lag(z);

        /// <summary>How far the front hangs back here (m).</summary>
        public static float Lag(float z) => 1.6f * Mathf.Sin(z * 0.11f) + 0.7f * Mathf.Sin(z * 0.29f + 1f) + 0.25f * Mathf.Sin(z * 0.83f + 2f);

        /// <summary>1 while it runs; it stands up over the first metres and sinks over the last.</summary>
        public float Strength(int wave) =>
            Mathf.Clamp01(Mathf.Min(_waves[wave].X - _field.xMin, _field.xMax - _waves[wave].X) / _config.TideRise);

        /// <summary>From one wave to the next (s).</summary>
        /// <param name="seals">How many seals are broken.</param>
        public float Every(bool together, int seals) =>
            (together ? _config.TideEveryTogether : _config.TideEvery) * Mathf.Pow(_config.TideQuicken, seals);

        /// <summary>Moves the waves on; returns the ids of the players caught now.</summary>
        /// <param name="wanted">New waves set out only while this is true. Those under way run on.</param>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players, bool together, int seals, bool wanted)
        {
            _caught.Clear();
            UntilNext -= deltaTime;
            if (wanted && UntilNext <= 0f)
            {
                _waves.Add(new Wave { Number = _sent++, X = _field.xMin });
                UntilNext = Every(together, seals);
            }

            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                Wave wave = _waves[i];
                float before = wave.X;
                wave.X += _config.TideSpeed * deltaTime;
                float strength = Strength(i);
                foreach (BossTarget player in players)
                {
                    float at = player.Position.x + Lag(player.Position.z);
                    if (player.Alive && Within(player.Position) && at >= before - _config.TideHalfWidth && at <= wave.X + _config.TideHalfWidth
                        && player.Position.y - _floor < _config.TideHeight * strength && wave.Struck.Add(player.Id))
                    {
                        _caught.Add(player.Id);
                    }
                }

                if (wave.X >= _field.xMax)
                {
                    _waves.RemoveAt(i);
                }
            }

            return _caught;
        }

        /// <summary>Whether a wave is passing over this place now (feet here).</summary>
        public bool Covers(Vector3 feet)
        {
            for (int i = 0; i < _waves.Count; i++)
            {
                if (Within(feet) && Mathf.Abs(feet.x - Crest(i, feet.z)) <= _config.TideHalfWidth && feet.y - _floor < _config.TideHeight * Strength(i))
                {
                    return true;
                }
            }

            return false;
        }

        bool Within(Vector3 place) => place.z >= _field.yMin && place.z <= _field.yMax;
    }
}
