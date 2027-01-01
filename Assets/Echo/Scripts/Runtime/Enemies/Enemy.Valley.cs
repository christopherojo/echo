using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Enemies
{
    /// <summary>
    /// The Lost Valley's own: the Gleaner that mows there and back and whose basket spills, the Snarebloom that holds somebody by the
    /// leg, and the Pipback that is an egg, a ball and a flying point. The last two live by rules of their own
    /// (<see cref="SnarebloomBrain"/>, <see cref="PipbackBrain"/>); this shows them and lets them touch the players.
    /// </summary>
    public sealed partial class Enemy : IHolder
    {
        static readonly Color PearLight = new Color(1f, 0.86f, 0.42f), PearDark = new Color(0.75f, 0.52f, 0.18f);
        static readonly Color StoneLight = new Color(0.95f, 0.93f, 0.9f), StoneDark = new Color(0.68f, 0.64f, 0.66f);

        /// <summary>Whoever its hook pulls in ends up this far from it (m).</summary>
        const float AtArmsLength = 1.25f;

        /// <summary>Feet higher than this over a Snarebloom don't wake it (m).</summary>
        const float Over = 0.7f;

        /// <summary>It draws its prisoner into its middle this quickly (per second), and its light swells this long before it flares (s).</summary>
        const float DrawsIn = 14f, Swells = 0.4f;

        /// <summary>So high above the ground the Snarebloom's petals meet (m): there the sign to parry is seen.</summary>
        const float PetalsMeet = 0.6f;

        /// <summary>Two flowers this near each other don't stir at the same time (m), and one looks for a new place only while somebody is this near.</summary>
        const float OneAtATime = 5f, Abroad = 16f;

        /// <summary>Two of them never lie nearer to each other than this (m).</summary>
        const float Between = 2.4f;

        /// <summary>It looks at so many places before it chooses, and goes only where the ground is as even as this, a step at a time (m).</summary>
        const int Tries = 16;
        const float Uneven = 0.1f, Climbs = 0.32f, Steep = 0.55f, APace = 0.6f, ItsRim = 0.75f;

        static readonly int TangledId = Shader.PropertyToID("_Tangled"), AlbedoId = Shader.PropertyToID("_Albedo"), RimId = Shader.PropertyToID("_RimStrength");
        static readonly int OutlineId = Shader.PropertyToID("_OutlineWidth"), StrengthId = Shader.PropertyToID("_Strength");

        /// <summary>A rolling Pipback reaches this much further than its body (m), and turns over at this speed (degrees per second).</summary>
        const float RollReach = 0.22f, TurnsOver = 900f;

        /// <summary>How quickly it rocks before it rolls (radians per second).</summary>
        const float RocksAt = 15f;

        [Header("Lost Valley")]
        [Tooltip("Where it can be hurt: the Gleaner's basket, the Snarebloom's light, the Pipback's works.")]
        [SerializeField] Transform _weakSpot;

        [Tooltip("Snarebloom only: the stone people walk over while it lies closed, and where a sword finds it (a trigger).")]
        [SerializeField] Collider _slab;
        [SerializeField] Collider _reach;

        [Tooltip("Pipback only: the bone that turns with the whole egg, and the end of its spike.")]
        [SerializeField] Transform _egg;
        [SerializeField] Transform _spike;

        [Tooltip("Pipback only: how high the egg's middle is (m), and how much higher it lies on its back.")]
        [SerializeField] float _eggHeight = 0.32f;
        [SerializeField] float _onItsBackLift = 0f;

        readonly HashSet<Enemy> _rolledInto = new HashSet<Enemy>();
        SnarebloomBrain _snare;
        PipbackBrain _pip;
        StarFlash _flare;
        StrikeGlow _strike;
        DustCloud _grit;
        float _flinchUntil = float.NegativeInfinity;

        MeleeState _lastGleaner;
        bool _cutsBack;
        bool _mowsOn;
        bool _spilled;
        int _spills;
        PlayerController _hooked;

        PlayerController _prisoner;
        bool _settled;
        bool _flared;
        float _tug;

        readonly Dictionary<PlayerController, float> _onTheGround = new Dictionary<PlayerController, float>();
        readonly RaycastHit[] _inItsWay = new RaycastHit[8];
        SnareState _lastSnare;
        SnareMound _mound;
        Vector3 _planted, _from, _goal;
        float _deep, _stony = 1f, _grinds;
        PlayerController _freed;
        float _freedAt = float.NegativeInfinity;

        int _rolledBy = -1;
        float _rolled;
        float _wobble;
        float _lift;

        /// <summary>The rules it lives by, if it is one of those two.</summary>
        public SnarebloomBrain Snare => _snare;
        public PipbackBrain Pip => _pip;

        /// <summary>A Gleaner's cut goes from its left hand to its right.</summary>
        public bool CutsBack => _cutsBack;

        /// <summary>Whom a Snarebloom has by the leg, or null.</summary>
        public PlayerController Prisoner => _prisoner;

        /// <summary>A Gleaner struck in the basket: it scrabbles for its pears.</summary>
        public bool IsSpilled => _spilled && !IsDead && _melee.State == MeleeState.Stagger;

        /// <summary>It is a Gleaner, with a hook and a basket.</summary>
        bool IsGleaner => _melee != null && _config is MeleeEnemyConfig { SpillTime: > 0f };
        bool IsRolling => _pip != null && !IsDead && _pip.State == PipState.Rolling;
        bool IsBowling => _pip != null && !IsDead && _pip.State == PipState.Bowl;
        bool Flinching => Time.time < _flinchUntil;
        bool ValleyIsRoused => _pip != null ? _pip.State != PipState.Idle : _snare != null && _snare.State != SnareState.Closed;

        void CreateValley()
        {
            if (_pip != null)
            {
                // Two of them don't do the same at the same time.
                _pip.Next = (PipAttack)Random.Range(0, 3);
            }

            if (_snare == null && _pip == null)
            {
                return;
            }

            if (_glintMaterial != null)
            {
                _flare = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            }

            if (_debrisMaterial != null)
            {
                _grit = new DustCloud(transform, _debrisMaterial, StoneLight, StoneDark, 120);
            }

            if (_snare != null)
            {
                // It never moves, and nobody bumps into it.
                _characterController.enabled = false;
                _slab.enabled = _reach.enabled = false;
                Motion = new EnemyMotion(ValleyMotions.Closed); // it has no idle clip
                var config = (SnarebloomConfig)_config;
                _deep = config.SunkShut;
                _snare.Patience = config.Patience * Random.Range(0.6f, 1.4f);
                _mound = new SnareMound(transform, _debrisMaterial);
                _strike = new StrikeGlow(transform, Array.Empty<Renderer>(), _debrisMaterial);
            }
        }

        void TickValley(float dt)
        {
            if (_snare != null)
            {
                TickSnare(dt);
            }
            else
            {
                TickPip(dt);
            }

            UpdateMotion();
            UpdateColor();
        }

        /// <summary>Whether a blow gets through to it at all, and how much it counts there.</summary>
        bool ValleyLetsThrough(in HitInfo hit, out float share)
        {
            share = 1f;
            if (_pip != null)
            {
                return PipLetsThrough(hit);
            }

            if (_snare != null && !_snare.CanBeHurt)
            {
                // Whoever comes down on it from above bursts it open, even below the ground.
                if (hit.Kind == AttackKind.AerialHeavy && _snare.Burst())
                {
                    StarFlash.Spawn(_glintMaterial, LightAt, 1.1f, 0.25f, StarHue.Gold);
                    ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.2f, Vector3.up, StoneLight, StoneDark, 14, 5f, 0.13f);
                    return true;
                }

                if (!_snare.IsBuried)
                {
                    Ring(hit);
                }

                return false;
            }

            if (_melee != null)
            {
                var config = (MeleeEnemyConfig)_config;
                share = IsSpilled ? config.SpillDamage : IsFromBehind(hit) ? config.BackDamage : 1f;
            }

            return true;
        }

        /// <summary>After a blow that hurt it and didn't kill it.</summary>
        void ValleyWasStruck(in HitInfo hit)
        {
            if (_snare != null || _pip != null)
            {
                _flinchUntil = Time.time + ValleyMotions.FlinchTime;
            }

            if (_snare != null && _snare.Cut(hit.IsHeavy))
            {
                _strike.Burst(LightAt, null);
                LetGoOfPrisoner();
            }

            if (_melee != null && ((MeleeEnemyConfig)_config).SpillTime > 0f && hit.IsHeavy && !IsSpilled && IsFromBehind(hit))
            {
                Spill();
            }
        }

        void EndValley()
        {
            LetGoOfPrisoner();
            if (IsGleaner || _snare != null || _pip != null)
            {
                // Hit stop isn't counted down any more once it is dead, and would hold it in the first frame of its fall.
                _hitStopTimer = 0f;
            }

            _snare?.Kill();
            _pip?.Kill();
            _flare?.Hide();
            _strike?.Tick(1f, false, LightAt, 0f, false); // Out at once: nobody shows it any more.
            _mound?.Dispose();
            if (_slab != null)
            {
                _slab.enabled = _reach.enabled = false;
            }
        }

        /// <summary>A blow on stone or porcelain: it rings and does nothing.</summary>
        void Ring(in HitInfo hit)
        {
            _hitStopTimer = hit.HitStop;
            Vector3 at = transform.position + Vector3.up * 0.4f - hit.Direction * 0.4f;
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction, SparkColor, Color.white, hit.IsHeavy ? 9 : 5, 4.5f, 0.09f);
        }

        bool ValleyMotion(out EnemyMotion motion)
        {
            motion = default;
            if (_snare != null)
            {
                GroundSpeed = 0f;
                motion = ValleyMotions.Snare(_snare, (SnarebloomConfig)_config, Flinching, _reactionTake);
                return true;
            }

            if (_pip != null)
            {
                GroundSpeed = _pip.Velocity.magnitude;
                _footwork.Tick(Ahead, _pip.Velocity);
                motion = ValleyMotions.Pip(_pip, (PipbackConfig)_config, Flinching, GroundSpeed, _reactionTake, _footwork.Way);
                return true;
            }

            if (!IsGleaner)
            {
                return false;
            }

            GroundSpeed = _melee.Velocity.magnitude;
            motion = ValleyMotions.Gleaner(_melee, (MeleeEnemyConfig)_config, CutsBack, IsSpilled, _reaction, GroundSpeed, IsSpilled ? _spills : _reactionTake, _footwork.Way);
            return true;
        }

        /// <summary>A Pipback on its spring, or rocking, reddens like everybody who is about to strike.</summary>
        bool ValleyTint(out Color tint)
        {
            tint = default;
            if (_pip == null || _pip.State != PipState.Ready && _pip.State != PipState.Rock)
            {
                return false;
            }

            float progress = Mathf.Clamp01(_pip.Time / Mathf.Max(0.05f, _pip.State == PipState.Rock ? ((PipbackConfig)_config).RockTime : _pip.ReadyFor));
            tint = Tint(ToonSwingTint, 0.25f * progress * (0.5f + 0.5f * Mathf.Sin(progress * progress * 40f)));
            return true;
        }

        /// <summary>After the animation has posed it: the light that flares, the turning egg.</summary>
        void ShowValley()
        {
            if (IsDead || !HasArrived)
            {
                return;
            }

            if (_snare != null)
            {
                ShowSnare();
            }
            else if (_pip != null)
            {
                ShowPip();
            }
        }

        // ---- the Gleaner -------------------------------------------------------------------------------------------------

        /// <summary>
        /// Picks the end its next cut comes from as it begins, and gives it its sound. Now and then it mows back the other way at once,
        /// and whoever its hook has pulled in is cut from the right.
        /// </summary>
        void StirGleaner()
        {
            if (!IsGleaner)
            {
                return;
            }

            SweepTheSmasherAway();
            var config = (MeleeEnemyConfig)_config;
            MeleeState was = _lastGleaner;
            _lastGleaner = _melee.State;
            _spilled &= _melee.State == MeleeState.Stagger;
            if (was == _melee.State)
            {
                return;
            }

            if (_melee.State == MeleeState.Strike)
            {
                _mowsOn = _melee.Attack == MeleeAttackKind.Cut && !_melee.IsFollowingUp && Random.value < config.OtherEndChance;
                if (_mowsOn)
                {
                    _melee.Hooked();
                }
            }
            else if (_melee.State == MeleeState.Windup)
            {
                _cutsBack = _melee.IsFollowingUp ? _mowsOn && !_cutsBack : Random.value < 0.5f;
                SoundPlayer.PlayCue(lib => lib.SpearBrace, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: transform.position);
            }
        }

        /// <summary>
        /// Whoever smashes down on its raised hook from the front is swept away by it (D48: the jumping heavy alone gets nobody
        /// anywhere). Their own swing is still being dealt out just now, so it has them a moment later.
        /// </summary>
        void HookTheSmasher(in HitInfo hit)
        {
            // Somebody's planted echo may come down on it while they are elsewhere.
            if (!IsGleaner || hit.IsEcho || ((MeleeEnemyConfig)_config).CatchDamage <= 0f)
            {
                return;
            }

            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player != null && player.PlayerIndex == hit.AttackerIndex)
                {
                    _hooked = player;
                }
            }
        }

        void SweepTheSmasherAway()
        {
            PlayerController player = _hooked;
            _hooked = null;
            if (player == null || player.IsDead)
            {
                return;
            }

            var config = (MeleeEnemyConfig)_config;
            player.ReceiveHit(new IncomingHit(config.CatchDamage, transform.forward, config.PlayerKnockbackSpeed, parryable: false));
            SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
        }

        /// <summary>Whether its blade is where that place is. It goes round low, from one hand to the other; its pull is there at once.</summary>
        bool BladePasses(in MeleeAttack attack, Vector3 place)
        {
            if (_melee.Attack != MeleeAttackKind.Cut)
            {
                return true;
            }

            Vector3 at = transform.InverseTransformPoint(place);
            at.y = 0f;
            float progress = _melee.State == MeleeState.Strike ? _melee.StrikeProgress : 1f;
            return at.magnitude <= attack.HitboxCenter.z + attack.HitboxSize.z * 0.5f + Body
                && LowSweep.Passes(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, progress, Time.deltaTime / Mathf.Max(0.02f, attack.StrikeTime), CutsBack);
        }

        void StrikeWithHook(PlayerController player, in MeleeAttack attack)
        {
            bool pulls = _melee.Attack == MeleeAttackKind.Lunge;
            float before = player.Life.Health.Current;
            Vector3 aside = transform.right * (CutsBack ? 1f : -1f);
            Vector3 way = pulls ? -transform.forward : (aside + transform.forward * 0.6f).normalized;
            float speed = pulls ? player.SpeedToSend(Vector3.Distance(player.transform.position, transform.position) - AtArmsLength) : attack.PlayerKnockbackSpeed;
            player.ReceiveHit(new IncomingHit(attack.Damage, way, speed, parryable: true, parried: OnParried, drags: pulls, from: transform.position));
            if (pulls && player.Life.Health.Current < before)
            {
                SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
                _melee.Hooked();
            }
        }

        bool IsFromBehind(in HitInfo hit) =>
            Vector2.Angle(_melee.Facing, new Vector2(hit.Direction.x, hit.Direction.z)) <= ((MeleeEnemyConfig)_config).BackAngle;

        /// <summary>The basket tips over: out go the pears, and it after them.</summary>
        void Spill()
        {
            _spilled = true;
            _spills++;
            _melee.Stagger(((MeleeEnemyConfig)_config).SpillTime);
            Vector3 at = LightAt;
            SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up + transform.forward * 0.4f, PearLight, PearDark, 16, 5f, 0.13f);
            CameraShake.Add(0.2f);
        }

        // ---- the Snarebloom ----------------------------------------------------------------------------------------------

        Vector3 LightAt => _weakSpot != null ? _weakSpot.position : transform.position + Vector3.up * 0.3f;

        void TickSnare(float dt)
        {
            var config = (SnarebloomConfig)_config;
            Settle();
            if (!ReferenceEquals(_prisoner, null) && (_prisoner == null || !ReferenceEquals(_prisoner.Holder, this)))
            {
                // Fallen, thrown clear or carried off.
                _prisoner = null;
                _snare.LetGo();
            }

            int standing = 0;
            bool near = false, inTheWay = false, abroad = false;
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                standing++;
                float landed = player.IsGrounded ? (_onTheGround.TryGetValue(player, out float before) ? before : 0f) + dt : 0f;
                _onTheGround[player] = landed;
                Vector3 off = player.transform.position - transform.position;
                bool level = Mathf.Abs(off.y) < Over + 0.3f;
                near |= level && !JustFreed(player) && _snare.Feels(new Vector2(off.x, off.z), new Vector2(player.Velocity.x, player.Velocity.z), landed);
                inTheWay |= IsOver(player, config.WakeRadius + player.BodyRadius, Over);
                abroad |= off.sqrMagnitude < Abroad * Abroad;
            }

            _snare.Together = standing > 1;
            _snare.Tick(dt, near && !AnotherStirs(), !AnotherHasSomebody(), abroad, !inTheWay);
            if (_snare.DigsThisTick)
            {
                _slab.enabled = false;
                _from = _goal = transform.position;
                if (FindPlace(config, out Vector3 place))
                {
                    _goal = place;
                    _snare.GoUnder(Vector3.Distance(_from, _goal) / config.UnderSpeed);
                }
            }

            if (_snare.State == SnareState.Under)
            {
                Burrow(dt);
            }

            if (_snare.SnapsThisTick)
            {
                Bite(config);
            }

            Keep(config, dt);
            // Closed, it is a stone to walk over; it doesn't come up through anybody.
            bool closed = _snare.State == SnareState.Closed || _snare.State == SnareState.Tremble;
            _slab.enabled = closed && (_slab.enabled || !inTheWay);
            _reach.enabled = true;
            if (_lastSnare != _snare.State)
            {
                _lastSnare = _snare.State;
                SnareChanged();
            }

            // Shut it looks like the paving and has lost its colours to the haze as that has; it takes them back as it lifts.
            bool stone = _snare.State == SnareState.Closed || _snare.IsBuried;
            _stony = Mathf.MoveTowards(_stony, stone ? 1f : 0f, dt * (stone ? 2.5f : 7f));
            _block.SetFloat(TangledId, _stony);
            _block.SetColor(AlbedoId, Color.Lerp(Color.white, config.StoneHue, _stony));
            _block.SetFloat(RimId, 0.08f * (1f - _stony));
            _block.SetFloat(OutlineId, 0.005f * (1f - _stony));

            // Its one sign for whoever looks: the light in its cracks comes and goes, and now and then a little dust falls into them.
            _block.SetFloat(StrengthId, Mathf.Lerp(1.7f, 0.55f + 0.4f * Mathf.Sin(Time.time * 1.9f + _planted.x), _stony));
            float dusty = _snare.State == SnareState.Tremble ? 40f : _snare.State == SnareState.Closed ? 0.9f : _snare.State == SnareState.Dig || _snare.State == SnareState.Rise ? 46f : 0f;
            if (Random.value < dt * dusty)
            {
                Vector3 rim = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                bool still = _snare.State == SnareState.Closed;
                _grit?.Throw(transform.position + rim * 0.6f + Vector3.up * 0.1f, transform.position + rim * (still ? 0.7f : 0.95f) + Vector3.up * (still ? 0.25f : 0.45f), still ? 0.1f : 0.22f, still ? 0.6f : 0.4f);
            }
        }

        /// <summary>One of them close by is about to snap: they don't take somebody between them.</summary>
        bool AnotherStirs()
        {
            foreach (Enemy other in Everyone)
            {
                if (other != this && _snare.State == SnareState.Closed && other._snare is { State: SnareState.Tremble or SnareState.Snap }
                    && (other.transform.position - transform.position).sqrMagnitude < OneAtATime * OneAtATime)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whoever has just got out of one isn't taken by the next.</summary>
        bool JustFreed(PlayerController player)
        {
            float grace = ((SnarebloomConfig)_config).FreedGrace;
            foreach (Enemy other in Everyone)
            {
                if (other._snare != null && ReferenceEquals(other._freed, player) && Time.time - other._freedAt < grace)
                {
                    return true;
                }
            }

            return false;
        }

        // ---- below the ground ----

        /// <summary>A better place to lie in wait: ahead of somebody, on even ground it can reach, and fair to everybody.</summary>
        bool FindPlace(SnarebloomConfig config, out Vector3 best)
        {
            best = transform.position;
            float most = 0f;
            for (int i = 0; i < Tries; i++)
            {
                Vector3 way = Quaternion.Euler(0f, (i + Random.value) * 360f / Tries, 0f) * Vector3.forward * Random.Range(config.RoamLeast, config.RoamMost);
                Vector3 there = transform.position + way, fromHome = there - _planted;
                fromHome.y = 0f;
                float worth = fromHome.magnitude > config.RoamHome || !IsClearOfOthers(there) ? -1f : float.MaxValue;
                foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
                {
                    if (worth > 0f && player != null && !player.IsDead)
                    {
                        Vector3 off = player.transform.position - there;
                        float hers = SnarebloomBrain.Worth(config, new Vector2(off.x, off.z), new Vector2(player.Velocity.x, player.Velocity.z));
                        worth = hers < 0f ? -1f : worth == float.MaxValue ? hers : Mathf.Max(worth, hers);
                    }
                }

                if (worth > most && worth < float.MaxValue && CanDigTo(there, out Vector3 ground))
                {
                    most = worth;
                    best = ground;
                }
            }

            return most > 0f;
        }

        bool IsClearOfOthers(Vector3 there)
        {
            foreach (Enemy other in Everyone)
            {
                if (other != this && other._snare != null && !other.IsDead
                    && ((other.transform.position - there).sqrMagnitude < Between * Between || other._snare.IsBuried && (other._goal - there).sqrMagnitude < Between * Between))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Step by step over the ground, with no wall, edge or stair in the way, to where it is even all round.</summary>
        bool CanDigTo(Vector3 there, out Vector3 ground)
        {
            ground = transform.position;
            Vector3 way = there - ground;
            way.y = 0f;
            int steps = Mathf.CeilToInt(way.magnitude / APace);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 next = transform.position + way * ((float)i / steps);
                next.y = ground.y;
                if (!GroundAt(next, out Vector3 at) || Mathf.Abs(at.y - ground.y) > Climbs)
                {
                    return false;
                }

                ground = at;
            }

            if (!Slope(ground, out _))
            {
                return false;
            }

            Vector3 low = transform.position + Vector3.up * 0.8f, across = ground + Vector3.up * 0.8f - low;
            int count = Physics.SphereCastNonAlloc(low, 0.35f, across.normalized, _inItsWay, across.magnitude + 0.4f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsSomebody(_inItsWay[i].collider))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Which way the ground faces there, all round it. False if it is no even slope: a step, an edge, a stone.</summary>
        static bool Slope(Vector3 at, out Vector3 up)
        {
            up = Vector3.up;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * ItsRim, across = Vector3.Cross(Vector3.up, way);
                if (!GroundAt(at + way, out Vector3 one) || !GroundAt(at - way, out Vector3 two) || Mathf.Abs((one.y + two.y) * 0.5f - at.y) > Uneven || Mathf.Abs(one.y - two.y) > Steep)
                {
                    return false;
                }

                // Each pair says how it tilts along its own line.
                sum += Vector3.Cross(one - two, across).normalized;
            }

            up = sum.sqrMagnitude > 0.01f ? sum.normalized : Vector3.up;
            return true;
        }

        static bool IsSomebody(Collider one) => one.GetComponentInParent<PlayerController>() != null || one.GetComponentInParent<Enemy>() != null;

        static bool GroundAt(Vector3 at, out Vector3 ground)
        {
            bool any = Physics.Raycast(at + Vector3.up * 0.7f, Vector3.down, out RaycastHit hit, 1.4f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            ground = hit.point;
            return any && hit.normal.y > 0.9f && hit.rigidbody == null && !IsSomebody(hit.collider);
        }

        /// <summary>On its way: the earth heaves over it, and that is to be seen and heard.</summary>
        void Burrow(float dt)
        {
            Vector3 at = Vector3.Lerp(_from, _goal, _snare.Way);
            at.y = transform.position.y;
            transform.position = GroundAt(at, out Vector3 ground) ? ground : Vector3.Lerp(_from, _goal, _snare.Way);
            LieEven(_snare.Way);
            if (_from == _goal)
            {
                return;
            }

            Vector3 way = (_goal - _from).normalized;
            _mound.Heave(transform.position, way, Vector3.Distance(_from, transform.position));
            if (_snare.Way < 1f && Random.value < dt * 50f)
            {
                Vector3 aside = Vector3.Cross(Vector3.up, way) * (Random.value < 0.5f ? 1f : -1f);
                _grit?.Throw(transform.position + aside * 0.25f, transform.position + aside * Random.Range(0.5f, 0.8f) - way * 0.4f + Vector3.up * 0.3f, 0.26f, 0.5f);
            }

            _grinds -= dt;
            if (_grinds <= 0f)
            {
                _grinds = 0.24f;
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.4f, pitchJitter: 0.12f, cooldown: 0.05f, worldPos: transform.position);
            }
        }

        /// <summary>It lies on whatever ground is under it.</summary>
        void Settle()
        {
            _characterController.enabled = false;
            if (!_settled && Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit ground, 1.5f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                transform.position = ground.point;
            }

            if (!_settled)
            {
                _planted = _from = _goal = transform.position;
                LieEven(1f);
            }

            _settled = true;
        }

        /// <summary>It lies as the ground does.</summary>
        void LieEven(float share)
        {
            if (Slope(transform.position, out Vector3 up))
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.FromToRotation(transform.up, up) * transform.rotation, share);
            }
        }

        bool IsOver(PlayerController player, float radius, float height)
        {
            Vector3 off = player.transform.position - transform.position;
            bool level = off.y < height && off.y > -height;
            off.y = 0f;
            return level && off.magnitude <= radius;
        }

        /// <summary>One of them has somebody: then the others leave the rest of the party alone.</summary>
        bool AnotherHasSomebody()
        {
            foreach (Enemy other in Everyone)
            {
                if (other != this && other._snare is { IsHolding: true })
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The petals meet. Whoever stands nearest the middle is caught, unless they parry it or are rolling out of it just then.</summary>
        void Bite(SnarebloomConfig config)
        {
            PlayerController caught = null;
            float nearest = float.MaxValue;
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player == null || player.IsDead || player.IsRolling || player.Life.IsProtected || player.Holder != null || JustFreed(player) || !IsOver(player, config.GrabRadius, config.GrabHeight))
                {
                    continue;
                }

                float distance = (player.transform.position - transform.position).sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    caught = player;
                }
            }

            if (caught == null || AnotherHasSomebody())
            {
                return;
            }

            bool parried = false;
            caught.ReceiveHit(new IncomingHit(config.SnapDamage, Vector3.zero, 0f, parryable: true, parried: () => parried = true));
            if (parried || caught.IsDead)
            {
                return;
            }

            _prisoner = caught;
            _tug = 1f;
            _flared = false;
            _snare.Catch();
            caught.Seize(this);
        }

        /// <summary>Holds its prisoner in its middle and takes what it takes, until it has let go.</summary>
        void Keep(SnarebloomConfig config, float dt)
        {
            if (_prisoner == null)
            {
                return;
            }

            if (!_snare.IsHolding)
            {
                LetGoOfPrisoner();
                return;
            }

            Vector3 off = transform.position - _prisoner.transform.position;
            off.y = 0f;
            _prisoner.Shove(off * (1f - Mathf.Exp(-DrawsIn * dt)));
            for (int i = 0; i < _snare.BitesThisTick && !_prisoner.IsDead; i++)
            {
                _prisoner.Drain(config.DrainPerSecond * config.DrainInterval);
            }
        }

        /// <summary>Whatever became of it, nobody stays in it.</summary>
        void LetGoOfPrisoner()
        {
            if (_prisoner != null)
            {
                _prisoner.Free(this);
                _freed = _prisoner;
                _freedAt = Time.time;
            }

            _prisoner = null;
            _snare?.LetGo();
        }

        void IHolder.Struggle(PlayerController player)
        {
            if (player != _prisoner || IsDead)
            {
                return;
            }

            _tug = 1f;
            if (_snare.Struggle())
            {
                _strike.Burst(LightAt, null);
                GreenCore.Spill(_debrisMaterial, LightAt, Vector3.up, 4, 4.5f, 0.11f);
                LetGoOfPrisoner();
                return;
            }

            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: transform.position);
        }

        void SnareChanged()
        {
            Vector3 at = transform.position;
            if (_snare.State != SnareState.Under)
            {
                _mound.Settle();
            }

            switch (_snare.State)
            {
                case SnareState.Tremble:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at, rank: SoundRank.Warning);
                    _grit?.Ring(at, 0.9f, 10, 0.24f);
                    break;
                case SnareState.Snap:
                    SoundPlayer.PlayCue(lib => lib.ClawSnap, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    _grit?.Ring(at, 1.2f, 16, 0.3f);
                    CameraShake.Add(0.12f);
                    break;
                case SnareState.Open:
                    SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    _grit?.Ring(at, 1.1f, 12, 0.25f);
                    break;
                case SnareState.Close:
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.45f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    break;
                case SnareState.Dig:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: at);
                    break;
                case SnareState.Rise:
                    _snare.Patience = ((SnarebloomConfig)_config).Patience * Random.Range(0.6f, 1.4f);
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.35f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: at);
                    break;
            }
        }

        /// <summary>
        /// The sign to parry as it is about to snap. While it holds somebody its light swells, and flares when pulling helps; a flare its
        /// prisoner has lost stays small. Yellow means strike: all the time while a partner can, and for its prisoner alone in the flare.
        /// </summary>
        void ShowSnare()
        {
            if (_healthBarFill != null)
            {
                // Closed it is a stone; and while it holds somebody they are to be seen, not a bar in front of them.
                _healthBarFill.parent.gameObject.SetActive(_snare.CanBeHurt && !_snare.IsHolding);
            }

            // How deep it lies: shut it is a stone among stones, it lifts as it trembles, and it sinks away when it digs.
            var config = (SnarebloomConfig)_config;
            float wanted = _snare.State switch
            {
                SnareState.Closed => config.SunkShut,
                SnareState.Tremble => config.SunkShut * 0.35f,
                SnareState.Close => config.SunkShut * Mathf.Clamp01(_snare.Time / config.CloseTime),
                SnareState.Dig => config.SunkUnder,
                SnareState.Under => config.SunkUnder,
                SnareState.Rise => config.SunkShut,
                _ => 0f,
            };
            float quick = _snare.State == SnareState.Dig ? config.SunkUnder / config.DigTime : _snare.State == SnareState.Rise ? config.SunkUnder / config.RiseTime : 2.5f;
            _deep = Mathf.MoveTowards(_deep, wanted, Time.deltaTime * quick);
            _visual.localPosition = _restVisualLocalPos + Vector3.down * _deep;
            _mound.Tick(Time.deltaTime);

            _tug = Mathf.MoveTowards(_tug, 0f, Time.deltaTime * 4f);
            _visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 55f) * 5f * _tug);
            bool lit = _snare.Flares && !_snare.FlareLost;
            if (lit && !_flared)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, pitchJitter: 0f, cooldown: 0.05f, worldPos: transform.position);
                _strike.Flare();
            }

            _flared = lit;
            if (_snare.IsHolding && _weakSpot != null)
            {
                float swell = lit ? 1.6f - 0.4f * _snare.FlareProgress : _snare.FlareLost ? -0.35f : 0.8f * Mathf.Clamp01(1f - _snare.ToFlare / Swells);
                _weakSpot.localScale *= 1f + swell;
            }

            Camera view = Camera.main;
            Vector3 toView = view != null ? (view.transform.position - LightAt).normalized * 0.5f : Vector3.up * 0.4f;
            bool strikes = _snare.IsHolding && (_snare.Together || lit || !_snare.FlareLost && _snare.ToFlare < Swells);
            _strike.Tick(Time.deltaTime, strikes, LightAt + toView, 0f, hurry: lit);
            if (_flare != null)
            {
                ParryCue.Show(_flare, transform.position + transform.up * PetalsMeet, _snare.ToSnap);
            }
        }

        // ---- the Pipback -------------------------------------------------------------------------------------------------

        void TickPip(float dt)
        {
            var config = (PipbackConfig)_config;
            EnemySenses senses = Sense();
            PipState was = _pip.State;
            _pip.Tick(dt, senses, IsSwungAt(config.CurlRadius));
            if (was != _pip.State)
            {
                PipChanged();
            }

            Vector2 velocity = _pip.Velocity;
            if (!IsRolling && IsAtADrop(velocity))
            {
                // It minds the edge itself, but it can be knocked over it.
                velocity = Vector2.zero;
                _pip.Halt();
                TurnPipBack();
            }

            _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, _config.KnockbackDeceleration * dt);
            velocity += _knockback;
            _verticalSpeed = _characterController.isGrounded ? -2f : _verticalSpeed - Gravity * dt;
            _characterController.Move(new Vector3(velocity.x, _verticalSpeed, velocity.y) * dt);
            transform.rotation = Quaternion.LookRotation(new Vector3(_pip.Facing.x, 0f, _pip.Facing.y), Vector3.up);
            if (IsRolling || IsBowling)
            {
                Vector3 right = transform.right;
                float along = Vector2.Dot(_pip.Roll, new Vector2(right.x, right.z));
                _rolled = Mathf.Repeat(_rolled - along * dt / Mathf.Max(0.05f, _eggHeight) * Mathf.Rad2Deg, 360f);
                if (IsBowling)
                {
                    RunDown(config);
                }
                else
                {
                    BowlOver(config);
                }

                if (_characterController.isGrounded && Random.value < dt * 40f)
                {
                    _grit?.Scuff(transform.position, 0.25f, 1, 0.22f);
                }
            }

            if (_pip.PointIsLive)
            {
                Sting(config);
            }

            UpdateTurn();
        }

        /// <summary>Somebody near is letting a blow go.</summary>
        bool IsSwungAt(float radius)
        {
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player != null && !player.IsDead && player.IsAttacking && !player.IsCharging && (player.transform.position - transform.position).sqrMagnitude <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        bool PipLetsThrough(in HitInfo hit)
        {
            PipBlow answer = _pip.Take(new Vector2(hit.Direction.x, hit.Direction.z), hit.IsHeavy, hit.Kind == AttackKind.AerialHeavy);
            if (IsRolling)
            {
                SetOff(hit.AttackerIndex, hit.Direction, hit.HitStop);
            }

            if (answer == PipBlow.Rings)
            {
                _wobble = 1f;
                Ring(hit);
            }

            return answer == PipBlow.Hurts;
        }

        /// <summary>Off it goes, in the name of whoever struck it.</summary>
        void SetOff(int by, Vector3 way, float stop)
        {
            _rolledBy = by;
            _rolledInto.Clear();
            _knockback = Vector2.zero;
            _hitStopTimer = stop;
            PassThroughPlayers(true);
            Vector3 at = transform.position + Vector3.up * _eggHeight;
            SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
            StarFlash.Spawn(_glintMaterial, at, 0.8f, 0.2f, StarHue.Gold);
            ShardBurst.Spawn(_debrisMaterial, at, -way + Vector3.up * 0.5f, StoneLight, SparkColor, 10, 5f, 0.1f);
            CameraShake.Add(0.25f);
        }

        /// <summary>It rolls between their legs.</summary>
        void PassThroughPlayers(bool pass)
        {
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player != null && player.TryGetComponent(out CharacterController body))
                {
                    Physics.IgnoreCollision(_characterController, body, pass);
                }
            }
        }

        /// <summary>It has rolled at somebody: whoever it reaches is struck, once. They can jump it, and a parry sends it back in their name.</summary>
        void RunDown(PipbackConfig config)
        {
            NewAttack(_pip.LeapId);
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player == null || player.IsDead || _hitThisAttack.Contains(player))
                {
                    continue;
                }

                Vector3 off = player.transform.position - transform.position;
                bool level = off.y < _eggHeight * 2f && off.y > -1.2f;
                off.y = 0f;
                if (!level || off.magnitude > _characterController.radius + player.BodyRadius + RollReach)
                {
                    continue;
                }

                _hitThisAttack.Add(player);
                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.HitLandedStop);
                Vector3 way = new Vector3(_pip.Roll.x, 0f, _pip.Roll.y).normalized;
                player.ReceiveHit(new IncomingHit(config.BowlDamage, way, config.BowlKnockbackSpeed, parryable: true, parried: () => SendBack(player, way)));
                if (!IsBowling)
                {
                    return;
                }
            }
        }

        void SendBack(PlayerController player, Vector3 way)
        {
            if (!IsDead)
            {
                var config = (PipbackConfig)_config;
                _pip.KnockAway(new Vector2(-way.x, -way.z), config.RollSpeed + config.RollSpeedUp);
                SetOff(player.PlayerIndex, -way, _config.ParriedHitStop);
            }
        }

        /// <summary>Whoever of the others stands in its way is struck and staggers, and it comes off them slower.</summary>
        void BowlOver(PipbackConfig config)
        {
            for (int i = Everyone.Count - 1; i >= 0 && IsRolling; i--)
            {
                Enemy other = Everyone[i];
                if (other == this || other.IsDead || !other.HasArrived || other._snare is { IsBuried: true } || _rolledInto.Contains(other))
                {
                    continue;
                }

                Vector3 off = other.transform.position - transform.position;
                float height = off.y;
                off.y = 0f;
                if (height > 1f || height < -other._characterController.height || off.magnitude > _characterController.radius + other._characterController.radius + RollReach)
                {
                    continue;
                }

                _rolledInto.Add(other);
                Vector3 way = new Vector3(_pip.Roll.x, 0f, _pip.Roll.y).normalized;
                other.PrisedOpen();
                other.ReceiveHit(new HitInfo(config.RollDamage, AttackKind.Heavy, 0, way, 0.06f, attackerIndex: _rolledBy));
                _hitStopTimer = 0.05f;
                SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: transform.position);
                Vector3 apart = off.sqrMagnitude > 0.001f ? -off.normalized : -way;
                _pip.Bounce(new Vector2(apart.x, apart.z), config.FoeBounce);
            }
        }

        /// <summary>One of its own kind rolled into it: that opens even a closed one.</summary>
        void PrisedOpen()
        {
            if (_pip != null && !IsDead)
            {
                PassThroughPlayers(false);
                _pip.Reel(((PipbackConfig)_config).DizzyTime, false);
            }
        }

        void PipRunsInto(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > 0.5f || hit.collider.GetComponentInParent<PlayerController>() != null || hit.collider.GetComponentInParent<Enemy>() != null)
            {
                return;
            }

            var face = new Vector2(hit.normal.x, hit.normal.z);
            if (!IsRolling && !IsBowling)
            {
                TurnPipBack();
                return;
            }

            if (Vector2.Dot(_pip.Roll, face) < 0f)
            {
                _pip.Bounce(face, ((PipbackConfig)_config).WallBounce);
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.5f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: transform.position);
                ShardBurst.Spawn(_debrisMaterial, hit.point, hit.normal + Vector3.up * 0.4f, StoneLight, StoneDark, 7, 3.5f, 0.1f);
            }
        }

        void TurnPipBack()
        {
            if (_pip.State == PipState.Trot && Time.time >= _lastTurnBack + TurnBackTime)
            {
                _lastTurnBack = Time.time;
                _pip.CircleDirection = -_pip.CircleDirection;
            }
        }

        /// <summary>The point meets somebody.</summary>
        void Sting(PipbackConfig config)
        {
            NewAttack(_pip.LeapId);
            Vector3 point = _spike != null ? _spike.position : transform.position + transform.forward * 0.8f + Vector3.up * 0.6f;
            int count = Physics.OverlapSphereNonAlloc(point, config.PointRadius, _overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var player = _overlaps[i].GetComponentInParent<PlayerController>();
                if (player == null || player.IsDead || !_hitThisAttack.Add(player))
                {
                    continue;
                }

                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.HitLandedStop);
                player.ReceiveHit(new IncomingHit(config.LeapDamage, transform.forward, config.LeapKnockbackSpeed, parryable: true, parried: KnockedOutOfTheAir));
            }
        }

        void KnockedOutOfTheAir()
        {
            if (!IsDead)
            {
                _hitStopTimer = Mathf.Max(_hitStopTimer, _config.ParriedHitStop);
                _pip.Parried();
            }
        }

        void PipChanged()
        {
            Vector3 at = transform.position;
            if (!IsRolling)
            {
                PassThroughPlayers(IsBowling);
            }

            switch (_pip.State)
            {
                case PipState.Curl:
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case PipState.Rock:
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
                case PipState.Bowl:
                    SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    _grit?.Ring(at, 0.9f, 12, 0.28f);
                    break;
                case PipState.Ready:
                    SoundPlayer.PlayCue(lib => lib.ClawTell, volume: 0.75f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    break;
                case PipState.Leap:
                    SoundPlayer.PlayCue(lib => lib.SeedFlight, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    _grit?.Ring(at, 0.8f, 8, 0.25f);
                    break;
                case PipState.Stuck:
                    SoundPlayer.PlayCue(lib => lib.SeedImpact, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    _grit?.Ring(at + transform.forward * 0.6f, 0.7f, 10, 0.25f);
                    break;
                case PipState.Dizzy:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    break;
            }
        }

        /// <summary>Turns the whole egg about its long axis, and shows when its point can be parried.</summary>
        void ShowPip()
        {
            float dt = Time.deltaTime;
            if (_pip.State == PipState.Rock)
            {
                // To and fro, further each time.
                float share = Mathf.Clamp01(_pip.Time / Mathf.Max(0.05f, ((PipbackConfig)_config).RockTime));
                _rolled = Mathf.MoveTowardsAngle(_rolled, Mathf.Sin(_pip.Time * RocksAt) * Mathf.Lerp(8f, 46f, share), TurnsOver * dt);
                if (Random.value < dt * 18f)
                {
                    _grit?.Scuff(transform.position, 0.3f, 1, 0.2f);
                }
            }
            else if (!IsRolling && !IsBowling)
            {
                // It comes to rest on its feet, or on its back.
                _rolled = Mathf.MoveTowardsAngle(_rolled, _pip.IsOnItsBack ? 180f : 0f, TurnsOver * dt);
            }

            _lift = Mathf.MoveTowards(_lift, _pip.IsOnItsBack ? _onItsBackLift : 0f, dt * 3f);
            _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 2.5f);
            if (_egg != null)
            {
                _egg.RotateAround(transform.position + Vector3.up * _eggHeight, transform.forward, _rolled + Mathf.Sin(Time.time * 34f) * 16f * _wobble);
                _egg.position += Vector3.up * _lift;
            }

            if (_flare == null)
            {
                return;
            }

            var config = (PipbackConfig)_config;
            if (!_pip.IsAttacking || _target == null || _spike == null)
            {
                _flare.Hide();
                return;
            }

            float way = Mathf.Max(0f, Vector3.Distance(_target.transform.position, transform.position) - 1f);
            if (_pip.State == PipState.Rock || IsBowling)
            {
                float comes = way / Mathf.Max(0.1f, config.BowlSpeed) + (IsBowling ? 0f : config.RockTime - _pip.Time);
                ParryCue.Show(_flare, transform.position + Vector3.up * (_eggHeight * 2f), comes, config.ParryCueTime);
                return;
            }

            float left = way / Mathf.Max(0.1f, config.LeapDistance / config.LeapTime) + (_pip.State == PipState.Ready ? _pip.ReadyFor - _pip.Time : 0f);
            ParryCue.Show(_flare, _spike.position, left, config.ParryCueTime);
        }
    }
}
