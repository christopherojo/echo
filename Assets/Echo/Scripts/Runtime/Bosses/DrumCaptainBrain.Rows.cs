using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain's moves in rows of one to five (N351), and what is different for three and four. Her row is a phrase of her drum: the
    /// next move begins on the first beat where it belongs in the bar, with no bar of marching between, and each keeps its whole wind-up. A
    /// phrase of several costs her her breath: then she marks time and only the first beat of each bar is left of the drum, so that both skins
    /// hang loose for long. That, and how long she stays open when the beat is taken from her, grows with the row.
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        /// <summary>A blow that comes so soon after the one before is that one doubled (beats).</summary>
        const double DoubledWithin = 0.75d;

        /// <summary>So many players can be told apart.</summary>
        const int MostPlayers = 8;

        readonly System.Random _rowDice;
        readonly float[] _meantAt = new float[MostPlayers];
        int _rowSince;
        double _breathFrom, _breathUntil, _stopped;
        float _time;

        /// <summary>Her attacks come in rows of so many.</summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>For how many more than two the fight is (<see cref="Session.Difficulty.BeyondTwo"/>): more wrong notes, and her company from the first stage on.</summary>
        public int BeyondTwo { get; set; }

        /// <summary>How much denser it is than one for four (<see cref="Session.Difficulty.Pressure"/>): the company comes sooner.</summary>
        public int Pressure { get; set; }

        /// <summary>How much oftener she calls the company (<see cref="Session.Difficulty.BossTricks"/>).</summary>
        public float Tricks { get; set; } = 1f;

        /// <summary>Whom she goes for just now, -1 for nobody.</summary>
        public int Target => _target;

        /// <summary>She gets her breath after a row: she marks time, and the drum is nearly silent.</summary>
        public bool IsBreathless => Phase == DrumPhase.Marching && Clock.Beats >= _breathFrom && Clock.Beats < _breathUntil;

        /// <summary>A stroke that falls into it. The one it begins with is still hers.</summary>
        bool InBreath(double stroke) => stroke > _breathFrom && stroke < _breathUntil;

        // ---- rows ---------------------------------------------------------------------------------------------------------------

        /// <summary>A move is over: the next one of the row follows on the first beat that suits it, or she gets her breath.</summary>
        void AfterMove(int beat)
        {
            if (Chain.Begun == 0)
            {
                return;
            }

            // The whole ground jumps at the end of a phrase, never in the middle of one.
            if (Chain.GoesOn && _last != DrumMove.EverybodyUp && StageByHealth <= Stage)
            {
                _rest = 1;
                _rowSince = beat;
                return;
            }

            EndRow(beat);
        }

        void EndRow(int beat)
        {
            int begun = Chain.Begun;
            if (begun > 1)
            {
                int breath = Mathf.RoundToInt((_config.BreathBeats - _config.BreathLess * Stage) * Chain.OpenShare);
                _breathFrom = beat;
                _breathUntil = beat + breath;
                _rest = Mathf.Max(_rest, breath + 1);
            }

            Chain.End();
            if (!Plain && StageByHealth <= Stage)
            {
                ShowOff(beat, begun);
            }
        }

        /// <summary>What becomes of a move's weight within a row: the sooner it can begin the likelier it is, and the whole ground jumps only at the end.</summary>
        float InRow(DrumMove move, int beat)
        {
            if (!Chain.IsRunning)
            {
                return 1f;
            }

            if (move == DrumMove.EverybodyUp && Chain.Begun + 1 < Chain.Length)
            {
                return 0f;
            }

            int waits = 0;
            while (waits < BeatClock.BeatsInBar && !StartsOn(move, beat + waits))
            {
                waits++;
            }

            return waits > _config.RowWaits ? 0f : 1f / (1f + waits);
        }

        // ---- the doubled stroke -------------------------------------------------------------------------------------------------

        static bool IsDouble(DrumCue cue) => cue.Take == DrumTake.Stroke && cue.Land - cue.Start < DoubledWithin;

        /// <summary>Half a beat is too short for a sign of its own: whoever holds up the blow before it has held up both.</summary>
        bool IsStopped(DrumCue cue) => IsDouble(cue) && _stopped >= 0d && cue.Land > _stopped && cue.Land - _stopped < DoubledWithin;

        // ---- three and four -------------------------------------------------------------------------------------------------------

        /// <summary>So many rows her company comes in.</summary>
        int Rows => Mathf.Max(At(_config.CompanyRows), BeyondTwo > 0 ? 1 : 0);

        float CallEvery => _config.CompanyEvery * (1f - _config.CallSooner * Pressure);

        /// <summary>Two are at her skins, and the company keeps the beat for her: with so many of a row broken she stumbles over it.</summary>
        void TripByRow(DrumRank rank)
        {
            if (BeyondTwo > 0 && !IsOpen && rank.Fallen == _config.CompanyTrips)
            {
                _lastNote = Clock.Beats;
                Trip(Side(rank.From + rank.Way * rank.Gone) < 0f);
            }
        }

        void ForgetWhom()
        {
            for (int i = 0; i < _meantAt.Length; i++)
            {
                _meantAt[i] = _time;
            }
        }

        /// <summary>The blow that begins now is for this one.</summary>
        void Mind()
        {
            if (_target >= 0 && _target < _meantAt.Length)
            {
                _meantAt[_target] = _time;
            }
        }

        int Standing
        {
            get
            {
                int count = 0;
                foreach (BossTarget target in _targets)
                {
                    count += target.Alive ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>Whom she goes for: the nearest. Of three and four she leaves nobody alone for long.</summary>
        int Whom()
        {
            int longest = Standing > 2 ? Longest(-1) : -1;
            return longest >= 0 && _time - _meantAt[longest] > _config.LeftAlone ? longest : Nearest(-1);
        }

        /// <summary>Whom the next blow of a row of strokes is for: the other one, and of several who are near the one who has waited longest.</summary>
        int Next(int except)
        {
            int longest = Standing > 2 ? Longest(except, _config.StrokeRange) : -1;
            return longest >= 0 ? longest : Nearest(except);
        }

        int Longest(int except, float within = float.MaxValue)
        {
            int best = -1;
            for (int i = 0; i < _targets.Count && i < _meantAt.Length; i++)
            {
                if (_targets[i].Alive && i != except && Vector2.Distance(Flat(_targets[i]), Position) <= within && (best < 0 || _meantAt[i] < _meantAt[best]))
                {
                    best = i;
                }
            }

            return best;
        }
    }
}
