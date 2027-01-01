using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Ferry Warden's blows in rows of one to five (N351), and what is different for three and four. Between two blows of a row there is a
    /// short beat, and she hurries after whoever it is for. A row of several takes her breath: she stands there with her reeds open, and what is
    /// her own about it, with her feet not set, so that whoever has kept the weight on her side gets her down the deck for it. The longer the row,
    /// the longer that lasts, and whatever else opens her.
    /// </summary>
    public sealed partial class FerryWardenBrain
    {
        readonly System.Random _rowDice;
        readonly Dictionary<int, float> _meantAt = new Dictionary<int, float>();
        readonly BossPatience _patience = new BossPatience();
        float _winded, _time;

        /// <summary>Her blows come in rows of so many.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>How much denser it is than a fight for four (<see cref="Session.Difficulty.Pressure"/>): so many more leaps one after another, each for somebody else, and the lance sooner.</summary>
        public int Pressure { get; set; }

        /// <summary>How much oftener she leaps again and sends loads (<see cref="Session.Difficulty.BossTricks"/>).</summary>
        public float Tricks { get; set; } = 1f;

        /// <summary>Out of breath after a row: every blow counts whole, and a deck that leans takes her with it.</summary>
        public bool IsWinded => Phase == FerryPhase.Stalk && _winded > 0f;

        /// <summary>The blow that runs is one of several: then none of them is doubled.</summary>
        bool InRow => Chain.Length > 1;

        float LanceEvery => _config.LanceEvery * (1f - _config.LanceSooner * Pressure);

        void Count(FerryPhase phase, bool again)
        {
            _meantAt[_target] = _time;
            bool strikes = phase == FerryPhase.Chop || phase == FerryPhase.Butt || phase == FerryPhase.Scoop || phase == FerryPhase.Stamp
                || phase == FerryPhase.Leap || phase == FerryPhase.Lance || phase == FerryPhase.Shove;
            if (strikes && !again)
            {
                Chain.Attack((float)_rowDice.NextDouble());
            }
        }

        /// <summary>A blow is over: the next one of the row follows after a short beat, or she has to get her breath.</summary>
        void Over()
        {
            bool due = Stage < 2 && HealthLeft <= Threshold(Stage);
            if (Phase != FerryPhase.Stalk && Chain.GoesOn && !due)
            {
                Rest(0f);
                _pause = Chain.Beat;
                return;
            }

            bool several = Chain.Begun > 1;
            Chain.End();
            Rest(_config.Pause(Stage));
            if (several && !due)
            {
                _winded = _config.Winded(Stage) * Chain.OpenShare;
            }
        }

        void GetsBreath(float dt)
        {
            _winded -= dt;
            if (_winded <= 0f)
            {
                _pause = Mathf.Min(_pause, Chain.Beat);
            }
        }

        // ---- three and four -------------------------------------------------------------------------------------------------------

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

        /// <summary>Of three and four: whoever she hasn't gone for the longest, when it is somebody else's turn or has been too long.</summary>
        bool TryWaiting(bool other, out BossTarget target)
        {
            target = default;
            if (Standing <= 2)
            {
                return false;
            }

            float longest = Longest(0f, out target);
            return other || longest > _config.LeftAlone;
        }

        /// <summary>Whom a further leap is for: the farthest, and of three and four whoever has waited longest and isn't too near for one.</summary>
        /// <returns>How far away they are (m).</returns>
        float Elsewhere(out BossTarget target)
        {
            return Standing > 2 && Longest(LeapLeast, out target) >= 0f ? Vector2.Distance(Flat(target), Position) : Furthest(out target);
        }

        /// <summary>Since she last went for this one (s).</summary>
        float Waits(int id) => _time - (_meantAt.TryGetValue(id, out float at) ? at : 0f);

        /// <returns>How long they have waited (s), -1 when there is nobody.</returns>
        float Longest(float beyond, out BossTarget target)
        {
            float longest = -1f;
            target = default;
            foreach (BossTarget one in _targets)
            {
                float waits = Waits(one.Id);
                if (one.Alive && waits > longest && Vector2.Distance(Flat(one), Position) > beyond)
                {
                    longest = waits;
                    target = one;
                }
            }

            return longest;
        }
    }
}
