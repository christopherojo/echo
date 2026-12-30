using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What the machine does about somebody who waits: a jab within its reach, its shield or a furrow from afar, in turns, so that one
    /// answer to both doesn't exist (the shield can be parried, the furrow only jumped or stepped aside from). And what it does about two:
    /// its shield stays with one while its free arm strikes at the other, and its shield goes from one on to the other. And how it goes from
    /// one attack straight on to the next (<see cref="BossChain"/>).
    /// </summary>
    public sealed partial class CustomsMachineBrain
    {
        const float AnswerAim = 20f;
        const float JabAim = 30f;
        const float StepAsideShare = 0.85f;

        /// <summary>From the stones on the shield's edge stays in the ground for this long (s).</summary>
        public const float FurrowHeld = 0.45f;

        /// <summary>If nothing fits where they stand for this long, a row is over early (s).</summary>
        const float LongestBeat = 1f;

        /// <summary>What it does in turns within a row at somebody out of its arm's reach.</summary>
        static readonly MachineAttackKind[] FarKinds = { MachineAttackKind.Charge, MachineAttackKind.Shield, MachineAttackKind.Furrow };

        readonly System.Random _dice;
        MachineAttackKind _lastKind;
        int _sameKind;
        int _farNext;

        float _jabRest;
        float _sideRest;
        float _relayRest;
        float _sidestep = 1f;
        float _furrow;
        float _furrowWay;
        bool _leads;

        /// <summary>A parry of this one turns the machine open. The flying shield has its own way: <see cref="ParryShield"/>.</summary>
        public static bool ParryOpens(MachineAttackKind kind) => kind == MachineAttackKind.Bash;

        /// <summary>All its weight is behind this one, or the ground itself: no blade stops it.</summary>
        public static bool IsTooHeavy(MachineAttackKind kind) => kind == MachineAttackKind.Charge || kind == MachineAttackKind.Barge
            || kind == MachineAttackKind.Slam || kind == MachineAttackKind.Spin || kind == MachineAttackKind.Furrow;

        /// <summary>This shove is the quick one before a bash.</summary>
        public bool IsLeadShove => Phase == MachinePhase.Jabbing && _leads;

        /// <summary>When a jab lands, from its start (s).</summary>
        public float JabHit => _leads ? _config.LeadHitTime : _config.JabHitTime;

        public int Jabs { get; private set; }
        public int Furrows { get; private set; }
        public int SideBlows { get; private set; }

        public float TimeToJab => Phase == MachinePhase.Jabbing && !_landed ? Mathf.Max(0f, JabHit - PhaseTime) : 0f;

        /// <summary>Whom the free arm goes for, and which way it sweeps (x, z).</summary>
        public int SideTargetId { get; private set; }
        public Vector2 SideWay { get; private set; }
        public float TimeToSide => Phase == MachinePhase.SideBlow && !_landed ? Mathf.Max(0f, _config.SideHitTime - PhaseTime) : 0f;

        public float TimeToFurrow => Phase == MachinePhase.Furrow ? Mathf.Max(0f, _config.FurrowWindup - PhaseTime) : 0f;
        public float FurrowWindupProgress => Phase == MachinePhase.Furrow ? Mathf.Clamp01(PhaseTime / _config.FurrowWindup) : 0f;

        /// <summary>How far the stones have run out from it (m); 0 before the shield is in the ground and once they have stopped.</summary>
        public float FurrowFront => Phase == MachinePhase.Furrow && _furrow < _furrowWay ? _furrow : 0f;

        public bool FurrowStruckThisTick { get; private set; }

        void ResetAnswers()
        {
            Jabs = Furrows = SideBlows = 0;
            SideTargetId = -1;
            SideWay = Facing;
            _jabRest = 0f;
            _sideRest = 0f;
            _relayRest = _config.RelayFirst;
            _sidestep = 1f;
            _furrow = _furrowWay = 0f;
            _leads = false;
        }

        void TickRests(float deltaTime)
        {
            _jabRest = Mathf.Max(0f, _jabRest - deltaTime);
            _sideRest = Mathf.Max(0f, _sideRest - deltaTime);
            _lureRest = Mathf.Max(0f, _lureRest - deltaTime);
            _answerRest = Mathf.Max(0f, _answerRest - deltaTime);
            _chainRest = Mathf.Max(0f, _chainRest - deltaTime);
            if (HasPair)
            {
                _relayRest = Mathf.Max(0f, _relayRest - deltaTime);
            }
        }

        // ---- Somebody waits ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Its target waits with a raised sword, or has been standing about. It answers instead of walking into the blow; until it can, it
        /// stays out of the sword's reach and steps round them. True if that is all it does now.
        /// </summary>
        bool TickWary(IReadOnlyList<BossTarget> players, Vector2 toTarget, float deltaTime)
        {
            float distance = toTarget.magnitude;
            float angle = distance > 1e-5f ? Vector2.Angle(Facing, toTarget) : 0f;
            bool raised = HoldsCharge(_targetId);
            if (raised && distance <= _config.JabReach && angle <= JabAim && _jabRest <= 0f && MayStrike)
            {
                BeginJab(leads: false);
                return true;
            }

            if (_answerRest <= 0f && MayStrike && angle <= AnswerAim && CanThrowAt(Position + toTarget))
            {
                _answerRest = _config.AnswerRest;
                bool furrow = _answers++ % 2 == 1 && distance <= _config.FurrowLength;
                if (furrow)
                {
                    BeginFurrow();
                }
                else if (!TryRelay(players, toTarget, angle))
                {
                    BeginThrow(_targetId, distance);
                }

                return true;
            }

            if (!raised)
            {
                return false;
            }

            StepRound(toTarget, distance, deltaTime);
            return true;
        }

        /// <summary>
        /// It has caught a blow it saw coming on its set shield, and shoves back before the sword is up again, also while it rests. That goes on
        /// with a row of attacks, but begins none.
        /// </summary>
        public void Riposte(Vector3 at)
        {
            if (Phase != MachinePhase.Guarding || (Flat(at) - Position).magnitude > _config.JabReach + 0.8f)
            {
                return;
            }

            BeginJab(leads: false, counts: Chain.IsRunning);
        }

        void BeginJab(bool leads, bool counts = true)
        {
            Jabs++;
            if (counts)
            {
                Count(leads ? MachineAttackKind.Bash : MachineAttackKind.Jab);
            }

            _jabRest = _config.JabRest;
            _leads = leads;
            _landed = false;
            Enter(MachinePhase.Jabbing);
        }

        /// <summary>Back out of the sword's reach, and sideways round them. Where it gets no further it turns the other way.</summary>
        void StepRound(Vector2 toTarget, float distance, float deltaTime)
        {
            if (deltaTime <= 1e-6f || distance < 1e-4f)
            {
                return;
            }

            Vector2 way = toTarget / distance;
            var aside = new Vector2(way.y, -way.x) * _sidestep;
            float back = Mathf.Clamp(_config.KeepOffDistance - distance, -1f, 1f);
            Vector2 step = Vector2.ClampMagnitude(aside * StepAsideShare - way * back, 1f) * (_config.SidestepSpeed * deltaTime);
            Vector2 next = ClampToYard(Position + step, out _);
            if ((next - Position).sqrMagnitude < step.sqrMagnitude * 0.1f)
            {
                _sidestep = -_sidestep;
            }

            MoveVelocity = (next - Position) / deltaTime;
            Position = next;
        }

        void TickJab(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!_landed && PhaseTime >= JabHit)
            {
                _landed = true;
                foreach (BossTarget player in players)
                {
                    if (player.Alive && InFront(player.Position, _config.JabReach, _config.JabHalfWidth))
                    {
                        _struck.Add(player.Id);
                        LastHitKind = MachineAttackKind.Jab;
                    }
                }
            }

            if (_leads)
            {
                TickLead(deltaTime, players);
            }
            else if (IsOver)
            {
                EndAttack(players);
            }
        }

        /// <summary>The shield is drawn back again, after whoever it was meant for, and then comes the bash, unless they have gone.</summary>
        void TickLead(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (!_landed)
            {
                return;
            }

            bool there = Find(players, _targetId, out Vector2 at);
            Vector2 to = at - Position;
            if (there)
            {
                TickRatchetTurn(to, deltaTime);
            }

            if (PhaseTime < _config.LeadHitTime + _config.LeadGap)
            {
                return;
            }

            if (there && to.magnitude <= _config.BashRange + _config.LeadFollow && Vector2.Angle(Facing, to) <= _config.BashAim)
            {
                BeginBash();
            }
            else
            {
                EndAttack(players);
            }
        }

        /// <summary>Seconds until the stones of its furrow reach somebody in their line; 0 when there is nobody.</summary>
        public float TimeToStones(IReadOnlyList<BossTarget> players)
        {
            if (Phase != MachinePhase.Furrow || _furrowWay > 0f && _furrow >= _furrowWay)
            {
                return 0f;
            }

            float soonest = 0f, length = _furrowWay > 0f ? _furrowWay : _config.FurrowLength;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                float ahead = Vector2.Dot(offset, Facing);
                if (!player.Alive || player.Id >= EchoIdOffset || _struckThisAttack.Contains(player.Id) || ahead < _furrow || ahead > length
                    || Mathf.Abs(Cross(Facing, offset)) > _config.FurrowHalfWidth)
                {
                    continue;
                }

                float time = Mathf.Max(0.01f, TimeToFurrow + (ahead - _furrow) / _config.FurrowSpeed);
                soonest = soonest <= 0f ? time : Mathf.Min(soonest, time);
            }

            return soonest;
        }

        void BeginFurrow()
        {
            Furrows++;
            Count(MachineAttackKind.Furrow);
            _furrow = 0f;
            _furrowWay = 0f;
            _struckThisAttack.Clear();
            Enter(MachinePhase.Furrow);
        }

        void TickFurrow(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < _config.FurrowWindup)
            {
                if (PhaseTime < _config.FurrowWindup - _config.ThrowLock && Find(players, _targetId, out Vector2 at))
                {
                    TickRatchetTurn(at - Position, deltaTime);
                }

                return;
            }

            if (_furrowWay <= 0f)
            {
                FurrowStruckThisTick = true;
                _furrowWay = FreeWay != null ? Mathf.Max(0.1f, FreeWay(Position, Facing, _config.FurrowLength)) : _config.FurrowLength;
            }

            if (_furrow < _furrowWay)
            {
                float from = _furrow;
                _furrow = Mathf.Min(_furrowWay, _furrow + _config.FurrowSpeed * deltaTime);
                foreach (BossTarget player in players)
                {
                    Vector2 offset = Flat(player.Position) - Position;
                    float ahead = Vector2.Dot(offset, Facing);
                    if (player.Alive && !_struckThisAttack.Contains(player.Id) && ahead >= from - 0.4f && ahead <= _furrow + 0.3f
                        && Mathf.Abs(Cross(Facing, offset)) <= _config.FurrowHalfWidth && player.Position.y - _floorY < _config.FurrowJumpClearance)
                    {
                        _struckThisAttack.Add(player.Id);
                        _struck.Add(player.Id);
                        LastHitKind = MachineAttackKind.Furrow;
                    }
                }
            }

            if (IsOver && (!Chain.GoesOn || _furrow >= _furrowWay))
            {
                EndAttack(players);
            }
        }

        bool InFront(Vector3 position, float reach, float halfWidth)
        {
            Vector2 offset = Flat(position) - Position;
            float ahead = Vector2.Dot(offset, Facing);
            return ahead >= 0f && ahead <= reach && Mathf.Abs(Cross(Facing, offset)) <= halfWidth;
        }

        // ---- Two of them ---------------------------------------------------------------------------------------------------

        /// <summary>Somebody stands beside it while its shield is with the other: the free arm goes for them. An echo keeps all of it busy.</summary>
        bool TrySideBlow(IReadOnlyList<BossTarget> players)
        {
            if (!HasPair || _sideRest > 0f || _targetId >= EchoIdOffset)
            {
                return false;
            }

            int beside = -1;
            foreach (BossTarget player in players)
            {
                if (!player.Alive || player.Id >= EchoIdOffset || player.Id == _targetId || StanceOf(player.Id).Beside < _config.SideNotice)
                {
                    continue;
                }

                Vector2 offset = Flat(player.Position) - Position;
                if (offset.sqrMagnitude < 0.01f || _spinCooldown <= 0f && Vector2.Angle(Facing, offset) >= _config.SpinFlankAngle)
                {
                    // Right behind it: that is what the spin is for, while it has one.
                    continue;
                }

                if (beside < 0 || LeftLonger(player.Id, beside))
                {
                    beside = player.Id;
                    SideWay = offset.normalized;
                }
            }

            if (beside < 0)
            {
                return false;
            }

            SideBlows++;
            Count(MachineAttackKind.Side);
            SideTargetId = beside;
            _sideRest = _config.SideRest;
            _landed = false;
            Enter(MachinePhase.SideBlow);
            return true;
        }

        /// <summary>The shield keeps following the one it faces, all through it.</summary>
        void TickSideBlow(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (Find(players, _targetId, out Vector2 faced))
            {
                TickRatchetTurn(faced - Position, deltaTime);
            }

            if (!_landed && PhaseTime >= _config.SideHitTime)
            {
                _landed = true;
                foreach (BossTarget player in players)
                {
                    Vector2 offset = Flat(player.Position) - Position;
                    if (player.Alive && player.Id < EchoIdOffset && offset.magnitude <= _config.SideReach && Vector2.Angle(SideWay, offset) <= _config.SideHalfAngle)
                    {
                        _struck.Add(player.Id);
                        LastHitKind = MachineAttackKind.Side;
                    }
                }
            }

            if (PhaseTime >= _config.SideTime)
            {
                // And at once the shield again, for the one in front of it. Where it strings attacks together, the row says whether.
                Enter(MachinePhase.Guarding);
                PhaseTime = HasRows ? 0f : Pause;
            }
        }

        /// <summary>From one player on to the other: each has to send it on, or get out of its way.</summary>
        bool TryRelay(IReadOnlyList<BossTarget> players, Vector2 toTarget, float angle)
        {
            if (!HasPair || _relayRest > 0f || angle > AnswerAim || _targetId >= EchoIdOffset || !CanThrowAt(Position + toTarget))
            {
                return false;
            }

            int other = Other(players, _targetId);
            if (other < 0)
            {
                return false;
            }

            _relayRest = BossNumbers.Rest(_config.RelayRest);
            BeginThrow(_targetId, toTarget.magnitude, other);
            return true;
        }

        float Pause => BossNumbers.Rest(ForTwo ? Mathf.Min(_config.PairPause, _config.BashPause) : _config.BashPause) * Chain.OpenShare;

        /// <summary>
        /// Behind its shield again. Against two it turns to the other one now, unless somebody has its eye. Without rows it strikes at once at
        /// the one beside it; within one that waits for the beat like everything else, and after one for the rest.
        /// </summary>
        void EndAttack(IReadOnlyList<BossTarget> players)
        {
            Enter(MachinePhase.Guarding);
            if (!HasRows && TrySideBlow(players))
            {
                return;
            }

            if (HasPair && _eye <= 0f && _targetId < EchoIdOffset)
            {
                int other = Other(players, _targetId);
                _targetId = other >= 0 ? other : _targetId;
            }
        }

        /// <summary>Another one who stands: of several whoever it has left alone longest. -1 for nobody.</summary>
        int Other(IReadOnlyList<BossTarget> players, int than)
        {
            int other = -1;
            foreach (BossTarget player in players)
            {
                if (player.Alive && player.Id != than && player.Id < EchoIdOffset && (other < 0 || LeftLonger(player.Id, other)))
                {
                    other = player.Id;
                }
            }

            return other;
        }

        // ---- Several in a row ----------------------------------------------------------------------------------------------

        /// <summary>
        /// How many attacks it strings together before it rests (N351). A shove and the bash behind it are one, each rush of a wild run
        /// counts, and the spin, the relay and a shield stuck in the ground are always the last.
        /// </summary>
        public BossChain Chain { get; } = new BossChain();

        /// <summary>The difficulty has set how long its rows are. Otherwise it only knows its own follow-ups.</summary>
        bool HasRows => Chain.Beat > 0f;

        /// <summary>Its rest is over, or the beat between two attacks of a row. Its own follow-ups, without rows, don't ask.</summary>
        bool MayStrike => !HasRows || PhaseTime >= (Chain.IsRunning ? Chain.Beat : Pause);

        /// <summary>By when the blow that runs now is through, and how long the whole of it usually takes (s).</summary>
        (float Through, float Whole) Take
        {
            get
            {
                switch (Phase)
                {
                    case MachinePhase.Bashing:
                        return (_config.BashHitTime, _config.BashTime);
                    case MachinePhase.Slamming:
                        return (_config.SlamWindupTime, _config.SlamTime);
                    case MachinePhase.Jabbing:
                        return (JabHit, _config.JabTime);
                    case MachinePhase.Furrow:
                        return (_config.FurrowWindup + FurrowHeld, _config.FurrowTime);
                    default:
                        return default;
                }
            }
        }

        /// <summary>How long the bash, slam, jab or furrow that runs now takes with its recovery, which is longer after a row (s); 0 for all else.</summary>
        public float AttackLength => Take.Whole + (Take.Whole - Take.Through) * (Chain.OpenShare - 1f);

        /// <summary>In the middle of a row it leaves the recovery out.</summary>
        bool IsOver => PhaseTime >= (Chain.GoesOn ? Mathf.Min(Take.Whole, Take.Through + _config.RowAfter) : AttackLength);

        void ResetRow()
        {
            Chain.End();
            _lastKind = MachineAttackKind.None;
            _sameKind = 0;
            _farNext = 0;
        }

        /// <summary>An attack begins: the next of its row, or the first of a new one.</summary>
        void Count(MachineAttackKind kind)
        {
            _sameKind = kind == _lastKind && Chain.IsRunning ? _sameKind + 1 : 1;
            _lastKind = kind;
            Chain.Attack((float)_dice.NextDouble());
        }

        /// <summary>Between two attacks of a row: round on its heel to whoever is next, a step or two after them, and at them with what fits there.</summary>
        void TickRow(Vector2 toTarget, float deltaTime, IReadOnlyList<BossTarget> players)
        {
            TickRatchetTurn(toTarget, deltaTime, _config.ChainTurn);
            bool raised = _targetId < EchoIdOffset && HoldsCharge(_targetId);
            if (!raised)
            {
                March(ref toTarget, deltaTime);
            }

            if (MayStrike && !IsBare && (TrySideBlow(players) || TryNext(toTarget, raised, players)))
            {
                return;
            }

            if (PhaseTime >= LongestBeat)
            {
                Chain.End();
                PhaseTime = 0f;
            }
        }

        /// <summary>The next one of a row. It asks for no rest of its own since the last, but none comes three times running.</summary>
        bool TryNext(Vector2 toTarget, bool raised, IReadOnlyList<BossTarget> players)
        {
            if (TryChain(toTarget))
            {
                return true;
            }

            float distance = toTarget.magnitude;
            float angle = distance > 1e-5f ? Vector2.Angle(Facing, toTarget) : 0f;
            if (distance <= _config.BashRange)
            {
                if (angle > _config.BashAim)
                {
                    return false;
                }

                if (!raised)
                {
                    StrikeClose();
                }
                else if (_lastKind == MachineAttackKind.Jab && _sameKind >= 2)
                {
                    BeginSlam();
                }
                else
                {
                    BeginJab(leads: false);
                }

                return true;
            }

            if (TryRelay(players, toTarget, angle))
            {
                return true;
            }

            for (int i = 0; i < FarKinds.Length; i++)
            {
                MachineAttackKind kind = FarKinds[(_farNext + i) % FarKinds.Length];
                if (kind != _lastKind && TryFar(kind, toTarget, distance, angle, raised))
                {
                    _farNext += i + 1;
                    return true;
                }
            }

            return false;
        }

        bool TryFar(MachineAttackKind kind, Vector2 toTarget, float distance, float angle, bool raised)
        {
            if (kind == MachineAttackKind.Charge)
            {
                Vector2 way = toTarget / distance;
                float lane = ComputeChargeLaneLength(Position, way);
                if (raised || angle > _config.ChargeAim || distance < _config.ChargeMinRange || distance > _config.ChargeMaxRange || lane < ChargeMinRunway)
                {
                    return false;
                }

                StopRushing();
                Rush(way, lane);
                return true;
            }

            if (angle > AnswerAim || _targetId >= EchoIdOffset || !CanThrowAt(Position + toTarget) || kind == MachineAttackKind.Furrow && distance > _config.FurrowLength)
            {
                return false;
            }

            if (kind == MachineAttackKind.Furrow)
            {
                BeginFurrow();
            }
            else
            {
                BeginThrow(_targetId, distance);
            }

            return true;
        }
    }
}
