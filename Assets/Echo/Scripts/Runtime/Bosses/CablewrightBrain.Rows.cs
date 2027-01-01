using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Cablewright's moves in rows of one to five (N351), and what is different for three and four. A throw, a run round the pin and a hump
    /// along the line follow each other after a short beat. As long as a row runs, its line stays out if that can be, so that the breath it has to
    /// get afterwards leaves the pin standing there to be nailed down. In the middle of a long one it may fly in after its pin, strike and throw
    /// again. The longer the row, the longer the breath, and whatever else opens it.
    /// </summary>
    public sealed partial class CablewrightBrain
    {
        const int MostMeant = 4;

        readonly System.Random _rowDice;
        readonly Dictionary<int, float> _meantAt = new Dictionary<int, float>();
        readonly BossPatience _temper = new BossPatience();
        WrightPhase _lastOnLine = WrightPhase.Stalk;
        int _turnsLeft;
        bool _flew;
        float _winded, _windedFor = 1f, _time;

        /// <summary>Its moves come in rows of so many.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>For how many the fight is meant (<see cref="Session.Difficulty.Bodies"/>): the more, the deeper a pin must go, and the sooner it throws both.</summary>
        public int Fighters { get; set; }

        /// <summary>How much denser it is than a fight for four (<see cref="Session.Difficulty.Pressure"/>): so many times more it may turn back as it runs round.</summary>
        public int Pressure { get; set; }

        /// <summary>How much oftener it turns back (<see cref="Session.Difficulty.BossTricks"/>).</summary>
        public float Tricks { get; set; } = 1f;

        /// <summary>Out of breath after a row: it stands still, and its wheel is bare.</summary>
        public bool IsWinded => Phase == WrightPhase.Stalk && _winded > 0f;

        /// <summary>How much of that breath it has got (0 to 1).</summary>
        public float Breath => IsWinded ? 1f - _winded / _windedFor : 1f;

        /// <summary>It throws both its pins, one after the other: in the last stage, for three from the second on, and for four from the first.</summary>
        public bool ThrowsTwo => _stageShown > 1 - Mathf.Clamp(Fighters - 2, 0, 2);

        bool Due => StageOf(HealthLeft) > _stageShown;

        /// <summary>A second cuff comes out of the first; in a row it is one of that.</summary>
        bool CuffsBack => _stageShown > 0 && (Chain.Length <= 1 || Chain.GoesOn) && !MustThrow;

        /// <summary>In a row of four or five, once at the most: at whoever is on its line, and so that a throw still fits in at the end.</summary>
        bool FliesOn => StaysOut && !_flew && Chain.Begun >= 2 && Chain.Length - Chain.Begun >= 2
            && (_pins[0].State == PinState.Stuck || _pins[1].State == PinState.Stuck) && SomebodyOnTheLine() && Chance(0.5f);

        /// <summary>It has its pins back, and this is the last move of its row: the line has to be out after it.</summary>
        bool MustThrow => _flew && Chain.IsRunning && Chain.Length - Chain.Begun <= 1;

        /// <summary>The next move belongs to a row that runs already, and its line stays out for it.</summary>
        bool StaysOut => _stageShown > 0 && Chain.IsRunning && !Due;

        bool TurnsBack => (_stageShown > 0 || Pressure > 0) && Chance(Mathf.Min(0.9f, 0.5f * Tricks));

        /// <summary>How many a pin must be deep enough for: whoever it is meant for, but never more than one beyond those who can strike it.</summary>
        int Meant => Mathf.Clamp(Mathf.Min(Fighters, Standing + 1), Together ? 2 : 1, MostMeant);

        /// <summary>Of three and four somebody is always at its back: it bats no oftener at each of them than at one of two.</summary>
        float ShoveEvery => _config.ShoveEvery * Mathf.Max(1f, Standing * 0.5f);

        int Standing
        {
            get
            {
                int count = 0;
                foreach (BossTarget one in _targets)
                {
                    count += one.Alive ? 1 : 0;
                }

                return count;
            }
        }

        void Start(WrightPhase phase)
        {
            Chain.Attack((float)_rowDice.NextDouble());
            _flew &= Chain.Begun > 1;
            Enter(phase);
        }

        void OnTheLine(WrightPhase phase)
        {
            _lastOnLine = phase;
            Start(phase);
        }

        /// <summary>What comes out of the move before it is one of its row, but never begins one.</summary>
        void Follow(WrightPhase phase)
        {
            if (Chain.IsRunning)
            {
                Start(phase);
                return;
            }

            Enter(phase);
        }

        /// <summary>A move is over: the next one of the row follows after a short beat, or it has to get its breath.</summary>
        void Over(float extra = 0f)
        {
            if (Chain.GoesOn && !Due)
            {
                Rest();
                _pause = Chain.Beat;
                return;
            }

            bool several = Chain.Begun > 1 && !Due;
            Chain.End();
            Rest(extra);
            if (several)
            {
                _winded = _windedFor = Mathf.Max(0.01f, _config.WindedTime * Chain.OpenShare);
            }
        }

        /// <summary>Of three and four: whoever it hasn't thrown at for the longest.</summary>
        bool TryWaiting(out int waits)
        {
            waits = -1;
            if (Standing <= 2)
            {
                return false;
            }

            float longest = -1f;
            foreach (BossTarget one in _targets)
            {
                float waited = _time - (_meantAt.TryGetValue(one.Id, out float at) ? at : -1f);
                if (one.Alive && waited > longest)
                {
                    longest = waited;
                    waits = one.Id;
                }
            }

            return waits >= 0;
        }
    }
}
