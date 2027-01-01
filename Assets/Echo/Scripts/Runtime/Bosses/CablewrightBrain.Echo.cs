using UnityEngine;

namespace Echo.Bosses
{
    public enum WrightEchoDoes
    {
        Nothing,

        /// <summary>Has stepped out of it and runs to the far side of the court.</summary>
        Runs,

        /// <summary>Holds the other end of its line.</summary>
        Holds,

        /// <summary>Stands where the Cablewright stood and throws as it threw.</summary>
        Throws,
    }

    /// <summary>
    /// What the network remembers of the Cablewright, from its second stage on (N413). Its echo stands on the far side, catches the pin that was
    /// thrown through somebody, and both run round with the line between them. And after a throw the echo throws once more from the same
    /// place, the same way: a memory of what was, never of what comes. Broken, it leaves the Cablewright with a loose line.
    /// </summary>
    public sealed partial class CablewrightBrain
    {
        readonly WrightPin _echoPin = new WrightPin();
        Vector2 _spanPlace, _spanMiddle, _spanWay, _castFrom, _castWay = Vector2.up;
        float _spanHalf, _sinceSpan, _repeatIn, _castFar;
        bool _spanDue;

        /// <summary>What its echo does just now.</summary>
        public WrightEchoDoes EchoDoes { get; private set; }
        public Vector2 EchoAt { get; private set; }
        public Vector2 EchoFacing { get; private set; } = Vector2.up;

        /// <summary>How long it has been doing that (s); its throw counts from the first swing of its pin.</summary>
        public float EchoTime { get; private set; }

        /// <summary>The pin its echo throws.</summary>
        public WrightPin EchoPin => _echoPin;

        /// <summary>Both run round, the line between them at knee height.</summary>
        public bool SpanRuns => Phase == WrightPhase.Span && _pins[0].State == PinState.Caught && PhaseTime >= _config.Span.Tell + _config.SpanLean && _wait <= 0f;

        /// <summary>How long until its echo's pin is with the next one who stands in its way (s); very long when nobody does.</summary>
        public float EchoToParry
        {
            get
            {
                float least = float.MaxValue;
                bool flies = _echoPin.State == PinState.Flying;
                if (EchoDoes != WrightEchoDoes.Throws || !flies && _echoPin.State != PinState.Held)
                {
                    return least;
                }

                float gone = Vector2.Distance(_castFrom, _echoPin.Position);
                foreach (BossTarget target in _targets)
                {
                    float left = Vector2.Dot(Flat(target) - _castFrom, _castWay) - _config.PinRadius - gone;
                    if (target.Alive && left >= 0f && OffLine(Flat(target), _castFrom, _castFrom + _castWay * _castFar) < _config.PinRadius + 0.7f)
                    {
                        least = Mathf.Min(least, (flies ? 0f : Mathf.Max(0f, _config.Cast.Tell - EchoTime)) + left / _config.PinSpeed);
                    }
                }

                return least;
            }
        }

        /// <summary>It sends its line across the court to its echo: once soon after each new stage begins, later now and then.</summary>
        bool Spans => Sly && _stageShown > 0 && EchoDoes == WrightEchoDoes.Nothing && !_flew && (_spanDue || _sinceSpan >= _config.SpanEvery && Chance(0.5f));

        /// <summary>One of the players' echoes broke its echo.</summary>
        /// <returns>True when that opened it: it leaned on a line nobody holds any more.</returns>
        public bool EchoBroke()
        {
            bool held = EchoDoes == WrightEchoDoes.Holds;
            LoseEcho();
            if (held)
            {
                Reel();
            }

            return held;
        }

        /// <summary>A blade turned the pin its echo threw: that breaks the echo, and it is struck by its own memory.</summary>
        /// <returns>True when that opened it.</returns>
        public bool EchoParried()
        {
            LoseEcho();
            if (!Fighting || IsOpen || IsUp)
            {
                return false;
            }

            Reel();
            return true;
        }

        void LoseEcho()
        {
            EchoDoes = WrightEchoDoes.Nothing;
            EchoTime = 0f;
            _repeatIn = 0f;
            _echoPin.TakeUp(EchoAt);
        }

        void SendEcho(WrightEchoDoes does, Vector2 at, Vector2 facing)
        {
            EchoDoes = does;
            EchoTime = 0f;
            EchoAt = at;
            EchoFacing = facing;
            _echoPin.TakeUp(at);
        }

        // ---- the line between the two -----------------------------------------------------------------------------------------

        void StartSpan()
        {
            _spanDue = false;
            _sinceSpan = 0f;
            _roundWay = Chance(0.5f) ? 1f : -1f;
            SendEcho(WrightEchoDoes.Runs, Position, Facing);
        }

