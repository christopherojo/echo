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
    }

    /// <summary>
    /// The customs machine's timing, pursuit, and attack decisions, engine-free. It marches briskly behind its shield
    /// within its yard bounds, tracks targets in stepped mechanical ratchets, alternates close-range forward shoves with
    /// jumpable/parryable radial shield slams, and bull-rush charges targets at medium range before skidding to an
    /// overcommitted halt with its rear bell exposed. Ringing its rear bell, parrying a blow, or breaking the shield
    /// leaves it open; live planted echoes can bait its front shield or flank its rear bell.
    /// </summary>
    public sealed class CustomsMachineBrain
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
        int _targetId;
        int _closeAttacks;
        float _ratchetPauseTimer;
        float _ratchetRemaining;
        float _ratchetBurstDuration;
        float _ratchetBurstSpeed;
        bool _skidBlocked;

        /// <param name="turnSpeed">Base degrees per second behind the shield.</param>
        public CustomsMachineBrain(CustomsMachineConfig config, float turnSpeed, Vector3 position, Vector3 facing)
        {
            _config = config;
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

        /// <summary>Whom its shield follows; -1 for nobody yet.</summary>
        public int TargetId => _targetId;

        /// <summary>True on the tick a mechanical ratchet-step turn burst begins.</summary>
        public bool RatchetStepStartedThisTick { get; private set; }

        /// <summary>Total ratchet-step turns started since the last reset.</summary>
        public int RatchetSteps { get; private set; }

        /// <summary>Yaw sign (+1 right, -1 left) of the current or most recent ratchet step.</summary>
        public float RatchetDirection { get; private set; }

        /// <summary>True while locked between ratchet steps while turning toward a target.</summary>
        public bool IsRatchetPaused { get; private set; }

        /// <summary>True while briskly marching toward a target behind the shield.</summary>
        public bool IsPursuing => Phase == MachinePhase.Guarding && MoveVelocity.sqrMagnitude > 0.04f;

        /// <summary>True while winding up or executing an offensive move.</summary>
        public bool IsAttacking => TimeToBash > 0f || TimeToSlam > 0f || Phase == MachinePhase.ChargeWindup || Phase == MachinePhase.Charging;

        /// <summary>Seconds until the shove lands; 0 when none is coming.</summary>
        public float TimeToBash => Phase == MachinePhase.Bashing && !_landed ? Mathf.Max(0f, _config.BashHitTime - PhaseTime) : 0f;

        /// <summary>Seconds until the radial shield slam lands; 0 when none is coming.</summary>
        public float TimeToSlam => Phase == MachinePhase.Slamming && !_landed ? Mathf.Max(0f, _config.SlamWindupTime - PhaseTime) : 0f;

        /// <summary>Seconds until the bull-rush charge launches; 0 when not winding up a charge.</summary>
        public float TimeToCharge => Phase == MachinePhase.ChargeWindup ? Mathf.Max(0f, _config.ChargeWindupTime - PhaseTime) : 0f;

        /// <summary>Normalized progress [0..1] through the charge windup telegraph.</summary>
        public float ChargeWindupProgress => Phase == MachinePhase.ChargeWindup && _config.ChargeWindupTime > 0f
            ? Mathf.Clamp01(PhaseTime / _config.ChargeWindupTime)
            : 0f;

        /// <summary>Normalized progress [0..1] through the shield slam windup telegraph.</summary>
        public float SlamWindupProgress => Phase == MachinePhase.Slamming && _config.SlamWindupTime > 0f
            ? Mathf.Clamp01(PhaseTime / _config.SlamWindupTime)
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

        public void Reset()
        {
            Position = _homePosition;
            Facing = _homeFacing;
            MoveVelocity = Vector2.zero;
            OpenLength = 0f;
            Bashes = 0;
            Charges = 0;
            Slams = 0;
            RatchetSteps = 0;
            RatchetStepStartedThisTick = false;
            RatchetDirection = 0f;
            IsRatchetPaused = false;
            ChargeLaneLength = 0f;
            LastHitKind = MachineAttackKind.None;
            ChargeSkidStartedThisTick = false;
            ChargeHitWallThisTick = false;
            SlamLandedThisTick = false;
            _landed = false;
            _bellRest = 0f;
            _chargeCooldown = _config.ChargeInitialDelay;
            _targetId = -1;
            _closeAttacks = 0;
            _ratchetPauseTimer = 0f;
            _ratchetRemaining = 0f;
            _skidBlocked = false;
            _struckThisAttack.Clear();
            Enter(MachinePhase.Asleep);
        }

        public void Wake()
        {
            if (Phase == MachinePhase.Asleep)
            {
                _chargeCooldown = _config.ChargeInitialDelay;
                Enter(MachinePhase.Waking);
            }
        }

        public void Defeat()
        {
            MoveVelocity = Vector2.zero;
            Enter(MachinePhase.Down);
        }

        /// <summary>Syncs brain position with physics collision clamping; stops a charge on wall/crate impact.</summary>
        public void SyncPosition(Vector3 worldPosition, bool hitObstacle = false)
        {
            Position = ClampToYard(Flat(worldPosition), out _);
            if (hitObstacle && Phase == MachinePhase.Charging)
            {
                MoveVelocity = Vector2.zero;
                _skidBlocked = true;
                ChargeSkidStartedThisTick = true;
                ChargeHitWallThisTick = true;
                Enter(MachinePhase.ChargeRecover);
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
            Enter(MachinePhase.Open);
        }

        /// <summary>A blow got past the shield and rang the bell. True if that opens it.</summary>
        public bool RingBell()
        {
            if (Phase == MachinePhase.Open || Phase == MachinePhase.Down || Phase == MachinePhase.Asleep || _bellRest > 0f)
            {
                return false;
            }

            Expose(_config.BellOpenTime);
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
            MoveVelocity = Vector2.zero;
            PhaseTime += deltaTime;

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

                    if (PhaseTime >= _config.BashTime)
                    {
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.ChargeWindup:
                    _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
                    if (PhaseTime >= _config.ChargeWindupTime)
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

                    if (PhaseTime >= _config.ChargeRecoverTime)
                    {
                        Enter(MachinePhase.Guarding);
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

                    if (PhaseTime >= _config.SlamTime)
                    {
                        Enter(MachinePhase.Guarding);
                    }

                    break;

                case MachinePhase.Open:
                    if (PhaseTime >= OpenLength)
                    {
                        _targetId = -1;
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

        void TickGuarding(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _bellRest = Mathf.Max(0f, _bellRest - deltaTime);
            _chargeCooldown = Mathf.Max(0f, _chargeCooldown - deltaTime);
            if (!Target(players, out Vector2 toTarget))
            {
                _ratchetRemaining = 0f;
                _ratchetPauseTimer = 0f;
                IsRatchetPaused = false;
                return;
            }

            TickRatchetTurn(toTarget, deltaTime);

            float dist = toTarget.magnitude;
            float angle = dist > 1e-5f ? Vector2.Angle(Facing, toTarget) : 0f;

            // Active brisk pursuit while guarding when the target is beyond close stop distance.
            if (dist > _config.PursuitStopDistance && _config.MoveSpeed > 0f && angle <= PursuitMoveAngle && deltaTime > 1e-6f)
            {
                float alignScale = Mathf.Lerp(1f, 0.55f, angle / PursuitMoveAngle);
                float maxStep = Mathf.Max(0f, dist - _config.PursuitStopDistance);
                float stepDist = Mathf.Min(maxStep, _config.MoveSpeed * alignScale * deltaTime);
                Vector2 moveDir = toTarget / dist;
                Vector2 nextPos = ClampToYard(Position + moveDir * stepDist, out _);
                Vector2 moved = nextPos - Position;
                MoveVelocity = moved / deltaTime;
                Position = nextPos;

                // Recompute offset and distance to target after marching.
                toTarget -= moved;
                dist = toTarget.magnitude;
            }

            if (PhaseTime < _config.BashPause || _ratchetRemaining > 0f)
            {
                return;
            }

            // Close-range attacks: alternate quick Shield Bash with radial Shield Slam.
            if (dist <= _config.BashRange && angle <= _config.BashAim)
            {
                bool nextIsSlam = _config.SlamEveryNthCloseAttack >= 2
                    && ((_closeAttacks + 1) % _config.SlamEveryNthCloseAttack == 0);
                _landed = false;
                _closeAttacks++;
                if (nextIsSlam)
                {
                    Slams++;
                    Enter(MachinePhase.Slamming);
                }
                else
                {
                    Bashes++;
                    Enter(MachinePhase.Bashing);
                }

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
                if (runway >= ChargeMinRunway)
                {
                    Facing = chargeDir;
                    ChargeLaneLength = runway;
                    Charges++;
                    _chargeCooldown = _config.ChargeCooldown;
                    _struckThisAttack.Clear();
                    _skidBlocked = false;
                    Enter(MachinePhase.ChargeWindup);
                }
            }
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
                _skidBlocked = hitEdge;
                ChargeSkidStartedThisTick = true;
                ChargeHitWallThisTick = hitEdge;
                Enter(MachinePhase.ChargeRecover);
            }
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

                if (candidate.Id == _targetId && dist <= _config.KeepRange)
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

        float EffectiveTurnSpeed() => _turnSpeed * Mathf.Max(0.5f, _config.TurnSpeedMultiplier);

        float CurrentRatchetPause()
        {
            float effective = EffectiveTurnSpeed();
            if (effective <= 100f)
            {
                return RatchetPauseSeconds;
            }

            float cycle = RatchetStepDegrees / effective;
            return Mathf.Min(RatchetPauseSeconds, cycle * 0.62f);
        }

        /// <summary>
        /// Mechanical ratchet-step turning: locks in place briefly, then clanks <see cref="RatchetStepDegrees"/> in a
        /// short burst whose average rate never exceeds the effective shield turn speed.
        /// </summary>
        void TickRatchetTurn(Vector2 toPlayer, float deltaTime)
        {
            float effectiveTurn = EffectiveTurnSpeed();
            if (effectiveTurn <= 0f || toPlayer.sqrMagnitude < 1e-6f)
            {
                IsRatchetPaused = false;
                return;
            }

            // Carry overflow across sub-steps so pause + burst cadence stays exact at any frame rate.
            float cycle = RatchetStepDegrees / effectiveTurn;
            float pauseDuration = CurrentRatchetPause();
            _ratchetBurstDuration = Mathf.Max(0.035f, cycle - pauseDuration);
            _ratchetBurstSpeed = RatchetStepDegrees / _ratchetBurstDuration;
            float left = Mathf.Max(0f, deltaTime);
            while (left > 1e-6f)
            {
                float angle = Vector2.Angle(Facing, toPlayer);
                if (_ratchetRemaining > 0f)
                {
                    IsRatchetPaused = false;
                    float burstTime = Mathf.Min(left, _ratchetRemaining / _ratchetBurstSpeed);
                    float step = Mathf.Min(_ratchetRemaining, _ratchetBurstSpeed * burstTime);
                    Facing = EnemySenses.TurnToward(Facing, toPlayer, step);
                    _ratchetRemaining -= step;
                    left -= burstTime;
                    if (_ratchetRemaining <= 1e-3f || Vector2.Angle(Facing, toPlayer) <= 0.05f)
                    {
                        _ratchetRemaining = 0f;
                        _ratchetPauseTimer = pauseDuration;
                        IsRatchetPaused = true;
                    }

                    continue;
                }

                if (angle < RatchetEngageAngle)
                {
                    IsRatchetPaused = false;
                    _ratchetPauseTimer = Mathf.Min(_ratchetPauseTimer, pauseDuration);
                    break;
                }

                if (_ratchetPauseTimer > 0f)
                {
                    IsRatchetPaused = true;
                    float wait = Mathf.Min(left, _ratchetPauseTimer);
                    _ratchetPauseTimer -= wait;
                    left -= wait;
                    if (_ratchetPauseTimer > 1e-5f)
                    {
                        break;
                    }

                    _ratchetPauseTimer = 0f;
                }

                _ratchetRemaining = Mathf.Min(RatchetStepDegrees, angle);
                float cross = Facing.x * toPlayer.y - Facing.y * toPlayer.x;
                RatchetDirection = cross <= 0f ? 1f : -1f;
                RatchetStepStartedThisTick = true;
                RatchetSteps++;
                IsRatchetPaused = false;
            }
        }

        void Enter(MachinePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _ratchetRemaining = 0f;
            _ratchetPauseTimer = phase == MachinePhase.Guarding ? CurrentRatchetPause() : 0f;
            IsRatchetPaused = phase == MachinePhase.Guarding;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
