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
    /// The Mirror Ray in the scene: runs the <see cref="MirrorRayBrain"/>, holds its model and its reflection's the way they
    /// fly, and hits through the players' normal defence. Nothing is drawn on the ground to show where it will strike (D49):
    /// water runs off the wing it raises, spray flies where a wing or its belly touches, a wave runs out level
    /// from where the wing dips, its shadow shows it under water, and
    /// the water swells where it will come out. When it plunges, its shadow grows where it falls. The edge of its wing and its tail can be
    /// parried and show the gold sign; its body can't and shows the red one. Only the open relays on its flanks can be hurt. A player's echo that wades
    /// through the pool sends out rings of its own, violet and harmless: they draw the Ray, and break its reflection. An echo that strikes
    /// it wears it down, also in the air and on its shell, where swords do nothing, until it falls onto the water (N427).
    /// </summary>
    public sealed class MirrorRay : MonoBehaviour, IHittable
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] MirrorRayConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The oval pool: middle and half its width and depth (x, z).")]
        [SerializeField] Vector2 _middle;
        [SerializeField] Vector2 _radii = new Vector2(17f, 13.2f);

        [Header("Models, each held by a root that this moves")]
        [SerializeField] Transform _body;
        [SerializeField] Transform _reflection;

        [Tooltip("The same model, flat and dark: what shows of it under water.")]
        [SerializeField] Transform _shadow;

        [Tooltip("What a sword can touch of it: its shell and its relays.")]
        [SerializeField] Collider[] _touchable = new Collider[0];

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] Material _waterMaterial;
        [SerializeField] Material _foamMaterial;

        [Tooltip("The rings round a player's echo.")]
        [SerializeField] Material _echoWaterMaterial;
        [SerializeField] Material _echoFoamMaterial;
        [SerializeField] BossBar _bar;

        [Tooltip("Floating glowing Crown Piece dropped right where the Mirror Ray dies (PT-29).")]
        [SerializeField] SaltcoastCrownDrop _crownDrop;

        [Tooltip("The foam its low wing leaves on the water.")]
        [SerializeField] TrailRenderer _wake;

        // A ring of water is drawn a little higher than it reaches, as its crest is thin.
        const float CrestOver = 1.15f;
        const float LidTime = 0.16f;

        /// <summary>Its shadow under a plunge begins this small (share of its size).</summary>
        const float ShadowFrom = 0.2f;

        // The splinters of the players' echoes circle it this far out (m).
        const float SplintersOut = 2.4f;

        // What an echo can strike of its reflection: thicker than its body, for it is quick (m).
        const float ReflectionRadius = 2.2f, ReflectionHeight = 4.4f;

        // How far back along its flight its body was as the wing came for somebody (m).
        const float WingFrom = 4.5f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Spray = new Color(0.86f, 0.93f, 1f);
        static readonly Color SprayShade = new Color(0.66f, 0.68f, 0.96f);
        static readonly Color Mote = new Color(0.78f, 0.56f, 1f);
        static readonly Color MoteShade = new Color(0.55f, 0.3f, 0.95f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WaterRing> _rings = new List<WaterRing>();
        readonly List<WaterRing> _wadeRings = new List<WaterRing>();
        readonly List<RayBreaker> _breakers = new List<RayBreaker>();
        readonly Dictionary<EchoGhost, EchoWade> _wades = new Dictionary<EchoGhost, EchoWade>();
        static readonly BossTarget[] Nobody = new BossTarget[0];
        readonly float[] _lids = new float[2];
        MirrorRayBrain _brain;
        RingWaves _waves;
        RingWaves _ripples;
        RayFronts _fronts;
        RingWaves _wading;
        Health _charge;
        BossProgress _progress;
        RayBody _own;
        RayBody _echo;
        RayBody _dark;
        Renderer[] _echoRenderers;
        Renderer[] _darkRenderers;
        MaterialPropertyBlock _block;
        StarFlash _glint;
        StarFlash _echoGlint;
        StarFlash _heavy;
        StarFlash _echoHeavy;
        Vector3 _shadowSize;
        DustCloud _spray;
        DustCloud _motes;
        HitReel _reel;
        WaterRing _swell;
        float _floor;
        float _sprayClock;
        float _phaseBefore;
        float _tailBefore;
        float _shadowShown;
        bool _glanced;
        bool _relayStruck;
        Vector3 _glancedAt, _glancedWay;
        SoundHandle _wakeReturnHandle;
        bool _wasEchoUp;
        bool _settledSplashed;
        BossShatter _shatter;
        BossStrain _strain;
        RayMark _mark;
        MemoryBody _mirrored;

        public MirrorRayBrain Brain => _brain;
        public SaltcoastCrownDrop CrownDrop => _crownDrop;
        public MirrorRayConfig Config => _config;
        public PoolShape Pool => new PoolShape(_middle, _radii);
        public RingWaves Waves => _waves;
        public RingWaves Ripples => _ripples;

        /// <summary>The straight waves of its wings: from where the low one dips, and from the slap of both.</summary>
        public RayFronts Fronts => _fronts;

        /// <summary>The rings the players' echoes make.</summary>
        public RingWaves Wading => _wading;
        public Transform Body => _body;
        public Transform Reflection => _reflection;

        /// <summary>What its relays still hold. Nothing means it settles.</summary>
        public Health Charge => _charge;
        public bool IsSettled => _brain.Phase == RayPhase.Settled;

        /// <summary>It has burst; nothing of it is left on the water.</summary>
        public bool IsGone => _shatter != null && _shatter.IsGone;

        /// <summary>Players it has caught, itself or its water or its reflection, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>The shell is not worth a swing: it earns no echo charge.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new MirrorRayBrain(_config, Pool, _floor, Random.Range(1, int.MaxValue));
            _waves = new RingWaves(_config.WaveSpeed, _config.WaveHalfWidth, _config.WaveHeight, _config.WaveReach, _floor);
            _ripples = new RingWaves(_config.WaveSpeed, _config.WaveHalfWidth, _config.WaveHeight, _config.RippleReach, _floor);
            _fronts = new RayFronts(Pool, _config.WaveHalfWidth, _config.WaveHeight, _floor);
            _wading = new RingWaves(_config.WaveSpeed, _config.WaveHalfWidth, 0f, _config.WadeReach, _floor);
            _charge = new Health(_config.MaxCharge);
            _progress = new BossProgress(_config.Stages);
            _own = new RayBody(_body);
            _echo = new RayBody(_reflection);
            _dark = new RayBody(_shadow);
            _echoRenderers = _reflection.GetComponentsInChildren<Renderer>(true);
            _darkRenderers = _shadow.GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _echoGlint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _echoHeavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _shadowSize = _shadow.localScale;
            _spray = new DustCloud(transform, _debrisMaterial, Spray, SprayShade, 700);
            _motes = new DustCloud(transform, _debrisMaterial, Mote, MoteShade);
            _reel = new HitReel(_body.gameObject, white: 0.3f);
            PrepareZones();
            _strain = BossStrain.On(_own.Core, SplintersOut, () => _joinManager.Players.Count);
            _mark = RayMark.On(_body, WearDown);
            _mirrored = MemoryBody.On(_reflection, ReflectionRadius, ReflectionHeight, BreakReflection);
            _swell = new WaterRing(transform, _waterMaterial, _foamMaterial, new Rect(_middle - _radii, _radii * 2f), _floor, 1.1f);
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _wakeReturnHandle.Stop();
            _swell?.Destroy();
            foreach (WaterRing ring in _rings)
            {
                ring.Destroy();
            }

            foreach (WaterRing ring in _wadeRings)
            {
                ring.Destroy();
            }

            foreach (RayBreaker breaker in _breakers)
            {
                breaker.Destroy();
            }
        }

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _charge = new Health(BossNumbers.Health(_config.MaxCharge, _config.PartnerCharge, players));
            float left = _progress.Start;
            _charge.Set(_charge.Max * left);
            _brain.Together = Difficulty.Together(players);
            _brain.ChargeLeft = left;
            SetRows();
            _brain.Begin();
            _bar.Show(_charge.Fraction);
            SoundPlayer.PlayCue(lib => lib.DistantCall, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _body.position);
        }

        /// <summary>As many attacks in a row as the difficulty wants, and never one alone against two.</summary>
        void SetRows()
        {
            _brain.Chain.Set();
            if (_brain.Together && !BossChain.Singly)
            {
                BossChainConfig rows = BossChainLink.Load();
                _brain.Chain.Set(MirrorRayBrain.NeverOnce(rows.ChancesNow), rows.Beat, rows.OpenMore);
            }
        }

        /// <summary>It fell long ago: only its piece of the crown is still there, unless somebody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Settle();
            _settledSplashed = true;
            if (!pieceTaken && _crownDrop != null)
            {
                _crownDrop.LeftAt(new Vector3(Pool.Centre.x, _floor, Pool.Centre.y));
            }

            gameObject.SetActive(false);
        }

        /// <summary>After a wipe: its charge is whole and it circles again.</summary>
        public void ResetFight()
        {
            CancelWakeReturn();
            _brain.Reset();
            _waves.Clear();
            _ripples.Clear();
            _fronts.Clear();
            _wading.Clear();
            _progress.Lost(_charge.Fraction);
            _charge.Restore();
            _strain.Clear();
            _reel.Clear();
            _settledSplashed = false;
            if (_shatter != null)
            {
                _shatter.Restore();
                _shatter = null;
            }

            _crownDrop?.ResetDrop();
            _bar.Hide();
            Present(0f);
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        /// <summary>A blow on its shell only rings.</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase != RayPhase.Waiting && !IsSettled)
            {
                _glanced = true;
                _glancedAt = _body.position + Vector3.up * 1.2f - hit.Direction * 1.2f;
                _glancedWay = hit.Direction;
            }

            return false;
        }

        /// <summary>A player's echo doesn't meet the shell but the <see cref="RayMark"/> in it.</summary>
        public bool IsHitBy(in HitInfo hit) => !hit.IsEcho;

        /// <summary>An echo has struck it where no sword would hurt it: its splinters stay.</summary>
        void WearDown(in HitInfo hit)
        {
            _strain.Strike(hit);
            Vector3 at = _own.Core.position;
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction, Mote, Color.white, hit.IsHeavy ? 12 : 7, 5f, 0.16f);
            SoundPlayer.PlayCue(lib => lib.RelayBreak, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
        }

        /// <summary>With enough splinters in it, it falls onto the water as soon as it can.</summary>
        void FallOpen()
        {
            if (!_strain.IsDue || !_brain.StrainOpens())
            {
                return;
            }

            _strain.Spend();
            _fronts.Clear();
            CancelWakeReturn();
            _spray.Ring(Ground(_brain.Pose.Position), 3.4f, 40, 0.6f);
            BossSounds.Do(lib => lib.ShieldCrack, _body.position);
        }

        /// <summary>One of the players' echoes, or its ring, has got to its reflection: that goes to pieces like a mirror somebody has thrown a stone into.</summary>
        void BreakReflection()
        {
            if (_brain.BreakEcho())
            {
                ShowBroken(_reflection.position);
            }
        }

        void ShowBroken(Vector3 at)
        {
            _strain.StrikeMemory();
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, Mote, Color.white, 34, 8f, 0.24f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: at);
            CancelWakeReturn();
            CameraShake.Add(0.3f);
        }

        /// <summary>A blow on a relay: it counts while the lid is up.</summary>
        public bool StrikeRelay(int side, in HitInfo hit)
        {
            if (_brain.Phase == RayPhase.Waiting || IsSettled)
            {
                return false;
            }

            Vector3 at = _touchable[side].transform.position;
            if (!_brain.HurtRelay(side, hit.Damage))
            {
                _glanced = true;
                _glancedAt = at;
                _glancedWay = hit.Direction;
                return false;
            }

            _relayStruck = true;
            _strain.Strike(hit);
            float beforeCharge = _charge.Current;
            float taken = BossNumbers.Taken(hit.Damage);
            bool settled = _charge.Damage(taken);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeCharge - _charge.Current, settled, boss: true);
            SoundPlayer.PlayCue(lib => lib.RelayBreak, volume: 0.95f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: at);
            _brain.ChargeLeft = _charge.Fraction;
            _reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, at - _body.position + Vector3.up, Gold, Mote, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_charge.Fraction);
            if (_charge.IsDead)
            {
                CancelWakeReturn();
                _strain.Clear();
                _brain.Settle();
                _settledSplashed = false;
                _waves.Clear();
                _ripples.Clear();
                _fronts.Clear();
                _wading.Clear();
                _bar.Hide();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, _body.position + Vector3.up * 1.6f, Vector3.up, Mote, Color.white, 18, 8f, 0.22f);

                // As the other animals do: it falls, and what lay there bursts. Then its piece of the crown comes.
                _body.gameObject.SetActive(true);
                _shatter = BossShatter.Play(_body.gameObject, _debrisMaterial, Gold, MoteShade, _config.BurstTime);
                _crownDrop?.DropAt(Ground(_brain.SettledAt), _config.BurstTime + 0.4f);
            }

            return false;
        }

        /// <summary>One ring for all that only glanced off this frame, and none if the same swing also reached an open relay.</summary>
        void ShowGlance()
        {
            if (_glanced && !_relayStruck)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.75f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _glancedAt);
                _zones.Ring(_glancedAt, _glancedWay);
            }

            _glanced = _relayStruck = false;
        }

        void CancelWakeReturn()
        {
            bool active = _wasEchoUp || _wakeReturnHandle.IsPlaying;
            _wakeReturnHandle.Stop();
            _wasEchoUp = false;
            if (active)
            {
                SoundPlayer.PlayCue(lib => lib.WakeCancel, volume: 0.9f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _body.position);
            }
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            ShowGlance();
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            FallOpen();
            float still = _reel.Tick(Time.deltaTime);
            float dt = BossNumbers.Clock(still, _brain.Tell);
            RayPhase phase = _brain.Phase;
            _phaseBefore = _brain.PhaseTime;
            _tailBefore = _brain.TailTime;
            Wade(players, still);
            foreach (RayHit hit in _brain.Tick(dt, _targets))
            {
                // A sword has just stopped its tail before it got to them.
                if (hit.Blow != RayBlow.Tail || !_brain.TailMet)
                {
                    Strike(players[hit.Id], hit);
                }
            }

            foreach (RaySplash splash in _brain.Splashes)
            {
                if (splash.IsFront)
                {
                    Send(splash);
                    continue;
                }

                (splash.Big ? _waves : _ripples).Send(splash.At, splash.Big ? 1.6f : 0.8f);
                Vector3 at = Ground(splash.At);
                _spray.Ring(at, splash.Big ? _config.LandRadius : 1.8f, splash.Big ? 46 : 18, splash.Big ? 0.6f : 0.4f);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Spray, Color.white, splash.Big ? 22 : 9, splash.Big ? 7f : 5f, 0.2f);
                CameraShake.Add(splash.Big ? 0.6f : 0.25f);
            }

            if (_brain.Crashed.HasValue)
            {
                Crash(Ground(_brain.Crashed.Value));
            }

            foreach (int id in _waves.Tick(dt, _targets))
            {
                Drench(players[id], _waves);
            }

            foreach (int id in _ripples.Tick(dt, _targets))
            {
                Drench(players[id], _ripples);
            }

            foreach ((int id, Vector2 way) in _fronts.Tick(dt, _targets))
            {
                Vector3 place = players[id].transform.position;
                Drench(players[id], place - new Vector3(way.x, 0f, way.y));
            }

            Present(dt);
            KeepClear(players);
            Stir(phase, dt);
        }

        /// <summary>One straight wave sets off from under a wing.</summary>
        void Send(in RaySplash front)
        {
            float half = front.Dip ? _config.DipHalf : _config.SlapHalf;
            _fronts.Send(front.At, front.Way, half, front.Dip ? _config.DipSpeed : _config.WaveSpeed, front.Dip ? _config.DipReach : _config.RippleReach);
            Vector3 way = new Vector3(front.Way.x, 0f, front.Way.y), along = Vector3.Cross(Vector3.up, way), at = Ground(front.At);
            const int drops = 22;
            for (int i = 0; i < drops; i++)
            {
                Vector3 from = at + along * (half * ((i + Random.value) / drops * 2f - 1f));
                _spray.Throw(from, from + way * Random.Range(0.6f, 1.6f) + Vector3.up * Random.Range(0.3f, 0.9f), 0.42f, 0.7f);
            }

            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, way + Vector3.up, Spray, Color.white, 9, 5f, 0.2f);
            CameraShake.Add(0.25f);
            SoundPlayer.PlayCue(lib => lib.RayFront, volume: 0.95f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at, pitch: front.Dip ? 0.78f : 1f);
        }

        /// <summary>The players' echoes stir the pool too, and what lives in it heeds that.</summary>
        void Wade(IReadOnlyList<PlayerController> players, float dt)
        {
            _wading.Tick(dt, Nobody);
            if (_brain.Phase == RayPhase.Waiting || IsSettled)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || !player.TryGetComponent(out EchoCaster caster) || caster.Ghosts == null)
                {
                    continue;
                }

                foreach (EchoGhost ghost in caster.Ghosts)
                {
                    WadeWith(ghost, dt);
                }
            }

            int broken = _brain.Broken, lures = _brain.Lures;
            Vector3 reflection = _reflection.position;
            for (int i = 0; i < _wading.Count; i++)
            {
                _brain.Stirred(_wading.Centre(i), _wading.Radius(i));
            }

            if (_brain.Broken > broken)
            {
                ShowBroken(reflection);
            }

            if (_brain.Lures > lures)
            {
                SoundPlayer.PlayCue(lib => lib.DistantCall, volume: 0.6f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _body.position);
            }
        }

        void WadeWith(EchoGhost ghost, float dt)
        {
            if (!_wades.TryGetValue(ghost, out EchoWade wade))
            {
                _wades[ghost] = wade = new EchoWade(_config);
            }

            Vector3 at = ghost.transform.position;
            var flat = new Vector2(at.x, at.z);
            if (!wade.Tick(dt, ghost.IsReplaying && Pool.Share(flat) <= 1f, flat, at.y - _floor))
            {
                return;
            }

            _wading.Send(flat, 0.5f);
            _motes.Ring(Ground(flat), 1.6f, 14, 0.3f);
            SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.35f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: Ground(flat));
        }

        void Strike(PlayerController player, in RayHit hit)
        {
            HitsDealt++;
            (float damage, float knockback) = hit.Blow switch
            {
                RayBlow.Tail => (_config.LashDamage, _config.LashKnockback),
                RayBlow.Burst => (_config.BreachDamage, _config.BreachKnockback),
                RayBlow.Landing => (_config.BreachDamage, _config.BreachKnockback),
                RayBlow.Body when (hit.ByEcho ? _brain.EchoAttack : _brain.Attack) == RayAttack.Skip => (_config.SkipDamage, _config.SkipKnockback),
                _ => (_config.RakeDamage, _config.RakeKnockback),
            };
            // The edge of its wing and its tail are blades. All else is the whole animal: out of its way.
            bool wing = hit.Blow == RayBlow.Wing, tail = hit.Blow == RayBlow.Tail;
            System.Action parried = tail ? OnTailParried : !wing ? null : hit.ByEcho ? (System.Action)OnEchoParried : OnParried;
            var push = new Vector3(hit.Push.x, 0f, hit.Push.y);

            // A wing is met by whoever faces where it comes from: the body it hangs on, as that was a moment ago.
            RayPose pose = hit.ByEcho ? _brain.EchoPose : _brain.Pose;
            Vector3 from = Ground(wing ? pose.Position - pose.Forward * WingFrom : pose.Position);
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage * (hit.ByEcho ? _config.EchoDamage : 1f)), push, knockback, parryable: wing || tail, parried: parried, throws: true, from: from));
        }

        /// <summary>The wing is thrown up and flies on; the blow that brings the Ray down also lets the wave it had begun fall flat.</summary>
        void OnParried()
        {
            int crashes = _brain.Crashes;
            _brain.Parried();
            if (_brain.Crashes == crashes)
            {
                Vector3 edge = _own.WingEdge(_brain.Side > 0 ? 1 : 0);
                ShardBurst.Spawn(_debrisMaterial, edge, Vector3.up, Gold, Color.white, 16, 6f, 0.16f);
                return;
            }

            BossSounds.Do(lib => lib.ShieldCrack, _body.position);
            CameraShake.Add(0.7f);
            for (int i = 0; i < _fronts.Count; i++)
            {
                Vector3 middle = Ground(_fronts.Middle(i)), along = Vector3.Cross(Vector3.up, new Vector3(_fronts.Way(i).x, 0f, _fronts.Way(i).y)) * _fronts.Half(i);
                _spray.Line(middle - along, middle + along, 0.4f, 30, 0.3f);
            }

            _fronts.Clear();
        }

        /// <summary>That takes the blow away; with three or more who stand it guards those behind them as well.</summary>
        void OnTailParried()
        {
            _brain.TailParried();
            bool stopped = _brain.TailMet;
            ShardBurst.Spawn(_debrisMaterial, _own.TailTip, Vector3.up, Gold, Color.white, stopped ? 20 : 10, stopped ? 7f : 5f, 0.14f);
        }

        void OnEchoParried()
        {
            _brain.EchoParried();
            CancelWakeReturn();
        }

        void Drench(PlayerController player, RingWaves waves)
        {
            Vector2 from = _brain.Pose.Position;
            float nearest = float.MaxValue;
            for (int i = 0; i < waves.Count; i++)
            {
                Vector3 off = player.transform.position - Ground(waves.Centre(i));
                float gap = Mathf.Abs(new Vector2(off.x, off.z).magnitude - waves.Radius(i));
                if (gap < nearest)
                {
                    nearest = gap;
                    from = waves.Centre(i);
                }
            }

            Drench(player, Ground(from));
        }

        /// <param name="from">The water comes from there.</param>
        void Drench(PlayerController player, Vector3 from)
        {
            HitsDealt++;
            Vector3 away = player.transform.position - from;
            away.y = 0f;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.WaveDamage), away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back, _config.WaveKnockback, throws: true, from: from));
        }

        /// <summary>Nobody stands inside its body while it is down.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            RayPose pose = _brain.Pose;
            if (!_brain.IsLow || pose.Height > 1.3f)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                Vector2 seen = pose.Seen(new Vector2(at.x, at.z));
                float along = Mathf.Clamp(seen.y, -_config.BodyBack, _config.BodyFront);
                var off = new Vector2(seen.x, seen.y - along);
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    off = off.sqrMagnitude > 0.0004f ? off.normalized : Vector2.right;
                    Vector2 way = pose.Right * off.x + pose.Forward * off.y;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- Water ------------------------------------------------------------------------------------------------------------

        /// <summary>One long drawn note before every blow: deep when it comes from under the water, high when only its tail does.</summary>
        void Warn(Vector3 at)
        {
            switch (_brain.Phase)
            {
                case RayPhase.Aim:
                    BossSounds.Warn(lib => lib.RayTell, at);
                    break;
                case RayPhase.Swell:
                    BossSounds.Warn(lib => lib.RayTell, at, 1f, 0.75f);
                    break;
                case RayPhase.Leap:
                    BossSounds.Warn(lib => lib.RayTell, at, 1f, 1.5f);
                    break;
                case RayPhase.Lash:
                    BossSounds.Warn(lib => lib.RayTell, at, 0.95f, 1.35f);
                    break;
                case RayPhase.Slap:
                    BossSounds.Warn(lib => lib.RayTell, at, 1f, 1.15f);
                    break;
            }
        }

        void Stir(RayPhase before, float dt)
        {
            bool began = _brain.Phase != before;
            float t = _brain.PhaseTime;
            float was = began ? 0f : _phaseBefore;
            bool Passed(float at) => was < at && t >= at;
            bool puff = Every(0.03f);
            RayPose pose = _brain.Pose;
            Vector3 under = Ground(pose.Position);
            var ahead = new Vector3(pose.Forward.x, 0f, pose.Forward.y);
            var right = new Vector3(pose.Right.x, 0f, pose.Right.y);
            if (began)
            {
                Warn(under);
            }

            if (_brain.TailTime >= 0f)
            {
                StirTail(under, ahead, right, puff, warns: !began && _tailBefore < 0f);
            }

            switch (_brain.Phase)
            {
                case RayPhase.Turn:
                    if (puff)
                    {
                        // It has hardly touched the water, and throws it off both its sides as it comes round.
                        float aside = Random.value < 0.5f ? -1f : 1f;
                        _spray.Throw(under + right * (aside * 1.6f), under + right * (aside * Random.Range(2.6f, 3.8f)) - ahead * Random.value + Vector3.up * 0.5f, 0.3f, 0.5f);
                    }

                    break;

                case RayPhase.Aim:
                    if (puff && _brain.Attack == RayAttack.Rake)
                    {
                        // Water runs off the wing that will come down.
                        int wing = _brain.Side > 0 ? 1 : 0;
                        Vector3 from = Vector3.Lerp(_own.WingMiddle(wing), _own.WingEdge(wing), Random.value);
                        _spray.Throw(from, new Vector3(from.x, _floor + 0.1f, from.z) - ahead * 0.3f, 0.26f, 0.5f);
                    }
                    else if (puff)
                    {
                        // Its belly already skims the water.
                        _spray.Throw(under - ahead * 2f, under - ahead * Random.Range(3f, 4.5f) + right * Random.Range(-1.4f, 1.4f) + Vector3.up * 0.3f, 0.3f, 0.5f);
                    }

                    break;

                case RayPhase.Strike when _brain.Flight.Attack == RayAttack.Rake:
                    Scrape(_brain.Flight, pose, _spray);
                    if (began)
                    {
                        SoundPlayer.PlayCue(lib => lib.RaySkim, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: under);
                        CameraShake.Add(0.2f);
                    }

                    break;

                case RayPhase.Strike when _brain.Flight.Attack == RayAttack.Breach:
                    if (began)
                    {
                        SoundPlayer.PlayCue(lib => lib.Breach, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: Ground(_brain.Flight.From));
                        Burst(_brain.Flight.From, _spray);
                    }
                    else if (puff && t < 0.6f)
                    {
                        _spray.Throw(_body.position + Random.insideUnitSphere, under + Random.insideUnitSphere * 2f, 0.3f, 0.5f);
                    }

                    break;

                case RayPhase.Dive:
                    if (began)
                    {
                        SoundPlayer.PlayCue(lib => lib.RayDive, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: under);
                    }

                    if (Passed(_config.DiveTime * 0.72f))
                    {
                        _spray.Ring(under + ahead * 1.5f, 2.4f, 26, 0.5f);
                        CameraShake.Add(0.2f);
                    }

                    break;

                case RayPhase.Leap:
                    if (began)
                    {
                        // Out of nothing: all the water stands up where it comes through.
                        BossSounds.Do(lib => lib.Breach, under, 1f, 1.1f);
                        Burst(pose.Position, _spray);
                        _spray.Ring(under, 1.4f, 40, 0.9f);
                    }

                    ThrowWater(6);
                    break;

                case RayPhase.Strike when _brain.Flight.Attack == RayAttack.Plunge:
                    ThrowWater(2);
                    break;

                case RayPhase.Under:
                    if (puff)
                    {
                        // A wake opens behind its shadow.
                        float aside = Random.value < 0.5f ? -1f : 1f;
                        _spray.Throw(under + ahead * 2.4f, under - ahead * 0.6f + right * (aside * Random.Range(1.6f, 2.2f)) + Vector3.up * 0.1f, 0.24f, 0.5f);
                    }

                    break;

                case RayPhase.Swell:
                    _spray.Gust(under, _config.BurstRadius, Mathf.Clamp01(t / _config.SwellTime), dt);
                    break;

                case RayPhase.Slap:
                    if (puff && t < _config.SlapTell)
                    {
                        // Water runs off both wings while they are up.
                        int wing = Random.value < 0.5f ? 0 : 1;
                        Vector3 from = Vector3.Lerp(_own.WingMiddle(wing), _own.WingEdge(wing), Random.value);
                        _spray.Throw(from, new Vector3(from.x, _floor + 0.1f, from.z), 0.28f, 0.45f);
                    }

                    if (Passed(_config.SlapTell))
                    {
                        SoundPlayer.PlayCue(lib => lib.RaySkim, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: under);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            // Water flies from under both wings, as far as they lie on it.
                            _spray.Line(under + right * side, under + right * (side * _config.RakeReach), 1.6f, 20, 0.5f);
                        }
                    }

                    break;

                case RayPhase.Drift:
                    for (int side = 0; side < 2 && puff; side++)
                    {
                        // Sparks fall out of an open relay.
                        if (_brain.IsOpen(side) && Random.value < 0.3f)
                        {
                            Vector3 at = _touchable[side].transform.position;
                            _motes.Throw(at, at + right * (side == 0 ? -0.9f : 0.9f) + Random.insideUnitSphere * 0.5f, 0.16f, 0.5f);
                        }
                    }

                    break;
            }

            if (_brain.HeapRise > 0f)
            {
                _spray.Gust(Ground(_brain.HeapAt), _config.PlungeRadius, _brain.HeapRise, dt);
            }

            if (_brain.IsShaken && puff && !IsSettled && _body.gameObject.activeSelf && Random.value < 0.5f)
            {
                // Its wing has been parried: light falls from it until the next parry brings it down.
                Vector3 loose = Vector3.Lerp(_own.WingMiddle(Random.Range(0, 2)), _own.WingEdge(Random.Range(0, 2)), Random.value);
                _motes.Throw(loose, loose + Vector3.down * 0.9f + Random.insideUnitSphere * 0.4f, 0.17f, 0.5f);
            }

            if (_brain.DipRise > 0f && puff)
            {
                Vector3 way = new Vector3(_brain.DipWay.x, 0f, _brain.DipWay.y), from = Ground(_brain.DipAt) + Vector3.Cross(Vector3.up, way) * (_config.DipHalf * Random.Range(-1f, 1f));
                _spray.Throw(from, from + way * 0.4f + Vector3.up * Mathf.Lerp(0.2f, 0.8f, _brain.DipRise), 0.4f, 0.5f);
            }

            for (int i = 0; i < _fronts.Count && puff; i++)
            {
                // Foam flies off the crest.
                Vector3 way = new Vector3(_fronts.Way(i).x, 0f, _fronts.Way(i).y);
                Vector3 from = Ground(_fronts.Middle(i)) + Vector3.Cross(Vector3.up, way) * (_fronts.Half(i) * Random.Range(-1f, 1f)) + Vector3.up * _config.WaveHeight;
                _spray.Throw(from, from + way * 0.9f + Vector3.up * 0.25f, 0.24f * _fronts.Strength(i), 0.4f);
            }

            StirEcho(puff, dt);
        }

        /// <summary>Its tail draws back, dripping, and then throws the water round behind it.</summary>
        /// <param name="warns">It begins while the Ray lies open, which has no warning of its own.</param>
        void StirTail(Vector3 under, Vector3 ahead, Vector3 right, bool puff, bool warns)
        {
            if (warns)
            {
                BossSounds.Warn(lib => lib.RayTell, under, 0.95f, 1.35f);
            }

            if (_brain.LashShare >= 0f && _brain.LashShare < 1f && !_brain.TailMet)
            {
                for (int i = 0; i < 3; i++)
                {
                    // Off the tail itself, wherever it is by now.
                    float angle = _brain.TailAngle + Random.Range(-8f, 8f);
                    Vector2 on = RayTail.At(angle, Random.Range(0.3f, 1f)), out_ = RayTail.Out(angle);
                    Vector3 from = under + right * on.x + ahead * on.y;
                    _spray.Throw(from, from + (right * out_.x + ahead * out_.y) * Random.Range(0.2f, 0.7f) + Vector3.up * Random.Range(0.1f, 0.5f), 0.4f, 0.6f);
                }
            }
            else if (puff && _brain.LashShare < 0f)
            {
                Vector3 tip = _own.TailTip;
                _spray.Throw(tip, new Vector3(tip.x, _floor + 0.1f, tip.z), 0.24f, 0.45f);
            }

            if (_tailBefore < _config.LashTell && _brain.TailTime >= _config.LashTell)
            {
                BossSounds.Do(lib => lib.RayLash, under);
                CameraShake.Add(0.15f);
            }
        }

        void StirEcho(bool puff, float dt)
        {
            if (_brain.EchoUp && !_wasEchoUp)
            {
                _wakeReturnHandle.Stop();
                _wakeReturnHandle = SoundPlayer.PlayCue(lib => lib.WakeReturn, volume: 0.85f, pitchJitter: 0f, cooldown: 0f, worldPos: Ground(_brain.EchoFrom));
            }
            else if (!_brain.EchoUp && _wasEchoUp)
            {
                _wakeReturnHandle.Stop();
            }

            _wasEchoUp = _brain.EchoUp;

            if (!_brain.EchoUp)
            {
                return;
            }

            RayFlight flight = _brain.EchoFlight;
            if (flight == null)
            {
                Vector3 at = Ground(_brain.EchoFrom);
                if (_brain.EchoAttack == RayAttack.Breach)
                {
                    _motes.DrawIn(at, _config.BurstRadius, _brain.EchoRise, dt);
                }
                else if (puff && _brain.EchoRise < 0.7f)
                {
                    _motes.Scuff(at, 2.4f, 2, 0.4f);
                }

                return;
            }

            if (flight.Attack == RayAttack.Rake)
            {
                Scrape(flight, _brain.EchoPose, _motes);
            }
            else if (puff)
            {
                Vector3 at = Ground(_brain.EchoPose.Position);
                _motes.Scuff(at, 1.2f, 3, 0.4f);
            }
        }

        /// <summary>A wall of spray along the low wing.</summary>
        void Scrape(RayFlight flight, in RayPose pose, DustCloud cloud)
        {
            var ahead = new Vector3(pose.Forward.x, 0f, pose.Forward.y);
            Vector3 out_ = new Vector3(pose.Right.x, 0f, pose.Right.y) * flight.Side;
            for (int i = 0; i < 5; i++)
            {
                Vector3 at = Ground(pose.Position) + out_ * Mathf.Lerp(1.8f, _config.RakeReach, (i + Random.value) / 5f) + ahead * 0.6f;
                cloud.Throw(at, at - ahead * Random.Range(0.2f, 1f) + Vector3.up * Random.Range(0.15f, 0.7f), 0.42f, 0.7f);
            }
        }

        /// <summary>Water streams off all of it, down to the pool.</summary>
        void ThrowWater(int drops)
        {
            for (int i = 0; i < drops; i++)
            {
                Vector3 from = Vector3.Lerp(_body.position, _own.WingEdge(i & 1), Random.value);
                _spray.Throw(from, new Vector3(from.x, _floor + 0.1f, from.z) + Random.insideUnitSphere * 0.6f, 0.32f, 0.5f);
            }
        }

        /// <summary>All its weight comes down at once.</summary>
        void Crash(Vector3 at)
        {
            BossSounds.Do(lib => lib.WaterSpout, at, 1f, 0.6f);
            BossSounds.Do(lib => lib.RayDive, at, 1f, 0.75f);
            CameraShake.Add(1f);
            CameraShake.AddImpulse(Vector3.down, 0.9f);
            _spray.Ring(at, _config.PlungeRadius, 56, 0.8f);
            _spray.Ring(at, _config.PlungeRadius * 1.7f, 40, 0.55f);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Spray, Color.white, 44, 11f, 0.26f);
        }

        void Burst(Vector2 from, DustCloud cloud)
        {
            Vector3 at = Ground(from);
            cloud.Ring(at, _config.BurstRadius, 40, 0.6f);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Spray, Color.white, 26, 9f, 0.24f);
            CameraShake.Add(0.5f);
        }

        bool Every(float seconds)
        {
            _sprayClock += Time.deltaTime;
            if (_sprayClock < seconds)
            {
                return false;
            }

            _sprayClock = 0f;
            return true;
        }

        // ---- Looks ------------------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Present(float dt)
        {
            RayPose pose = _brain.Pose;
            RayPhase phase = _brain.Phase;
            bool under = phase == RayPhase.Under || phase == RayPhase.Swell || phase == RayPhase.Deep;
            _body.gameObject.SetActive(!under);
            if (phase == RayPhase.Settled && !_settledSplashed && _brain.PhaseTime >= _config.FallTime)
            {
                // Water flies, but no wave runs: this one hurts nobody.
                _settledSplashed = true;
                Vector3 at = Ground(pose.Position);
                _spray.Ring(at, 4.2f, 52, 0.7f);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Spray, Color.white, 24, 7f, 0.22f);
                SoundPlayer.PlayCue(lib => lib.RayDive, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: at);
                CameraShake.Add(0.7f);
            }

            for (int side = 0; side < 2; side++)
            {
                _lids[side] = Mathf.MoveTowards(_lids[side], _brain.IsOpen(side) || IsSettled ? 1f : 0f, dt / LidTime);
            }

            float lively = phase == RayPhase.Glide || phase == RayPhase.Waiting ? 1f : phase == RayPhase.Drift ? 0.5f : 0f;
            _own.Show(pose, _floor, _lids[0], _lids[1], lively, dt);
            bool near = pose.Height < 1.8f && !under && phase != RayPhase.Settled;
            foreach (Collider one in _touchable)
            {
                one.enabled = near;
            }

            // An echo gets to it in the air as well, and goes for a relay as soon as one is open.
            _mark.IsThere = !under && phase != RayPhase.Settled && phase != RayPhase.Waiting && !_brain.IsOpen(MirrorRayBrain.Left) && !_brain.IsOpen(MirrorRayBrain.Right);

            ShowShadow(pose, phase, dt);
            ShowEcho(dt);
            ShowSwell(pose, phase);
            ShowWake(pose, phase);
            Cues();
            for (int i = ShowRings(_ripples, ShowRings(_waves, 0)); i < _rings.Count; i++)
            {
                _rings[i].Hide();
            }

            ShowFronts();

            while (_wadeRings.Count < _wading.Count)
            {
                _wadeRings.Add(new WaterRing(transform, _echoWaterMaterial, _echoFoamMaterial, new Rect(_middle - _radii, _radii * 2f), _floor, 0.26f, width: 0.6f));
            }

            for (int i = 0; i < _wadeRings.Count; i++)
            {
                if (i < _wading.Count)
                {
                    _wadeRings[i].Show(_wading.Centre(i), _wading.Radius(i), _wading.Strength(i));
                }
                else
                {
                    _wadeRings[i].Hide();
                }
            }
        }

        /// <summary>A flat, dark copy of it lies on the water from its dive until it comes out, sinks and is gone when it goes deep, and grows where it falls.</summary>
        void ShowShadow(in RayPose pose, RayPhase phase, float dt)
        {
            bool wanted = phase == RayPhase.Under || phase == RayPhase.Swell || phase == RayPhase.Dive && pose.Height < 0f;
            bool falls = phase == RayPhase.Strike && _brain.Flight.Attack == RayAttack.Plunge;
            float fallen = falls ? Mathf.Clamp01(_brain.PhaseTime / _config.PlungeFalls) : 1f;
            _shadowShown = falls ? Mathf.Lerp(0.55f, 1f, fallen * 3f) : phase == RayPhase.Leap ? 0f : Mathf.MoveTowards(_shadowShown, wanted ? 1f : 0f, dt * 5f);
            _shadow.gameObject.SetActive(_shadowShown > 0f);
            if (_shadowShown > 0f)
            {
                float size = falls ? Mathf.Lerp(ShadowFrom, 1f, fallen) : phase == RayPhase.Deep ? Mathf.Lerp(0.5f, 1f, _shadowShown) : 1f;
                _shadow.localScale = new Vector3(_shadowSize.x * size, _shadowSize.y, _shadowSize.z * size);
                RayPose flat = pose;
                flat.Pitch = flat.Roll = 0f;
                if (falls)
                {
                    // Where it will lie, with its wings as they are.
                    flat.Position = _brain.Flight.End;
                }
                else
                {
                    flat.WingL = flat.WingR = flat.CurlL = flat.CurlR = 0f;
                }
                flat.Height = -0.86f;
                _dark.Show(flat, _floor, 0f, 0f, 1f, dt);
                Fade(_darkRenderers, _shadowShown);
            }
        }

        void ShowEcho(float dt)
        {
            float shown = _brain.EchoUp ? _brain.EchoShown : 0f;
            _mirrored.IsThere = _brain.EchoStrikes && shown > 0.4f;
            _reflection.gameObject.SetActive(shown > 0.01f);
            if (shown > 0.01f)
            {
                _echo.Show(_brain.EchoPose, _floor, 0f, 0f, 0f, dt);
                Fade(_echoRenderers, shown);
            }
        }

        void Fade(Renderer[] renderers, float shown)
        {
            _block.SetFloat(FadeId, shown);
            foreach (Renderer renderer in renderers)
            {
                renderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>The water is pushed up and outward where it is about to burst out, as far as that reaches.</summary>
        void ShowSwell(in RayPose pose, RayPhase phase)
        {
            if (phase == RayPhase.Swell)
            {
                float u = Mathf.Clamp01(_brain.PhaseTime / _config.SwellTime);
                _swell.Show(pose.Position, _config.BurstRadius * Mathf.Lerp(0.55f, 0.95f, u), Mathf.Lerp(0.15f, 1f, u));
            }
            else
            {
                _swell.Hide();
            }
        }

        void ShowWake(in RayPose pose, RayPhase phase)
        {
            bool cuts = phase == RayPhase.Strike && _brain.Flight.Attack == RayAttack.Rake && _brain.PhaseTime > 0.1f;
            if (cuts)
            {
                _wake.transform.position = Ground(pose.Position + pose.Right * (_brain.Side * (_config.RakeReach - 1.2f)) - pose.Forward * 0.6f) + Vector3.up * 0.14f;
                if (!_wake.emitting)
                {
                    _wake.Clear();
                }
            }

            _wake.emitting = cuts;
        }

        /// <summary>The gold sign on the wing or the tail just before that can be parried; the red one on its body before that comes down on somebody. Never both.</summary>
        void Cues()
        {
            bool lashes = _brain.TailTime >= 0f;
            Vector3 edge = lashes ? _own.TailTip : _own.WingEdge(_brain.Side > 0 ? 1 : 0);
            Cue(_glint, _heavy, edge, _body.position, lashes ? (System.Func<Vector3, float>)_brain.TimeToTail : _brain.TimeToWing, _brain.TimeToBody);
            Cue(_echoGlint, _echoHeavy, _echo.WingEdge(_brain.EchoFlight != null && _brain.EchoFlight.Side < 0 ? 0 : 1),
                _brain.EchoAttack == RayAttack.Breach && _brain.EchoFlight == null ? Ground(_brain.EchoFrom) : _reflection.position, _brain.EchoTimeToWing, _brain.EchoTimeToBody);
        }

        void Cue(StarFlash gold, StarFlash heavy, Vector3 edge, Vector3 body, System.Func<Vector3, float> edgeIn, System.Func<Vector3, float> bodyIn)
        {
            float blade = Soonest(edgeIn), weight = blade > 0f ? 0f : Soonest(bodyIn);
            body.y = Mathf.Max(body.y, _floor + 1.2f);
            ParryCue.Show(gold, edge, BossNumbers.RealTime(blade, _brain.Tell), _config.ParryCueTime);
            ParryCue.ShowHeavy(heavy, body, BossNumbers.RealTime(weight, _brain.Tell));
        }

        /// <summary>How soon the first of them is struck; 0 for nobody.</summary>
        float Soonest(System.Func<Vector3, float> reaches)
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? reaches(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            return soonest;
        }

        int ShowRings(RingWaves waves, int from)
        {
            while (_rings.Count < from + waves.Count)
            {
                _rings.Add(new WaterRing(transform, _waterMaterial, _foamMaterial, new Rect(_middle - _radii, _radii * 2f), _floor, _config.WaveHeight * CrestOver));
            }

            for (int i = 0; i < waves.Count; i++)
            {
                _rings[from + i].Show(waves.Centre(i), waves.Radius(i), waves.Strength(i));
            }

            return from + waves.Count;
        }

        /// <summary>The water heaps up in one line where a wing dipped, and then runs on as it is.</summary>
        void ShowFronts()
        {
            int shown = 0;
            if (_brain.DipRise > 0f)
            {
                Breaker(shown++).Show(_brain.DipAt, _brain.DipWay, _config.DipHalf, Mathf.Lerp(0.1f, 1f, _brain.DipRise));
            }

            for (int i = 0; i < _fronts.Count; i++)
            {
                Breaker(shown++).Show(_fronts.Middle(i), _fronts.Way(i), _fronts.Half(i), _fronts.Strength(i));
            }

            for (; shown < _breakers.Count; shown++)
            {
                _breakers[shown].Hide();
            }
        }

        RayBreaker Breaker(int index)
        {
            while (_breakers.Count <= index)
            {
                _breakers.Add(new RayBreaker(transform, _waterMaterial, _foamMaterial, Pool, _floor, _config.WaveHeight * CrestOver));
            }

            return _breakers[index];
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _shell;
        readonly BossHitZones.Zone[] _relays = new BossHitZones.Zone[2];

        void PrepareZones()
        {
            _zones = BossHitZones.Create(_body, _body.gameObject, _debrisMaterial, Mote, core: 0.1f);
            _shell = _zones.Plate("shell", "body", new Vector3(0f, 2f, 0f));
            _relays[0] = _zones.Weak("relay_0", "body", new Vector3(-1.6f, 1.3f, -2.35f), 1.9f);
            _relays[1] = _zones.Weak("relay_1", "body", new Vector3(1.6f, 1.3f, -2.35f), 1.9f);
        }

        void LateUpdate()
        {
            bool there = _brain.Phase != RayPhase.Waiting && !IsSettled && _body.gameObject.activeSelf;
            _shell.Kind = there ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            for (int side = 0; side < _relays.Length; side++)
            {
                bool open = there && _brain.IsOpen(side);
                _relays[side].Kind = !there ? (BodyZoneKind?)null : open ? BodyZoneKind.Open : BodyZoneKind.Shielded;
                _relays[side].Wide = open;
            }

            _zones.Tick(_charge.Fraction, _joinManager.Players);
        }
    }
}
