using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Up between its cables (N413). As each new stage begins it shoots pins into the ground at the rim and hauls itself up between them,
    /// where no blade reaches it. From there it swings through people, throws its hook down and draws the cables across the court. Every
    /// end of a cable can be struck loose for a moment, by a sword or by an echo alike; once all are loose at the same time it falls, and
    /// lies wide open. Whoever can't manage it finds it easier after a while.
    /// </summary>
    public sealed partial class CablewrightBrain
    {
        /// <summary>From here on the numbers of lines mean those of its ends (<see cref="TimeToHeavy"/>, <see cref="WrightStrike.Pin"/>).</summary>
        public const int EndLines = 2;

        // Its hand is this high above its feet, and a pin catches whoever is no further below it than this (m).
        const float HandHigh = 2.3f, Tall = 1.6f;

        // How it gets back to its place up there, and how fast it falls (m/s, m/s^2).
        const float Homeward = 13f, Climbs = 6f, Falls = 32f;

        /// <summary>At the lowest point of a swing its feet are this high, and at the far end again (m).</summary>
        const float SwingLow = 0.15f, SwingHigh = 3f;

        /// <summary>One way of a swing: down to somebody, past them and up again.</summary>
        readonly struct Pass
        {
            readonly Vector2 _from, _way;
            readonly float _far, _length, _lift;

            /// <summary>How long it takes (s).</summary>
            public readonly float Time;

            public Pass(Vector2 from, float lift, Vector2 way, float far, float length, float speed)
            {
                _from = from;
                _lift = lift;
                _way = way;
                _far = far;
                _length = length;
                Time = length / Mathf.Max(1f, speed);
            }

            public Vector2 Way => _way;
            public Vector2 At(float share) => _from + _way * Gone(share);

            /// <summary>How high its feet are there (m).</summary>
            public float Lift(float share)
            {
                float gone = Gone(share), off = gone < _far ? (_far - gone) / _far : (gone - _far) / Mathf.Max(0.5f, _length - _far);
                return SwingLow + ((gone < _far ? _lift : SwingHigh) - SwingLow) * off * off;
            }

            /// <summary>Like a pendulum: slow at both ends.</summary>
            float Gone(float share) => _length * 0.5f * (1f - Mathf.Cos(Mathf.PI * Mathf.Clamp01(share)));
        }

        readonly List<CablewrightEnd> _ends = new List<CablewrightEnd>();
        Vector2 _hangAt, _hoistFrom, _across;
        Pass _pass;
        bool _passing, _broughtDown, _lowBack;
        int _passes, _drops, _lastUp = -1, _upSame;
        float _upFor, _fallSpeed, _passed, _lowFar, _lowGone, _hookFar, _hookHigh;

        /// <summary>The ends of the cables it hangs between.</summary>
        public IReadOnlyList<CablewrightEnd> Ends => _ends;

        /// <summary>It is up between its cables, on its way there or falling: no blade reaches it.</summary>
        public bool IsUp => Phase == WrightPhase.Hoist || EndsHold || Phase == WrightPhase.Fall;

        /// <summary>Its cables hold it, and their ends can be struck.</summary>
        public bool EndsHold => Phase == WrightPhase.Hang || Phase == WrightPhase.Swing || Phase == WrightPhase.Drop || Phase == WrightPhase.Low;

        /// <summary>How high its feet are above the ground (m).</summary>
        public float Lift { get; private set; }

        /// <summary>Its hook was struck back at it: it dangles there and does nothing.</summary>
        public bool Dangles { get; private set; }

        /// <summary>On its way through somebody, not drawing back.</summary>
        public bool Swings => Phase == WrightPhase.Swing && _passing;

        /// <summary>Its cables lie at knee height and are on their way across the court.</summary>
        public bool Sweeps => Phase == WrightPhase.Low && _released && !_arrived;

        /// <summary>Where the hook hangs that draws the cables down.</summary>
        public Vector2 Hook { get; private set; }

        /// <summary>How high the hook is as it comes down (m).</summary>
        public float HookHeight => _hookHigh * Mathf.Clamp01(_pins[0].Left / Mathf.Max(0.01f, _hookFar));

        /// <summary>So many notches an end takes now.</summary>
        public int EndNeeds => _upFor >= _config.EasierAfter * 2f ? 1 : _config.EndBlows + (Standing > 3 ? 1 : 0);

        /// <summary>So long an end stays loose now (s).</summary>
        public float LooseFor => (Standing > 1 ? _config.EndLoose : _config.EndLooseAlone) + Mathf.Max(0f, _upFor - _config.EasierAfter) * _config.LooseMore;

        /// <summary>Whoever is gone meanwhile can't strike the third one: then two are enough.</summary>
        bool AllLoose
        {
            get
            {
                int loose = 0;
                foreach (CablewrightEnd end in _ends)
                {
                    loose += end.IsLoose ? 1 : 0;
                }

                return loose >= Mathf.Min(_ends.Count, Mathf.Max(2, Standing));
            }
        }

        /// <summary>Somebody, or the echo of somebody, strikes the end of one of its cables.</summary>
        /// <returns>False if that does nothing just now.</returns>
        public bool StrikeEnd(int end, bool heavy)
        {
            if (!EndsHold || end >= _ends.Count)
            {
                return false;
            }

            _ends[end].Strike(heavy ? 2 : 1, EndNeeds, LooseFor);
            if (AllLoose)
            {
                ComeDown(struck: true);
            }

            return true;
        }

        void StartHoist()
        {
            _ends.Clear();
            _upFor = 0f;
            _lastUp = -1;
            _upSame = 0;
            _hoistFrom = Position;
            _hangAt = _middle + _front;

            // On the side it does not look to as it waits: there the players are, and the picture shows all of them.
            int count = Standing > 2 ? 3 : 2;
            float apart = _config.EndsApart[Mathf.Clamp(Standing, 1, _config.EndsApart.Length) - 1];
            float first = Mathf.Atan2(-_front.x, -_front.y) * Mathf.Rad2Deg + Mathf.Lerp(-20f, 20f, (float)_dice.NextDouble()) - apart * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float turn = (first + apart * i) * Mathf.Deg2Rad;
                _ends.Add(new CablewrightEnd(_middle + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * (_radius - _config.EdgePin)));
            }

            LoseEcho();
            Enter(WrightPhase.Hoist);
        }

        void GetDown()
        {
            _ends.Clear();
            Lift = 0f;
            Dangles = false;
            _passing = false;
        }

        void TickHoist(float deltaTime)
        {
            if (Nearest(Position) is BossTarget near)
            {
                Turn(Flat(near) - Position, _config.TurnSpeed, deltaTime);
            }

            // First the pins fly, then its wheel takes it up.
            float up = Mathf.SmoothStep(0f, 1f, PhaseTime / _config.HoistTime * 2f - 1f);
            Position = Vector2.Lerp(_hoistFrom, _hangAt, up);
            Lift = _config.HangHeight * up;
            if (PhaseTime >= _config.HoistTime)
            {
                _events.Add(WrightEvent.Hoisted);
                HangOn(0.2f);
            }
        }

        void HangOn(float pause)
        {
            _pause = pause;
            Dangles = false;
            _passing = false;
            Enter(WrightPhase.Hang);
        }

        /// <summary>Whatever it does up there, its cables wait to be struck.</summary>
        void StayUp(float deltaTime)
        {
            _upFor += deltaTime;
            foreach (CablewrightEnd end in _ends)
            {
                if (end.Tick(deltaTime))
                {
                    _events.Add(WrightEvent.Gripped);
                }
            }
        }

        void ToItsPlace(float deltaTime)
        {
            Position = Vector2.MoveTowards(Position, _hangAt, Homeward * deltaTime);
            Lift = Mathf.MoveTowards(Lift, _config.HangHeight, Climbs * deltaTime);
        }

        void TickHang(float deltaTime)
        {
            StayUp(deltaTime);
            ToItsPlace(deltaTime);
            BossTarget? near = Nearest(Position);
            if (near is BossTarget one && !Dangles)
            {
                Turn(Flat(one) - Position, _config.TurnSpeed, deltaTime);
            }

            if (near == null || PhaseTime < _pause || Vector2.Distance(Position, _hangAt) > 0.3f)
            {
                return;
            }

            if (_upFor >= _config.HangLongest)
            {
                ComeDown(struck: false);
                return;
            }

            // Never the same twice.
            _lastUp = _lastUp < 0 ? _dice.Next(3) : (_lastUp + (Chance(0.5f) ? 1 : 2)) % 3;
            _drops = _stageShown > 1 ? 2 : 1;
            _passes = 2;
            Dangles = false;
            ChooseBelow();
            if (_lastUp == 2)
            {
                StartLow();
            }

            Enter(_lastUp == 0 ? WrightPhase.Swing : _lastUp == 1 ? WrightPhase.Drop : WrightPhase.Low);
        }

        /// <summary>Whoever is nearest to one of its cables' ends, but nobody three times running if there is another.</summary>
        void ChooseBelow()
        {
            float least = float.MaxValue;
            int next = -1;
            foreach (BossTarget target in _targets)
            {
                float far = target.Id == _target && _upSame >= 2 ? 100f : 0f, nearest = float.MaxValue;
                foreach (CablewrightEnd end in _ends)
                {
                    nearest = Mathf.Min(nearest, Vector2.Distance(end.Position, Flat(target)));
                }

                if (target.Alive && far + nearest < least)
                {
                    least = far + nearest;
                    next = target.Id;
                }
            }

            _upSame = next == _target ? _upSame + 1 : 1;
            _target = next;
        }

        // ---- swing ----------------------------------------------------------------------------------------------------------

        void TickSwing(float deltaTime)
        {
            StayUp(deltaTime);
            WrightMove move = _config.Swing;
            if (_passing)
            {
                Vector2 before = Position;
                _passed += deltaTime / _pass.Time;
                Position = Inside(_pass.At(_passed));
                Lift = _pass.Lift(_passed);
                Facing = _pass.Way;
                foreach (BossTarget target in _targets)
                {
                    if (target.Alive && Meets(target.Position, before, Position, Lift))
                    {
                        float side = Cross(_pass.Way, Flat(target) - before) >= 0f ? 1f : -1f;
                        Strike(target, WrightBlow.Body, (_pass.Way + new Vector2(-_pass.Way.y, _pass.Way.x) * side * 0.6f).normalized, before);
                    }
                }

                PhaseTime = move.Tell;
                if (_passed >= 1f)
                {
                    _passing = false;
                    if (--_passes > 0)
                    {
                        ChooseBelow();
                        Wait(_config.SwingAgainWait);
                        _events.Add(WrightEvent.TurnedBack);
                    }
                }

                return;
            }

            if (_released && _passes <= 0)
            {
                ToItsPlace(deltaTime);
                if (PhaseTime >= move.Tell + move.Rest)
                {
                    HangOn(_config.HangPause);
                }

                return;
            }

            // It draws back, or hangs at the far end, and looks for them until shortly before it lets go.
            bool aims = _released ? _wait > _waits * 0.4f : PhaseTime < move.Lock;
            if (aims && TryTarget(out Vector2 at))
            {
                _aim = Inside(at);
            }

            Turn(_aim - Position, move.TurnSpeed, deltaTime);
            if (_released)
            {
                PhaseTime = move.Tell;
                _wait -= deltaTime;
                if (_wait > 0f)
                {
                    return;
                }
            }
            else
            {
                Vector2 back = Inside(_hangAt - (_aim - _hangAt).normalized * _config.SwingBack);
                Position = Vector2.MoveTowards(Position, back, 5f * deltaTime);
                Lift = Mathf.MoveTowards(Lift, _config.HangHeight + 0.8f, 2f * deltaTime);
                if (PhaseTime < move.Tell)
                {
                    return;
                }
            }

            _released = true;
            _passing = true;
            _passed = 0f;
            _pass = Through(_aim);
            _spared.Clear();
            _events.Add(WrightEvent.Swung);
        }

        /// <summary>From where it hangs now, lowest where somebody stands.</summary>
        Pass Through(Vector2 aim)
        {
            // Right under it: then through the middle.
            Vector2 way = aim - Position;
            way = way.magnitude > 1f ? way : _hangAt - Position;
            float far = Mathf.Max(2f, way.magnitude);
            way = way.sqrMagnitude > 0.01f ? way.normalized : Facing;
            float length = Mathf.Min(far + _config.SwingPast, ToEdge(Position, way, _radius - _config.EdgeSelf));
            return new Pass(Position, Lift, way, Mathf.Min(far, Mathf.Max(0.5f, length - 0.5f)), length, _config.SwingSpeed);
        }

        bool Meets(Vector3 position, Vector2 before, Vector2 now, float lift) =>
            position.y < lift + _config.BodyHeight && position.y + Tall > lift && OffLine(new Vector2(position.x, position.z), before, now) < _config.SwingHalfWidth;

        /// <summary>How soon it swings into somebody (s), or -1.</summary>
        float SwingsInto(BossTarget player)
        {
            if (!_passing && _passes <= 0)
            {
                return -1f;
            }

            const float Step = 1f / 60f;
            Pass pass = _passing ? _pass : Through(_aim);
            float passed = _passing ? _passed : 0f;
            for (float time = _passing ? 0f : _released ? _wait : Starts; time < LooksAhead && passed < 1f; time += Step)
            {
                Vector2 before = pass.At(passed);
                passed += Step / pass.Time;
                if (Meets(player.Position, before, pass.At(passed), pass.Lift(passed)))
                {
                    return time;
                }
            }

            return -1f;
        }

        // ---- drop -----------------------------------------------------------------------------------------------------------

        void TickDrop(float deltaTime)
        {
            StayUp(deltaTime);
            ToItsPlace(deltaTime);
            WrightMove move = _config.Drop;
            WrightPin hook = _pins[0];
            if (!_released)
            {
                if (PhaseTime < move.Lock && TryTarget(out Vector2 at))
                {
                    _aim = Inside(at + Lead(_target, Starts + 0.3f));
                }

                Turn(_aim - Position, move.TurnSpeed, deltaTime);
                if (PhaseTime < move.Tell)
                {
                    return;
                }

                _released = true;
                Vector2 way = _aim - Position;
                _hookFar = Mathf.Max(0.5f, way.magnitude);
                _hookHigh = Lift + HandHigh;
                hook.Throw(Position, way.sqrMagnitude > 0.01f ? way.normalized : Facing, _hookFar, 1);
                _spared.Clear();
                _events.Add(WrightEvent.Thrown);
            }

            if (hook.State == PinState.Flying)
            {
                Vector2 before = hook.Position;
                bool stuck = hook.Fly(_config.DropSpeed * deltaTime * _hookFar / new Vector2(_hookFar, _hookHigh).magnitude);
                foreach (BossTarget target in _targets)
                {
                    float over = HookHeight - target.Position.y;
                    if (target.Alive && over < Tall && over > -0.3f && OffLine(Flat(target), before, hook.Position) < _config.PinRadius + 0.25f)
                    {
                        Strike(target, WrightBlow.Hook, hook.Way, before, 0);
                    }
                }

                PhaseTime = move.Tell;
                if (stuck)
                {
                    _events.Add(WrightEvent.Stuck);
                }

                return;
            }

            if (hook.State == PinState.Stuck && PhaseTime >= move.Tell + move.Rest * 0.6f)
            {
                hook.TakeUp(Position);
                _events.Add(WrightEvent.Home);
            }

            if (PhaseTime < move.Tell + move.Rest)
            {
                return;
            }

            if (--_drops > 0)
            {
                ChooseBelow();
                Enter(WrightPhase.Drop);
                return;
            }

            HangOn(_config.HangPause);
        }

        /// <summary>How soon the hook is with whoever it is meant for (s); very long when there is none.</summary>
        float HookLands
        {
            get
            {
                WrightPin hook = _pins[0];
                if (_released && hook.State != PinState.Flying)
                {
                    return float.MaxValue;
                }

                float far = _released ? _hookFar : Mathf.Max(0.5f, Vector2.Distance(_aim, Position)), high = _released ? _hookHigh : Lift + HandHigh;
                float left = (_released ? hook.Left / _hookFar : 1f) - Mathf.Min(Tall / high, (_config.PinRadius + 0.25f) / far);
                return left < 0f ? float.MaxValue : Starts + left * new Vector2(far, high).magnitude / _config.DropSpeed;
            }
        }

        /// <summary>Its hook was turned: it loses its hold on it and hangs there for a while.</summary>
        void Dangle()
        {
            _pins[0].TakeUp(Position);
            HangOn(_config.DangleTime);
            Dangles = true;
        }

        // ---- low ------------------------------------------------------------------------------------------------------------

        void StartLow()
        {
            Vector2 sum = Vector2.zero;
            foreach (CablewrightEnd end in _ends)
            {
                sum += (end.Position - _hangAt).normalized;
            }

            // First to the side where somebody is.
            Vector2 way = sum.sqrMagnitude > 0.01f ? sum.normalized : -_front;
            _across = new Vector2(way.y, -way.x);
            if (TryTarget(out Vector2 at) && Vector2.Dot(at - _hangAt, _across) < 0f)
            {
                _across = -_across;
            }

            _lowFar = Mathf.Min(_config.LowAcross, Mathf.Min(ToEdge(_hangAt, _across, _radius - _config.EdgeSelf), ToEdge(_hangAt, -_across, _radius - _config.EdgeSelf)));
            _lowGone = 0f;
            _lowBack = false;
            Hook = _hangAt;
        }

        /// <summary>To one side, and back to the other.</summary>
        Vector2 HookAt(float gone) => _hangAt + _across * (gone < _lowFar ? gone : Mathf.Max(-_lowFar, _lowFar * 2f - gone));

        void TickLow(float deltaTime)
        {
            StayUp(deltaTime);
            WrightMove move = _config.Low;
            ToItsPlace(deltaTime);
            Turn(-_front, move.TurnSpeed, deltaTime);
            if (_arrived)
            {
                if (PhaseTime >= move.Tell + move.Rest)
                {
                    HangOn(_config.HangPause);
                }

                return;
            }

            if (PhaseTime < move.Tell)
            {
                return;
            }

            if (!_released)
            {
                _released = true;
                _spared.Clear();
                _events.Add(WrightEvent.Lowered);
            }

            PhaseTime = move.Tell;
            _wait -= deltaTime;
            Vector2 before = Hook;
            if (_wait <= 0f)
            {
                _lowGone += _config.LowSpeed * deltaTime;
                if (!_lowBack && _lowGone >= _lowFar)
                {
                    _lowGone = _lowFar;
                    _lowBack = true;
                    Wait(_config.LowWait);
                    _events.Add(WrightEvent.TurnedBack);
                }

                Hook = HookAt(_lowGone);
            }

            for (int i = 0; i < _ends.Count; i++)
            {
                foreach (BossTarget target in _targets)
                {
                    if (!_ends[i].IsLoose && target.Alive && target.Position.y < _config.LineHeight && Swept(Flat(target), _ends[i].Position, before, Hook, _config.LineHalfWidth))
                    {
                        Vector2 way = Hook - before;
                        Strike(target, WrightBlow.Line, way.sqrMagnitude > 0f ? way.normalized : _across, Vector2.Lerp(_ends[i].Position, Hook, 0.5f), EndLines + i);
                    }
                }
            }

            _arrived = _lowGone >= _lowFar * 3f;
        }

        /// <summary>How soon one of its cables reaches somebody on the ground (s), or -1.</summary>
        float LinesCome(Vector2 at, float starts, out int line)
        {
            const float Step = 1f / 60f;
            line = -1;
            float gone = _lowGone, wait = Mathf.Max(0f, _wait);
            bool back = _lowBack;
            Vector2 hook = Hook;
            for (float time = starts; !_arrived && time < LooksAhead && gone < _lowFar * 3f; time += Step)
            {
                Vector2 before = hook;
                wait -= Step;
                if (wait <= 0f)
                {
                    gone += _config.LowSpeed * Step;
                    if (!back && gone >= _lowFar)
                    {
                        gone = _lowFar;
                        back = true;
                        wait = _config.LowWait;
                    }

                    hook = HookAt(gone);
                }

                for (int i = 0; i < _ends.Count; i++)
                {
                    if (!_ends[i].IsLoose && Swept(at, _ends[i].Position, before, hook, _config.LineHalfWidth))
                    {
                        line = EndLines + i;
                        return time;
                    }
                }
            }

            return -1f;
        }

        // ---- down again -----------------------------------------------------------------------------------------------------

        /// <param name="struck">By the players: then it falls and lies there. Otherwise it only lets itself down.</param>
        void ComeDown(bool struck)
        {
            _broughtDown = struck;
            _fallSpeed = 0f;
            _passing = Dangles = false;
            TakeUpPins();
            Enter(WrightPhase.Fall);
        }

        void TickFall(float deltaTime)
        {
            _fallSpeed += Falls * deltaTime;
            Lift = Mathf.Max(0f, Lift - _fallSpeed * deltaTime);
            if (Lift > 0f)
            {
                return;
            }

            _events.Add(WrightEvent.Landed);
            if (_broughtDown)
            {
                Open(WrightPhase.Fallen, _config.FallenTime, afterRow: false);
                return;
            }

            Rest(0.2f);
        }
    }
}
