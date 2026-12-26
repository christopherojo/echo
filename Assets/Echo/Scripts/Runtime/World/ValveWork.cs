using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Two valves that drain the pans. Two players have to hold both at once, and lose a little while one of them is let go;
    /// alone it is one after the other, and nothing is lost. Engine-free for tests.
    /// </summary>
    public sealed class ValveWork
    {
        public const int Valves = 2;

        readonly SaltPansConfig _config;
        readonly float[] _alone = new float[Valves];
        float _together;

        public ValveWork(SaltPansConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public bool IsDone { get; private set; }

        /// <summary>0 shut, 1 open.</summary>
        public float Share(bool together) => IsDone ? 1f : together ? _together / _config.ValveTimeTogether : (Part(0) + Part(1)) / Valves;

        /// <summary>How far this one is open.</summary>
        public float Share(int valve, bool together) => IsDone ? 1f : together ? Share(true) : Part(valve);

        float Part(int valve) => Mathf.Clamp01(_alone[valve] / _config.ValveTime);

        /// <param name="first">Somebody holds the first one.</param>
        /// <param name="second">Somebody holds the second one.</param>
        public void Tick(float deltaTime, bool first, bool second, bool together)
        {
            if (IsDone)
            {
                return;
            }

            if (together)
            {
                _together = first && second ? _together + deltaTime : Mathf.Max(0f, _together - _config.ValveRunBack * deltaTime);
                IsDone = _together >= _config.ValveTimeTogether;
                return;
            }

            _alone[0] += first ? deltaTime : 0f;
            _alone[1] += second ? deltaTime : 0f;
            IsDone = Part(0) >= 1f && Part(1) >= 1f;
        }

        /// <summary>Both have been open for long.</summary>
        public void Finish() => IsDone = true;

        /// <summary>After a wipe the pair starts over.</summary>
        public void Shut()
        {
            _together = 0f;
        }
    }
}
