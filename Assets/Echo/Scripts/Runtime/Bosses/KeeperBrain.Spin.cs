using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// All the way round, in his first three parts (the great echo has its lantern on the long chain for that): he winds up far to his right, and then
    /// goes round with the pole, both hooks or the lantern, once and a half or twice. It reaches everybody about him, also behind his back.
    /// They jump over it, roll through it or are out of its reach.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        float _spinTurns = 1.5f;

        /// <summary>Where his weapon points while he goes round (degrees, 0 toward +z), and how far out it is (0 to 1).</summary>
        public float SpinHeading => Heading + (Time < SpinEnds ? SpinOff(Time) : 0f);
        public float SpinOut => Act != KeeperAct.Spin ? 0f : Mathf.Clamp01((Time - KeeperMoves.SpinFrom + 0.05f) / 0.2f) * Mathf.Clamp01((SpinEnds + 0.25f - Time) / 0.25f);

        /// <summary>So often he goes round this time, and then he has gone round (s).</summary>
        public float SpinTurns => _spinTurns;
        public float SpinEnds => KeeperMoves.SpinFrom + KeeperMoves.SpinRound * _spinTurns;

        /// <summary>He begins it when somebody is this near (m).</summary>
        float SpinComes => _config.Spin.Reach * Size - 0.3f;

        /// <summary>Its weight among his attacks: never twice in a row, and more and more often toward the end of a part.</summary>
        float SpinOften(float far) => far > SpinComes ? 0f : Wanted == KeeperAct.Spin ? 1f : _last == KeeperAct.Spin ? 0f : _config.SpinWeight(Spent);

        /// <summary>Where the weapon is (degrees from the way he looks, to his right): it sets out behind him and goes round to his left.</summary>
        float SpinOff(float time) => KeeperMoves.SpinStart - 360f * Mathf.Clamp(time - KeeperMoves.SpinFrom, 0f, KeeperMoves.SpinRound * _spinTurns) / KeeperMoves.SpinRound;

        /// <summary>His body: a little to the right while he winds up, there until his arms have come round, and then with them.</summary>
        float SpinTurn(float time) => time >= SpinEnds ? 0f : time < KeeperMoves.SpinFrom + KeeperMoves.SpinLets
            ? KeeperMoves.SpinBack * Mathf.SmoothStep(0f, 1f, time / (0.7f * KeeperMoves.SpinFrom)) : SpinOff(time);

        void TickSpin(in BossTarget target, bool found, float dt)
        {
            if (_before <= 0f)
            {
                _spinTurns = Mathf.Lerp(_config.SpinTurns.x, _config.SpinTurns.y, Roll());
            }

            if (found && Time < KeeperMoves.SpinFrom - 0.25f)
            {
                // He takes a step or two toward them while he winds up.
                Face(Flat(target), 120f, dt);
                StepTo(target, 2.2f, 1.7f * Size, dt);
            }

            // Once for each time it comes past.
            int round = Mathf.Min(Mathf.FloorToInt((Time - KeeperMoves.SpinFrom) / KeeperMoves.SpinRound), Mathf.CeilToInt(_spinTurns) - 1);
            if (Passed(KeeperMoves.SpinFrom) || Time < SpinEnds && round > 0 && Passed(KeeperMoves.SpinFrom + KeeperMoves.SpinRound * round))
            {
                Say(KeeperEventKind.Sweeps, round);
            }

            if (Time >= KeeperMoves.SpinFrom && _before <= SpinEnds)
            {
                Sweep(KeeperBlow.Spin, Mathf.Max(0, round), Heading + SpinOff(_before), Heading + SpinOff(Time), _config.Spin.Reach * Size, 0.2f, _config.SpinHeight);
            }

            if (Passed(SpinEnds))
            {
                // He looks the way in which he has come to a stand.
                Heading = Mathf.Repeat(Heading + SpinOff(SpinEnds), 360f);
            }

            EndsAfter(SpinEnds, _config.Spin.After);
        }
    }
}
