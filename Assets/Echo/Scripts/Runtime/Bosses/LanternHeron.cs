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
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The Lantern Heron in the scene: runs the <see cref="HeronBrain"/>, poses the model from its clips, blows out and lights the court's
    /// lanterns, and hits through the players' normal defence. Swords reach its stilts, and its head while the bill sits in the floor.
    /// </summary>
    public sealed class LanternHeron : MonoBehaviour, IHittable
    {
        static readonly int GloomId = Shader.PropertyToID("_Gloom");
        static readonly int FadeId = Shader.PropertyToID("_EchoFade");

        [SerializeField] HeronConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 17.5f;
        [SerializeField] FireSpot[] _lanterns = new FireSpot[0];

        [Tooltip("The party's own light (optional).")]
        [SerializeField] Flame _flame;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Transform _head;
        [SerializeField] Transform _bill;

        [Tooltip("Its right and its left foot, and the tips of its right and its left wing.")]
        [SerializeField] Transform[] _feet = new Transform[0];
        [SerializeField] Transform[] _wingTips = new Transform[0];

        [Tooltip("One at each eye, looking along it.")]
        [SerializeField] Transform[] _eyes = new Transform[0];

        [Tooltip("What its echo is made of, and its eyes in the dark.")]
        [SerializeField] Material _echoMaterial;
        [SerializeField] Material _eyeMaterial;

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("Rings in the water, and their lips.")]
        [SerializeField] Material _plain;
        [SerializeField] Material _foam;

        [Tooltip("What the water strikes with, its foot at its origin. A template, inactive.")]
        [SerializeField] GameObject _waterBill;
        [SerializeField] BossBar _bar;

        [Tooltip("Its shadow on the water, before it comes.")]
        [SerializeField] Material _shadowMaterial;

        /// <summary>The ground speed its walk was drawn for (m/s).</summary>
        const float WalkClip = 1.5f / (22 / 30f);

        // Its clips (30 frames a second): where the spear lands, where the bill is out again, and where its pull ends.
        const float Drawn = 20 / 30f, Strikes = 30 / 30f, Holds = 34 / 30f, SpearEnds = 48 / 30f, Free = 78 / 30f, StuckEnds = 96 / 30f, RecoilTime = 13 / 30f;
        const float StrikeTime = 0.1f;

        // Landing: from here on it comes down out of a pass that was stopped, and here it stands again.
        const float LandsFrom = 13 / 30f, LandEnds = 28 / 30f;

        /// <summary>What the players' echoes leave on it circles its body so far out (m).</summary>
        const float SplintersOut = 1.9f;

        /// <summary>It lies still this long after its last blow (s), and bursts.</summary>
        const float FallTime = 2.7f;

        /// <summary>Past the reach of the party's lantern it is lost in the dark within so far (m); above this share it is plain to see.</summary>
        const float LampFades = 3f, PlainToSee = 0.7f;

        /// <summary>With less of it to see than this its eyes begin to glow over it, and over so much they come to full strength (shares).</summary>
        const float EyesFrom = 0.6f, EyesOver = 0.4f;

        /// <summary>While it comes it is out of the picture above this height; where nobody may see or touch it, it is so far up (m).</summary>
        const float ShowsBelow = 15f, Away = 60f;

        static readonly Color Foam = new Color(0.87f, 0.93f, 1f);
        static readonly Color Water = new Color(0.4f, 0.56f, 0.82f);
        static readonly Color Pale = new Color(0.95f, 0.92f, 0.9f);
        static readonly Color Violet = new Color(0.72f, 0.5f, 1f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);
        static readonly Color Spark = new Color(1f, 0.72f, 0.28f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly PlantedEchoes _planted = new PlantedEchoes();
        EchoGhost _bait;
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly List<Material> _skins = new List<Material>();
        readonly List<float> _glooms = new List<float>();
        readonly List<Material> _lights = new List<Material>();
        Renderer[] _renderers = new Renderer[0];
        ShadowCastingMode[] _shadows;
        Material _revealBeamMat;
        float _seen = 1f, _glow = 1f;
        readonly bool[] _lifted = new bool[2];
        BossShatter _shatter;
        bool[] _prevLit = new bool[0];
        readonly List<(LineRenderer Beam, float Age)> _beams = new List<(LineRenderer, float)>();
        BossCrownDrop _crownDrop;
        HeronBrain _brain;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _spray;
        StarFlash _glint, _heavy;
        HeronWater _water;
        HeronEchoes _echoes;
        HeronEyes _darkEyes;
        BossStrain _strain;
        HeronShadow _shadow;
        float _since;
        bool _echoShown;
        WaterRing _gust;
        float _gustTime = -1f;
        float _floor;
        float _stride;
        float _puff;
        HeronPhase _heard;
        float _roll;
        Vector2 _gustAt;
        bool _rang;
        bool _counted;
        Vector3 _rangAt, _rangWay;

        public HeronBrain Brain => _brain;
        public HeronConfig Config => _config;
        public Health Health => _health;
        public HeronWater OnWater => _water;
        public HeronEchoes Echoes => _echoes;
        public HeronEyes DarkEyes => _darkEyes;
        public float Floor => _floor;
        public Vector2 Middle => _middle;
        public float Radius => _radius;
        public bool IsFolded => _brain.Phase == HeronPhase.Folded;
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;
        public IReadOnlyList<FireSpot> Lanterns => _lanterns;

        /// <summary>Where its bill ends, where its head is, and the nearer of its feet, for tests.</summary>
        public Vector3 BillTip => _bill.position;
        public Vector3 HeadAt => _head.position;
        public Vector3 LegAt(Vector2 from) => (Flat(_feet[0].position) - from).sqrMagnitude < (Flat(_feet[1].position) - from).sqrMagnitude ? _feet[0].position : _feet[1].position;
        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        /// <summary>How much of it can be seen (0 to 1), for tests.</summary>
        public float Seen => _seen;

        /// <summary>Players it has caught, itself or the water, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>What happened in this frame, for its court.</summary>
        public event System.Action<HeronEvent> Happened;

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new HeronBrain(_config, new RamCourt(_middle, _radius, new Vector2[0], new float[0], new float[0]),
                System.Array.ConvertAll(_lanterns, lantern => new Vector2(lantern.transform.position.x, lantern.transform.position.z)), Random.Range(1, int.MaxValue)) { Floor = _floor };
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            // Before anything is added to its body.
            _echoes = new HeronEchoes(transform.parent, _animator.gameObject, _bill, Clip("Spear"), Clip("Wake"), _config, _floor, _echoMaterial, _glintMaterial, _debrisMaterial, EchoBroken);
            _strain = BossStrain.On(System.Array.Find(_animator.GetComponentsInChildren<Transform>(true), bone => bone.name == "body"), SplintersOut, () => _joinManager.Players.Count);
            _renderers = _animator.GetComponentsInChildren<Renderer>(true);
            _shadows = System.Array.ConvertAll(_renderers, part => part.shadowCastingMode);
            foreach (Renderer part in _renderers)
            {
                foreach (Material skin in part.materials)
                {
                    bool painted = skin.HasProperty(GloomId);
                    (painted ? _skins : _lights).Add(skin);
                    if (painted)
                    {
                        _glooms.Add(skin.GetFloat(GloomId));
                    }
                }
            }

            _prevLit = new bool[_lanterns.Length];
            for (int i = 0; i < _lanterns.Length; i++)
            {
                _prevLit[i] = _lanterns[i] != null && _lanterns[i].Burns;
            }

            _poser = new ClipPoser(_animator, "Lantern Heron");
            _reel = new HitReel(_animator.gameObject, white: 0.35f);
            PrepareZones();
            _darkEyes = new HeronEyes(_eyes, _eyeMaterial, _config.EyeSize);
            _spray = new DustCloud(transform.parent, _debrisMaterial, Foam, Water, 700);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            var ground = new Rect(_middle - Vector2.one * _radius, Vector2.one * (2f * _radius));
            _water = new HeronWater(transform.parent, ground, _floor + 0.1f, _plain, _foam, _debrisMaterial, _waterBill);
            _gust = new WaterRing(transform.parent, _plain, _foam, ground, _floor + 0.1f, 0.8f, round: true);
            _shadow = _shadowMaterial != null ? new HeronShadow(transform.parent, _shadowMaterial) : null;
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _water?.Destroy();
            _echoes?.Destroy();
            _gust?.Destroy();
            _shadow?.Destroy();
            _skins.ForEach(Destroy);
            _lights.ForEach(Destroy);
            if (_revealBeamMat != null)
            {
                Destroy(_revealBeamMat);
            }

            for (int i = 0; i < _beams.Count; i++)
            {
                if (_beams[i].Beam != null)
                {
                    Destroy(_beams[i].Beam.gameObject);
                }
            }
            _beams.Clear();
        }

        /// <param name="brief">They have seen it come before.</param>
        public void Begin(bool brief = false)
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            _brain.Together = Difficulty.Together(players);
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.HealthLeft = left;
            LightAll();
            _brain.Chain.Set();
            _brain.Begin(brief);
            _since = 0f;
            _bar.Show(_health.Fraction);
        }

        /// <summary>It fell long ago: only its piece of the crown is still there, unless somebody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Fold();
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(new Vector3(_middle.x, _floor, _middle.y), _joinManager.Players, "Lantern Heron", shardNumber: 7);
            }

            gameObject.SetActive(false);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reel.Clear();
            _water.Clear();
            _echoes.Clear();
            _strain.Clear();
            _echoShown = false;
            _gustTime = -1f;
            _gust.Hide();
            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            if (_shatter != null)
            {
                _shatter.Restore();
            }

            _seen = _glow = 1f;
            _bar.Hide();
            LightAll();
            for (int i = 0; i < _prevLit.Length; i++)
            {
                _prevLit[i] = _lanterns[i] != null && _lanterns[i].Burns;
            }

            Present(0f);
        }

        void LightAll()
        {
            foreach (FireSpot lantern in _lanterns)
            {
                lantern.Ember = 0f;
                lantern.Kindle();
            }
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.IsThere)
            {
                return false;
            }

            bool fromAbove = hit.Kind == AttackKind.AerialHeavy, open = _brain.IsOpen;
            Vector3 at = open ? _head.position : Foot(hit.Direction) + Vector3.up * 1.4f;
            float damage = hit.Damage * _brain.Share(fromAbove), taken = BossNumbers.Taken(damage);
            if (taken < _health.Max)
            {
                // Only a test strikes harder than that, to have it over with. The last blow takes all there is, or a hair of it would be left for good.
                float share = _brain.Bears(taken / _health.Max);
                taken = share < _brain.HealthLeft ? share * _health.Max : _health.Current;
            }

            if (!_brain.IsFlying)
            {
                // An echo leaves its splinters also where a blade only rings.
                _strain.Strike(hit);
            }

            if (taken < 0.05f)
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
            FloatingText.Spawn(at + Vector3.up * 1.2f, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at - hit.Direction * 0.4f, -hit.Direction + Vector3.up, Pale, open ? Violet : Gold, hit.IsHeavy ? 13 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Fold();
                _water.Clear();
                _echoes.Clear();
                _strain.Clear();
                _bar.Hide();
                LightAll();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 3.6f, Vector3.up, Violet, Color.white, 30, 8f, 0.22f);
                _shatter = BossShatter.Play(_animator.gameObject, _debrisMaterial, Pale, Violet, FallTime);
                _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Lantern Heron", shardNumber: 7, delay: FallTime + 0.3f, debrisMaterial: _debrisMaterial);
            }

            return false;
        }

        /// <summary>The foot that was struck: the one nearer to where the blow came from.</summary>
        Vector3 Foot(Vector3 blow) => Vector3.Dot(_feet[0].position - _feet[1].position, blow) < 0f ? _feet[0].position : _feet[1].position;

        /// <summary>One sound for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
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
            for (int i = 0; i < _lanterns.Length; i++)
            {
                bool burns = _lanterns[i] != null && _lanterns[i].Burns;
                _brain.Lit(i, burns);
                if (i < _prevLit.Length && !_prevLit[i] && burns && _brain.IsThere)
                {
                    SpawnLampBeam(_lanterns[i].transform.position + Vector3.up * 2.1f);
                }

                if (i < _prevLit.Length)
                {
                    _prevLit[i] = burns;
                }
            }

            UpdateBeams(Time.deltaTime);
            _brain.Carried(LampShines ? Flat(_flame.Position) : Vector2.zero, LampShines ? _config.CarriedReach : 0f);

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            LookForLight(players);
            CutShort(players);
            if (_strain.IsDue && _brain.StrainOpens())
            {
                _strain.Spend();
                BossSounds.Do(lib => lib.HeronBuckle, _head.position, 1f, 0.9f);
            }

            float dt = BossNumbers.Clock(_reel.Tick(Time.deltaTime), _brain.Tell);
            foreach (HeronHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (HeronEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            if (_brain.Phase != _heard)
            {
                _heard = _brain.Phase;
                if (_heard == HeronPhase.Arrive)
                {
                    // From far up.
                    SoundPlayer.PlayCue(lib => lib.HeronCall, volume: 0.5f, pitchJitter: 0f, worldPos: Ground(_middle), rank: SoundRank.Warning, pitch: 0.8f);
                }
                else if (_heard == HeronPhase.Buffet)
                {
                    BossSounds.Warn(lib => lib.HeronWingsTell, transform.position);
                }
            }

            foreach (FireSpot lantern in _lanterns)
            {
                // The dead wicks begin to glow again: so long is it still dark.
                lantern.Ember = _brain.Burning == 0 ? _brain.Returning : 0f;
            }

            Present(dt);
            _water.Show(_brain, Mathf.Clamp01((PlainToSee - _seen) / 0.5f), dt);
            ShowEchoes(dt);
            ShowGust(dt);
            Stir(dt);
            KeepClear(players);
        }

        /// <summary>Whoever strikes, parries or calls their echo has seen enough of how it comes.</summary>
        void CutShort(IReadOnlyList<PlayerController> players)
        {
            if (!_brain.Arrives)
            {
                return;
            }

            _since += Time.deltaTime;
            foreach (PlayerController player in players)
            {
                PlayerInputSource input = player != null ? player.InputSource : null;
                if (_since >= _config.ArriveSkip && input != null
                    && (input.AttackPressedThisFrame || input.HeavyAttackPressedThisFrame || input.ParryPressedThisFrame || input.EchoPressedThisFrame))
                {
                    _brain.Hurry();
                }
            }
        }

        /// <summary>A planted echo shines, and in the dark there is no other light. The one it strikes at it keeps its eyes on.</summary>
        void LookForLight(IReadOnlyList<PlayerController> players)
        {
            _planted.Look(players);
            if (_bait == null || !_bait.IsReplaying && !_bait.IsHeld)
            {
                _bait = _planted.Nearest(_middle, _radius - 0.5f);
            }

            _brain.EchoLight = _bait != null ? PlantedEchoes.Flat(_bait) : (Vector2?)null;
        }

        void Strike(PlayerController player, HeronHit hit)
        {
            HitsDealt++;
            float share = _brain.Together ? 1f : _config.AloneDamage;
            var push = new Vector3(hit.Push.x, 0f, hit.Push.y);
            switch (hit.Blow)
            {
                case HeronBlow.Spear:
                    if (player.IsRolling)
                    {
                        // Through under it at the last moment.
                        HitsDealt--;
                        _brain.Answer(parried: false);
                        break;
                    }

                    player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.SpearDamage * share), push, _config.SpearKnockback, parryable: true, parried: Parried, throws: true, from: transform.position));
                    break;
                case HeronBlow.Wing:
                    player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.WingDamage * share), push, _config.WingKnockback, throws: true));
                    break;
                case HeronBlow.Buffet:
                    player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.BuffetDamage * share), push, _config.BuffetKnockback, throws: true));
                    break;
                case HeronBlow.Repeat:
                    Vector3 at = player.transform.position;
                    player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.RepeatDamage * share), push, _config.RepeatKnockback, parryable: true, parried: () => EchoParried(at), throws: true, from: _echoes.StandsFor(at)));
                    break;
            }
        }

        void Parried()
        {
            HitsDealt--;
            _brain.Answer(parried: true);
        }

        /// <summary>That doesn't hold the real one's bill, but the echo is gone.</summary>
        void EchoParried(Vector3 at)
        {
            HitsDealt--;
            _echoes.Break(at);
        }

        /// <summary>An echo of the players has broken one of its own: that strike never falls, and the real one feels it.</summary>
        void EchoBroken(HeronRepeat echo)
        {
            _brain.Broken(echo);
            _strain.StrikeMemory();
        }

        /// <summary>Nobody stands inside one of its feet while it is on the ground.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.IsFlying || IsFolded)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                foreach (Transform foot in _feet)
                {
                    Vector3 off = player.transform.position - foot.position;
                    if (off.y > 1.5f || foot.position.y > _floor + 0.8f)
                    {
                        continue;
                    }

                    off.y = 0f;
                    float inside = _config.FootRadius + player.BodyRadius - off.magnitude;
                    if (inside > 0f)
                    {
                        player.Shove((off.sqrMagnitude > 0.0004f ? off.normalized : transform.right) * Mathf.Min(inside, 9f * Time.deltaTime));
                    }
                }
            }
        }

        // ---- What it stirs up ---------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        static void Sound(System.Func<AudioLibrary, AudioClip> cue, float volume, Vector3 at) =>
            SoundPlayer.PlayCue(cue, volume: volume, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);

        void Show(in HeronEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case HeronEventKind.Draws:
                    // From where it stands: in the dark that tells where it will come from.
                    BossSounds.Warn(lib => lib.HeronTell, transform.position);
                    break;
                case HeronEventKind.Struck:
                    BossSounds.Do(lib => lib.HeronSpear, at);
                    CameraShake.Add(0.4f);
                    _spray.Ring(at, 1.8f, 20, 0.45f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Foam, Water, 22, 7.5f, 0.16f);
                    break;
                case HeronEventKind.Answered:
                    // The more of a round is answered, the more it throws.
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.2f, Vector3.up, Gold, Color.white, 10 + 10 * one.Index, 5f + one.Index, 0.15f);
                    break;
                case HeronEventKind.Stuck when one.Index > 0:
                    Sound(lib => lib.ShieldCrack, 0.8f, at);
                    CameraShake.Add(0.8f);
                    _spray.Ring(at, 3f, 34, 0.55f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Pale, Violet, 34, 8f, 0.24f);
                    break;
                case HeronEventKind.Tears:
                    // It has had enough: the floor breaks open round its bill.
                    BossSounds.Do(lib => lib.HeronTear, _head.position, 1f);
                    CameraShake.Add(0.6f);
                    _spray.Ring(at, 2.6f, 30, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Pale, Foam, 26, 8f, 0.2f);
                    break;
                case HeronEventKind.Lured when _bait != null:
                    _bait.StandAsBait(1.5f);
                    break;
                case HeronEventKind.Fooled:
                    // Its bill goes through the echo into the floor, and the echo's light runs up it: there it stands.
                    Sound(lib => lib.EchoBreak, 0.6f, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.2f, Vector3.up, Color.white, Violet, 24, 6f, 0.16f);
                    if (_bait != null)
                    {
                        _bait.Hold(_config.BaitStuck);
                    }

                    break;
                case HeronEventKind.Buffeted:
                    BossSounds.Do(lib => lib.HeronWings, at, 1f);
                    CameraShake.Add(0.55f);
                    _gustTime = 0f;
                    _gustAt = one.At;
                    _spray.Ring(at, 4.2f, 44, 0.6f);
                    break;
                case HeronEventKind.LeftGround:
                    BossSounds.Do(lib => lib.HeronWings, at, 0.8f, 1.15f);
                    CameraShake.Add(0.35f);
                    _spray.Ring(at, 3.4f, 34, 0.55f);
                    break;
                case HeronEventKind.WingDown:
                    BossSounds.Warn(lib => lib.WingSweep, at);
                    CameraShake.Add(0.2f);
                    break;
                case HeronEventKind.Stumbles:
                    // Its feet slip away under it, in a sheet of water.
                    BossSounds.Do(lib => lib.HeronBuckle, at, 1f);
                    CameraShake.Add(0.5f);
                    _spray.Ring(at, 4f, 40, 0.6f);
                    break;
                case HeronEventKind.PutOut:
                    _lanterns[one.Index].PutOut();
                    Sound(lib => lib.FoamFall, 0.8f, at);
                    if (_brain.Burning == 0)
                    {
                        BossSounds.Warn(lib => lib.HeronCall, _head.position);
                    }

                    break;
                case HeronEventKind.Rekindled:
                    if (_brain.Phase == HeronPhase.Stuck)
                    {
                        // Shaken out of its crown.
                        ShardBurst.Spawn(_debrisMaterial, _head.position + Vector3.up, Vector3.down, Spark, Color.white, 20, 5f, 0.14f);
                    }

                    Sound(lib => lib.Refuge, 0.7f, at);
                    _lanterns[one.Index].Kindle();
                    break;
                case HeronEventKind.Dives:
                    BossSounds.Warn(lib => lib.HeronWingsTell, at);
                    break;
                case HeronEventKind.Alighted:
                    // All of it at once out of the sky: the pool stands up round it.
                    BossSounds.Do(lib => lib.WaterSpout, at, 1f, 0.65f);
                    BossSounds.Do(lib => lib.HeronWings, at, 1f, 0.85f);
                    CameraShake.Add(0.9f);
                    _gustTime = 0f;
                    _gustAt = one.At;
                    _spray.Ring(at, 2.4f, 40, 0.8f);
                    _spray.Ring(at, 5f, 60, 0.7f);
                    _spray.Ring(at, 8f, 60, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Foam, Water, 60, 11f, 0.24f);
                    break;
                case HeronEventKind.Called:
                    SoundPlayer.PlayCue(lib => lib.HeronCall, volume: 1f, pitchJitter: 0f, worldPos: _head.position, rank: SoundRank.Warning);
                    BossSounds.Do(lib => lib.HeronWings, at, 0.8f);
                    CameraShake.Add(0.5f);
                    _spray.Ring(at, 4.2f, 40, 0.5f);
                    break;
                case HeronEventKind.Touched:
                    BossSounds.Do(lib => lib.WaterSpout, at, 0.95f, 0.8f);
                    CameraShake.Add(0.4f);
                    _spray.Ring(at, 2.8f, 30, 0.55f);
                    break;
                case HeronEventKind.Stirred:
                    Sound(lib => lib.WakeReturn, 0.75f, at);
                    break;
                case HeronEventKind.Repeated:
                    Sound(lib => lib.WaterSpout, 0.85f, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Color.white, Violet, 16, 6f, 0.16f);
                    CameraShake.Add(0.25f);
                    _water.Strike(one.At);
                    break;
            }
        }

        /// <summary>Its echo, wherever that strikes. Before the first time it steps out of its side, for all to see.</summary>
        void ShowEchoes(float dt)
        {
            if (!_echoShown && _brain.Stage >= 1 && _brain.Phase == HeronPhase.Stalk)
            {
                _echoShown = true;
                _echoes.StepOut(transform.position, _brain.Heading);
                SoundPlayer.PlayCue(lib => lib.HeronCall, volume: 0.8f, pitchJitter: 0f, worldPos: transform.position, rank: SoundRank.Warning, pitch: 1.25f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 4f, Vector3.up, Color.white, Violet, 30, 8f, 0.22f);
                CameraShake.Add(0.4f);
            }

            _echoes.Show(_brain, _targets, dt);
        }

        /// <summary>The ring its wings beat out of the water.</summary>
        void ShowGust(float dt)
        {
            if (_gustTime < 0f)
            {
                return;
            }

            float u = _gustTime / HeronBrain.GustTime;
            if (u >= 1f)
            {
                _gustTime = -1f;
                _gust.Hide();
                return;
            }

            _gust.Show(_gustAt, _brain.GustReach(_gustTime), 1f - u * u * u);
            _gustTime += dt;
        }

        /// <summary>A place on its low wing, so far in from the tip (share).</summary>
        Vector3 LowWingAt(float inward)
        {
            Vector3 at = Vector3.Lerp(_wingTips[_brain.LowWing > 0 ? 0 : 1].position, transform.position, inward);
            at.y = Mathf.Max(at.y, _floor + 0.7f);
            return at;
        }

        /// <summary>Its feet in the water. The less of it there is to see, the more of them there is to hear.</summary>
        void Step()
        {
            for (int i = 0; i < _lifted.Length; i++)
            {
                float height = _feet[i].position.y - _floor;
                if (height > 0.45f)
                {
                    _lifted[i] = true;
                }
                else if (height < 0.25f && _lifted[i])
                {
                    _lifted[i] = false;
                    if (_brain.IsThere)
                    {
                        int which = Random.Range(0, 3);
                        Sound(lib => lib.ShallowsStep(which), 0.3f + 0.6f * (1f - _seen), _feet[i].position);
                        _spray.Ring(Ground(Flat(_feet[i].position)), 0.7f, 5, 0.3f);
                    }
                }
            }
        }

        void Stir(float dt)
        {
            Step();
            _puff += dt;
            if (_puff < 0.03f)
            {
                return;
            }

            _puff = 0f;
            Vector3 ahead = Ground(_brain.Forward) - Vector3.up * _floor;
            switch (_brain.Phase)
            {
                case HeronPhase.Skim when _brain.Height < 0.8f:
                    // The tip of its wing cuts the water open.
                    Vector3 tip = _wingTips[_brain.LowWing > 0 ? 0 : 1].position;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 from = Vector3.Lerp(tip, transform.position, Random.Range(0f, 0.45f));
                        from.y = _floor + 0.15f;
                        _spray.Throw(from, from - ahead * Random.Range(0.4f, 1.6f) + Vector3.up * Random.Range(0.6f, 1.9f) + transform.right * Random.Range(-0.4f, 0.4f), 0.42f, 0.6f);
                    }

                    CameraShake.Add(0.012f);
                    break;
                case HeronPhase.Stalk:
                case HeronPhase.Rise:
                    foreach (Transform foot in _feet)
                    {
                        if (foot.position.y < _floor + 0.45f && _brain.Speed > 1f && Random.value < 0.3f)
                        {
                            Vector3 from = new Vector3(foot.position.x, _floor + 0.12f, foot.position.z);
                            _spray.Throw(from, from + ahead * 0.5f + Vector3.up * Random.Range(0.2f, 0.6f), 0.28f, 0.45f);
                        }
                    }

                    break;
                case HeronPhase.Reel when _brain.Speed > 0.6f:
                    // Its feet plough the water.
                    foreach (Transform foot in _feet)
                    {
                        Vector3 heel = new Vector3(foot.position.x, _floor + 0.12f, foot.position.z);
                        _spray.Throw(heel, heel + ahead * Random.Range(0.5f, 1.6f) + Vector3.up * Random.Range(0.4f, 1.2f) + transform.right * Random.Range(-0.6f, 0.6f), 0.36f, 0.5f);
                    }

                    break;
                case HeronPhase.Stuck when _brain.IsOpen && Random.value < 0.35f:
                    ShardBurst.Spawn(_debrisMaterial, Ground(_brain.Position + _brain.Forward * _config.Reach) + Vector3.up * 0.3f, Vector3.up, Violet, Foam, 2, 4f, 0.1f);
                    break;
                case HeronPhase.Folded when _brain.PhaseTime > 1.4f && _brain.PhaseTime < 2.1f:
                    _spray.Ring(Ground(_brain.Position), Random.Range(2f, 5f), 8, 0.5f);
                    break;
            }
        }

        // ---- Looks ------------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);

        /// <summary>The night over the court, set by its owner (0 to 1): the darker it is, the less of its own light the body keeps.</summary>
        public float Night { get; set; }

        void Present(float dt)
        {
            // It leans into its turns.
            _roll = Mathf.Lerp(_roll, _brain.Phase == HeronPhase.Fly ? Mathf.Clamp(_brain.Banks * 0.16f, -28f, 28f) : 0f, 1f - Mathf.Exp(-7f * dt));
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * (IsAway ? Away : _brain.Height), Quaternion.Euler(Sway(5f, 1.1f), _brain.Heading, Sway(13f, 0f) - _roll));
            ShowShadow(dt);
            Appear(dt);
            PoseBody(dt);
            Cue();
        }

        /// <summary>Not in its court, or so high over it that only its shadow is.</summary>
        bool IsAway => _brain.Phase == HeronPhase.Asleep || _brain.Phase == HeronPhase.Arrive && _brain.Height > ShowsBelow;

        void ShowShadow(float dt)
        {
            if (_shadow == null)
            {
                return;
            }

            bool lands = _brain.Phase == HeronPhase.Land && _brain.Arrives;
            float near = lands ? 1f : _brain.Dive;
            float dark = _brain.Phase == HeronPhase.Arrive ? Mathf.Lerp(0.4f, 0.62f, near) * Mathf.Clamp01(_brain.PhaseTime / 0.3f) : lands ? 0.62f * Mathf.Clamp01(_brain.Height / _config.FlyHeight) : 0f;
            _shadow.Show(Ground(_brain.Position) + Vector3.up * 0.17f, _brain.Heading, near, dark, dt);
        }

        /// <summary>How much of it can be seen now: what the court's lanterns show, and more near the party's own and while its bill sits fast.</summary>
        float Visible()
        {
            if (!IsThereToSee)
            {
                return 1f;
            }

            float seen = _config.SeenWith(_brain.Burning);
            if (_brain.Phase == HeronPhase.Stuck)
            {
                seen = Mathf.Max(seen, _config.SeenStuck);
            }

            if (LampShines)
            {
                Vector2 lamp = Flat(_flame.Position);
                float far = Mathf.Min((lamp - _brain.Position).magnitude, (lamp - Flat(_head.position)).magnitude);
                seen = Mathf.Max(seen, _config.SeenByLamp * Mathf.Clamp01(1f - (far - _config.CarriedReach) / LampFades));
            }

            return seen;
        }

        /// <summary>No lantern burns: only its eyes are left of it.</summary>
        bool IsDark => IsThereToSee && _brain.Burning == 0;
        bool IsThereToSee => _brain.Phase != HeronPhase.Asleep && _brain.Phase != HeronPhase.Arrive && _brain.Phase != HeronPhase.Folded;

        bool LampShines => _flame != null && _flame.Shines;

        /// <summary>It is about to strike, or its bill sits fast: then what glows in it flares up, and its eyes open wide.</summary>
        bool Flares => _brain.Phase == HeronPhase.Spear || _brain.Phase == HeronPhase.Buffet || _brain.Phase == HeronPhase.TakeOff || _brain.Phase == HeronPhase.Fly
                       || _brain.Phase == HeronPhase.Skim || _brain.Phase == HeronPhase.Stuck;

        void Appear(float dt)
        {
            _seen = Mathf.MoveTowards(_seen, Visible(), dt * 2.4f);
            _glow = Mathf.MoveTowards(_glow, IsDark ? _seen : Mathf.Max(_seen, Flares ? 1f : _config.Eyes), dt * 5f);
            float gloom = Mathf.Max(Night, 1f - _seen);
            for (int i = 0; i < _skins.Count; i++)
            {
                _skins[i].SetFloat(GloomId, Mathf.Lerp(_glooms[i], _glooms[i] > 0f ? 1f : 0f, gloom));
                _skins[i].SetFloat(FadeId, _seen);
            }

            foreach (Material light in _lights)
            {
                light.SetFloat(FadeId, _glow);
            }

            _darkEyes.Show(IsThereToSee ? Mathf.Clamp01((EyesFrom - _seen) / EyesOver) : 0f, Flares, dt);

            // What can't be seen throws no shadow either.
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].forceRenderingOff = IsAway;
                _renderers[i].shadowCastingMode = _seen < 0.5f ? ShadowCastingMode.Off : _shadows[i];
            }
        }

        void SpawnLampBeam(Vector3 fromLantern)
        {
            var go = new GameObject("Lantern Reveal Beam");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.24f;
            line.endWidth = 0.1f;
            if (_revealBeamMat == null)
            {
                Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Sprites/Default");
                _revealBeamMat = new Material(glow) { name = "RevealBeamMat" };
                if (_revealBeamMat.HasProperty("_BaseColor"))
                {
                    _revealBeamMat.SetColor("_BaseColor", new Color(1f, 0.86f, 0.36f, 0.92f));
                }

                if (_revealBeamMat.HasProperty("_Strength"))
                {
                    _revealBeamMat.SetFloat("_Strength", 2.4f);
                }
            }

            line.sharedMaterial = _revealBeamMat;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.SetPosition(0, fromLantern);
            line.SetPosition(1, _head != null ? _head.position : transform.position + Vector3.up * 2.5f);
            _beams.Add((line, 0f));
            ShardBurst.Spawn(_debrisMaterial, fromLantern, Vector3.up, Gold, Color.white, 16, 4.5f, 0.16f);
            ShardBurst.Spawn(_debrisMaterial, _head != null ? _head.position : transform.position + Vector3.up * 2.5f, Vector3.up, Gold, Violet, 18, 5.2f, 0.18f);
        }

        void UpdateBeams(float dt)
        {
            const float BeamLife = 0.85f;
            for (int i = _beams.Count - 1; i >= 0; i--)
            {
                (LineRenderer line, float age) = _beams[i];
                age += dt;
                if (line == null || age >= BeamLife)
                {
                    if (line != null)
                    {
                        Destroy(line.gameObject);
                    }

                    _beams.RemoveAt(i);
                    continue;
                }

                float fade = 1f - age / BeamLife;
                line.startWidth = 0.26f * fade;
                line.endWidth = 0.12f * fade;
                line.SetPosition(1, _head != null ? _head.position : transform.position + Vector3.up * 2.5f);
                _beams[i] = (line, age);
            }
        }

        /// <summary>It sways about its feet while it stumbles, less and less (degrees).</summary>
        float Sway(float most, float shift)
        {
            float u = _brain.PhaseTime / Mathf.Max(0.01f, _brain.ReelFor);
            return _brain.Phase != HeronPhase.Reel || u >= 1f ? 0f : most * Mathf.SmoothStep(0f, 1f, u * 6f) * (1f - u) * Mathf.Cos(shift + u * 11f);
        }

        void PoseBody(float dt)
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case HeronPhase.Asleep:
                    Pose("Sleep", t % 2f, 0.2f, dt);
                    break;
                case HeronPhase.Arrive:
                    Pose("Fly", t % Clip("Fly").length, 0.14f, dt);
                    break;
                case HeronPhase.Rise:
                    Pose("Wake", t, 0.16f, dt);
                    break;
                case HeronPhase.Stalk when _brain.Speed < 0.5f:
                    Pose("Idle", t % 2f, 0.16f, dt);
                    break;
                case HeronPhase.Stalk:
                    float length = Clip("Walk").length;
                    _stride = (_stride + dt * _brain.Speed / WalkClip / length) % 1f;
                    Pose("Walk", _stride * length, 0.16f, dt);
                    break;
                case HeronPhase.Spear:
                    PoseSpear(dt);
                    break;
                case HeronPhase.Withdraw:
                    Pose("Spear", Holds + t * (SpearEnds - Holds) / HeronBrain.WithdrawTime, 0.05f, dt);
                    break;
                case HeronPhase.Stuck:
                    float out_ = StuckEnds - Free;
                    Pose("Stuck", t < _brain.StuckFor - out_ ? t % Free : Free + t - (_brain.StuckFor - out_), 0.06f, dt);
                    break;
                case HeronPhase.Buffet:
                    Pose("Buffet", t, 0.08f, dt);
                    break;
                case HeronPhase.TakeOff:
                    Pose("TakeOff", t, 0.08f, dt);
                    break;
                case HeronPhase.Fly:
                    Pose("Fly", t % Clip("Fly").length, 0.14f, dt);
                    break;
                case HeronPhase.Skim:
                    Pose(_brain.LowWing > 0 ? "SkimR" : "SkimL", t % 1f, 0.22f, dt);
                    break;
                case HeronPhase.Reel:
                    Pose("Land", Mathf.Lerp(LandsFrom, LandEnds, t / Mathf.Max(0.01f, _brain.ReelFor)), 0.08f, dt);
                    break;
                case HeronPhase.Land:
                    Pose("Land", t, 0.14f, dt);
                    break;
                case HeronPhase.Folded:
                    Pose("Fold", t, 0.12f, dt);
                    break;
            }
        }

        /// <summary>Hop, draw back, wait, and down: the wait is as long as there is time left.</summary>
        void PoseSpear(float dt)
        {
            if (_brain.SinceStrike >= 0f)
            {
                Pose("Spear", Mathf.Min(Strikes + _brain.SinceStrike, Holds), 0f, dt);
                return;
            }

            if (_brain.Marks.Count == 0)
            {
                return;
            }

            float t = _brain.StrikeTime, left = _brain.Marks[0].Left;
            if (_brain.Recoils && t < RecoilTime * 0.6f)
            {
                Pose("Recoil", t, 0.04f, dt);
                return;
            }

            if (left <= StrikeTime)
            {
                Pose("Spear", SpearTime(t, left, _brain.Strike == 0), 0.03f, dt);
                return;
            }

            Pose("Spear", SpearTime(t, left, _brain.Strike == 0), 0.07f, dt);
        }

        /// <summary>Where in the clip its spear is, so long after it began to draw back and so long before it strikes (s).</summary>
        internal static float SpearTime(float t, float left, bool first)
        {
            if (left <= StrikeTime)
            {
                return Strikes - left / StrikeTime * (3 / 30f);
            }

            float ready = t + left - StrikeTime, hop = Mathf.Min(first ? 0.6f : 0.4f, ready * 0.8f), start = first ? 0f : 4 / 30f;
            return t < hop ? Mathf.Lerp(start, Drawn, t / hop) : Mathf.Lerp(Drawn, Strikes - 3 / 30f, (t - hop) / Mathf.Max(0.01f, ready - hop));
        }

        /// <summary>The same, so long after the strike: the bill stays down for a moment and comes out again.</summary>
        internal static float AfterSpear(float since) => since < Holds - Strikes ? Strikes + since : Mathf.Min(SpearEnds, Holds + (since - (Holds - Strikes)) * (SpearEnds - Holds) / HeronBrain.WithdrawTime);

        /// <summary>The gold sign on its bill just before that can be parried; the red one on its low wing, or on its breast before both come down: those can't.</summary>
        void Cue()
        {
            ParryCue.Show(_glint, _bill.position, BossNumbers.RealTime(Soonest(_brain.TimeToBlow), _brain.Tell), _config.ParryCueTime, _head.position);
            bool beats = _brain.Phase == HeronPhase.Buffet;
            ParryCue.ShowHeavy(_heavy, beats ? transform.position + Vector3.up * 3.6f + transform.forward * 1.2f : LowWingAt(0.35f),
                BossNumbers.RealTime(Soonest(beats ? (System.Func<Vector3, float>)_brain.TimeToBuffet : _brain.TimeToWing), _brain.Tell));
        }

        /// <summary>How soon the first of them is struck; 0 for nobody.</summary>
        float Soonest(System.Func<Vector3, float> timeTo)
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? timeTo(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            return soonest;
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _headPart, _basket;
        readonly BossHitZones.Zone[] _stilts = new BossHitZones.Zone[2];

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet, core: 0.12f);
            _headPart = _zones.Weak("head", _head.name, new Vector3(0f, 7.8f, 3.3f), 1.5f);
            _basket = _zones.Weak("basket", "body", new Vector3(0f, 3.75f, 1.5f), 1.6f);
            for (int i = 0; i < _stilts.Length; i++)
            {
                _stilts[i] = _zones.Plate("stilt_" + i, _feet[i].name, new Vector3(i == 0 ? -0.5f : 0.5f, 1.4f, 0f));
            }
        }

        void LateUpdate()
        {
            bool there = _brain.IsThere && !_brain.IsFlying, open = there && _brain.IsOpen, slips = there && _brain.Phase == HeronPhase.Reel;
            _headPart.Kind = _basket.Kind = open ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _headPart.Wide = _basket.Wide = open;
            _stilts[0].Kind = _stilts[1].Kind = slips ? BodyZoneKind.Open : there && !open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
