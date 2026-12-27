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
                    Go(Body, _config.Breath);
                }

                return;
            }

            bool someoneFell = Fallen >= 0 && _guards <= 0f;
            bool leftAlone = Alive(Other(Body.Target)) && _quiet[Other(Body.Target)] > _config.LeftAlone;
            if (--Body.Left <= 0 || someoneFell || leftAlone || !Alive(Body.Target))
            {
                NextRound();
            }
            else
            {
                Go(Body, _config.Breath);
            }
        }

        /// <summary>In the last part each of the two has one of them for themselves.</summary>
        bool Twins => Part == 3 && Living == 2;

        void NextRound()
        {
            _over = -1;
            _split = false;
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
            if (Living == 2)
            {
                int target = Body.Target < 0 || !Alive(Body.Target) ? 0 : Other(Body.Target);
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
                Body.Target = Alive(0) ? 0 : 1;
                if (Pair && Body.Style == Body.Target)
                {
                    Body.Style = Other(Body.Target);
                    Body.Enter(DoubleAct.TurnOver);
                    Tell(DoubleEventKind.TurnedOver, Body);
                    return;
                }
            }

            Go(Body, _config.Breath);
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
                Go(Twin, _config.Breath);
            }

            Go(Body, _config.Breath);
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
        }

        void Open(DoubleFighter who, float time, bool knocked = false)
        {
            _chained = false;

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

            Vector2 target = _foes[who.Target].At, off = target - who.At;
            float distance = off.magnitude, from = _config.For(who.Plan).From;
            who.Breath -= dt;
            Face(who, target, dt);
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
            if (distance > from * 0.92f || rests && distance > 4f)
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
            if (rests || !who.Ready)
            {
                return;
            }

            // The two strike together, if one of them needn't wait too long.
            DoubleFighter other = who.IsBody ? Twin : Body;
            if (Twin.Act != DoubleAct.Away && other.Act == DoubleAct.Stalk && other.Left > 0 && !other.Ready && who.Waited < _config.TwinWait)
            {
                who.Waited += dt;
                return;
            }

            if (who.IsBody && !Pair && EchoIsNear(who))
            {
                return;
            }

            if (who.IsBody && Twin.Act == DoubleAct.Away && _hands[who.Style].Habit == GuardMove.Parry && distance < 4f && _quiet[who.Target] < _config.LeftAlone * 0.6f && who.Waited <= 0f && !_stood && Chance() < _config.StanceChance)
            {
                // Never twice without an attack between them.
                _stood = true;
                TakeStance();
                return;
            }

            // One chance for the stance, and none on every tick it stays near.
            who.Waited = 0.001f;
            Begin(who, who.Plan, who.Rhythm);
        }

        /// <summary>Alone an echo never plays at the same time as an attack of its own.</summary>
        bool EchoIsNear(DoubleFighter who)
        {
            if (_playing.Count > 0)
            {
                return true;
            }

            float needs = new DoubleStroke(_config, who.Plan, who.Rhythm, 0, 0).Length + 0.15f;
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

        void Begin(DoubleFighter who, GuardMove move, DoubleRhythm rhythm, float haste = 1f, bool rolled = false)
        {
            who.Enter(DoubleAct.Attack);
            who.BlowSeen = -1;
            who.Stroke = new DoubleStroke(_config, move, rhythm, who.Style, who.Target, who.IsBody ? 1f : _config.EchoDamage, haste, rolled);
            _stood &= !who.IsBody;
            who.Stroke.Begin(who.At, who.Heading, who.Side);
            _quiet[who.Target] = 0f;
            Tell(DoubleEventKind.Began, who);
            if (!who.IsBody || _second)
            {
                return;
            }

            _attacks++;
            bool habit = _hands[who.Style].Habit == GuardMove.Echo && !_echoedLast && Chance() < _config.EchoChance;
            if (Part >= 2 && !Twins && _attacks % _config.EchoEvery == 0)
            {
                Plant(who.Stroke, Living == 2 || Pair ? Other(who.Style) : who.Style, _config.EchoDamage);
            }
            else if (habit)
            {
                Plant(who.Stroke, who.Style, _config.HabitEchoDamage);
            }

            _echoedLast = habit;
        }

        void Plant(DoubleStroke stroke, int style, float scale)
        {
            float after = Together ? _config.EchoAfter : _config.EchoAfterAlone;
            _planted.Add(new DoublePlanted { Of = stroke, Style = style, Scale = scale, In = after, Whole = after, At = Body.At, Heading = Body.Heading });
            Tell(DoubleEventKind.EchoPlanted, Body);
        }

        void Attack(DoubleFighter who, float dt)
        {
            DoubleStroke stroke = who.Stroke;
            float before = stroke.Time;
            stroke.Tick(dt, _foes[stroke.Target].At, ref who.At, ref who.Heading, _ground);
            who.At = _ground.Inside(who.At);
            who.Height = stroke.Height(stroke.Time);
            if (stroke.Move == GuardMove.ChargedHeavy)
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

        /// <summary>How often it goes straight on after an attack. Not in the first part, where one learns it; not at somebody whose partner is down; alone half as often.</summary>
        float Chains => Part == 1 || Pair && Living < 2 ? 0f : (Part == 2 ? _config.ChainSecond : _config.ChainThird) * (Together ? 1f : 0.5f);

        void Struck(DoubleFighter who, DoubleStroke stroke)
        {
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
                if (!_split && Alive(who.Target) && !_chained && Chance() < Chains)
                {
                    // Straight on into the next one. That one it pays for.
                    _chained = true;
                    Go(who, 0f);
                    return;
                }

                Open(who, _config.For(stroke.Move).Open);
                return;
            }

            if (--who.Left <= 0)
            {
                Rest(who);
            }
            else
            {
                Go(who, _config.Breath);
            }
        }

        // ---- Habits ---------------------------------------------------------------------------------------------------------

        int _answers = -1;
        int _answered;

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
                _over = -1;
                _guards = _config.GuardFor + 2f;
            }

            Open(Body, _config.StanceOpen);
        }

        void Answer(int player, Vector2 off)
        {
            _answers = player;
            _answered = 0;
            Body.Enter(DoubleAct.Riposte);
            Body.Heading = off.sqrMagnitude > 0.01f ? DoubleStroke.Heading(off) : Body.Heading;
            Tell(DoubleEventKind.Answered, Body);
        }

        void Riposte(float dt)
        {
            if (Body.Time < _config.RiposteTime - 0.1f)
            {
                Face(Body, _foes[_answers].At, dt);
                return;
            }

            Cut(new DoubleBlow(_config.RiposteTime, _config.RiposteDamage, _config.RiposteReach, 50f), 0.4f);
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

            // It comes back with its next blow at once, but no sooner than one can see it and turn round (N316).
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
                if (one.In > 0f)
                {
                    continue;
                }

                _planted.RemoveAt(i);
                var echo = new DoubleFighter(isBody: false) { At = one.Of.From, Heading = one.Heading, Style = one.Style, Target = one.Of.Target };
                echo.Enter(DoubleAct.Attack);
                echo.Stroke = new DoubleStroke(one.Of, one.Style, one.Scale);
                _playing.Add(echo);
                Tell(DoubleEventKind.EchoPlays, echo);
            }

            for (int i = _playing.Count - 1; i >= 0; i--)
            {
                DoubleFighter echo = _playing[i];
                Vector2 before = echo.At;
                echo.Time += dt;
                PlayEcho(echo, dt);
                echo.Velocity = dt > 0f ? (echo.At - before) / dt : Vector2.zero;
                if (echo.Stroke == null || echo.Stroke.IsOver)
                {
                    _playing.RemoveAt(i);
                    Tell(DoubleEventKind.Joined, echo);
                }
            }
        }

        void PlayEcho(DoubleFighter echo, float dt)
        {
            DoubleStroke stroke = echo.Stroke;
            float before = stroke.Time;
            stroke.Tick(dt, Vector2.zero, ref echo.At, ref echo.Heading, _ground);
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
