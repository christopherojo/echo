using System;
using System.Collections.Generic;

namespace Echo.World
{
    /// <summary>
    /// A bell that has to be rung out: so many tolls, each only once it hangs still again. From three on they take turns: whoever
    /// has rung lets the others, until everybody who can has had theirs. Engine-free for tests.
    /// </summary>
    public sealed class TollWork
    {
        /// <summary>Nobody in particular struck.</summary>
        public const int Anybody = -1;

        readonly SaltPansConfig _config;
        readonly List<int> _rung = new List<int>();
        bool _takesTurns;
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

        /// <summary>This one hasn't rung since everybody had their turn: a blow of theirs would count.</summary>
        public bool MayRing(int player) => !_rung.Contains(player);

        /// <summary>
        /// Says who takes turns now: from three players on all who stand on their feet. Whoever lies on the ground is not waited for,
        /// and once all the others have rung it begins anew. For one and two, nobody: they ring as they like.
        /// </summary>
        public void TakeTurns(IReadOnlyList<int> able)
        {
            _takesTurns = able.Count > 0;
            for (int i = 0; i < able.Count; i++)
            {
                if (MayRing(able[i]))
                {
                    return;
                }
            }

            _rung.Clear();
        }

        /// <summary>A blow on the bell. True if it counted.</summary>
        /// <param name="by">Whose blow, or whose echo's.</param>
        public bool Strike(bool together, int by = Anybody)
        {
            if (IsDone || !IsStill || !MayRing(by))
            {
                return false;
            }

            if (_takesTurns && by != Anybody)
            {
                _rung.Add(by);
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
                _rung.Clear();
            }
        }
    }
}
