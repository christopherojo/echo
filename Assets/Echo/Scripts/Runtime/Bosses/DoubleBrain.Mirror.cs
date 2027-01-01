using System.Collections.Generic;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How it holds its own against several who know each other well (N414): it changes places with an echo when it is cornered, gives back
    /// what they did to it in this very fight, answers whoever stands behind it or drinks, strikes in one rhythm with its echoes, and lets
    /// them lend it a hand as the players' own do (N419). All of it belongs to its tricks: without <see cref="Tricks"/> none of it happens.
    /// </summary>
    public sealed partial class DoubleBrain
    {
        /// <summary>So long an echo that comes to help takes from the double to its place (s).</summary>
        public const float StepOut = 0.25f;

        /// <summary>Nobody waits longer than this for a moment in which no other blow falls on the same player (s).</summary>
        const float YieldsMost = 1.8f;

        /// <summary>It goes on at somebody else in the middle of a row if they are no further away than this (m).</summary>
        const float OtherReach = 7f;

        /// <summary>So long after they began to drink it still answers it (s): a drink takes 1.5.</summary>
        const float DrinkMemory = 1.1f;

        readonly List<GuardMove> _quote = new List<GuardMove>();
        readonly List<GuardMove> _did = new List<GuardMove>();
        readonly bool[] _drank = new bool[MoveLedger.Players];
        DoubleFighter _helper;
        bool _quotes;
        float _quoteRest;
        float _helpRest;
        float _swapRest;
        float _taken;
        float _drinkFor;
        int _drinker;
        int _struckBy;
        int _behind;
        int _backs;
        bool _answeredBack;
        bool _extra;
        int _knocks;
        int _bursts;
        bool _brokeCharge;
        bool _parriedThird;
        bool _showedEcho;
        int _splits;
        bool _bothAtOne;
        bool _led;

        /// <summary>It is giving back what one of them did, from the raised sword to the opening after it.</summary>
        public bool IsQuoting => _quotes;

        /// <summary>The echo that is there to help it, or null.</summary>
        public DoubleFighter Helper => _helper;

        void ForgetFight()
        {
            _quote.Clear();
            _did.Clear();
            System.Array.Clear(_drank, 0, _drank.Length);
            _helper = null;
            _quotes = _answeredBack = _extra = _brokeCharge = _parriedThird = _showedEcho = _bothAtOne = _led = false;
            _quoteRest = _helpRest = _swapRest = _taken = _drinkFor = 0f;
            _drinker = _struckBy = _behind = -1;
            _backs = _knocks = _bursts = _splits = 0;
            Body.ChangesOver = Twin.ChangesOver = false;
        }

        bool Tries(float chance) => Tricks > 0f && Roll() < chance * Tricks;

        /// <summary>What has to wait goes on, and it sees who begins to drink.</summary>
        void RestTricks(float dt)
        {
            _quoteRest = Mathf.Max(0f, _quoteRest - dt);
            _helpRest = Mathf.Max(0f, _helpRest - dt);
            _swapRest = Mathf.Max(0f, _swapRest - dt);
            _drinkFor = Mathf.Max(0f, _drinkFor - dt);
            for (int i = 0; i < _foes.Length; i++)
            {
                bool drinks = Alive(i) && _foes[i].Drinks;
                if (drinks && !_drank[i] && (_foes[i].At - Body.At).magnitude < _config.DrinkReach && Tries(_config.DrinkChance))
                {
                    _drinker = i;
                    _drinkFor = DrinkMemory;
                }

                _drank[i] = drinks;
            }
        }

        // ---- One opening isn't the whole fight -------------------------------------------------------------------------------

        /// <summary>They took so much of it in this one opening that it won't stay for more.</summary>
        bool HadEnough
        {
            get
            {
                float share = _taken / MaxHealth;
                return Tricks > 0f && (share > _config.OpeningMost || _swapRest <= 0f && share > _config.OpeningBears * (Body.Knocked || Body.Act == DoubleAct.Break ? 1.5f : 1f));
            }
        }

        /// <summary>It points at an echo of itself, out behind them, and will change places with it. Whoever strikes that echo first keeps it here.</summary>
        void TearLoose(Vector2 off)
        {
            _swapRest = _config.SwapEvery;
            int waits = _planted.FindLastIndex(one => (one.At - Body.At).magnitude > 4f);
            if (waits < 0 && Room <= 0)
            {
                // No echo is free for it: it rolls out from among them.
                Slip(off);
                return;
            }

            Vector2 to = waits >= 0 ? _planted[waits].At : FreePlace();
            if (waits >= 0)
            {
                _planted.RemoveAt(waits);
            }

            Body.Enter(DoubleAct.Change, _config.SwapTime);
            _helper = Helping(DoubleHelp.Change, to, to, _config.SwapTime);
            Tell(DoubleEventKind.Leaves, Body);
        }

        /// <summary>As far from all of them as it gets.</summary>
        Vector2 FreePlace()
        {
            Vector2 best = Body.At;
            float most = 0f;
            for (int i = 0; i < 12; i++)
            {
                Vector2 at = _ground.Inside(Body.At + DoubleStroke.Forward(i * 30f) * _config.SwapFar);
                float least = (at - Body.At).magnitude;
                for (int id = 0; id < _foes.Length; id++)
                {
                    least = Alive(id) ? Mathf.Min(least, (_foes[id].At - at).magnitude) : least;
                }

                if (least > most + 0.05f)
                {
                    (best, most) = (at, least);
                }
            }

            return best;
        }

        void ChangePlaces()
        {
            Vector2 was = Body.At;
            if (_helper != null)
            {
                Body.At = _helper.At;
                _playing.Remove(_helper);
                _helper = null;
            }

            int near = Nearest(was);
            Body.Heading = DoubleStroke.Heading(_foes[near].At - Body.At);
            Tell(DoubleEventKind.Changed, Body);
            _events.Add(new DoubleEvent(DoubleEventKind.Changed, Body, was));
            if (Room > 0)
            {
                // Among them stands its echo now, and strikes as it struck before.
                const float Gathers = 0.15f;
                var stroke = new DoubleStroke(_config, DidBefore(null), DoubleRhythm.Plain, Body.Style, near, _config.EchoDamage);
                _planted.Add(new DoublePlanted
                {
                    Of = stroke, Style = Body.Style, Scale = _config.EchoDamage, In = Gathers, Whole = Gathers, At = was,
                    Heading = DoubleStroke.Heading(_foes[near].At - was), Aims = true,
                });
            }

            Next();
        }

        int Nearest(Vector2 at)
        {
            int near = First;
            for (int i = 0; i < _foes.Length; i++)
            {
                near = Alive(i) && (_foes[i].At - at).sqrMagnitude < (_foes[near].At - at).sqrMagnitude ? i : near;
            }

            return near;
        }

        /// <summary>Whoever opened it with their parry has broken its echoes as well.</summary>
        void Shatter()
        {
            foreach (DoublePlanted one in _planted)
            {
                _events.Add(new DoubleEvent(DoubleEventKind.EchoBurst, one.Stands, one.At));
            }

            foreach (DoubleFighter one in _playing)
            {
                Tell(DoubleEventKind.EchoBurst, one);
            }

            _planted.Clear();
            _playing.Clear();
            _helper = null;
        }

        /// <summary>
        /// An echo of theirs met one of its own, whatever that one was about: it strikes nobody any more. Their blades hold each other for a
        /// moment, and then it flies to pieces.
        /// </summary>
        DoubleWound MeetEcho(DoubleFighter who)
        {
            DoubleFighter held = who;
            int waits = _planted.FindIndex(one => one.Stands == who);
            if (who == Hunter && IsHunting)
            {
                held = new DoubleFighter(isBody: false) { At = who.At, Heading = who.Heading, Height = who.Height, Style = who.Style, Target = who.Target, Stroke = who.Stroke };
                _hunts = _config.HunterEvery;
                Hunter.Enter(DoubleAct.Away);
                _playing.Add(held);
            }
            else if (waits >= 0)
            {
                _planted.RemoveAt(waits);
                _playing.Add(held);
            }
            else if (!_playing.Contains(who))
            {
                return new DoubleWound(DoubleTaken.Missed, BlowRead.Ordinary, 0f);
            }

            (DoubleStroke stroke, float height) = (held.Stroke, held.Height);
            held.Enter(DoubleAct.Met, _config.MeetTime);
            // It stays in the middle of what it did.
            (held.Stroke, held.Height, held.Velocity) = (stroke, height, Vector2.zero);
            Tell(DoubleEventKind.EchoesMet, held);
            Foil(held);
            return new DoubleWound(DoubleTaken.Cut, BlowRead.Ordinary, 0f);
        }

        /// <summary>Somebody got the echo that was to help it: nobody strikes its blade, throws it or changes places with it now.</summary>
        void Foil(DoubleFighter echo)
        {
            if (echo != _helper)
            {
                return;
            }

            _helper = null;
            if (Body.Act == DoubleAct.Called || Body.Act == DoubleAct.Change)
            {
                Open(Body, _config.FoiledOpen, knocked: true);
            }
        }

        /// <summary>It doesn't stand over anybody any more, and not again at once.</summary>
        void LeaveTheFallen()
        {
            if (_over >= 0)
            {
                _over = -1;
                _guards = _config.GuardFor + 2f;
            }
        }

        // ---- All of them at once ---------------------------------------------------------------------------------------------

        void StruckFromBehind(int player)
        {
            _backs = player == _behind ? _backs + 1 : 1;
            _behind = player;
        }

        /// <summary>Somebody used the time in which it struck at another: they are next, also when its row was over. Once in each row.</summary>
        bool AnswersItsBack()
        {
            if (Tricks <= 0f || _answeredBack || _quotes || _split || _backs < _config.BackBears || _behind == Body.Target || !Alive(_behind))
            {
                return false;
            }

            _answeredBack = true;
            _extra = !GoesOn;
            Body.Target = _behind;
            return true;
        }

        /// <summary>In the middle of a row it turns to somebody else.</summary>
        void GoOnAtAnother()
        {
            int next = Other(Body.Target);
            if (Several && !_split && !_quotes && (_foes[next].At - Body.At).magnitude < OtherReach && Tries(_config.OtherChance))
            {
                Body.Target = next;
            }
        }

        /// <summary>Somebody near enough drinks. True if an echo throws it at them; otherwise it takes the attack that reaches them first.</summary>
        bool AnswersDrinker()
        {
            if (_drinkFor <= 0f || _quotes || _split || !Alive(_drinker))
            {
                return false;
            }

            _drinkFor = 0f;
            Body.Target = _drinker;
            Body.Breath = 0f;
            if ((_foes[_drinker].At - Body.At).magnitude > _config.ThrownFrom * 0.6f && MayCall)
            {
                Call(DoubleHelp.Thrown);
                return true;
            }

            foreach (GuardMove move in _hands[Body.Style].Attacks)
            {
                Body.Plan = _config.For(move).From > _config.For(Body.Plan).From ? move : Body.Plan;
            }

            // Straight at them, without a stance or a raised sword before it.
            Body.Rhythm = DoubleRhythm.Plain;
            Body.Waited = 0.001f;
            return false;
        }

        /// <summary>Whoever keeps far away from it: an echo throws it at them.</summary>
        bool AnswersFar(float distance)
        {
            if (distance < _config.ThrownFrom || Body.Time < _config.ThrownAfter || Body.Breath > 0f || Body.Left <= 0 || _quotes || _split || !MayCall)
            {
                return false;
            }

            Call(DoubleHelp.Thrown);
            return true;
        }

        // ---- An echo lends it a hand -----------------------------------------------------------------------------------------

        /// <summary>Only while no other echo is about: what it does then is big, and nobody should have to look out for a second one.</summary>
        bool MayCall => Tricks > 0f && _helper == null && _helpRest <= 0f && !IsHunting && _planted.Count + _playing.Count == 0 && Twin.Act == DoubleAct.Away;

        void Call(DoubleHelp how)
        {
            _helpRest = _config.HelpEvery;
            Vector2 off = _foes[Body.Target].At - Body.At, way = off.sqrMagnitude > 0.01f ? off.normalized : Body.Forward;
            // Beside its blade, or at its back.
            Vector2 place = how == DoubleHelp.Struck ? Body.At + new Vector2(way.y, -way.x) * 1.05f - way * 0.45f : Body.At - way * 1.25f;
            Body.Enter(DoubleAct.Called, _config.CallTime);
            Body.Helps = how;
            _helper = Helping(how, Body.At, place, _config.CallTime);
            Tell(DoubleEventKind.Calls, _helper);
        }

        DoubleFighter Helping(DoubleHelp how, Vector2 from, Vector2 to, float lasts)
        {
            var echo = new DoubleFighter(isBody: false) { At = from, BlowFrom = from, SlipsTo = _ground.Inside(to), Heading = Body.Heading, Style = Body.Style, Target = Body.Target, Helps = how };
            echo.Enter(DoubleAct.Help, lasts);
            _playing.Add(echo);
            return echo;
        }

        /// <summary>It waits for the echo's blade or its push.</summary>
        void Called(float dt)
        {
            if (!Alive(Body.Target))
            {
                NextRound();
                return;
            }

            if (Body.Time < Body.Lasts)
            {
                Face(Body, _foes[Body.Target].At, dt);
                return;
            }

            if (_helper != null)
            {
                Tell(DoubleEventKind.Helped, _helper);
                _playing.Remove(_helper);
                _helper = null;
            }

            Begin(Body, Body.Helps == DoubleHelp.Struck ? GuardMove.ChargedHeavy : GuardMove.JumpingHeavy, DoubleRhythm.Plain, help: Body.Helps);
        }

        /// <summary>The echo steps out to its place. When the double no longer waits for it, it is gone.</summary>
        void LendAHand(DoubleFighter echo, float dt)
        {
            if (echo != _helper || Body.Act != DoubleAct.Called && Body.Act != DoubleAct.Change)
            {
                _playing.Remove(echo);
                _helper = echo == _helper ? null : _helper;
                Tell(DoubleEventKind.Joined, echo);
                return;
            }

            echo.At = Vector2.Lerp(echo.BlowFrom, echo.SlipsTo, Mathf.SmoothStep(0f, 1f, echo.Time / StepOut));
            Face(echo, echo.Helps == DoubleHelp.Struck ? Body.At : _foes[echo.Target].At, dt);
        }

        // ---- What they did, given back ---------------------------------------------------------------------------------------

        /// <summary>Whether it gives back what one of them did now: of whoever struck it last, or of another who has shown it enough.</summary>
        bool MayQuote(out int whom)
        {
            whom = -1;
            if (Tricks <= 0f || _quoteRest > 0f || Twins || Twin.Act != DoubleAct.Away || Pair && !Several)
            {
                return false;
            }

            for (int i = 0; i < _foes.Length && whom != _struckBy; i++)
            {
                whom = Alive(i) && Memory.LastBlows(i).Count > 1 && (whom < 0 || i == _struckBy) ? i : whom;
            }

            return whom >= 0 && Tries(_config.QuoteChance);
        }

        void Quote(int whom)
        {
            _quoteRest = _config.QuoteEvery;
            Chain.End();
            _quotes = true;
            _quote.Clear();
            _quote.AddRange(Memory.LastBlows(whom));
            Body.Style = Body.Target = whom;
            // The round is over with it.
            Body.Left = 1;
            Body.Enter(DoubleAct.Quote, _config.QuoteTime);
            Tell(DoubleEventKind.Quotes, Body);
        }

        void Quoting(float dt)
        {
            if (!Alive(Body.Target))
            {
                NextRound();
                return;
            }

            Face(Body, _foes[Body.Target].At, dt);
            if (Body.Time >= Body.Lasts)
            {
                Go(Body, 0f);
            }
        }

        void EndQuote()
        {
            _quotes = false;
            _quote.Clear();
        }

        // ---- It doesn't end where they expect --------------------------------------------------------------------------------

        /// <summary>How this combo ends. Whoever parried its last cut meets one after it the next time.</summary>
        DoubleEnding EndingOf(DoubleFighter who, GuardMove move)
        {
            if (move != GuardMove.LightCombo || Tricks <= 0f || _quotes)
            {
                return DoubleEnding.Round;
            }

            if (who.IsBody && _parriedThird)
            {
                _parriedThird = false;
                return DoubleEnding.Fourth;
            }

            float roll = Roll() / Mathf.Min(1f, Tricks);
            return roll < _config.HeavyEndChance ? DoubleEnding.Heavy
                : Part >= 2 && roll < _config.HeavyEndChance + _config.FourthChance ? DoubleEnding.Fourth : DoubleEnding.Round;
        }

        // ---- Together with an echo -------------------------------------------------------------------------------------------

        void Remember(GuardMove move)
        {
            _did.Remove(move);
            _did.Add(move);
        }

        /// <summary>
        /// The last thing it did in this fight that a blade can hold, in one blow if there is such a one: an echo only repeats what was.
        /// </summary>
        /// <param name="but">What it does right now, if there is anything else.</param>
        GuardMove DidBefore(GuardMove? but)
        {
            for (int round = 0; round < 2; round++)
            {
                for (int i = _did.Count - 1; i >= 0; i--)
                {
                    GuardMove move = _did[i];
                    if (move != but && move != GuardMove.ChargedHeavy && move != GuardMove.JumpingHeavy && (move != GuardMove.LightCombo || round > 0))
                    {
                        return move;
                    }
                }
            }

            return but ?? (_did.Count > 0 ? _did[_did.Count - 1] : GuardMove.LightCombo);
        }

        /// <summary>
        /// The first attack of the second part always is one of a pair: there everybody sees where its echoes come from. Not one that comes
        /// twice: it would be in its own echo's way.
        /// </summary>
        bool StrikesInPair(DoubleStroke stroke) => Tricks > 0f && stroke.Rhythm != DoubleRhythm.Twice && Part >= 2 && !Twins && Twin.Act == DoubleAct.Away && !IsHunting && Room > 0 && (!_showedEcho || Tries(_config.PairChance));

        /// <summary>An echo steps out of it, to the other side of whoever it strikes at or to their partner, and its blow comes right after the double's last.</summary>
        void PlantPartner(DoubleStroke stroke)
        {
            _showedEcho = true;
            int style = Several || Pair ? Other(stroke.Style) : stroke.Style, target = Several && Roll() < 0.4f ? Other(stroke.Target) : stroke.Target;
            GuardMove move = DidBefore(stroke.Move);
            var echo = new DoubleStroke(_config, move, DoubleRhythm.Plain, style, target, _config.EchoDamage);
            Vector2 prey = _foes[target].At, off = prey - Body.At, way = off.sqrMagnitude > 0.01f ? off.normalized : Body.Forward;
            float far = Mathf.Min(3.2f, _config.For(move).From * 0.85f);
            Vector2 at = _ground.Inside(prey + way * far);
            if ((at - prey).magnitude < 1.4f)
            {
                // The edge is behind them: beside them, then.
                at = _ground.Inside(prey + new Vector2(way.y, -way.x) * far);
            }

            bool alone = !Pair && !Relentless;
            float lands = stroke.AllBlows[stroke.AllBlows.Length - 1].At + (alone ? _config.PairApartAlone : _config.PairApart);
            float after = Mathf.Max(StepOut + 0.1f, lands - echo.Windup);
            // Alone it has put its own blade down before the echo raises its.
            after = alone ? Mathf.Max(after, stroke.Length + 0.05f) : after;
            _planted.Add(new DoublePlanted
            {
                Of = echo, Style = style, Scale = _config.EchoDamage, In = after, Whole = after, At = at, Heading = DoubleStroke.Heading(prey - at),
                Aims = true, Paired = true, Out = Body.At,
            });
            Tell(DoubleEventKind.EchoPlanted, Body);
        }

        /// <summary>Until the echo of a pair has struck as well (s).</summary>
        float PairLeft
        {
            get
            {
                float left = 0f;
                foreach (DoublePlanted one in _planted)
                {
                    left = one.Paired ? Mathf.Max(left, one.In + one.Of.AllBlows[one.Of.AllBlows.Length - 1].At) : left;
                }

                foreach (DoubleFighter one in _playing)
                {
                    left = one.Paired && one.Stroke != null ? Mathf.Max(left, one.Stroke.AllBlows[one.Stroke.AllBlows.Length - 1].At - one.Stroke.Time) : left;
                }

                return left;
            }
        }

        /// <summary>It and an echo never strike the same one at the same moment: whoever would, waits a little.</summary>
        bool Yields(DoubleFighter who, float dt)
        {
            if (Tricks <= 0f || who.Yielded > YieldsMost || !Collides(who, new DoubleStroke(_config, who.Plan, who.Rhythm, who.Style, who.Target)))
            {
                return false;
            }

            who.Yielded += dt;
            return true;
        }

        /// <summary>The same for an echo that waits for its turn. One of a pair has its moment already.</summary>
        bool Yields(DoublePlanted one, float dt)
        {
            if (Tricks <= 0f || one.Paired || one.Held > YieldsMost || !Collides(null, one.Of))
            {
                return false;
            }

            one.Held += dt;
            one.In = 0f;
            return true;
        }

        /// <summary>Would a blow of this stroke, if it began now, fall together with one of somebody else on the same player?</summary>
        /// <param name="who">Whose it is; null for an echo that waits: that one makes way for the others, and not they for it.</param>
        bool Collides(DoubleFighter who, DoubleStroke mine)
        {
            bool With(DoubleFighter other) =>
                other != who && other.Act == DoubleAct.Attack && other.Stroke.Target == mine.Target && AtOnce(mine, 0f, other.Stroke, other.Stroke.Time);
            return With(Body) || With(Twin) || With(Hunter) || _playing.Exists(With)
                || who != null && _planted.Exists(one => one.Of.Target == mine.Target && AtOnce(mine, 0f, one.Of, -one.In));
        }

        /// <summary>Two strokes, each so far on its way (s): would a blow of the one fall together with one of the other?</summary>
        bool AtOnce(DoubleStroke a, float onA, DoubleStroke b, float onB)
        {
            foreach (DoubleBlow one in a.AllBlows)
            {
                foreach (DoubleBlow other in b.AllBlows)
                {
                    float first = one.At - onA, second = other.At - onB;
                    if (first > 0f && second > 0f && Mathf.Abs(first - second) < _config.NeverWithin)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // ---- The last part: the two of it ------------------------------------------------------------------------------------

        /// <summary>
        /// Whom each of the two takes: the first time each has one of them. Later both also go at the same one, from two sides, one blow after
        /// the other; or they change over after their first attack.
        /// </summary>
        void ShareOut()
        {
            _bothAtOne = _led = Body.ChangesOver = Twin.ChangesOver = false;
            if (Tricks <= 0f || _splits++ == 0)
            {
                return;
            }

            float roll = Roll();
            if (roll < _config.BothAtOneChance)
            {
                _bothAtOne = true;
                Twin.Target = Body.Target;
            }
            else if (roll < _config.BothAtOneChance + _config.ChangeOverChance)
            {
                Body.ChangesOver = Twin.ChangesOver = true;
            }
        }

        /// <summary>Its other self stands on the far side of the one they both go at, until the double has begun.</summary>
        bool WaitsForItsTurn => _split && _bothAtOne && !_led && Body.Left > 0;

        /// <summary>Round them, to where they have the double in their back or its echo.</summary>
        void GoBeyond(float dt)
        {
            const float Near = 2.4f;
            Vector2 target = _foes[Twin.Target].At, off = Twin.At - target;
            float far = off.magnitude, angle = far > 0.1f ? DoubleStroke.Heading(off) : Twin.Heading;
            float turns = _config.RunSpeed / Mathf.Max(1.2f, far) * Mathf.Rad2Deg * dt;
            angle = Mathf.MoveTowardsAngle(angle, DoubleStroke.Heading(target - Body.At), turns);
            far = Mathf.MoveTowards(far, Near, _config.RunSpeed * 0.7f * dt);
            Twin.At = target + DoubleStroke.Forward(angle) * far;
        }

        /// <summary>An attack begins. If both go at the same one, the other's blow is to fall right after the double's last.</summary>
        void Lead(DoubleFighter who)
        {
            _backs = who.IsBody ? 0 : _backs;
            if (!_split || !_bothAtOne)
            {
                return;
            }

            if (who == Twin)
            {
                _led = false;
            }
            else if (who.IsBody && Twin.Act == DoubleAct.Stalk)
            {
                _led = true;
                float last = who.Stroke.AllBlows[who.Stroke.AllBlows.Length - 1].At;
                Twin.Breath = Mathf.Max(Twin.Breath, last + _config.PairApart - _config.For(Twin.Plan).Windup);
            }
        }
    }
}