        void TickSpan(float deltaTime)
        {
            WrightMove move = _config.Span;
            WrightPin pin = _pins[0];
            if (!_released)
            {
                if (PhaseTime < move.Lock && TryTarget(out Vector2 at))
                {
                    _aim = at;
                }

                // Through whoever it is meant for, to the far side.
                Vector2 way = _aim - Position;
                way = Roomy(way.sqrMagnitude > 0.01f ? way.normalized : Facing, out _);
                _spanPlace = Position + way * ToEdge(Position, way, _radius - _config.EdgePin);
                Turn(way, move.TurnSpeed, deltaTime);
                EchoRuns(deltaTime);
                if (PhaseTime < move.Tell)
                {
                    return;
                }

                _released = true;
                Facing = way;
                pin.Throw(Position, way, Vector2.Distance(Position, _spanPlace), NotchesFor());
                _spared.Clear();
                _events.Add(WrightEvent.Thrown);
            }

            if (pin.State == PinState.Flying)
            {
                PhaseTime = move.Tell;
                EchoRuns(deltaTime);
                Vector2 before = pin.Position;
                bool there = pin.Fly(_config.PinSpeed * deltaTime);
                FlyAt(pin, before, byEcho: false);
                if (!there)
                {
                    return;
                }

                if (EchoDoes != WrightEchoDoes.Runs)
                {
                    // Nobody is there to catch it: it sticks, as after any throw.
                    _events.Add(WrightEvent.Stuck);
                    MakePlan();
                    Over();
                    return;
                }

                pin.Catch();
                EchoAt = pin.Position;
                EchoDoes = WrightEchoDoes.Holds;
                EchoTime = 0f;
                _spanMiddle = Vector2.Lerp(Position, pin.Position, 0.5f);
                _spanHalf = Vector2.Distance(Position, pin.Position) * 0.5f;
                _spanWay = -pin.Way;
                _turned = _runFor = 0f;
                _toTurn = At(_config.SpanTurn);
                _turnBackAt = _stageShown > 1 && Chance(0.5f) ? _toTurn * _config.TurnBackAt : float.MaxValue;
                _events.Add(WrightEvent.Caught);
            }

            if (_turned >= _toTurn)
            {
                // The echo lets go, and the pin comes home.
                LoseEcho();
                Enter(WrightPhase.Haul);
                return;
            }

            Vector2 running = new Vector2(_spanWay.y, -_spanWay.x) * _roundWay;
            _wait -= deltaTime;
            if (!SpanRuns)
            {
                Turn(running, 720f, deltaTime);
                EchoFacing = -Facing;
                _runFor = 0f;
                return;
            }

            Vector2 mine = Position, other = pin.Position;
            RunSpan(ref _spanMiddle, ref _spanWay, ref _spanHalf, ref _turned, ref _runFor, deltaTime);
            Position = _spanMiddle + _spanWay * _spanHalf;
            pin.Carry(_spanMiddle - _spanWay * _spanHalf);
            Facing = new Vector2(_spanWay.y, -_spanWay.x) * _roundWay;
            EchoAt = pin.Position;
            EchoFacing = -Facing;
            foreach (BossTarget target in _targets)
            {
                if (target.Alive && !Spared(target.Id))
                {
                    MowBetween(target, mine, other);
                }
            }

            if (_turned >= _turnBackAt)
            {
                _toTurn = _turnBackAt;
                _turned = 0f;
                _turnBackAt = float.MaxValue;
                _roundWay = -_roundWay;
                Wait(_config.TurnBackWait);
                _events.Add(WrightEvent.TurnedBack);
            }
        }

        void EchoRuns(float deltaTime)
        {
            if (EchoDoes == WrightEchoDoes.Runs && EchoTime > 0.12f)
            {
                EchoAt = Vector2.MoveTowards(EchoAt, _spanPlace, _config.EchoSpeed * deltaTime);
                EchoFacing = Vector2.Distance(EchoAt, _spanPlace) > 0.5f ? (_spanPlace - EchoAt).normalized : (Position - EchoAt).normalized;
            }
        }

        void MowBetween(BossTarget target, Vector2 mine, Vector2 other)
        {
            Vector2 at = Flat(target), there = _pins[0].Position;
            const float Wide = BodyWide;
            bool byIt = OffLine(at, mine, Position) < _config.BodyRadius + Wide, byEcho = OffLine(at, other, there) < _config.BodyRadius + Wide;
            if ((byIt || byEcho) && target.Position.y < _config.BodyHeight)
            {
                Vector2 from = byIt ? Position : there, way = byIt ? Facing : EchoFacing;
                Strike(target, WrightBlow.Body, (way + (at - from).normalized * 0.7f).normalized, from, byEcho: !byIt);
                return;
            }

            if (target.Position.y < _config.LineHeight)
            {
                bool half = Swept(at, _spanMiddle, mine, Position, _config.LineHalfWidth);
                if (half || Swept(at, _spanMiddle, other, there, _config.LineHalfWidth))
                {
                    Strike(target, WrightBlow.Line, half ? Facing : EchoFacing, at, 0);
                }
            }
        }

