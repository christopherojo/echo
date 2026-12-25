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
    /// The Lantern Heron in the scene: runs the <see cref="HeronBrain"/>, poses the model from its clips, blows out and lights the court's
    /// lanterns, and hits through the players' normal defence. Swords reach its stilts, and its head while the bill sits in the floor.
    /// </summary>
    public sealed class LanternHeron : MonoBehaviour, IHittable
    {
        static readonly int GloomId = Shader.PropertyToID("_Gloom");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] HeronConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 17.5f;
        [SerializeField] FireSpot[] _lanterns = new FireSpot[0];

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Transform _head;
        [SerializeField] Transform _bill;

        [Tooltip("Its right and its left foot, and the tips of its right and its left wing.")]
        [SerializeField] Transform[] _feet = new Transform[0];
        [SerializeField] Transform[] _wingTips = new Transform[0];

        [Header("What it stirs up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("The rings of its light and their lips; and those of plain water.")]
        [SerializeField] Material _light;
        [SerializeField] Material _lip;
        [SerializeField] Material _plain;
        [SerializeField] Material _foam;

        [Tooltip("A bill of water, its point at its origin. A template, inactive.")]
        [SerializeField] GameObject _waterBill;
        [SerializeField] BossBar _bar;

        /// <summary>The ground speed its walk was drawn for (m/s).</summary>
        const float WalkClip = 1.5f / (22 / 30f);

        // Its clips (30 frames a second): where the spear lands, where the bill is out again, and where its pull ends.
        const float Drawn = 20 / 30f, Strikes = 30 / 30f, Holds = 34 / 30f, SpearEnds = 48 / 30f, Free = 78 / 30f, StuckEnds = 96 / 30f, RecoilTime = 13 / 30f;
        const float StrikeTime = 0.1f;

        static readonly Color Foam = new Color(0.87f, 0.93f, 1f);
        static readonly Color Water = new Color(0.45f, 0.5f, 0.86f);
        static readonly Color Pale = new Color(0.95f, 0.92f, 0.9f);
        static readonly Color Violet = new Color(0.72f, 0.5f, 1f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);
        static readonly Color Spark = new Color(1f, 0.72f, 0.28f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly List<Material> _skins = new List<Material>();
        readonly List<float> _glooms = new List<float>();
        Renderer[] _modelRenderers = new Renderer[0];
        Material[][] _opaqueMaterials;
        Material[] _ghostMaterials;
        Material _ghostMat;
        Material _revealBeamMat;
        bool _usingGhost;
        float _shownOpacity = 1f;
        bool[] _prevLit = new bool[0];
        readonly List<(LineRenderer Beam, float Age)> _beams = new List<(LineRenderer, float)>();
        BossCrownDrop _crownDrop;
        HeronBrain _brain;
        Health _health;
        ClipPoser _poser;
        HitReel _reel;
        DustCloud _spray;
        StarFlash _glint;
        HeronWater _water;
        WaterRing _gust;
        float _gustTime = -1f;
        float _floor;
        float _stride;
        float _puff;
        float _roll;
        Vector2 _gustAt;
        bool _rang;
        bool _counted;
        Vector3 _rangAt, _rangWay;

        public HeronBrain Brain => _brain;
        public HeronConfig Config => _config;
        public Health Health => _health;
        public HeronWater OnWater => _water;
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

        /// <summary>Players it has caught, itself or the water, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>What happened in this frame, for its court.</summary>
        public event System.Action<HeronEvent> Happened;

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new HeronBrain(_config, new RamCourt(_middle, _radius, new Vector2[0], new float[0], new float[0]),
                System.Array.ConvertAll(_lanterns, lantern => new Vector2(lantern.transform.position.x, lantern.transform.position.z))) { Floor = _floor };
            _health = new Health(_config.MaxHealth);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            _modelRenderers = _animator.GetComponentsInChildren<Renderer>(true);
            _opaqueMaterials = new Material[_modelRenderers.Length][];
            _ghostMaterials = new Material[_modelRenderers.Length];
            Shader memoryShader = Shader.Find("Echo/Memory") ?? Shader.Find("Sprites/Default");
            _ghostMat = new Material(memoryShader) { name = "HeronGhost" };
            if (_ghostMat.HasProperty("_Deep"))
            {
                _ghostMat.SetColor("_Deep", new Color(0.42f, 0.28f, 0.72f, 1f));
                _ghostMat.SetColor("_Bright", new Color(0.86f, 0.78f, 1f, 1f));
                _ghostMat.SetColor("_Rim", new Color(1f, 0.9f, 0.65f, 1f));
                _ghostMat.SetFloat("_RimStrength", 1.7f);
                _ghostMat.SetFloat("_Alpha", 1f);
                _ghostMat.SetFloat(FadeId, 0.14f);
            }

            for (int r = 0; r < _modelRenderers.Length; r++)
            {
                Renderer part = _modelRenderers[r];
                _opaqueMaterials[r] = part.materials;
                foreach (Material skin in _opaqueMaterials[r])
                {
                    if (skin.HasProperty(GloomId))
                    {
                        _skins.Add(skin);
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
            _spray = new DustCloud(transform.parent, _debrisMaterial, Foam, Water, 700);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            var ground = new Rect(_middle - Vector2.one * _radius, Vector2.one * (2f * _radius));
            _water = new HeronWater(transform.parent, ground, _floor + 0.1f, _light, _lip, _plain, _foam, _debrisMaterial, _waterBill);
            _gust = new WaterRing(transform.parent, _plain, _foam, ground, _floor + 0.1f, 0.8f, round: true);
            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _water?.Destroy();
            _gust?.Destroy();
            foreach (Material skin in _skins)
            {
                Destroy(skin);
            }

            if (_ghostMat != null)
            {
                Destroy(_ghostMat);
            }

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

        public void Begin()
        {
            int partners = Mathf.Max(0, _joinManager.Players.Count - 1);
            _health = new Health(_config.MaxHealth + _config.PartnerHealth * partners);
            _brain.Together = partners > 0;
            _brain.HealthLeft = 1f;
            DimForOpening();
            _brain.Begin();
            _shownOpacity = TargetOpacityForLit(_brain.Burning);
            ApplyOpacity(_shownOpacity);
            _bar.Show(_health.Fraction);
        }

        /// <summary>Leaves a single source lantern lit at fight start so players immediately see the Heron ghostly in the dark and carry fire to reveal her.</summary>
        void DimForOpening()
        {
            for (int i = 0; i < _lanterns.Length; i++)
            {
                if (_lanterns[i] == null)
                {
                    continue;
                }

                if (i == 0)
                {
                    _lanterns[i].Kindle();
                }
                else
                {
                    _lanterns[i].PutOut();
                }

                bool burns = _lanterns[i].Burns;
                _brain.Lit(i, burns);
                if (i < _prevLit.Length)
                {
                    _prevLit[i] = burns;
                }
            }
        }

        public void ResetFight()
        {
            _brain.Reset();
            _health.Restore();
            _reel.Clear();
            _water.Clear();
            _gustTime = -1f;
            _gust.Hide();
            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            _shownOpacity = 1f;
            ApplyOpacity(1f);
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
            float damage = hit.Damage * _brain.Share(fromAbove);
            if (damage <= 0f)
            {
                _rang = true;
                _rangAt = at;
                _rangWay = hit.Direction;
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
            FloatingText.Spawn(at + Vector3.up * 1.2f, Mathf.RoundToInt(damage).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at - hit.Direction * 0.4f, -hit.Direction + Vector3.up, Pale, open ? Violet : Gold, hit.IsHeavy ? 13 : 6, 5f, 0.16f);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Fold();
                _water.Clear();
                _bar.Hide();
                LightAll();
                CameraShake.Add(0.8f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 3.6f, Vector3.up, Violet, Color.white, 50, 9f, 0.28f);
                _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _floor, transform.position.z), _joinManager.Players, "Lantern Heron", shardNumber: 7, delay: 0.75f, debrisMaterial: _debrisMaterial);
            }

            return false;
        }

        /// <summary>The foot that was struck: the one nearer to where the blow came from.</summary>
        Vector3 Foot(Vector3 blow) => Vector3.Dot(_feet[0].position - _feet[1].position, blow) < 0f ? _feet[0].position : _feet[1].position;

        /// <summary>One word for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
        void ShowRing()
        {
            if (_rang && !_counted)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _rangAt);
                FloatingText.Spawn(_rangAt + Vector3.up * 0.7f, "clink", new Color(0.8f, 0.8f, 0.8f));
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
                if (i < _prevLit.Length && !_prevLit[i] && burns && _brain.Phase != HeronPhase.Asleep && _brain.Phase != HeronPhase.Folded)
                {
                    SpawnLampBeam(_lanterns[i].transform.position + Vector3.up * 2.1f);
                }

                if (i < _prevLit.Length)
                {
                    _prevLit[i] = burns;
                }
            }

            UpdateBeams(Time.deltaTime);

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float dt = _reel.Tick(Time.deltaTime);
            foreach (HeronHit hit in _brain.Tick(dt, _targets))
            {
                Strike(players[hit.Id], hit);
            }

            foreach (HeronEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            Present(dt);
            _water.Show(_brain, dt);
            ShowGust(dt);
            Stir(dt);
            KeepClear(players);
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

                    player.ReceiveHit(new IncomingHit(_config.SpearDamage * share, push, _config.SpearKnockback, parryable: true, parried: Parried, throws: true));
                    break;
                case HeronBlow.Wing:
                    player.ReceiveHit(new IncomingHit(_config.WingDamage * share, push, _config.WingKnockback, throws: true));
                    break;
                case HeronBlow.Buffet:
                    player.ReceiveHit(new IncomingHit(_config.BuffetDamage * share, push, _config.BuffetKnockback, throws: true));
                    break;
                case HeronBlow.Repeat:
                    player.ReceiveHit(new IncomingHit(_config.RepeatDamage * share, push, _config.RepeatKnockback, throws: true));
                    break;
            }
        }

        void Parried()
        {
            HitsDealt--;
            _brain.Answer(parried: true);
        }

        /// <summary>Nobody stands inside one of its feet while it is on the ground.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.IsFlying)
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

        void Show(in HeronEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case HeronEventKind.Struck:
                    CameraShake.Add(0.4f);
                    _spray.Ring(at, 1.8f, 20, 0.45f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.2f, Vector3.up, Foam, Violet, 22, 7.5f, 0.16f);
                    break;
                case HeronEventKind.Answered:
                    FloatingText.Spawn(at + Vector3.up * 3.6f, $"{one.Index} / {_brain.AnswersNeeded}", Gold);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.2f, Vector3.up, Gold, Color.white, 14, 6f, 0.15f);
                    break;
                case HeronEventKind.Stuck when one.Index > 0:
                    CameraShake.Add(0.8f);
                    _spray.Ring(at, 3f, 34, 0.55f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Pale, Violet, 34, 8f, 0.24f);
                    break;
                case HeronEventKind.Buffeted:
                    CameraShake.Add(0.55f);
                    _gustTime = 0f;
                    _gustAt = one.At;
                    _spray.Ring(at, 4.2f, 44, 0.6f);
                    break;
                case HeronEventKind.LeftGround:
                    CameraShake.Add(0.35f);
                    _spray.Ring(at, 3.4f, 34, 0.55f);
                    break;
                case HeronEventKind.WingDown:
                    CameraShake.Add(0.2f);
                    break;
                case HeronEventKind.PutOut:
                    _lanterns[one.Index].PutOut();
                    break;
                case HeronEventKind.Rekindled:
                    ShardBurst.Spawn(_debrisMaterial, _head.position + Vector3.up, Vector3.down, Spark, Color.white, 20, 5f, 0.14f);
                    _lanterns[one.Index].Kindle();
                    break;
                case HeronEventKind.Touched:
                    CameraShake.Add(0.4f);
                    _spray.Ring(at, 2.8f, 30, 0.55f);
                    break;
                case HeronEventKind.Repeated:
                    CameraShake.Add(0.25f);
                    _water.Strike(one.At);
                    break;
            }
        }

        /// <summary>The ring its wings beat out of the water.</summary>
        void ShowGust(float dt)
        {
            if (_gustTime < 0f)
            {
                return;
            }

            _gustTime += dt;
            float u = _gustTime / 0.3f;
            if (u >= 1f)
            {
                _gustTime = -1f;
                _gust.Hide();
                return;
            }

            _gust.Show(_gustAt, Mathf.Lerp(1f, _config.BuffetReach, 1f - (1f - u) * (1f - u)), 1f - u * u);
        }

        void Stir(float dt)
        {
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
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, Quaternion.Euler(0f, _brain.Heading, -_roll));
            for (int i = 0; i < _skins.Count; i++)
            {
                _skins[i].SetFloat(GloomId, Mathf.Lerp(_glooms[i], _glooms[i] > 0f ? 1f : 0f, Night));
            }

            // Visibility-per-lamp: near-invisible ghostly silhouette in the dark (0.14 -> 0.42 -> 0.70 -> 1.0).
            float targetOpacity = _brain.Phase == HeronPhase.Asleep || _brain.Phase == HeronPhase.Folded
                ? 1f
                : TargetOpacityForLit(_brain.Burning);
            _shownOpacity = Mathf.MoveTowards(_shownOpacity, targetOpacity, dt * 2.4f);
            ApplyOpacity(_shownOpacity);

            PoseBody(dt);
            Cue();
        }

        public static float TargetOpacityForLit(int litCount)
        {
            if (litCount <= 0) return 0.14f;
            if (litCount == 1) return 0.42f;
            if (litCount == 2) return 0.70f;
            return 1.0f;
        }

        void ApplyOpacity(float opacity)
        {
            bool ghost = opacity < 0.96f;
            if (_ghostMat != null && _ghostMat.HasProperty(FadeId))
            {
                _ghostMat.SetFloat(FadeId, Mathf.Clamp(opacity, 0.14f, 1f));
            }

            if (ghost == _usingGhost)
            {
                return;
            }

            _usingGhost = ghost;
            for (int r = 0; r < _modelRenderers.Length; r++)
            {
                Renderer part = _modelRenderers[r];
                if (part == null)
                {
                    continue;
                }

                if (ghost)
                {
                    var slots = new Material[_opaqueMaterials[r].Length];
                    for (int s = 0; s < slots.Length; s++)
                    {
                        slots[s] = _ghostMat;
                    }

                    part.sharedMaterials = slots;
                }
                else
                {
                    part.sharedMaterials = _opaqueMaterials[r];
                }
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
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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

        void PoseBody(float dt)
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case HeronPhase.Asleep:
                    Pose("Sleep", t % 2f, 0.2f, dt);
                    break;
                case HeronPhase.Rise:
                    Pose("Wake", t, 0.1f, dt);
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

            float t = _brain.StrikeTime, left = _brain.Marks[0].Left, whole = t + left;
            if (_brain.Recoils && t < RecoilTime * 0.6f)
            {
                Pose("Recoil", t, 0.04f, dt);
                return;
            }

            if (left <= StrikeTime)
            {
                Pose("Spear", Strikes - left / StrikeTime * (3 / 30f), 0.03f, dt);
                return;
            }

            float hop = Mathf.Min(_brain.Strike == 0 ? 0.6f : 0.4f, (whole - StrikeTime) * 0.8f), start = _brain.Strike == 0 ? 0f : 4 / 30f;
            Pose("Spear", t < hop ? Mathf.Lerp(start, Drawn, t / hop) : Mathf.Lerp(Drawn, Strikes - 3 / 30f, (t - hop) / Mathf.Max(0.01f, whole - StrikeTime - hop)), 0.07f, dt);
        }

        /// <summary>A glint on its bill just before that can be parried.</summary>
        void Cue()
        {
            float soonest = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToBlow(target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            ParryCue.Show(_glint, _bill.position, soonest, _config.ParryCueTime);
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
            bool there = _brain.IsThere && !_brain.IsFlying, open = there && _brain.IsOpen;
            _headPart.Kind = _basket.Kind = open ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _headPart.Wide = _basket.Wide = open;
            _stilts[0].Kind = _stilts[1].Kind = there && !open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
