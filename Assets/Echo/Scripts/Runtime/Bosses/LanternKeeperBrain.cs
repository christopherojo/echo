using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum LanternKeeperPhase
    {
        Dormant,
        Entrance,
        Stalk,
        SweepWindup,
        SweepStrike,
        SweepRecover,
        ThrustWindup,
        ThrustStrike,
        ThrustRecover,
        SlamWindup,
        SlamStrike,
        SlamRecover,
        PhaseShift,
        WaveWindup,
        WaveCast,
        WaveRecover,
        EchoWindup,
        EchoStrike,
        EchoRecover,
        Staggered,
        Defeated,
    }

    public enum LanternKeeperBlow
    {
        Sweep,
        Thrust,
        Slam,
        TwinWave,
        EchoSlash,
        EchoAfterimage,
        PhaseBurst,
    }

    public enum LanternKeeperEventKind
    {
        EntranceStarted,
        SwingReleased,
        ThrustReleased,
        SlamImpact,
        PhaseTwoEntered,
        WaveReleased,
        AfterimageSpawned,
        AfterimageStruck,
        Parried,
        Defeated,
    }

    public readonly struct LanternKeeperHit
    {
        public readonly int Id;
        public readonly LanternKeeperBlow Blow;
        public readonly Vector2 Push;

        public LanternKeeperHit(int id, LanternKeeperBlow blow, Vector2 push)
        {
            Id = id;
            Blow = blow;
            Push = push;
        }
    }

    public readonly struct LanternKeeperEvent
    {
        public readonly LanternKeeperEventKind Kind;
        public readonly Vector2 At;

        public LanternKeeperEvent(LanternKeeperEventKind kind, Vector2 at)
        {
            Kind = kind;
            At = at;
        }
    }

    /// <summary>One traveling violet-gold shockwave unleashed during Phase 2's Twin Lantern Wave.</summary>
    public sealed class LanternWave
    {
        public Vector2 Origin;
        public Vector2 Position;
        public Vector2 Direction;
        public float Traveled;
        public float MaxDistance;
        public readonly HashSet<int> HitIds = new HashSet<int>();
    }

    /// <summary>An abyssal echo afterimage left behind in Phase 2 that repeats the Keeper's slash after a brief delay.</summary>
    public sealed class LanternAfterimage
    {
        public Vector2 Position;
        public Vector2 Forward;
        public float TimeLeft;
        public float Duration;
    }

    /// <summary>
    /// Pure C# state machine for the Lantern Keeper final boss in the Old Capital.
    /// Zero MonoBehaviour dependencies so every phase transition, parry opening, twin lantern wave,
    /// abyssal afterimage, and defeat state can be verified deterministically in EditMode tests.
    /// </summary>
    public sealed class LanternKeeperBrain
    {
        readonly LanternKeeperConfig _config;
        readonly Vector2 _middle;
        readonly float _radius;
        readonly List<LanternKeeperHit> _hits = new List<LanternKeeperHit>();
        readonly List<LanternKeeperEvent> _events = new List<LanternKeeperEvent>();
        readonly List<LanternWave> _waves = new List<LanternWave>();
        readonly List<LanternAfterimage> _afterimages = new List<LanternAfterimage>();
        readonly HashSet<int> _hitThisAttack = new HashSet<int>();

        float _cooldown;
        int _attackStep;
        int _lastAttack = -1;
        bool _phaseBurstFired;
        bool _waveFired;
        bool _afterimageSpawned;

        public LanternKeeperBrain(LanternKeeperConfig config, Vector2 middle, float radius)
        {
            _config = config;
            _middle = middle;
            _radius = Mathf.Max(4f, radius);
            Reset();
        }

        public LanternKeeperPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public int Stage { get; private set; } = 1;
        public bool Together { get; set; }
        public float HealthFraction { get; set; } = 1f;
        public Vector2 Position { get; private set; }
        public float Heading { get; private set; }
        public float Speed { get; private set; }

        public Vector2 Forward
        {
            get
            {
                float rad = Heading * Mathf.Deg2Rad;
                return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            }
        }

        public bool IsAlive => Phase != LanternKeeperPhase.Defeated;
        public bool IsFighting => Phase != LanternKeeperPhase.Dormant && Phase != LanternKeeperPhase.Defeated;
        public bool IsInvulnerable => Phase == LanternKeeperPhase.Dormant || Phase == LanternKeeperPhase.Entrance || Phase == LanternKeeperPhase.PhaseShift || Phase == LanternKeeperPhase.Defeated;
        public bool IsOpen => Phase == LanternKeeperPhase.Staggered || Phase == LanternKeeperPhase.SlamRecover || Phase == LanternKeeperPhase.WaveRecover;
        public bool IsDefeated => Phase == LanternKeeperPhase.Defeated;
        public IReadOnlyList<LanternKeeperEvent> Events => _events;
        public IReadOnlyList<LanternWave> Waves => _waves;
        public IReadOnlyList<LanternAfterimage> Afterimages => _afterimages;

        public void Reset()
        {
            Phase = LanternKeeperPhase.Dormant;
            PhaseTime = 0f;
            Stage = 1;
            HealthFraction = 1f;
            Position = _middle + new Vector2(0f, 6f);
            Heading = 180f;
            Speed = 0f;
            _cooldown = 0.6f;
            _attackStep = 0;
            _lastAttack = -1;
            _phaseBurstFired = false;
            _waveFired = false;
            _afterimageSpawned = false;
            _waves.Clear();
            _afterimages.Clear();
            _hits.Clear();
            _events.Clear();
            _hitThisAttack.Clear();
        }

        public void Begin(int playerCount = 1)
        {
            Together = playerCount > 1;
            if (Phase != LanternKeeperPhase.Dormant)
            {
                return;
            }

            Enter(LanternKeeperPhase.Entrance);
            _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.EntranceStarted, Position));
        }

        /// <summary>Updates health fraction and triggers Phase 2 when HP drops below <see cref="LanternKeeperConfig.Phase2Threshold"/>.</summary>
        public void NotifyHealth(float fraction)
        {
            HealthFraction = Mathf.Clamp01(fraction);
            if (HealthFraction <= 0f)
            {
                Defeat();
                return;
            }

            if (Stage == 1 && IsFighting && Phase != LanternKeeperPhase.Entrance && HealthFraction < _config.Phase2Threshold)
            {
                EnterPhaseTwo();
            }
        }

        public void Parried()
        {
            if (IsInvulnerable || Phase == LanternKeeperPhase.Staggered)
            {
                return;
            }

            Enter(LanternKeeperPhase.Staggered);
            _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.Parried, Position));
        }

        public void Defeat()
        {
            if (Phase == LanternKeeperPhase.Defeated)
            {
                return;
            }

            _waves.Clear();
            _afterimages.Clear();
            Speed = 0f;
            Enter(LanternKeeperPhase.Defeated);
            _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.Defeated, Position));
        }

        /// <summary>Damage multiplier for an incoming sword hit (0 when invulnerable, higher when open/staggered).</summary>
        public float DamageShare()
        {
            if (IsInvulnerable)
            {
                return 0f;
            }

            return IsOpen ? _config.OpenDamageMultiplier : 1f;
        }

        /// <summary>Seconds until the current parryable strike lands, or -1 if none is imminent.</summary>
        public float TimeToParryableBlow()
        {
            switch (Phase)
            {
                case LanternKeeperPhase.SweepWindup:
                    return Mathf.Max(0f, _config.SweepWindup - PhaseTime);
                case LanternKeeperPhase.ThrustWindup:
                    return Mathf.Max(0f, _config.ThrustWindup - PhaseTime);
                case LanternKeeperPhase.EchoWindup:
                    return Mathf.Max(0f, _config.EchoWindup - PhaseTime);
                default:
                    return -1f;
            }
        }

        public IReadOnlyList<LanternKeeperHit> Tick(float dt, IReadOnlyList<BossTarget> targets)
        {
            _hits.Clear();
            _events.Clear();
            if (dt <= 0f)
            {
                return _hits;
            }

            PhaseTime += dt;
            Speed = 0f;

            if (Phase == LanternKeeperPhase.Dormant || Phase == LanternKeeperPhase.Defeated)
            {
                return _hits;
            }

            TickWaves(dt, targets);
            TickAfterimages(dt, targets);

            BossTarget? nearest = FindNearest(targets);
            switch (Phase)
            {
                case LanternKeeperPhase.Entrance:
                    if (nearest.HasValue)
                    {
                        Face(Flat(nearest.Value.Position), dt);
                    }

                    if (PhaseTime >= _config.EntranceTime)
                    {
                        _cooldown = 0.35f;
                        Enter(LanternKeeperPhase.Stalk);
                    }

                    break;

                case LanternKeeperPhase.PhaseShift:
                    if (nearest.HasValue)
                    {
                        Face(Flat(nearest.Value.Position), dt * 0.6f);
                    }

                    if (!_phaseBurstFired && PhaseTime >= _config.PhaseTransitionTime * 0.45f)
                    {
                        _phaseBurstFired = true;
                        HitCircle(targets, Position, _config.PhaseBurstRadius, LanternKeeperBlow.PhaseBurst);
                    }

                    if (PhaseTime >= _config.PhaseTransitionTime)
                    {
                        _cooldown = 0.25f;
                        Enter(LanternKeeperPhase.Stalk);
                    }

                    break;

                case LanternKeeperPhase.Stalk:
                    TickStalk(dt, nearest);
                    break;

                case LanternKeeperPhase.SweepWindup:
                    if (nearest.HasValue && PhaseTime < _config.SweepWindup * 0.65f)
                    {
                        Face(Flat(nearest.Value.Position), dt * 0.7f);
                    }

                    if (PhaseTime >= _config.SweepWindup)
                    {
                        _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.SwingReleased, Position));
                        Enter(LanternKeeperPhase.SweepStrike);
                    }

                    break;

                case LanternKeeperPhase.SweepStrike:
                    HitArc(targets, _config.SweepReach, _config.SweepArcDegrees, LanternKeeperBlow.Sweep);
                    if (PhaseTime >= _config.SweepContact)
                    {
                        Enter(LanternKeeperPhase.SweepRecover);
                    }

                    break;

                case LanternKeeperPhase.SweepRecover:
                    if (PhaseTime >= _config.SweepRecover)
                    {
                        FinishAttack();
                    }

                    break;

                case LanternKeeperPhase.ThrustWindup:
                    if (nearest.HasValue && PhaseTime < _config.ThrustWindup * 0.75f)
                    {
                        Face(Flat(nearest.Value.Position), dt);
                    }

                    if (PhaseTime >= _config.ThrustWindup)
                    {
                        _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.ThrustReleased, Position));
                        Enter(LanternKeeperPhase.ThrustStrike);
                    }

                    break;

                case LanternKeeperPhase.ThrustStrike:
                    Move(Forward * (_config.ThrustLungeSpeed * dt), dt);
                    HitBox(targets, _config.ThrustReach, _config.ThrustHalfWidth, LanternKeeperBlow.Thrust);
                    if (PhaseTime >= _config.ThrustContact)
                    {
                        Enter(LanternKeeperPhase.ThrustRecover);
                    }

                    break;

                case LanternKeeperPhase.ThrustRecover:
                    if (PhaseTime >= _config.ThrustRecover)
                    {
                        FinishAttack();
                    }

                    break;

                case LanternKeeperPhase.SlamWindup:
                    if (nearest.HasValue && PhaseTime < _config.SlamWindup * 0.6f)
                    {
                        Face(Flat(nearest.Value.Position), dt * 0.6f);
                    }

                    if (PhaseTime >= _config.SlamWindup)
                    {
                        Vector2 impact = Position + Forward * _config.SlamReach;
                        _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.SlamImpact, impact));
                        Enter(LanternKeeperPhase.SlamStrike);
                    }

                    break;

                case LanternKeeperPhase.SlamStrike:
                    HitCircle(targets, Position + Forward * _config.SlamReach, _config.SlamRadius, LanternKeeperBlow.Slam);
                    if (PhaseTime >= _config.SlamContact)
                    {
                        Enter(LanternKeeperPhase.SlamRecover);
                    }

                    break;

                case LanternKeeperPhase.SlamRecover:
                    if (PhaseTime >= _config.SlamRecover)
                    {
                        FinishAttack();
                    }

                    break;

                case LanternKeeperPhase.WaveWindup:
                    if (nearest.HasValue && PhaseTime < _config.WaveWindup * 0.75f)
                    {
                        Face(Flat(nearest.Value.Position), dt);
                    }

                    if (PhaseTime >= _config.WaveWindup)
                    {
                        _waveFired = false;
                        Enter(LanternKeeperPhase.WaveCast);
                    }

                    break;

                case LanternKeeperPhase.WaveCast:
                    if (!_waveFired)
                    {
                        _waveFired = true;
                        SpawnTwinWaves();
                    }

                    if (PhaseTime >= _config.WaveCastTime)
                    {
                        Enter(LanternKeeperPhase.WaveRecover);
                    }

                    break;

                case LanternKeeperPhase.WaveRecover:
                    if (PhaseTime >= _config.WaveRecover)
                    {
                        FinishAttack();
                    }

                    break;

                case LanternKeeperPhase.EchoWindup:
                    if (nearest.HasValue && PhaseTime < _config.EchoWindup * 0.7f)
                    {
                        Face(Flat(nearest.Value.Position), dt * 1.15f);
                    }

                    if (PhaseTime >= _config.EchoWindup)
                    {
                        _afterimageSpawned = false;
                        Enter(LanternKeeperPhase.EchoStrike);
                    }

                    break;

                case LanternKeeperPhase.EchoStrike:
                    Move(Forward * (_config.EchoDashSpeed * dt), dt);
                    HitArc(targets, _config.EchoReach, 150f, LanternKeeperBlow.EchoSlash);
                    if (!_afterimageSpawned && PhaseTime >= _config.EchoContact * 0.5f)
                    {
                        _afterimageSpawned = true;
                        _afterimages.Add(new LanternAfterimage
                        {
                            Position = Position,
                            Forward = Forward,
                            TimeLeft = _config.AfterimageDelay,
                            Duration = _config.AfterimageDelay,
                        });
                        _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.AfterimageSpawned, Position));
                    }

                    if (PhaseTime >= _config.EchoContact)
                    {
                        Enter(LanternKeeperPhase.EchoRecover);
                    }

                    break;

                case LanternKeeperPhase.EchoRecover:
                    if (PhaseTime >= _config.EchoRecover)
                    {
                        FinishAttack();
                    }

                    break;

                case LanternKeeperPhase.Staggered:
                    if (PhaseTime >= _config.ParryOpenTime)
                    {
                        _cooldown = 0.4f;
                        Enter(LanternKeeperPhase.Stalk);
                    }

                    break;
            }

            if (Stage == 1 && IsFighting && Phase != LanternKeeperPhase.Entrance && HealthFraction < _config.Phase2Threshold)
            {
                EnterPhaseTwo();
            }

            return _hits;
        }

        void EnterPhaseTwo()
        {
            Stage = 2;
            _phaseBurstFired = false;
            _attackStep = 0;
            _lastAttack = -1;
            Enter(LanternKeeperPhase.PhaseShift);
            _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.PhaseTwoEntered, Position));
        }

        void TickStalk(float dt, BossTarget? nearest)
        {
            if (!nearest.HasValue)
            {
                return;
            }

            Vector2 targetPos = Flat(nearest.Value.Position);
            Vector2 to = targetPos - Position;
            float dist = to.magnitude;
            Face(targetPos, dt);

            float moveSpeed = Stage == 1 ? _config.Phase1MoveSpeed : _config.Phase2MoveSpeed;
            if (dist > _config.PreferredRange)
            {
                Move(to.normalized * (moveSpeed * dt), dt);
            }
            else if (dist < _config.PreferredRange * 0.55f)
            {
                Move(-to.normalized * (moveSpeed * 0.45f * dt), dt);
            }

            _cooldown -= dt;
            if (_cooldown > 0f)
            {
                return;
            }

            ChooseNextAttack(dist);
        }

        void ChooseNextAttack(float dist)
        {
            if (Stage == 1)
            {
                // Phase 1: measured cycle across Sweep (0), Thrust (1), Radiant Slam (2).
                int choice;
                if (dist > _config.SweepReach + 1.4f && _lastAttack != 1)
                {
                    choice = 1;
                }
                else
                {
                    choice = _attackStep % 3;
                    if (choice == _lastAttack)
                    {
                        choice = (choice + 1) % 3;
                    }
                }

                _attackStep++;
                _lastAttack = choice;
                Enter(choice == 0 ? LanternKeeperPhase.SweepWindup
                    : choice == 1 ? LanternKeeperPhase.ThrustWindup
                    : LanternKeeperPhase.SlamWindup);
            }
            else
            {
                // Phase 2: Twin Lantern Wave (0), Abyssal Echo Rush (1), Empowered Slam (2), Sweep (3).
                int choice;
                if (dist > 6.5f && _lastAttack != 0)
                {
                    choice = 0;
                }
                else
                {
                    choice = _attackStep % 4;
                    if (choice == _lastAttack)
                    {
                        choice = (choice + 1) % 4;
                    }
                }

                _attackStep++;
                _lastAttack = choice;
                Enter(choice == 0 ? LanternKeeperPhase.WaveWindup
                    : choice == 1 ? LanternKeeperPhase.EchoWindup
                    : choice == 2 ? LanternKeeperPhase.SlamWindup
                    : LanternKeeperPhase.SweepWindup);
            }
        }

        void FinishAttack()
        {
            _cooldown = Stage == 1 ? _config.Phase1AttackCooldown : _config.Phase2AttackCooldown;
            Enter(LanternKeeperPhase.Stalk);
        }

        void SpawnTwinWaves()
        {
            Vector2 fwd = Forward;
            Vector2 left = Rotate(fwd, -18f);
            Vector2 right = Rotate(fwd, 18f);
            _waves.Add(new LanternWave { Origin = Position, Position = Position + left * 1.1f, Direction = left, MaxDistance = _config.WaveRange });
            _waves.Add(new LanternWave { Origin = Position, Position = Position + right * 1.1f, Direction = right, MaxDistance = _config.WaveRange });
            _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.WaveReleased, Position));
        }

        void TickWaves(float dt, IReadOnlyList<BossTarget> targets)
        {
            for (int i = _waves.Count - 1; i >= 0; i--)
            {
                LanternWave wave = _waves[i];
                float step = _config.WaveSpeed * dt;
                wave.Position += wave.Direction * step;
                wave.Traveled += step;

                for (int t = 0; t < targets.Count; t++)
                {
                    BossTarget target = targets[t];
                    if (!target.Alive || wave.HitIds.Contains(target.Id))
                    {
                        continue;
                    }

                    if ((Flat(target.Position) - wave.Position).magnitude <= _config.WaveHalfWidth + 0.5f)
                    {
                        wave.HitIds.Add(target.Id);
                        _hits.Add(new LanternKeeperHit(target.Id, LanternKeeperBlow.TwinWave, wave.Direction));
                    }
                }

                if (wave.Traveled >= wave.MaxDistance || (wave.Position - _middle).magnitude > _radius + 2f)
                {
                    _waves.RemoveAt(i);
                }
            }
        }

        void TickAfterimages(float dt, IReadOnlyList<BossTarget> targets)
        {
            for (int i = _afterimages.Count - 1; i >= 0; i--)
            {
                LanternAfterimage echo = _afterimages[i];
                echo.TimeLeft -= dt;
                if (echo.TimeLeft > 0f)
                {
                    continue;
                }

                _events.Add(new LanternKeeperEvent(LanternKeeperEventKind.AfterimageStruck, echo.Position));
                for (int t = 0; t < targets.Count; t++)
                {
                    BossTarget target = targets[t];
                    if (!target.Alive)
                    {
                        continue;
                    }

                    Vector2 off = Flat(target.Position) - echo.Position;
                    if (off.magnitude <= _config.AfterimageRadius)
                    {
                        Vector2 push = off.sqrMagnitude > 0.001f ? off.normalized : echo.Forward;
                        _hits.Add(new LanternKeeperHit(target.Id, LanternKeeperBlow.EchoAfterimage, push));
                    }
                }

                _afterimages.RemoveAt(i);
            }
        }

        void HitArc(IReadOnlyList<BossTarget> targets, float reach, float arcDeg, LanternKeeperBlow blow)
        {
            Vector2 fwd = Forward;
            float halfArc = arcDeg * 0.5f;
            for (int i = 0; i < targets.Count; i++)
            {
                BossTarget target = targets[i];
                if (!target.Alive || _hitThisAttack.Contains(target.Id))
                {
                    continue;
                }

                Vector2 off = Flat(target.Position) - Position;
                float dist = off.magnitude;
                if (dist > reach)
                {
                    continue;
                }

                float angle = dist > 0.01f ? Vector2.Angle(fwd, off) : 0f;
                if (angle <= halfArc)
                {
                    _hitThisAttack.Add(target.Id);
                    Vector2 push = dist > 0.01f ? off / dist : fwd;
                    _hits.Add(new LanternKeeperHit(target.Id, blow, push));
                }
            }
        }

        void HitBox(IReadOnlyList<BossTarget> targets, float reach, float halfWidth, LanternKeeperBlow blow)
        {
            Vector2 fwd = Forward;
            Vector2 right = new Vector2(fwd.y, -fwd.x);
            for (int i = 0; i < targets.Count; i++)
            {
                BossTarget target = targets[i];
                if (!target.Alive || _hitThisAttack.Contains(target.Id))
                {
                    continue;
                }

                Vector2 off = Flat(target.Position) - Position;
                float along = Vector2.Dot(off, fwd);
                float across = Mathf.Abs(Vector2.Dot(off, right));
                if (along >= -0.3f && along <= reach && across <= halfWidth)
                {
                    _hitThisAttack.Add(target.Id);
                    _hits.Add(new LanternKeeperHit(target.Id, blow, fwd));
                }
            }
        }

        void HitCircle(IReadOnlyList<BossTarget> targets, Vector2 center, float radius, LanternKeeperBlow blow)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                BossTarget target = targets[i];
                if (!target.Alive || _hitThisAttack.Contains(target.Id))
                {
                    continue;
                }

                Vector2 off = Flat(target.Position) - center;
                if (off.magnitude <= radius)
                {
                    _hitThisAttack.Add(target.Id);
                    Vector2 push = off.sqrMagnitude > 0.001f ? off.normalized : Forward;
                    _hits.Add(new LanternKeeperHit(target.Id, blow, push));
                }
            }
        }

        void Move(Vector2 delta, float dt)
        {
            Vector2 next = Position + delta;
            Vector2 fromMid = next - _middle;
            float maxR = Mathf.Max(1f, _radius - _config.BodyRadius);
            if (fromMid.magnitude > maxR)
            {
                next = _middle + fromMid.normalized * maxR;
            }

            Speed = dt > 0f ? delta.magnitude / dt : 0f;
            Position = next;
        }

        void Face(Vector2 target, float dt)
        {
            Vector2 off = target - Position;
            if (off.sqrMagnitude < 0.0004f)
            {
                return;
            }

            float wanted = Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg;
            Heading = Mathf.MoveTowardsAngle(Heading, wanted, _config.TurnSpeed * dt);
        }

        void Enter(LanternKeeperPhase next)
        {
            Phase = next;
            PhaseTime = 0f;
            _hitThisAttack.Clear();
        }

        BossTarget? FindNearest(IReadOnlyList<BossTarget> targets)
        {
            BossTarget? best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].Alive)
                {
                    continue;
                }

                float d = (Flat(targets[i].Position) - Position).sqrMagnitude;
                if (best == null || d < bestDist)
                {
                    best = targets[i];
                    bestDist = d;
                }
            }

            return best;
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