        /// <summary>One step of the run round the middle of the line, which drifts to the middle of the court so that there is room for both.</summary>
        void RunSpan(ref Vector2 middle, ref Vector2 way, ref float half, ref float turned, ref float runFor, float deltaTime)
        {
            runFor += deltaTime;
            float turn = Mathf.Min(_config.SpanSpeed * Mathf.Clamp01(0.25f + runFor / RoundEase) * deltaTime, _toTurn - turned);
            turned += turn;
            float angle = -turn * _roundWay * Mathf.Deg2Rad;
            way = new Vector2(way.x * Mathf.Cos(angle) - way.y * Mathf.Sin(angle), way.x * Mathf.Sin(angle) + way.y * Mathf.Cos(angle)).normalized;
            middle = Vector2.MoveTowards(middle, _middle, _config.RoundPayOut * deltaTime);
            half = Mathf.MoveTowards(half, _config.SpanHalf, _config.RoundPayOut * deltaTime);
            float most = _radius - _config.EdgeSelf;
            half = Mathf.Min(half, Mathf.Min(ToEdge(middle, way, most), ToEdge(middle, -way, most)));
        }

        /// <summary>How soon the line between the two reaches somebody (s), or -1.</summary>
        float SpanComes(Vector2 at, out int line)
        {
            const float Step = 1f / 60f;
            line = -1;
            if (_pins[0].State != PinState.Caught)
            {
                return -1f;
            }

            Vector2 middle = _spanMiddle, way = _spanWay;
            float half = _spanHalf, turned = _turned, runFor = _runFor, end = Mathf.Min(_toTurn, _turnBackAt);
            float starts = Mathf.Max(0f, (_config.Span.Tell + _config.SpanLean - PhaseTime) / Pace) + Mathf.Max(0f, _wait);
            for (float time = starts; time < LooksAhead && turned < end; time += Step)
            {
                Vector2 mine = middle + way * half, other = middle - way * half;
                RunSpan(ref middle, ref way, ref half, ref turned, ref runFor, Step);
                Vector2 now = middle + way * half, there = middle - way * half;
                if (OffLine(at, mine, now) < _config.BodyRadius + BodyWide)
                {
                    return time;
                }

                if (Swept(at, middle, mine, now, _config.LineHalfWidth) || Swept(at, middle, other, there, _config.LineHalfWidth))
                {
                    line = 0;
                    return time;
                }
            }

            return -1f;
        }

        // ---- once more what was ----------------------------------------------------------------------------------------------

        /// <summary>It has thrown: from here, that way. Its echo does the same a moment later.</summary>
        void Remember(Vector2 way, float far)
        {
            if (Phase == WrightPhase.Cast)
            {
                _castFrom = Position;
                _castWay = way;
                _castFar = far;
            }

            if (Sly && _stageShown > 0 && !_hunts && EchoDoes == WrightEchoDoes.Nothing && (Phase == WrightPhase.CastAgain || !ThrowsTwo) && Chance(_config.RepeatShare))
            {
                _repeatIn = _config.RepeatAfter;
            }
        }

        void TickEcho(float deltaTime)
        {
            _sinceSpan += deltaTime;
            EchoTime += deltaTime;
            if (_repeatIn > 0f)
            {
                _repeatIn -= deltaTime;
                if (_repeatIn <= 0f && Fighting && !IsOpen && !IsUp)
                {
                    SendEcho(WrightEchoDoes.Throws, _castFrom, _castWay);
                }
            }

            if (EchoDoes != WrightEchoDoes.Throws)
            {
                return;
            }

            if (_echoPin.State == PinState.Held && EchoTime >= _config.Cast.Tell)
            {
                _echoPin.Throw(_castFrom, _castWay, _castFar, 1);
                _events.Add(WrightEvent.EchoThrown);
            }

            if (_echoPin.State == PinState.Flying)
            {
                Vector2 before = _echoPin.Position;
                bool there = _echoPin.Fly(_config.PinSpeed * deltaTime);
                FlyAt(_echoPin, before, byEcho: true);
                if (there)
                {
                    _events.Add(WrightEvent.EchoLanded);
                    _echoPin.Tear(); // it is gone with the ground it struck
                    EchoTime = 0f;
                }
            }
            else if (_echoPin.State != PinState.Held && EchoTime > 0.25f)
            {
                LoseEcho();
            }
        }

        /// <summary>Whoever a flying pin has passed since the last tick.</summary>
        void FlyAt(WrightPin pin, Vector2 before, bool byEcho)
        {
            foreach (BossTarget target in _targets)
            {
                if (target.Alive && target.Position.y < Tall && OffLine(Flat(target), before, pin.Position) < _config.PinRadius + 0.25f)
                {
                    Strike(target, WrightBlow.Pin, pin.Way, before, Throwing, byEcho);
                }
            }
        }
    }
}
