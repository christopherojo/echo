using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Mill Hare in the scene: runs the <see cref="MillHareBrain"/>, carries the wrapper along its leaps, poses the model from its
    /// takes, keeps players out of its body and legs, and applies each resolved hit through the players' normal defence. Everything it
    /// is about to do is told by its body: where it looks and crouches, the shade under it in the air, the paw that glints before a
    /// blow that can be parried. No marks and no pictures of a blow before it comes (D49, N131). Halfway through it bursts out of its
    /// armour, and the light inside it lies bare.
    /// </summary>
    public sealed class MillHare : MonoBehaviour, IHittable, IBossNotice
    {
        [SerializeField] MillHareConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Vector3 _arenaCentre = new Vector3(13f, 0f, 208f);

        [Tooltip("Away from its court, on open ground: how far that reaches (m). No wall stands there, so it pushes itself off at the edge. 0: at home.")]
        [Min(0f)] [SerializeField] float _openGround;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] SkinnedMeshRenderer _body;

        [Tooltip("The plates it loses halfway through.")]
        [SerializeField] SkinnedMeshRenderer _shell;

        [Tooltip("Index of the hip-core material on the body (flashes before a kick); -1 if none.")]
        [SerializeField] int _coreMaterialIndex = -1;

        [Tooltip("The four paw bones, for keeping players out of the legs.")]
        [SerializeField] Transform[] _paws = new Transform[0];

        [Tooltip("Toon material with vertex colour, for dust and shards.")]
        [SerializeField] Material _debrisMaterial;

        [Tooltip("The paving stones it shoots.")]
        [SerializeField] Material _stoneMaterial;

        [Tooltip("The glint on the paw that is about to strike.")]
        [SerializeField] Material _glintMaterial;

        [Tooltip("The shade under it while it is in the air.")]
        [SerializeField] Material _shadeMaterial;

        [Header("HUD")]
        [SerializeField] RectTransform _bar;
        [SerializeField] RectTransform _barFill;

        /// <summary>A paw lower than this is on the ground (m).</summary>
        const float PlantedHeight = 0.55f;

        /// <summary>On open ground it pushes itself off this far inside the edge (m).</summary>
        const float RimInside = 1f;

        /// <summary>What the players' echoes leave on it circles its body so far out (m).</summary>
        const float SplintersOut = 1.5f;

        /// <summary>How quickly the body turns to a new facing (1/s).</summary>
        const float TurnSharpness = 11f;

        /// <summary>From one take into the next (s).</summary>
        const float Fade = 0.07f;

        /// <summary>How far its head turns from its body (degrees).</summary>
        const float HeadTurn = 55f;

        /// <summary>Most takes are called what the phase is.</summary>
        static readonly string[] TakeOf = System.Enum.GetNames(typeof(HarePhase));

        static readonly Color Stone = new Color(0.83f, 0.75f, 0.7f);
        static readonly Color Dust = new Color(0.66f, 0.58f, 0.6f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);
        static readonly Color PaleDust = new Color(0.9f, 0.84f, 0.8f);
        static readonly Color PaleViolet = new Color(0.86f, 0.72f, 1f);

        MillHareBrain _brain;
        Health _health;
        ClipPoser _poser;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _byTake = new Dictionary<string, AnimationClip>();
        readonly Dictionary<int, Transform> _stones = new Dictionary<int, Transform>();
        readonly List<int> _landed = new List<int>();
        readonly List<Vector2> _planted = new List<Vector2>(4);
        MaterialPropertyBlock _coreBlock;
        public Transform Eye => _head;

        Transform _head, _foreLeft, _foreRight, _hindLeft, _hindRight;
        Vector3 _shownFacing;
        float _headYaw;
        float _hitFlash;
        float _hitStop;
        float _drum = -1f;
        float _notice;
        int _returnedBy;
        bool _flopped;
        DustCloud _dust;
        DustCloud _violet;
        FallShade _shade;
        StarFlash _glint;
        StarFlash _stoneGlint;
        StarFlash _heavySign;
        float _jolt;
        HitReel _reel;
        BossShatter _shatter;
        BossProgress _progress;
        BossStrain _strain;
        Mesh _slab;

        public MillHareBrain Brain => _brain;
        public Health Health => _health;

        /// <summary>The dust of its leaps and kicks.</summary>
        public DustCloud LandingDust => _dust;
        public MillHareConfig Config => _config;
        public bool IsDefeated => _brain.Phase == HarePhase.Defeated;
        public bool IsActive => _brain.Phase != HarePhase.Dormant && !IsDefeated;

        /// <summary>The plates it starts the fight in are still on it.</summary>
        public bool HasArmour => _shell != null && _shell.enabled;

        /// <summary>It is drumming at somebody who comes near, before the fight.</summary>
        public bool IsDrumming => _drum >= 0f;

        /// <summary>It overloaded and burst after its defeat: nothing of the body is left.</summary>
        public bool HasBurst => _shatter != null && _shatter.IsGone;

        /// <summary>Hits this Hare has dealt to players (each resolved hit once), for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        public event System.Action Defeated;

        void Awake()
        {
            if (_openGround > 0f)
            {
                _config = Instantiate(_config);
                _config.ArenaRadius = _openGround;
                _config.RimRadius = _openGround - RimInside;
                _config.RimHeight = 0f;
            }

            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(new[] { _config.ShedAt });
            _brain = new MillHareBrain(_config, _arenaCentre, transform.position, transform.forward, System.Environment.TickCount);
            foreach (AnimationClip clip in _clips)
            {
                if (clip != null)
                {
                    _byTake[clip.name] = clip;
                }
            }

            Transform body = transform;
            if (_animator != null)
            {
                _poser = new ClipPoser(_animator, "Mill Hare");
                _reel = new HitReel(_animator.gameObject);
                foreach (Transform bone in _animator.GetComponentsInChildren<Transform>())
                {
                    switch (bone.name)
                    {
                        case "Body": body = bone; break;
                        case "Head": _head = bone; break;
                        case "ForePawL": _foreLeft = bone; break;
                        case "ForePawR": _foreRight = bone; break;
                        case "HindPawL": _hindLeft = bone; break;
                        case "HindPawR": _hindRight = bone; break;
                    }
                }

                PrepareZones();
            }

            _strain = BossStrain.On(body, SplintersOut, () => Players.Count);
            _coreBlock = new MaterialPropertyBlock();
            _shownFacing = _brain.Facing;
            _dust = new DustCloud(transform.parent, _debrisMaterial, PaleDust, Dust);
            _violet = new DustCloud(transform.parent, _debrisMaterial, PaleViolet, Violet, 250);
            _shade = new FallShade(_shadeMaterial, "Hare's Shade");
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _stoneGlint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _heavySign = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            UI.BrushedBar.Dress(_bar, _barFill, _config.ShedAt);
            ShowBar(false);
            Apply(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _shade?.Remove();
            if (_openGround > 0f)
            {
                Destroy(_config);
            }

            if (_slab != null)
            {
                Destroy(_slab);
            }
        }

        /// <summary>The fight starts (the arena calls this).</summary>
        public void Begin()
        {
            _drum = -1f;
            float left = _progress.Start;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, 0f, Players.Count));
            _health.Set(_health.Max * left);
            _brain.HealthLeft = left;
            _brain.Pressure = Difficulty.Pressure(Players.Count);
            _brain.Chain.Set();
            _brain.Begin();
            ShowBar(true);
            SoundPlayer.PlayCue(lib => lib.HareDig, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
        }

        /// <summary>Back to the start after a wipe: full health, in its armour, dormant at home, nothing on its way.</summary>
        public void ResetFight()
        {
            if (_shatter != null)
            {
                _shatter.Restore();
            }

            _progress.Lost(_health.Fraction);
            _strain.Clear();
            _brain.Reset();
            _health.Restore();
            _reel?.Clear();
            _hitStop = 0f;
            _jolt = 0f;
            _drum = -1f;
            _notice = 0f;
            _flopped = false;
            _shownFacing = _brain.Facing;
            if (_shell != null)
            {
                _shell.enabled = true;
            }

            ShowBar(false);
            Apply(0f);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!IsActive)
            {
                return false;
            }

            _strain.Strike(hit);
            float damage = hit.Damage * _brain.DamageShare;
            SwordSounds.Hit(hit, transform.position);
            _reel?.Hit(hit.HitStop);
            _brain.Hurt(hit.Damage, hit.AttackerIndex);
            Suffer(damage, hit.AttackerIndex, hit.DisplayColor);
            return false;
        }

        void Suffer(float damage, int attacker, Color shown)
        {
            float beforeHealth = _health.Current;
            damage = BossNumbers.Taken(damage);
            if (damage < _health.Max)
            {
                // Only a test strikes harder than that, to have it over with. The last blow takes all there is, or a hair of it would be left for good.
                float share = _brain.Bears(damage / _health.Max);
                damage = share < _brain.HealthLeft ? share * _health.Max : _health.Current;
            }

            bool defeated = _health.Damage(damage);
            StageStats.Current?.RecordDamageDone(attacker, beforeHealth - _health.Current, defeated, boss: true);
            FloatingText.Spawn(transform.position + Vector3.up * 2f, Mathf.RoundToInt(damage).ToString(), shown);
            _hitFlash = 0.12f;
            _brain.HealthLeft = _health.Fraction;
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Defeat();
                _strain.Clear();
                if (_animator != null)
                {
                    _shatter = BossShatter.Play(_animator.gameObject, _debrisMaterial, Stone, Brass, _config.BurstTime);
                }

                Defeated?.Invoke();
            }

            UpdateBar();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = BossNumbers.Clock(_reel != null ? _reel.Tick(Time.deltaTime) : Time.deltaTime, _brain.Tell);
            if (_hitStop > 0f)
            {
                // Its own blow connecting stops it for a moment, mid-pose.
                _hitStop -= Time.deltaTime;
                return;
            }

            _targets.Clear();
            _brain.Watch.Charging.Clear();
            IReadOnlyList<PlayerController> players = Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] == null)
                {
                    continue;
                }

                _targets.Add(new BossTarget(i, players[i].transform.position, !players[i].IsDead, players[i].IsPlunging, players[i].IsDrinkingFlask));
                if (players[i].IsCharging)
                {
                    _brain.Watch.Charging.Add(i);
                }
            }

            HarePhase before = _brain.Phase;
            if (_strain.IsDue && _brain.StrainOpens())
            {
                _strain.Spend();
            }

            foreach (HareEvent hareEvent in _brain.Tick(dt, _targets))
            {
                Show(hareEvent);
                Strike(hareEvent, players);
                if (IsDefeated)
                {
                    // Its own stone was the last blow.
                    break;
                }
            }

            _brain.ReckonBlow(_targets);
            if (_brain.Phase != before)
            {
                ShowStart(before);
            }

            bool belly = _brain.Phase == HarePhase.BackKick && _brain.PhaseTime >= MillHareBrain.KickFlop || _brain.Phase == HarePhase.Splat;
            if (belly && !_flopped)
            {
                CameraShake.Add(0.5f);
                _dust.Ring(_brain.Position, 1.6f, 22, 0.6f);
            }

            _flopped = belly;
            Notice(dt);
            Apply(dt);
        }

        /// <summary>After every player has moved this frame: nobody ends it inside the Hare.</summary>
        void LateUpdate()
        {
            ShowZones();
            if (GamePause.IsPaused || HasBurst || _brain.Height > 0.4f || Time.deltaTime <= 0f)
            {
                return;
            }

            _planted.Clear();
            foreach (Transform paw in _paws)
            {
                if (paw != null && paw.position.y - transform.position.y < PlantedHeight)
                {
                    Vector3 local = transform.InverseTransformPoint(paw.position);
                    _planted.Add(new Vector2(local.x, local.z));
                }
            }

            foreach (PlayerController player in Players)
            {
                if (player == null || player.IsDead || player.transform.position.y - transform.position.y > _config.BodyHeight)
                {
                    continue;
                }

                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                Vector2 push = HareBody.PushOut(new Vector2(local.x, local.z), player.BodyRadius, _config, _planted);
                if (push.sqrMagnitude > 1e-8f)
                {
                    push = Vector2.ClampMagnitude(push, _config.ShoveSpeed * Time.deltaTime);
                    player.Shove(transform.TransformDirection(new Vector3(push.x, 0f, push.y)));
                }
            }
        }

        IReadOnlyList<PlayerController> Players =>
            _joinManager != null ? _joinManager.Players : (IReadOnlyList<PlayerController>)System.Array.Empty<PlayerController>();

        // ---- Its blows ------------------------------------------------------------------------------------------------------

        void Strike(in HareEvent hareEvent, IReadOnlyList<PlayerController> players)
        {
            if (hareEvent.Kind == HareEventKind.StoneHome)
            {
                Suffer(_config.StoneReturnDamage, _returnedBy, Brass);
                return;
            }

            foreach (int id in hareEvent.Hits)
            {
                if (id < 0 || id >= players.Count || players[id] == null || players[id].IsDead)
                {
                    continue;
                }

                HitsDealt++;
                if (hareEvent.Kind != HareEventKind.StoneHit)
                {
                    _hitStop = _config.ImpactHitStop;
                }

                players[id].ReceiveHit(Blow(hareEvent, id, players[id].transform.position));
            }
        }

        IncomingHit Blow(HareEvent hareEvent, int id, Vector3 at)
        {
            Vector3 away = at - hareEvent.Centre;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : _brain.Facing;
            switch (hareEvent.Kind)
            {
                case HareEventKind.Kick:
                    return new IncomingHit(BossNumbers.Dealt(_config.KickDamage), -_brain.Facing, _config.KickKnockback, true, Parried, throws: true);
                case HareEventKind.Jab:
                    return new IncomingHit(BossNumbers.Dealt(_config.JabDamage), away, _config.JabKnockback, true, Parried);
                case HareEventKind.Haymaker:
                    return new IncomingHit(BossNumbers.Dealt(_config.HaymakerDamage), away, _config.HaymakerKnockback, true, Parried, throws: true);
                case HareEventKind.Sweep:
                    return new IncomingHit(BossNumbers.Dealt(_config.SweepDamage), away, _config.SweepKnockback, true, Parried, throws: true);
                case HareEventKind.Dive:
                    return new IncomingHit(BossNumbers.Dealt(_config.DiveDamage), _brain.Facing, _config.DiveKnockback, throws: true);
                case HareEventKind.StoneHit:
                    int stone = hareEvent.Stone;
                    return new IncomingHit(BossNumbers.Dealt(_config.StoneDamage), WayOf(stone, away), _config.JabKnockback, true, () =>
                    {
                        _returnedBy = id;
                        _brain.ParriedStone(stone);
                    });
                case HareEventKind.Slam:
                    return new IncomingHit(BossNumbers.Dealt(_config.SlamDamage), away, _config.LandingKnockback, throws: true);
                case HareEventKind.Shed:
                    return new IncomingHit(BossNumbers.Dealt(_config.ShedDamage), away, _config.LandingKnockback, throws: true);
                default:
                    bool big = _brain.Leaping == HareLeap.Big;
                    return new IncomingHit(BossNumbers.Dealt(big ? _config.LandingDamage : _config.SmallDamage), away, _config.LandingKnockback, throws: big);
            }
        }

        void Parried()
        {
            if (!_brain.Parried())
            {
                // Stopped, and no more: it goes through the limb, and the Hare goes on.
                _jolt = 1f;
                Vector3 way = _brain.Phase == HarePhase.BackKick ? -_brain.Facing : _brain.Facing;
                Chips(_brain.Position + way * 1.3f + Vector3.up * 0.8f, Vector3.up - way, Brass, Color.white, 6, 4.5f, 0.12f);
            }
        }

        Vector3 WayOf(int stone, Vector3 otherwise)
        {
            foreach (MillHareStone one in _brain.Flying)
            {
                if (one.Id == stone)
                {
                    return one.Velocity.normalized;
                }
            }

            return otherwise;
        }

        // ---- Presentation ---------------------------------------------------------------------------------------------------

        void Chips(Vector3 position, Vector3 direction, Color from, Color to, int count, float speed, float size, bool settle = false)
        {
            ShardBurst.Spawn(_debrisMaterial, position + Vector3.up * 0.15f, direction, from, to, count, speed, size, settle);
        }

        /// <summary>What everybody sees and hears of a blow.</summary>
        void Show(in HareEvent hareEvent)
        {
            Vector3 at = hareEvent.Centre;
            switch (hareEvent.Kind)
            {
                case HareEventKind.Landing:
                    bool big = _brain.Leaping == HareLeap.Big;
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: big ? 0.95f : 0.7f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                    CameraShake.Add(big ? 0.7f : 0.3f);
                    Chips(at, Vector3.up, Dust, Stone, big ? 16 : 7, 6f, 0.2f);
                    _dust.Ring(at, big ? _config.LandingRadius : _config.SmallRadius, big ? 56 : 26, big ? 0.85f : 0.6f);
                    break;
                case HareEventKind.Slam:
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.95f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                    CameraShake.Add(0.6f);
                    Chips(at, Vector3.up, Dust, Stone, 14, 6f, 0.2f);
                    _dust.Ring(at, _config.SlamRadius, 44, 0.8f);
                    break;
                case HareEventKind.Kick:
                    SoundPlayer.PlayCue(lib => lib.HareKick, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: at);
                    CameraShake.Add(0.35f);
                    _dust.Fan(at, -_brain.Facing, _config.KickHalfAngle, _config.KickRange, 40, 0.75f);
                    break;
                case HareEventKind.Jab:
                    BossSounds.Do(lib => lib.HareKick, at, 0.7f, 1.3f);
                    break;
                case HareEventKind.Haymaker:
                    BossSounds.Do(lib => lib.HareKick, at, 1f, 0.8f);
                    CameraShake.Add(0.45f);
                    _dust.Fan(at, _brain.Facing, _config.HaymakerHalfAngle, _config.HaymakerRange, 34, 0.7f);
                    break;
                case HareEventKind.Sweep:
                    if (_brain.PhaseTime < MillHareBrain.SweepStart + 0.06f)
                    {
                        BossSounds.Do(lib => lib.WoodLash, at, 0.95f, 0.85f);
                        CameraShake.Add(0.25f);
                    }

                    break;
                case HareEventKind.StonesOut:
                    SoundPlayer.PlayCue(lib => lib.HareKick, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: at);
                    CameraShake.Add(0.3f);
                    Chips(at, Vector3.up - _brain.Facing, Dust, Stone, 12, 6f, 0.18f);
                    _dust.Fan(at, -_brain.Facing, 40f, 2.6f, 26, 0.7f);
                    break;
                case HareEventKind.StoneHit:
                case HareEventKind.StoneBroke:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.08f, cooldown: 0.04f, worldPos: at);
                    Chips(at, Vector3.up, Stone, Dust, 8, 5f, 0.18f);
                    break;
                case HareEventKind.StoneHome:
                    SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
                    CameraShake.Add(0.4f);
                    Chips(at, Vector3.up, Stone, Brass, 14, 6f, 0.2f);
                    break;
                case HareEventKind.Drum:
                    Drummed(1f);
                    break;
                case HareEventKind.Shed:
                    LoseArmour();
                    break;
            }
        }

        /// <summary>Its hind foot has struck the ground.</summary>
        void Drummed(float strength)
        {
            Vector3 foot = _hindRight != null ? _hindRight.position : transform.position - transform.forward;
            foot.y = transform.position.y;
            SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.6f * strength, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: foot);
            CameraShake.Add(0.22f * strength);
            _dust.Ring(foot, 0.9f, 14, 0.5f);
        }

        /// <summary>The plates fly off and lie round it; what is left is dark wood with the light bare on its back.</summary>
        void LoseArmour()
        {
            if (_shell != null)
            {
                _shell.enabled = false;
            }

            SoundPlayer.PlayCue(lib => lib.ShellShatter, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position);
            CameraShake.Add(1f);
            Vector3 back = _brain.Position + Vector3.up * 1.1f;
            Chips(back, Vector3.up, Stone, Color.white, 42, 7.5f, 0.5f, settle: true);
            Chips(back, Vector3.up, Brass, Brass, 10, 7f, 0.3f, settle: true);
            Chips(back, Vector3.up, Violet, PaleViolet, 20, 8f, 0.2f);
            _violet.Ring(_brain.Position, _config.ShedRadius, 52, 0.8f);
        }

        /// <summary>A new phase has begun this frame.</summary>
        void ShowStart(HarePhase before)
        {
            Vector3 hind = _brain.Position - _brain.Facing * 1.1f;
            switch (_brain.Phase)
            {
                case HarePhase.Tell:
                case HarePhase.Stones:
                case HarePhase.BackKick:
                    BossSounds.Warn(lib => lib.HareDig, hind, 0.8f);
                    break;
                case HarePhase.Haymaker:
                    BossSounds.Warn(lib => lib.HareTell, hind, 1f, 0.8f);
                    break;
                case HarePhase.Box:
                case HarePhase.Perch:
                case HarePhase.Sweep:
                    BossSounds.Warn(lib => lib.HareTell, hind);
                    break;
                case HarePhase.Leap:
                case HarePhase.Hop:
                    _dust.Scuff(hind, 0.7f, _brain.Phase == HarePhase.Hop ? 6 : 16, 0.5f);
                    break;
                case HarePhase.Dive:
                    BossSounds.Do(lib => lib.HareDig, hind, 1f, 0.75f);
                    Chips(_brain.Position, Vector3.up - _brain.Facing, Stone, Dust, 14, 6f, 0.22f);
                    break;
                case HarePhase.Reel when before == HarePhase.Haymaker:
                    // All that weight comes back at it: this parry is worth waiting for.
                    CameraShake.Add(0.8f);
                    Chips(_brain.Position + Vector3.up, Vector3.up, Brass, Color.white, 18, 7f, 0.2f);
                    _dust.Ring(_brain.Position, 2f, 30, 0.7f);
                    break;
                case HarePhase.Reel:
                    CameraShake.Add(0.4f);
                    break;
            }
        }

        /// <summary>Before the fight: it has seen whoever comes over the hill, and drums at them.</summary>
        void Notice(float dt)
        {
            if (_brain.Phase != HarePhase.Dormant)
            {
                return;
            }

            _notice -= dt;
            if (_drum < 0f)
            {
                if (_notice <= 0f && Nearest(_config.NoticeDistance, out _))
                {
                    _drum = 0f;
                    _notice = _config.NoticeAgain;
                }

                return;
            }

            float before = _drum;
            _drum += dt;
            foreach (float moment in MillHareBrain.ThumpDrums)
            {
                if (before < moment && _drum >= moment)
                {
                    Drummed(0.6f);
                }
            }

            if (_drum >= MillHareBrain.ThumpTime)
            {
                _drum = -1f;
            }
        }

        bool Nearest(float within, out Vector3 at)
        {
            at = default;
            float best = within * within;
            foreach (BossTarget player in _targets)
            {
                float away = (player.Position - transform.position).sqrMagnitude;
                if (player.Alive && away < best)
                {
                    best = away;
                    at = player.Position;
                }
            }

            return best < within * within;
        }

        void Apply(float dt)
        {
            // It turns its body to a new target instead of snapping round.
            HarePhase phase = _brain.Phase;
            _shownFacing = Vector3.Slerp(_shownFacing, _brain.Facing, 1f - Mathf.Exp(-TurnSharpness * dt));
            _shownFacing.y = 0f;
            if (_shownFacing.sqrMagnitude < 0.01f || phase == HarePhase.Leap || phase == HarePhase.Dive || phase == HarePhase.Sweep || phase == HarePhase.Reel)
            {
                _shownFacing = _brain.Facing;
            }

            _jolt = Mathf.MoveTowards(_jolt, 0f, dt * 4.5f);
            float jolt = _jolt * _jolt, sway = _brain.IsDizzy ? 9f * Mathf.Sin((_brain.PhaseTime - MillHareBrain.SweepEnd) * 8f) * Mathf.Clamp01(1f - _brain.Share + 0.3f) : 0f;
            transform.SetPositionAndRotation(_brain.Position + Vector3.up * _brain.Height,
                Quaternion.AngleAxis(_brain.Spin, Vector3.up) * Quaternion.LookRotation(_shownFacing, Vector3.up) * Quaternion.Euler((phase == HarePhase.BackKick ? 11f : -11f) * jolt, 0f, sway));
            PoseModel(dt);
            TurnHead(dt);
            ShowShade(dt);
            ShowStones();
            ShowDust(dt);
            _hitFlash = Mathf.Max(0f, _hitFlash - dt);
            bool kicks = phase == HarePhase.BackKick && _brain.NextBlow > 0f || phase == HarePhase.Perch || phase == HarePhase.Shed && _brain.PhaseTime < MillHareBrain.ShedBurst;
            FlashCores(kicks || _hitFlash > 0f || IsDefeated);
            ShowGlints();
        }

        void PoseModel(float dt)
        {
            if (_poser == null)
            {
                return;
            }

            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case HarePhase.Dormant when _drum >= 0f:
                    Pose("Thump", _drum, dt, 0.15f);
                    break;
                case HarePhase.Dormant:
                    Loop("Idle", Time.time, dt);
                    break;
                case HarePhase.Rouse:
                    Pose("Thump", t, dt, 0.15f);
                    break;
                case HarePhase.Idle:
                    Loop(_brain.IsBare ? "IdleBare" : "Idle", Time.time, dt);
                    break;
                case HarePhase.Tell:
                case HarePhase.Leap:
                case HarePhase.Hop:
                case HarePhase.Perch:
                case HarePhase.Reel:
                    Stretch(TakeOf[(int)_brain.Phase], dt);
                    break;
                case HarePhase.Recover when _brain.Leaping == HareLeap.Big:
                    Stretch("Recover", dt);
                    break;
                case HarePhase.Recover:
                    Pose("Recover", t, dt);
                    break;
                case HarePhase.Box:
                    Pose(_brain.IsBare ? "BoxLong" : "Box", t, dt);
                    break;
                case HarePhase.Sweep when t > MillHareBrain.SweepTime:
                    Loop(_brain.IsBare ? "IdleBare" : "Idle", Time.time, dt);
                    break;
                case HarePhase.Splat:
                    Pose("BackKick", MillHareBrain.KickFlop + t, dt);
                    break;
                case HarePhase.Defeated:
                    Pose("Defeat", t, dt);
                    break;
                default:
                    Pose(TakeOf[(int)_brain.Phase], t, dt);
                    break;
            }
        }

        AnimationClip Take(string name) => _byTake.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(string take, float time, float dt, float fade = Fade) => _poser.Pose(Take(take), time, fade, dt);

        void Loop(string take, float clock, float dt)
        {
            AnimationClip clip = Take(take);
            _poser.Pose(clip, clip != null ? clock % clip.length : 0f, 0.12f, dt);
        }

        /// <summary>The whole take over the whole phase, however long that is.</summary>
        void Stretch(string take, float dt)
        {
            AnimationClip clip = Take(take);
            _poser.Pose(clip, clip != null ? _brain.Share * clip.length : 0f, Fade, dt);
        }

        /// <summary>Its eyes are where it is going: on its way to a leap, on the place it will land. Otherwise on whoever it is after.</summary>
        void TurnHead(float dt)
        {
            if (_head == null)
            {
                return;
            }

            Vector3 at = default;
            bool looks = false;
            switch (_brain.Phase)
            {
                case HarePhase.Dormant:
                    looks = Nearest(_config.NoticeDistance, out at);
                    break;
                case HarePhase.Tell:
                case HarePhase.Leap:
                    at = _brain.LandsAt;
                    looks = true;
                    break;
                case HarePhase.Idle:
                case HarePhase.Hop:
                case HarePhase.Perch:
                case HarePhase.Box:
                case HarePhase.Haymaker:
                    foreach (BossTarget player in _targets)
                    {
                        if (player.Alive && player.Id == _brain.TargetId)
                        {
                            at = player.Position;
                            looks = true;
                        }
                    }

                    break;
            }

            Vector3 way = at - transform.position;
            way.y = 0f;
            float yaw = looks && way.sqrMagnitude > 0.5f ? Mathf.Clamp(Vector3.SignedAngle(transform.forward, way, Vector3.up), -HeadTurn, HeadTurn) : 0f;
            _headYaw = Mathf.Lerp(_headYaw, yaw, 1f - Mathf.Exp(-12f * dt));
            _head.Rotate(Vector3.up, _headYaw, Space.World);
        }

        /// <summary>In the air its own shade travels under it, and grows to what it will strike as it comes down.</summary>
        void ShowShade(float dt)
        {
            if (_brain.Phase != HarePhase.Leap || _brain.Leaping == HareLeap.Rim)
            {
                _shade.Hide();
                return;
            }

            float share = _brain.Share;
            float reach = _brain.Leaping == HareLeap.Big ? _config.LandingRadius : _config.SmallRadius;
            _shade.Lay(_brain.Position + Vector3.up * 1.2f, 3f, Mathf.Lerp(0.8f, reach, share * share));
            if (share > 0.6f)
            {
                // The air it pushes ahead of it.
                _dust.Gust(_brain.LandsAt, reach, share, dt);
            }
        }

        void ShowDust(float dt)
        {
            Vector3 hind = _brain.Position - _brain.Facing * 1.1f;
            bool scrapes = _brain.Phase == HarePhase.BackKick && _brain.PhaseTime < MillHareBrain.KickAt || _brain.Phase == HarePhase.Stones && _brain.PhaseTime < MillHareBrain.StonesAt
                || _brain.Phase == HarePhase.Tell && _brain.Leaping == HareLeap.Big;
            if (scrapes && Random.value < dt * 26f)
            {
                // The hind feet scrape before they fly out.
                Vector3 side = Vector3.Cross(Vector3.up, _brain.Facing);
                _dust.Throw(hind, hind - _brain.Facing * Random.Range(0.5f, 1.4f) + side * Random.Range(-0.8f, 0.8f) + Vector3.up * 0.2f, 0.32f, 0.5f);
            }

            if (_brain.Phase == HarePhase.Sweep && _brain.Spin != 0f && _brain.PhaseTime < MillHareBrain.SweepEnd)
            {
                // What its legs drag over the ground.
                Vector3 legs = _brain.Position - transform.forward * (_config.SweepRange - 0.5f);
                _dust.Scuff(legs, 0.4f, 2, 0.55f);
            }

            if (_brain.IsBare && IsActive && _hindLeft != null && _hindRight != null && Random.value < dt * 9f)
            {
                Vector3 from = Random.value < 0.5f ? _hindLeft.position : _hindRight.position;
                _violet.Throw(from, from + Random.insideUnitSphere * 0.4f + Vector3.up * 0.5f, 0.22f, 0.5f);
            }
        }

        void ShowGlints()
        {
            if (_hindLeft != null && _hindRight != null && _foreLeft != null && _foreRight != null)
            {
                Vector3 tip = (_hindLeft.position + _hindRight.position) * 0.5f;
                if (_brain.Phase == HarePhase.Box)
                {
                    tip = _brain.NextJab % 2 == 0 ? _foreLeft.position : _foreRight.position;
                }
                else if (_brain.Phase == HarePhase.Haymaker)
                {
                    tip = _foreRight.position;
                }

                ParryCue.Show(_glint, tip, BossNumbers.RealTime(_brain.NextBlow, _brain.Tell), _config.ParryCueTime);

                // Feet first out of the air or off the wall; both fists; and the plates off its back.
                Vector3 weight = _brain.Phase == HarePhase.Box ? (_foreLeft.position + _foreRight.position) * 0.5f
                    : _brain.Phase == HarePhase.Shed ? _brain.Position + Vector3.up * 1.4f
                    : (_hindLeft.position + _hindRight.position) * 0.5f;
                ParryCue.ShowHeavy(_heavySign, weight, BossNumbers.RealTime(IsDefeated ? 0f : _brain.NextHeavy, _brain.Tell));
            }

            // Of a volley only the stone that is next to reach somebody glints.
            float soonest = 0f;
            Vector3 at = default;
            foreach (MillHareStone stone in _brain.Flying)
            {
                foreach (BossTarget player in _targets)
                {
                    Vector3 to = player.Position - stone.Position;
                    to.y = 0f;
                    Vector3 way = stone.Velocity.normalized;
                    float along = Vector3.Dot(to, way);
                    if (stone.Returned || !player.Alive || along <= 0f || (to - way * along).magnitude > 1f)
                    {
                        continue;
                    }

                    float time = along / _config.StoneSpeed;
                    if (soonest <= 0f || time < soonest)
                    {
                        soonest = time;
                        at = stone.Position;
                    }
                }
            }

            ParryCue.Show(_stoneGlint, at, BossNumbers.RealTime(soonest, _brain.Tell), _config.ParryCueTime);
        }

        /// <summary>One slab for every stone in the air.</summary>
        void ShowStones()
        {
            _landed.Clear();
            _landed.AddRange(_stones.Keys);
            foreach (MillHareStone stone in _brain.Flying)
            {
                _landed.Remove(stone.Id);
                if (!_stones.TryGetValue(stone.Id, out Transform slab))
                {
                    _stones[stone.Id] = slab = Slab();
                }

                slab.position = stone.Position;
                slab.rotation = Quaternion.LookRotation(stone.Velocity) * Quaternion.Euler(Time.time * 620f, stone.Id * 47f, 0f);
            }

            foreach (int gone in _landed)
            {
                Destroy(_stones[gone].gameObject);
                _stones.Remove(gone);
            }
        }

        Transform Slab()
        {
            if (_slab == null)
            {
                _slab = MakeSlab();
            }

            var slab = new GameObject("Paving Stone");
            slab.transform.SetParent(transform.parent, false);
            slab.AddComponent<MeshFilter>().sharedMesh = _slab;
            slab.AddComponent<MeshRenderer>().sharedMaterial = _stoneMaterial;
            return slab.transform;
        }

        /// <summary>A flat stone with six uneven sides and flat faces.</summary>
        static Mesh MakeSlab()
        {
            float[] reach = { 0.46f, 0.38f, 0.5f, 0.42f, 0.47f, 0.36f };
            var corners = new List<Vector3>();
            var faces = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                corners.Add(a);
                corners.Add(b);
                corners.Add(c);
                faces.Add(corners.Count - 3);
                faces.Add(corners.Count - 2);
                faces.Add(corners.Count - 1);
            }

            for (int i = 0; i < reach.Length; i++)
            {
                int next = (i + 1) % reach.Length;
                float a = i * Mathf.PI / 3f, b = next * Mathf.PI / 3f;
                Vector3 one = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach[i], two = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * reach[next];
                Vector3 up = Vector3.up * 0.13f;
                Face(up, two * 0.88f + up, one * 0.88f + up);
                Face(-up, one - up, two - up);
                Face(one - up, one * 0.88f + up, two * 0.88f + up);
                Face(one - up, two * 0.88f + up, two - up);
            }

            var mesh = new Mesh { name = "Paving Stone", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(corners);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void FlashCores(bool on)
        {
            if (_body == null || _coreMaterialIndex < 0)
            {
                return;
            }

            if (!on)
            {
                // Nothing of its own: the core shows what the rest of the body does.
                _body.SetPropertyBlock(null, _coreMaterialIndex);
                return;
            }

            _coreBlock.Clear();
            float glow = 0.6f + 0.4f * Mathf.Sin(Time.time * 30f);
            _coreBlock.SetColor("_BaseColor", Color.Lerp(new Color(0.7f, 0.28f, 1f), Color.white, glow));
            _coreBlock.SetColor("_EmissionColor", new Color(0.8f, 0.4f, 1f) * (2f * glow));
            _body.SetPropertyBlock(_coreBlock, _coreMaterialIndex);
        }

        void ShowBar(bool show)
        {
            if (_bar != null)
            {
                _bar.gameObject.SetActive(show);
            }

            UpdateBar();
        }

        void UpdateBar()
        {
            if (_barFill != null && _health != null)
            {
                _barFill.anchorMax = new Vector2(Mathf.Clamp01(_health.Fraction), 1f);
            }

            if (_bar != null && IsDefeated)
            {
                _bar.gameObject.SetActive(false);
            }
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _coreLeft, _coreRight;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet, core: 0.34f);
            _coreLeft = _zones.Weak("core_l", "HindL", new Vector3(-0.92f, 1.42f, -0.94f), 1.15f);
            _coreRight = _zones.Weak("core_r", "HindR", new Vector3(0.92f, 1.42f, -0.94f), 1.15f);
        }

        void ShowZones()
        {
            if (_zones == null)
            {
                return;
            }

            bool there = IsActive && !HasBurst;
            _coreLeft.Kind = _coreRight.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _coreLeft.Wide = _coreRight.Wide = there && _brain.IsOpen;
            _zones.Tick(_health.Fraction, Players);
        }
    }
}
