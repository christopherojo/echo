using System;

namespace Echo.World
{
    /// <summary>A bell that has to be rung out: so many tolls, each only once it hangs still again. Engine-free for tests.</summary>
    public sealed class TollWork
    {
        readonly SaltPansConfig _config;
        float _rest;

        public TollWork(SaltPansConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public int Tolls { get; private set; }
        public bool IsDone { get; private set; }

        /// <summary>It hangs still: a blow counts.</summary>
        public bool IsStill => _rest <= 0f;

        public int Needed(bool together) => together ? _config.TollsTogether : _config.Tolls;

        /// <summary>A blow on the bell. True if it counted.</summary>
        public bool Strike(bool together)
        {
            if (IsDone || !IsStill)
            {
                return false;
            }

            Tolls++;
            _rest = _config.TollRest;
            IsDone = Tolls >= Needed(together);
            return true;
        }

        /// <summary>So many tolls have been rung already; or all of them.</summary>
        public void Restore(int tolls, bool all)
        {
            Tolls = tolls;
            IsDone = all;
            _rest = 0f;
        }

        public void Tick(float deltaTime) => _rest = Math.Max(0f, _rest - deltaTime);

        /// <summary>After a lost try it has to be rung from the first toll again (N230). Rung out stays rung out.</summary>
        public void BeginAnew()
        {
            if (!IsDone)
            {
                Tolls = 0;
                _rest = 0f;
            }
        }
    }
}
