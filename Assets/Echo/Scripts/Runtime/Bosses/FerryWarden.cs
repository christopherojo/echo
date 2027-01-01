using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Bosses
{
    /// <summary>
    /// The Ferry Warden and her ferry in the scene: runs the <see cref="FerryBoat"/>, moves and poses her, the loads and the rail, leans
    /// the world round the deck, and hits through the players' normal defence. Nothing is drawn on the deck to show where she will strike.
    /// </summary>
    [DefaultExecutionOrder(-5)] // the deck's pull on the players belongs to the same frame as their own steps
    public sealed class FerryWarden : MonoBehaviour, IHittable
    {
        [SerializeField] FerryWardenConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The middle of the deck, on its planks. X runs along the ferry to where it is going.")]
        [SerializeField] Vector3 _middle;

        [Tooltip("How deep below the deck the water is (m).")]
        [Min(0f)] [SerializeField] float _water = 1.2f;
        [SerializeField] LeaningWorld _leaning;

        [Tooltip("In the order of the deck's own pieces.")]
        [SerializeField] FerryRailBody[] _rails = new FerryRailBody[0];
        [SerializeField] FerryLoadBody[] _loads = new FerryLoadBody[0];

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("The ballast on her shoulders, and the same one as it hangs at the mast until she takes it.")]
        [SerializeField] Renderer _yoke;
        [SerializeField] GameObject _ballast;

        [Tooltip("The glass floats on her breast and back: seen while she can be hurt.")]
        [SerializeField] Renderer _float;

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] BossBar _bar;

        // Speeds at which the feet of her walking takes keep pace (m/s), from build.py times the model's scale.
        const float WalkPace = 2.16f, SidePace = 1.61f, RunPace = 5.5f;
        const float Fade = 0.14f;

        /// <summary>The oar sways back so far while she holds a chop (s of its take).</summary>
        const float HoldSway = 0.12f;

        /// <summary>How far round her the splinters of the players' echoes go (m), and how thick her own echoes are to be struck (m).</summary>
        const float SplintersOut = 1.3f, EchoThick = 1.2f;

        /// <summary>Her clasp of the crown rises this long after nothing is left of her (s).</summary>
        const float CrownAfter = 0.35f;
        const int CrownPart = 12;

        /// <summary>It stays this far from the rail and from what lies on the deck (m).</summary>
        const float CrownRoom = 2f;

        /// <summary>Whoever is this far below the deck is overboard (m).</summary>
        const float Overboard = 0.75f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f), Pale = new Color(0.8f, 0.8f, 0.8f);
        static readonly Color Reed = new Color(0.72f, 0.58f, 0.36f), Felt = new Color(0.36f, 0.27f, 0.46f);
        static readonly Color Wood = new Color(0.62f, 0.40f, 0.36f), DarkWood = new Color(0.34f, 0.22f, 0.30f);
        static readonly Color Dust = new Color(0.82f, 0.76f, 0.78f), DustShade = new Color(0.54f, 0.47f, 0.56f);
        static readonly Color Spray = new Color(0.86f, 0.90f, 1f), SprayShade = new Color(0.56f, 0.56f, 0.82f);
        static readonly Color Lamp = new Color(0.65f, 0.94f, 0.78f), Violet = new Color(0.7f, 0.36f, 1f);

        readonly List<BossTarget> _seen = new List<BossTarget>(), _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _take = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, Transform> _bone = new Dictionary<string, Transform>();
        readonly Dictionary<int, float> _held = new Dictionary<int, float>();
        FerryBoat _boat;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        StarFlash _glint, _heavy;
        DustCloud _dust, _spray;
        HitReel _reelOnHit;
        BossShatter _shatter;
        BossCrownDrop _crownDrop;
        BossHitZones _zones;
        BossHitZones.Zone _breast, _back;
        BossMemory _memory;
        BossStrain _strain;
        Quaternion _modelTurn;
        FerryPhase _was;
        int _moves;
        float _stride, _clock, _travelled, _dustClock, _slideSound, _creak;
        bool _turned, _lay, _winded;
        Vector3 _oarDown = Vector3.down;

        public FerryBoat Boat => _boat;
        public FerryWardenBrain Brain => _boat.Warden;
        public FerryWardenConfig Config => _config;
        public Health Health => _health;
        public StarFlash Glint => _glint;

        /// <summary>The red sign of what no blade holds.</summary>
        public StarFlash HeavySign => _heavy;

        /// <summary>Her own echoes, and what the players' have left on her.</summary>
        public BossMemory Memory => _memory;
        public BossStrain Strain => _strain;
        public Vector3 Middle => _middle;
        public IReadOnlyList<FerryLoadBody> LoadBodies => _loads;
        public IReadOnlyList<FerryRailBody> RailBodies => _rails;
        public bool IsBeaten => Brain.Phase == FerryPhase.Beaten;

        /// <summary>And nothing of her is left.</summary>
        public bool IsGone => _shatter != null && _shatter.IsGone;

        /// <summary>She keeps a clasp of the crown: on her own ferry, not where she is a guest.</summary>
        public bool KeepsCrownPart { get; set; }

        /// <summary>It has come out of her, and nobody has it yet.</summary>
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;

        /// <summary>Players she has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Players who went overboard.</summary>
        public int Overboards { get; private set; }

        /// <summary>How far the ferry has to go in all (m).</summary>
        public float Crossing { get; set; }

        /// <summary>How far it has gone (m).</summary>
        public float Travelled => _travelled;

        void Awake()
        {
            var loads = new Vector2[_loads.Length];
            for (int i = 0; i < loads.Length; i++)
            {
                loads[i] = OnDeck(_loads[i].transform.position);
            }

            _boat = new FerryBoat(_config, loads, OnDeck(transform.position), new Vector2(transform.forward.x, transform.forward.z), Environment.TickCount);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _take[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                _bone[bone.name] = bone;
            }

            FindOar();
            _strain = BossStrain.On(_bone["Torso"], SplintersOut, () => _joinManager.Players.Count);
            MakeEchoes();
            _poser = new ClipPoser(_animator, "Ferry Warden");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Dust, DustShade);
            _spray = new DustCloud(transform.parent, _debrisMaterial, Spray, SprayShade);
            _reelOnHit = new HitReel(_animator.gameObject);
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Lamp, core: 0.3f);
            _breast = _zones.Weak("breast", "Torso", new Vector3(0f, 1.94f, 0.57f), 0.8f);
            _back = _zones.Weak("back", "Torso", new Vector3(0f, 2.04f, -0.73f), 0.8f);
            for (int i = 0; i < _loads.Length; i++)
            {
                int load = i;
                _loads[i].Own(hit => LoadStruck(load, hit));
            }

            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            _was = Brain.Phase;
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _memory?.Destroy();
        }

        /// <summary>Copies of her as she stands there now: one that stamps and one that runs. They have no glass float, since no sword hurts them.</summary>
        void MakeEchoes()
        {
            _modelTurn = _animator.transform.localRotation;
            _memory = new BossMemory(transform.parent, _animator.gameObject, 2, _glintMaterial) { Strain = _strain };
            for (int i = 0; i < _memory.Count; i++)
            {
                _memory.Part(i, _float.transform).gameObject.SetActive(false);
                _memory.Root(i).GetComponentInChildren<MemoryBody>().GetComponent<CapsuleCollider>().radius = EchoThick;
            }
        }

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            Brain.HealthLeft = left;
            Brain.Chain.Set();
            Brain.Pressure = Difficulty.Pressure(players);
            Brain.Tricks = Difficulty.BossTricks;
            Brain.Cunning = !BossChain.Singly;
            Brain.Begin();
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: she stands at the oar again, everything is tied down, and the ferry is back where it was.</summary>
        public void ResetFight()
        {
            _boat.Reset();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reelOnHit.Clear();
            _strain.Clear();
            _memory.Clear();
            if (_shatter != null)
            {
                _shatter.Restore();
            }

            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            _held.Clear();
            _bar.Hide();
            _was = Brain.Phase;
            Present(0f);
        }

        /// <summary>She was beaten long ago, and the ferry is across; her clasp of the crown is on it if nobody took that.</summary>
        public void BeGone(bool pieceTaken)
        {
            Brain.Beat();
            _travelled = Crossing;
            _leaning.Lean = Vector2.zero;
            _leaning.Travelled = Vector3.right * _travelled;
            _ballast.SetActive(false);
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.LeftAt(World(CrownPlace(new Vector2(_config.DeckHalf.x * 0.5f, 0f))), _joinManager.Players, "Ferry Warden", CrownPart);
            }

            gameObject.SetActive(false);
        }

        /// <summary>
        /// On open planks beside where she fell, towards whoever is nearest to her: the deck itself knows its rail, its mast and its
        /// loads, where a look downward would take the top of a bale for the ground.
        /// </summary>
        Vector2 CrownPlace(Vector2 from)
        {
            Vector2 near = Vector2.zero;
            float least = float.MaxValue;
            foreach (PlayerController player in _joinManager.Players)
            {
                float far = player == null || player.IsDead ? float.MaxValue : Vector2.Distance(OnDeck(player.transform.position), from);
                if (far < least)
                {
                    least = far;
                    near = OnDeck(player.transform.position);
                }
            }

            Vector2 best = _boat.Deck.Keep(from, CrownRoom, 1f);
            float most = float.MinValue, aside = CrownArt.Load().Aside;
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                Vector2 at = _boat.Deck.Keep(from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * aside, CrownRoom, 1f);
                float room = Mathf.Min(CrownRoom, Vector2.Distance(at, from));
                foreach (FerryLoad load in _boat.Loads)
                {
                    room = load.State == FerryLoadState.Gone ? room : Mathf.Min(room, Vector2.Distance(at, load.Position));
                }

                float worth = room - 0.2f * Vector2.Distance(at, near);
                if (worth > most)
                {
                    most = worth;
                    best = at;
                }
            }

            return best;
        }

        // ---- struck -----------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!Brain.Fighting)
            {
                return false;
            }

            // The reeds keep out blades, not memories.
            float share = hit.IsEcho ? Mathf.Max(Brain.Share, _config.FirmShareEcho) : Brain.Share;
            bool rings = share < 1f;
            float damage = hit.Damage * share, before = _health.Current;
            float taken = Mathf.Min(BossNumbers.Taken(damage), Mathf.Max(0f, before - _health.Max * Brain.Floor));
            bool died = _health.Damage(taken);
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _health.Current, died, boss: true);
            Brain.HealthLeft = _health.Fraction;
            _strain.Strike(hit);
            if (!hit.IsEcho)
            {
                Brain.Hurt(damage, hit.AttackerIndex);
            }

            if (rings)
            {
                // The reeds take most of it.
                Vector3 at = transform.position + Vector3.up * 1.7f - hit.Direction * 0.7f;
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: transform.position);
                _zones.Ring(at, hit.Direction);
            }
            else
            {
                SwordSounds.Hit(hit, transform.position);
                _reelOnHit.Hit(hit.HitStop);
            }

            if (taken >= 0.5f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 3.1f, Mathf.RoundToInt(taken).ToString(), rings ? Pale : hit.DisplayColor);
            }

            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                Brain.Beat();
                _strain.Clear();
                _bar.Hide();
                BossSounds.Do(lib => lib.BossFall, transform.position, 0.9f);
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                CameraShake.Add(0.5f);
                _shatter = BossShatter.Play(gameObject, _debrisMaterial, Reed, Felt, _take["LetGo"].length);
                if (KeepsCrownPart)
                {
                    _crownDrop = BossCrownDrop.At(World(CrownPlace(Brain.Position)), _joinManager.Players, "Ferry Warden", CrownPart, _take["LetGo"].length + CrownAfter);
                }
            }

            return false;
        }

        /// <summary>The first blow cuts the ropes; from then on a load goes where the deck and the players send it.</summary>
        bool LoadStruck(int index, HitInfo hit)
        {
            if (!Brain.Fighting)
            {
                return false;
            }

            bool lashed = _boat.Loads[index].State == FerryLoadState.Lashed;
            if (!_boat.StrikeLoad(index, new Vector2(hit.Direction.x, hit.Direction.z), hit.IsHeavy))
            {
                return false;
            }

            Vector3 at = _loads[index].transform.position + Vector3.up * 0.7f;
            BossSounds.Do(_ => _config.Thump, at, 0.6f, lashed ? 1.35f : 1.15f);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction * 0.5f, lashed ? Gold : Reed, Color.white, lashed ? 14 : 6, 4.5f, 0.12f);
            return true;
        }

        // ---- time -------------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Rescue(players);
            PartyFight.Collect(players, _seen);
            _targets.Clear();
            foreach (BossTarget one in _seen)
            {
                _targets.Add(new BossTarget(one.Id, one.Position - _middle, one.Alive, one.Plunging, one.Drinking));
                PlayerController player = players[one.Id];
                float held = player != null && player.IsCharging ? (_held.TryGetValue(one.Id, out float so) ? so : 0f) + Time.deltaTime : 0f;
                _held[one.Id] = held;
                Brain.Charging(one.Id, held);
            }

            AnswerEchoes();
            float real = Time.deltaTime, dt = BossNumbers.Clock(_reelOnHit.Tick(real), Brain.Tell);
            foreach (FerryStrike strike in _boat.Tick(real, dt, _targets))
            {
                Strike(players[strike.Id], strike);
            }

            Hear();
            Present(dt);
            Slide(players);
            CarryRiders(players);
            KeepClear(players);
            Stir(real);
        }

        /// <summary>What the players' echoes have done: broken one of hers, or left so much on her that she can't hold herself.</summary>
        void AnswerEchoes()
        {
            if (_memory.IsBroken(Brain.Stamper.Id))
            {
                Brain.Lose(Brain.Stamper);
            }

            if (_memory.IsBroken(Brain.Runner.Id))
            {
                Brain.Lose(Brain.Runner);
            }

            if (_strain.IsDue && Brain.Overcome())
            {
                _strain.Spend();
            }
        }

        void Strike(PlayerController player, FerryStrike strike)
        {
            HitsDealt++;
            var way = new Vector3(strike.Way.x, 0f, strike.Way.y);
            (float damage, float knockback) = strike.Blow switch
            {
                FerryBlow.Chop => (_config.Chop.Damage, _config.Chop.Knockback),
                FerryBlow.Butt => (_config.Butt.Damage, _config.Butt.Knockback),
                FerryBlow.Scoop => (_config.Scoop.Damage, _config.Scoop.Knockback),
                FerryBlow.Stamp => (_config.Stamp.Damage, _config.Stamp.Knockback),
                FerryBlow.Leap => (_config.Leap.Damage, _config.Leap.Knockback),
                FerryBlow.Lance => (_config.Lance.Damage, _config.Lance.Knockback),
                FerryBlow.Body => (_config.BodyDamage, _config.BodyKnockback),
                FerryBlow.Shoved => (_config.Shove.Damage, _config.Shove.Knockback),
                FerryBlow.Ballast => (_config.RockDamage, _config.RockKnockback),
                FerryBlow.EchoStamp => (_config.Stamp.Damage * _config.EchoShare, _config.Stamp.Knockback),
                FerryBlow.EchoLance => (_config.Lance.Damage * _config.EchoShare, _config.Lance.Knockback),
                _ => (_config.LoadDamage, _config.LoadKnockback),
            };
            bool turned = strike.Blow == FerryBlow.Chop || strike.Blow == FerryBlow.Butt;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), way, knockback, parryable: turned, parried: turned ? Parried : (Action)null, throws: !turned && strike.Blow != FerryBlow.Load, from: World(strike.From)));
        }

        void Parried()
        {
            if (!Brain.Parried())
            {
                // Only the blow is stopped.
                ShardBurst.Spawn(_debrisMaterial, Butt, Vector3.up, Reed, Color.white, 6, 4f, 0.12f);
            }
        }

        // ---- the deck and the players -------------------------------------------------------------------------------------------

        /// <summary>Whoever went overboard is hurt and stands on the deck again, on its high side and away from her.</summary>
        void Rescue(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.transform.position.y > _middle.y - Overboard)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                if (player.IsDead)
                {
                    // Their partner has to be able to reach them.
                    Vector2 near = _boat.Deck.Keep(OnDeck(at), 1.6f, 0.5f);
                    player.RideLying(World(near) + Vector3.up * 0.05f - at);
                    continue;
                }

                Overboards++;
                Splash(new Vector3(at.x, _middle.y - _water, at.z), 1.5f, 24);
                player.CarryTo(World(SafePlace(OnDeck(at))), Mathf.Min(BossNumbers.Dealt(_config.OverboardDamage), Mathf.Max(0f, player.Life.Health.Current - 1f)));
            }
        }

        /// <summary>Not where they fell in, but not across the whole deck from it either.</summary>
        Vector2 SafePlace(Vector2 from)
        {
            Vector2 best = Vector2.zero;
            float most = float.MinValue;
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Vector2 at = _boat.Deck.Keep(new Vector2(Mathf.Cos(a) * _config.DeckHalf.x, Mathf.Sin(a) * _config.DeckHalf.y) * 0.62f, 2f, 0.5f);
                float clear = Mathf.Min(6f, Vector2.Distance(at, Brain.Position));
                foreach (FerryLoad load in _boat.Loads)
                {
                    clear = load.State == FerryLoadState.Gone ? clear : Mathf.Min(clear, 2.4f * Vector2.Distance(at, load.Position));
                }

                float worth = clear - 0.25f * Vector2.Distance(at, from) - Vector2.Dot(at, _boat.Lean.Angle) * 0.03f;
                if (worth > most)
                {
                    most = worth;
                    best = at;
                }
            }

            return best;
        }

        /// <summary>On a deck this steep everybody's feet slip downhill a little.</summary>
        void Slide(IReadOnlyList<PlayerController> players)
        {
            if (!Brain.Fighting)
            {
                return;
            }

            FerryLean lean = _boat.Lean;
            float steep = Mathf.Clamp01((lean.Steepness - _config.PlayerSlidesFrom) / Mathf.Max(0.1f, _config.LeanMost - _config.PlayerSlidesFrom));
            float speed = steep * _config.PlayerSlide * (Brain.IsOpen ? _config.PlayerSlideOpen : 1f);
            var way = new Vector3(lean.Downhill.x, 0f, lean.Downhill.y);
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || !player.IsGrounded || player.transform.position.y < _middle.y - 0.3f)
                {
                    continue;
                }

                // The rail holds them, and at a gap the last step is their own.
                Vector2 at = OnDeck(player.transform.position);
                float left = _boat.Deck.ToEdge(at, out int side);
                if (left > 0.55f || _boat.Deck.RailAt(at, side).Broken && left > 0f)
                {
                    player.Shove(way * (speed * Time.deltaTime));
                }
            }
        }

        /// <summary>Whoever stands on a load goes with it.</summary>
        void CarryRiders(IReadOnlyList<PlayerController> players)
        {
            foreach (FerryLoad load in _boat.Loads)
            {
                if (load.State != FerryLoadState.Loose || load.Velocity.sqrMagnitude < 1e-4f)
                {
                    continue;
                }

                foreach (PlayerController player in players)
                {
                    if (player == null)
                    {
                        continue;
                    }

                    Vector3 at = player.transform.position;
                    float high = at.y - _middle.y;
                    if (Vector2.Distance(OnDeck(at), load.Position) > _config.LoadRadius + 0.35f)
                    {
                        continue;
                    }

                    Vector3 step = new Vector3(load.Velocity.x, 0f, load.Velocity.y) * Time.deltaTime;
                    if (high > _config.LoadHeight - 0.25f && high < _config.LoadHeight + 0.35f && player.IsGrounded)
                    {
                        player.Ride(step + Vector3.down * 0.05f);
                    }
                    else if (high < _config.LoadHeight - 0.25f && !player.IsDead)
                    {
                        // Pushed ahead of it, however slow it is.
                        Vector2 off = OnDeck(at) - load.Position;
                        float inside = _config.LoadRadius + player.BodyRadius - off.magnitude;
                        if (inside > 0f)
                        {
                            Vector2 out_ = off.sqrMagnitude > 0.0004f ? off.normalized : load.Velocity.normalized;
                            player.Shove(new Vector3(out_.x, 0f, out_.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                        }
                    }
                }
            }
        }

        /// <summary>Nobody stands inside her or on the rail.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                float high = at.y - _middle.y;
                Vector2 deck = OnDeck(at);
                float edge = _boat.Deck.ToEdge(deck, out int side);
                FerryRail rail = _boat.Deck.RailAt(deck, side);
                if (edge < 0.45f && edge > -0.6f && high > 0.5f && !rail.Broken && player.IsGrounded)
                {
                    player.Shove(new Vector3(-rail.Out.x, 0f, -rail.Out.y) * (4f * Time.deltaTime));
                }

                if (IsBeaten || Brain.Height > 0.3f || Brain.Running || high > _config.BodyHeight || !gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector2 off = deck - Brain.Position;
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 out_ = off.sqrMagnitude > 0.0004f ? off.normalized : Brain.Facing;
                    player.Shove(new Vector3(out_.x, 0f, out_.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- heard ------------------------------------------------------------------------------------------------------------

        void Hear()
        {
            Vector3 here = transform.position;
            if (Brain.Phase != _was || Brain.Moves != _moves)
            {
                float pitch = Brain.Phase switch
                {
                    FerryPhase.Chop => 1f,
                    FerryPhase.Butt => 1.25f,
                    FerryPhase.ButtAgain => 1.35f,
                    FerryPhase.Scoop => 1.1f,
                    FerryPhase.Stamp => 0.84f,
                    FerryPhase.Leap => 0.92f,
                    FerryPhase.Lance => 0.76f,
                    FerryPhase.Shove => 1.05f,
                    _ => 0f,
                };
                if (pitch > 0f)
                {
                    BossSounds.Warn(lib => lib.KeeperTell, here, 1f, pitch);
                }

                switch (Brain.Phase)
                {
                    case FerryPhase.Reel:
                        BossSounds.Do(lib => lib.ShieldCrack, here, 0.9f);
                        ShardBurst.Spawn(_debrisMaterial, here + Vector3.up * 1.8f, Ahead + Vector3.up, Gold, Color.white, 20, 6f, 0.18f);
                        CameraShake.Add(0.35f);
                        break;
                    case FerryPhase.Burst:
                    case FerryPhase.TakeYoke:
                        BossSounds.Warn(lib => lib.LordTell, here, 0.9f, 0.9f);
                        break;
                    case FerryPhase.Beaten:
                        break;
                }

                _was = Brain.Phase;
                _moves = Brain.Moves;
            }

            if (Brain.IsWinded != _winded)
            {
                _winded = Brain.IsWinded;
                if (_winded)
                {
                    BossSounds.Do(lib => lib.WrightBreath, here + Vector3.up * 2f, 1f, 0.85f);
                }
            }

            foreach (FerryHappening one in _boat.Events)
            {
                Tell(one);
            }

            // The planks creak as they go down.
            _creak -= Time.deltaTime;
            if (_creak <= 0f && _boat.Lean.Steepness > 3.2f && Brain.Fighting)
            {
                _creak = Random.Range(1.8f, 3f);
                BossSounds.Do(_ => _config.Creak, _middle, 0.55f, Random.Range(0.85f, 1.1f));
            }
        }

        void Tell(FerryHappening one)
        {
            Vector3 at = World(one.At);
            switch (one.What)
            {
                case FerryEvent.Struck:
                    bool heavy = Brain.Phase == FerryPhase.Chop || Brain.Phase == FerryPhase.Scoop;
                    BossSounds.Do(lib => heavy ? lib.KeeperPole : lib.WoodLash, at, 0.9f, heavy ? 0.9f : 1.2f);
                    if (heavy)
                    {
                        _dust.Ring(at, 1.1f, 14, 0.34f);
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.1f, Vector3.up, Wood, DarkWood, 8, 4.5f, 0.13f);
                        CameraShake.Add(0.2f);
                    }

                    break;
                case FerryEvent.Stomped:
                case FerryEvent.Landed:
                    bool lands = one.What == FerryEvent.Landed;
                    BossSounds.Do(lib => lib.LordLand, at, lands ? 0.95f : 0.8f, lands ? 1f : 1.12f);
                    _dust.Ring(at, lands ? 2.6f : 1.4f, lands ? 26 : 14, 0.42f);
                    CameraShake.Add(lands ? 0.45f : 0.3f);
                    // The water jumps along the side that goes down.
                    SprayAlong(new Vector2(one.At.x / _config.DeckHalf.x, one.At.y / _config.DeckHalf.y), lands ? 9 : 5);
                    break;
                case FerryEvent.TookOff:
                    BossSounds.Do(_ => _config.Thump, at, 0.8f, 0.85f);
                    _dust.Ring(at, 1.5f, 16, 0.4f);
                    break;
                case FerryEvent.RunsOff:
                    BossSounds.Do(lib => lib.RamRun, at, 0.7f, 1.2f);
                    break;
                case FerryEvent.Slips:
                    BossSounds.Do(_ => _config.Skid, at, 0.95f, 1.12f);
                    _dust.Ring(at, 1f, 12, 0.34f);
                    break;
                case FerryEvent.Crashed:
                    BossSounds.Do(lib => lib.RamCrash, at, 0.9f, 1.05f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1f, Vector3.up, Gold, Color.white, 16, 5.5f, 0.16f);
                    CameraShake.Add(0.55f);
                    break;
                case FerryEvent.RailBroke:
                    for (int i = 0; i < _boat.Deck.Rails.Count; i++)
                    {
                        FerryRail rail = _boat.Deck.Rails[i];
                        if (rail.Broken && !_rails[i].IsBroken)
                        {
                            var out_ = new Vector3(rail.Out.x, 0f, rail.Out.y);
                            _rails[i].Burst(_debrisMaterial, out_, Wood, DarkWood);
                            Splash(World(rail.Middle) + out_ * 2.2f + Vector3.down * _water, 1.4f, 20);
                        }
                    }

                    BossSounds.Do(_ => _config.Splinter, at, 1f, 0.9f);
                    break;
                case FerryEvent.Felled:
                    BossSounds.Do(lib => lib.GuardDisarm, at, 0.9f, 0.9f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.8f, Vector3.up, Gold, Color.white, 18, 5.5f, 0.17f);
                    CameraShake.Add(0.45f);
                    break;
                case FerryEvent.Braced:
                    BossSounds.Do(lib => lib.WoodTell, at, 0.9f, 0.8f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.1f, Vector3.up, Wood, DarkWood, 10, 4f, 0.14f);
                    break;
                case FerryEvent.LashingsBurst:
                    BossSounds.Do(lib => lib.Breach, _middle, 0.8f, 1.1f);
                    _dust.Ring(at, 3f, 30, 0.45f);
                    CameraShake.Add(0.6f);
                    break;
                case FerryEvent.YokeTaken:
                    BossSounds.Do(lib => lib.Chain, at, 0.9f, 0.8f);
                    CameraShake.Add(0.3f);
                    break;
                case FerryEvent.LoadLoose:
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.8f, Vector3.up, Gold, Color.white, 9, 4f, 0.1f);
                    break;
                case FerryEvent.LoadThumps:
                    BossSounds.Do(_ => _config.Thump, at, 0.75f);
                    _dust.Ring(at, 0.9f, 8, 0.28f);
                    break;
                case FerryEvent.LoadBroke:
                    BossSounds.Do(_ => _config.Splinter, at, 0.9f, 1.15f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.6f, Vector3.up, Reed, DarkWood, 34, 6.5f, 0.24f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.9f, Vector3.up, Dust, Wood, 14, 4f, 0.32f);
                    CameraShake.Add(0.3f);
                    break;
                case FerryEvent.HoldsBack:
                    BossSounds.Warn(lib => lib.FerryOarHold, at + Vector3.up * 2.5f);
                    break;
                case FerryEvent.TearsLoose:
                    BossSounds.Warn(lib => lib.LordTell, at, 0.95f, 1.1f);
                    _dust.Ring(at, 2.2f, 22, 0.42f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.4f, Vector3.up, Reed, Color.white, 26, 7f, 0.2f);
                    CameraShake.Add(0.35f);
                    break;
                case FerryEvent.EchoComes:
                    BossSounds.Do(lib => lib.EchoRush, at + Vector3.up * 1.4f, 0.9f, 0.8f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.4f, Vector3.up, Violet, Color.white, 18, 4.5f, 0.15f);
                    break;
                case FerryEvent.EchoLanded:
                    BossSounds.Do(lib => lib.FerryEchoStamp, at);
                    _dust.Ring(at, _config.StampReach, 24, 0.42f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Violet, Color.white, 12, 4.5f, 0.14f);
                    CameraShake.Add(0.35f);
                    SprayAlong(_boat.Deck.Outness(one.At), 7);
                    break;
                case FerryEvent.EchoRuns:
                    BossSounds.Do(lib => lib.FerryEchoRun, at);
                    break;
                case FerryEvent.EchoBroke:
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    _memory.Break(one.Load);
                    break;
                case FerryEvent.LoadOver:
                    Vector2 way = one.At.normalized;
                    Splash(at + new Vector3(way.x, 0f, way.y) * 0.8f + Vector3.down * _water, 1.7f, 26);
                    break;
            }
        }

        void Splash(Vector3 at, float size, int count)
        {
            BossSounds.Do(_ => _config.Splash, at, 0.8f);
            _spray.Ring(at, size, count, 0.42f);
            for (int i = 0; i < count / 2; i++)
            {
                Vector3 off = new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f)) * size;
                _spray.Throw(at + off * 0.5f, at + off + Vector3.up * Random.Range(1f, 2.4f) * size, 0.34f, 0.6f);
            }
        }

        /// <summary>Drops all along the side that is down.</summary>
        void SprayAlong(Vector2 down, int count)
        {
            if (down.magnitude < 0.2f)
            {
                return;
            }

            foreach (FerryRail rail in _boat.Deck.Rails)
            {
                if (Vector2.Dot(rail.Out, down.normalized) < 0.55f)
                {
                    continue;
                }

                for (int i = 0; i < count; i++)
                {
                    Vector2 along = Vector2.Lerp(rail.From, rail.To, Random.value) + rail.Out * Random.Range(0.3f, 0.8f);
                    Vector3 from = World(along) + Vector3.down * (_water * 0.8f);
                    _spray.Throw(from, from + new Vector3(rail.Out.x, 0f, rail.Out.y) * Random.Range(0.3f, 1.2f) + Vector3.up * Random.Range(0.8f, 2.2f), 0.36f, 0.7f);
                }
            }
        }

        /// <summary>Dust under what slides and runs.</summary>
        void Stir(float dt)
        {
            _dustClock += dt;
            if (_dustClock < 0.045f)
            {
                return;
            }

            _dustClock = 0f;
            Vector3 feet = World(Brain.Position);
            if (Brain.Phase == FerryPhase.Slide)
            {
                _dust.Scuff(feet + Ahead * 0.7f, 0.5f, 3, 0.4f);
                _slideSound -= 0.045f;
                if (_slideSound <= 0f)
                {
                    _slideSound = 0.45f;
                    BossSounds.Do(_ => _config.Skid, feet, 0.8f);
                }
            }
            else if (Brain.Running)
            {
                _dust.Throw(feet, feet - Ahead * Random.Range(0.6f, 1.3f) + Vector3.up * 0.2f, 0.45f, 0.55f);
            }

            foreach (FerryLoad load in _boat.Loads)
            {
                if (load.State == FerryLoadState.Loose && load.Velocity.magnitude > 1f && Random.value < 0.5f)
                {
                    _dust.Scuff(World(load.Position) - new Vector3(load.Velocity.x, 0f, load.Velocity.y).normalized * 0.6f, 0.4f, 1, 0.3f);
                }
            }
        }

        // ---- looks ------------------------------------------------------------------------------------------------------------

        Vector3 Ahead => new Vector3(Brain.Facing.x, 0f, Brain.Facing.y);
        Vector3 World(Vector2 at) => new Vector3(_middle.x + at.x, _middle.y, _middle.z + at.y);
        Vector2 OnDeck(Vector3 at) => new Vector2(at.x - _middle.x, at.z - _middle.z);

        /// <summary>The oar's two ends, from its bone.</summary>
        Vector3 Blade => _bone["Oar"].position + _bone["Oar"].TransformDirection(_oarDown) * 1.95f;
        Vector3 Butt => _bone["Oar"].position - _bone["Oar"].TransformDirection(_oarDown) * 1.45f;

        /// <summary>At rest the oar stands upright, its blade down: which way that is, as its bone sees it.</summary>
        void FindOar()
        {
            foreach (SkinnedMeshRenderer skin in _animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int index = Array.IndexOf(skin.bones, _bone["Oar"]);
                if (index >= 0)
                {
                    _oarDown = skin.sharedMesh.bindposes[index].MultiplyVector(skin.transform.InverseTransformDirection(Vector3.down)).normalized;
                    return;
                }
            }
        }

        void Present(float dt)
        {
            float goes = Crossing * Mathf.Clamp01(IsBeaten ? 1f : (1f - Brain.HealthLeft) * 0.9f);
            _travelled = dt <= 0f && !Brain.Fighting && !IsBeaten ? 0f : Mathf.MoveTowards(_travelled, goes, _config.CrossingSpeed * (Brain.Fighting || IsBeaten ? 1f : 8f) * Time.deltaTime);
            _leaning.Travelled = Vector3.right * _travelled;
            // Where it lands it lies still, level with the boards of the landing.
            _leaning.Lean = _boat.Lean.Angle * (IsBeaten ? Mathf.SmoothStep(0f, 1f, (Crossing - _travelled) / 7f) : 1f);
            for (int i = 0; i < _loads.Length; i++)
            {
                FerryLoad load = _boat.Loads[i];
                _loads[i].Place(World(load.Position), new Vector3(load.Velocity.x, 0f, load.Velocity.y), load.State == FerryLoadState.Lashed, load.State != FerryLoadState.Gone, Time.deltaTime);
            }

            for (int i = 0; i < _rails.Length; i++)
            {
                _rails[i].Show(_boat.Deck.Rails[i].Broken);
            }

            _yoke.enabled = Brain.HasYoke && !IsGone;
            if (_ballast.activeSelf == Brain.HasYoke)
            {
                _ballast.SetActive(!Brain.HasYoke);
            }

            ShowEchoes(dt);
            if (IsGone)
            {
                return;
            }

            _clock += dt;
            // The take of her stamp and of her entrance lift and turn her themselves.
            Vector3 up = Brain.Phase == FerryPhase.Leap ? Vector3.up * Brain.Height : Vector3.zero;
            transform.SetPositionAndRotation(World(Brain.Position) + up, Quaternion.LookRotation(Ahead));
            Pose(dt);
            _float.enabled = Brain.IsOpen || Brain.IsBare || IsBeaten;
            bool butts = Brain.Phase == FerryPhase.Butt || Brain.Phase == FerryPhase.ButtAgain;
            ParryCue.Show(_glint, butts ? Butt : Blade, BossNumbers.RealTime(Brain.TimeToParry, Brain.Tell), _config.ParryCueTime, transform.position + Vector3.up * 1.8f);
            float soonest = -1f;
            foreach (BossTarget target in _targets)
            {
                float time = Brain.TimeToHeavy(target);
                soonest = time > 0f && (soonest < 0f || time < soonest) ? time : soonest;
            }

            ParryCue.ShowHeavy(_heavy, transform.position + Ahead * 0.75f + Vector3.up * 2f, BossNumbers.RealTime(Mathf.Max(0f, soonest), Brain.Tell));
        }

        void ShowEchoes(float dt)
        {
            FerryEcho stamper = Brain.Stamper, runner = Brain.Runner;
            ShowEcho(stamper, _take["Stamp"], _config.Stamp.Tell - stamper.Left, 0f, dt);
            if (runner.Left > 0f)
            {
                ShowEcho(runner, _take["LanceWind"], _config.Lance.Tell - runner.Left, 0f, dt);
            }
            else
            {
                AnimationClip run = _take["LanceRun"];
                ShowEcho(runner, run, Mathf.Repeat(runner.Run / RunPace, run.length), 0.08f, dt);
            }

            _memory.Tick(Time.deltaTime);
        }

        void ShowEcho(FerryEcho echo, AnimationClip clip, float time, float fade, float dt)
        {
            if (!echo.IsThere)
            {
                _memory.Hide(echo.Id);
                return;
            }

            var ahead = new Vector3(echo.Facing.x, 0f, echo.Facing.y);
            Vector3 at = World(echo.At);
            _memory.Show(echo.Id, at, Quaternion.LookRotation(ahead) * _modelTurn, clip, Mathf.Max(0f, time), 1f, fade, dt);
            _memory.Part(echo.Id, _yoke.transform).gameObject.SetActive(Brain.HasYoke);
            float soonest = -1f;
            foreach (BossTarget target in _targets)
            {
                float left = Brain.TimeToEcho(echo, target);
                soonest = left > 0f && (soonest < 0f || left < soonest) ? left : soonest;
            }

            _memory.ShowHeavy(echo.Id, at + ahead * 0.75f + Vector3.up * 2f, BossNumbers.RealTime(Mathf.Max(0f, soonest), Brain.Tell));
        }

        void LateUpdate()
        {
            bool open = Brain.IsOpen, bare = Brain.IsBare;
            BodyZoneKind? kind = !Brain.Fighting ? (BodyZoneKind?)null : open || bare ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _breast.Kind = _back.Kind = kind;
            _breast.Wide = _back.Wide = open;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }

        void Take(string name, float time, float dt, float fade = Fade) => _poser.Pose(_take[name], time, fade, dt);
        void Loop(string name, float dt, float fade = Fade) => _poser.Pose(_take[name], Mathf.Repeat(_clock, _take[name].length), fade, dt);

        void Pose(float dt)
        {
            float t = Brain.PhaseTime;
            FerryPhase phase = Brain.Phase;
            switch (phase)
            {
                case FerryPhase.Waiting: Loop("Steer", dt); break;
                case FerryPhase.Entrance: Take("Entrance", t, dt); _turned = true; break;
                case FerryPhase.Chop: Take("Chop", t - HoldSway * Mathf.Sin(Brain.Holding * Mathf.PI), dt); break;
                case FerryPhase.Butt: Take("Butt", t, dt); break;
                case FerryPhase.ButtAgain: Take("ButtAgain", t, dt); break;
                case FerryPhase.Scoop: Take("Scoop", t, dt); break;
                case FerryPhase.Stamp: Take("Stamp", t, dt); break;
                case FerryPhase.Leap:
                    if (Brain.SinceEnd >= 0f)
                    {
                        Take("LeapLand", Brain.SinceEnd, dt, 0.05f);
                    }
                    else if (Brain.Flying)
                    {
                        Loop("LeapAir", dt, 0.08f);
                    }
                    else
                    {
                        Take("LeapUp", t, dt);
                    }

                    break;
                case FerryPhase.Lance:
                    if (Brain.SinceEnd >= 0f)
                    {
                        Take("LanceEnd", Brain.SinceEnd, dt, 0.08f);
                    }
                    else if (Brain.Running)
                    {
                        _stride = Mathf.Repeat(_stride + dt * _config.LanceSpeed / RunPace, _take["LanceRun"].length);
                        _poser.Pose(_take["LanceRun"], _stride, 0.08f, dt);
                    }
                    else
                    {
                        Take("LanceWind", t, dt);
                    }

                    break;
                case FerryPhase.Shove: Take("Shove", t, dt); break;
                case FerryPhase.Burst: Take("StrikeDeck", t, dt); break;
                case FerryPhase.TakeYoke: Take("TakeYoke", t, dt); break;
                case FerryPhase.Rock:
                    int swing = Brain.Swing;
                    string take = swing >= _config.RockSwings ? "RockOut" : swing == 0 ? "RockIn" : Brain.SwingsRight ? "RockRight" : "RockLeft";
                    Take(take, Brain.SwingTime, dt, swing == 0 ? Fade : 0.08f);
                    break;
                case FerryPhase.Slide: Loop("Slide", dt, 0.1f); break;
                case FerryPhase.Crashed: Then("Crash", "Dazed", t, dt); break;
                case FerryPhase.Down: Then("Trip", "Down", t, dt); break;
                case FerryPhase.Brink: Loop("Brink", dt, 0.1f); break;
                case FerryPhase.Reel: Then("Reel", "Dazed", t, dt); break;
                case FerryPhase.Brace: Then("Brace", "Braced", t, dt); break;
                case FerryPhase.Rise: Take(_lay ? "Rise" : "GetUp", t, dt); break;
                case FerryPhase.Beaten: Take("LetGo", t, dt); break;
                default: Walk(dt); break;
            }

            _lay = phase == FerryPhase.Down || phase == FerryPhase.Rise && _lay;
            _turned = phase == FerryPhase.Entrance;
        }

        void Then(string first, string loop, float t, float dt)
        {
            float length = _take[first].length;
            if (t < length)
            {
                Take(first, t, dt, 0.06f);
            }
            else
            {
                _poser.Pose(_take[loop], Mathf.Repeat(t - length, _take[loop].length), 0.1f, dt);
            }
        }

        void Walk(float dt)
        {
            // The entrance has turned her half round by itself: from there straight into the next take, without a fade that would spin her.
            float fade = _turned ? 0f : 0.2f;
            Vector2 walks = Brain.Walking;
            if (Brain.IsWinded)
            {
                // Out of breath: down in her knees, the reeds open.
                Loop("Dazed", dt, 0.25f);
                return;
            }

            if (walks.magnitude < 0.2f)
            {
                Loop("Guard", dt, fade);
                return;
            }

            bool side = Mathf.Abs(walks.x) > Mathf.Abs(walks.y) * 1.2f;
            string take = side ? "Side" : "Walk";
            float pace = side ? walks.x / SidePace : walks.y / WalkPace;
            _stride = Mathf.Repeat(_stride + dt * pace, _take[take].length);
            _poser.Pose(_take[take], _stride, fade, dt);
        }
    }
}
