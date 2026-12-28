using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Where the machine's shield is.</summary>
    public enum ShieldPlace
    {
        Held,

        /// <summary>On its way to somebody.</summary>
        Out,

        /// <summary>At the end of its way, spinning on the spot.</summary>
        Hanging,

        /// <summary>On its way home; it still strikes.</summary>
        Back,

        /// <summary>In the ground, after going through an echo.</summary>
        Stuck,

        /// <summary>Called home. It strikes nobody.</summary>
        Homing,
    }

    /// <summary>
    /// The shield leaves the machine's hand: at somebody who waits with a raised sword, from one player on to the other, or at an echo,
    /// through which it flies into the ground. While it is away nothing covers the machine's front.
    /// </summary>
    public sealed partial class CustomsMachineBrain
    {
        const float HandReach = 1f;
        const float CatchRange = 1f;
        const float HomingSpeed = 13f;
        const float SentBackHaste = 1.45f;
        const float ThrownLimit = 5f;

        int _throwAt;
        int _passTo;
        int _shieldParries;
        bool _relay;
        bool _sentBack;
        float _leg;
        float _hang;
        float _wrench;
        float _wrenchTime;
        float _lureRest;
        float _answerRest;
        int _answers;
        int _rushes;

        public ShieldPlace Shield { get; private set; }

        /// <summary>Where the shield is while it isn't in its hand (x, z).</summary>
        public Vector2 ShieldAt { get; private set; }

        /// <summary>Which way it flies, or flew last.</summary>
        public Vector2 ShieldWay { get; private set; }

        /// <summary>Nothing covers its front.</summary>
        public bool IsBare => Shield != ShieldPlace.Held;

        /// <summary>The shield on its way strikes whom it meets.</summary>
        public bool ShieldStrikes => (Shield == ShieldPlace.Out || Shield == ShieldPlace.Back) && !_sentBack;

        /// <summary>This throw goes on from one player to the other.</summary>
        public bool IsRelay => _relay && (Phase == MachinePhase.ThrowWindup || Phase == MachinePhase.Thrown);

        /// <summary>How often this throw has been parried.</summary>
        public int ShieldParries => _shieldParries;

        public int Throws { get; private set; }
        public int Lures { get; private set; }

        public bool ShieldLeftThisTick { get; private set; }
        public bool ShieldTurnedThisTick { get; private set; }
        public bool ShieldStuckThisTick { get; private set; }
        public bool ShieldCaughtThisTick { get; private set; }

        /// <summary>It has reached its stuck shield and pulls.</summary>
        public bool IsWrenching => Phase == MachinePhase.Fetching && _wrench > 0f;

        /// <summary>0 to 1 through the coil before a throw.</summary>
        public float ThrowWindupProgress => Phase == MachinePhase.ThrowWindup ? Mathf.Clamp01(PhaseTime / _config.ThrowWindup) : 0f;

        /// <summary>How far the shield can fly from here, this way, up to this far (m). The scene knows the walls; without it the way is free.</summary>
        public System.Func<Vector2, Vector2, float, float> FreeWay { get; set; }

        /// <summary>Seconds until the shield reaches somebody it is flying at; 0 when it isn't.</summary>
        public float TimeToShield(IReadOnlyList<BossTarget> players)
        {
            if (!ShieldStrikes)
            {
                return 0f;
            }

            float soonest = 0f;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - ShieldAt;
                float ahead = Vector2.Dot(offset, ShieldWay);
                if (player.Alive && player.Id < EchoIdOffset && ahead > 0f && Mathf.Abs(Cross(ShieldWay, offset)) <= _config.ThrowHalfWidth)
                {
                    float time = Mathf.Max(0.01f, (ahead - _config.ThrowHalfWidth * 0.5f) / _config.ThrowSpeed);
                    soonest = soonest <= 0f ? time : Mathf.Min(soonest, time);
                }
            }

            return soonest;
        }

        /// <summary>Somebody struck the flying shield back. True if it was flying at them.</summary>
        public bool ParryShield()
        {
            if (Phase != MachinePhase.Thrown || !ShieldStrikes)
            {
                return false;
            }

            _shieldParries++;
            if (_relay && _passTo >= 0 && Shield == ShieldPlace.Out)
            {
                // On to the other one, at once.
                _leg = 0f;
                _hang = 0f;
                return true;
            }

            _sentBack = true;
            SendHome(ShieldPlace.Back);
            return true;
        }

        void ResetShield()
        {
            Shield = ShieldPlace.Held;
            ShieldAt = Position;
            ShieldWay = Facing;
            Throws = 0;
            Lures = 0;
            _throwAt = _passTo = -1;
            _shieldParries = 0;
            _relay = _sentBack = false;
            _wrench = 0f;
            _lureRest = 0f;
            _answerRest = 0f;
            _answers = 0;
            _rushes = 0;
        }

        /// <summary>Whether it would throw at somebody this far off, standing here.</summary>
        bool CanThrowAt(Vector2 at)
        {
            float distance = (at - Position).magnitude;
            if (distance < _config.ThrowMinRange || distance > _config.ThrowMaxRange)
            {
                return false;
            }

            // Not at somebody who has left for good: only a little beyond its own ground.
            return (ClampToYard(at, out _) - at).magnitude <= _config.ThrowBeyond;
        }

        void BeginThrow(int target, float distance, int passTo = -1)
        {
            Throws++;
            _throwAt = target;
            _passTo = passTo;
            _leg = distance;
            _relay = passTo >= 0;
            _shieldParries = 0;
            _sentBack = false;
            _answerRest = _config.AnswerRest;
            Count(MachineAttackKind.Shield);
            if (target >= EchoIdOffset)
            {
                Lures++;
                _lureRest = _config.LureRest;
            }

            Enter(MachinePhase.ThrowWindup);
        }

        void TickThrowWindup(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < _config.ThrowWindup - _config.ThrowLock && Find(players, _throwAt, out Vector2 at))
            {
                TickRatchetTurn(at - Position, deltaTime);
                _leg = (at - Position).magnitude;
            }

            if (PhaseTime < _config.ThrowWindup)
            {
                return;
            }

            float way = Mathf.Max(_leg, _config.ThrowMinRange) - HandReach + _config.ThrowOvershoot;
            if (_throwAt >= EchoIdOffset)
            {
                // It has to be able to get its shield back: no further than its own ground and its arm.
                while (way > 1f && (ClampToYard(Position + Facing * (HandReach + way), out _) - (Position + Facing * (HandReach + way))).magnitude > HandReach)
                {
                    way -= 0.2f;
                }
            }

            Launch(Position + Facing * HandReach, Facing, way, ShieldPlace.Out);
            ShieldLeftThisTick = true;
            Enter(MachinePhase.Thrown);
        }

        void Launch(Vector2 from, Vector2 way, float length, ShieldPlace place)
        {
            ShieldAt = from;
            ShieldWay = way;
            _leg = FreeWay != null ? Mathf.Min(length, FreeWay(from, way, length)) : length;
            _hang = _config.ThrowHang;
            _struckThisAttack.Clear();
            Shield = place;
        }

        void TickThrown(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime > ThrownLimit)
            {
                SendHome(ShieldPlace.Homing);
                Chain.End();
                Enter(MachinePhase.Guarding);
                return;
            }

            switch (Shield)
            {
                case ShieldPlace.Out:
                    Fly(_config.ThrowSpeed * (_shieldParries > 0 ? 1.2f : 1f) * deltaTime, players);
                    if (_leg <= 0f)
                    {
                        if (_throwAt >= EchoIdOffset)
                        {
                            Stick();
                        }
                        else
                        {
                            Shield = ShieldPlace.Hanging;
                        }
                    }

                    break;

                case ShieldPlace.Hanging:
                    _hang -= deltaTime;
                    if (_hang > 0f)
                    {
                        break;
                    }

                    ShieldTurnedThisTick = true;
                    if (_passTo >= 0 && Find(players, _passTo, out Vector2 next))
                    {
                        Vector2 way = next - ShieldAt;
                        int from = _throwAt;
                        _throwAt = _passTo;
                        _passTo = -1;
                        Launch(ShieldAt, way.sqrMagnitude > 0.01f ? way.normalized : -ShieldWay, way.magnitude + _config.ThrowOvershoot * 0.5f, ShieldPlace.Out);
                        _struckThisAttack.Add(from); // it has been with them
                    }
                    else
                    {
                        SendHome(ShieldPlace.Back);
                    }

                    break;

                default:
                    Vector2 home = Position - ShieldAt;
                    float left = home.magnitude;
                    if (left > CatchRange)
                    {
                        ShieldWay = home / left;
                        _leg = left;
                        Fly(Mathf.Min(left, _config.ThrowSpeed * (_sentBack ? SentBackHaste : 1f) * deltaTime), players);
                        break;
                    }

                    Shield = ShieldPlace.Held;
                    ShieldCaughtThisTick = true;
                    if (_relay && _shieldParries >= 2)
                    {
                        Open(MachineOpening.Relay, _config.RelayOpenTime);
                    }
                    else if (_shieldParries > 0)
                    {
                        // In a relay only one of the two sent it on.
                        Open(MachineOpening.Parry, _config.ThrowParryOpenTime * (_relay ? 0.6f : 1f));
                    }
                    else
                    {
                        if (_relay)
                        {
                            Chain.End(); // from one to the other and home again is enough
                        }

                        EndAttack(players);
                    }

                    break;
            }
        }

        /// <summary>One step of the shield's flight. Whoever it passes over is struck, unless they jump it.</summary>
        void Fly(float step, IReadOnlyList<BossTarget> players)
        {
            step = Mathf.Min(step, _leg);
            Vector2 from = ShieldAt;
            ShieldAt += ShieldWay * step;
            _leg -= step;
            if (!ShieldStrikes)
            {
                return;
            }

            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - from;
                float along = Mathf.Clamp(Vector2.Dot(offset, ShieldWay), 0f, step);
                if (player.Alive && !_struckThisAttack.Contains(player.Id) && player.Position.y - _floorY < _config.ThrowJumpClearance
                    && (offset - ShieldWay * along).magnitude <= _config.ThrowHalfWidth)
                {
                    _struckThisAttack.Add(player.Id);
                    _struck.Add(player.Id);
                    LastHitKind = MachineAttackKind.Shield;
                }
            }
        }

        void Stick()
        {
            Shield = ShieldPlace.Stuck;
            ShieldStuckThisTick = true;
            _wrench = 0f;
            _wrenchTime = _config.WrenchTime * Remember(MachineOpening.Lure);
            _struckThisAttack.Clear();
            Chain.End();
            Enter(MachinePhase.Fetching);
        }

        /// <summary>Goes after its shield, shoves aside who stands in the way, and pulls until it comes free. It comes free with a slam.</summary>
        void TickFetching(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            if (_wrench > 0f)
            {
                _wrench -= deltaTime;
                if (_wrench <= 0f)
                {
                    Shield = ShieldPlace.Held;
                    ShieldCaughtThisTick = true;
                    BeginSlam();
                }

                return;
            }

            Vector2 goal = ClampToYard(ShieldAt - ShieldWay * 1.15f, out _);
            Vector2 way = goal - Position;
            float left = way.magnitude;
            if (left > 0.12f && deltaTime > 1e-6f)
            {
                TickRatchetTurn(way, deltaTime);
                Vector2 next = Position + way * Mathf.Min(1f, _config.FetchSpeed * deltaTime / left);
                MoveVelocity = (next - Position) / deltaTime;
                Position = next;
                foreach (BossTarget player in players)
                {
                    if (player.Alive && player.Id < EchoIdOffset && !_struckThisAttack.Contains(player.Id) && player.Position.y - _floorY < _config.ThrowJumpClearance)
                    {
                        Vector2 offset = Flat(player.Position) - Position;
                        if (offset.magnitude <= _config.BargeReach && Vector2.Dot(offset, way) > 0f)
                        {
                            _struckThisAttack.Add(player.Id);
                            _struck.Add(player.Id);
                            LastHitKind = MachineAttackKind.Barge;
                        }
                    }
                }
            }
            else
            {
                Vector2 toShield = ShieldAt - Position;
                if (toShield.sqrMagnitude > 0.01f)
                {
                    TickRatchetTurn(toShield, deltaTime);
                }

                _wrench = Mathf.Max(0.05f, _wrenchTime);
                return;
            }

            if (PhaseTime > _config.FetchLimit)
            {
                SendHome(ShieldPlace.Homing);
                Enter(MachinePhase.Guarding);
            }
        }

        /// <summary>Seconds until it runs into somebody on the way to its stuck shield; 0 when nobody is in its way.</summary>
        public float TimeToBarge(IReadOnlyList<BossTarget> players)
        {
            if (Phase != MachinePhase.Fetching || _wrench > 0f)
            {
                return 0f;
            }

            Vector2 way = ClampToYard(ShieldAt - ShieldWay * 1.15f, out _) - Position;
            float left = way.magnitude, soonest = 0f;
            if (left < 0.12f)
            {
                return 0f;
            }

            way /= left;
            foreach (BossTarget player in players)
            {
                Vector2 offset = Flat(player.Position) - Position;
                float ahead = Vector2.Dot(offset, way), aside = Mathf.Abs(Cross(way, offset));
                if (!player.Alive || player.Id >= EchoIdOffset || _struckThisAttack.Contains(player.Id) || ahead <= 0f || aside > _config.BargeReach)
                {
                    continue;
                }

                float run = ahead - Mathf.Sqrt(_config.BargeReach * _config.BargeReach - aside * aside);
                if (run <= left)
                {
                    float time = Mathf.Max(0.01f, run / Mathf.Max(0.1f, _config.FetchSpeed));
                    soonest = soonest <= 0f ? time : Mathf.Min(soonest, time);
                }
            }

            return soonest;
        }

        void SendHome(ShieldPlace how)
        {
            // Whom it struck on the way out it spares on the way back.
            Shield = how;
            Vector2 home = Position - ShieldAt;
            if (home.sqrMagnitude > 1e-4f)
            {
                ShieldWay = home.normalized;
            }
        }

        /// <summary>Once its owner is opened, falls or gives up, the shield comes home by itself.</summary>
        void TickShieldHome(float deltaTime)
        {
            if (Shield == ShieldPlace.Held || Phase == MachinePhase.Thrown || Phase == MachinePhase.Fetching)
            {
                return;
            }

            Shield = ShieldPlace.Homing;
            Vector2 home = Position - ShieldAt;
            float left = home.magnitude;
            if (left <= CatchRange)
            {
                Shield = ShieldPlace.Held;
                ShieldCaughtThisTick = true;
                return;
            }

            ShieldWay = home / left;
            ShieldAt += ShieldWay * Mathf.Min(left, HomingSpeed * deltaTime);
        }

        static bool Find(IReadOnlyList<BossTarget> players, int id, out Vector2 at)
        {
            foreach (BossTarget player in players)
            {
                if (player.Id == id && player.Alive)
                {
                    at = Flat(player.Position);
                    return true;
                }
            }

            at = default;
            return false;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
