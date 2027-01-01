using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What it does from one tick to the next.</summary>
    public sealed partial class DoubleBrain
    {
        /// <summary>It walks round its target at this pace while it isn't ready (m/s), and turns this fast (degrees per second).</summary>
        const float CircleSpeed = 2.4f, StalkTurn = 620f;

        /// <summary>Nobody's body is nearer to it than this while it walks (m).</summary>
        const float Elbow = 1.15f;

        /// <summary>The way round to the other side between two blows of a pair (s), and how much sooner the second comes.</summary>
        const float RoundTime = 0.3f, SecondHaste = 0.8f;

        void Act(DoubleFighter who, float dt)
        {
            who.Time += dt;
            Vector2 before = who.At;
            switch (who.Act)
            {
                case DoubleAct.Stalk:
                    Stalk(who, dt);
                    break;
                case DoubleAct.TurnOver when who.Time >= _config.TurnOverTime:
                    TurnedOver();
                    break;
                case DoubleAct.TurnOver:
                    Face(who, _foes[who.Target].At, dt);
                    break;
                case DoubleAct.Attack:
                    Attack(who, dt);
                    break;
                case DoubleAct.Open when who.Time >= who.Lasts:
                    Next();
                    break;
                case DoubleAct.Stance:
                    Stance(dt);
                    break;
                case DoubleAct.Riposte:
                    Riposte(dt);
                    break;
                case DoubleAct.Slip:
                    Slipping(who, dt);
                    break;
                case DoubleAct.Snap:
                    Snap(dt);
                    break;
                case DoubleAct.Break when who.Time >= who.Lasts:
                    NextRound();
                    break;
                case DoubleAct.Send when who.Time >= who.Lasts:
                    Sent();
                    break;
                case DoubleAct.Send:
                    Face(who, _foes[Several ? Other(who.Target) : who.Target].At, dt);
                    break;
                case DoubleAct.Quote:
                    Quoting(dt);
                    break;
                case DoubleAct.Called:
                    Called(dt);
                    break;
                case DoubleAct.Change when who.Time >= who.Lasts:
                    ChangePlaces();
                    before = who.At;
                    break;
                case DoubleAct.Change when _helper != null:
                    Face(who, _helper.At, dt);
                    break;
            }

            who.At = _ground.Inside(who.At);
            who.Velocity = dt > 0f ? (who.At - before) / dt : Vector2.zero;
        }

        void Face(DoubleFighter who, Vector2 at, float dt)
        {
            Vector2 off = at - who.At;
            if (off.sqrMagnitude > 0.01f)
            {
                who.Heading = Mathf.MoveTowardsAngle(who.Heading, DoubleStroke.Heading(off), StalkTurn * dt);
            }
        }

        // ---- What comes next ------------------------------------------------------------------------------------------------

        /// <summary>It is free again: the next attack of this round, or a new round.</summary>
        void Next()
        {
            _second = false;
            if (_split)
            {
                if (--Body.Left <= 0)
                {
                    Rest(Body);
                }
                else
                {
                    Go(Body, Breath);
                }

                return;
            }

            bool someoneFell = Fallen >= 0 && _guards <= 0f;
            // The more they are, the longer each of them waits for their turn.
            int next = Other(Body.Target);
            bool leftAlone = Alive(next) && _quiet[next] > _config.LeftAlone * Mathf.Max(1, Living - 1);
            if (--Body.Left <= 0 || someoneFell || leftAlone || !Alive(Body.Target))
            {
                NextRound();
            }
            else
            {
                Go(Body, Breath);
            }
        }

        /// <summary>Between two attacks; less in each part.</summary>
        float Breath => _config.Breath * _config.BreathInPart[Part - 1];

        /// <summary>In the last part each of the two has one of them for themselves; of three or four the others are next.</summary>
        bool Twins => Part == 3 && Several;

        void NextRound()
        {
            _over = -1;
            _split = false;
            EndQuote();
            Join();
            int fallen = Fallen;
            if (fallen >= 0 && _guards <= 0f)
            {
                // It stands over whoever lies there.
                _over = fallen;
                Body.Enter(DoubleAct.Stalk);
                return;
            }

            Body.Left = Twins ? _config.TwinAttacks : _random.Next(_config.RoundLeast, _config.RoundMost + 1);
            if (Several)
            {
                int target = Body.Target < 0 || !Alive(Body.Target) ? First : Other(Body.Target);
                int style = Twins ? target : Other(target);
                Body.Target = target;
                if (style != Body.Style || Twins)
                {
                    Body.Style = style;
                    Body.Enter(DoubleAct.TurnOver);
                    Tell(DoubleEventKind.TurnedOver, Body);
                    return;
                }
            }
            else
            {
                Body.Target = First;
                if (Pair && Body.Style == Body.Target)
                {
                    Body.Style = Other(Body.Target);
                    Body.Enter(DoubleAct.TurnOver);
                    Tell(DoubleEventKind.TurnedOver, Body);
                    return;
                }
            }

            Go(Body, Breath);
        }

        void TurnedOver()
        {
            if (Twins)
            {
                // Its echo steps out of it, to the other side.
                Twin.At = Body.At;
                Twin.Heading = Body.Heading;
                Twin.Style = Twin.Target = Other(Body.Target);
                Twin.Left = _config.TwinAttacks;
                _twinStrain = 0f;
                _split = true;
                Tell(DoubleEventKind.Split, Twin);
                ShareOut();
                Go(Twin, Breath);
            }

            Go(Body, Breath);
        }

        /// <summary>One of the two has done its share. When both have, they are one again, and it stands still.</summary>
        void Rest(DoubleFighter who)
        {
            if (who == Twin)
            {
                Join();
            }
            else
            {
                // Its echo may still be at it; until then it keeps moving.
                Body.Left = 0;
                Go(Body, 0f);
            }

            if (_split && Twin.Act == DoubleAct.Away && Body.Left <= 0 && Body.Act == DoubleAct.Stalk)
            {
                _split = false;
                Open(Body, _config.StillTime);
            }
        }

        void Join()
        {
            if (Twin.Act != DoubleAct.Away)
            {
                Tell(DoubleEventKind.Joined, Twin);
                Twin.Enter(DoubleAct.Away);
            }
        }

        /// <summary>On its way to the next attack.</summary>
        void Go(DoubleFighter who, float breath)
        {
            who.Enter(DoubleAct.Stalk);
            who.Breath = BossNumbers.Rest(breath);
            who.Waited = 0f;
            who.Ready = false;
            who.Side = Chance() < 0.5f ? 1f : -1f;
            who.Plan = _hands[who.Style].Pick(Part == 3, out who.Rhythm);
            if (who.IsBody && _quote.Count > 0)
            {
                who.Plan = _quote[0];
                who.Rhythm = DoubleRhythm.Plain;
                _quote.RemoveAt(0);
            }

            if (who.ChangesOver && who.Left < _config.TwinAttacks)
            {
                who.ChangesOver = false;
                who.Target = Other(who.Target);
            }
        }

        void Open(DoubleFighter who, float time, bool knocked = false)
        {
            Chain.End();
            EndQuote();
            _taken = 0f;
            _backs = 0;
            _answeredBack = _extra = false;

            // Until somebody has struck it while it was open, it stays so for longer: that is how one learns when it hurts.
            who.Enter(DoubleAct.Open, _lessons > 0 ? Mathf.Max(time, _config.FirstOpen) : time);
            who.Knocked = knocked;
            _lessons = Mathf.Max(0, _lessons - 1);
            Tell(DoubleEventKind.Opened, who);
        }

        // ---- On its feet ----------------------------------------------------------------------------------------------------

        void Stalk(DoubleFighter who, float dt)
        {
            if (who.IsBody && _over >= 0)
            {
                GoOver(dt);
                return;
            }

            if (!Alive(who.Target))
            {
                if (who.IsBody)
                {
                    NextRound();
                }
                else
                {
                    Rest(who);
                }

                return;
            }

            if (who.IsBody && AnswersDrinker())
            {
                return;
            }

            Vector2 target = _foes[who.Target].At, off = target - who.At;
            float distance = off.magnitude, from = _config.For(who.Plan).From;
            who.Breath -= dt;
            Face(who, target, dt);
            if (who.IsBody && AnswersFar(distance))
            {
                return;
            }

            if (who.Time > _config.ReachAfter && who.Time - dt <= _config.ReachAfter && distance > from)
            {
                foreach (GuardMove move in _hands[who.Style].Attacks)
                {
                    who.Plan = _config.For(move).From > _config.For(who.Plan).From ? move : who.Plan;
                }

                from = _config.For(who.Plan).From;
            }

            if (who.IsBody && _baits <= 0f && Twin.Act == DoubleAct.Away && Expects(out Vector2 at))
            {
                _baits = _config.BaitEvery;
                who.Heading = DoubleStroke.Heading(at - who.At);
                who.Enter(DoubleAct.Snap);
                Tell(DoubleEventKind.Baited, who);
                return;
            }

            bool rests = who.IsBody && who.Left <= 0;
            if (who == Twin && WaitsForItsTurn)
            {
                GoBeyond(dt);
            }
            else if (distance > from * 0.92f || rests && distance > 4f)
            {
                // To where they will be: nobody gets away by running in circles.
                float speed = who.Time > _config.ChaseAfter ? _config.ChaseSpeed : _config.RunSpeed;
                Vector2 there = _ground.Inside(target + _runs[who.Target] * Mathf.Min(1.4f, distance / speed)) - who.At;
                who.At += there.normalized * Mathf.Min(speed * dt, there.magnitude);
            }
            else
            {
                // Round them, never still. Too near, and it gives way.
                Vector2 away = distance > 0.01f ? -off / distance : Vector2.up;
                var aside = new Vector2(away.y, -away.x);
                float back = distance < Elbow + 0.6f ? 1f : 0f;
                Vector2 step = (aside * who.Side + away * back).normalized * (CircleSpeed * dt);
                if (_ground.Inside(who.At + step * 8f) != who.At + step * 8f)
                {
                    who.Side = -who.Side;
                }

                who.At += step;
            }

            who.Ready = who.Breath <= 0f && distance <= from && Vector2.Angle(off, who.Forward) < 35f;
            if (rests || !who.Ready || who == Twin && WaitsForItsTurn)
            {
                return;
            }

            // The two strike together, if one of them needn't wait too long.
            DoubleFighter other = who.IsBody ? Twin : Body;
            if (Twin.Act != DoubleAct.Away && !(_split && _bothAtOne) && other.Act == DoubleAct.Stalk && other.Left > 0 && !other.Ready && who.Waited < _config.TwinWait)
            {
                who.Waited += dt;
                return;
            }

            if (who.IsBody && !Pair && !Relentless && (IsHunting || EchoIsNear(who)) || Yields(who, dt))
            {
                return;
            }

            bool free = who.IsBody && who.Waited <= 0f && !Chain.IsRunning && !_quotes;
            if (free && MaySend && Roll() < _config.HunterChance * Tricks)
            {
                Send();
                return;
            }

            if (free && Twin.Act == DoubleAct.Away && distance < 4f && _quiet[who.Target] < _config.LeftAlone * 0.6f && !_stood && Waits(who))
            {
                // Never twice without an attack between them.
                _stood = true;
                TakeStance();
                return;
            }

            if (free && MayQuote(out int whom))
            {
                Quote(whom);
                return;
            }

            if (who.IsBody && Part >= 2 && !_quotes && distance > 1.8f && MayCall && Tries(_config.StruckChance))
            {
                Call(DoubleHelp.Struck);
                return;
            }

            // One chance for the stance, and none on every tick it stays near.
            who.Waited = 0.001f;
            Begin(who, who.Plan, who.Rhythm);
        }

        /// <summary>Whether it takes up its stance now: more often against somebody who parries a lot themselves.</summary>
        bool Waits(DoubleFighter who) => _hands[who.Style].Habit == GuardMove.Parry ? Chance() < _config.StanceChance : Roll() < _config.StanceAnyway * Mathf.Min(1f, Tricks);

        /// <summary>Whether it holds this blow back: one that comes out of a roll, and later on the one it does most.</summary>
        bool ComesLate(GuardMove move, bool rolled = false, bool most = false)
        {
            float chance = rolled || move == GuardMove.DashSlash ? _config.LateChance : most && Part >= 2 ? _config.HoldChance : 0f;
            return chance > 0f && Roll() < chance * Mathf.Min(1f, Tricks);
        }

        /// <summary>Alone an echo never plays at the same time as an attack of its own.</summary>
        bool EchoIsNear(DoubleFighter who)
        {
            if (_playing.Count > 0)
            {
                return true;
            }

            // It may still hold its blow back, or let another one follow.
            float needs = new DoubleStroke(_config, who.Plan, who.Rhythm, 0, 0).Length + 0.15f + (Tricks > 0f ? _config.HeldBack + _config.FourthCut : 0f);
            return _planted.Exists(one => one.In < needs);
        }

        /// <summary>Somebody strikes the way it has seen a thousand times, and it is too far away to be hit.</summary>
        bool Expects(out Vector2 at)
        {
            at = default;
            for (int i = 0; i < _foes.Length; i++)
            {
                if (!Alive(i) || !_foes[i].Strikes.HasValue)
                {
                    continue;
                }

                GuardMove move = _foes[i].Strikes.Value;
                float distance = (_foes[i].At - Body.At).magnitude;
                bool carries = move == GuardMove.RollingLunge || move == GuardMove.JumpingHeavy || move == GuardMove.DashSlash;
                if (Memory.Read(i, move) == BlowRead.Known && distance > _config.BaitFrom + (carries ? 1.6f : 0f) && distance < _config.BaitTo)
                {
                    at = _foes[i].At;
                    return true;
                }
            }

            return false;
        }

        // ---- Striking -------------------------------------------------------------------------------------------------------

        void Begin(DoubleFighter who, GuardMove move, DoubleRhythm rhythm, float haste = 1f, bool rolled = false, DoubleHelp help = DoubleHelp.None)
        {
            who.Enter(DoubleAct.Attack);
            who.BlowSeen = -1;
            bool late = help == DoubleHelp.None && !_quotes && ComesLate(move, rolled, rhythm == DoubleRhythm.Plain && move == _hands[who.Style].Attacks[0]);
            float scale = who.IsBody ? 1f : _config.EchoDamage;
            DoubleEnding ending = EndingOf(who, move);
            who.Stroke = new DoubleStroke(_config, move, rhythm, who.Style, who.Target, scale, haste, rolled, late, ending, help);
            if ((late || ending != DoubleEnding.Round) && Collides(who, who.Stroke))
            {
                // Then it does it the usual way: for that one it has looked out already.
                who.Stroke = new DoubleStroke(_config, move, rhythm, who.Style, who.Target, scale, haste, rolled);
            }

            _stood &= !who.IsBody;
            Lead(who);
            who.Stroke.Begin(who.At, who.Heading, who.Side);
            _quiet[who.Target] = 0f;
            Tell(DoubleEventKind.Began, who);
            if (!who.IsBody || _second)
            {
                return;
            }

            _attacks++;
            Remember(move);
            if (_brokeCharge && move == GuardMove.ChargedHeavy && help == DoubleHelp.None && Tricks > 0f)
            {
                _brokeCharge = false;
                who.Stroke.IsGuarded = true;
            }

            if (_quotes)
            {
                return;
            }

            if (!_extra)
            {
                Chain.Attack(Roll());
            }

            if (help != DoubleHelp.None)
            {
                // No echo repeats one that an echo has helped with: it would come without its long beginning.
                _echoedLast = false;
                return;
            }

            bool habit = _hands[who.Style].Habit == GuardMove.Echo && !_echoedLast && Chance() < _config.EchoChance;
            if (StrikesInPair(who.Stroke))
            {
                PlantPartner(who.Stroke);
            }
            else if (Part >= 2 && !Twins && _attacks % _config.EchoEvery == 0)
            {
                Plant(who.Stroke, Several || Pair ? Other(who.Style) : who.Style, _config.EchoDamage);
                PlantMore();
            }
            else if (habit)
            {
                Plant(who.Stroke, who.Style, _config.HabitEchoDamage);
            }

            _echoedLast = habit;
        }

        void Plant(DoubleStroke stroke, int style, float scale)
        {
            if (Room <= 0)
            {
                return;
            }

            float after = (Together ? _config.EchoAfter : _config.EchoAfterAlone) + (2f * Roll() - 1f) * _config.EchoSpread * Mathf.Min(1f, Tricks);
            _planted.Add(new DoublePlanted { Of = stroke, Style = style, Scale = scale, In = after, Whole = after, At = Body.At, Heading = Body.Heading });
            Tell(DoubleEventKind.EchoPlanted, Body);
        }

        /// <summary>Further echoes of it (N353): each from another side, with another of its moves, and nobody knows how long it waits.</summary>
        void PlantMore()
        {
            for (int i = 1; i < _config.EchoesMost && Room > 0 && _planted.Count > 0 && Roll() < _config.EchoMore * Tricks; i++)
            {
                DoublePlanted last = _planted[_planted.Count - 1];
                System.Collections.Generic.IReadOnlyList<GuardMove> attacks = _hands[Body.Style].Attacks;
                GuardMove move = attacks[_dice.Next(attacks.Count)];
                Vector2 target = _foes[Body.Target].At;
                float round = DoubleStroke.Heading(Body.At - target) + (i % 2 == 1 ? 1f : -1f) * (105f + 40f * Roll());
                Vector2 at = _ground.Inside(target + DoubleStroke.Forward(round) * (_config.For(move).From * 0.85f));
                float after = last.In + _config.EchoApart + Roll() * _config.EchoSpread;
                _planted.Add(new DoublePlanted
                {
                    Of = new DoubleStroke(_config, move, DoubleRhythm.Plain, last.Style, Body.Target, _config.EchoDamage), Style = last.Style, Scale = _config.EchoDamage,
                    In = after, Whole = after, At = at, Heading = DoubleStroke.Heading(target - at), Aims = true,
                });
                _events.Add(new DoubleEvent(DoubleEventKind.EchoPlanted, Body, at));
            }
        }

        void Attack(DoubleFighter who, float dt)
        {
            DoubleStroke stroke = who.Stroke;
            float before = stroke.Time;
            stroke.Tick(dt, _foes[stroke.Target].At, ref who.At, ref who.Heading, _ground);
            who.At = _ground.Inside(who.At);
            who.Height = stroke.Height(stroke.Time);
            if (stroke.Ending == DoubleEnding.Heavy && before < stroke.AllBlows[1].At + 0.13f && stroke.Time >= stroke.AllBlows[1].At + 0.13f)
            {
                Tell(DoubleEventKind.DrawsBack, who);
            }

            if (stroke.Move == GuardMove.ChargedHeavy && stroke.Help == DoubleHelp.None)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (before < stroke.Flash(i) && stroke.Time >= stroke.Flash(i))
                    {
                        Tell(DoubleEventKind.Flashed, who);
                    }
                }
            }

            for (int i = 0; i < stroke.AllBlows.Length; i++)
            {
                DoubleBlow blow = stroke.AllBlows[i];
                if (stroke.Time < blow.At || before > blow.At + _config.BlowTime)
                {
                    continue;
                }

                if (who.BlowSeen < i)
                {
                    who.BlowSeen = i;
                    who.BlowFrom = who.At;
                    Tell(stroke.Move == GuardMove.JumpingHeavy ? DoubleEventKind.Landed : DoubleEventKind.Swung, who);
                }

                Meet(who, blow, i, ref stroke.HitBy[i], blow.Straight ? who.BlowFrom : who.At, blow.Damage * stroke.Scale);
            }

            if (stroke.IsOver && who.Stroke == stroke)
            {
                Struck(who, stroke);
            }
        }

        /// <summary>Everybody in the way of a blow, each of them once.</summary>
        void Meet(DoubleFighter who, in DoubleBlow blow, int index, ref int met, Vector2 from, float damage)
        {
            bool high = who.Act == DoubleAct.Attack && (who.Stroke.Move == GuardMove.Aerial || who.Stroke.Move == GuardMove.JumpingHeavy);
            for (int id = 0; id < _foes.Length; id++)
            {
                if (!Alive(id) || (met & 1 << id) != 0 || !high && _foes[id].Height > 1.2f)
                {
                    continue;
                }

                Vector2 off = _foes[id].At - from;
                if (blow.Reaches(off, who.Forward))
                {
                    met |= 1 << id;
                    _hits.Add(new DoubleHit(id, damage, off.sqrMagnitude > 0.01f ? off.normalized : who.Forward, blow.Parryable, who, index));
                }
            }
        }

        /// <summary>Straight on into the next of its series (N351). Not at somebody whose partner is down; and with its other self beside it only as often as that strikes.</summary>
        bool GoesOn => (_quotes ? _quote.Count > 0 : Chain.GoesOn) && Alive(Body.Target) && (!Pair || Several) && (!_split || Body.Left > 1);

        void Struck(DoubleFighter who, DoubleStroke stroke)
        {
            if (who == Hunter)
            {
                Gather(_config.HunterBreath);
                return;
            }

            if (stroke.Rhythm == DoubleRhythm.Twice)
            {
                // Round to their other side, and once more.
                Vector2 off = _foes[who.Target].At - who.At;
                who.Enter(DoubleAct.Slip, RoundTime);
                who.Struck = true;
                who.Stroke = stroke;
                _second |= who.IsBody;
                who.SlipsTo = _ground.Inside(_foes[who.Target].At + (off.sqrMagnitude > 0.01f ? off.normalized : who.Forward) * 2.2f);
                Tell(DoubleEventKind.Rolled, who);
                return;
            }

            if (who.IsBody)
            {
                _second = false;
                bool back = AnswersItsBack();
                if (back || GoesOn)
                {
                    // It pays for all of them at the end.
                    who.Left = Mathf.Max(1, who.Left - 1);
                    if (!back)
                    {
                        GoOnAtAnother();
                    }

                    Go(who, Chain.Beat);
                    return;
                }

                // While its echo still has a blow to strike nobody gets at it in peace: so much longer it stands open.
                Open(who, PairLeft + (_quotes ? _config.QuoteOpen : _config.For(stroke.Move).Open * Chain.OpenShare * _config.OpenInPart[Part - 1]));
                return;
            }

            if (--who.Left <= 0)
            {
                Rest(who);
            }
            else
            {
                Go(who, Breath);
            }
        }

        // ---- Habits ---------------------------------------------------------------------------------------------------------

        int _answers = -1;
        int _answered;
        float _stepped;

        void TakeStance()
        {
            Body.Enter(DoubleAct.Stance, _over >= 0 ? _config.GuardFor : _config.StanceTime);
            Tell(DoubleEventKind.TookStance, Body);
        }

        /// <summary>To whoever lies there, and it stands over them.</summary>
        void GoOver(float dt)
        {
            if (Fallen != _over)
            {
                NextRound();
                return;
            }

            Vector2 off = _foes[_over].At - Body.At;
            Face(Body, _foes[_over].At, dt);
            if (off.magnitude > 1f)
            {
                Body.At += off.normalized * Mathf.Min(_config.RunSpeed * dt, off.magnitude);
            }
            else
            {
                TakeStance();
            }
        }

        void Stance(float dt)
        {
            Face(Body, _foes[Alive(Body.Target) ? Body.Target : Other(Body.Target)].At, dt * (_over >= 0 ? 0.5f : 0.25f));
            if (Body.Time < Body.Lasts && (_over < 0 || Fallen == _over))
            {
                return;
            }

            if (_over >= 0)
            {
                // Long enough: now it goes for the one who still stands.
                LeaveTheFallen();
            }
            else if (Tries(_config.StanceGoesOn))
            {
                // Nobody fell for it. Waiting for its sword to sink isn't always the answer.
                Go(Body, 0f);
                return;
            }

            Open(Body, _config.StanceOpen);
        }

        void Answer(int player, Vector2 off, bool counter = false)
        {
            _answers = player;
            _answered = 0;
            _stepped = 0f;
            _counter = counter;
            Chain.End();
            EndQuote();
            Body.Enter(DoubleAct.Riposte, counter ? _config.CounterTime : _config.RiposteTime);
            Body.Heading = off.sqrMagnitude > 0.01f ? DoubleStroke.Heading(off) : Body.Heading;
            Tell(DoubleEventKind.Answered, Body);
        }

        void Riposte(float dt)
        {
            if (Body.Time < Body.Lasts - 0.1f)
            {
                Face(Body, _foes[_answers].At, dt);
                return;
            }

            if (Body.Time - dt < Body.Lasts)
            {
                // One step into it, and no further than to them: its blade reaches where it hurts.
                float whole = Mathf.Clamp((_foes[_answers].At - Body.At).magnitude + _stepped - 1f, 0f, _config.RiposteStep);
                float step = Mathf.Max(0f, whole * Mathf.Clamp01((Body.Time - Body.Lasts + 0.1f) / 0.08f) - _stepped);
                _stepped += step;
                Body.At = _ground.Inside(Body.At + Body.Forward * step);
            }

            Cut(new DoubleBlow(Body.Lasts, _counter ? _config.CounterDamage : _config.RiposteDamage, _config.RiposteReach, 50f), 0.4f);
        }

        void Snap(float dt) => Cut(new DoubleBlow(_config.SnapTime, _config.SnapDamage, _config.SnapReach, 60f), _config.BaitOpen);

        /// <summary>One quick cut that is no attack of its own, and what it leaves open.</summary>
        void Cut(in DoubleBlow blow, float open)
        {
            if (Body.Time < blow.At)
            {
                return;
            }

            if (!Body.Struck)
            {
                Body.Struck = true;
                _answered = 0;
                Tell(DoubleEventKind.Swung, Body);
            }

            if (Body.Time <= blow.At + _config.BlowTime)
            {
                Meet(Body, blow, 0, ref _answered, Body.At, blow.Damage);
            }
            else if (Body.Time > blow.At + 0.18f)
            {
                Open(Body, open);
            }
        }

        /// <summary>Out of the way before the last blow of a combo, to the side of whoever strikes.</summary>
        void Slip(Vector2 off)
        {
            _rolls = _config.RollEvery;
            Vector2 away = off.sqrMagnitude > 0.01f ? -off.normalized : -Body.Forward;
            float side = Chance() < 0.5f ? 1f : -1f;
            Vector2 way = (new Vector2(away.y, -away.x) * side + away * 0.45f).normalized;
            if (_ground.Inside(Body.At + way * _config.RollLength) != Body.At + way * _config.RollLength)
            {
                way = (new Vector2(-away.y, away.x) * side + away * 0.45f).normalized;
            }

            Body.Enter(DoubleAct.Slip, _config.LeanTime + _config.RollTime);
            Body.Side = side;
            Body.SlipsTo = _ground.Inside(Body.At + way * _config.RollLength);
            _second = false;
        }

        void Slipping(DoubleFighter who, float dt)
        {
            bool round = who.Struck;
            float lean = round ? 0f : _config.LeanTime, over = who.Lasts - lean;
            if (who.Time - dt < lean && who.Time >= lean && !round)
            {
                Tell(DoubleEventKind.Rolled, who);
            }

            float gone = Mathf.SmoothStep(0f, 1f, (who.Time - lean) / over), was = Mathf.SmoothStep(0f, 1f, (who.Time - dt - lean) / over);
            if (gone > was)
            {
                Vector2 left = who.SlipsTo - who.At;
                who.At += left * ((gone - was) / Mathf.Max(0.001f, 1f - was));
                who.Heading = left.sqrMagnitude > 0.04f ? Mathf.MoveTowardsAngle(who.Heading, DoubleStroke.Heading(left), 1600f * dt) : who.Heading;
            }

            if (who.Time < who.Lasts)
            {
                return;
            }

            // It comes back with its next blow, but no sooner than one can see it and turn round (N316).
            who.Heading = DoubleStroke.Heading(_foes[who.Target].At - who.At);
            if (round)
            {
                Begin(who, who.Stroke.Move, DoubleRhythm.Plain, SecondHaste, rolled: true);
                return;
            }

            GuardMove plan = _hands[who.Style].Pick(Part == 3, out DoubleRhythm rhythm);
            Begin(who, plan, rhythm, rolled: true);
        }

        // ---- Its echoes -----------------------------------------------------------------------------------------------------

        void TickEchoes(float dt)
        {
            for (int i = _planted.Count - 1; i >= 0; i--)
            {
                DoublePlanted one = _planted[i];
                one.In -= dt;
                Leave(one);
                if (one.Aims)
                {
                    // It keeps its eye on them.
                    Vector2 off = _foes[one.Of.Target].At - one.At;
                    one.Heading = off.sqrMagnitude > 0.01f ? Mathf.MoveTowardsAngle(one.Heading, DoubleStroke.Heading(off), 240f * dt) : one.Heading;
                }

                if (one.In > 0f || Yields(one, dt))
                {
                    continue;
                }

                _planted.RemoveAt(i);
                var echo = new DoubleFighter(isBody: false) { At = one.Aims ? one.At : one.Of.From, Heading = one.Heading, Style = one.Style, Target = one.Of.Target, Paired = one.Paired };
                echo.Enter(DoubleAct.Attack);
                echo.Stroke = one.Aims ? one.Of : new DoubleStroke(one.Of, one.Style, one.Scale);
                echo.Stroke.Begin(echo.At, echo.Heading, 1f);
                _playing.Add(echo);
                Tell(DoubleEventKind.EchoPlays, echo);
            }

            for (int i = _playing.Count - 1; i >= 0; i--)
            {
                DoubleFighter echo = _playing[i];
                Vector2 before = echo.At;
                echo.Time += dt;
                if (echo.Act == DoubleAct.Met)
                {
                    if (echo.Time >= echo.Lasts)
                    {
                        _playing.RemoveAt(i);
                        Tell(DoubleEventKind.EchoBurst, echo);
                    }

                    continue;
                }

                if (echo.Act == DoubleAct.Help)
                {
                    LendAHand(echo, dt);
                    echo.Velocity = dt > 0f ? (echo.At - before) / dt : Vector2.zero;
                    continue;
                }

                PlayEcho(echo, dt);
                echo.Velocity = dt > 0f ? (echo.At - before) / dt : Vector2.zero;
                if (echo.Stroke == null || echo.Stroke.IsOver)
                {
                    _playing.RemoveAt(i);
                    Tell(DoubleEventKind.Joined, echo);
                }
            }
        }

        /// <summary>Who stands there until its turn comes. One of a pair is still on its way out of the double at first.</summary>
        static void Leave(DoublePlanted one)
        {
            DoubleFighter who = one.Stands;
            if (who.Act != DoubleAct.Waits)
            {
                who.Enter(DoubleAct.Waits);
            }

            Vector2 place = one.Aims ? one.At : one.Of.From;
            who.At = one.Out.HasValue ? Vector2.Lerp(one.Out.Value, place, Mathf.SmoothStep(0f, 1f, (one.Whole - one.In) / StepOut)) : place;
            who.Heading = one.Heading;
            who.Style = one.Style;
            who.Target = one.Of.Target;
            who.Stroke = one.Of;
        }

        void PlayEcho(DoubleFighter echo, float dt)
        {
            DoubleStroke stroke = echo.Stroke;
            float before = stroke.Time;
            stroke.Tick(dt, _foes[stroke.Target].At, ref echo.At, ref echo.Heading, _ground);
            echo.Height = stroke.Height(stroke.Time);
            for (int i = 0; i < stroke.AllBlows.Length; i++)
            {
                DoubleBlow blow = stroke.AllBlows[i];
                if (stroke.Time < blow.At || before > blow.At + _config.BlowTime)
                {
                    continue;
                }

                if (echo.BlowSeen < i)
                {
                    echo.BlowSeen = i;
                    echo.BlowFrom = echo.At;
                    Tell(stroke.Move == GuardMove.JumpingHeavy ? DoubleEventKind.Landed : DoubleEventKind.Swung, echo);
                }

                Meet(echo, blow, i, ref stroke.HitBy[i], blow.Straight ? echo.BlowFrom : echo.At, blow.Damage * stroke.Scale);
            }
        }
    }
}
