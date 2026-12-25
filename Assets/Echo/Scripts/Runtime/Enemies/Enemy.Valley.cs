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
    /// The Lost Valley's own: the Gleaner whose echo makes each stroke before it does and whose basket spills, the Snarebloom that
    /// holds somebody by the leg, and the Pipback that is an egg, a ball and a flying point. The last two live by rules of their own
    /// (<see cref="SnarebloomBrain"/>, <see cref="PipbackBrain"/>); this shows them and lets them touch the players.
    /// </summary>
    public sealed partial class Enemy : IHolder
    {
        /// <summary>One whole stroke for the echo to make, and when its blade begins to cut (s).</summary>
        [Serializable]
        public struct PictureStroke
        {
            public AnimationClip Clip;
            public float Contact;
        }

        static readonly int PictureAlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color PearLight = new Color(1f, 0.86f, 0.42f), PearDark = new Color(0.75f, 0.52f, 0.18f);
        static readonly Color StoneLight = new Color(0.95f, 0.93f, 0.9f), StoneDark = new Color(0.68f, 0.64f, 0.66f);

        /// <summary>Whoever its hook pulls in ends up this far from it (m).</summary>
        const float AtArmsLength = 1.25f;

        /// <summary>Feet higher than this over a Snarebloom don't wake it (m).</summary>
        const float Over = 0.7f;

        /// <summary>It draws its prisoner into its middle this quickly (per second), and its light swells this long before it flares (s).</summary>
        const float DrawsIn = 14f, Swells = 0.4f;

        /// <summary>A rolling Pipback reaches this much further than its body (m), and turns over at this speed (degrees per second).</summary>
        const float RollReach = 0.22f, TurnsOver = 900f;

        [Header("Lost Valley")]
        [Tooltip("Where it can be hurt: the Gleaner's basket, the Snarebloom's light, the Pipback's works.")]
        [SerializeField] Transform _weakSpot;

        [Tooltip("Gleaner only: its echo, a second model that is off until it is needed; its strokes; the trail of its blade.")]
        [SerializeField] Animator _picture;
        [SerializeField] PictureStroke[] _pictureStrokes = Array.Empty<PictureStroke>();
        [SerializeField] TrailRenderer _pictureTrail;
        [SerializeField, Range(0f, 1f)] float _pictureAlpha = 0.6f;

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
        DustCloud _grit;
        float _flinchUntil = float.NegativeInfinity;

        EchoFeint _feint;
        ClipPoser _poser;
        Renderer[] _pictureParts;
        MaterialPropertyBlock _pictureBlock;
        MeleeState _lastGleaner;
        bool _echoCut;
        bool _bodyMoved;
        bool _spilled;
        int _spills;
        PlayerController _hooked;

        PlayerController _prisoner;
        bool _settled;
        bool _flared;
        float _tug;

        int _rolledBy = -1;
        float _rolled;
        float _wobble;
        float _lift;

        /// <summary>The rules it lives by, if it is one of those two.</summary>
        public SnarebloomBrain Snare => _snare;
        public PipbackBrain Pip => _pip;

        /// <summary>Which way a Gleaner's strokes go; null for one without an echo that goes first.</summary>
        public EchoFeint Feint => _feint;

        /// <summary>Whom a Snarebloom has by the leg, or null.</summary>
        public PlayerController Prisoner => _prisoner;

        /// <summary>A Gleaner struck in the basket: it scrabbles for its pears.</summary>
        public bool IsSpilled => _spilled && !IsDead && _melee.State == MeleeState.Stagger;

        bool EchoGoesFirst => _feint != null;
        bool IsRolling => _pip != null && !IsDead && _pip.State == PipState.Rolling;
        bool Flinching => Time.time < _flinchUntil;
        bool ValleyIsRoused => _pip != null ? _pip.State != PipState.Idle : _snare != null && _snare.State != SnareState.Closed;

        /// <summary>Its cut goes from its left hand to its right. The quick one after a pull always comes from the right.</summary>
        bool CutsBack => !_melee.IsFollowingUp && _feint.RealBack;

        void CreateValley()
        {
            if (_config is MeleeEnemyConfig { EchoLead: > 0f })
            {
                _feint = new EchoFeint();
                CreatePicture();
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
                Ring(hit);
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
            if (EchoGoesFirst || _snare != null || _pip != null)
            {
                // Hit stop isn't counted down any more once it is dead, and would hold it in the first frame of its fall.
                _hitStopTimer = 0f;
            }

            _snare?.Kill();
            _pip?.Kill();
            _flare?.Hide();
            HidePicture();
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
                motion = ValleyMotions.Pip(_pip, (PipbackConfig)_config, Flinching, GroundSpeed, _reactionTake);
                return true;
            }

            if (!EchoGoesFirst)
            {
                return false;
            }

            GroundSpeed = _melee.Velocity.magnitude;
            motion = ValleyMotions.Gleaner(_melee, (MeleeEnemyConfig)_config, CutsBack, IsSpilled, _reaction, GroundSpeed, IsSpilled ? _spills : _reactionTake);
            return true;
        }

        /// <summary>A Pipback on its spring reddens like everybody who is about to strike.</summary>
        bool ValleyTint(out Color tint)
        {
            tint = default;
            if (_pip == null || _pip.State != PipState.Ready)
            {
                return false;
            }

            float progress = Mathf.Clamp01(_pip.Time / Mathf.Max(0.05f, ((PipbackConfig)_config).ReadyTime));
            tint = Tint(ToonSwingTint, 0.25f * progress * (0.5f + 0.5f * Mathf.Sin(progress * progress * 40f)));
            return true;
        }

        /// <summary>After the animation has posed it: its echo, the light that flares, the turning egg.</summary>
        void ShowValley()
        {
            if (IsDead || !HasArrived)
            {
                return;
            }

            if (EchoGoesFirst)
            {
                ShowPicture();
            }
            else if (_snare != null)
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
        /// While its echo is ahead of it: which stroke it makes, how far it is (1: its blade goes) and how clearly it shows.
        /// </summary>
        public bool TryGetPicture(out string clip, out float progress, out float strength)
        {
            clip = null;
            progress = strength = 0f;
            if (!EchoGoesFirst || IsDead || _melee.State != MeleeState.Windup || _melee.IsFollowingUp)
            {
                return false;
            }

            var config = (MeleeEnemyConfig)_config;
            float windup = _melee.CurrentWindup, elapsed = _melee.WindupProgress * windup;
            clip = _melee.Attack != MeleeAttackKind.Cut ? ValleyMotions.Pull : _feint.ShownBack ? ValleyMotions.SweepBack : ValleyMotions.Sweep;
            progress = EchoLead.Progress(elapsed, windup, config.EchoLead);
            strength = EchoLead.Strength(elapsed, windup, config.EchoLead, config.Attack(_melee.Attack).StrikeTime);
            return strength > 0f;
        }

        /// <summary>The echo's blade is going over the ground, harming nobody.</summary>
        public bool EchoCuts
        {
            get
            {
                if (!EchoGoesFirst || IsDead || _melee.State != MeleeState.Windup || _melee.IsFollowingUp)
                {
                    return false;
                }

                var config = (MeleeEnemyConfig)_config;
                return EchoLead.Cuts(_melee.WindupProgress * _melee.CurrentWindup, _melee.CurrentWindup, config.EchoLead, config.Attack(_melee.Attack).StrikeTime);
            }
        }

        void CreatePicture()
        {
            if (_picture == null)
            {
                return;
            }

            _pictureParts = _picture.GetComponentsInChildren<Renderer>(true);
            _pictureBlock = new MaterialPropertyBlock();
            _poser = new ClipPoser(_picture, "Gleaner's Echo");
            _picture.gameObject.SetActive(false);
        }

        /// <summary>It steps out of the body to where the real stroke will be made, makes it, and is gone.</summary>
        void ShowPicture()
        {
            if (_poser == null)
            {
                return;
            }

            if (!TryGetPicture(out string clip, out float progress, out float strength))
            {
                HidePicture();
                return;
            }

            _picture.gameObject.SetActive(true);
            float ahead = ((MeleeEnemyConfig)_config).Attack(_melee.Attack).StepDistance;
            _picture.transform.localPosition = new Vector3(0f, 0f, ahead * Mathf.SmoothStep(0f, 1f, progress / 0.4f));
            foreach (PictureStroke stroke in _pictureStrokes)
            {
                if (stroke.Clip != null && stroke.Clip.name == clip)
                {
                    _poser.Pose(stroke.Clip, progress * stroke.Contact);
                }
            }

            _pictureBlock.SetFloat(PictureAlphaId, strength * _pictureAlpha);
            foreach (Renderer part in _pictureParts)
            {
                if (!(part is TrailRenderer))
                {
                    part.SetPropertyBlock(_pictureBlock);
                }
            }

            if (_pictureTrail != null)
            {
                _pictureTrail.emitting = progress > 0.93f && strength > 0.5f;
            }
        }

        void HidePicture()
        {
            if (_picture != null && _picture.gameObject.activeSelf)
            {
                if (_pictureTrail != null)
                {
                    _pictureTrail.emitting = false;
                    _pictureTrail.Clear();
                }

                _picture.gameObject.SetActive(false);
            }
        }

        /// <summary>Picks the ends of its next cut as it begins, and gives each part of it its sound.</summary>
        void StirGleaner()
        {
            if (!EchoGoesFirst)
            {
                return;
            }

            SweepTheSmasherAway();
            var config = (MeleeEnemyConfig)_config;
            bool begins = _melee.State == MeleeState.Windup && _lastGleaner != MeleeState.Windup;
            _lastGleaner = _melee.State;
            _spilled &= _melee.State == MeleeState.Stagger;
            if (begins)
            {
                _echoCut = _bodyMoved = false;
                if (!_melee.IsFollowingUp)
                {
                    if (_melee.Attack == MeleeAttackKind.Cut)
                    {
                        _feint.Next(config.OtherEndChance, Random.value, Random.value);
                    }

                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.45f, pitchJitter: 0.03f, cooldown: 0.06f, worldPos: transform.position);
                }
            }

            if (_melee.State != MeleeState.Windup)
            {
                return;
            }

            if (!_echoCut && EchoCuts)
            {
                _echoCut = true;
                SoundPlayer.PlayCue(lib => lib.HookLow, volume: 0.35f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: transform.position);
            }

            if (!_bodyMoved && !EchoLead.BodyWaits(_melee.WindupProgress * _melee.CurrentWindup, _melee.IsFollowingUp ? 0f : config.EchoLead))
            {
                _bodyMoved = true;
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
            if (!EchoGoesFirst || hit.IsEcho || ((MeleeEnemyConfig)_config).CatchDamage <= 0f)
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
            bool near = false, inTheWay = false;
            foreach (PlayerController player in _players ?? Array.Empty<PlayerController>())
            {
                if (player != null && !player.IsDead)
                {
                    standing++;
                    near |= IsOver(player, config.WakeRadius, Over);
                    inTheWay |= IsOver(player, config.WakeRadius + player.BodyRadius, Over);
                }
            }

            _snare.Together = standing > 1;
            SnareState was = _snare.State;
            _snare.Tick(dt, near, !AnotherHasSomebody());
            if (_snare.SnapsThisTick)
            {
                Bite(config);
            }

            Keep(config, dt);
            // Closed, it is a stone to walk over; it doesn't come up through anybody.
            bool closed = _snare.State == SnareState.Closed || _snare.State == SnareState.Tremble;
            _slab.enabled = closed && (_slab.enabled || !inTheWay);
            _reach.enabled = true;
            if (was != _snare.State)
            {
                SnareChanged();
            }

            if (_snare.State == SnareState.Tremble && Random.value < dt * 26f)
            {
                Vector3 rim = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward;
                _grit?.Throw(transform.position + rim * 0.6f + Vector3.up * 0.2f, transform.position + rim * 0.95f + Vector3.up * 0.45f, 0.2f, 0.4f);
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

            _settled = true;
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
                if (player == null || player.IsDead || player.IsRolling || player.Life.IsProtected || player.Holder != null || !IsOver(player, config.GrabRadius, config.GrabHeight))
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
                StarFlash.Spawn(_glintMaterial, LightAt, 1.1f, 0.25f, StarHue.Gold);
                LetGoOfPrisoner();
                return;
            }

            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: transform.position);
        }

        void SnareChanged()
        {
            Vector3 at = transform.position;
            switch (_snare.State)
            {
                case SnareState.Tremble:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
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
            }
        }

        /// <summary>Its light swells, and flares when pulling helps. A flare its prisoner has lost stays small.</summary>
        void ShowSnare()
        {
            if (_healthBarFill != null)
            {
                // Closed it is a stone; and while it holds somebody they are to be seen, not a bar in front of them.
                _healthBarFill.parent.gameObject.SetActive(_snare.CanBeHurt && !_snare.IsHolding);
            }

            _tug = Mathf.MoveTowards(_tug, 0f, Time.deltaTime * 4f);
            _visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 55f) * 5f * _tug);
            bool lit = _snare.Flares && !_snare.FlareLost;
            if (lit && !_flared)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, pitchJitter: 0f, cooldown: 0.05f, worldPos: transform.position);
            }

            _flared = lit;
            if (_snare.IsHolding && _weakSpot != null)
            {
                float swell = lit ? 1.6f - 0.4f * _snare.FlareProgress : _snare.FlareLost ? -0.35f : 0.8f * Mathf.Clamp01(1f - _snare.ToFlare / Swells);
                _weakSpot.localScale *= 1f + swell;
            }

            if (_flare == null)
            {
                return;
            }

            if (!lit)
            {
                _flare.Hide();
                return;
            }

            Camera view = Camera.main;
            Vector3 toView = view != null ? (view.transform.position - LightAt).normalized * 0.5f : Vector3.up * 0.4f;
            _flare.Show(LightAt + toView, 0.7f - 0.25f * _snare.FlareProgress, 0f, 1f);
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
            if (_pip.State != PipState.Rolling && IsAtADrop(velocity))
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
            if (IsRolling)
            {
                Vector3 right = transform.right;
                float along = Vector2.Dot(_pip.Roll, new Vector2(right.x, right.z));
                _rolled = Mathf.Repeat(_rolled - along * dt / Mathf.Max(0.05f, _eggHeight) * Mathf.Rad2Deg, 360f);
                BowlOver(config);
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
                SetOff(hit);
            }

            if (answer == PipBlow.Rings)
            {
                _wobble = 1f;
                Ring(hit);
            }

            return answer == PipBlow.Hurts;
        }

        /// <summary>Off it goes, in the name of whoever struck it.</summary>
        void SetOff(in HitInfo hit)
        {
            _rolledBy = hit.AttackerIndex;
            _rolledInto.Clear();
            _knockback = Vector2.zero;
            _hitStopTimer = hit.HitStop;
            PassThroughPlayers(true);
            Vector3 at = transform.position + Vector3.up * _eggHeight;
            SoundPlayer.PlayCue(lib => lib.ShellFlip, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
            StarFlash.Spawn(_glintMaterial, at, 0.8f, 0.2f, StarHue.Gold);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.5f, StoneLight, SparkColor, 10, 5f, 0.1f);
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

        /// <summary>Whoever of the others stands in its way is struck and staggers, and it comes off them slower.</summary>
        void BowlOver(PipbackConfig config)
        {
            for (int i = Everyone.Count - 1; i >= 0 && IsRolling; i--)
            {
                Enemy other = Everyone[i];
                if (other == this || other.IsDead || !other.HasArrived || _rolledInto.Contains(other))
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
            if (!IsRolling)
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
            if (_pip.State != PipState.Rolling)
            {
                PassThroughPlayers(false);
            }

            switch (_pip.State)
            {
                case PipState.Curl:
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.5f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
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
            if (!IsRolling)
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
            float left = way / Mathf.Max(0.1f, config.LeapDistance / config.LeapTime) + (_pip.State == PipState.Ready ? config.ReadyTime - _pip.Time : 0f);
            ParryCue.Show(_flare, _spike.position, left, config.ParryCueTime);
        }
    }
}
