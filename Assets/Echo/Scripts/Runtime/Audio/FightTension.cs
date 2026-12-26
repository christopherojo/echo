using System;

namespace Echo.Audio
{
    /// <summary>
    /// How tense the music should be (0 to 1), from what goes on around the party: how many enemies are after somebody near them,
    /// and how much a boss has left. Each new wave within one fight counts for more than the one before; when nobody is left
    /// it dies away. A boss has its own music from the start, so there it only comes in once the boss is worn down.
    /// </summary>
    public sealed class FightTension
    {
        /// <summary>From nothing to full in this long (s).</summary>
        public const float RiseTime = 1.6f;

        /// <summary>From full to nothing in this long, once the lull has lasted (s).</summary>
        public const float FadeTime = 4f;

        /// <summary>It sinks only slowly for so long, since the next wave may be on its way (s).</summary>
        public const float LullTime = 2.5f;

        /// <summary>Enemies of one wave notice the party within this long (s).</summary>
        public const float SettleTime = 3f;

        /// <summary>A boss with no more than this left is in its last stretch.</summary>
        public const float BossTurn = 0.5f;

        const float LullShare = 0.25f;
        const float PerWave = 0.2f;

        float _lull;
        float _sinceWave;
        int _last;
        int _fewest;

        /// <summary>0: calm, 1: as tense as it gets.</summary>
        public float Level { get; private set; }

        /// <summary>The waves of this fight so far; 0 once it is over and the music has died away.</summary>
        public int Waves { get; private set; }

        /// <param name="foes">Enemies that are after somebody near the party.</param>
        /// <param name="boss">A boss fight runs.</param>
        /// <param name="bossLeft">What the boss has left (0 to 1), or 1 if nobody can tell.</param>
        public void Tick(float deltaTime, int foes, bool boss = false, float bossLeft = 1f)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float target = boss ? OfBoss(bossLeft) : OfFoes(deltaTime, Math.Max(0, foes));
            if (target >= Level)
            {
                _lull = 0f;
                Level = Math.Min(target, Level + deltaTime / RiseTime);
                return;
            }

            _lull += deltaTime;
            float speed = _lull < LullTime ? LullShare : 1f;
            Level = Math.Max(target, Level - speed * deltaTime / FadeTime);
            if (Level <= 0f)
            {
                Waves = 0;
            }
        }

        /// <summary>Over at once: the fight was won or lost, or a boss's own music begins.</summary>
        public void Release()
        {
            Level = 0f;
            Waves = 0;
        }

        float OfBoss(float left)
        {
            Waves = 0;
            _last = _fewest = 0;
            return left > BossTurn ? 0f : 0.6f + 0.4f * (1f - Math.Max(0f, left) / BossTurn);
        }

        float OfFoes(float deltaTime, int foes)
        {
            _sinceWave += deltaTime;
            if (foes > _last && (Waves == 0 || _sinceWave > SettleTime && (_fewest == 0 || foes >= _fewest + 2)))
            {
                Waves++;
                _sinceWave = 0f;
                _fewest = foes;
            }
            else
            {
                _fewest = _sinceWave <= SettleTime ? Math.Max(_fewest, foes) : Math.Min(_fewest, foes);
            }

            _last = foes;
            if (foes == 0)
            {
                return 0f;
            }

            float many = foes == 1 ? 0.45f : foes == 2 ? 0.6f : 0.75f;
            return Math.Min(1f, many + PerWave * (Waves - 1));
        }
    }
}
