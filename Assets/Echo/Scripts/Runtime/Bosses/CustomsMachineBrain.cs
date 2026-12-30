using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    public enum MachinePhase
    {
        /// <summary>Slumped where it stood, until somebody walks in.</summary>
        Asleep,
        Waking,

        /// <summary>Behind its shield, turning and briskly marching toward its target.</summary>
        Guarding,

        /// <summary>Drawing back, shoving, recovering. It faces one way throughout.</summary>
        Bashing,

        /// <summary>Crouching behind its shield and locking a lane before a bull-rush charge.</summary>
        ChargeWindup,

        /// <summary>Rushing rapidly straight ahead behind its heavy shield.</summary>
        Charging,

        /// <summary>Skidding to a halt after a charge, unable to turn with its rear bell exposed.</summary>
        ChargeRecover,

        /// <summary>Raising its shield and slamming down for a close-range radial shockwave.</summary>
        Slamming,

        /// <summary>Coiling its torso to whip its shield 360° around itself against flankers (PT-26).</summary>
        SpinWindup,

        /// <summary>Spinning its shield a full 360° to knock back nearby flankers (PT-26).</summary>
        Spinning,

        /// <summary>Lost balance from its 360° spin, toppled over onto the flagstones (wide open!) before struggling back up (PT-26).</summary>
        Toppled,

        /// <summary>A quick shove at somebody who holds a heavy blow back within its reach.</summary>
        Jabbing,

        /// <summary>Coiling to throw its shield.</summary>
        ThrowWindup,

        /// <summary>The shield is in the air and the machine is bare, waiting for it with an open hand.</summary>
        Thrown,

        /// <summary>The shield stuck after flying through an echo: after it, and pulling.</summary>
        Fetching,

        /// <summary>The shield's edge driven into the ground, and stones running out from it in a line.</summary>
        Furrow,

        /// <summary>The free arm strikes at one player while the shield stays with the other.</summary>
        SideBlow,

        /// <summary>Its shield is out of the way.</summary>
        Open,
        Down,
    }

    public enum MachineAttackKind
    {
        None,
        Bash,
        Charge,
        Slam,
        Spin,
        Jab,
        Shield,
        Furrow,
        Side,
        Barge,
    }

    /// <summary>
    /// The customs machine's timing, pursuit, and attack decisions, engine-free. It marches briskly behind its shield
    /// within its yard bounds, tracks targets in stepped mechanical ratchets, alternates close-range forward shoves with
    /// jumpable/parryable radial shield slams, and bull-rush charges targets at medium range before skidding to an
    /// overcommitted halt with its rear bell exposed. Ringing its rear bell, parrying a bash, or breaking the shield
    /// leaves it open (what a parry does to its other blows: <see cref="ParryOpens"/>, <see cref="IsTooHeavy"/>); live planted echoes can bait its front shield or flank its rear bell. How it deals with people who wait, with two
    /// at once, with being hurt, its flying shield and how it strings attacks together are in the other parts of this class.
    /// </summary>
    public sealed partial class CustomsMachineBrain
    {
        public const float RatchetStepDegrees = 22f;
        public const float RatchetPauseSeconds = 0.18f;

        /// <summary>Target ids at or above this offset represent live planted echoes rather than players.</summary>
        public const int EchoIdOffset = 100;

        const float RatchetEngageAngle = 1f;
        const float PursuitMoveAngle = 55f;
        const float EchoBaitRange = 4.8f;
        const float EchoBaitAngle = 70f;
        const float ChargeMinRunway = 1.2f;
        const float ChargeSkidDuration = 0.25f;

        /// <summary>It takes this long to fall and get up again, however often it has fallen before (s).</summary>
        const float ShortestTopple = 1.3f;

        readonly CustomsMachineConfig _config;
        readonly float _turnSpeed;
        readonly Vector2 _homePosition;
        readonly Vector2 _homeFacing;
        readonly float _floorY;
        readonly List<int> _struck = new List<int>();
        readonly HashSet<int> _struckThisAttack = new HashSet<int>();

        bool _landed;
        float _bellRest;
        float _chargeCooldown;
        float _spinCooldown;
        float _flankTimer;
        int _targetId;
        int _closeAttacks;
        float _ratchetAccum;
        bool _skidBlocked;

        /// <param name="turnSpeed">Base degrees per second behind the shield.</param>
        /// <param name="seed">How many attacks come in a row depends on it; the scene gives another one for every fight.</param>
        public CustomsMachineBrain(CustomsMachineConfig config, float turnSpeed, Vector3 position, Vector3 facing, int seed = 5)
        {
            _config = config;
            _dice = new System.Random(seed);
            _turnSpeed = turnSpeed;
            _homePosition = Flat(position);
            _floorY = position.y;
            Vector2 flatFacing = Flat(facing);
            _homeFacing = flatFacing.sqrMagnitude > 1e-6f ? flatFacing.normalized : Vector2.down;
            Reset();
        }

        public MachinePhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Live horizontal position in the yard (x, z).</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Starting post in the yard (x, z).</summary>
        public Vector2 HomePosition => _homePosition;

        /// <summary>Horizontal direction the shield faces (x, z).</summary>
        public Vector2 Facing { get; private set; }

        /// <summary>Horizontal velocity applied on the most recent tick (m/s).</summary>
        public Vector2 MoveVelocity { get; private set; }

        /// <summary>How long the current opening lasts (s).</summary>
        public float OpenLength { get; private set; }

        public int Bashes { get; private set; }
        public int Charges { get; private set; }
        public int Slams { get; private set; }
        public int Spins { get; private set; }

        /// <summary>Whom its shield follows; -1 for nobody yet.</summary>
        public int TargetId => _targetId;

        /// <summary>True on the tick a mechanical turn step sound cue fires.</summary>
        public bool RatchetStepStartedThisTick { get; private set; }

        /// <summary>Total turn steps completed since the last reset.</summary>
        public int RatchetSteps { get; private set; }

        /// <summary>Yaw sign (+1 right, -1 left) of the current or most recent turn.</summary>
        public float RatchetDirection { get; private set; }

        /// <summary>True while paused between ratchet steps (false during smooth continuous turning).</summary>
        public bool IsRatchetPaused { get; private set; }

        /// <summary>True while briskly marching toward a target behind the shield.</summary>
        public bool IsPursuing => (Phase == MachinePhase.Guarding || Phase == MachinePhase.Fetching) && MoveVelocity.sqrMagnitude > 0.04f;

        /// <summary>True while completely open to damage from any angle (staggered or toppled).</summary>
        public bool IsOpenForDamage => Phase == MachinePhase.Open || Phase == MachinePhase.Toppled;

        /// <summary>
        /// True while it holds its shield anywhere but in front of it: over its head, behind its hip, over its shoulder. A blow from the
        /// front hurts it then, but opens nothing and breaks nothing off.
        /// </summary>
        public bool IsShieldAside => TimeToSlam > 0f && SlamWindupProgress >= _config.SlamRaised
            || Phase == MachinePhase.SpinWindup && SpinWindupProgress >= _config.SpinDrawn || Phase == MachinePhase.Spinning
            || Phase == MachinePhase.ThrowWindup && ThrowWindupProgress >= _config.ThrowDrawn;

        /// <summary>True while winding up or executing an offensive move.</summary>
        public bool IsAttacking => TimeToBash > 0f || TimeToSlam > 0f || Phase == MachinePhase.ChargeWindup
            || Phase == MachinePhase.Charging || Phase == MachinePhase.SpinWindup || Phase == MachinePhase.Spinning
            || Phase == MachinePhase.ThrowWindup || TimeToJab > 0f || TimeToSide > 0f || TimeToFurrow > 0f;

        /// <summary>Seconds until the shove lands; 0 when none is coming.</summary>
        public float TimeToBash => Phase == MachinePhase.Bashing && !_landed ? Mathf.Max(0f, _config.BashHitTime - PhaseTime) : 0f;

        /// <summary>Seconds until the radial shield slam lands; 0 when none is coming.</summary>
        public float TimeToSlam => Phase == MachinePhase.Slamming && !_landed ? Mathf.Max(0f, _config.SlamWindupTime - PhaseTime) : 0f;

        /// <summary>Seconds until the bull-rush charge launches; 0 when not winding up a charge.</summary>
        public float TimeToCharge => Phase == MachinePhase.ChargeWindup ? Mathf.Max(0f, ChargeWindup - PhaseTime) : 0f;

        /// <summary>Seconds until the 360° shield spin sweeps; 0 when not winding up a spin.</summary>
        public float TimeToSpin => Phase == MachinePhase.SpinWindup ? Mathf.Max(0f, _config.SpinWindupTime - PhaseTime) : 0f;

        /// <summary>Normalized progress [0..1] through the charge windup telegraph.</summary>
        public float ChargeWindupProgress => Phase == MachinePhase.ChargeWindup && ChargeWindup > 0f
            ? Mathf.Clamp01(PhaseTime / ChargeWindup)
            : 0f;

        /// <summary>Normalized progress [0..1] through the shield slam windup telegraph.</summary>
        public float SlamWindupProgress => Phase == MachinePhase.Slamming && _config.SlamWindupTime > 0f
            ? Mathf.Clamp01(PhaseTime / _config.SlamWindupTime)
            : 0f;

        /// <summary>Normalized progress [0..1] through the 360° spin windup telegraph.</summary>
        public float SpinWindupProgress => Phase == MachinePhase.SpinWindup && _config.SpinWindupTime > 0f
            ? Mathf.Clamp01(PhaseTime / _config.SpinWindupTime)
            : 0f;

        /// <summary>Normalized progress [0..1] through the full 360° shield spin.</summary>
        public float SpinProgress => Phase == MachinePhase.Spinning && _config.SpinDuration > 0f
            ? Mathf.Clamp01(PhaseTime / _config.SpinDuration)
            : 0f;

        /// <summary>Normalized progress [0..1] through the toppled-over recovery window.</summary>
        public float ToppleProgress => Phase == MachinePhase.Toppled && _config.ToppleDuration > 0f
            ? Mathf.Clamp01(PhaseTime / Mathf.Max(0.01f, OpenLength))
            : 0f;

        /// <summary>Locked ground-lane length for the current charge telegraph (m).</summary>
        public float ChargeLaneLength { get; private set; }

        /// <summary>Which attack dealt hits on the most recent tick.</summary>
        public MachineAttackKind LastHitKind { get; private set; }

        /// <summary>True on the tick a bull-rush charge transitions into its skid recovery.</summary>
        public bool ChargeSkidStartedThisTick { get; private set; }

        /// <summary>True when a bull-rush charge ended by slamming into the yard boundary or an obstacle.</summary>
        public bool ChargeHitWallThisTick { get; private set; }

        /// <summary>True on the tick a close-range radial shield slam impacts the ground.</summary>
        public bool SlamLandedThisTick { get; private set; }

        /// <summary>True on the tick the machine loses balance after a 360° spin and topples onto the flagstones.</summary>
        public bool ToppleStartedThisTick { get; private set; }

        public void Reset()
        {
            Position = _homePosition;
            Facing = _homeFacing;
            MoveVelocity = Vector2.zero;
            OpenLength = 0f;
            Bashes = 0;
            Charges = 0;
            Slams = 0;
            Spins = 0;
            RatchetSteps = 0;
            RatchetStepStartedThisTick = false;
            RatchetDirection = 0f;
            IsRatchetPaused = false;
            ChargeLaneLength = 0f;
            LastHitKind = MachineAttackKind.None;
            ChargeSkidStartedThisTick = false;
            ChargeHitWallThisTick = false;
            SlamLandedThisTick = false;
            ToppleStartedThisTick = false;
            _landed = false;
            _bellRest = 0f;
            _chargeCooldown = _config.ChargeInitialDelay;
            _spinCooldown = 0f;
            _flankTimer = 0f;
            _targetId = -1;
            _closeAttacks = 0;
            _ratchetAccum = 0f;
            _skidBlocked = false;
            _struckThisAttack.Clear();
            ForgetPlayers();
            ResetShield();
            ResetAnswers();
            ResetWound();
            ResetRow();
            Enter(MachinePhase.Asleep);
        }

        public void Wake()
        {
            if (Phase == MachinePhase.Asleep)
            {
                _chargeCooldown = _config.ChargeInitialDelay;
                _relayRest = _config.RelayFirst;
                Enter(MachinePhase.Waking);
            }
        }

        public void Defeat()
        {
            MoveVelocity = Vector2.zero;
            Chain.End();
            Enter(MachinePhase.Down);
        }

        /// <summary>Syncs brain position with physics collision clamping; stops a charge on wall/crate impact.</summary>
        public void SyncPosition(Vector3 worldPosition, bool hitObstacle = false)
        {
            Position = ClampToYard(Flat(worldPosition), out _);
            if (hitObstacle && Phase == MachinePhase.Charging)
            {
                MoveVelocity = Vector2.zero;
                Skid(blocked: true);
            }
        }

        /// <summary>Leaves it open for this long. Any attack in progress is dropped.</summary>
        public void Expose(float seconds)
        {
            if (Phase == MachinePhase.Asleep || Phase == MachinePhase.Down)
            {
                return;
            }

            OpenLength = seconds;
            MoveVelocity = Vector2.zero;
            _spent = 0f;
            _roomShare = 1f;
            StopRushing();
            Chain.End();
            Enter(MachinePhase.Open);
        }

        /// <summary>A blow got past the shield and rang the bell. True if that opens it. An echo's blow opens it for longer.</summary>
        public bool RingBell(bool byEcho = false)
        {
            if (IsOpenForDamage || Phase == MachinePhase.Down || Phase == MachinePhase.Asleep || _bellRest > 0f)
            {
                return false;
            }

            if (byEcho)
            {
                Open(MachineOpening.EchoBell, _config.EchoBellOpenTime);
            }
            else
            {
                Open(MachineOpening.Bell, _config.BellOpenTime);
            }

            _bellRest = _config.BellRest;
            return true;
        }

        /// <summary>Advances by <paramref name="deltaTime"/>; returns the ids of the targets caught by an attack now.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            LastHitKind = MachineAttackKind.None;
            RatchetStepStartedThisTick = false;
            ChargeSkidStartedThisTick = false;
            ChargeHitWallThisTick = false;
            SlamLandedThisTick = false;
            ToppleStartedThisTick = false;
            ShieldLeftThisTick = false;
            ShieldTurnedThisTick = false;
            ShieldStuckThisTick = false;
            ShieldCaughtThisTick = false;
            FurrowStruckThisTick = false;
            HeavedThisTick = false;
            MoveVelocity = Vector2.zero;
            PhaseTime += deltaTime;
            TickWatch(deltaTime, players);
            TickRests(deltaTime);
            TickShieldHome(deltaTime);
            NoticeWild();

            switch (Phase)
            {
                case MachinePhase.Waking:
                    if (PhaseTime >= _config.WakeTime)
                    {
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.Guarding:
                    TickGuarding(deltaTime, players);
                    break;

                case MachinePhase.Bashing:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
                    if (!_landed && PhaseTime >= _config.BashHitTime)
                    {
                        _landed = true;
                        LastHitKind = MachineAttackKind.Bash;
                        foreach (BossTarget player in players)
                        {
                            if (player.Alive && InBash(player.Position))
                            {
                                _struck.Add(player.Id);
                            }
                        }
                    }

                    if (IsOver)
                    {
                        EndAttack(players);
                    }

                    break;

                case MachinePhase.ChargeWindup:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    if (PhaseTime >= ChargeWindup)
                    {
                        _struckThisAttack.Clear();
                        Enter(MachinePhase.Charging);
                    }

                    break;

                case MachinePhase.Charging:
                    TickCharging(deltaTime, players);
                    break;

                case MachinePhase.ChargeRecover:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    if (!_skidBlocked && PhaseTime < ChargeSkidDuration && deltaTime > 1e-6f)
                    {
                        float t = 1f - PhaseTime / ChargeSkidDuration;
                        float skidSpeed = _config.ChargeSpeed * 0.32f * t * t;
                        Vector2 nextPos = ClampToYard(Position + Facing * (skidSpeed * deltaTime), out bool hitEdge);
                        MoveVelocity = (nextPos - Position) / deltaTime;
                        Position = nextPos;
                        if (hitEdge)
                        {
                            _skidBlocked = true;
                        }
                    }

                    if (TickRushOn(deltaTime, players))
                    {
                        break;
                    }

                    if (PhaseTime >= (Chain.GoesOn ? ChargeSkidDuration : ChargeRecover))
                    {
                        StopRushing();
                        EndAttack(players);
                    }

                    break;

                case MachinePhase.Slamming:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
                    if (!_landed && PhaseTime >= _config.SlamWindupTime)
                    {
                        _landed = true;
                        SlamLandedThisTick = true;
                        LastHitKind = MachineAttackKind.Slam;
                        foreach (BossTarget player in players)
                        {
                            if (player.Alive && InSlam(player.Position))
                            {
                                _struck.Add(player.Id);
                            }
                        }
                    }

                    if (IsOver)
                    {
                        EndAttack(players);
                    }

                    break;

                case MachinePhase.Jabbing:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickJab(deltaTime, players);
                    break;

                case MachinePhase.ThrowWindup:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickThrowWindup(deltaTime, players);
                    break;

                case MachinePhase.Thrown:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickThrown(deltaTime, players);
                    break;

                case MachinePhase.Fetching:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickFetching(deltaTime, players);
                    break;

                case MachinePhase.Furrow:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickFurrow(deltaTime, players);
                    break;

                case MachinePhase.SideBlow:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    TickSideBlow(deltaTime, players);
                    break;

                case MachinePhase.SpinWindup:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
                    if (PhaseTime >= _config.SpinWindupTime)
                    {
                        _struckThisAttack.Clear();
                        Enter(MachinePhase.Spinning);
                    }

                    break;

                case MachinePhase.Spinning:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
                    foreach (BossTarget player in players)
                    {
                        if (player.Alive && !_struckThisAttack.Contains(player.Id) && InSpin(player.Position))
                        {
                            _struckThisAttack.Add(player.Id);
                            _struck.Add(player.Id);
                            LastHitKind = MachineAttackKind.Spin;
                        }
                    }

                    if (PhaseTime >= _config.SpinDuration)
                    {
                        ToppleStartedThisTick = true;
                        _spent = 0f;
                        _roomShare = 1f;
                        OpenLength = Mathf.Max(ShortestTopple, _config.ToppleDuration * Remember(MachineOpening.Topple)) * Chain.OpenShare;
                        Chain.End();
                        Enter(MachinePhase.Toppled);
                    }

                    break;

                case MachinePhase.Toppled:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
                    if (PhaseTime >= OpenLength)
                    {
                        _targetId = -1;
                        _flankTimer = 0f;
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.Open:
                    if (HasHadEnough())
                    {
                        break;
                    }

                    if (PhaseTime >= OpenLength)
                    {
                        _targetId = -1;
                        _flankTimer = 0f;
                        _spinCooldown = Mathf.Max(_spinCooldown, 1.8f);
                        Enter(MachinePhase.Guarding);
                    }

                    break;
            }

            return _struck;
        }

        /// <summary>Whether someone standing here is caught by a shove the way it faces now.</summary>
        public bool InBash(Vector3 position)
        {
            Vector2 offset = Flat(position) - Position;
            float ahead = Vector2.Dot(offset, Facing);
            float aside = Mathf.Abs(offset.x * Facing.y - offset.y * Facing.x);
            return ahead >= 0f && ahead <= _config.BashReach && aside <= _config.BashHalfWidth;
        }

        /// <summary>Whether someone standing here is caught by the bull-rush shield hitbox now.</summary>
        public bool InCharge(Vector3 position)
        {
            Vector2 offset = Flat(position) - Position;
            float ahead = Vector2.Dot(offset, Facing);
            float aside = Mathf.Abs(offset.x * Facing.y - offset.y * Facing.x);
            return ahead >= -0.45f && ahead <= _config.ChargeReach && aside <= _config.ChargeHalfWidth;
        }

        /// <summary>Whether someone standing here is caught by the close-range radial shield slam (jumpable).</summary>
        public bool InSlam(Vector3 position)
        {
            Vector2 offset = Flat(position) - Position;
            if (offset.magnitude > _config.SlamRadius)
            {
                return false;
            }

            return (position.y - _floorY) < _config.SlamJumpClearance;
        }

        /// <summary>Whether someone standing here is caught by the 360° shield spin knockback sweep.</summary>
        public bool InSpin(Vector3 position)
        {
            Vector2 offset = Flat(position) - Position;
            return offset.magnitude <= _config.SpinRadius;
        }

        void TickGuarding(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
            _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
            _spinCooldown = Mathf.Max(0f, _spinCooldown - deltaTime);
            if (!Target(players, out Vector2 toTarget))
            {
                Chain.End();
                _flankTimer = 0f;
                IsRatchetPaused = false;
                return;
            }

            // Detect any living player lingering behind the shield to trigger the 360° Shield Spin-Topple (PT-26).
            if (HasFlankerBehind(players))
            {
                _flankTimer += deltaTime;
                if (_spinCooldown <= 0f && !IsBare && MayStrike && _flankTimer >= _config.SpinFlankTriggerTime)
                {
                    _flankTimer = 0f;
                    _spinCooldown = _config.SpinCooldown;
                    Spins++;
                    Count(MachineAttackKind.Spin);
                    _struckThisAttack.Clear();
                    Enter(MachinePhase.SpinWindup);
                    return;
                }
            }
            else
            {
                _flankTimer = Mathf.Max(0f, _flankTimer - deltaTime * 1.5f);
            }

            if (!IsBare && (!Chain.IsRunning || MayStrike) && TryLure(players))
            {
                return;
            }

            if (Chain.IsRunning)
            {
                TickRow(toTarget, deltaTime, players);
                return;
            }

            TickRatchetTurn(toTarget, deltaTime);
            if (!IsBare && MayStrike && TrySideBlow(players))
            {
                return;
            }

            if (!IsBare && _targetId < EchoIdOffset && (HoldsCharge(_targetId) || StandsAbout(_targetId) && toTarget.magnitude > _config.BashRange)
                && TickWary(players, toTarget, deltaTime))
            {
                return;
            }

            float dist = toTarget.magnitude;
            float angle = dist > 1e-5f ? Vector2.Angle(Facing, toTarget) : 0f;

            March(ref toTarget, deltaTime);
            dist = toTarget.magnitude;
            if (PhaseTime < Pause || IsBare)
            {
                return;
            }

            if (TryChain(toTarget))
            {
                return;
            }

            // Close-range attacks: alternate quick Shield Bash with radial Shield Slam.
            if (dist <= _config.BashRange && angle <= _config.BashAim)
            {
                StrikeClose();
                return;
            }

            if (TryRelay(players, toTarget, angle))
            {
                return;
            }

            // Medium-range Bull-Rush Charge when cooldown is ready and runway inside the yard is clear.
            if (_chargeCooldown <= 0f
                && dist >= _config.ChargeMinRange
                && dist <= _config.ChargeMaxRange
                && angle <= _config.ChargeAim)
            {
                Vector2 chargeDir = dist > 1e-5f ? toTarget / dist : Facing;
                float runway = ComputeChargeLaneLength(Position, chargeDir);
                if (_config.ThrowEveryNthRush > 0 && _targetId < EchoIdOffset && _rushes % _config.ThrowEveryNthRush == _config.ThrowEveryNthRush - 1 && CanThrowAt(Position + toTarget))
                {
                    _rushes++;
                    _chargeCooldown = BossNumbers.Rest(_config.ChargeCooldown);
                    BeginThrow(_targetId, dist);
                }
                else if (runway >= ChargeMinRunway)
                {
                    _rushes++;
                    StopRushing();
                    Rush(chargeDir, runway);
                }
            }
        }

        /// <summary>After its target, up to arm's length, as long as it more or less faces them.</summary>
        void March(ref Vector2 toTarget, float deltaTime)
        {
            float dist = toTarget.magnitude;
            float angle = dist > 1e-5f ? Vector2.Angle(Facing, toTarget) : 0f;
            if (dist <= _config.PursuitStopDistance || _config.MoveSpeed <= 0f || angle > PursuitMoveAngle || deltaTime <= 1e-6f)
            {
                return;
            }

            float alignScale = Mathf.Lerp(1f, 0.55f, angle / PursuitMoveAngle);
            float maxStep = Mathf.Max(0f, dist - _config.PursuitStopDistance);
            float stepDist = Mathf.Min(maxStep, _config.MoveSpeed * alignScale * deltaTime);
            Vector2 moveDir = toTarget / dist;
            Vector2 nextPos = ClampToYard(Position + moveDir * stepDist, out _);
            Vector2 moved = nextPos - Position;
            MoveVelocity = moved / deltaTime;
            Position = nextPos;
            toTarget -= moved;
        }

        /// <summary>Within arm's reach: shoves and slams in turns.</summary>
        void StrikeClose()
        {
            bool nextIsSlam = _config.SlamEveryNthCloseAttack >= 2
                && ((_closeAttacks + 1) % _config.SlamEveryNthCloseAttack == 0);
            _closeAttacks++;
            if (nextIsSlam)
            {
                BeginSlam();
            }
            else if (Bashes > 0)
            {
                BeginJab(leads: true);
            }
            else
            {
                // The first one comes without the quick shove, so that it can be learnt.
                Count(MachineAttackKind.Bash);
                BeginBash();
            }
        }

        void BeginBash()
        {
            _landed = false;
            Bashes++;
            Enter(MachinePhase.Bashing);
        }

        void BeginSlam()
        {
            _landed = false;
            Slams++;
            Count(MachineAttackKind.Slam);
            Enter(MachinePhase.Slamming);
        }

        /// <summary>An echo out in front of it draws its shield, unless a player is close enough to be shoved.</summary>
        bool TryLure(IReadOnlyList<BossTarget> players)
        {
            if (_lureRest > 0f)
            {
                return false;
            }

            foreach (BossTarget echo in players)
            {
                Vector2 offset = Flat(echo.Position) - Position;
                if (echo.Id < EchoIdOffset || !echo.Alive || !CanThrowAt(Position + offset) || Vector2.Angle(Facing, offset) > EchoBaitAngle)
                {
                    continue;
                }

                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Id < EchoIdOffset && InFront(player.Position, _config.BashRange, _config.BashRange))
                    {
                        return false;
                    }
                }

                _targetId = echo.Id;
                BeginThrow(echo.Id, offset.magnitude);
                return true;
            }

            return false;
        }

        void TickCharging(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
            bool hitEdge = false;
            if (deltaTime > 1e-6f)
            {
                Vector2 nextPos = ClampToYard(Position + Facing * (_config.ChargeSpeed * deltaTime), out hitEdge);
                MoveVelocity = (nextPos - Position) / deltaTime;
                Position = nextPos;
            }

            foreach (BossTarget player in players)
            {
                if (player.Alive && !_struckThisAttack.Contains(player.Id) && InCharge(player.Position))
                {
                    _struckThisAttack.Add(player.Id);
                    _struck.Add(player.Id);
                    LastHitKind = MachineAttackKind.Charge;
                }
            }

            if (hitEdge || PhaseTime >= _config.ChargeDuration)
            {
                Skid(hitEdge);
            }
        }

        /// <summary>The end of a rush. One that met nobody leaves the bell on its back open to anybody who is quick, however lately it was rung.</summary>
        void Skid(bool blocked)
        {
            bool missed = true;
            foreach (int id in _struckThisAttack)
            {
                missed &= id >= EchoIdOffset;
            }

            _skidBlocked = blocked;
            _crashed = missed && blocked && !_chained && !RushesOn;
            _bellRest = missed ? 0f : _bellRest;
            ChargeSkidStartedThisTick = true;
            ChargeHitWallThisTick = blocked;
            Enter(MachinePhase.ChargeRecover);
        }

        /// <summary>
        /// Target selection: a live planted echo standing in front of the shield can bait and hold its gaze so a player
        /// can flank behind, while an echo behind it never steals gaze from a player in front. Otherwise stays on its
        /// current player while within <see cref="CustomsMachineConfig.KeepRange"/> or picks the nearest living player.
        /// </summary>
        bool Target(IReadOnlyList<BossTarget> players, out Vector2 toTarget)
        {
            toTarget = Vector2.zero;
            float bestPlayerDist = float.MaxValue;
            Vector2 bestPlayerOffset = Vector2.zero;
            int nearestPlayer = -1;
            bool keptCurrentPlayer = false;
            Vector2 keptPlayerOffset = Vector2.zero;
            float keptPlayerDist = float.MaxValue;

            float bestFrontEchoDist = float.MaxValue;
            Vector2 bestFrontEchoOffset = Vector2.zero;
            int nearestFrontEcho = -1;

            bool eyeFound = false;
            Vector2 eyeOffset = Vector2.zero;
            bool raisedFound = false;
            int raisedId = -1;
            Vector2 raisedOffset = Vector2.zero;

            float bestAnyEchoDist = float.MaxValue;
            Vector2 bestAnyEchoOffset = Vector2.zero;
            int nearestAnyEcho = -1;

            foreach (BossTarget candidate in players)
            {
                if (!candidate.Alive)
                {
                    continue;
                }

                Vector2 offset = Flat(candidate.Position) - Position;
                float dist = offset.magnitude;
                bool isEcho = candidate.Id >= EchoIdOffset;
                if (_eye > 0f && candidate.Id == _eyeId)
                {
                    eyeFound = true;
                    eyeOffset = offset;
                }

                if (!isEcho && candidate.Id != _targetId && HoldsCharge(candidate.Id) && (!raisedFound || LeftLonger(candidate.Id, raisedId)))
                {
                    raisedFound = true;
                    raisedId = candidate.Id;
                    raisedOffset = offset;
                }

                if (isEcho)
                {
                    if (dist < bestAnyEchoDist)
                    {
                        bestAnyEchoDist = dist;
                        bestAnyEchoOffset = offset;
                        nearestAnyEcho = candidate.Id;
                    }

                    float angle = dist > 1e-5f ? Vector2.Angle(Facing, offset) : 0f;
                    if (dist <= EchoBaitRange && angle <= EchoBaitAngle && dist < bestFrontEchoDist)
                    {
                        bestFrontEchoDist = dist;
                        bestFrontEchoOffset = offset;
                        nearestFrontEcho = candidate.Id;
                    }

                    continue;
                }

                if (candidate.Id == _targetId && (dist <= _config.KeepRange || _living > 2 && PhaseTime < _config.TurnPatience))
                {
                    keptCurrentPlayer = true;
                    keptPlayerOffset = offset;
                    keptPlayerDist = dist;
                }

                if (dist < bestPlayerDist)
                {
                    bestPlayerDist = dist;
                    bestPlayerOffset = offset;
                    nearestPlayer = candidate.Id;
                }
            }

            // An echo that rings its shield has its eye until it fades.
            if (eyeFound && _eyeId >= EchoIdOffset)
            {
                _targetId = _eyeId;
                toTarget = eyeOffset;
                return true;
            }

            // A front-planted echo baits the shield if it is closer than the player or we already locked onto it.
            if (nearestFrontEcho >= 0)
            {
                float referencePlayerDist = keptCurrentPlayer ? keptPlayerDist : bestPlayerDist;
                if (_targetId == nearestFrontEcho || bestFrontEchoDist <= referencePlayerDist + 0.5f)
                {
                    _targetId = nearestFrontEcho;
                    toTarget = bestFrontEchoOffset;
                    return true;
                }
            }

            // So has a player who rings it, however much the other one does behind its back.
            if (eyeFound)
            {
                _targetId = _eyeId;
                toTarget = eyeOffset;
                return true;
            }

            // Somebody else raises their sword where it can see it, and the one it faces is not close enough to matter.
            if (raisedFound && _answerRest <= 0f && !(keptCurrentPlayer && keptPlayerDist <= _config.BashRange))
            {
                _targetId = raisedId;
                toTarget = raisedOffset;
                return true;
            }

            if (keptCurrentPlayer)
            {
                toTarget = keptPlayerOffset;
                return true;
            }

            if (nearestPlayer >= 0)
            {
                _targetId = nearestPlayer;
                toTarget = bestPlayerOffset;
                return true;
            }

            if (nearestAnyEcho >= 0)
            {
                _targetId = nearestAnyEcho;
                toTarget = bestAnyEchoOffset;
                return true;
            }

            _targetId = -1;
            return false;
        }

        Vector2 ClampToYard(Vector2 candidate, out bool hitEdge)
        {
            hitEdge = false;
            Vector2 clamped = candidate;

            if (_config.RoamHalfExtents.x > 0f && _config.RoamHalfExtents.y > 0f)
            {
                float minX = _homePosition.x - _config.RoamHalfExtents.x;
                float maxX = _homePosition.x + _config.RoamHalfExtents.x;
                float minZ = _homePosition.y - _config.RoamHalfExtents.y;
                float maxZ = _homePosition.y + _config.RoamHalfExtents.y;
                float cx = Mathf.Clamp(clamped.x, minX, maxX);
                float cz = Mathf.Clamp(clamped.y, minZ, maxZ);
                if (Mathf.Abs(cx - clamped.x) > 1e-4f || Mathf.Abs(cz - clamped.y) > 1e-4f)
                {
                    hitEdge = true;
                }

                clamped = new Vector2(cx, cz);
            }

            if (_config.MaxRoamRadius > 0f)
            {
                Vector2 offset = clamped - _homePosition;
                float dist = offset.magnitude;
                if (dist > _config.MaxRoamRadius)
                {
                    clamped = _homePosition + offset * (_config.MaxRoamRadius / dist);
                    hitEdge = true;
                }
            }

            return clamped;
        }

        float ComputeChargeLaneLength(Vector2 origin, Vector2 dir)
        {
            float maxDist = Mathf.Max(0f, _config.ChargeSpeed * _config.ChargeDuration);
            if (maxDist <= 0f || dir.sqrMagnitude < 1e-6f)
            {
                return 0f;
            }

            Vector2 unit = dir.normalized;
            float best = maxDist;

            if (_config.RoamHalfExtents.x > 0f && _config.RoamHalfExtents.y > 0f)
            {
                float minX = _homePosition.x - _config.RoamHalfExtents.x;
                float maxX = _homePosition.x + _config.RoamHalfExtents.x;
                float minZ = _homePosition.y - _config.RoamHalfExtents.y;
                float maxZ = _homePosition.y + _config.RoamHalfExtents.y;
                if (Mathf.Abs(unit.x) > 1e-5f)
                {
                    float tx = ((unit.x > 0f ? maxX : minX) - origin.x) / unit.x;
                    if (tx >= 0f && tx < best)
                    {
                        best = tx;
                    }
                }

                if (Mathf.Abs(unit.y) > 1e-5f)
                {
                    float tz = ((unit.y > 0f ? maxZ : minZ) - origin.y) / unit.y;
                    if (tz >= 0f && tz < best)
                    {
                        best = tz;
                    }
                }
            }

            if (_config.MaxRoamRadius > 0f)
            {
                Vector2 rel = origin - _homePosition;
                float b = Vector2.Dot(rel, unit);
                float c = rel.sqrMagnitude - _config.MaxRoamRadius * _config.MaxRoamRadius;
                float disc = b * b - c;
                if (disc >= 0f)
                {
                    float tCircle = -b + Mathf.Sqrt(disc);
                    if (tCircle >= 0f && tCircle < best)
                    {
                        best = tCircle;
                    }
                }
            }

            return Mathf.Max(0f, best);
        }

        bool HasFlankerBehind(IReadOnlyList<BossTarget> players)
        {
            if (_config.SpinTriggerRange <= 0f || _config.SpinFlankTriggerTime <= 0f)
            {
                return false;
            }

            foreach (BossTarget candidate in players)
            {
                if (!candidate.Alive || candidate.Id >= EchoIdOffset)
                {
                    continue;
                }

                Vector2 offset = Flat(candidate.Position) - Position;
                float dist = offset.magnitude;
                if (dist > _config.SpinTriggerRange || dist < 1e-4f)
                {
                    continue;
                }

                if (Vector2.Angle(Facing, offset) >= _config.SpinFlankAngle)
                {
                    return true;
                }
            }

            return false;
        }

        float EffectiveTurnSpeed() => _turnSpeed * Mathf.Max(0.5f, _config.TurnSpeedMultiplier);

        /// <summary>
        /// Smooth high-torque mechanical turning (PT-26): rotates continuously toward the target without vibrating
        /// micro-ratchet pauses, firing subtle turn-step cues every ~45° of accumulated rotation.
        /// </summary>
        /// <param name="speed">Degrees per second; 0 for its usual speed behind the shield.</param>
        void TickRatchetTurn(Vector2 toPlayer, float deltaTime, float speed = 0f)
        {
            float effectiveTurn = speed > 0f ? speed : EffectiveTurnSpeed();
            IsRatchetPaused = false;
            if (effectiveTurn <= 0f || toPlayer.sqrMagnitude < 1e-6f || deltaTime <= 0f)
            {
                return;
            }

            float angle = Vector2.Angle(Facing, toPlayer);
            if (angle < RatchetEngageAngle)
            {
                return;
            }

            float cross = Facing.x * toPlayer.y - Facing.y * toPlayer.x;
            RatchetDirection = cross <= 0f ? 1f : -1f;
            float maxStep = Mathf.Min(angle, effectiveTurn * deltaTime);
            Facing = EnemySenses.TurnToward(Facing, toPlayer, maxStep);
            _ratchetAccum += maxStep;
            if (_ratchetAccum >= 45f)
            {
                _ratchetAccum -= 45f;
                RatchetStepStartedThisTick = true;
                RatchetSteps++;
            }
        }

        void Enter(MachinePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _ratchetAccum = 0f;
            IsRatchetPaused = false;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
