using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Player
{
    /// <summary>
    /// Thin bridge between one player's input, the <see cref="CharacterMotor"/>, <see cref="PlayerCombat"/> and Unity's
    /// CharacterController.
    /// Spawned and initialised by <see cref="PlayerJoinManager"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color DustColor = new Color(0.78f, 0.7f, 0.66f);
        /// <summary>A second fall this soon after the first (s) ends at the checkpoint and costs nothing more.</summary>
        const float FallsAgainWithin = 3f;

        static readonly Color ParryColor = new Color(0.35f, 0.95f, 1f);
        public static readonly Color HealColor = new Color(0.42f, 0.98f, 0.66f);
        static readonly Color DrinkGlowColor = new Color(1f, 0.86f, 0.42f);
        const float ProtectionFlickerPeriod = 0.12f;

        /// <summary>A roll cut short (e.g. into a dash attack) finishes its placeholder tumble at this speed (deg/s).</summary>
        const float TumbleFinishSpeed = 1800f;

        // Knocked down without an animated model: how far the body tips back (degrees) and drops (m), and how long getting up takes (s).
        const float KnockdownAngle = 78f;
        const float KnockdownDrop = 0.62f;
        const float KnockdownGetUpTime = 0.22f;

        /// <summary>How fast the body turns to a fallen partner, and back again (degrees/s).</summary>
        const float KneelTurnSpeed = 900f;

        /// <summary>What stands around somebody who rolls; used and forgotten at once.</summary>
        static readonly Collider[] Nearby = new Collider[128];

        [SerializeField] MovementConfig _config;
        [SerializeField] PlayerVitalsConfig _vitals;

        [Tooltip("Placeholder body pivot (at mid-height) that tumbles forward during a roll.")]
        [SerializeField] Transform _visual;

        [Tooltip("Toon material with vertex colour, for the chips when the player is slammed into a wall.")]
        [SerializeField] Material _debrisMaterial;

        readonly List<Vector3> _otherPlayerPositions = new List<Vector3>(4);
        readonly List<RespawnPartner> _respawnPartners = new List<RespawnPartner>(4);
        readonly Collider[] _respawnOverlaps = new Collider[16];
        readonly RaycastHit[] _respawnHits = new RaycastHit[16];
        CharacterController _characterController;
        CharacterMotor _motor;
        PlayerInputSource _input;
        Transform _cameraTransform;
        IReadOnlyList<PlayerController> _party;
        PartyConfig _partyConfig;
        PlayerCombat _combat;
        float _hitStopTimer;
        bool _pendingJump;
        bool _pendingDodge;
        bool _pendingAttack;
        bool _pendingHeavy;
        bool _pendingParry;
        bool _pendingHeal;
        float _attackBufferTimer;
        float _heavyBufferTimer;
        PlayerLife _life;
        ParryState _parry;
        EchoFlaskState _flask;
        float _healFlashTimer;
        Color _appliedColor;
        float _tumble;
        Vector2 _knockback;
        bool _slammed;
        float _down;
        float _kneelTurn;
        Vector3 _spawnPosition;
        Vector3 _lastSafeGround;
        int _lastRideFrame = -10;
        Transform _groundTransform;
        bool _groundIsWood;
        Vector3 _lastGroundTransformPos;
        int _stillGroundFrames;
        bool _groundMoved;
        Vector3 _visualRestPosition;

        // With an animated model the roll, death and flinch come from its clips, not the placeholder transforms.
        bool _animated;
        float _flashTimer;
        bool _wipeRespawnPending;
        float _lastFallTime = float.NegativeInfinity;
        MovementConfig _usualMovement;
        PlayerVitalsConfig _usualVitals;
        PlayerController _reviver;
        int _reviverHitsAtStart;
        bool _wasRolling;
        readonly VariantPicker _stepPicker = new VariantPicker();
        float _stepTimer = 0.22f;
        DustCloud _dust;
        ReviveRingVfx _reviveRing;
        FlaskChannelRingVfx _flaskRing;
        bool _wasGrounded;
        ParryPhase _parryBefore;
        int _platformGroundedFrame = -10;

        float _lastLuckyCueTime = -10f;

        /// <summary>Monotonic count of non-ignored hits taken by this player (used to interrupt partner revives).</summary>
        public int HitsTaken { get; private set; }

        /// <summary>Monotonic count of incoming attacks dodged automatically by the Lucky cheat.</summary>
        public int LuckyMisses { get; private set; }

        /// <summary>The testing switches set for this player.</summary>
        PlayerCheats Cheats => TestingCheats.For(PlayerIndex);

        public int PlayerIndex { get; private set; }
        public Vector3 Velocity => _motor.Velocity;
        public bool IsRolling => _motor.IsRolling;
        public bool IsAttacking => _combat != null && _combat.IsAttacking;

        /// <summary>The attack in progress; None when not attacking.</summary>
        public AttackKind CurrentAttack => _combat != null ? _combat.Combo.Kind : AttackKind.None;
        public bool IsDead => _life.IsDead;
        public bool IsDowned => _life != null && _life.IsDead && _life.WaitingForPartner;
        public float ReviveRadius => _vitals != null ? _vitals.ReviveRadius : ReviveRingVfx.DefaultRadius;
        public Material DebrisMaterial => _debrisMaterial;
        public bool IsStunned => _life.IsStunned;

        /// <summary>Knocked off their feet by a heavy blow.</summary>
        public bool IsThrown => _life.IsThrown;

        /// <summary>The fallen partner they are helping up just now, or null.</summary>
        public PlayerController Helps
        {
            get
            {
                for (int i = 0; _party != null && i < _party.Count; i++)
                {
                    PlayerController other = _party[i];
                    if (other != null && other != this && other._reviver == this && other._life.IsBeingRevived)
                    {
                        return other;
                    }
                }

                return null;
            }
        }

        /// <summary>Helping somebody up and doing nothing else, so that they may kneel down to it. Only looks: they are as free as ever.</summary>
        public bool KneelsToHelp => IsGrounded && !IsDead && !IsStunned && !IsAttacking && !IsRolling && !_parry.IsBusy && !IsDrinkingFlask
            && Load == null && new Vector2(Velocity.x, Velocity.z).sqrMagnitude < 0.09f && Helps != null;

        /// <summary>How many times this player has been thrown into a wall.</summary>
        public int WallSlams { get; private set; }
        public bool IsGrounded { get; private set; }

        /// <summary>True while carried by a moving platform such as a lift or raft.</summary>
        public bool IsRidingPlatform => Time.frameCount - _lastRideFrame <= 2 || _groundMoved;

        /// <summary>
        /// True while standing on a surface (not jumping upward or airborne) and eligible for full platform carry.
        /// </summary>
        public bool CanRidePlatform => !IsDead && _characterController != null && _characterController.enabled
            && IsGrounded && _motor != null && _motor.Velocity.y <= 0.05f;

        /// <summary>Last firm static walkable ground this player stood on.</summary>
        public Vector3 LastSafeGround => _lastSafeGround;

        /// <summary>The body's radius on the ground (m).</summary>
        public float BodyRadius => _characterController.radius;

        /// <summary>How many attacks this player has parried.</summary>
        public int ParriesLanded { get; private set; }

        /// <summary>Those that caught a blow which would have hurt: only they earn echo. A lesson's blade earns none.</summary>
        public int ParriesPaid { get; private set; }

        /// <summary>Goes up each time the game moves the player (falls, respawns).</summary>
        public int TeleportCount { get; private set; }
        public float RollDuration => _config.RollDuration;

        /// <summary>Changes each time a swing starts (0 before the first).</summary>
        public int SwingId => _combat != null ? _combat.Combo.SwingId : 0;

        /// <summary>Which swing of the light combo is playing (0-based), or -1.</summary>
        public int ComboStepIndex => _combat != null ? _combat.Combo.StepIndex : -1;

        /// <summary>Everybody who plays, this player among them.</summary>
        public IReadOnlyList<PlayerController> Party => _party;

        /// <summary>How many of their attack presses came before the sword could take them.</summary>
        public int TooSoon => _combat != null ? _combat.TooSoon : 0;

        /// <summary>How long until an attack press does something again (s); 0 when it does.</summary>
        public float UntilPress => _combat != null ? _combat.UntilPress : 0f;

        /// <summary>In the middle of a light chain that one more press would carry on.</summary>
        public bool CanGoOn => _combat != null && _combat.Combo.CanGoOn;

        /// <summary>Holding a charged heavy before it swings.</summary>
        public bool IsCharging => _combat != null && _combat.Combo.IsCharging;

        /// <summary>Current heavy charge tier (0 = tap, 1 = level 1, 2 = level 2).</summary>
        public int ChargeLevel => _combat != null ? _combat.Combo.ChargeLevel : 0;

        /// <summary>True on the tick a charged heavy was released into its swing.</summary>
        public bool HeavyReleasedThisTick => _combat != null && _combat.Combo.ReleasedThisTick;

        /// <summary>True on the tick a plunging smash landed.</summary>
        public bool PlungeLandedThisTick => _combat != null && _combat.Combo.LandedThisTick;

        /// <summary>A plunging smash is diving.</summary>
        public bool IsPlunging => _combat != null && _combat.Combo.IsPlunging;

        /// <summary>Standing still for a moment because a blow has just landed, theirs or somebody's on them. Their own only.</summary>
        public bool InHitStop => _hitStopTimer > 0f && !IsDead;

        /// <summary>How many times their usual speed their attacks run.</summary>
        public float AttackSpeed => _combat != null ? _combat.AttackSpeed : 1f;

        /// <summary>Timing of the current attack, or null.</summary>
        public AttackStep CurrentAttackStep => _combat != null ? _combat.Combo.CurrentStep : null;

        /// <summary>Startup + active + recovery of the current attack, or 0 when not attacking.</summary>
        public float CurrentAttackDuration => _combat != null && _combat.Combo.CurrentStep != null ? _combat.Combo.CurrentStep.Total : 0f;

        /// <summary>Health, stun and respawn state (read-only use, e.g. the HUD).</summary>
        public PlayerLife Life => _life;
        public ParryState Parry => _parry;
        public EchoFlaskState Flask => _flask;
        public bool IsDrinkingFlask => _flask != null && _flask.IsDrinking;

        /// <summary>Melee enemies take turns attacking this player; so do ranged ones, separately.</summary>
        public AttackTurns MeleeTurns { get; } = new AttackTurns();
        public AttackTurns RangedTurns { get; } = new AttackTurns();

        /// <summary>How long a parry that catches nothing keeps the player busy (s): window plus whiff recovery.</summary>
        public float ParryDuration => _vitals.ParryWindow + _vitals.ParryWhiffRecovery;
        public PlayerInputSource InputSource => _input;

        /// <summary>What they carry in both hands, or null.</summary>
        public ILoad Load { get; private set; }

        /// <summary>What has them by the leg, or null.</summary>
        public IHolder Holder { get; private set; }
        public Color Color { get; private set; } = Color.white;

        /// <summary>What is left of their own light (0 to 1) while something else burns it.</summary>
        public float LightShare { get; set; } = 1f;

        public void Initialize(int playerIndex, PlayerInputSource input, Transform cameraTransform,
            IReadOnlyList<PlayerController> party, PartyConfig partyConfig, Vector3 spawnPosition)
        {
            _spawnPosition = spawnPosition;
            _lastSafeGround = spawnPosition;
            PlayerIndex = playerIndex;
            _input = input;
            _cameraTransform = cameraTransform;
            _party = party;
            _partyConfig = partyConfig;
            name = $"Player {playerIndex + 1}";
            Color = partyConfig.ColorFor(playerIndex);
            CloakColours.Changed -= WearCloak;
            CloakColours.Changed += WearCloak;
            if (_combat != null)
            {
                _combat.PlayerIndex = playerIndex;
            }

            ApplyColor(Color);
            if (_flask != null)
            {
                if (JourneyFlasks.TryGet(playerIndex, out int savedCharges))
                {
                    _flask.SetCharges(savedCharges);
                }
                else
                {
                    JourneyFlasks.Set(playerIndex, _flask.Charges);
                }
            }

            if (GetComponent<ReviveIndicator>() == null)
            {
                gameObject.AddComponent<ReviveIndicator>();
            }
        }

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            // Copies of their own: what one player has chosen changes how that player runs, rolls and parries.
            _usualMovement = _config;
            _usualVitals = _vitals;
            _config = Instantiate(_config);
            _vitals = Instantiate(_vitals);
            _motor = new CharacterMotor(_config);
            _combat = GetComponent<PlayerCombat>();
            _life = new PlayerLife(_vitals);
            _parry = new ParryState(_vitals);
            _flask = new EchoFlaskState(EchoFlaskLink.Load());
            _animated = GetComponent<PlayerAnimator>() != null;
            if (_visual != null)
            {
                _visualRestPosition = _visual.localPosition;
            }

            if (_debrisMaterial != null)
            {
                _dust = new DustCloud(null, _debrisMaterial, DustColor, new Color(0.55f, 0.5f, 0.56f), 140);
            }

            if (!TryGetComponent(out ParryBlade _))
            {
                gameObject.AddComponent<ParryBlade>();
            }

            if (!TryGetComponent(out _reviveRing))
            {
                _reviveRing = gameObject.AddComponent<ReviveRingVfx>();
            }

            if (!TryGetComponent(out _flaskRing))
            {
                _flaskRing = gameObject.AddComponent<FlaskChannelRingVfx>();
            }
        }

        void RegisterLuckyMiss()
        {
            LuckyMisses++;
            float now = Time.time;
            if (now - _lastLuckyCueTime >= 0.25f)
            {
                _lastLuckyCueTime = now;
                SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.48f, pitchJitter: 0.08f, cooldown: 0.12f, worldPos: transform.position);
            }
        }

        /// <summary>Puts something into their hands.</summary>
        public void Take(ILoad load) => Load = load;

        /// <summary>It is out of their hands again.</summary>
        public void LetGo(ILoad load)
        {
            if (ReferenceEquals(Load, load))
            {
                Load = null;
            }
        }

        /// <summary>Something has them by the leg: whatever they were doing is over, and until <see cref="Free"/> they can only parry.</summary>
        public void Seize(IHolder holder)
        {
            if (IsDead)
            {
                return;
            }

            Holder = holder;
            Load = null;
            _motor.Stop();
            _combat?.Interrupt();
            _knockback = Vector2.zero;
        }

        /// <summary>It has let go of them.</summary>
        public void Free(IHolder holder)
        {
            if (ReferenceEquals(Holder, holder))
            {
                Holder = null;
            }
        }

        /// <summary>What has hold of them takes some of their health. It neither staggers them nor can they parry it.</summary>
        public void Drain(float damage)
        {
            if (IsDead)
            {
                return;
            }

            float scale = Cheats.EffectiveDamageTaken;
            if (scale <= 0f)
            {
                return;
            }

            float scaled = damage * scale;
            if (Cheats.Misses(scaled, _life.Health.Current))
            {
                // It would have been the last of them. Nor does it hold them for ever instead.
                Holder = null;
                RegisterLuckyMiss();
                return;
            }

            float before = _life.Health.Current;
            bool killed = _life.TakeFallDamage(scaled) == HitResult.Killed;
            StageStats.Current?.RecordDamageTaken(PlayerIndex, before - _life.Health.Current, killed);
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(scaled)}", new Color(1f, 0.3f, 0.3f));
            _flashTimer = _vitals.HitFlashDuration;
            if (killed)
            {
                Die();
            }
        }

        /// <summary>Restores health with a brief emerald-gold flash and floating number. Returns the actual HP gained.</summary>
        public float ReceiveHeal(float amount)
        {
            if (_life.IsDead || amount <= 0f)
            {
                return 0f;
            }

            float healed = _life.Health.Heal(amount);
            if (healed <= 0f)
            {
                return 0f;
            }

            _healFlashTimer = 0.28f;
            ApplyColor(HealColor);
            FloatingText.Spawn(transform.position + Vector3.up * 2.35f, $"+{Mathf.RoundToInt(healed)}", HealColor);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.1f, Vector3.up, HealColor, DrinkGlowColor, 10, 3.6f, 0.09f);
            }

            return healed;
        }

        /// <summary>Adds storable Echo Flask charges and persists them for this run.</summary>
        public bool AddFlaskCharge(int count = 1)
        {
            if (_flask == null || !_flask.AddCharge(count))
            {
                return false;
            }

            JourneyFlasks.Set(PlayerIndex, _flask.Charges);
            return true;
        }

        /// <summary>That flask will never lie there again (a boss's, a gift): from now on a new try gives it back as well.</summary>
        public void KeepFlask()
        {
            if (Kept != null && _flask != null)
            {
                Kept = new SavedRest { Health = Kept.Health, Echo = Kept.Echo, Flasks = Mathf.Min(_flask.MaxCharges, Kept.Flasks + 1) };
                if (Echo.Level.PartyReturn.Here != null)
                {
                    Echo.Level.PartyReturn.Here.WriteDownSoon();
                }
            }
        }

        /// <summary>Whether <see cref="Refresh"/> would do anything for them. Somebody who is down waits for a partner's hand first, unless nobody can help them any more.</summary>
        public bool NeedsRefreshing(int flasks) => IsDead
            ? _life.IsOut && HasLivingPartner()
            : _life.Health.Fraction < 0.995f || _flask != null && _flask.Charges < Mathf.Min(flasks, _flask.MaxCharges);

        /// <summary>Whole again, with at least so many flasks; whoever was down for good is back (N392).</summary>
        public void Refresh(int flasks)
        {
            if (IsDead)
            {
                Rest(elsewhere: false);
            }

            ReceiveHeal(_life.Health.Max);
            if (_flask != null && _flask.Charges < flasks)
            {
                AddFlaskCharge(flasks - _flask.Charges);
            }
        }

        /// <summary>Every echo they can carry; false if they had them all.</summary>
        public bool FillEchoes()
        {
            if (IsDead || !TryGetComponent(out EchoCaster caster) || caster.Charges.Ready >= caster.Charges.Max)
            {
                return false;
            }

            caster.Charges.Fill();
            return true;
        }

        /// <summary>One flask was drunk.</summary>
        void FlaskHeals()
        {
            JourneyFlasks.Set(PlayerIndex, _flask.Charges);
            ReceiveHeal(_life.Health.Max * _flask.HealFraction);
            _flaskRing?.OnHealCompleted();
            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.65f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
        }

        /// <summary>Drops a swing they are in the middle of, for something that needs their hands now.</summary>
        public void CutShort()
        {
            _combat?.Interrupt();
        }

        /// <summary>
        /// Where this player comes back when no partner is alive. Whoever lies somewhere after a fall is brought along to this one,
        /// so that a partner who can't go back finds them here.
        /// </summary>
        public void SetRespawnPoint(Vector3 position)
        {
            _spawnPosition = position;
            if (IsDead && LiesAfterFall)
            {
                LiesAtCheckpoint = true;
                Teleport(position);
            }
        }

        /// <summary>A fight is on whose ground nobody can leave: whoever falls off it lies where they last stood on it.</summary>
        public bool IsShutIn { get; set; }

        /// <summary>
        /// The party has rested, or a boss fell: from here on a new try gives them back what they have now (N221). It heals nobody and
        /// gives nothing; the well before a boss does that (<see cref="Echo.World.BossWell"/>). At the same place it never gets less than it was, so that nobody is punished for coming by hurt. Whoever was
        /// down for good is back.
        /// </summary>
        public void Rest(bool elsewhere)
        {
            if (_life.IsOut && HasLivingPartner())
            {
                Teleport(ChooseReturn(besidePartner: true));
                _life.CountHelpsAnew();
                Revive();
            }

            _life.CountHelpsAnew();
            _hasRested |= Kept != null;
            SavedRest now = Now;
            Kept = elsewhere || Kept == null ? now : now.OrBetter(Kept);
        }

        /// <summary>The health, echo and flasks they have at this moment.</summary>
        public SavedRest Now => new SavedRest
        {
            Health = IsDead ? _life.NextReviveShare : _life.Health.Fraction,
            Echo = TryGetComponent(out EchoCaster caster) ? caster.Charges.Parts : 0,
            Flasks = _flask?.Charges ?? 0,
        };

        /// <summary>The party has rested since this player's first moment in the stage: a new try isn't the stage's own beginning any more.</summary>
        bool _hasRested;

        /// <summary>What a new try gives back; null before the first moment of the stage.</summary>
        public SavedRest Kept { get; private set; }

        /// <summary>The journey goes on at a checkpoint, with what they had there; or they had left and join again, with what they left with.</summary>
        /// <param name="kept">What a new try gives them; null: the same.</param>
        public void BeginWith(SavedRest rest, SavedRest kept = null)
        {
            Kept = kept ?? rest;
            _hasRested |= kept != null;
            GiveBack(rest);
        }

        /// <summary>Fell off the land with no firm place near where that was, and waits at the checkpoint for a partner.</summary>
        public bool LiesAtCheckpoint { get; private set; }

        /// <summary>Down because of a fall, not of a blow: the next checkpoint brings them along.</summary>
        public bool LiesAfterFall { get; private set; }

        /// <summary>Down, and the partner is about to be shut in somewhere: they lie beside them now, or nobody could help them up.</summary>
        public void LieBesidePartner()
        {
            if (IsDead && HasLivingPartner())
            {
                LiesAtCheckpoint = LiesAfterFall = false;
                Teleport(ChooseReturn(besidePartner: true));
            }
        }

        /// <summary>Applies this player's chosen D63 upgrades to health, sword combat, and planted echo.</summary>
        public void ApplyUpgrades(PlayerUpgrades upgrades, bool grantNew = false)
        {
            if (upgrades == null)
            {
                return;
            }

            float targetMax = _vitals.MaxHealth + upgrades.BonusMaxHealth;
            float addedHealth = grantNew ? Mathf.Max(0f, targetMax - _life.Health.Max) : 0f;
            _life.Health.SetMax(targetMax, addedHealth);
            if (!grantNew && _life.Health.Current == _vitals.MaxHealth && upgrades.BonusMaxHealth > 0f)
            {
                _life.Health.Restore();
            }

            _config.MaxRunSpeed = _usualMovement.MaxRunSpeed * upgrades.RunSpeedMultiplier;
            _config.RollDistance = _usualMovement.RollDistance * upgrades.RollReachMultiplier;
            _vitals.ParryWindow = _usualVitals.ParryWindow + upgrades.BonusParryWindow;
            if (_combat != null)
            {
                _combat.DamageMultiplier = upgrades.DamageMultiplier;
                _combat.AttackSpeedMultiplier = upgrades.AttackSpeedMultiplier;
            }

            if (TryGetComponent(out EchoCaster caster))
            {
                caster.Recorder.ExtraRecordTime = upgrades.BonusEchoDuration;
                // Room for one more; the echo itself is earned in the fight (N221).
                caster.Charges.SetExtraMaxCharges(upgrades.BonusEchoCharges);
            }
        }

        /// <summary>An enemy attack connected: lose health, get knocked back and stunned, or die.</summary>
        public void ReceiveHit(in IncomingHit hit)
        {
            // Whoever is held still or led (the camera shows something) could do nothing against it.
            if (_life.IsDead || _input?.Scripted != null)
            {
                return;
            }

            // IncomingHit.Direction is the blow's travel direction (attacker -> player), except drag hooks which
            // carry the pull vector (player -> attacker). Only deflect blows arriving from in front of the player.
            Vector3 blowDirection = hit.From.HasValue ? transform.position - hit.From.Value : hit.Drags ? -hit.Direction : hit.Direction;
            if (hit.Parryable && _parry.TryDeflect(transform.forward, blowDirection))
            {
                ParriesLanded++;
                ParriesPaid += hit.Damage > 0f ? 1 : 0;
                MoveLedger.Current.CountParry(PlayerIndex);
                StageStats.Current?.RecordParry(PlayerIndex);
                hit.Parried?.Invoke();
                _hitStopTimer = Mathf.Max(_hitStopTimer, _vitals.ParryHitStop);
                SoundPlayer.PlayCue(lib => lib.Parry, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position, duckAmbience: true, rank: SoundRank.Warning);
                SoundPlayer.PlayCue(lib => lib.ParryRing, volume: 0.45f, pitchJitter: 0.01f, cooldown: 0.1f, worldPos: transform.position, rank: SoundRank.Player);
                SoundPlayer.StepAside(SoundMoment.Parry);
                CameraShake.Add(0.32f);
                CameraShake.AddImpulse(transform.forward, 0.42f);
                CameraShake.PunchFov(-1.5f);
                if (_debrisMaterial != null)
                {
                    Vector3 sparkAt = transform.position + transform.forward * 0.55f + Vector3.up * 1.1f;
                    ShardBurst.Spawn(_debrisMaterial, sparkAt, transform.forward + Vector3.up * 0.6f, new Color(1f, 0.82f, 0.3f), Color.white, 14, 6.2f, 0.12f);
                }
                CombatImpactVfx.SpawnParry(transform.position + transform.forward * 0.55f + Vector3.up * 1.1f, transform.forward);
                return;
            }

            // Their echo stands in for them.
            if (!_life.IsProtected && TryGetComponent(out EchoCaster helper) && helper.TakesBlow(hit.Parryable, -blowDirection.normalized, out bool held))
            {
                if (held)
                {
                    ParriesLanded++;
                    hit.Parried?.Invoke();
                    _hitStopTimer = Mathf.Max(_hitStopTimer, _vitals.ParryHitStop);
                }

                return;
            }

            // Testing cheat: invincibility or 0% damage taken ignores incoming hits cleanly.
            float damageScale = Cheats.EffectiveDamageTaken;
            if (damageScale <= 0f)
            {
                return;
            }

            float scaledDamage = hit.Damage * damageScale;
            if (!_life.IsProtected && Cheats.Misses(scaledDamage, _life.Health.Current))
            {
                RegisterLuckyMiss();
                return;
            }

            // Only a hit taken while committed (attacking, or recovering from a parry) staggers; a heavy blow always throws, a hook always drags.
            bool committed = hit.Drags || IsAttacking || _parry.Phase == ParryPhase.Recovering;
            float beforeHealth = _life.Health.Current;
            HitResult result = _life.TakeHit(scaledDamage, committed, hit.Throws);
            if (result == HitResult.Ignored)
            {
                return;
            }

            StageStats.Current?.RecordDamageTaken(PlayerIndex, beforeHealth - _life.Health.Current, result == HitResult.Killed);
            HitsTaken++;
            Load = null;
            if (result == HitResult.Thrown)
            {
                // Hard enough to tear them out of anything.
                Holder = null;
            }

            if (result == HitResult.Staggered || result == HitResult.Thrown)
            {
                _combat?.Interrupt();
                _motor.CancelRoll();
                _parry.Cancel();
                _flask?.Interrupt();
                _knockback = Holder != null ? Vector2.zero : new Vector2(hit.Direction.x, hit.Direction.z) * hit.KnockbackSpeed;
            }

            if (result == HitResult.Thrown)
            {
                _slammed = false;
                _motor.SetVerticalVelocity(_vitals.ThrownLift);
                if (_knockback.sqrMagnitude > 0.01f)
                {
                    // Knocked onto their back: facing what hit them.
                    FaceExactly(-_knockback.normalized);
                }
            }

            float hitStop = result == HitResult.Thrown ? _vitals.ThrownHitStop : _vitals.HurtHitStop;
            _hitStopTimer = Mathf.Max(_hitStopTimer, hitStop);
            CameraShake.Add(result == HitResult.Thrown ? 0.75f : 0.3f);
            bool hard = result == HitResult.Thrown || result == HitResult.Killed;
            SoundPlayer.PlayCue(lib => hard ? lib.HurtHeavy : lib.HurtLight, volume: hard ? 1f : 0.9f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: transform.position, rank: SoundRank.Player);
            SoundPlayer.StepAside(hard ? SoundMoment.HurtHeavy : SoundMoment.HurtLight);

            _flashTimer = _vitals.HitFlashDuration;
            ApplyColor(Color.white);
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(scaledDamage)}", new Color(1f, 0.3f, 0.3f));
            if (result == HitResult.Killed)
            {
                Die();
            }
        }

        /// <summary>Their echo pushes them on in the air, where the stick points. Returns that way; zero if it points nowhere.</summary>
        public Vector3 EchoPushes(float speed, float up, float time)
        {
            Vector2 way = StickWay();
            _motor.Push(way * speed, up, time);
            if (way != Vector2.zero)
            {
                FaceExactly(way);
            }

            return new Vector3(way.x, 0f, way.y);
        }

        /// <summary>Their echo takes their place, and they roll on, where the stick points now.</summary>
        public void EchoRollsOn()
        {
            _motor.RollOn(StickWay());
            CombatImpactVfx.SpawnDash(transform, PlayerIndex, new Vector3(_motor.RollDirection.x, 0f, _motor.RollDirection.y), Color);
        }

        /// <summary>Their echo holds its blade up now: they need not any more.</summary>
        public void EchoTakesOver() => _parry.Cancel();

        Vector2 StickWay()
        {
            Vector2 way = _input != null ? ToWorldDirection(_input.Move) : Vector2.zero;
            return way.magnitude >= _config.RollInputDeadzone ? way.normalized : Vector2.zero;
        }

        void Update()
        {
            // While the game is paused, and on the frame it resumes (the click on Resume must not swing the sword).
            if (_input == null || GamePause.BlocksGameplayInput)
            {
                return;
            }

            // Collect this frame's presses. During hit stop they are held, not lost, and delivered when it ends.
            _pendingJump |= _input.JumpPressedThisFrame;
            _pendingDodge |= _input.DodgePressedThisFrame;
            _pendingAttack |= _input.AttackPressedThisFrame;
            _pendingHeavy |= _input.HeavyAttackPressedThisFrame;
            _pendingParry |= _input.ParryPressedThisFrame;
            _pendingHeal |= _input.HealPressedThisFrame;
            float deltaTime = Time.deltaTime;
            if (_life.IsDead)
            {
                ClearPendingPresses();
                if (deltaTime > 0f)
                {
                    UpdateDowned(deltaTime);
                }

                return;
            }

            if (Kept == null)
            {
                // The stage begins, or somebody has just joined.
                Rest(elsewhere: true);
            }

            if (Cheats.EndlessFlasks && _flask != null && _flask.Charges < _flask.MaxCharges)
            {
                _flask.SetCharges(_flask.MaxCharges);
                JourneyFlasks.Set(PlayerIndex, _flask.Charges);
            }

            UpdateTint(deltaTime);
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= deltaTime;
                return;
            }

            // Zero-length frames (e.g. paused time) must not call Move: a zero move makes CharacterController report
            // "not grounded", which would block attacks and rolls on the next real frame.
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector2 move = ToWorldDirection(_input.Move);
            Vector3 forward3 = transform.forward;
            var facing = new Vector2(forward3.x, forward3.z);

            if (transform.position.y < _vitals.FallKillHeight)
            {
                FallOff();
                return;
            }

            _life.Tick(deltaTime);
            bool stunned = _life.IsStunned;
            if (stunned)
            {
                // Hit stun: no control, presses are dropped, knockback fades.
                _parry.Cancel();
                _flask?.Interrupt();
                ClearPendingPresses();
                _attackBufferTimer = _heavyBufferTimer = 0f;
                float fade = _life.IsThrown ? _vitals.ThrownDeceleration : _vitals.KnockbackDeceleration;
                _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, fade * deltaTime);
            }

            bool grounded = _characterController.isGrounded
                || (_motor.Velocity.y <= 0.05f && Time.frameCount - _platformGroundedFrame <= 1 && IsGrounded);
            IsGrounded = grounded;
            UpdateSafeGround(grounded);

            if (Holder != null)
            {
                move = PullAtHolder(move, stunned);
            }

            if (Load != null && !stunned)
            {
                if (_pendingDodge || _pendingParry || _pendingHeavy)
                {
                    Load = null;
                }
                else
                {
                    move *= Load.SpeedShare;
                    if (_pendingAttack)
                    {
                        Load.Use(this, move);
                    }
                }

                _pendingAttack = false;
            }

            // Parry: from neutral on the ground, or breaking off a swing's recovery once the hit has landed.
            // Presses made slightly early are buffered and fire as soon as parry becomes legal.
            _parry.CostsNothing = Cheats.EndlessEcho;
            _parry.Tick(deltaTime);
            if (_pendingParry && !stunned)
            {
                _parry.BufferPress();
            }

            if (_pendingDodge && !stunned)
            {
                _motor.BufferRoll();
            }

            bool canDefenseCancel = _combat != null && _combat.Combo.CanDefenseCancel;
            bool comboBusy = _combat != null && _combat.Combo.IsAttacking;

            // Echo Flask: hold Q / LB continuously for 1.5 s while slow-walking to complete the heal.
            // Releasing early, dodging, jumping, or getting staggered cancels cleanly without losing a charge.
            if (_flask != null)
            {
                bool startedDrinkThisFrame = false;
                if (Cheats.InstantHeal && _pendingHeal && !stunned && _flask.TryDrinkAtOnce(_life.Health.Fraction))
                {
                    _pendingHeal = false;
                    FlaskHeals();
                }

                if (_flask.IsDrinking && (_pendingDodge || _pendingJump || !grounded))
                {
                    _flask.Interrupt();
                }

                if (!_flask.IsDrinking && _pendingHeal && !stunned && grounded && !_motor.IsRolling && !_parry.IsBusy && Load == null && (!comboBusy || canDefenseCancel))
                {
                    if (_flask.TryStartDrink(_life.Health.Fraction))
                    {
                        startedDrinkThisFrame = true;
                        if (canDefenseCancel)
                        {
                            _combat.Interrupt();
                            comboBusy = false;
                        }

                        SoundPlayer.PlayCue(lib => lib.FlaskDrink, volume: 0.72f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position);
                        if (_debrisMaterial != null)
                        {
                            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.0f, Vector3.up, DrinkGlowColor, HealColor, 8, 2.8f, 0.08f);
                        }
                    }
                }

                if (_flask.IsDrinking)
                {
                    bool holdingHeal = _input.HealHeld || startedDrinkThisFrame;
                    if (!holdingHeal)
                    {
                        _flask.Interrupt();
                    }
                    else
                    {
                        move *= _flask.MoveSpeedScale;
                        _pendingAttack = _pendingHeavy = _pendingParry = _pendingJump = false;
                        if (_flask.Tick(deltaTime, held: true))
                        {
                            FlaskHeals();
                        }
                    }
                }
            }

            if (!stunned && grounded && !_motor.IsRolling && !IsDrinkingFlask && _parry.HasBufferedPress && (!comboBusy || canDefenseCancel))
            {
                if (canDefenseCancel)
                {
                    _combat.Interrupt();
                }

                _parry.TryStart();
            }

            if (_parry.Phase == ParryPhase.Active && _parryBefore != ParryPhase.Active)
            {
                SoundPlayer.PlayCue(lib => lib.ParryRaise, volume: 0.8f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: transform.position);
            }

            _parryBefore = _parry.Phase;
            bool parrying = _parry.IsBusy;
            _attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - deltaTime);
            _heavyBufferTimer = Mathf.Max(0f, _heavyBufferTimer - deltaTime);
            if (parrying)
            {
                if (_pendingAttack)
                {
                    _attackBufferTimer = _vitals.ParryBufferTime;
                }

                if (_pendingHeavy)
                {
                    _heavyBufferTimer = _vitals.ParryBufferTime;
                }

                _pendingAttack = _pendingHeavy = false;
            }
            else if (!stunned)
            {
                if (!_pendingAttack && _attackBufferTimer > 0f)
                {
                    _pendingAttack = true;
                    _attackBufferTimer = 0f;
                }

                if (!_pendingHeavy && _heavyBufferTimer > 0f)
                {
                    _pendingHeavy = true;
                    _heavyBufferTimer = 0f;
                }
            }

            float hitStop = 0f;
            bool attacking = false;
            Vector2 attackVelocity = Vector2.zero;
            float gravityScale = 1f;
            if (_combat != null && !stunned && !parrying)
            {
                Vector2 swingFacing = facing;
                if (_pendingAttack || _pendingHeavy)
                {
                    swingFacing = ApplySoftMeleeMagnetism(facing, move);
                }

                Vector3 velocity = _motor.Velocity;
                var comboInput = new ComboInput(_pendingAttack, _pendingHeavy, grounded, _motor.IsRolling, _motor.RollProgress,
                    move, swingFacing, new Vector2(velocity.x, velocity.z), _input.HeavyAttackHeld);
                hitStop = _combat.Tick(deltaTime, comboInput);

                ComboState combo = _combat.Combo;
                if (combo.ChargeLevelUpThisTick)
                {
                    // The echo light flashes, bursts echo sparks, more of them at the second level.
                    _flashTimer = _vitals.HitFlashDuration;
                    ApplyColor(Color.white);
                    if (_debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.15f, Vector3.up, Color, Color.white, combo.ChargeLevel == 1 ? 8 : 18, combo.ChargeLevel == 1 ? 3.8f : 5.6f, 0.11f);
                    }
                }

                if (combo.LandedThisTick && _dust != null)
                {
                    _dust.Ring(transform.position + transform.forward * 0.8f, 2.2f, 22, 0.48f);
                    CameraShake.Add(0.38f);
                    CameraShake.AddImpulse(Vector3.down + transform.forward * 0.5f, 0.48f);
                    CameraShake.PunchFov(-1.1f);
                }

                if (combo.StartedThisTick)
                {
                    _life.EndProtection();
                    if (_motor.IsRolling)
                    {
                        _motor.CancelRoll();
                    }

                    if (combo.Kind == AttackKind.Aerial)
                    {
                        _motor.SetVerticalVelocity(combo.AerialLaunchSpeed);
                    }
                }

                // After a swing's hit has landed (and not on the hit-stop frame itself), a buffered or fresh parry or
                // roll breaks off the rest of the recovery so the player is not left standing there.
                if (hitStop <= 0f && grounded && combo.CanDefenseCancel)
                {
                    if (_parry.HasBufferedPress && !_motor.IsRolling)
                    {
                        _combat.Interrupt();
                        _parry.TryStart();
                        parrying = _parry.IsBusy;
                    }
                    else if (_pendingDodge || _motor.HasBufferedRoll)
                    {
                        _combat.Interrupt();
                    }
                }

                // The plunging smash hangs, then dives at a fixed speed.
                float? vertical = combo.VerticalVelocityOverride;
                if (vertical.HasValue)
                {
                    _motor.SetVerticalVelocity(vertical.Value);
                }

                attacking = combo.IsAttacking;
                attackVelocity = combo.HorizontalVelocity;
                gravityScale = combo.GravityScale;
                if (attacking)
                {
                    FaceExactly(combo.AttackDirection);
                }
            }

            if (stunned)
            {
                attackVelocity = _knockback;
            }

            var motorInput = new MotorInput(move, _pendingJump, _input.JumpHeld, grounded, _pendingDodge, facing,
                isLocked: attacking || stunned || parrying, lockedHorizontalVelocity: attackVelocity, gravityScale: gravityScale);
            ClearPendingPresses();

            _motor.SpeedMultiplier = Cheats.EffectiveMoveSpeed;
            Vector3 delta = _motor.Tick(motorInput, deltaTime);
            if (!_wasRolling && _motor.IsRolling)
            {
                SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.75f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                if (IsDodging())
                {
                    MoveLedger.Current.CountRoll(PlayerIndex);
                }
                CombatImpactVfx.SpawnDash(transform, PlayerIndex, new Vector3(_motor.RollDirection.x, 0f, _motor.RollDirection.y), Color);
            }

            TickFootsteps(deltaTime, grounded, attacking, stunned, parrying);
            delta = ApplyLeash(delta);
            if (!_characterController.enabled)
            {
                return; // Fell or was taken away in the middle of this step.
            }

            Vector3 from = transform.position;
            CollisionFlags collisions = _characterController.Move(delta);
            // Refresh IsGrounded immediately after Move so jump launches never look grounded to moving platforms
            // and landings are detected on the exact frame feet touch a moving deck.
            bool postGrounded = _motor.Velocity.y <= 0.05f && (_characterController.isGrounded || (collisions & CollisionFlags.Below) != 0);
            IsGrounded = postGrounded;
            if (_life.IsThrown && !_slammed && (collisions & CollisionFlags.Sides) != 0)
            {
                CheckWallSlam(delta, transform.position - from);
            }

            if ((collisions & CollisionFlags.Above) != 0)
            {
                _motor.OnCeilingHit();
            }

            if (_motor.IsRolling)
            {
                FaceExactly(_motor.RollDirection);
            }
            else if (!attacking && !stunned && !parrying)
            {
                FaceDirection(move);
            }

            UpdateVisual(deltaTime);
            UpdateMovementDust(postGrounded);
            _hitStopTimer = Mathf.Max(_hitStopTimer, hitStop);
        }

        /// <summary>Rolling now is more than running about: a boss's blow is on its way close by, or an enemy winds up there.</summary>
        bool IsDodging()
        {
            if (ParryCue.IsComing(transform.position, MoveLedger.RollReach))
            {
                return true;
            }

            int count = Physics.OverlapSphereNonAlloc(transform.position, MoveLedger.RollReach, Nearby, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Enemy foe = Nearby[i].GetComponentInParent<Enemy>();
                if (foe != null && foe.IsWindingUp)
                {
                    return true;
                }
            }

            return false;
        }

        void UpdateMovementDust(bool grounded)
        {
            if (_dust != null)
            {
                if (!_wasRolling && _motor.IsRolling)
                {
                    _dust.Scuff(transform.position, 0.45f, 7, 0.34f);
                }
                else if (!_wasGrounded && grounded)
                {
                    _dust.Ring(transform.position, 0.75f, 8, 0.28f);
                    SoundPlayer.PlayCue(lib => lib.Touchdown, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.12f, worldPos: transform.position, rank: SoundRank.Small);
                }
                else if (_wasGrounded && !grounded && _motor.Velocity.y > 1.5f)
                {
                    _dust.Ring(transform.position, 0.6f, 6, 0.24f);
                }
            }

            _wasGrounded = grounded;
            _wasRolling = _motor.IsRolling;
        }

        /// <summary>Thrown hard into something solid: they crumple there, with chips off the wall, and stay down longer.</summary>
        void CheckWallSlam(Vector3 wanted, Vector3 moved)
        {
            Vector2 heading = _knockback.normalized;
            float into = Vector2.Dot(new Vector2(wanted.x, wanted.z), heading);
            float got = Vector2.Dot(new Vector2(moved.x, moved.z), heading);
            if (_knockback.magnitude < _vitals.WallSlamSpeed || got > into * 0.5f || !_life.SlamIntoWall())
            {
                return;
            }

            _slammed = true;
            WallSlams++;
            _hitStopTimer = Mathf.Max(_hitStopTimer, _vitals.ThrownHitStop);
            CameraShake.Add(0.9f);
            var back = new Vector3(-heading.x, 0f, -heading.y);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up - back * _characterController.radius, back, DustColor, Color.white, 14, 6f, 0.22f);
            _knockback *= -0.15f;
        }

        /// <summary>How fast a hit has to send them off for them to get this far before they are in control again (m/s).</summary>
        public float SpeedToSend(float metres)
        {
            float time = _vitals.HitStunDuration, fade = _vitals.KnockbackDeceleration, slides = 0.5f * fade * time * time;
            return metres >= slides ? metres / time + 0.5f * fade * time : Mathf.Sqrt(2f * fade * Mathf.Max(0f, metres));
        }

        /// <summary>Shoved by something solid that moves (a boss's body). Slides along walls; never counts as walking.</summary>
        public void Shove(Vector3 offset)
        {
            if (!IsDead && _characterController.enabled && offset.sqrMagnitude > 1e-8f)
            {
                // A little downward too, or the controller would report leaving the ground.
                offset.y = IsGrounded ? -0.05f : 0f;
                _characterController.Move(offset);
            }
        }

        /// <summary>Moved along with the platform they stand on (a lift). They keep their own movement; never counts as a teleport.</summary>
        public void Ride(Vector3 delta)
        {
            if (!IsDead && _characterController.enabled && delta.sqrMagnitude > 1e-10f)
            {
                _lastRideFrame = Time.frameCount;
                _characterController.Move(delta);
            }
        }

        /// <summary>The floor somebody lies on takes them along, or their partner could no longer reach them.</summary>
        public void RideLying(Vector3 delta)
        {
            if (IsDead)
            {
                transform.position += delta;
            }
        }

        /// <summary>
        /// Presses a grounded rider gently onto a moving platform deck after the platform moves so Unity's
        /// CharacterController never loses its grounded flag on rising or descending surfaces.
        /// </summary>
        public void SettleOnPlatform(float depth = 0.08f)
        {
            if (IsDead || _characterController == null || !_characterController.enabled)
            {
                return;
            }

            if (_motor != null && _motor.Velocity.y > 0.05f)
            {
                return;
            }

            float press = Mathf.Max(0.04f, depth);
            CollisionFlags flags = _characterController.Move(Vector3.down * press);
            if (_characterController.isGrounded || (flags & CollisionFlags.Below) != 0)
            {
                IsGrounded = true;
                _platformGroundedFrame = Time.frameCount;
                _lastRideFrame = Time.frameCount;
            }
        }

        /// <summary>Held by the leg: a roll or a heavy blow is a pull. If they come loose it happens, otherwise nothing but a parry does.</summary>
        /// <returns>Where they can still go.</returns>
        Vector2 PullAtHolder(Vector2 move, bool stunned)
        {
            if (!stunned && (_pendingDodge || _pendingHeavy))
            {
                Holder.Struggle(this);
                if (Holder == null)
                {
                    return move;
                }
            }

            _pendingJump = _pendingDodge = _pendingAttack = _pendingHeavy = false;
            _attackBufferTimer = _heavyBufferTimer = 0f;
            return Vector2.zero;
        }

        void ClearPendingPresses()
        {
            _pendingJump = _pendingDodge = _pendingAttack = _pendingHeavy = _pendingParry = _pendingHeal = false;
        }

        /// <summary>
        /// Hit flash, heal pulse, parry window (cyan), flask sip glow, heavy charge glow, and stagger protection flicker.
        /// </summary>
        void UpdateTint(float deltaTime)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= deltaTime;
            }

            if (_healFlashTimer > 0f)
            {
                _healFlashTimer -= deltaTime;
            }

            Color target = Color;
            if (_flashTimer > 0f)
            {
                target = Color.white;
            }
            else if (_healFlashTimer > 0f)
            {
                target = Color.Lerp(Color, HealColor, Mathf.Clamp01(_healFlashTimer / 0.28f));
            }
            else if (_parry.Phase == ParryPhase.Active)
            {
                target = ParryColor;
            }
            else if (IsDrinkingFlask)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 6f);
                target = Color.Lerp(Color, DrinkGlowColor, 0.28f + 0.24f * pulse);
            }
            else if (IsCharging)
            {
                // The echo light builds while a heavy charges: brighter at each level, pulsing faster.
                int level = _combat.Combo.ChargeLevel;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * (2f + 3f * level));
                target = Color.Lerp(Color, Color.white, 0.2f + 0.3f * level + 0.15f * pulse);
            }
            else if (_life.IsProtected && Mathf.Repeat(Time.time, ProtectionFlickerPeriod) < ProtectionFlickerPeriod * 0.5f)
            {
                target = Color.Lerp(Color, Color.white, 0.6f);
            }

            if (LightShare < 1f && _flashTimer <= 0f)
            {
                target *= Mathf.Lerp(0.12f, 1f, LightShare);
            }

            if (target != _appliedColor)
            {
                ApplyColor(target);
            }
        }

        /// <summary>Off the land, and nothing in the stage knows a better place: back to where they last stood firmly.</summary>
        public void FallOff()
        {
            // Never next to a partner, who may be standing at the edge of the pit.
            bool firm = _lastSafeGround != Vector3.zero && TryFindFirmGround(_lastSafeGround, out Vector3 _, out Transform _);
            FallOff(firm ? _lastSafeGround : _spawnPosition);
        }

        /// <summary>
        /// Into the sea, off the edge, into the slag: the one rule for all of it. With a partner on their feet they lie down at
        /// <paramref name="back"/>, near the edge they went over, until they are helped up (N423); only where nobody can stand there
        /// it is the last checkpoint. With
        /// nobody to help them a big share of their health is gone and they stand at <paramref name="back"/> again; if that was
        /// the last of it they are dead as usual.
        /// </summary>
        /// <param name="back">Where they last stood safely.</param>
        /// <param name="nearPartner">They lie at <paramref name="back"/> whatever is under it: the partner can't come to the checkpoint from where they are.</param>
        public void FallOff(Vector3 back, bool nearPartner = false)
        {
            if (IsDead)
            {
                return;
            }

            // Whoever is down there again at once stood badly: then it's the checkpoint, and costs nothing more.
            bool again = Time.time - _lastFallTime < FallsAgainWithin;
            _lastFallTime = Time.time;
            float scale = Cheats.EffectiveDamageTaken;
            bool waits = scale > 0f && !Cheats.Lucky && HasLivingPartner();
            bool toCheckpoint = waits ? !IsShutIn && !nearPartner && !TryFindFirmGround(back, out _) : again;
            PutDown(toCheckpoint ? _spawnPosition : back);
            float before = _life.Health.Current;
            bool missed = Cheats.Misses(_life.Health.Max * _vitals.FallShare * scale, before);
            HitResult result = scale <= 0f || missed || again && !waits ? HitResult.Ignored : _life.FallOff(waits, scale);
            LiesAtCheckpoint = waits && toCheckpoint;
            LiesAfterFall = waits;
            Suffer(result, before);
        }

        /// <summary>A flood takes them and puts them down somewhere safe, hurt. For whoever is off the land there is <see cref="FallOff(Vector3)"/>.</summary>
        public void CarryTo(Vector3 position, float damage)
        {
            if (IsDead)
            {
                return;
            }

            PutDown(position);
            float effectiveDamage = damage * Cheats.EffectiveDamageTaken;
            float beforeHealth = _life.Health.Current;
            bool hurts = effectiveDamage > 0f && !Cheats.Misses(effectiveDamage, beforeHealth);
            Suffer(hurts ? _life.TakeFallDamage(effectiveDamage) : HitResult.Ignored, beforeHealth);
        }

        /// <summary>Somewhere else all at once. Whatever they were doing is over.</summary>
        void PutDown(Vector3 position)
        {
            Teleport(position);
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _flask?.Interrupt();
            _knockback = Vector2.zero;
        }

        /// <summary>What a fall or a flood did to them is counted and shown.</summary>
        void Suffer(HitResult result, float before)
        {
            float lost = before - _life.Health.Current;
            if (lost > 0f)
            {
                HitsTaken++;
                FloatingText.Spawn(transform.position + Vector3.up * 2.3f, $"-{Mathf.RoundToInt(lost)}", new Color(1f, 0.3f, 0.3f));
                StageStats.Current?.RecordDamageTaken(PlayerIndex, lost, result == HitResult.Killed);
            }

            if (result == HitResult.Killed)
            {
                Load = null;
                Die();
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
            }
        }

        /// <summary>Moves the player instantly (counted as a teleport, never as walking past anything).</summary>
        public void PlaceAt(Vector3 position)
        {
            _motor.Stop();
            _knockback = Vector2.zero;
            Teleport(position);
        }

        void Teleport(Vector3 position)
        {
            Holder = null;
            TeleportCount++;
            bool wasEnabled = _characterController.enabled;
            _characterController.enabled = false;
            transform.position = position + Vector3.up * 0.05f;
            _characterController.enabled = wasEnabled;
        }

        void Die()
        {
            Holder = null;
            SoundPlayer.PlayCue(lib => lib.SoftDeath, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
            _flashTimer = 0f;
            _healFlashTimer = 0f;
            _flask?.Interrupt();
            _down = 0f;
            _reviver = null;
            _wipeRespawnPending = !HasLivingPartner();
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
                _visual.localRotation = Quaternion.identity;
            }

            _characterController.enabled = false;
            if (_visual != null && !_animated)
            {
                // Placeholder: lie flat until respawn.
                _visual.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _visual.localPosition = new Vector3(0f, 0.4f, 0f);
            }

            ApplyColor(Color.Lerp(Color, Color.black, 0.6f));
        }

        void UpdateDowned(float deltaTime)
        {
            if (TestingCheats.InstantRespawn)
            {
                Respawn(forceCheckpoint: !HasLivingPartner());
                return;
            }

            bool autoReturn = SettingsService.Current.AutoReturnOnDown;
            bool hasLivingPartner = HasLivingPartner();
            if (!hasLivingPartner)
            {
                _wipeRespawnPending = true;
            }

            // Solo, party wipe (both down), or Auto-return menu option -> standard timed respawn.
            if (autoReturn || _wipeRespawnPending || !hasLivingPartner)
            {
                _reviver = null;
                _life.BeginAutoRespawn();
                if (_life.Tick(deltaTime))
                {
                    Respawn(forceCheckpoint: _wipeRespawnPending);
                }

                return;
            }

            // Co-op partner revive (D63): 2 s standing near gets them up; any hit on the reviver resets progress.
            PlayerController near = FindRevivingPartner();
            bool interrupted = false;
            if (near != null)
            {
                if (near != _reviver)
                {
                    _reviver = near;
                    _reviverHitsAtStart = near.HitsTaken;
                }
                else if (near.HitsTaken != _reviverHitsAtStart)
                {
                    interrupted = true;
                    _reviverHitsAtStart = near.HitsTaken;
                }
            }
            else
            {
                _reviver = null;
            }

            if (_life.TickPartnerRevive(deltaTime, near != null, interrupted))
            {
                Revive();
            }
        }

        public bool HasLivingPartner()
        {
            if (_party == null)
            {
                return false;
            }

            for (int i = 0; i < _party.Count; i++)
            {
                PlayerController other = _party[i];
                if (other != this && other != null && !other.IsDead)
                {
                    return true;
                }
            }

            return false;
        }

        PlayerController FindRevivingPartner()
        {
            if (_party == null)
            {
                return null;
            }

            float maxDistSq = _vitals.ReviveRadius * _vitals.ReviveRadius;
            PlayerController best = null;
            float bestDistSq = maxDistSq;
            Vector3 here = transform.position;
            for (int i = 0; i < _party.Count; i++)
            {
                PlayerController other = _party[i];
                if (other == this || other == null || other.IsDead)
                {
                    continue;
                }

                Vector3 delta = other.transform.position - here;
                if (Mathf.Abs(delta.y) > 2.5f)
                {
                    continue;
                }

                float horizSq = delta.x * delta.x + delta.z * delta.z;
                if (horizSq <= bestDistSq)
                {
                    bestDistSq = horizSq;
                    best = other;
                }
            }

            return best;
        }

        /// <summary>Back on their feet where they lie, without anybody's help.</summary>
        public void GetUp()
        {
            if (_life.IsDead)
            {
                Revive();
            }
        }

        static readonly Collider[] MagnetismHits = new Collider[32];
        readonly List<Vector2> _magnetismTargets = new List<Vector2>(8);

        Vector2 ApplySoftMeleeMagnetism(Vector2 currentFacing, Vector2 moveInput)
        {
            _magnetismTargets.Clear();
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.9f, MeleeMagnetism.DefaultRange, MagnetismHits,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider col = MagnetismHits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                // Some foes have no body to bump into, only a place to strike: the Lantern Keeper and his lamps. Other triggers don't count.
                IHittable target = col.isTrigger ? col.GetComponent<IHittable>() : col.GetComponentInParent<IHittable>();
                if (target == null || ReferenceEquals(target, this) || col.isTrigger && !target.IsFoe
                    || !target.IsHitBy(new HitInfo(0f, AttackKind.Light, 0, transform.forward, 0f, attackerIndex: PlayerIndex)))
                {
                    continue; // The last: nor what this one's blows go through, as those of their own side in the last duel.
                }

                Vector3 pos = col.transform.position;
                _magnetismTargets.Add(new Vector2(pos.x, pos.z));
            }

            if (_magnetismTargets.Count == 0)
            {
                return currentFacing;
            }

            var origin = new Vector2(transform.position.x, transform.position.z);
            return MeleeMagnetism.TryNudgeFacing(currentFacing, moveInput, origin, _magnetismTargets, out Vector2 nudged)
                ? nudged
                : currentFacing;
        }

        /// <summary>Testing helper: immediately revives a downed player in place at 100% health.</summary>
        public void ForceReviveFull()
        {
            _wipeRespawnPending = false;
            _reviver = null;
            _characterController.enabled = true;
            LiesAtCheckpoint = LiesAfterFall = false;
            _life.Respawn();
            _life.CountHelpsAnew();
            _life.Health.Restore();
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
            }

            _tumble = 0f;
            _down = 0f;
            UpdateVisual(0f);
            ApplyColor(Color);
        }

        /// <summary>Testing helper: all their health, every flask and every echo, and on their feet.</summary>
        public void FullHeal()
        {
            if (IsDead)
            {
                ForceReviveFull();
            }

            _life.Health.Restore();
            if (TryGetComponent(out EchoCaster caster))
            {
                caster.Charges.Fill();
            }

            if (_flask != null)
            {
                _flask.Interrupt();
                _flask.SetCharges(_flask.MaxCharges);
                JourneyFlasks.Set(PlayerIndex, _flask.Charges);
            }
        }

        void Revive()
        {
            int reviverIndex = _reviver != null ? _reviver.PlayerIndex : -1;
            _wipeRespawnPending = false;
            _reviver = null;
            _characterController.enabled = true;
            LiesAtCheckpoint = LiesAfterFall = false;
            _life.Revive();
            if (reviverIndex >= 0)
            {
                StageStats.Current?.RecordPartnerHelpedUp(reviverIndex);
            }

            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: transform.position);
            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
            }

            _tumble = 0f;
            _down = 0f;
            UpdateVisual(0f);
            ApplyColor(Color);
            _reviveRing?.OnRevived();
        }

        /// <summary>A safe place beside a living partner, or the checkpoint.</summary>
        Vector3 ChooseReturn(bool besidePartner)
        {
            _respawnPartners.Clear();
            if (besidePartner && _party != null)
            {
                for (int i = 0; i < _party.Count; i++)
                {
                    PlayerController other = _party[i];
                    if (other != this && other != null && !other.IsDead)
                    {
                        _respawnPartners.Add(new RespawnPartner(other.transform.position, other.LastSafeGround, other.IsGrounded, other.IsRidingPlatform));
                    }
                }
            }

            return PlayerLife.ChooseRespawnPosition(
                _respawnPartners,
                _spawnPosition,
                _vitals.RespawnOffset,
                TrySnapRespawnAroundPartner,
                TrySnapRespawnStanding);
        }

        /// <summary>A new try begins with what they had when the party rested.</summary>
        void GiveBack(SavedRest kept)
        {
            _life.Respawn(kept.Health);
            _life.CountHelpsAnew();
            if (TryGetComponent(out EchoCaster caster))
            {
                caster.Charges.Restore(kept.Echo);
            }

            if (_flask != null)
            {
                _flask.SetCharges(kept.Flasks);
                JourneyFlasks.Set(PlayerIndex, _flask.Charges);
            }
        }

        void Respawn(bool forceCheckpoint = false)
        {
            Vector3 chosen = ChooseReturn(besidePartner: !forceCheckpoint);
            _wipeRespawnPending = false;
            _reviver = null;
            LiesAtCheckpoint = LiesAfterFall = false;
            transform.position = chosen + Vector3.up * 0.05f;
            TeleportCount++;
            _characterController.enabled = true;
            if (forceCheckpoint && Kept != null)
            {
                // As it was, but never without a flask or nearly dead: then every try would be lost before it begins (N393).
                EchoFlaskConfig config = EchoFlaskLink.Load();
                GiveBack(_hasRested ? Kept.AtLeast(config.TryAgainHealth, config.StartingCharges) : Kept);
            }
            else
            {
                _life.Respawn();
            }

            _motor.Stop();
            _combat?.Interrupt();
            _parry.Cancel();
            _knockback = Vector2.zero;
            if (_visual != null)
            {
                _visual.localPosition = _visualRestPosition;
            }

            _tumble = 0f;
            _down = 0f;
            UpdateVisual(0f);
            ApplyColor(Color);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
        }

        void TickFootsteps(float deltaTime, bool grounded, bool attacking, bool stunned, bool parrying)
        {
            Vector3 velocity = _motor.Velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (!grounded || _motor.IsRolling || attacking || stunned || parrying || speed < 1.5f)
            {
                _stepTimer = 0.22f;
                return;
            }

            _stepTimer += deltaTime;
            if (_stepTimer < 0.34f)
            {
                return;
            }

            _stepTimer = 0f;
            int variant = _stepPicker.Next(3);
            if (Enemy.Water != null && Enemy.Water.IsDamp(transform.position))
            {
                SoundPlayer.PlayCue(lib => lib.ShallowsStep(variant), volume: 0.3f, pitchJitter: 0.04f, cooldown: 0.08f, worldPos: transform.position, rank: SoundRank.Small);
            }
            else if (_groundIsWood)
            {
                SoundPlayer.PlayCue(lib => lib.DeckStep(variant), volume: 0.3f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position, rank: SoundRank.Small);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.StoneStep(variant), volume: 0.28f, pitchJitter: 0.03f, cooldown: 0.08f, worldPos: transform.position, rank: SoundRank.Small);
            }
        }

        Vector3? TrySnapRespawnAroundPartner(Vector3 candidate, Vector3 anchor)
        {
            if (!TryFindFirmGround(candidate, out Vector3 ground))
            {
                return null;
            }

            // Must stay near the partner's elevation so we never drop down a cliff or climb onto a roof.
            if (Mathf.Abs(ground.y - anchor.y) > 1.2f)
            {
                return null;
            }

            if (!HasRespawnClearance(ground) || !IsWalkableBetween(anchor, ground))
            {
                return null;
            }

            return ground;
        }

        Vector3? TrySnapRespawnStanding(Vector3 candidate)
        {
            if (!TryFindFirmGround(candidate, out Vector3 ground) || !HasRespawnClearance(ground))
            {
                return null;
            }

            return ground;
        }

        void UpdateSafeGround(bool grounded)
        {
            if (!grounded || !TryFindFirmGround(transform.position, out Vector3 safeGround, out Transform groundTransform))
            {
                _groundTransform = null;
                _groundIsWood = false;
                _stillGroundFrames = 0;
                _groundMoved = false;
                return;
            }

            if (groundTransform != _groundTransform)
            {
                _groundTransform = groundTransform;
                _groundIsWood = IsWoodSurface(groundTransform);
                _lastGroundTransformPos = groundTransform.position;
                _stillGroundFrames = 0;
                _groundMoved = false;
                return;
            }

            Vector3 currentPos = groundTransform.position;
            _groundMoved = (currentPos - _lastGroundTransformPos).sqrMagnitude > 1e-6f;
            _lastGroundTransformPos = currentPos;
            if (_groundMoved || Time.frameCount - _lastRideFrame <= 2)
            {
                _stillGroundFrames = 0;
                return;
            }

            _stillGroundFrames++;
            if (_stillGroundFrames >= 3)
            {
                _lastSafeGround = safeGround;
            }
        }

        static bool IsWoodSurface(Transform ground)
        {
            if (ground == null)
            {
                return false;
            }

            if (HasWoodToken(ground.name) || (ground.parent != null && HasWoodToken(ground.parent.name)))
            {
                return true;
            }

            if (ground.TryGetComponent(out Renderer groundRenderer) && groundRenderer.sharedMaterial != null)
            {
                return HasWoodToken(groundRenderer.sharedMaterial.name);
            }

            return false;
        }

        static bool HasWoodToken(string value)
        {
            return !string.IsNullOrEmpty(value)
                && (value.IndexOf("wood", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || value.IndexOf("deck", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || value.IndexOf("plank", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || value.IndexOf("bridge", System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        bool TryFindFirmGround(Vector3 candidate, out Vector3 groundPoint)
        {
            return TryFindFirmGround(candidate, out groundPoint, out _);
        }

        bool TryFindFirmGround(Vector3 candidate, out Vector3 groundPoint, out Transform groundTransform)
        {
            const float probeUp = 1.2f;
            const float probeDistance = 2.4f;
            const float minWalkableNormalY = 0.7f;
            if (!TryRaycastWorldGround(candidate + Vector3.up * probeUp, probeDistance, out RaycastHit centerHit)
                || centerHit.normal.y < minWalkableNormalY)
            {
                groundPoint = default;
                groundTransform = null;
                return false;
            }

            groundPoint = centerHit.point;
            groundTransform = centerHit.collider.transform;
            float footprint = Mathf.Max(0.25f, _characterController.radius * 0.7f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * footprint;
                if (!TryRaycastWorldGround(groundPoint + aside + Vector3.up * 0.6f, 1.15f, out RaycastHit edgeHit)
                    || edgeHit.normal.y < minWalkableNormalY
                    || Mathf.Abs(edgeHit.point.y - groundPoint.y) > 0.55f)
                {
                    return false;
                }
            }

            return true;
        }

        bool HasRespawnClearance(Vector3 feet)
        {
            float radius = _characterController.radius * 0.92f;
            float height = _characterController.height;
            Vector3 bottom = feet + Vector3.up * (radius + 0.08f);
            Vector3 top = feet + Vector3.up * Mathf.Max(radius + 0.08f, height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _respawnOverlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsPlayerCollider(_respawnOverlaps[i]))
                {
                    return false;
                }
            }

            return true;
        }

        bool IsWalkableBetween(Vector3 anchor, Vector3 target)
        {
            Vector3 flat = target - anchor;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (distance < 0.05f)
            {
                return true;
            }

            // Check both waist and chest height so walls, fences and low rails block spawning across them.
            if (HasBlockingObstacle(anchor + Vector3.up * 0.55f, target + Vector3.up * 0.55f)
                || HasBlockingObstacle(anchor + Vector3.up * 1.15f, target + Vector3.up * 1.15f))
            {
                return false;
            }

            // Also verify ground exists at the midpoint so we never spawn across a gap or river channel.
            Vector3 midpoint = Vector3.Lerp(anchor, target, 0.5f);
            if (!TryRaycastWorldGround(midpoint + Vector3.up * 1f, 2f, out RaycastHit midHit)
                || midHit.normal.y < 0.7f
                || Mathf.Abs(midHit.point.y - midpoint.y) > 1f)
            {
                return false;
            }

            return true;
        }

        bool HasBlockingObstacle(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 1e-4f)
            {
                return false;
            }

            int hits = Physics.RaycastNonAlloc(from, delta / distance, _respawnHits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                if (!IsPlayerCollider(_respawnHits[i].collider))
                {
                    return true;
                }
            }

            return false;
        }

        bool TryRaycastWorldGround(Vector3 origin, float maxDistance, out RaycastHit nearest)
        {
            int hits = Physics.RaycastNonAlloc(origin, Vector3.down, _respawnHits, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = _respawnHits[i];
                if (IsPlayerCollider(hit.collider) || hit.distance >= best)
                {
                    continue;
                }

                best = hit.distance;
                nearest = hit;
                found = true;
            }

            return found;
        }

        bool IsPlayerCollider(Collider collider)
        {
            if (collider == null || collider == _characterController)
            {
                return true;
            }

            if (_party != null)
            {
                for (int i = 0; i < _party.Count; i++)
                {
                    if (_party[i] != null && collider.transform.IsChildOf(_party[i].transform))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Another cloak was chosen in the settings.</summary>
        void WearCloak()
        {
            Color = _partyConfig.ColorFor(PlayerIndex);
            ApplyColor(Color);
        }

        void OnDestroy()
        {
            CloakColours.Changed -= WearCloak;
            _input?.Dispose();
            _input = null;
            Destroy(_config);
            Destroy(_vitals);
        }

        Vector2 ToWorldDirection(Vector2 stick)
        {
            if (_cameraTransform == null)
            {
                return stick;
            }

            Vector3 forward = Vector3.ProjectOnPlane(_cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(_cameraTransform.right, Vector3.up).normalized;
            Vector3 world = right * stick.x + forward * stick.y;
            return new Vector2(world.x, world.z);
        }

        Vector3 ApplyLeash(Vector3 delta)
        {
            if (_party == null || _party.Count < 2 || _partyConfig == null
                || _partyConfig.SeparationLimit == SeparationLimit.Free || _life.IsStunned)
            {
                return delta;
            }

            _otherPlayerPositions.Clear();
            for (int i = 0; i < _party.Count; i++)
            {
                if (_party[i] != this && _party[i] != null && !_party[i].IsDead)
                {
                    _otherPlayerPositions.Add(_party[i].transform.position);
                }
            }

            float start = _partyConfig.SlowsFrom(_party.Count);
            float stop = _partyConfig.SeparationLimit == SeparationLimit.Soft ? _partyConfig.SoftSeparationStop : _partyConfig.SoftSeparationStart;
            return CoopLeash.Constrain(transform.position, delta, _otherPlayerPositions, start, stop, grounded: IsGrounded);
        }

        void FaceExactly(Vector2 direction)
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up);
        }

        void FaceDirection(Vector2 move)
        {
            if (move.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(new Vector3(move.x, 0f, move.y), Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _config.TurnSpeed * Time.deltaTime);
        }

        void UpdateVisual(float deltaTime)
        {
            if (_visual == null)
            {
                return;
            }

            // Placeholder: one forward tumble per roll, so the roll's timing is readable without animation. A roll cut
            // short finishes its turn quickly instead of snapping upright, so roll → attack reads as one motion.
            if (_animated)
            {
                _tumble = 0f;
            }
            else if (_motor.IsRolling)
            {
                _tumble = 360f * _motor.RollProgress;
            }
            else if (_tumble > 0f)
            {
                _tumble += TumbleFinishSpeed * deltaTime;
                if (_tumble >= 360f)
                {
                    _tumble = 0f;
                }
            }

            // Lean into the strike (eases in and out with the swing).
            float lean = 0f;
            if (_combat != null && _combat.Combo.CurrentStep != null)
            {
                lean = _combat.Combo.CurrentStep.BodyLean * _combat.Combo.StrikeBlend;
            }

            // Knocked down, with a model that has no clips for it: flung onto the back at once, held there, then up again as control returns.
            float down = _life.IsThrown && !_animated ? Mathf.Clamp01(_life.StunLeft / KnockdownGetUpTime) : 0f;
            _down = Mathf.MoveTowards(_down, down, deltaTime / (down > _down ? 0.09f : 0.2f));
            float lie = _down * _down * (3f - 2f * _down);
            if (_animated || lie > 0f)
            {
                _visual.localPosition = _visualRestPosition + Vector3.down * (KnockdownDrop * lie);
            }

            // Kneeling beside a fallen partner they turn to them, with the body only: where a parry points stays the player's.
            float turn = 0f;
            PlayerController fallen = KneelsToHelp ? Helps : null;
            if (fallen != null)
            {
                Vector3 to = transform.InverseTransformPoint(fallen.transform.position);
                turn = new Vector2(to.x, to.z).sqrMagnitude > 0.04f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : 0f;
            }

            _kneelTurn = Mathf.MoveTowardsAngle(_kneelTurn, turn, KneelTurnSpeed * deltaTime);
            _visual.localRotation = Quaternion.Euler(_tumble + lean - KnockdownAngle * lie, _kneelTurn, 0f);
        }

        void ApplyColor(Color color)
        {
            _appliedColor = color;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            foreach (Renderer meshRenderer in GetComponentsInChildren<Renderer>())
            {
                meshRenderer.SetPropertyBlock(block);
            }
        }
    }
}
