using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the Ferry Warden has against habits: a chop that she holds back for whoever always rolls at once, a leap to where somebody who only
    /// runs is going to be, and an answer to whoever drinks beside her.
    /// </summary>
    public sealed partial class FerryWardenBrain
    {
        /// <summary>Somebody who is seen to move faster than this has only been put somewhere else (m/s).</summary>
        const float Fastest = 8f;

        readonly HashSet<int> _drinks = new HashSet<int>();
        readonly Dictionary<int, Vector2> _was = new Dictionary<int, Vector2>(), _pace = new Dictionary<int, Vector2>();
        int _answers = -1;
        float _hold, _held;

        /// <summary>She has her echoes and these answers. Off, as for tests of a single blow (<see cref="BossChain.Singly"/>), she has only her moves.</summary>
        public bool Cunning { get; set; }

        /// <summary>How far she is through holding back this chop (0 to 1); 0 when she doesn't.</summary>
        public float Holding => _hold > 0f && _hold < _held ? 1f - _hold / _held : 0f;

        /// <summary>How much of this moment goes by while she only holds the oar up.</summary>
        float HeldBack(float dt)
        {
            if (dt <= 0f || _hold <= 0f || PhaseTime < _config.HoldAt)
            {
                return 0f;
            }

            if (_hold >= _held)
            {
                _events.Add(new FerryHappening(FerryEvent.HoldsBack, Position));
            }

            float waits = Mathf.Min(dt, _hold);
            _hold -= waits;
            return waits;
        }

        void MayHoldBack()
        {
            if (Cunning && Stage > 0 && _rowDice.NextDouble() < _config.HeldChops)
            {
                _hold = _held = Mathf.Lerp(_config.HoldTime.x, _config.HoldTime.y, (float)_rowDice.NextDouble());
            }
        }

        /// <summary>Where they run, and whether they drink.</summary>
        void Notice(float dt)
        {
            if (!Cunning || dt <= 1e-5f)
            {
                return;
            }

            foreach (BossTarget one in _targets)
            {
                Vector2 at = Flat(one), moved = _was.TryGetValue(one.Id, out Vector2 was) ? Vector2.ClampMagnitude((at - was) / dt, Fastest) : Vector2.zero;
                _was[one.Id] = at;
                _pace[one.Id] = Vector2.Lerp(_pace.TryGetValue(one.Id, out Vector2 pace) ? pace : Vector2.zero, moved, 1f - Mathf.Exp(-8f * dt));
                if (!one.Alive || !one.Drinking)
                {
                    _drinks.Remove(one.Id);
                    _answers = _answers == one.Id ? -1 : _answers;
                }
                else if (_drinks.Add(one.Id) && _dice.NextDouble() < _config.DrinkAnswer)
                {
                    _answers = one.Id;
                }
            }
        }

        /// <summary>How far ahead of somebody she has to leap to come down on them.</summary>
        Vector2 Ahead(int id) => Cunning && _pace.TryGetValue(id, out Vector2 pace) ? pace * _config.LeapAhead : Vector2.zero;

        /// <summary>Somebody has a flask at their lips where a blow of hers reaches them: that one next, with its whole warning.</summary>
        bool AnswersDrink()
        {
            foreach (BossTarget one in _targets)
            {
                float gap = Vector2.Distance(Flat(one), Position);
                if (one.Id == _answers && one.Alive && gap <= _config.DrinkReach)
                {
                    _answers = -1;
                    _target = one.Id;
                    Start(gap <= LeapLeast ? FerryPhase.Chop : FerryPhase.Leap);
                    return true;
                }
            }

            return false;
        }
    }
}
