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
    /// run to come, snow flies where its hooves strike, and the avalanche throws snow ahead of itself. Blows from the front ring
    /// on its horns and smashes from the air on the shell of its back, until it is open.
    /// </summary>
    public sealed class ClockhornRam : MonoBehaviour, IHittable
    {
        [SerializeField] RamConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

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
        const float CrestOver = 1.2f;

        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);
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
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _dust;
        StarFlash _glint;
        float _floor;
        float _stride;
        float _roar;
        float _puff;
        bool _rang;
        bool _counted;
        bool _hopAwayStarted;
        float _hopTime;
        Vector3 _hopStartPos;
        BossCrownDrop _crownDrop;
        Vector3 _rangAt;

        public RamBrain Brain => _brain;
        public RamConfig Config => _config;
        public RamCourt Court => _court;
        public RingWaves Waves => _waves;
        public Health Health => _health;
        public DustCloud Dust => _dust;
        public float Floor => _floor;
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
            _brain = new RamBrain(_config, _court, new Vector2(_perch.x, _perch.z), _perch.y - _floor);
            _waves = new RingWaves(_config.RingSpeed, _config.RingHalfWidth, _config.RingHeight, _config.RingReach, _floor);
            _health = new Health(_config.MaxHealth);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            _poser = new ClipPoser(_animator, "Clockhorn Ram");
            _reel = new HitReel(_animator.gameObject, white: 0.35f);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Snow, SnowShade, 900);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            foreach (WaterRing ring in _rings)
            {
                ring.Destroy();
            }
        }

        public void Begin()
        {
            int partners = Mathf.Max(0, _joinManager.Players.Count - 1);
            _health = new Health(_config.MaxHealth + _config.PartnerHealth * partners);
            _brain.Together = partners > 0;
            _brain.HealthLeft = 1f;
            _brain.Begin();
            _bar.Show(_health.Fraction);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _waves.Clear();
            _health.Restore();
            _reel.Clear();
            _roar = 0f;
            _hopAwayStarted = false;
            _hopTime = 0f;
            if (_animator != null)
            {
                _animator.gameObject.SetActive(true);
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
            Vector3 at = transform.position + Vector3.up * (fromAbove ? 3.4f : 1.9f) - hit.Direction * 1.3f;
            if (damage <= 0f)
            {
                _rang = true;
                _rangAt = at;
                return false;
            }

            _counted = true;
            float beforeHealth = _health.Current;
            bool folded = _health.Damage(damage);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, folded);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
            _brain.Hurt(damage);
            _brain.HealthLeft = _health.Fraction;
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.4f, Mathf.RoundToInt(damage).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up, Snow, _brain.IsOpen ? Violet : Gold, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Fold();
                _waves.Clear();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2.4f, Vector3.up, Violet, Color.white, 44, 9f, 0.28f);
                _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Clockhorn Ram", shardNumber: 4, delay: 0.7f, debrisMaterial: _debrisMaterial);
                _hopAwayStarted = true;
                _hopTime = 0f;
                _hopStartPos = new Vector3(transform.position.x, _floor, transform.position.z);
            }

            return false;
        }

        /// <summary>One word for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
        void ShowRing()
        {
            if (_rang && !_counted)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _rangAt);
                FloatingText.Spawn(_rangAt + Vector3.up * 0.7f, "clink", new Color(0.8f, 0.8f, 0.8f));
                ShardBurst.Spawn(_debrisMaterial, _rangAt, Vector3.up + Random.insideUnitSphere * 0.4f, Gold, Color.white, 6, 4f, 0.1f);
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
            float dt = _reel.Tick(Time.deltaTime);
            foreach (RamHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (RamEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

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

            Present(dt);
            Stir(dt);
            KeepClear(players);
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
                _ => (_config.RunDamage, _config.RunKnockback),
            };
            Hit(player, damage, new Vector3(hit.Push.x, 0f, hit.Push.y), knockback, horns: hit.Blow == RamBlow.Sweep);
        }

        void Hit(PlayerController player, float damage, Vector3 push, float knockback, bool horns = false)
        {
            HitsDealt++;
            damage *= _brain.Together ? 1f : _config.AloneDamage;
            player.ReceiveHit(new IncomingHit(damage, push, knockback, parryable: horns, parried: horns ? _brain.Parried : (System.Action)null, throws: true));
        }

        /// <summary>The players as its rings see them: a wall in between keeps a ring off.</summary>
        void Collect()
        {
            _exposed.Clear();
            foreach (BossTarget target in _targets)
            {
                bool sheltered = _waves.Count > 0 && _court.Between(NearestRing(target.Position), new Vector2(target.Position.x, target.Position.z));
                _exposed.Add(new BossTarget(target.Id, target.Position, target.Alive && !sheltered));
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

        /// <summary>Nobody stands inside it while it is on the ground. A run throws people aside by itself.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Height > 0.5f || _brain.Phase == RamPhase.Drive || _brain.Phase == RamPhase.Above)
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

        // ---- What it stirs up ---------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in RamEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case RamEventKind.Click:
                    CameraShake.Add(0.16f);
                    foreach (Transform coil in _coils)
                    {
                        ShardBurst.Spawn(_debrisMaterial, coil.position, Vector3.up * 0.6f, Gold, Color.white, 8, 5f, 0.13f);
                    }

                    break;
                case RamEventKind.Launch:
                    CameraShake.Add(0.3f);
                    _dust.Fan(at, -new Vector3(_brain.Forward.x, 0f, _brain.Forward.y), 34f, 5f, 26, 0.6f);
                    break;
                case RamEventKind.Hooves:
                    CameraShake.Add(0.6f);
                    _waves.Send(one.At, 1.6f);
                    _dust.Ring(at, _config.StampRadius, 46, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Snow, SnowShade, 16, 6f, 0.2f);
                    break;
                case RamEventKind.Landed:
                    CameraShake.Add(0.9f);
                    _waves.Send(one.At, 2f);
                    _dust.Ring(at, _config.LandRadius, 56, 0.8f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Snow, SnowShade, 26, 8f, 0.24f);
                    break;
                case RamEventKind.WallBroken:
                    CameraShake.Add(0.8f);
                    break;
                case RamEventKind.WallsRaised:
                    _roar = RoarLength;
                    CameraShake.Add(0.55f);
                    break;
                case RamEventKind.PerchStomp:
                    CameraShake.Add(0.38f);
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.78f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: _perch);
                    _dust.Ring(_perch, 3.2f, 22, 0.55f);
                    ShardBurst.Spawn(_debrisMaterial, _perch + Vector3.up * 0.2f, Vector3.up, Snow, SnowShade, 10, 6f, 0.22f);
                    break;
                case RamEventKind.SlideSent:
                    _roar = RoarLength;
                    CameraShake.Add(0.65f);
                    break;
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

                    CameraShake.Add(0.02f);
                    break;
                case RamPhase.Wheel when _brain.Speed > 2f:
                case RamPhase.Skid when _brain.Speed > 2f:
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
                case RamPhase.Kick when t > 0.5f && t < 0.6f:
                    _dust.Fan(at - ahead * 1.4f, -ahead, _config.KickAngle, _config.KickReach - 1.4f, 18, 0.6f);
                    break;
                case RamPhase.Return:
                    // The air it pushes ahead of it.
                    _dust.Gust(Ground(_brain.LandsAt), _config.LandRadius, Mathf.Clamp01(t / _config.LeapTime), 0.03f);
                    break;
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
                case RamPhase.Stalk:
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
                    Pose("Skid", t * 2f / _config.SkidOpen, 0.06f, dt);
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
                case RamPhase.Above when _roar > 0f:
                    Pose("Wake", RoarFrom + RoarLength - _roar, 0.2f, dt);
                    break;
                case RamPhase.Above:
                    // Visibly stomps its hooves while triggering the mountain avalanche down onto the arena.
                    Pose("Stamp", Mathf.Repeat(t, 0.62f) * (34f / 30f / 0.62f), 0.1f, dt);
                    break;
                case RamPhase.Folded:
                    if (_hopAwayStarted)
                    {
                        _hopTime += dt;
                        if (_hopTime < 0.85f)
                        {
                            Pose("Fold", _hopTime, 0.12f, dt);
                        }
                        else
                        {
                            // Hop away up the mountain slope after dropping its Crown Piece.
                            float u = Mathf.Clamp01((_hopTime - 0.85f) / 3.4f);
                            Vector3 goal = _perch + new Vector3(0f, 10f, 18f);
                            Vector3 pos = Vector3.Lerp(_hopStartPos, goal, u);
                            float hopArc = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5f)) * 2.8f;
                            Vector3 dir = goal - _hopStartPos;
                            dir.y = 0f;
                            transform.SetPositionAndRotation(pos + Vector3.up * hopArc, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward));
                            Pose("Leap", 0.27f + Mathf.Repeat(u * 5f, 1f) * 0.6f, 0.08f, dt);
                            if (u >= 1f && _animator.gameObject.activeSelf)
                            {
                                _animator.gameObject.SetActive(false);
                            }
                        }
                    }
                    else
                    {
                        Pose("Fold", t, 0.12f, dt);
                    }

                    break;
            }

            Cue();
            ShowRings();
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
            bool second = _brain.PhaseTime > 0.85f;
            ParryCue.Show(_glint, _coils[second ? 0 : 1].position, soonest, _config.ParryCueTime);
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
                    _rings[i].Show(_waves.Centre(i), _waves.Radius(i), _waves.Strength(i));
                }
                else
                {
                    _rings[i].Hide();
                }
            }
        }

        BossBodyMarks _marks;

        void LateUpdate()
        {
            if (_marks == null)
            {
                _marks = BossBodyMarks.Create(transform, _glintMaterial);
            }

            _marks.BeginFrame();
            if (_brain != null && _brain.IsThere)
            {
                if (_brain.IsOpen)
                {
                    bool jammed = _brain.Phase == RamPhase.Jam;
                    _marks.Show("flank_l", BodyZoneKind.Open, transform.position - transform.right * 1.15f + Vector3.up * 1.5f, 0.62f, emphasized: jammed);
                    _marks.Show("flank_r", BodyZoneKind.Open, transform.position + transform.right * 1.15f + Vector3.up * 1.5f, 0.62f, emphasized: jammed);
                }
                else
                {
                    _marks.Show("horns", BodyZoneKind.Shielded, transform.position + transform.forward * 2.1f + Vector3.up * 1.55f, 0.6f);
                    _marks.Show("back", BodyZoneKind.Shielded, transform.position + Vector3.up * 2.65f, 0.5f);
                    _marks.Show("flank_l", BodyZoneKind.Open, transform.position - transform.right * 1.15f + Vector3.up * 1.45f, 0.48f);
                    _marks.Show("flank_r", BodyZoneKind.Open, transform.position + transform.right * 1.15f + Vector3.up * 1.45f, 0.48f);
                }
            }

            _marks.EndFrame();
        }
    }
}
