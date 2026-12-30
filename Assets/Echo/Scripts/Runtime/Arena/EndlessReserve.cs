using System;
using System.Collections.Generic;

namespace Echo.Arena
{
    /// <summary>
    /// Those of a wave who have not come yet, and when the next steps out: first as many as may stand at a time, then, once enough of
    /// them have fallen, the next, one shortly after the other. Never too many who strike from afar, or of a kind that is too many.
    /// </summary>
    public sealed class EndlessReserve
    {
        readonly List<FoeList.Foe> _waiting = new List<FoeList.Foe>();
        readonly float _between;
        EndlessWave _wave = new EndlessWave();
        bool _coming;
        float _fallen;
        float _pause;

        /// <param name="between">Two never step out closer together than this (s).</param>
        public EndlessReserve(float between)
        {
            _between = between;
        }

        public int Count => _waiting.Count;

        public void Begin(EndlessWave wave)
        {
            _wave = wave;
            _waiting.Clear();
            _waiting.AddRange(wave.Foes);
            _coming = true;
            _fallen = _pause = 0f;
        }

        public void Clear() => _waiting.Clear();

        /// <summary>Nobody waits but such as these; also if nobody waits at all.</summary>
        public bool HasOnly(Predicate<FoeList.Foe> these) => _waiting.TrueForAll(these);

        /// <summary>Somebody who has lost the way comes once more, before the others.</summary>
        public void Again(FoeList.Foe foe)
        {
            _waiting.Insert(0, foe);
            _coming = true;
        }

        /// <param name="here">Who stands on the ground now.</param>
        /// <returns>Who steps out now, or null.</returns>
        public FoeList.Foe Tick(float deltaTime, IReadOnlyList<FoeList.Foe> here)
        {
            _pause -= deltaTime;
            if (_waiting.Count == 0)
            {
                return null;
            }

            if (!_coming)
            {
                if (here.Count > Math.Max(0, _wave.AtOnce - _wave.FallenFirst))
                {
                    _fallen = 0f;
                    return null;
                }

                _fallen += deltaTime;
                // With nobody left on the ground nobody waits for anything.
                _coming = here.Count == 0 || _fallen >= _wave.Follow;
                if (!_coming)
                {
                    return null;
                }
            }

            int next = here.Count >= _wave.AtOnce ? -1 : _waiting.FindIndex(foe => May(foe, here));
            if (next < 0)
            {
                _coming = false;
                _fallen = 0f;
                return null;
            }

            if (_pause > 0f)
            {
                return null;
            }

            FoeList.Foe steps = _waiting[next];
            _waiting.RemoveAt(next);
            _pause = _between;
            return steps;
        }

        bool May(FoeList.Foe foe, IReadOnlyList<FoeList.Foe> here)
        {
            int same = 0, shooters = 0;
            for (int i = 0; i < here.Count; i++)
            {
                same += here[i] == foe ? 1 : 0;
                shooters += here[i].Shoots ? 1 : 0;
            }

            // Whoever is alone on the ground may always come, or a wave would never end.
            return here.Count == 0 || (!foe.Shoots || shooters < _wave.Shooters) && (foe.Most <= 0 || same < foe.Most);
        }
    }
}
