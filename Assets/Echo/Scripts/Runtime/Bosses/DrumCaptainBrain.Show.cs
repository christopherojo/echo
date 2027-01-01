using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What she does for the stands.</summary>
    public enum DrumShow
    {
        None,

        /// <summary>Before the first bar: a beater high up, and one short roll.</summary>
        Greet,

        /// <summary>She has caught somebody, or thrown a blade back, and lets everybody know.</summary>
        Taunt,

        /// <summary>After a great row.</summary>
        Bow,

        /// <summary>Somebody took the beat from her: she stamps.</summary>
        Rage,
    }

    /// <summary>
    /// The Drum Captain before her crowd, and how she chooses: what she shows them, her newer moves and when they suit, how much one opening
    /// may cost her, and what she does when somebody drinks.
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        /// <summary>Overdue by this much the company goes before everything else (times).</summary>
        const float CallOverdue = 1.25f;

        /// <summary>A move she hasn't done for so many others is as fresh as it gets.</summary>
        const int Freshest = 6;

        /// <summary>However dear an opening was, she is open for at least this long (s).</summary>
        const float TearsAfter = 0.3f;

        readonly int[] _doneAt = new int[(int)DrumMove.Duet + 1];
        readonly bool[] _drinks = new bool[MostPlayers];
        DrumShow _show;
        double _showFrom = Never, _showUntil = Never, _sinceTaunt, _drinkUntil;
        int _moves, _grounds, _drinker = -1;
        bool _gloats, _angry;
        float _openedAt = 1f;

        /// <summary>What she shows the stands just now.</summary>
        public DrumShow Show => Phase == DrumPhase.Halting ? PhaseTime >= _config.HaltGreets ? DrumShow.Greet : DrumShow.None
            : Phase == DrumPhase.Marching && Clock.Beats < _showUntil ? _show : DrumShow.None;

        /// <summary>How far into it she is (beats).</summary>
        public float ShowBeats => (float)(Clock.Beats - _showFrom);

        /// <summary>For the stands her drum is quiet, but for the stamping.</summary>
        bool InShow(double stroke) => _show != DrumShow.Rage && stroke > _showFrom + 0.01d && stroke < _showUntil - 0.01d;

        /// <summary>One of her blows, or of the crowd's, has really hurt somebody.</summary>
        public void Caught()
        {
            _gloats = true;
            _between.Add(DrumEvent.PlayerHit);
        }

        // ---- what one opening may cost ------------------------------------------------------------------------------------------

        /// <summary>
        /// So much of her whole health a blow may take now (share): never past the mark of the next stage before that has begun, and one
        /// opening costs only its share.
        /// </summary>
        public float MostTaken
        {
            get
            {
                float floor = Stage < _config.Stages.Length ? _config.Stages[Stage] - 0.0005f : 0f;
                floor = IsOpen ? Mathf.Max(floor, _openedAt - _config.OpeningCosts) : floor;
                return Mathf.Max(0f, HealthLeft - floor);
            }
        }

        /// <summary>No more can be taken from her: she tears herself loose before her time.</summary>
        bool TearsLoose()
        {
            if (PhaseTime < TearsAfter || MostTaken > 0.001f)
            {
                return false;
            }

            _events.Add(DrumEvent.TornLoose);
            return true;
        }

        // ---- before the first bar ------------------------------------------------------------------------------------------------

        /// <summary>First her head goes round to whoever is nearest (the scene turns it), then all of her, and then a beater goes up for the stands.</summary>
        void LookRound(float deltaTime)
        {
            if (PhaseTime < _config.HaltTurns)
            {
                return;
            }

            int nearest = Nearest(-1);
            Vector2 to = nearest >= 0 ? Flat(_targets[nearest]) - Position : -_front;
            if (to.sqrMagnitude > 0.04f)
            {
                bool turns = PhaseTime - deltaTime < _config.HaltTurns;
                Facing = turns ? to.normalized : Rotate(Facing, Mathf.Clamp(Vector2.SignedAngle(Facing, to), -_config.TurnSpeed * deltaTime, _config.TurnSpeed * deltaTime)).normalized;
            }

            if (PhaseTime >= _config.HaltGreets && PhaseTime - deltaTime < _config.HaltGreets)
            {
                _events.Add(DrumEvent.Greet);
            }
        }

        // ---- after a row, and after she lost the beat ----------------------------------------------------------------------------

        void ShowOff(int beat, int row)
        {
            if (_gloats && _sinceTaunt >= _config.TauntEvery)
            {
                _sinceTaunt = 0d;
                Shows(DrumShow.Taunt, beat, _config.TauntBeats, DrumEvent.Taunt);
            }
            else if (row >= _config.BowAfter)
            {
                Shows(DrumShow.Bow, beat, _config.BowBeats, DrumEvent.Bow);
            }

            _gloats = false;
        }

        /// <summary>She has found the beat again, and is furious: the longest row there is comes next.</summary>
        void BeAngry(int beat)
        {
            _angry = true;
            Shows(DrumShow.Rage, beat, _config.RageBeats, DrumEvent.Rage);
        }

        void Shows(DrumShow show, int beat, int beats, DrumEvent tells)
        {
            _show = show;
            _showFrom = beat;
            _showUntil = beat + beats;
            _rest = Mathf.Max(_rest, beats + 1);
            _events.Add(tells);
        }

        // ---- when somebody drinks -------------------------------------------------------------------------------------------------

        /// <summary>Somebody puts a flask to their mouth: now and then she sees it.</summary>
        void SeeDrink(int who)
        {
            bool drinks = _targets[who].Alive && _targets[who].Drinking;
            if (drinks && !_drinks[who] && !Plain && Fighting && !IsOpen && _dice.NextDouble() < _config.DrinkAnswer)
            {
                _drinker = who;
                _drinkUntil = Clock.Beats + _config.DrinkWaits;
            }

            _drinks[who] = drinks;
        }

        /// <summary>She goes for whoever drinks, with a blow that reaches them and all its usual warning. True: with that this beat is settled.</summary>
        bool AnswersDrink(int beat)
        {
            if (_drinker < 0)
            {
                return false;
            }

            bool there = _drinker < _targets.Count && _targets[_drinker].Alive && beat <= _drinkUntil && !IsBreathless;
            float far = there ? Vector2.Distance(Flat(_targets[_drinker]), Position) : float.MaxValue;
            if (far > _config.DownbeatRange)
            {
                _drinker = -1;
                return false;
            }

            DrumMove with = far <= _config.StrokeRange && StartsOn(DrumMove.Strokes, beat) ? DrumMove.Strokes : DrumMove.Downbeat;
            if (StartsOn(with, beat) && !MeetsEcho(with, beat))
            {
                _target = _drinker;
                _drinker = -1;
                Do(with, beat);
                return true;
            }

            // She has seen it, and waits for the beat it belongs on.
            _stride = 0f;
            return true;
        }

        // ---- her newer moves ------------------------------------------------------------------------------------------------------

        void CountTricks(double beats)
        {
            _sinceThrow += beats;
            _sinceGale += beats;
            _sinceLeap += beats;
            _sinceEcho += beats;
            _sinceTaunt += beats;
        }

        /// <summary>The beat is gone, or has begun anew: so is everything that counts in beats, and all that hung on it.</summary>
        void StopTricks()
        {
            _balls.Clear();
            _toThrow = 0;
            _galeFrom = _galeUntil = _missed = _leapFrom = _showFrom = _showUntil = Never;
            _drinker = -1;
            StopEcho();
        }

        /// <summary>A new try.</summary>
        void ForgetTricks()
        {
            StopTricks();
            for (int i = 0; i < _doneAt.Length; i++)
            {
                _doneAt[i] = 0;
            }

            _moves = 2;
            _grounds = 0;
            _gloats = _angry = false;
            _openedAt = 1f;
            _thrownAt = -1;
            _sinceThrow = _config.ThrowEvery * 0.6d;
            _sinceGale = _config.GaleEvery * 0.6d;
            _sinceLeap = _config.LeapEvery;
            _sinceTaunt = _config.TauntEvery;
            _echoDue = !Plain && Stage >= _config.EchoFrom;
            _echoOwed = _duetNext = false;
            _sinceEcho = 99d;
        }

        bool CallIsDue => Rows > 0 && !Plain && !EchoIsOwed && _sinceCall >= CallEvery * CallOverdue;

        bool SuitsTrick(DrumMove move, float far) => move switch
        {
            DrumMove.Throw => Crowd && _sinceThrow >= _config.ThrowEvery && _toThrow == 0 && _balls.Count == 0 && !CompanyIsOut,
            DrumMove.Gale => _sinceGale >= _config.GaleEvery && Gale <= 0f,
            DrumMove.Rush => CanRush && !CompanyIsOut,
            DrumMove.Feint => far <= _config.DownbeatRange && !CompanyIsOut,
            DrumMove.Leap => Stage >= _config.LeapFrom && _sinceLeap >= _config.LeapEvery && !CompanyIsOut && !EchoIsBusy,
            DrumMove.Duet => Stage >= _config.EchoFrom && far <= _config.StrokeRange && !EchoIsBusy && !CompanyIsOut && !CallIsDue && _sinceEcho >= At(_config.EchoPauses) && HasRoomBehind,
            _ => false,
        };

        /// <summary>Her echo can stand behind the one she goes for without leaving her ground.</summary>
        bool HasRoomBehind => (TargetAt + (TargetAt - Position).normalized * _config.DuetBehind - _middle).magnitude <= _radius - _config.Edge;

        /// <summary>The longer she hasn't done something the sooner it comes, so that all she has comes round (times).</summary>
        float Fresh(DrumMove move)
        {
            float since = Mathf.Min(_moves - _doneAt[(int)move], Freshest);
            return Plain ? 1f : since * since;
        }

        void DoTrick(DrumMove move, int beat)
        {
            switch (move)
            {
                case DrumMove.Throw:
                    One(DrumTake.Sign, beat, 1);
                    break;
                case DrumMove.Gale:
                    RaiseGale(beat);
                    _cues.Add(new DrumCue(DrumTake.Whirl, beat, beat + 1));
                    _cues.Add(new DrumCue(DrumTake.Gale, beat + 1, beat + 2));
                    _end = beat + 3;
                    break;
                case DrumMove.Rush:
                    _rushWay = RushAt;
                    One(DrumTake.Rush, beat, 2);
                    break;
                case DrumMove.Feint:
                    StartFeint(beat);
                    break;
                case DrumMove.Leap:
                    _target = Standing > 2 ? Longest(-1) : Farthest();
                    LeapsTo = Position;
                    StartLeap(beat);
                    break;
                case DrumMove.Duet:
                    StartDuet(beat);
                    break;
            }
        }

        /// <summary>It begins the same way each time. Then the beaters come round for one blow and the next, or both go up for the ground.</summary>
        void StartFeint(int beat)
        {
            _cues.Add(new DrumCue(DrumTake.Twirl, beat, beat + 2));
            if (_dice.NextDouble() < _config.FeintGround)
            {
                _cues.Add(new DrumCue(DrumTake.Slam, beat + 2, beat + 3));
                _end = beat + 4;
                _sinceGround = 0d;
                return;
            }

            bool left = Side(TargetAt) < 0f;
            double second = Clock.IsStroke(beat + 3.5d) ? beat + 3.5d : beat + 4d;
            _cues.Add(new DrumCue(DrumTake.Stroke, beat + 2, beat + 3, left));
            _cues.Add(new DrumCue(DrumTake.Stroke, beat + 3, second, !left));
            _end = beat + 5;
        }

        /// <summary>From the second one on she now and then breaks the roll off.</summary>
        bool BreaksRoll() => !Plain && _grounds++ > 0 && _dice.NextDouble() < At(_config.BrokenRolls);

        /// <summary>
        /// Now and then the last blow of her row is held back: its beat passes in silence, the arm stays up, and it falls on the first beat of
        /// the next bar.
        /// </summary>
        double HoldBack(double last)
        {
            if (Plain || _dice.NextDouble() >= At(_config.HeldBack))
            {
                return last;
            }

            if (IsDouble(_cues[_cues.Count - 1]))
            {
                _cues.RemoveAt(_cues.Count - 1);
            }

            DrumCue held = _cues[_cues.Count - 1];
            double lands = held.Land + 1d;
            if (!Clock.IsStroke(lands))
            {
                return last;
            }

            _cues[_cues.Count - 1] = new DrumCue(DrumTake.Stroke, held.Start, lands, held.Left);
            return lands;
        }

        /// <summary>Whether she turns in this part of one of her newer moves, and to what.</summary>
        bool TurnsTo(double left, ref Vector2 want)
        {
            switch (Cue.Take)
            {
                case DrumTake.Whirl:
                case DrumTake.Gale:
                    // Her right beater points past her shoulder.
                    want = Rotate(Wind, 40f);
                    return left > 0d;
                case DrumTake.Rush:
                    want = _rushWay;
                    return left > 1d;
                case DrumTake.Leap:
                    want = LeapsTo - _drumFrom;
                    return true;
                case DrumTake.Catch:
                    want = _drumFrom - LeapsTo;
                    return true;
                case DrumTake.Sign:
                case DrumTake.Twirl:
                case DrumTake.Mount:
                case DrumTake.Perch:
                    return left > _config.Lock;
                default:
                    return false;
            }
        }
    }
}
