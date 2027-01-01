using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What being hurt does to the machine. It doesn't stand open for as many blows as fit in: after so many it heaves itself up with a
    /// slam, and whoever went for one blow too many is under it. And once half of it is gone its spring runs wild: it rushes several
    /// times without a stop, at one and then at the other, and only the last rush ends in a long skid with its bell to them. Echoes wear
    /// it down as well, also through its shield (N427).
    /// </summary>
    public sealed partial class CustomsMachineBrain
    {
        /// <summary>However much is struck off it, an opening lasts this long (s).</summary>
        const float LeastOpen = 0.7f;
        const float RushAim = 6f;

        /// <summary>So long after an opening echoes can't open it again (s).</summary>
        const float StrainWaits = 1.2f;

        /// <summary>However fast they run round it, it goes after this long (s).</summary>
        const float LongestSwing = 1.2f;

        /// <summary>From lying there to standing (s).</summary>
        public const float RiseTime = 0.75f;

        float _spent;
        float _roomShare;
        float _sinceOpen;
        float _chainRest;
        int _rushesLeft;
        int _rushAt;
        bool _chained;
        bool _crashed;
        bool _wasWild;

        /// <summary>The fight is one for two, also when only one is there: its rests are shorter and it takes more before it heaves itself up.</summary>
        public bool Together { get; set; }

        /// <summary>What is left of its health (0 to 1).</summary>
        public float HealthLeft { get; set; } = 1f;

        /// <summary>Its spring runs wild from here on.</summary>
        public bool IsWild => HealthLeft <= _config.WildFrom && Phase != MachinePhase.Asleep && Phase != MachinePhase.Down;

        /// <summary>It is in the middle of several rushes, and another one follows this one.</summary>
        public bool RushesOn => _rushesLeft > 0;

        /// <summary>How often it has heaved itself up under their blows, and how often it has rushed several times on end.</summary>
        public int Heaves { get; private set; }
        public int Chains { get; private set; }

        /// <summary>True on the tick an opening ended because it had taken enough.</summary>
        public bool HeavedThisTick { get; private set; }

        /// <summary>How long it crouches before this rush, and how long it stands still after it (s).</summary>
        public float ChargeWindup => _chained ? _config.ChainWindup : _config.ChargeWindupTime;
        public float ChargeRecover => _chained ? Mathf.Max(_config.ChainRecover, _config.ChargeRecoverTime * Chain.OpenShare)
            : (_config.ChargeRecoverTime + (_crashed ? _config.CrashTime : 0f)) * Chain.OpenShare;

        bool ForTwo => Together || HasPair;
        float Room => (ForTwo ? _config.OpenRoomForTwo : _config.OpenRoom) * _roomShare;

        /// <summary>The usual length of the wind-up that is running now (s); 0 when none is.</summary>
        public float Tell
        {
            get
            {
                switch (Phase)
                {
                    case MachinePhase.Bashing:
                        return TimeToBash > 0f ? _config.BashHitTime : 0f;
                    case MachinePhase.Slamming:
                        return TimeToSlam > 0f ? _config.SlamWindupTime : 0f;
                    case MachinePhase.Jabbing:
                        return TimeToJab > 0f ? JabHit : 0f;
                    case MachinePhase.SideBlow:
                        return TimeToSide > 0f ? _config.SideHitTime : 0f;
                    case MachinePhase.SpinWindup:
                        return _config.SpinWindupTime;
                    case MachinePhase.ThrowWindup:
                        return _config.ThrowWindup;
                    case MachinePhase.Furrow:
                        return TimeToFurrow > 0f ? _config.FurrowWindup : 0f;
                    case MachinePhase.ChargeWindup:
                    case MachinePhase.Charging:
                        return ChargeWindup;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>A blow got through to it.</summary>
        public void Hurt(float damage)
        {
            if (!IsOpenForDamage)
            {
                return;
            }

            _spent += damage;
            if (Phase == MachinePhase.Toppled && _spent >= Room)
            {
                // It can't slam lying down, but it stops rocking there and struggles up now.
                OpenLength = Mathf.Min(OpenLength, Mathf.Max(PhaseTime, LeastOpen) + RiseTime);
            }
        }

        /// <summary>
        /// Echoes have worn it down: whatever it was about to do, it stands there open. False while it can't: asleep or waking, in the middle
        /// of a rush or a spin, and while it is open or has only just got over that.
        /// </summary>
        public bool StrainOpens()
        {
            if (Phase == MachinePhase.Waking || Phase == MachinePhase.Charging || Phase == MachinePhase.Spinning || IsOpenForDamage || _sinceOpen < StrainWaits)
            {
                return false;
            }

            return Open(MachineOpening.Strain, _config.StrainOpenTime);
        }

        /// <summary>Seconds until its rush reaches somebody who stands in its way; 0 when there is nobody.</summary>
        public float TimeToRush(IReadOnlyList<BossTarget> players)
        {
            if (Phase != MachinePhase.ChargeWindup && Phase != MachinePhase.Charging)
            {
                return 0f;
            }

            float soonest = 0f, lane = ComputeChargeLaneLength(Position, Facing);
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                float ahead = Vector2.Dot(offset, Facing) - _config.ChargeReach;
                if (!player.Alive || player.Id >= EchoIdOffset || _struckThisAttack.Contains(player.Id) || ahead < -_config.ChargeReach || ahead > lane || Mathf.Abs(Cross(Facing, offset)) > _config.ChargeHalfWidth)
                {
                    continue;
                }

                float time = Mathf.Max(0.01f, TimeToCharge + Mathf.Max(0f, ahead) / Mathf.Max(0.1f, _config.ChargeSpeed));
                soonest = soonest <= 0f ? time : Mathf.Min(soonest, time);
            }

            return soonest;
        }

        void ResetWound()
        {
            HealthLeft = 1f;
            Heaves = Chains = 0;
            HeavedThisTick = false;
            _wasWild = false;
            _spent = _sinceOpen = 0f;
            _roomShare = 1f;
            _chainRest = 0f;
            StopRushing();
        }

        void StopRushing()
        {
            _rushesLeft = 0;
            _rushAt = -1;
            _chained = false;
            _crashed = false;
        }

        /// <summary>As its spring breaks loose the attack that runs now is the last of its row.</summary>
        void NoticeWild()
        {
            if (IsWild && !_wasWild)
            {
                _wasWild = true;
                Chain.End();
            }
        }

        /// <summary>What was hard to win, or won by an echo, gives more room for blows.</summary>
        void GiveRoom(MachineOpening how)
        {
            bool hard = how == MachineOpening.EchoBell || how == MachineOpening.Break || how == MachineOpening.Relay || how == MachineOpening.Strain;
            _roomShare = hard ? _config.HardWonRoom : how == MachineOpening.Parry ? _config.ParryRoom : 1f;
        }

        /// <summary>True if it has taken enough and heaves itself up.</summary>
        bool HasHadEnough()
        {
            if (_spent < Room || PhaseTime < LeastOpen)
            {
                return false;
            }

            Heaves++;
            HeavedThisTick = true;
            BeginSlam();
            return true;
        }

        /// <summary>
        /// Several rushes on end, whoever is near: the first with its usual long crouch. Each of them counts in a row of attacks, so within
        /// one it only begins them while there is room for all.
        /// </summary>
        bool TryChain(Vector2 toTarget)
        {
            int rushes = _config.ChainRushes - (ForTwo ? 0 : 1);
            if (!IsWild || _chainRest > 0f || _targetId >= EchoIdOffset || _config.ChainRushes < 2
                || Chain.IsRunning && (_lastKind == MachineAttackKind.Charge || Chain.Begun + rushes > BossChain.Longest))
            {
                return false;
            }

            Vector2 way = toTarget.sqrMagnitude > 1e-4f ? toTarget.normalized : Facing;
            float lane = ComputeChargeLaneLength(Position, way);
            if (lane < ChargeMinRunway || Vector2.Angle(Facing, way) > _config.ChargeAim)
            {
                return false;
            }

            Chains++;
            _chainRest = BossNumbers.Rest(_config.ChainRest);
            _rushesLeft = rushes;
            _chained = false;
            Rush(way, lane);
            return true;
        }

        void Rush(Vector2 way, float lane)
        {
            _rushesLeft = Mathf.Max(0, _rushesLeft - 1);
            _rushAt = _targetId;
            Facing = way;
            ChargeLaneLength = lane;
            Charges++;
            if (!_chained || Chain.GoesOn)
            {
                Count(MachineAttackKind.Charge);
            }

            _chargeCooldown = BossNumbers.Rest(_config.ChargeCooldown);
            _struckThisAttack.Clear();
            _skidBlocked = false;
            _crashed = false;
            Enter(MachinePhase.ChargeWindup);
        }

        /// <summary>Between two rushes: it swings round on its heel to the other one, or to the same one again, and goes. False if there is no other rush.</summary>
        bool TickRushOn(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (_rushesLeft <= 0)
            {
                return false;
            }

            int next = Other(players, _rushAt);
            next = next >= 0 ? next : _rushAt;
            if (!Find(players, next, out Vector2 at))
            {
                _rushesLeft = 0;
                return false;
            }

            if (PhaseTime < ChargeSkidDuration)
            {
                return true;
            }

            Vector2 to = at - Position;
            Vector2 way = to.sqrMagnitude > 1e-4f ? to.normalized : Facing;
            float left = Vector2.SignedAngle(Facing, way);
            float turn = Mathf.Clamp(left, -_config.ChainTurn * deltaTime, _config.ChainTurn * deltaTime);
            Facing = Turned(Facing, turn);
            if (Mathf.Abs(left - turn) > RushAim)
            {
                if (PhaseTime < LongestSwing)
                {
                    return true;
                }

                way = Facing;
            }

            float lane = ComputeChargeLaneLength(Position, way);
            if (lane < ChargeMinRunway)
            {
                // No room that way: this was the last one.
                _rushesLeft = 0;
                _chained = true;
                return false;
            }

            _targetId = next;
            _chained = true;
            Rush(way, lane);
            return true;
        }

        static Vector2 Turned(Vector2 way, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            return new Vector2(way.x * cos - way.y * sin, way.x * sin + way.y * cos).normalized;
        }
    }
}
