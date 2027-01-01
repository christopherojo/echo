using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Kiln Pangolin in the scene: runs the <see cref="PangolinBrain"/>, poses the model from its clips, shows the ball in its
    /// place while it is rolled up, and hits through the players' normal defence. Nothing is drawn on the ground to show where it
    /// will strike (D49): the ball digs in, or spins on the spot, before it comes on, and glows when the next parry will burst it; blades rattle before they fly home, and a thread of metal falls
    /// where the furnace is about to pour. Its echoes are made of violet light (<see cref="PangolinEchoView"/>). The rows on its back are bare as long as their blades are gone, and push out again, glowing,
    /// when it grows them. Beaten, it falls on its side and bursts.
    /// </summary>
    public sealed class KilnPangolin : MonoBehaviour, IHittable, IBossNotice
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] PangolinConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Called away from its own ground: no piece of the crown falls.")]
        [SerializeField] bool _isGuest;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 16.7f;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Collider _touchable;

        [Tooltip("The six rows of blades on its back, from the front, and its right and left claws.")]
        [SerializeField] Transform[] _rows = new Transform[0];
        [SerializeField] Transform[] _claws = new Transform[0];

        [Tooltip("It, rolled up: a child whose axis lies along X, and what of it swords touch.")]
        [SerializeField] Transform _ball;
        [SerializeField] Collider _ballTouchable;

        [Tooltip("One of its blades, its point along Z. A template, inactive.")]
        [SerializeField] PangolinBlade _blade;

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] Material _molten;

        [Tooltip("A stream of metal two metres high, for the furnace.")]
        [SerializeField] Transform _stream;
        [SerializeField] BossBar _bar;

        /// <summary>The ground speed its walk was drawn for (m/s).</summary>
        const float WalkClip = 1.45f;

        /// <summary>It is down this long after the last blow, and the crown's piece shows so much later (s).</summary>
        const float FallTime = 2.7f, PieceAfter = 0.4f;

        /// <summary>How long it takes to unroll in its clip (s); shut for a shorter time, the clip runs faster.</summary>
        const float UncurlClip = 40 / 30f;

        /// <summary>After a parry that only stops a claw it holds still this long (s).</summary>
        const float JoltTime = 0.07f;

        /// <summary>What the players' echoes leave on it circles it this far out (m): clear of its body and of the ball.</summary>
        const float StrainRadius = 2.3f;

        /// <summary>Its rows shrink and grow this fast (rows a second).</summary>
        const float RowSpeed = 9f;

        /// <summary>The stream falls from this high above the court (m); a thread is so much thinner.</summary>
        const float StreamTop = 34f, Thread = 0.16f, StreamWidth = 1.5f;

        static readonly Color Ivory = new Color(0.95f, 0.9f, 0.82f);
        static readonly Color Dust = new Color(0.78f, 0.68f, 0.7f);
        static readonly Color DustShade = new Color(0.5f, 0.4f, 0.5f);
        static readonly Color Violet = new Color(0.68f, 0.42f, 1f);
        static readonly Color Heat = new Color(1f, 0.52f, 0.14f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<PangolinBlade> _shown = new List<PangolinBlade>();
        readonly List<MoltenPool> _trail = new List<MoltenPool>();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        PangolinBrain _brain;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _dust;
        StarFlash _glint, _heavy;
        MoltenPool _pool;
        Renderer[] _body;
        Renderer[] _ballRenderers;
        MaterialPropertyBlock _block;
        float _floor;
        float _stride;
        float _puff;
        PangolinPhase _heard;
        int _heardSwipe = -1;
        bool _heardTail;
        float _turned;
        float _ballFlash;
        float _streamWidth;
        bool _rang;
        bool _counted;
        BossCrownDrop _crownDrop;
        BossShatter _shatter;
        float _bareRows;
        Vector3 _rangAt, _rangWay;
        PangolinEchoView _echoes;
        BossStrain _strain;
        bool _heardHold;

        public PangolinBrain Brain => _brain;
        public PangolinConfig Config => _config;
        public Health Health => _health;
        public float Floor => _floor;
        public Vector2 Middle => _middle;
        public float Radius => _radius;
        public bool IsFolded => _brain.Phase == PangolinPhase.Folded;
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;
        public bool IsPouring => _pool != null;

        /// <summary>Its head: whoever films it can see from here whom it looks at.</summary>
        public Transform Eye { get; private set; }

        /// <summary>How many of its echoes can be seen now, balls and bodies, for tests.</summary>
        public int EchoesShown => _echoes.Shown;

        /// <summary>Players it has caught, itself or its blades, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>What happened in this frame, for its court.</summary>
        public event System.Action<PangolinEvent> Happened;

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new PangolinBrain(_config, new RamCourt(_middle, _radius, new Vector2[0], new float[0], new float[0]), Random.Range(1, int.MaxValue));
            _brain.Blades.Floor = _floor;
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            Eye = Bone("head");
            _strain = BossStrain.On(Bone("mid"), StrainRadius, () => _joinManager.Players.Count);

            // Its echoes are copies of it, so they are made before anything is added to it.
            _ball.gameObject.SetActive(true);
            _echoes = new PangolinEchoView(transform.parent, _animator.gameObject, _ball, _blade.gameObject, _config.BallRadius, _glintMaterial, Clip("Wake"), Clip("Curl"), _strain);
            _poser = new ClipPoser(_animator, "Kiln Pangolin");
            _reel = new HitReel(_animator.gameObject, white: 0.35f);
            PrepareZones();
            _dust = new DustCloud(transform.parent, _debrisMaterial, Dust, DustShade, 900);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            _body = _animator.GetComponentsInChildren<Renderer>(true);
            _ballRenderers = _ball.GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _blade.gameObject.SetActive(false);
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _echoes?.Destroy();
            if (_strain != null)
            {
                Destroy(_strain.gameObject);
            }
        }

        /// <summary>One of its bones; itself if the model has none of that name.</summary>
        Transform Bone(string name)
        {
            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == name)
                {
                    return bone;
                }
            }

            return transform;
        }

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            _brain.Together = Difficulty.Together(players);
            _brain.Pressure = Difficulty.Pressure(players);
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.HealthLeft = left;
            _brain.Chain.Set();
            _brain.Tricks = BossChain.Singly ? 0f : Difficulty.BossTricks;
            _brain.Begin();
            _bar.Show(_health.Fraction);
        }

        /// <summary>It fell long ago: only its piece of the crown is still there, unless somebody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Fold();
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(new Vector3(_middle.x, _floor, _middle.y), _joinManager.Players, "Kiln Pangolin", shardNumber: 6);
            }

            gameObject.SetActive(false);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _echoes.Clear();
            _strain.Clear();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reel.Clear();
            Quench();
            if (_shatter != null)
            {
                _shatter.Restore();
            }

            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            _bar.Hide();
            _bareRows = 0f;
            Present(0f);
        }

        /// <summary>The fire goes out.</summary>
        void Quench()
        {
            if (_pool != null)
            {
                _pool.Cool();
                _pool = null;
            }

            foreach (MoltenPool patch in _trail)
            {
                if (patch != null)
                {
                    patch.Cool();
                }
            }

            _trail.Clear();
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.IsThere)
            {
                return false;
            }

            // No sword gets through its plates as an echo does: whatever they turn, its splinters stay in them (N427), on the ball as well.
            _strain.Strike(hit);
            bool fromAbove = hit.Kind == AttackKind.AerialHeavy, rolls = _brain.Phase == PangolinPhase.Roll;
            Vector3 at = transform.position + Vector3.up * (fromAbove ? 2.9f : 1.6f) - hit.Direction * 1.2f;
            if (rolls && hit.IsHeavy && !fromAbove && _brain.SendBack(new Vector2(hit.Direction.x, hit.Direction.z)))
            {
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: at);
                _reel.Hit(hit.HitStop);
                _ballFlash = 1f;
                ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.4f, Gold, Color.white, 18, 7f, 0.16f);
                return false;
            }

            float damage = hit.Damage * _brain.Share(fromAbove), taken = _brain.Takes(BossNumbers.Taken(damage), _health.Current, _health.Max);
            if (taken <= 0f)
            {
                _rang = true;
                _rangAt = at;
                _rangWay = hit.Direction;
                return false;
            }

            _counted = true;
            float beforeHealth = _health.Current;
            bool folded = _health.Damage(taken);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, folded, boss: true);
            SwordSounds.Hit(hit, at);
            _brain.Hurt(damage, hit.AttackerIndex);
            _brain.HealthLeft = _health.Fraction;
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.4f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up, Ivory, _brain.IsOpen ? Violet : Gold, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Fold();
                _echoes.Break();
                _strain.Clear();
                Quench();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2f, Vector3.up, Violet, Color.white, 44, 9f, 0.28f);
                _shatter = BossShatter.Play(_animator.gameObject, _debrisMaterial, Gold, DustShade, FallTime);
                if (!_isGuest)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Kiln Pangolin", shardNumber: 6, delay: FallTime + PieceAfter, debrisMaterial: _debrisMaterial);
                }
            }

            return false;
        }

        /// <summary>One ring for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
        void ShowRing()
        {
            if (_rang && !_counted)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _rangAt);
                _zones.Ring(_rangAt, _rangWay);
            }

            _rang = _counted = false;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            ShowRing();
            if (_strain.IsDue && _brain.GiveWay())
            {
                _strain.Spend();
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float dt = BossNumbers.Clock(_reel.Tick(Time.deltaTime), _brain.Tell);
            foreach (PangolinHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (PangolinEvent one in _brain.Events)
            {
                Show(one, players);
                Happened?.Invoke(one);
            }

            _echoes.Show(_brain, _targets, _floor, dt, _config.ParryCueTime);
            Hear();
            _ballFlash = Mathf.MoveTowards(_ballFlash, 0f, Time.deltaTime * 7f);
            Present(dt);
            Stir(dt);
            KeepClear(players);
        }

        void Strike(PlayerController player, PangolinHit hit)
        {
            HitsDealt++;
            float share = BossNumbers.Dealt(_brain.Together ? 1f : _config.AloneDamage);
            var push = new Vector3(hit.Push.x, 0f, hit.Push.y);
            switch (hit.Blow)
            {
                case PangolinBlow.Roll:
                    // Off it goes, to the side they look at.
                    Vector3 facing = player.transform.forward;
                    player.ReceiveHit(new IncomingHit(_config.RollDamage * share, push, _config.RollKnockback, parryable: true, parried: () => TurnAside(new Vector2(facing.x, facing.z)), throws: true));
                    break;
                case PangolinBlow.Land:
                    player.ReceiveHit(new IncomingHit(_config.LeapDamage * share, push, _config.LeapKnockback, throws: true));
                    break;
                case PangolinBlow.Rake:
                    player.ReceiveHit(new IncomingHit(_config.RakeDamage * share, push, _config.RakeKnockback, parryable: true, parried: ParriedClaw, throws: true));
                    break;
                case PangolinBlow.Whip:
                    player.ReceiveHit(new IncomingHit(_config.TailDamage * share, push, _config.TailKnockback, throws: true));
                    break;
                case PangolinBlow.Blade:
                    int blade = hit.Blade;
                    player.ReceiveHit(new IncomingHit(_config.BladeDamage * share, push, _config.BladeKnockback, parryable: true, parried: () => _brain.BreakBlade(blade)));
                    break;
                case PangolinBlow.Echo when !_echoes.IsBallBroken(hit.Blade):
                    // Its pieces fly where they look.
                    Vector3 looks = player.transform.forward;
                    player.ReceiveHit(new IncomingHit(_config.EchoDamage * share, push, _config.EchoKnockback, parryable: true,
                        parried: () => _brain.BreakEcho(hit.Blade, new Vector2(looks.x, looks.z)), throws: true));
                    break;
                case PangolinBlow.EchoBlade when !_echoes.IsBladeBroken(hit.Blade):
                    player.ReceiveHit(new IncomingHit(_config.EchoBladeDamage * share, push, _config.BladeKnockback, parryable: true, parried: () => _brain.BreakEchoBlade(hit.Blade)));
                    break;
            }
        }

        void TurnAside(Vector2 facing)
        {
            if (_brain.TurnAside(facing))
            {
                _ballFlash = 1f;
            }
        }

        /// <summary>The second one fells it. The first only jolts it, and the other paw comes all the same.</summary>
        void ParriedClaw()
        {
            if (!_brain.Parried())
            {
                _reel.Hit(JoltTime);
                ShardBurst.Spawn(_debrisMaterial, _claws[0].position, Vector3.up, Ivory, Gold, 8, 5f, 0.12f);
            }
        }

        /// <summary>A blade that stands in the floor was struck.</summary>
        internal void StrikeBlade(PangolinBlade blade, in HitInfo hit)
        {
            int index = _shown.IndexOf(blade);
            if (index < _brain.Blades.Count && !_brain.StrikeBlade(index, hit.Damage))
            {
                blade.Shiver();
                ShardBurst.Spawn(_debrisMaterial, blade.transform.position, -hit.Direction + Vector3.up, Ivory, Gold, 5, 4f, 0.1f);
            }
        }

        /// <summary>Nobody stands inside it while it is on its feet, on its back or turning on the spot. The rolling ball throws people aside by itself, and once it has burst there is nothing left to stand in.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            bool ball = _brain.Phase == PangolinPhase.Roll;
            if (ball && !_brain.Digs || _shatter != null && _shatter.IsGone)
            {
                return;
            }

            Vector2 ahead = _brain.Forward, right = new Vector2(ahead.y, -ahead.x);
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y > _floor + 3f)
                {
                    continue;
                }

                Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - _brain.Position;
                off -= ball ? Vector2.zero : ahead * Mathf.Clamp(Vector2.Dot(off, ahead), -_config.BodyBack, _config.BodyFront);
                float inside = (ball ? _config.BallRadius : _config.BodyRadius) + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : right;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- What it stirs up ---------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in PangolinEvent one, IReadOnlyList<PlayerController> players)
        {
            Vector3 at = Ground(one.At);
            float share = BossNumbers.Dealt(_brain.Together ? 1f : _config.AloneDamage);
            switch (one.Kind)
            {
                case PangolinEventKind.Launch:
                    BossSounds.Do(lib => lib.PangolinRoll, at, 1f);
                    CameraShake.Add(0.22f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 34f, 4.5f, 22, 0.6f);
                    break;
                case PangolinEventKind.Bounce:
                    BossSounds.Do(lib => lib.PangolinBounce, at);
                    CameraShake.Add(0.45f);
                    _dust.Ring(at, 2.6f, 26, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1f, Ground(_middle) - at, Dust, Gold, 12, 6f, 0.18f);
                    break;
                case PangolinEventKind.Brakes:
                    BossSounds.Warn(lib => lib.PangolinCurl, at, 0.9f, 1.35f);
                    CameraShake.Add(0.14f);
                    _dust.Fan(at, new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 26f, 3.4f, 16, 0.55f);
                    break;
                case PangolinEventKind.Springs:
                    BossSounds.Do(lib => lib.PangolinRoll, at, 1f, 1.15f);
                    CameraShake.Add(0.26f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 34f, 4.5f, 22, 0.6f);
                    break;
                case PangolinEventKind.Leaps:
                    BossSounds.Do(lib => lib.PangolinThrow, at, 1f, 0.8f);
                    CameraShake.Add(0.2f);
                    _dust.Ring(at, 2.2f, 20, 0.55f);
                    break;
                case PangolinEventKind.Lands:
                    BossSounds.Do(lib => lib.PangolinBounce, at, 1f, 0.75f);
                    CameraShake.Add(0.75f);
                    _dust.Ring(at, _config.LeapReach, 36, 0.7f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Dust, Gold, 16, 6.5f, 0.2f);
                    break;
                case PangolinEventKind.Returned:
                    // Every strike back rings higher: the shell is about to give.
                    BossSounds.Do(lib => lib.PangolinBounce, at, 1f, 1.1f + 0.1f * one.Index);
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, Ivory, Violet, 8 + 7 * one.Index, 6f, 0.2f);
                    break;
                case PangolinEventKind.Cracked:
                    BossSounds.Do(lib => lib.PangolinCrack, at, 1f);
                    CameraShake.Add(0.9f);
                    _dust.Ring(at, 4f, 44, 0.7f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, Ivory, Violet, 40, 9f, 0.26f);
                    break;
                case PangolinEventKind.Alight:
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.8f, Vector3.up, Heat, Color.white, 26, 8f, 0.18f);
                    break;
                case PangolinEventKind.Trail:
                    _trail.RemoveAll(patch => patch == null);
                    _trail.Add(MoltenPool.Spawn(_molten, at, _config.TrailRadius, _config.TrailTime, _config.TrailDamage * share, players));
                    break;
                case PangolinEventKind.Thrown:
                    BossSounds.Do(lib => lib.PangolinThrow, at, 1f);
                    CameraShake.Add(0.35f);
                    break;
                case PangolinEventKind.BladeLanded:
                    BossSounds.Do(lib => lib.BladeStick, at, 0.8f);
                    CameraShake.Add(0.08f);
                    _dust.Scuff(at + Vector3.up * 0.2f, 0.5f, 5, 0.4f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.1f, Vector3.up, Dust, Gold, 5, 4f, 0.12f);
                    break;
                case PangolinEventKind.BladeBroken:
                    CameraShake.Add(0.28f);
                    SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.9f, Vector3.up, Heat, Gold, 24, 7.5f, 0.22f);
                    if (Random.value < 0.10f)
                    {
                        SpawnScaleHealMote(at, 14f, players);
                    }

                    break;
                case PangolinEventKind.BladeGrown:
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2.8f, Vector3.up, Heat, Gold, 9, 4.5f, 0.16f);
                    if (one.Index == 0)
                    {
                        CameraShake.Add(0.3f);
                        _dust.Ring(at, 2.8f, 26, 0.6f);
                    }

                    break;
                case PangolinEventKind.GrowthStopped:
                    CameraShake.Add(0.6f);
                    SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2.4f, Vector3.up, Heat, Violet, 34, 8f, 0.24f);
                    break;
                case PangolinEventKind.PourWarns:
                    BossSounds.Warn(lib => lib.PourTell, at);
                    break;
                case PangolinEventKind.PourRuns:
                    BossSounds.Do(lib => lib.PangolinPour, at, 1f);
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.4f, Vector3.up, Heat, Color.white, 36, 9f, 0.2f);
                    _pool = MoltenPool.Spawn(_molten, at, _config.PourRadius, float.PositiveInfinity, _config.PourDamage * share, players);
                    break;
                case PangolinEventKind.PourEnds when _pool != null:
                    _pool.Cool();
                    _pool = null;
                    break;
                case PangolinEventKind.TornLoose:
                    BossSounds.Warn(lib => lib.PangolinLoose, at);
                    CameraShake.Add(0.6f);
                    _dust.Ring(at, 3.4f, 34, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, Dust, Gold, 24, 8f, 0.2f);
                    break;
                case PangolinEventKind.StepsOut:
                    BossSounds.Warn(lib => lib.PangolinEchoOut, at);
                    CameraShake.Add(0.4f);
                    _dust.Ring(at, 2.8f, 26, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.8f, Vector3.up, Violet, Color.white, 30, 7f, 0.2f);
                    break;
                case PangolinEventKind.EchoForms:
                    BossSounds.Warn(lib => lib.PangolinEchoGathers, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.2f, Vector3.up, Violet, Color.white, 14, 4f, 0.16f);
                    break;
                case PangolinEventKind.EchoSetsOff:
                    BossSounds.Do(lib => lib.PangolinEchoRoll, at);
                    CameraShake.Add(0.12f);
                    break;
                case PangolinEventKind.EchoBroken:
                    _echoes.Break(one.Index);
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    CameraShake.Add(0.3f);
                    break;
                case PangolinEventKind.PiecesStrike:
                    BossSounds.Do(lib => lib.PangolinPieces, at);
                    CameraShake.Add(0.6f);
                    _ballFlash = 1f;
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, Violet, Color.white, 30, 8f, 0.22f);
                    break;
                case PangolinEventKind.EchoBlades:
                    BossSounds.Warn(lib => lib.PangolinRattle, at, 0.8f, 1.5f);
                    break;
            }
        }

        static readonly Color ScaleHealColor = new Color(0.42f, 0.96f, 0.62f, 1f);
        static Material _scaleHealMat;

        static void SpawnScaleHealMote(Vector3 origin, float healAmount, IReadOnlyList<PlayerController> players)
        {
            if (players == null || players.Count == 0)
            {
                return;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Scale Heal Orb";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin + Vector3.up * 0.9f;
            go.transform.localScale = Vector3.one * 0.28f;

            if (_scaleHealMat == null)
            {
                Shader shader = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
                _scaleHealMat = new Material(shader) { name = "KilnScaleHeal" };
                if (_scaleHealMat.HasProperty("_BaseColor"))
                {
                    _scaleHealMat.SetColor("_BaseColor", ScaleHealColor);
                }
                else
                {
                    _scaleHealMat.color = ScaleHealColor;
                }

                if (_scaleHealMat.HasProperty("_Strength"))
                {
                    _scaleHealMat.SetFloat("_Strength", 1.85f);
                }

                if (_scaleHealMat.HasProperty("_Alpha"))
                {
                    _scaleHealMat.SetFloat("_Alpha", 0.95f);
                }
            }

            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = _scaleHealMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.AddComponent<ScaleHealMote>().Setup(origin, healAmount, players);
        }

        sealed class ScaleHealMote : MonoBehaviour
        {
            const float MagnetRange = 10f;
            const float SeekSpeed = 12f;
            const float CollectRadius = 1.05f;
            const float Lifetime = 16f;

            IReadOnlyList<PlayerController> _players;
            float _heal;
            float _groundY;
            Vector3 _vel;
            float _age;
            bool _taken;

            public void Setup(Vector3 origin, float heal, IReadOnlyList<PlayerController> players)
            {
                _players = players;
                _heal = heal;
                _groundY = origin.y + 0.45f;
                float angle = Random.Range(0f, Mathf.PI * 2f);
                _vel = new Vector3(Mathf.Cos(angle) * 2.2f, 3.6f, Mathf.Sin(angle) * 2.2f);
            }

            void Update()
            {
                if (_taken || GamePause.IsPaused)
                {
                    return;
                }

                float dt = Time.deltaTime;
                _age += dt;
                if (_age >= Lifetime)
                {
                    Destroy(gameObject);
                    return;
                }

                PlayerController wounded = null;
                if (_age > 0.3f && _players != null)
                {
                    float bestSq = MagnetRange * MagnetRange;
                    for (int i = 0; i < _players.Count; i++)
                    {
                        PlayerController p = _players[i];
                        if (p == null || p.IsDead || p.Life.Health.Fraction >= 0.999f)
                        {
                            continue;
                        }

                        float dSq = (p.transform.position - transform.position).sqrMagnitude;
                        if (dSq < bestSq)
                        {
                            bestSq = dSq;
                            wounded = p;
                        }
                    }
                }

                if (wounded != null)
                {
                    Vector3 goal = wounded.transform.position + Vector3.up;
                    Vector3 diff = goal - transform.position;
                    float dist = diff.magnitude;
                    if (dist <= CollectRadius)
                    {
                        _taken = true;
                        wounded.ReceiveHeal(_heal);
                        SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: wounded.transform.position);
                        Destroy(gameObject);
                        return;
                    }

                    transform.position += diff / dist * Mathf.Min(dist, SeekSpeed * dt);
                    return;
                }

                _vel.y -= 10.5f * dt;
                _vel.x = Mathf.MoveTowards(_vel.x, 0f, 3f * dt);
                _vel.z = Mathf.MoveTowards(_vel.z, 0f, 3f * dt);
                transform.position += _vel * dt;
                if (transform.position.y < _groundY)
                {
                    Vector3 p = transform.position;
                    p.y = _groundY;
                    transform.position = p;
                    _vel.y = Mathf.Abs(_vel.y) > 0.6f ? Mathf.Abs(_vel.y) * 0.35f : 0f;
                }

                transform.localScale = Vector3.one * (0.28f + 0.04f * Mathf.Sin(_age * 6f));
            }
        }

        /// <summary>A new move begins, its claws come down, or its tail comes round.</summary>
        void Hear()
        {
            if (_brain.Phase != _heard)
            {
                _heard = _brain.Phase;
                switch (_heard)
                {
                    case PangolinPhase.Curl:
                        BossSounds.Warn(lib => lib.PangolinCurl, transform.position);
                        break;
                    case PangolinPhase.Whip:
                        BossSounds.Warn(lib => lib.PangolinRattle, transform.position);
                        break;
                    case PangolinPhase.Throw:
                        BossSounds.Warn(lib => lib.PangolinRattle, transform.position, 1f, 0.8f);
                        break;
                    case PangolinPhase.Rake:
                        BossSounds.Warn(lib => lib.PangolinRattle, transform.position, 0.9f, 1.3f);
                        break;
                }
            }

            if (_brain.Swipe != _heardSwipe)
            {
                _heardSwipe = _brain.Swipe;
                if (_heardSwipe >= 0)
                {
                    BossSounds.Do(lib => lib.PangolinClaw, transform.position);
                }
            }

            if (_brain.HoldsBack != _heardHold)
            {
                _heardHold = _brain.HoldsBack;
                if (_heardHold)
                {
                    // It draws breath with its paw up: this one comes late.
                    BossSounds.Warn(lib => lib.PangolinPaw, transform.position);
                }
            }

            if (_brain.TailBites != _heardTail)
            {
                _heardTail = _brain.TailBites;
                if (_heardTail)
                {
                    BossSounds.Do(lib => lib.PangolinWhip, transform.position);
                }
            }
        }

        void Stir(float dt)
        {
            _puff += dt;
            if (_puff < 0.03f)
            {
                return;
            }

            _puff = 0f;
            Vector3 at = Ground(_brain.Position);
            var ahead = new Vector3(_brain.Forward.x, 0f, _brain.Forward.y);
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            float t = _brain.PhaseTime;
            if (_brain.PourWarns && Random.value < 0.5f)
            {
                ShardBurst.Spawn(_debrisMaterial, Ground(_brain.PourAt) + Vector3.up * 0.2f, Vector3.up, Heat, Color.white, 3, 5f, 0.1f);
            }

            switch (_brain.Phase)
            {
                case PangolinPhase.Rise when t > 0.4f && t < 1f:
                    _dust.Scuff(at + right * Random.Range(-1.6f, 1.6f) + ahead * Random.Range(-1.8f, 1.8f) + Vector3.up * 0.4f, 1.4f, 3, 0.5f);
                    break;
                case PangolinPhase.Stalk when _brain.IsWild:
                    // Bare and hurt it pants, and the heat inside shows with each breath.
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2.2f + right * Random.Range(-0.8f, 0.8f) - ahead * Random.Range(-1f, 1.2f), Vector3.up, Heat, Gold, 1, 3f, 0.12f);
                    break;
                case PangolinPhase.Split:
                    _dust.Ring(at, Random.Range(1.6f, 3f), 4, 0.5f);
                    break;
                case PangolinPhase.Curl when t > 0.35f:
                    _dust.Ring(at, Random.Range(1.4f, 2.4f), 6, 0.5f);
                    break;
                case PangolinPhase.Roll when _brain.Digs:
                    // It digs in: grit flies up the wall behind it, or out behind it where it spins.
                    Vector3 to = _brain.TargetId >= 0 && !_brain.Spins ? (Ground(_middle) - at).normalized : ahead;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 from = at + right * Random.Range(-1f, 1f);
                        _dust.Throw(from, from - to * Random.Range(0.6f, 1.6f) + right * Random.Range(-0.6f, 0.6f) + Vector3.up * Random.Range(0.6f, 2.2f), 0.45f, 0.5f);
                    }

                    break;
                case PangolinPhase.Roll when _brain.IsInAir:
                    if (_brain.Leapt > 0.6f)
                    {
                        // The air it pushes ahead of it as it falls.
                        _dust.Gust(Ground(_brain.Landing), _config.LeapReach, (_brain.Leapt - 0.6f) / 0.4f, 0.03f);
                    }

                    break;
                case PangolinPhase.Roll:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 from = at + right * (side * 0.7f) - ahead * Random.Range(0f, 1f);
                        _dust.Throw(from, from - ahead * Random.Range(0.4f, 1.2f) + right * (side * Random.Range(0.4f, 1.2f)) + Vector3.up * Random.Range(0.3f, 0.9f), 0.45f, 0.6f);
                    }

                    if (_brain.IsAlight)
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * Random.Range(0.4f, 2.8f) - ahead, Vector3.up - ahead, Heat, Gold, 2, 3f, 0.12f);
                    }

                    CameraShake.Add(0.015f);
                    break;
                case PangolinPhase.Whip when _brain.TailBites:
                    for (int i = 0; i < 3; i++)
                    {
                        float away = _config.TailReach * Random.Range(0.5f, 0.95f), a = _brain.TailHeadingAt(away) * Mathf.Deg2Rad;
                        var tail = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 from = at + tail * away + Vector3.up * 0.15f;
                        _dust.Throw(from, from + tail * 0.6f + Vector3.up * Random.Range(0.1f, 0.6f), 0.45f, 0.5f);
                    }

                    break;
                case PangolinPhase.Rake when _brain.Swipe >= 0:
                    Vector3 paw = _claws[_brain.Swipe].position;
                    paw.y = _floor + 0.15f;
                    _dust.Throw(paw, paw + ahead * 0.8f + Vector3.up * 0.4f, 0.4f, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, paw, Vector3.up + ahead, Gold, Color.white, 2, 4f, 0.08f);
                    break;
                case PangolinPhase.Regrow:
                    // It draws the heat in from all round; the glow is its own (BareRows).
                    _dust.DrawIn(at, 4.2f, _brain.Grown, 0.03f);
                    if (Random.value < 0.35f)
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2.4f + right * Random.Range(-0.8f, 0.8f) + ahead * Random.Range(-1.4f, 1.4f), Vector3.up, Heat, Gold, 1, 2.5f, 0.1f);
                    }

                    break;
                case PangolinPhase.Back when t < 0.5f:
                    _dust.Scuff(at + Vector3.up * 0.2f, 1.8f, 4, 0.5f);
                    break;
            }
        }

        // ---- Looks ------------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);

        void Present(float dt)
        {
            transform.SetPositionAndRotation(Ground(_brain.Position), Quaternion.Euler(0f, _brain.Heading, 0f));
            if (_shatter != null && _shatter.IsGone)
            {
                // In pieces: nothing of it is shown again until the fight starts over.
                ShowBlades(dt);
                ShowStream();
                return;
            }

            bool rolls = _brain.Phase == PangolinPhase.Roll || _brain.Phase == PangolinPhase.Asleep || _brain.Phase == PangolinPhase.Curl && _brain.PhaseTime > PangolinBrain.CurlTime - 0.07f;
            if (_ball.gameObject.activeSelf != rolls || _body[0].enabled == rolls)
            {
                _ball.gameObject.SetActive(rolls);
                foreach (Renderer renderer in _body)
                {
                    renderer.enabled = !rolls;
                }
            }

            _touchable.enabled = _brain.IsThere && !rolls;
            _ballTouchable.enabled = _brain.Phase == PangolinPhase.Roll && !_brain.IsInAir;
            if (rolls)
            {
                // Digging in, it already turns as fast as it is about to go; spinning on the spot, faster still.
                _ball.localPosition = Vector3.up * (_config.BallRadius + _brain.Height);
                _turned = Mathf.Repeat(_turned + Mathf.Max(_brain.Speed, _brain.Spins ? 17f : _brain.Digs || _brain.IsInAir ? 9f : 0f) / _config.BallRadius * Mathf.Rad2Deg * dt, 360f);
                _ball.localRotation = Quaternion.Euler(_turned, 0f, 0f);
                // Each time it was struck back it comes closer to bursting, and the light inside shows through a little more; when the
                // next one will burst it, it glows and beats.
                bool ready = _brain.IsReady;
                float strained = _brain.Phase == PangolinPhase.Roll ? 0.26f * Mathf.Min(1f, (float)_brain.Returns / Mathf.Max(1, _brain.ReturnsNeeded - 1)) : 0f;
                Color glow = Color.Lerp(_brain.IsAlight && !ready ? Heat : Violet, Color.white, _ballFlash);
                glow.a = Mathf.Max(_ballFlash * 0.7f, _brain.IsAlight ? 0.42f : 0f, ready ? 0.62f + 0.2f * Mathf.Sin(Time.time * 22f) : strained);
                _block.SetColor(FlashColorId, glow);
                foreach (Renderer renderer in _ballRenderers)
                {
                    renderer.SetPropertyBlock(_block);
                }
            }
            else
            {
                PoseBody(dt);
                BareRows(dt);
                float exposed = Mathf.Clamp01((float)_brain.Missing / Mathf.Max(1, _brain.ToBare));
                if (exposed > 0.01f)
                {
                    Color moltenGlow = Heat;
                    bool grows = _brain.Phase == PangolinPhase.Regrow;
                    moltenGlow.a = exposed * (0.28f + 0.18f * Mathf.Sin(Time.time * (_brain.IsWild ? 15f : 7f))) + (grows ? 0.2f + 0.12f * Mathf.Sin(Time.time * 22f) : 0f);
                    _block.SetColor(FlashColorId, moltenGlow);
                    foreach (Renderer renderer in _body)
                    {
                        renderer.SetPropertyBlock(_block);
                    }
                }
                else
                {
                    _block.Clear();
                    foreach (Renderer renderer in _body)
                    {
                        renderer.SetPropertyBlock(_block);
                    }
                }
            }

            Cue();
            ShowBlades(dt);
            ShowStream();
        }

        void PoseBody(float dt)
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case PangolinPhase.Rise:
                    Pose("Wake", t, 0f, dt);
                    break;
                case PangolinPhase.Stalk when _brain.Speed < 0.5f:
                    Pose("Idle", t % 2f, 0.16f, dt);
                    break;
                case PangolinPhase.Stalk:
                    float length = Clip("Walk").length;
                    _stride = (_stride + dt * _brain.Speed / WalkClip / length) % 1f;
                    Pose("Walk", _stride * length, 0.16f, dt);
                    break;
                case PangolinPhase.Rake:
                    // A paw that is held back trembles.
                    Pose("Rake", _brain.ClawTime + (_brain.HoldsBack ? 0.014f * Mathf.Sin(t * 46f) : 0f), 0.1f, dt);
                    break;
                case PangolinPhase.Whip:
                    Pose("Spin", t, 0.1f, dt);
                    break;
                case PangolinPhase.Throw:
                    Pose("Throw", t, 0.1f, dt);
                    break;
                case PangolinPhase.Curl:
                    Pose("Curl", t, 0.08f, dt);
                    break;
                case PangolinPhase.Uncurl when _brain.Unrolls:
                    Pose("Uncurl", t / _config.UnrollTime * UncurlClip, 0f, dt);
                    break;
                case PangolinPhase.Uncurl when _brain.SitsFor < UncurlClip + 0.1f:
                    Pose("Uncurl", t / _brain.SitsFor * UncurlClip, 0f, dt);
                    break;
                case PangolinPhase.Uncurl:
                    Pose("Uncurl", Span(t, 0.55f, _brain.SitsFor - 0.4f, _brain.SitsFor, 40 / 30f, 1f), 0f, dt);
                    break;
                case PangolinPhase.Back:
                    Pose("Back", Span(t, 0.55f, _brain.LiesFor - 0.75f, _brain.LiesFor, 102 / 30f, 78 / 30f), 0f, dt);
                    break;
                case PangolinPhase.Reel:
                    Pose("Reel", Span(t, 0.5f, _brain.SitsFor - 0.4f, _brain.SitsFor, 56 / 30f, 44 / 30f), 0.05f, dt);
                    break;
                case PangolinPhase.Regrow:
                    // Its back arched as before a throw, and shaking with the strain.
                    Pose("Throw", Mathf.Min(t, 0.68f) + 0.03f * Mathf.Sin(t * 34f) * Mathf.Clamp01(t - 0.4f), 0.14f, dt);
                    break;
                case PangolinPhase.Split:
                    // It rears up as it did when it woke.
                    Pose("Wake", 46 / 30f + t, 0.14f, dt);
                    break;
                case PangolinPhase.Folded:
                    Pose("Fold", t, 0.12f, dt);
                    break;
            }
        }

        /// <summary>Stretches the middle of a clip so that it lasts as long as the phase does.</summary>
        /// <param name="first">Until then the clip runs as drawn.</param>
        /// <param name="last">From then on it runs to its end.</param>
        static float Span(float t, float first, float last, float whole, float clip, float clipLast) =>
            t < first ? t : t < last ? Mathf.Lerp(first, clipLast, (t - first) / (last - first)) : Mathf.Lerp(clipLast, clip, (t - last) / (whole - last));

        /// <summary>Rows whose blades are gone are bare, the middle ones first. They shrink and grow; none is there or gone at a stroke.</summary>
        void BareRows(float dt)
        {
            _bareRows = Mathf.MoveTowards(_bareRows, Mathf.Min(_rows.Length, (float)_rows.Length * _brain.Missing / _brain.ToBare), dt * RowSpeed);
            for (int i = 0; i < _rows.Length; i++)
            {
                int order = i < _rows.Length / 2 ? (_rows.Length / 2 - 1 - i) * 2 : (i - _rows.Length / 2) * 2 + 1;
                _rows[i].localScale = Vector3.one * Mathf.Clamp(order + 1f - _bareRows, 0.001f, 1f);
            }
        }

        /// <summary>The gold sign before its claws, or the ball, can be parried; the red one before it comes down on somebody or its tail comes round.</summary>
        void Cue()
        {
            float soonest = 0f, heavy = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToBlow(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }

                float crushes = target.Alive ? _brain.TimeToHeavy(target.Position) : -1f;
                if (crushes > 0f && (heavy <= 0f || crushes < heavy))
                {
                    heavy = crushes;
                }
            }

            Vector3 at = _brain.Phase == PangolinPhase.Roll || _brain.Phase == PangolinPhase.Curl
                ? transform.position + transform.forward * _config.BallRadius + Vector3.up * (_config.BallRadius * 1.2f)
                : _claws[_brain.ClawTime > 0.8f ? 1 : 0].position;
            ParryCue.Show(_glint, at, BossNumbers.RealTime(soonest, _brain.Tell), _config.ParryCueTime);
            float tail = _brain.TailHeading * Mathf.Deg2Rad;
            Vector3 what = _brain.Phase == PangolinPhase.Whip
                ? transform.position + new Vector3(Mathf.Sin(tail), 0f, Mathf.Cos(tail)) * (_config.TailReach * 0.7f) + Vector3.up * 0.8f
                : transform.position + Vector3.up * (_config.BallRadius + _brain.Height);
            ParryCue.ShowHeavy(_heavy, what, BossNumbers.RealTime(heavy, _brain.Tell));
        }

        void ShowBlades(float dt)
        {
            PangolinBlades blades = _brain.Blades;
            while (_shown.Count < blades.Count)
            {
                PangolinBlade blade = Instantiate(_blade, transform.parent);
                blade.Belong(this);
                _shown.Add(blade);
            }

            for (int i = 0; i < _shown.Count; i++)
            {
                _shown[i].Show(i < blades.Count ? blades.State(i) : BladeState.Gone, i < blades.Count ? Ground(blades.At(i)) : Vector3.zero,
                    i < blades.Count ? blades.Way(i) : Vector2.up, i < blades.Count ? blades.Share(i) : 0f, i < blades.Count ? blades.Time(i) : 0f, dt);
            }
        }

        void ShowStream()
        {
            float wanted = _brain.Pours ? StreamWidth : _brain.PourWarns ? Thread : 0f;
            _streamWidth = Mathf.MoveTowards(_streamWidth, wanted, Time.deltaTime * 6f);
            _stream.gameObject.SetActive(_streamWidth > 0.01f);
            _stream.position = Ground(_brain.PourAt) + Vector3.up * (StreamTop / 2f);
            _stream.localScale = new Vector3(_streamWidth, StreamTop / 2f, _streamWidth);
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _flankLeft, _flankRight, _belly, _coat;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet, core: 0.24f);
            _flankLeft = _zones.Weak("flank_l", "mid", new Vector3(-0.94f, 1.8f, -0.12f), 1.25f);
            _flankRight = _zones.Weak("flank_r", "mid", new Vector3(0.94f, 1.8f, -0.12f), 1.25f);
            _belly = _zones.Weak("belly", "mid", new Vector3(0f, 0.95f, 0f), 1.45f);
            _coat = _zones.Plate("coat", "mid", new Vector3(0f, 2.6f, 0f));
        }

        void LateUpdate()
        {
            bool there = _brain.IsThere, open = there && _brain.IsOpen, back = open && _brain.Phase == PangolinPhase.Back;
            bool rolled = _brain.Phase == PangolinPhase.Curl || _brain.Phase == PangolinPhase.Roll;
            // With most of its blades gone, a blow on its side counts for nearly as much as one on an open part.
            bool bare = there && !rolled && _brain.Missing >= Mathf.CeilToInt(_brain.ToBare * 0.75f);
            _belly.Kind = back ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _belly.Wide = back;
            _flankLeft.Kind = _flankRight.Kind = !back && (open || bare) ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _flankLeft.Wide = _flankRight.Wide = open;
            _coat.Kind = there && !open && !bare ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
