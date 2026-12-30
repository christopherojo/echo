using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Belfry Stag in the scene: runs the <see cref="StagBrain"/>, poses the model and its echoes from the clips, and hits
    /// through the players' normal defence. What the wood does for it is shown by the <see cref="StagGrove"/>. Nothing is drawn
    /// on the ground but the shade of what is in the air over it (D49). Blows from the front ring on its rack and smashes from
    /// the air on its bells, until it is open; the star in its flank takes the most.
    /// </summary>
    public sealed class BelfryStag : MonoBehaviour, IHittable
    {
        [SerializeField] StagConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Called away from its own ground: its posts grow out of the floor first, and no piece of the crown falls.")]
        [SerializeField] bool _isGuest;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 13.5f;
        [SerializeField] Vector2[] _posts = new Vector2[0];
        [SerializeField] float _postRadius = 0.56f;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("The right and the left lantern on its rack.")]
        [SerializeField] Transform[] _lanterns = new Transform[0];
        [SerializeField] Collider _touchable;

        [Tooltip("The same body made of memory; switched off. One copy for each echo.")]
        [SerializeField] GameObject _echo;

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] Material _shadeMaterial;
        [SerializeField] BossBar _bar;

        // The ground speeds its clips were drawn for (m/s).
        const float WalkClip = 2.6f, TrotClip = 7.2f, RunClip = 19f;
        const float LeapFrom = 10 / 30f, LeapTo = 27 / 30f, SettleTime = 0.24f;

        /// <summary>From its last blow until its fall is over and it bursts, and until the crown's piece lies there in plain sight (s).</summary>
        const float FallTime = 1.65f, CrownTime = 2.3f;

        /// <summary>An echo is there at once when it runs, not a moment before (s).</summary>
        const float EchoForms = 0.1f;

        /// <summary>A parry that only holds its rack off throws its head back this far (degrees), and it swings on after this long (s).</summary>
        const float JoltAngle = 24f, JoltTime = 0.32f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Gold = new Color(1f, 0.8f, 0.36f);
        static readonly Color Dust = new Color(0.86f, 0.78f, 0.72f);
        static readonly Color DustShade = new Color(0.56f, 0.46f, 0.58f);
        static readonly Color Moss = new Color(0.45f, 0.55f, 0.24f);
        static readonly Color Violet = new Color(0.62f, 0.34f, 1f);

        sealed class Echo
        {
            public GameObject Body;
            public ClipPoser Poser;
            public Renderer[] Renderers;
            public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        }

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly PlantedEchoes _planted = new PlantedEchoes();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly Echo[] _echoes = new Echo[StagWood.MostEchoes];
        StagBrain _brain;
        StagCourt _court;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _dust;
        StarFlash _glint, _heavy, _echoHeavy;
        Transform _neck;
        float _jolt;
        FallShade _shade;
        float _floor;
        float _stride;
        float _puff;
        StagPhase _phaseHeard;
        int _heardSwing = -1;
        bool _rang;
        bool _counted;
        bool _lined;
        readonly bool[] _heard = new bool[StagWood.MostEchoes];
        BossShatter _shatter;
        BossCrownDrop _crownDrop;
        Vector3 _rangAt, _rangWay;

        public StagBrain Brain => _brain;
        public StagConfig Config => _config;
        public StagCourt Court => _court;
        public Health Health => _health;
        public DustCloud Stirred => _dust;
        public float Floor => _floor;
        public bool IsBeaten => _brain.Phase == StagPhase.Kneel;
        public bool IsGuest => _isGuest;
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;

        /// <summary>Players it has caught, itself or its echoes or the wood, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>The same for each kind of blow.</summary>
        public int[] HitsBy { get; } = new int[System.Enum.GetValues(typeof(StagBlow)).Length];

        /// <summary>What happened in this frame, for those who show the court or send its herd.</summary>
        public event System.Action<StagEvent> Happened;

        /// <summary>Asleep again after a wipe.</summary>
        public event System.Action Restored;

        void Awake()
        {
            _floor = transform.position.y;
            _court = new StagCourt(_middle, _radius, _posts, _postRadius);
            _brain = new StagBrain(_config, _court);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            _poser = new ClipPoser(_animator, "Belfry Stag");
            _reel = new HitReel(_animator.gameObject, white: 0.35f);
            PrepareZones();
            _dust = new DustCloud(transform.parent, _debrisMaterial, Dust, DustShade, 900);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            _echoHeavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            _neck = System.Array.Find(_animator.GetComponentsInChildren<Transform>(), bone => bone.name == "neck");
            _shade = new FallShade(_shadeMaterial, "Stag's Shade");
            for (int i = 0; i < _echoes.Length; i++)
            {
                _echoes[i] = Remember(i);
            }

            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        Echo Remember(int index)
        {
            GameObject body = Instantiate(_echo, transform.parent);
            body.name = $"Echo {index + 1}";
            body.SetActive(true);
            var echo = new Echo { Body = body, Poser = new ClipPoser(body.GetComponentInChildren<Animator>(), body.name), Renderers = body.GetComponentsInChildren<Renderer>() };
            echo.Poser.Pose(Clip("Scrape"), 0f);
            body.SetActive(false);
            return echo;
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _shade?.Remove();
            foreach (Echo echo in _echoes)
            {
                echo?.Poser.Destroy();
            }
        }

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            _brain.Together = Difficulty.Together(players);
            _brain.Chain.Set();
            _brain.Pressure = Difficulty.Pressure(players);
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.GoOnFrom(left);
            _brain.Begin();
            _bar.Show(_health.Fraction);
        }

        /// <summary>It fell long ago: only its piece of the crown is still there, unless somebody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Kneel();
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(new Vector3(_middle.x, _floor, _middle.y), _joinManager.Players, "Belfry Stag", shardNumber: 4);
            }

            gameObject.SetActive(false);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reel.Clear();
            _jolt = 0f;
            if (_shatter != null)
            {
                _shatter.Restore();
                _shatter = null;
            }

            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            _bar.Hide();
            Restored?.Invoke();
            Present(0f);
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.IsThere)
            {
                return false;
            }

            bool fromAbove = hit.Kind == AttackKind.AerialHeavy;
            float damage = hit.Damage * _brain.Share(new Vector2(-hit.Direction.x, -hit.Direction.z), fromAbove);
            Vector3 at = transform.position + Vector3.up * (fromAbove ? 3.6f : 2f) - hit.Direction * 1.2f;
            if (damage <= 0f)
            {
                _rang = true;
                _rangAt = at;
                _rangWay = hit.Direction;
                return false;
            }

            _counted = true;
            float beforeHealth = _health.Current;
            float taken = BossNumbers.Taken(damage);
            bool knelt = _health.Damage(taken);
            global::Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, knelt, boss: true);
            SwordSounds.Hit(hit, at);
            _brain.Hurt(damage, hit.AttackerIndex);
            _brain.HealthLeft = _health.Fraction;
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.6f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up, Moss, _brain.IsOpen ? Violet : Gold, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Kneel();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 3f, Vector3.up, Violet, Gold, 44, 9f, 0.28f);
                _shatter = BossShatter.Play(_animator.gameObject, _debrisMaterial, Gold, Violet, FallTime);
                if (!_isGuest)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Belfry Stag", shardNumber: 4, delay: CrownTime, debrisMaterial: _debrisMaterial);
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
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            Listen(players);
            float dt = BossNumbers.Clock(_reel.Tick(Time.deltaTime), _brain.Tell);
            foreach (StagHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (StagEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            Hear();

            // The wood does not stop because a sword bit.
            foreach (StagHit hit in _brain.TickWood(Time.deltaTime, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            Present(dt);
            Stir(dt);
            KeepClear(players);
        }

        /// <summary>The players' planted echoes strike like they do, and its bells hear it.</summary>
        void Listen(IReadOnlyList<PlayerController> players)
        {
            _planted.Look(players);
            foreach (EchoGhost echo in _planted.Struck)
            {
                Vector2 at = PlantedEchoes.Flat(echo);
                if ((at - _middle).magnitude < _radius && echo.transform.position.y < _floor + 2.5f)
                {
                    _brain.Heard(at);
                }
            }
        }

        /// <summary>The echo it goes for stays until it is run through.</summary>
        EchoGhost _bait;

        void Strike(PlayerController player, in StagHit hit)
        {
            (float damage, float knockback) = hit.Blow switch
            {
                StagBlow.Echo => (_config.EchoDamage, _config.RunKnockback),
                StagBlow.Rake => (_config.RakeDamage, _config.RakeKnockback),
                StagBlow.Slam => (_config.SlamDamage, _config.SlamKnockback),
                StagBlow.Bough => (_config.BoughDamage, _config.BoughKnockback),
                StagBlow.Root => (_config.RootDamage, _config.RootKnockback),
                StagBlow.Landing => (_config.LandDamage, _config.SlamKnockback),
                StagBlow.Toss => (_config.TossDamage, _config.TossKnockback),
                StagBlow.Kick => (_config.KickDamage, _config.KickKnockback),
                _ => (_config.RunDamage, _config.RunKnockback),
            };
            HitsDealt++;
            HitsBy[(int)hit.Blow]++;
            bool rack = hit.Blow == StagBlow.Rake;
            damage *= _brain.Together ? 1f : _config.AloneDamage;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, parryable: rack, parried: rack ? _brain.Parried : (System.Action)null, throws: true, from: transform.position));
        }

        /// <summary>Nobody stands inside it while it is on the ground. A run throws people aside by itself, and once it has burst there is nothing left to stand in (N312).</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Height > 0.8f || _brain.Phase == StagPhase.Run || _shatter != null && _shatter.IsGone)
            {
                return;
            }

            Vector2 ahead = _brain.Forward, right = new Vector2(ahead.y, -ahead.x);
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y > _floor + 3.4f)
                {
                    continue;
                }

                Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - _brain.Position;
                off -= ahead * Mathf.Clamp(Vector2.Dot(off, ahead), -_config.BodyBack, _config.BodyFront);
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : right;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- What it stirs up ---------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in StagEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case StagEventKind.Hoof when one.Index == 0:
                    BossSounds.Warn(lib => lib.StagScrape, at);
                    CameraShake.Add(0.1f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 26f, 2.2f, 10, 0.34f);
                    break;
                case StagEventKind.Hoof when one.Index == 1:
                    BossSounds.Do(lib => lib.StagHoof, at, 0.85f, 1.2f);
                    CameraShake.Add(0.45f);
                    _dust.Ring(at, 1.8f, 18, 0.4f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Dust, DustShade, 10, 5f, 0.18f);
                    break;
                case StagEventKind.Hoof:
                    BossSounds.Do(lib => lib.StagHoof, at);
                    CameraShake.Add(0.75f);
                    _dust.Ring(at, _config.SlamRadius, 46, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Dust, DustShade, 18, 6f, 0.22f);
                    break;
                case StagEventKind.Launch:
                    BossSounds.Do(lib => lib.StagRun, at, 1f);
                    CameraShake.Add(0.3f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 34f, 5f, 26, 0.6f);
                    break;
                case StagEventKind.Leapt:
                    BossSounds.Warn(lib => lib.StagCall, at, 0.8f, 1.15f);
                    CameraShake.Add(0.25f);
                    _dust.Ring(at, 2f, 20, 0.5f);
                    break;
                case StagEventKind.Landed:
                    BossSounds.Do(lib => lib.StagHoof, at, 1f, 0.85f);
                    CameraShake.Add(0.8f);
                    _dust.Ring(at, _config.LandRadius, 50, 0.7f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Dust, DustShade, 22, 7f, 0.22f);
                    break;
                case StagEventKind.Lured:
                    // All its bells answer that sword, and its head flies round.
                    BossSounds.Warn(lib => lib.BellHollow, transform.position, 0.9f, 1.3f);
                    foreach (Transform lantern in _lanterns)
                    {
                        StarFlash.Spawn(_glintMaterial, lantern.position, 1.1f, 0.35f);
                        ShardBurst.Spawn(_debrisMaterial, lantern.position, Vector3.up * 0.6f, Gold, Color.white, 6, 4f, 0.1f);
                    }

                    _bait = _planted.Nearest(one.At, 6f);
                    if (_bait != null)
                    {
                        _bait.Linger(_config.ScrapeTime + 1f);
                    }

                    break;
                case StagEventKind.Fooled:
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    if (_bait != null)
                    {
                        _bait.Shatter();
                        _bait = null;
                    }

                    break;
                case StagEventKind.Stopped:
                    // Its head flies back, and it swings all the same.
                    _jolt = JoltTime;
                    CameraShake.Add(0.2f);
                    ShardBurst.Spawn(_debrisMaterial, _lanterns[1].position, Vector3.up * 0.6f, Gold, Color.white, 10, 5f, 0.12f);
                    break;
                case StagEventKind.Rang:
                    BossSounds.Warn(lib => lib.StagPeal, at);
                    CameraShake.Add(0.55f);
                    _dust.Ring(at, 5f, 30, 0.4f);
                    foreach (Transform lantern in _lanterns)
                    {
                        ShardBurst.Spawn(_debrisMaterial, lantern.position, Vector3.up * 0.6f, Gold, Color.white, 14, 6f, 0.14f);
                    }

                    break;
            }
        }

        /// <summary>A new move begins, or its antlers come round.</summary>
        void Hear()
        {
            if (_brain.Phase != _phaseHeard)
            {
                _phaseHeard = _brain.Phase;
                switch (_phaseHeard)
                {
                    case StagPhase.Rake:
                        BossSounds.Warn(lib => lib.StagRakeTell, transform.position);
                        break;
                    case StagPhase.Slam:
                    case StagPhase.Stomp:
                        BossSounds.Warn(lib => lib.StagRakeTell, transform.position, 1f, 0.8f);
                        break;
                    case StagPhase.Toss:
                    case StagPhase.Kick:
                        BossSounds.Warn(lib => lib.StagRakeTell, transform.position, 0.9f, 1.25f);
                        break;
                    case StagPhase.Peal:
                        BossSounds.Warn(lib => lib.StagCall, transform.position);
                        break;
                }
            }

            if (_brain.Swing != _heardSwing)
            {
                _heardSwing = _brain.Swing;
                if (_heardSwing >= 0)
                {
                    BossSounds.Do(lib => lib.StagRake, transform.position);
                }
            }
        }

        void Stir(float dt)
        {
            ShowLine();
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
            switch (_brain.Phase)
            {
                case StagPhase.Rise when t > 0.6f && t < 3.1f:
                    // Moss and old leaves come off it.
                    if (Random.value < (t > 2f ? 0.7f : 0.3f))
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + right * Random.Range(-1f, 1f) + ahead * Random.Range(-2f, 2.4f) + Vector3.up * Random.Range(1.4f, 4f), Vector3.up * 0.4f, Moss, Gold, 2, 2.4f, 0.14f);
                    }

                    break;
                case StagPhase.Scrape:
                case StagPhase.Turn when _brain.Speed <= 2f:
                    // What it blows and scrapes along the floor lies the way it will run.
                    float far = _court.ToEdge(_brain.Position, _brain.Forward, 0.4f);
                    float reach = _lined ? far : Mathf.Lerp(3f, Mathf.Max(3f, far), t / _brain.ScrapeFor);
                    for (int i = 0; i < (_lined ? 5 : 2); i++)
                    {
                        Vector3 from = at + ahead * Random.Range(2f, Mathf.Max(2f, reach)) + right * (_config.RunHalfWidth * Random.Range(0.75f, 1f) * (Random.value < 0.5f ? -1f : 1f));
                        _dust.Throw(from, from + ahead * Random.Range(0.8f, 1.8f) + Vector3.up * Random.Range(0.05f, 0.2f), _lined ? 0.34f : 0.26f, 0.5f);
                    }

                    break;
                case StagPhase.Run:
                case StagPhase.Gather when _brain.Speed > 6f:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 from = at + right * (side * 0.7f) + ahead * Random.Range(-1.5f, 1.2f);
                        _dust.Throw(from, from - ahead * Random.Range(0.4f, 1.2f) + right * (side * Random.Range(0.6f, 1.6f)) + Vector3.up * Random.Range(0.3f, 0.9f), 0.44f, 0.6f);
                    }

                    CameraShake.Add(0.02f);
                    break;
                case StagPhase.Brake when _brain.Speed > 2f:
                case StagPhase.Turn when _brain.Speed > 2f:
                case StagPhase.Shift when _brain.IsSliding:
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 from = at + ahead * 1.6f + right * Random.Range(-0.9f, 0.9f);
                        _dust.Throw(from, from + ahead * Random.Range(1f, 2.6f) + Vector3.up * Random.Range(0.2f, 0.7f), 0.45f, 0.6f);
                    }

                    break;
                case StagPhase.Rake when _brain.Swing >= 0:
                    Vector3 way = Quaternion.AngleAxis(_brain.SwingAngle, Vector3.up) * ahead;
                    for (int i = 0; i < 3; i++)
                    {
                        _dust.Throw(at + way * Random.Range(2f, 3.6f) + Vector3.up * 0.3f, at + way * (_config.RakeReach * Random.Range(0.85f, 1f)) + Vector3.up * 0.5f, 0.4f, 0.5f);
                    }

                    break;
                case StagPhase.Kick when t > 0.5f && t < 0.6f:
                    _dust.Fan(at - ahead * 1.4f, -ahead, _config.KickAngle, _config.KickReach - 1.4f, 18, 0.55f);
                    break;
                case StagPhase.Toss when t > 0.36f && t < 0.46f:
                    _dust.Fan(at + ahead * 1.6f, ahead, 40f, 3f, 12, 0.45f);
                    break;
                case StagPhase.Leap when _brain.IsLeaping:
                    _dust.Gust(Ground(_brain.LandsAt), _config.LandRadius, Mathf.Clamp01((t - StagBrain.LeapUp) / _config.LeapTime), 0.03f);
                    break;
            }
        }

        /// <summary>From here on it no longer turns: both its lanterns spray sparks, no stars, for those ask for a parry; and all it blows along the floor lies in one line.</summary>
        void ShowLine()
        {
            float time = _brain.Phase == StagPhase.Scrape ? _brain.ScrapeFor : _brain.Phase == StagPhase.Turn ? _brain.TurnFor : -1f;
            bool lined = time > 0f && _brain.PhaseTime >= time - _config.AimLock;
            if (lined && !_lined)
            {
                BossSounds.Warn(lib => lib.BellHollow, transform.position, 0.8f);
                foreach (Transform lantern in _lanterns)
                {
                    ShardBurst.Spawn(_debrisMaterial, lantern.position, Vector3.up * 0.6f, Gold, Color.white, 8, 4.5f, 0.12f);
                }
            }

            _lined = lined;
        }

        // ---- Looks ------------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);

        /// <summary>A gait that keeps pace with the ground.</summary>
        void Gait(string name, float drawnFor, float speed, float fade, float dt)
        {
            float length = Clip(name).length;
            _stride = (_stride + dt * speed / drawnFor / length) % 1f;
            Pose(name, _stride * length, fade, dt);
        }

        void Present(float dt)
        {
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, Quaternion.Euler(0f, _brain.Heading, 0f));
            _touchable.enabled = _brain.IsThere;
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case StagPhase.Asleep:
                    Pose("Wake", 0f, 0f, dt);
                    break;
                case StagPhase.Rise:
                    Pose("Wake", t, 0f, dt);
                    break;
                case StagPhase.Shift when _brain.IsSliding:
                    Pose("Brake", t, 0.06f, dt);
                    break;
                case StagPhase.Stalk:
                case StagPhase.Shift:
                    if (_brain.Speed < 0.5f)
                    {
                        Pose("Idle", t % 2f, 0.16f, dt);
                    }
                    else
                    {
                        bool trots = _brain.Speed > 3.8f;
                        Gait(trots ? "Trot" : "Walk", trots ? TrotClip : WalkClip, _brain.Speed, 0.16f, dt);
                    }

                    break;
                case StagPhase.Scrape:
                    Pose("Scrape", t * 1.2f / _brain.ScrapeFor, 0.12f, dt);
                    break;
                case StagPhase.Turn:
                    // It slides round and is off again: braced first, then the end of the scrape.
                    float braced = _config.BrakeTime + 0.1f;
                    if (t < braced)
                    {
                        Pose("Brake", t, 0.06f, dt);
                    }
                    else
                    {
                        Pose("Scrape", Mathf.Lerp(0.55f, 1.2f, (t - braced) / Mathf.Max(0.05f, _brain.TurnFor - braced)), 0.14f, dt);
                    }

                    break;
                case StagPhase.Run:
                    Gait("Drive", RunClip, _brain.Speed, 0.08f, dt);
                    break;
                case StagPhase.Brake:
                    Pose("Brake", Stretched(t, 0.4f, _brain.OpenFor, 52 / 30f), 0.06f, dt);
                    break;
                case StagPhase.Snag:
                    Pose("Snag", t * 4f / _brain.OpenFor, 0.03f, dt);
                    break;
                case StagPhase.Rake:
                    Pose(_brain.RakesTwice ? "RakeTwice" : "Rake", t, 0.12f, dt);
                    break;
                case StagPhase.Slam:
                    Pose("Slam", t, 0.12f, dt);
                    break;
                case StagPhase.Stomp:
                    Pose("Stomp", t, 0.12f, dt);
                    break;
                case StagPhase.Leap:
                    Pose("Leap", t < StagBrain.LeapUp ? t : Mathf.Lerp(LeapFrom, LeapTo, (t - StagBrain.LeapUp) / _config.LeapTime), 0.08f, dt);
                    break;
                case StagPhase.Land when t < SettleTime:
                    Pose("Slam", 32 / 30f + t, 0.05f, dt);
                    break;
                case StagPhase.Land:
                    // It stands and blows, as after a run.
                    Pose("Brake", Mathf.Lerp(18 / 30f, 52 / 30f, (t - SettleTime) / Mathf.Max(0.1f, _brain.LandFor - SettleTime)), 0.16f, dt);
                    break;
                case StagPhase.Pant:
                    // The same, out of any other attack.
                    Pose("Brake", Mathf.Lerp(18 / 30f, 52 / 30f, t / Mathf.Max(0.1f, _brain.OpenFor)), 0.2f, dt);
                    break;
                case StagPhase.Toss:
                    Pose("Toss", t, 0.08f, dt);
                    break;
                case StagPhase.Kick:
                    Pose("Kick", t, 0.1f, dt);
                    break;
                case StagPhase.Reel:
                    Pose("Reel", Stretched(t, 0.45f, _config.ReelOpen, 56 / 30f), 0.06f, dt);
                    break;
                case StagPhase.Gather when _brain.Speed > 1f:
                    Gait("Drive", RunClip, Mathf.Max(8f, _brain.Speed), 0.14f, dt);
                    break;
                case StagPhase.Gather:
                    Pose("Idle", t % 2f, 0.14f, dt);
                    break;
                case StagPhase.Peal:
                    Pose("Peal", t % 1f, 0.24f, dt);
                    break;
                case StagPhase.Kneel:
                    Pose("Kneel", t, 0.12f, dt);
                    break;
            }

            Jolt(dt);
            Cue();
            CueHeavy();
            ShowShade();
            ShowEchoes(dt);
        }

        /// <summary>The first part of a clip as it is, the rest over as long as it takes here.</summary>
        static float Stretched(float t, float asDrawn, float takes, float drawn) => t < asDrawn ? t : Mathf.Lerp(asDrawn, drawn, (t - asDrawn) / Mathf.Max(0.05f, takes - asDrawn));

        /// <summary>A glint on its rack just before it can be parried.</summary>
        void Cue()
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToRack(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            // On the side that leads the swing.
            bool second = _brain.PhaseTime > 1f;
            ParryCue.Show(_glint, _lanterns[second ? 0 : 1].position, BossNumbers.RealTime(soonest, _brain.Tell), _config.ParryCueTime);
        }

        /// <summary>The splinters that burst apart, on whatever comes at somebody whole: no parry holds that (N306).</summary>
        void CueHeavy()
        {
            float soonest = 0f, echoes = 0f;
            int runs = 0;
            foreach (BossTarget target in _targets)
            {
                if (!target.Alive)
                {
                    continue;
                }

                float time = _brain.TimeToHeavy(target.Position), again = _brain.Wood.TimeToEcho(target.Position, out int which);
                soonest = time > 0f && (soonest <= 0f || time < soonest) ? time : soonest;
                if (again > 0f && (echoes <= 0f || again < echoes))
                {
                    echoes = again;
                    runs = which;
                }
            }

            var ahead = new Vector3(_brain.Forward.x, 0f, _brain.Forward.y);
            Vector3 at = _brain.Phase switch
            {
                StagPhase.Slam => transform.position + ahead * _config.SlamAhead + Vector3.up * 1.6f,
                StagPhase.Leap => transform.position + Vector3.up * 1.2f,
                StagPhase.Kick => transform.position - ahead * 2f + Vector3.up * 1.2f,
                _ => (_lanterns[0].position + _lanterns[1].position) * 0.5f,
            };
            ParryCue.ShowHeavy(_heavy, at, BossNumbers.RealTime(soonest, _brain.Tell));

            // The wood keeps everybody's time.
            StagWood.EchoRun echo = _brain.Wood.Echo(runs);
            ParryCue.ShowHeavy(_echoHeavy, Ground(echo.Position(_config.RunSpeed) + echo.Way * _config.RackReach * 0.7f) + Vector3.up * 1.8f, echoes);
        }

        /// <summary>Its head is thrown back against the swing, and comes on again.</summary>
        void Jolt(float dt)
        {
            if (_jolt <= 0f || _neck == null)
            {
                return;
            }

            _jolt -= dt;
            float share = Mathf.Clamp01(_jolt / JoltTime);
            _neck.Rotate(Vector3.up, JoltAngle * share * share, Space.World);
        }

        /// <summary>Under it while it leaps, where it will come down.</summary>
        void ShowShade()
        {
            if (_brain.IsLeaping)
            {
                float u = Mathf.Clamp01((_brain.PhaseTime - StagBrain.LeapUp) / _config.LeapTime);
                _shade.Lay(Ground(_brain.LandsAt) + Vector3.up * 1.2f, 3f, _config.LandRadius * Mathf.Lerp(0.35f, 1f, u));
            }
            else if (_shade.IsShown)
            {
                _shade.Hide();
            }
        }

        /// <summary>
        /// An echo is heard gathering, and the floor stirs where that run began; nothing of it is seen until it runs. It goes out
        /// where that run ended. One that parts from the stag for somebody else stands there and scrapes from the first moment on, or nobody could
        /// know whom it means.
        /// </summary>
        void ShowEchoes(float dt)
        {
            for (int i = 0; i < _echoes.Length; i++)
            {
                StagWood.EchoRun run = _brain.Wood.Echo(i);
                Echo echo = _echoes[i];
                bool runs = run.Used && run.Age >= 0f, gathers = run.Used && !runs, seen = runs || gathers && run.Hunts >= 0;
                if (echo.Body.activeSelf != seen)
                {
                    echo.Body.SetActive(seen);
                }

                if (gathers)
                {
                    Vector3 from = Ground(run.From);
                    if (!_heard[i])
                    {
                        BossSounds.Warn(lib => lib.StagRun, from, 0.8f, 1.15f);
                    }

                    _dust.DrawIn(from, 2.6f, Mathf.Clamp01(1f + run.Age / _config.EchoDelay), dt);
                }

                _heard[i] = gathers;
                if (!seen)
                {
                    continue;
                }

                echo.Body.transform.SetPositionAndRotation(Ground(run.Position(_config.RunSpeed)), Quaternion.LookRotation(new Vector3(run.Way.x, 0f, run.Way.y)));
                float past = run.Age - run.Length / _config.RunSpeed;
                float stands = run.Age + _config.EchoDelay;
                float fade = past > 0f ? 1f - Mathf.Clamp01(past / StagWood.EchoFade) : Mathf.Clamp01((run.Hunts >= 0 ? stands : run.Age) / EchoForms);
                AnimationClip drive = Clip("Drive");
                echo.Poser.Pose(runs ? drive : Clip("Scrape"), runs ? run.Age % drive.length : stands * 1.2f / _config.EchoDelay, 0.06f, dt);
                echo.Block.SetFloat(FadeId, Mathf.SmoothStep(0f, 1f, fade));
                foreach (Renderer renderer in echo.Renderers)
                {
                    renderer.SetPropertyBlock(echo.Block);
                }
            }
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _starLeft, _starRight, _rackPart, _bellsPart;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet, core: 0.3f);
            _starLeft = _zones.Weak("star_l", "body", new Vector3(-0.42f, 2.8f, -0.06f), 1.2f);
            _starRight = _zones.Weak("star_r", "body", new Vector3(0.42f, 2.8f, -0.06f), 1.2f);
            _rackPart = _zones.Plate("rack", "head", new Vector3(0f, 5f, 2f));
            _bellsPart = _zones.Plate("bells", "neck", new Vector3(0f, 3.6f, 1.2f));
        }

        void LateUpdate()
        {
            bool there = _brain.IsThere, open = there && _brain.IsOpen;
            _starLeft.Kind = _starRight.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _starLeft.Wide = _starRight.Wide = open;
            _rackPart.Kind = _bellsPart.Kind = there && !open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
