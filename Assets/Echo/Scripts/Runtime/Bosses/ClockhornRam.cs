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
    /// The Clockhorn Ram in the scene: runs the <see cref="RamBrain"/>, poses the model from its clips, and hits through the
    /// players' normal defence. Nothing is drawn on the ground to show where it will strike (D49): its horns click once for each
    /// run to come, snow flies where its hooves strike, its wind drives streaks of snow, and the avalanche throws snow ahead of itself.
    /// Blows from the front ring on its horns and smashes from the air on the shell of its back, until it is open. Echoes of the players
    /// count wherever they strike it, and enough of them bring it to its knees (<see cref="BossStrain"/>).
    /// </summary>
    public sealed class ClockhornRam : MonoBehaviour, IHittable, IBossNotice
    {
        [SerializeField] RamConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Called away from its own ground: there is no slope for an avalanche, its boulders fall soon after it has come, and no piece of the crown is left.")]
        [SerializeField] bool _isGuest;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 17f;
        [SerializeField] Vector2[] _wallCentres = new Vector2[0];
        [SerializeField] float[] _wallHalves = new float[0];
        [SerializeField] float[] _wallYaws = new float[0];

        [Tooltip("Where it waits on the slope while the avalanche runs.")]
        [SerializeField] Vector3 _perch;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("The right and the left horn's coil.")]
        [SerializeField] Transform[] _coils = new Transform[0];
        [SerializeField] Collider _touchable;

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] Material _snowMaterial;
        [SerializeField] BossBar _bar;

        // The ground speeds its clips were drawn for (m/s).
        const float WalkClip = 2.6f, TrotClip = 6.5f, RunClip = 17f;
        const float RoarFrom = 58 / 30f, RoarLength = 1.15f;

        // In "Wake" it shakes itself from here on, lifts its head and bellows. In "Wind" its head is down by then, and it is about to run.
        const float ShakeFrom = 40 / 30f, ShakeLength = 0.6f, HeadLifts = 50 / 30f, HeadDown = 26 / 30f, AboutToRun = 44 / 30f, RunsAt = 2f;

        /// <summary>How fast its horns' wheels turn in the wind it makes, and while its spring clicks twelve times (degrees a second).</summary>
        const float GaleSpin = 1500f, NotchSpin = 420f, SpinsUp = 1800f;

        /// <summary>The players' splinters circle this far from the middle of its body (m).</summary>
        const float StrainRadius = 2.4f;

        /// <summary>In its skid, from where it has come to a stop and only sways (s).</summary>
        const float SwayFrom = 0.6f;
        const float CrestOver = 1.2f;

        /// <summary>From its last blow until it lies there, and bursts (s).</summary>
        const float FallTime = 1.7f;

        /// <summary>Half of how thick a fallen boulder is (m).</summary>
        const float BoulderHalfDepth = 1.1f;

        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);
        /// <summary>A parry that only holds its horns off throws its head back this far (degrees), and they come again after this long (s).</summary>
        const float JoltAngle = 22f, JoltTime = 0.32f;

        static readonly Color Snow = new Color(0.97f, 0.98f, 1f);
        static readonly Color SnowShade = new Color(0.72f, 0.74f, 0.98f);
        static readonly Color Violet = new Color(0.62f, 0.34f, 1f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<BossTarget> _exposed = new List<BossTarget>();
        readonly List<WaterRing> _rings = new List<WaterRing>();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        RamBrain _brain;
        RamCourt _court;
        RingWaves _waves;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _dust;
        StarFlash _glint, _heavy;
        RamGust _gust;
        BossMemory _memory;
        BossStrain _strain;
        SoundHandle _wind;
        Transform _head;
        float _spin, _spinSpeed;
        float _echoStride;
        float _jolt;
        float _floor;
        float _stride;
        float _roar;
        float _puff;
        RamPhase _heard;
        int _heardSwing = -1;
        bool _rang;
        bool _counted;
        BossShatter _shatter;
        BossCrownDrop _crownDrop;
        Vector3 _rangAt, _rangWay;

        public RamBrain Brain => _brain;
        public RamConfig Config => _config;
        public RamCourt Court => _court;
        public RingWaves Waves => _waves;
        public Health Health => _health;
        public DustCloud Dust => _dust;
        public float Floor => _floor;

        /// <summary>Its head, for a camera that looks it in the face.</summary>
        public Transform Eye => _head;

        /// <summary>Its echo as it is seen, and what the players' echoes have left on it.</summary>
        public BossMemory Memory => _memory;
        public BossStrain Strain => _strain;
        public bool IsFolded => _brain.Phase == RamPhase.Folded;
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;

        /// <summary>Players it has caught, itself or its rings or the avalanche, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>What happened in this frame, for those who show the court or send its herd.</summary>
        public event System.Action<RamEvent> Happened;

        /// <summary>Back under the snow after a wipe.</summary>
        public event System.Action Restored;

        void Awake()
        {
            _floor = transform.position.y;
            _court = new RamCourt(_middle, _radius, _wallCentres, _wallHalves, _wallYaws);
            _brain = new RamBrain(_config, _court, new Vector2(_perch.x, _perch.z), _perch.y - _floor, Random.Range(1, int.MaxValue));
            if (_isGuest)
            {
                _brain.StaysDown = true;
                _brain.Reset();
            }

            _brain.Floor = _floor;
            _waves = new RingWaves(_config.RingSpeed, _config.RingHalfWidth, _config.RingHeight, _config.RingReach, _floor);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            // Before anything is added to its body. The file faces the other way, so the copy must be turned as the model is.
            _memory = new BossMemory(transform.parent, _animator.gameObject, 1, _glintMaterial);
            _memory.Root(0).GetChild(0).localRotation = _animator.transform.localRotation;
            _poser = new ClipPoser(_animator, "Clockhorn Ram");
            _reel = new HitReel(_animator.gameObject, white: 0.35f);
            PrepareZones();
            _dust = new DustCloud(transform.parent, _debrisMaterial, Snow, SnowShade, 900);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            _gust = new RamGust(transform.parent, _debrisMaterial);
            Transform[] bones = _animator.GetComponentsInChildren<Transform>();
            _head = System.Array.Find(bones, bone => bone.name == "head");
            _strain = BossStrain.On(System.Array.Find(bones, bone => bone.name == "body"), StrainRadius, () => _joinManager.Players.Count);
            _memory.Strain = _strain;
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _memory?.Destroy();
            foreach (WaterRing ring in _rings)
            {
                ring.Destroy();
            }
        }

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            _brain.Together = Difficulty.Together(players);
            _brain.Pressure = Difficulty.Pressure(players);
            _brain.Chain.Set();
            _brain.Tricks = BossChain.Singly ? 0f : Difficulty.BossTricks;
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.GoOnFrom(left);
            _brain.Begin();
            _bar.Show(_health.Fraction);
        }

        /// <summary>It fell long ago: only its piece of the crown is still there, unless somebody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Fold();
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(new Vector3(_middle.x, _floor, _middle.y), _joinManager.Players, "Clockhorn Ram", shardNumber: 5);
            }

            gameObject.SetActive(false);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _waves.Clear();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reel.Clear();
            _memory.Clear();
            _strain.Clear();
            _wind.Stop();
            _roar = _jolt = _spinSpeed = 0f;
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
            float damage = hit.Damage * _brain.Share(new Vector2(-hit.Direction.x, -hit.Direction.z), fromAbove, hit.IsEcho);
            float taken = _brain.Allows(_health.Fraction, BossNumbers.Taken(damage) / _health.Max) * _health.Max;
            Vector3 at = transform.position + Vector3.up * (fromAbove ? 3.4f : 1.9f) - hit.Direction * 1.3f;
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
            _strain.Strike(hit);
            if (!hit.IsEcho)
            {
                _brain.Hurt(damage, hit.AttackerIndex); // it can't tell where an echo's blow came from, and answers nobody for it
            }

            _brain.Lost(_health.Fraction);
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.4f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up, Snow, _brain.IsOpen ? Violet : Gold, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Fold();
                _waves.Clear();
                _memory.Break(0);
                _strain.Clear();
                _wind.Stop();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2.4f, Vector3.up, Violet, Color.white, 44, 9f, 0.28f);
                _shatter = BossShatter.Play(_animator.gameObject, _debrisMaterial, Gold, SnowShade, FallTime);
                if (!_isGuest)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Clockhorn Ram", shardNumber: 5, delay: FallTime + 0.4f, debrisMaterial: _debrisMaterial);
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
            if (_memory.IsBroken(0))
            {
                _brain.EchoStruck();
            }

            if (_strain.IsDue && _brain.GivesWay())
            {
                _strain.Spend();
            }

            float dt = BossNumbers.Clock(_reel.Tick(Time.deltaTime), _brain.Tell);
            foreach (RamHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (RamEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            Hear();

            // The snow does not stop because a sword bit.
            foreach (int id in _brain.TickSlides(Time.deltaTime, _targets))
            {
                Hit(players[id], _config.SlideDamage, Vector3.forward, _config.SlideKnockback);
            }

            foreach (int wall in _brain.Slides.Broken)
            {
                Vector2 at = _court.Centre(wall);
                Happened?.Invoke(new RamEvent(RamEventKind.WallBroken, at, wall));
            }

            Collect();
            foreach (int id in _waves.Tick(Time.deltaTime, _exposed))
            {
                Vector3 away = players[id].transform.position - Ground(NearestRing(players[id].transform.position));
                away.y = 0f;
                Hit(players[id], _config.RingDamage, away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back, _config.RingKnockback);
            }

            Blow(players, dt);
            Present(dt);
            Stir(dt);
            KeepClear(players);
            _memory.Tick(Time.deltaTime);
        }

        /// <summary>Its wind moves everybody who stands in it, and the snow in the air with them.</summary>
        void Blow(IReadOnlyList<PlayerController> players, float dt)
        {
            foreach (PlayerController player in players)
            {
                if (player != null)
                {
                    Vector2 push = _brain.Drift(new Vector2(player.transform.position.x, player.transform.position.z)) * dt;
                    player.Shove(new Vector3(push.x, 0f, push.y));
                }
            }

            _gust.Tick(_brain, _floor, dt);
        }

        void Strike(PlayerController player, in RamHit hit)
        {
            (float damage, float knockback) = hit.Blow switch
            {
                RamBlow.Sweep => (_config.SweepDamage, _config.SweepKnockback),
                RamBlow.Stamp => (_config.StampDamage, _config.StampKnockback),
                RamBlow.Kick => (_config.KickDamage, _config.KickKnockback),
                RamBlow.Landing => (_config.LandDamage, _config.StampKnockback),
                RamBlow.Stones => (_config.BurstDamage, _config.RingKnockback),
                RamBlow.Rock => (_config.RockDamage, _config.RockKnockback),
                RamBlow.Boulder => (_config.BoulderDamage, _config.BoulderKnockback),
                RamBlow.Blast => (_config.GaleDamage, _config.GaleKnockback),
                RamBlow.TollHorns => (_config.TollHornDamage, _config.SweepKnockback),
                RamBlow.TollHooves => (_config.TollHoofDamage, _config.StampKnockback),
                RamBlow.Furrow => (_config.FurrowDamage, _config.FurrowKnockback),
                RamBlow.Echo => (_config.EchoDamage, _config.EchoKnockback),
                _ => (_config.RunDamage, _config.RunKnockback),
            };
            Hit(player, damage, new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, horns: hit.Blow == RamBlow.Sweep || hit.Blow == RamBlow.TollHorns);
        }

        void Hit(PlayerController player, float damage, Vector3 push, float knockback, bool horns = false)
        {
            HitsDealt++;
            damage *= _brain.Together ? 1f : _config.AloneDamage;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), push, knockback, parryable: horns, parried: horns ? _brain.Parried : (System.Action)null, throws: true, from: transform.position));
        }

        /// <summary>The players as its rings see them: a wall in between keeps a ring off.</summary>
        void Collect()
        {
            _exposed.Clear();
            foreach (BossTarget target in _targets)
            {
                bool sheltered = _waves.Count > 0 && _court.Between(NearestRing(target.Position), new Vector2(target.Position.x, target.Position.z));
                _exposed.Add(new BossTarget(target.Id, target.Position, target.Alive && !sheltered, target.Plunging, target.Drinking));
            }
        }

        /// <summary>The middle of the ring whose crest is nearest to a player.</summary>
        Vector2 NearestRing(Vector3 player)
        {
            var at = new Vector2(player.x, player.z);
            Vector2 from = _brain.Position;
            float nearest = float.MaxValue;
            for (int i = 0; i < _waves.Count; i++)
            {
                float gap = Mathf.Abs((at - _waves.Centre(i)).magnitude - _waves.Radius(i));
                if (gap < nearest)
                {
                    nearest = gap;
                    from = _waves.Centre(i);
                }
            }

            return from;
        }

        /// <summary>Nobody stands inside it while it is on the ground. A run throws people aside by itself, and once it has burst there is nothing left to stand in (N312).</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Height > 0.5f || _brain.Phase == RamPhase.Drive || _brain.Phase == RamPhase.Above || _shatter != null && _shatter.IsGone)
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
                off -= ahead * Mathf.Clamp(Vector2.Dot(off, ahead), -_config.BodyBack, _config.BodyFront);
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : right;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        /// <summary>Nobody is left inside a boulder that has just come down.</summary>
        void PushOut(int wall)
        {
            float turn = _court.Yaw(wall) * Mathf.Deg2Rad;
            var across = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
            foreach (PlayerController player in _joinManager.Players)
            {
                var at = new Vector2(player.transform.position.x, player.transform.position.z);
                float inside = BoulderHalfDepth + player.BodyRadius - _court.Off(wall, at);
                if (!player.IsDead && inside > 0f)
                {
                    float side = Vector2.Dot(at - _court.Centre(wall), across);
                    Vector2 way = across * (Mathf.Sign(side) * (BoulderHalfDepth + player.BodyRadius + 0.05f - Mathf.Abs(side)));
                    player.Shove(new Vector3(way.x, 0f, way.y));
                }
            }
        }

        // ---- What it stirs up ---------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in RamEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case RamEventKind.Click:
                    // Each notch of the spring sounds higher: one hears how many runs it has wound up.
                    BossSounds.Warn(lib => lib.RamClick, at, 1f, 1f + 0.12f * one.Index);
                    CameraShake.Add(0.16f);
                    Spark(8);
                    break;
                case RamEventKind.Notch:
                    // Twelve of them, quick and higher and higher: nothing else sounds like that.
                    SoundPlayer.PlayCue(lib => lib.RamClick, volume: 0.85f, pitchJitter: 0f, cooldown: 0.05f, worldPos: at, rank: SoundRank.BossWarning, pitch: 0.8f + 0.07f * one.Index);
                    CameraShake.Add(0.05f);
                    Spark(3);
                    break;
                case RamEventKind.Stroke when !RamToll.IsHooves(one.Index):
                    BossSounds.Do(lib => lib.RamToll, at, 1f, RamToll.ComesBack(one.Index) ? 1.12f : 1f);
                    break;
                case RamEventKind.Stroke when one.Index < RamToll.Strokes - 1: // the twelfth sounds as its stamp does
                    BossSounds.Do(lib => lib.RamHooves, at, 0.95f, 1.12f);
                    CameraShake.Add(0.4f);
                    _dust.Ring(at, _config.TollRadius, 34, 0.55f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Snow, SnowShade, 10, 5f, 0.18f);
                    break;
                case RamEventKind.GaleRises:
                    _wind = SoundPlayer.PlayCue(lib => lib.RamGale, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at, rank: SoundRank.BossWarning);
                    break;
                case RamEventKind.Blast:
                    _wind.Stop();
                    BossSounds.Do(lib => lib.RamBlast, at, 1f);
                    CameraShake.Add(0.8f);
                    _dust.Ring(at, _config.GaleRadius, 80, 0.8f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, Snow, SnowShade, 30, 10f, 0.22f);
                    break;
                case RamEventKind.TornLoose:
                    _wind.Stop();
                    BossSounds.Warn(lib => lib.RamRoar, at, 1f, 1.2f);
                    CameraShake.Add(0.5f);
                    _dust.Ring(at, 3f, 26, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2f, Vector3.up, Snow, Gold, 20, 7f, 0.2f);
                    break;
                case RamEventKind.EchoParted:
                    BossSounds.Warn(lib => lib.RamRoar, at, 1f, 1.1f);
                    BossSounds.Warn(lib => lib.HollowTell, at, 1f, 0.8f);
                    CameraShake.Add(0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 2f, Vector3.up, Violet, Color.white, 30, 8f, 0.2f);
                    break;
                case RamEventKind.EchoClick:
                    BossSounds.Warn(lib => lib.RamClick, at, 1f, 1.7f);
                    break;
                case RamEventKind.EchoRuns:
                    BossSounds.Do(lib => lib.RamEchoRun, at, 1f);
                    break;
                case RamEventKind.EchoBroke:
                    _memory.Break(0);
                    BossSounds.Do(lib => lib.EchoBreak, at, 0.9f, 0.85f);
                    CameraShake.Add(one.Index >= 0 ? 0.35f : 0.15f);
                    break;
                case RamEventKind.Launch:
                    BossSounds.Do(lib => lib.RamRun, at, 1f);
                    CameraShake.Add(0.3f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 34f, 5f, 26, 0.6f);
                    break;
                case RamEventKind.Hooves:
                    BossSounds.Do(lib => lib.RamHooves, at);
                    CameraShake.Add(0.6f);
                    _waves.Send(one.At, 1.6f);
                    _dust.Ring(at, _config.StampRadius, 46, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Snow, SnowShade, 16, 6f, 0.2f);
                    break;
                case RamEventKind.Landed:
                    BossSounds.Do(lib => lib.RamHooves, at, 1f, 0.85f);
                    CameraShake.Add(0.9f);
                    _waves.Send(one.At, 2f);
                    _dust.Ring(at, _config.LandRadius, 56, 0.8f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Snow, SnowShade, 26, 8f, 0.24f);
                    break;
                case RamEventKind.Stopped:
                    // Its head flies back, and the horns come again all the same.
                    _jolt = JoltTime;
                    CameraShake.Add(0.2f);
                    ShardBurst.Spawn(_debrisMaterial, _coils[1].position, Vector3.up * 0.6f, Gold, Color.white, 10, 5f, 0.12f);
                    break;
                case RamEventKind.WallBroken:
                    CameraShake.Add(0.8f);
                    break;
                case RamEventKind.BouldersCalled:
                    BossSounds.Warn(lib => lib.RamRoar, _brain.Phase == RamPhase.Above ? _perch : at);
                    if (_brain.Phase == RamPhase.Above)
                    {
                        _roar = RoarLength;
                    }

                    CameraShake.Add(0.4f);
                    break;
                case RamEventKind.RockDown when one.Index >= 0:
                    PushOut(one.Index);
                    break;
                case RamEventKind.PerchStomp:
                    // Each deeper and louder than the one before. It sounds from halfway down: the whole slope rings with it.
                    // The mountain answers in three steps, and once more in three before every further slide: after the heaviest the snow comes.
                    float weight = StompWeight(one.Index);
                    int step = one.Index < _config.Stomps ? one.Index * 3 / _config.Stomps : (one.Index - _config.Stomps) % 3;
                    BossSounds.Warn(lib => lib.PerchStomp(step), Vector3.Lerp(_perch, Ground(_middle), 0.5f), Mathf.Lerp(0.85f, 1f, weight), Mathf.Lerp(1.08f, 0.95f, weight));
                    CameraShake.Add(Mathf.Lerp(0.25f, 0.95f, weight));
                    _dust.Ring(_perch, Mathf.Lerp(2.4f, 5f, weight), Mathf.RoundToInt(Mathf.Lerp(16f, 40f, weight)), Mathf.Lerp(0.5f, 0.8f, weight));
                    ShardBurst.Spawn(_debrisMaterial, _perch + Vector3.up * 0.2f, Vector3.up, Snow, SnowShade, Mathf.RoundToInt(Mathf.Lerp(8f, 22f, weight)), Mathf.Lerp(5f, 9f, weight), 0.22f);
                    break;
                case RamEventKind.SlideSent:
                    BossSounds.Warn(lib => lib.RamRoar, _perch, 1f, 0.9f);
                    _roar = RoarLength;
                    CameraShake.Add(0.65f);
                    break;
            }
        }

        /// <summary>How near the slope is to breaking with this stomp, 0 to 1.</summary>
        public float StompWeight(int stomp) => Mathf.Clamp01(stomp / Mathf.Max(1f, _config.Stomps - 1f));

        /// <summary>Its horns' wheels spark.</summary>
        void Spark(int count)
        {
            foreach (Transform coil in _coils)
            {
                ShardBurst.Spawn(_debrisMaterial, coil.position, Vector3.up * 0.6f, Gold, Color.white, count, 5f, 0.13f);
            }
        }

        /// <summary>A new move begins, or its horns come round.</summary>
        void Hear()
        {
            if (_brain.Phase != _heard)
            {
                _heard = _brain.Phase;
                switch (_heard)
                {
                    case RamPhase.Sweep:
                        BossSounds.Warn(lib => lib.RamSweepTell, transform.position);
                        break;
                    case RamPhase.Stamp:
                        BossSounds.Warn(lib => lib.RamSweepTell, transform.position, 1f, 0.8f);
                        break;
                    case RamPhase.Kick:
                        BossSounds.Warn(lib => lib.RamSweepTell, transform.position, 0.9f, 1.25f);
                        break;
                    case RamPhase.Jam:
                        BossSounds.Do(lib => lib.RamCrash, transform.position, 1f);
                        break;
                    case RamPhase.Reel:
                        _wind.Stop();
                        break;
                }
            }

            if (_brain.Swing != _heardSwing)
            {
                _heardSwing = _brain.Swing;
                if (_heardSwing >= 0)
                {
                    BossSounds.Do(lib => lib.RamSweep, transform.position);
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
            switch (_brain.Phase)
            {
                case RamPhase.Rise when t > 0.6f && t < 2f:
                    _dust.Scuff(at + right * Random.Range(-1.6f, 1.6f) + ahead * Random.Range(-2.4f, 2.4f) + Vector3.up * 0.6f, 1.6f, 3, 0.5f);
                    break;
                case RamPhase.Wind when t > 0.3f && t < 0.75f:
                    // A hoof scrapes.
                    Vector3 hoof = at + ahead * 0.9f + right * 0.7f;
                    _dust.Throw(hoof, hoof - ahead * Random.Range(1f, 2.4f) + right * Random.Range(-0.4f, 0.4f) + Vector3.up * 0.4f, 0.34f, 0.5f);
                    break;
                case RamPhase.Drive:
                case RamPhase.Leave when _brain.Height < 0.1f:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 from = at + right * (side * 0.8f) + ahead * Random.Range(-1.5f, 1.2f);
                        _dust.Throw(from, from - ahead * Random.Range(0.4f, 1.2f) + right * (side * Random.Range(0.6f, 1.6f)) + Vector3.up * Random.Range(0.4f, 1f), 0.5f, 0.7f);
                    }

                    if (_brain.Furrow.Flies)
                    {
                        Furrow(at, ahead, right);
                    }

                    CameraShake.Add(0.02f);
                    break;
                case RamPhase.Wheel when _brain.Speed > 2f:
                case RamPhase.Skid when _brain.Speed > 2f:
                case RamPhase.Shift when _brain.IsSliding:
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 from = at + ahead * 1.6f + right * Random.Range(-1.2f, 1.2f);
                        _dust.Throw(from, from + ahead * Random.Range(1f, 2.6f) + Vector3.up * Random.Range(0.3f, 0.9f), 0.5f, 0.7f);
                    }

                    break;
                case RamPhase.Jam:
                    if (Random.value < 0.25f)
                    {
                        Vector3 brow = at + ahead * 2.6f + Vector3.up * 1.2f;
                        _dust.Throw(brow, brow + Random.insideUnitSphere * 1.2f, 0.3f, 0.6f);
                    }

                    break;
                case RamPhase.Sweep when _brain.Swing >= 0:
                    Vector3 way = Quaternion.AngleAxis(_brain.SwingAngle, Vector3.up) * ahead;
                    for (int i = 0; i < 3; i++)
                    {
                        _dust.Throw(at + way * Random.Range(1.8f, 3.4f) + Vector3.up * 0.3f, at + way * (_config.SweepReach * Random.Range(0.85f, 1f)) + Vector3.up * 0.5f, 0.45f, 0.55f);
                    }

                    break;
                case RamPhase.Toll when !RamToll.IsHooves(_brain.Stroke) && _brain.StrokeIn < RamToll.HalfSwing:
                    Vector3 cut = Quaternion.AngleAxis(_brain.SwingAngle, Vector3.up) * ahead;
                    for (int i = 0; i < 3; i++)
                    {
                        _dust.Throw(at + cut * Random.Range(1.8f, 3.4f) + Vector3.up * 0.3f, at + cut * (_config.SweepReach * Random.Range(0.85f, 1f)) + Vector3.up * 0.5f, 0.45f, 0.55f);
                    }

                    break;
                case RamPhase.Gale when _brain.Draws > 0f:
                    _dust.DrawIn(at, _config.GaleRadius, _brain.Draws, 0.03f);
                    break;
                case RamPhase.Kick when t > 0.5f && t < 0.6f:
                    _dust.Fan(at - ahead * 1.4f, -ahead, _config.KickAngle, _config.KickReach - 1.4f, 18, 0.6f);
                    break;
                case RamPhase.Return:
                    // The air it pushes ahead of it.
                    _dust.Gust(Ground(_brain.LandsAt), _config.LandRadius, Mathf.Clamp01(t / _config.LeapTime), 0.03f);
                    break;
            }
        }

        /// <summary>The snow it throws up to both sides in the last part, as far as it hurts.</summary>
        void Furrow(Vector3 at, Vector3 ahead, Vector3 right)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 from = at + right * (side * _config.RunHalfWidth) + ahead * Random.Range(-0.4f, 0.4f) + Vector3.up * Random.Range(0.1f, 0.5f);
                    _dust.Throw(from, from + right * (side * (_config.FurrowWide - _config.RunHalfWidth) * Random.Range(0.85f, 1f)) + ahead * 0.5f + Vector3.up * Random.Range(0f, 0.4f), 0.8f, 0.6f);
                }
            }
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
            _roar = Mathf.Max(0f, _roar - dt);
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, Quaternion.Euler(0f, _brain.Heading, 0f));
            _touchable.enabled = _brain.IsThere;
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case RamPhase.Buried:
                    Pose("Wake", 0f, 0f, dt);
                    break;
                case RamPhase.Rise:
                    Pose("Wake", t, 0f, dt);
                    break;
                case RamPhase.Shift when _brain.IsSliding:
                    // Down on its haunches, as between two runs.
                    Pose("Wheel", t * 0.4f / _config.BrakeTime, 0.08f, dt);
                    break;
                case RamPhase.Stalk:
                case RamPhase.Shift:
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
                case RamPhase.Wind:
                    Pose("Wind", t, 0.12f, dt);
                    break;
                case RamPhase.Drive:
                    Gait("Drive", RunClip, _brain.Speed, 0.08f, dt);
                    break;
                case RamPhase.Wheel:
                    Pose("Wheel", t * 0.6f / _config.WheelTime, 0.08f, dt);
                    break;
                case RamPhase.Skid:
                    Pose("Skid", t < SwayFrom ? t : Mathf.Lerp(SwayFrom, 2f, (t - SwayFrom) / Mathf.Max(0.1f, _brain.SkidFor - SwayFrom)), 0.06f, dt);
                    break;
                case RamPhase.Pant:
                    // As after a run, once it has come to a stop.
                    Pose("Skid", Mathf.Lerp(SwayFrom, 2f, t / Mathf.Max(0.1f, _brain.PantFor)), 0.2f, dt);
                    break;
                case RamPhase.Jam:
                    // It strains against the stone until it is about to come free.
                    Pose("Jam", t < 0.4f ? t : Mathf.Lerp(0.4f, 112 / 30f, (t - 0.4f) / (_config.JamOpen - 0.4f)), 0.03f, dt);
                    break;
                case RamPhase.Stamp:
                    Pose("Stamp", t, 0.12f, dt);
                    break;
                case RamPhase.Sweep:
                    Pose("Sweep", t, 0.12f, dt);
                    break;
                case RamPhase.Kick:
                    Pose("Kick", t, 0.1f, dt);
                    break;
                case RamPhase.Gale:
                    // Its head goes down and stays there while it draws; as it lets go it throws it up and bellows.
                    float letsGo = _config.GaleAt;
                    Pose(t < letsGo ? "Wind" : "Wake", t < letsGo ? (t < HeadDown ? t : Mathf.Lerp(HeadDown, RunsAt, (t - HeadDown) / (letsGo - HeadDown))) : RoarFrom + t - letsGo, 0.1f, dt);
                    break;
                case RamPhase.Toll:
                    (string clip, float time) = RamToll.Pose(_config, _brain.Stroke, _brain.StrokeIn);
                    Pose(clip, time, 0.08f, dt);
                    break;
                case RamPhase.Part:
                    Pose("Wake", HeadLifts + t, 0.2f, dt);
                    break;
                case RamPhase.Shrug:
                    Pose("Wake", ShakeFrom + t * ShakeLength / _config.ShrugTime, 0.12f, dt);
                    break;
                case RamPhase.Reel:
                    Pose("Reel", t < 0.45f ? t : Mathf.Lerp(0.45f, 56 / 30f, (t - 0.45f) / (_config.ReelOpen - 0.45f)), 0.06f, dt);
                    break;
                case RamPhase.Leave when !_brain.IsLeaping:
                    Gait("Drive", RunClip, _brain.Speed, 0.12f, dt);
                    break;
                case RamPhase.Leave:
                case RamPhase.Return:
                    Pose("Leap", 0.27f + t * 0.63f / _config.LeapTime, 0.1f, dt);
                    break;
                case RamPhase.Above when _brain.ToStomp >= 0f:
                    // From one blow of its hooves to the next, as drawn between the two of its stamp.
                    Pose("Stamp", Mathf.Lerp(24f, 48f, _brain.ToStomp) / 30f, 0.1f, dt);
                    break;
                case RamPhase.Above when _roar > 0f:
                    Pose("Wake", RoarFrom + RoarLength - _roar, 0.2f, dt);
                    break;
                case RamPhase.Above:
                    Pose("Idle", t % 2f, 0.2f, dt);
                    break;
                case RamPhase.Folded:
                    Pose("Fold", t, 0.12f, dt);
                    break;
            }

            Jolt(dt);
            Spin(dt);
            PresentEcho(dt);
            Cue();
            CueHeavy();
            ShowRings();
        }

        /// <summary>The wheels in its horns turn on by themselves, on top of what the clips do with them.</summary>
        void Spin(float dt)
        {
            float wanted = _brain.Phase switch
            {
                RamPhase.Gale => GaleSpin * Mathf.Max(0.25f, _brain.Draws),
                RamPhase.Toll when _brain.Stroke == 0 => NotchSpin,
                _ => 0f,
            };
            _spinSpeed = Mathf.MoveTowards(_spinSpeed, wanted, SpinsUp * dt);
            _spin = Mathf.Repeat(_spin + _spinSpeed * dt, 360f);
            for (int i = 0; i < _coils.Length; i++)
            {
                _coils[i].Rotate(Vector3.up, i == 0 ? _spin : -_spin, Space.Self);
            }
        }

        /// <summary>Its echo, in the same clips: its head goes down, its horns click once, it runs.</summary>
        void PresentEcho(float dt)
        {
            RamEcho echo = _brain.Echo;
            if (!echo.IsThere)
            {
                _memory.Hide(0);
                return;
            }

            Quaternion facing = Quaternion.Euler(0f, echo.Heading, 0f);
            if (echo.State == RamEchoState.Runs)
            {
                AnimationClip run = Clip("Drive");
                _echoStride = (_echoStride + dt * _config.RunSpeed / RunClip / run.length) % 1f;
                _memory.Show(0, Ground(echo.Position), facing, run, _echoStride * run.length, 1f, 0.08f, dt);
            }
            else
            {
                float time = echo.Left > RamEcho.ClickBefore ? Mathf.Min(echo.StateTime, HeadDown) : Mathf.Lerp(AboutToRun, RunsAt, 1f - echo.Left / RamEcho.ClickBefore);
                _memory.Show(0, Ground(echo.Position), facing, Clip("Wind"), time, 1f, 0.12f, dt);
            }

            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? echo.TimeTo(new Vector2(target.Position.x, target.Position.z)) : -1f;
                soonest = time > 0f && (soonest <= 0f || time < soonest) ? time : soonest;
            }

            _memory.ShowHeavy(0, (_memory.Part(0, _coils[0]).position + _memory.Part(0, _coils[1]).position) * 0.5f, BossNumbers.RealTime(soonest, _brain.Tell));
        }

        /// <summary>A glint on its horns just before they can be parried.</summary>
        void Cue()
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToHorns(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            // On the horn that leads the swing.
            bool second = _brain.Phase == RamPhase.Toll ? RamToll.ComesBack(_brain.Stroke) : _brain.PhaseTime > 0.85f;
            ParryCue.Show(_glint, _coils[second ? 0 : 1].position, BossNumbers.RealTime(soonest, _brain.Tell), _config.ParryCueTime);
        }

        /// <summary>The splinters that burst apart, on whatever comes at somebody whole: no parry holds that (N306).</summary>
        void CueHeavy()
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToHeavy(target.Position) : -1f;
                soonest = time > 0f && (soonest <= 0f || time < soonest) ? time : soonest;
            }

            var ahead = new Vector3(_brain.Forward.x, 0f, _brain.Forward.y);
            Vector3 at = _brain.Phase switch
            {
                RamPhase.Stamp => transform.position + ahead * _config.StampAhead + Vector3.up * 1.6f,
                RamPhase.Toll => transform.position + ahead * _config.StampAhead + Vector3.up * 1.6f,
                RamPhase.Return => transform.position + Vector3.up * 1.2f,
                RamPhase.Kick => transform.position - ahead * 2.2f + Vector3.up * 1.2f,
                _ => (_coils[0].position + _coils[1].position) * 0.5f,
            };
            ParryCue.ShowHeavy(_heavy, at, BossNumbers.RealTime(soonest, _brain.Tell));
        }

        /// <summary>Its head is thrown back against the swing, and comes on again.</summary>
        void Jolt(float dt)
        {
            if (_jolt <= 0f || _head == null)
            {
                return;
            }

            _jolt -= dt;
            float share = Mathf.Clamp01(_jolt / JoltTime);
            _head.Rotate(Vector3.up, JoltAngle * share * share, Space.World);
        }

        void ShowRings()
        {
            while (_rings.Count < _waves.Count)
            {
                _rings.Add(new WaterRing(transform.parent, _snowMaterial, _snowMaterial, new Rect(_middle - Vector2.one * _radius, Vector2.one * (2f * _radius)), _floor, _config.RingHeight * CrestOver, round: true));
            }

            for (int i = 0; i < _rings.Count; i++)
            {
                if (i < _waves.Count)
                {
                    _rings[i].Show(_waves.Centre(i), _waves.Radius(i), _waves.Strength(i), ToTheWall);
                }
                else
                {
                    _rings[i].Hide();
                }
            }
        }

        /// <summary>A wave of snow breaks on the walls and doesn't go on behind them.</summary>
        float ToTheWall(Vector2 from, Vector2 way)
        {
            _court.Ahead(from, way, 0f, 99f, out float far);
            return far;
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _flankLeft, _flankRight, _horns, _back;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet);
            _flankLeft = _zones.Weak("flank_l", "body", new Vector3(-0.72f, 2.4f, -0.1f), 1.5f);
            _flankRight = _zones.Weak("flank_r", "body", new Vector3(0.72f, 2.4f, -0.1f), 1.5f);
            _horns = _zones.Plate("horns", "head", new Vector3(0f, 3.4f, 2.6f));
            _back = _zones.Plate("back", "body", new Vector3(0f, 3.2f, 0f));
        }

        void LateUpdate()
        {
            bool there = _brain.IsThere, open = there && _brain.IsOpen;
            _flankLeft.Kind = _flankRight.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _flankLeft.Wide = _flankRight.Wide = open;
            _horns.Kind = _back.Kind = there && !open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
