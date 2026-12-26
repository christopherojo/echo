using System;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// How far a winch with two levers is wound. The levers are struck in turn: each stroke throws one down and lifts the other.
    /// With two players the wheel runs back soon after the last stroke, faster than one player can run from lever to lever; alone
    /// it needs fewer strokes and stays where it is. Engine-free for tests.
    /// </summary>
    public sealed class WinchWork
    {
        public const int Levers = 2;

        readonly HighmarchConfig _config;
        int _down = -1;
        float _sinceStroke;

        public WinchWork(HighmarchConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        /// <summary>Strokes wound up so far, less what ran back.</summary>
        public float Strokes { get; private set; }

        /// <summary>How many of the two loads of snow over the wheel have come loose: one half way, the other at the end. They never go back up.</summary>
        public int LoadsDown { get; private set; }

        /// <summary>With two players: it holds no longer, or only just.</summary>
        public bool IsSlipping(bool together) => together && !IsDone && _down >= 0 && _sinceStroke > _config.WinchHold * 0.5f;

        /// <summary>Wound up for good.</summary>
        public bool IsDone { get; private set; }

        /// <summary>0 at rest, 1 when it is wound up.</summary>
        public float Share(bool together) => IsDone ? 1f : Mathf.Clamp01(Strokes / Needed(together));

        /// <summary>This lever is up, so striking it counts. Both are up before the first stroke.</summary>
        public bool IsUp(int lever) => !IsDone && _down != lever;

        /// <summary>It was wound up long ago.</summary>
        public void Finish()
        {
            IsDone = true;
            LoadsDown = 2;
        }

        /// <summary>A blow on a lever. True if it wound the wheel.</summary>
        /// <param name="together">Two or more are playing.</param>
        public bool Strike(int lever, bool together)
        {
            if (!IsUp(lever))
            {
                return false;
            }

            _down = lever;
            _sinceStroke = 0f;
            Strokes += 1f;
            IsDone = Strokes >= Needed(together) - 0.001f;
            LoadsDown = Mathf.Max(LoadsDown, IsDone ? 2 : Share(together) >= 0.499f ? 1 : 0);
            return true;
        }

        public void Tick(float deltaTime, bool together)
        {
            if (IsDone || _down < 0)
            {
                return;
            }

            _sinceStroke += deltaTime;
            if (together && _sinceStroke > _config.WinchHold)
            {
                Strokes = Mathf.Max(0f, Strokes - _config.WinchRunBack * deltaTime);
                if (Strokes <= 0f)
                {
                    _down = -1;
                }
            }
        }

        int Needed(bool together) => together ? _config.WinchStrokesTogether : _config.WinchStrokes;
    }
}
