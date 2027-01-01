using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Echoes wear a boss down in a way no sword does (N427): each of their blows leaves a splinter of memory on it, and with enough of
    /// them it can't hold itself and stands open. Engine-free; <see cref="BossStrain"/> shows it.
    /// </summary>
    public sealed class EchoStrain
    {
        readonly BossChainConfig _config;
        float _quiet, _rests;

        public EchoStrain(BossChainConfig config)
        {
            _config = config;
        }

        /// <summary>Splinters that stick in it now.</summary>
        public int Points { get; private set; }

        /// <summary>It has only just been open: nothing sticks yet.</summary>
        public bool Rests => _rests > 0f;

        /// <summary>So many open it.</summary>
        /// <param name="players">How many really play: each of them has echoes of their own.</param>
        public int Needed(int players) => Mathf.Max(1, Mathf.RoundToInt(_config.StrainAlone + _config.StrainMore * (Mathf.Max(1, players) - 1)));

        public bool IsDue(int players) => Points >= Needed(players);

        /// <summary>How much one blow of an echo leaves: a cut one, the end of a string two, a heavy two to four.</summary>
        public static int Weight(in HitInfo hit)
        {
            if (hit.Kind == AttackKind.Heavy)
            {
                return 2 + Mathf.Clamp(hit.ChargeLevel, 0, 2);
            }

            return hit.Kind == AttackKind.AerialHeavy ? 3 : hit.IsHeavy || hit.IsFinisher ? 2 : 1;
        }

        /// <summary>True if something stuck.</summary>
        public bool Add(int points, int players)
        {
            if (Rests || points <= 0 || IsDue(players))
            {
                return false;
            }

            Points = Mathf.Min(Points + points, Needed(players));
            _quiet = 0f;
            return true;
        }

        /// <summary>It stands open now, and is itself again afterwards.</summary>
        public void Spend()
        {
            Points = 0;
            _quiet = 0f;
            _rests = _config.StrainRest;
        }

        /// <param name="due">It has enough: then none falls off until it is open.</param>
        public void Tick(float deltaTime, bool due = false)
        {
            _rests = Mathf.Max(0f, _rests - deltaTime);
            if (Points == 0 || due)
            {
                return;
            }

            _quiet += deltaTime;
            if (_quiet >= _config.StrainHolds + _config.StrainFalls)
            {
                _quiet = _config.StrainHolds;
                Points--;
            }
        }

        /// <summary>A new try.</summary>
        public void Clear()
        {
            Points = 0;
            _quiet = _rests = 0f;
        }
    }
}
