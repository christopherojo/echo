using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.World
{
    /// <summary>
    /// Pure visual storytelling landmark (zero text, zero camera lock, never blocks movement):
    /// plays a 10-second choreographed wordless silhouette echo scene when any living player approaches,
    /// then leaves behind a permanent illuminated change in the world (D63 + D64).
    /// </summary>
    public sealed class EchoVignette : MonoBehaviour
    {
        public enum VignetteKind
        {
            /// <summary>Crowned monarch kneels releasing a golden ring while a guard protests; crown splinters into lanterns.</summary>
            ShatteredCrown,

            /// <summary>Two guards stand back-to-back, one departs bearing a flickering lantern; twin crest light rises.</summary>
            SplitCrest,

            /// <summary>Lone grieving figure sets a glowing lantern beside an empty chair; hearth stays warmly lit.</summary>
            EmptyTable,

            /// <summary>Lone guard lifts a broken crown shard skyward in a violet-gold arc; halo motes stay orbiting.</summary>
            CrownShard,
        }

        static readonly int DeepId = Shader.PropertyToID("_Deep");
        static readonly int BrightId = Shader.PropertyToID("_Bright");
        static readonly int RimId = Shader.PropertyToID("_Rim");
        static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Color WarmLanternDeep = new Color(0.76f, 0.36f, 0.08f, 1f);
        static readonly Color WarmLanternBright = new Color(1f, 0.80f, 0.36f, 1f);
        static readonly Color WarmLanternRim = new Color(1f, 0.95f, 0.72f, 1f);
        static readonly Color BlossomDeep = new Color(0.86f, 0.56f, 0.72f, 1f);
        static readonly Color BlossomBright = new Color(1f, 0.88f, 0.90f, 1f);
        static readonly Color CyanDeep = new Color(0.18f, 0.42f, 0.62f, 1f);
        static readonly Color CyanBright = new Color(0.56f, 0.88f, 1f, 1f);
        static readonly Color CyanRim = new Color(0.84f, 0.97f, 1f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] VignetteKind _kind = VignetteKind.ShatteredCrown;
        [SerializeField, Min(0.5f)] float _triggerRadius = 6.5f;
        [SerializeField, Min(0.1f)] float _fadeSpeed = 2.4f;
        [SerializeField] Color _primaryColor = new Color(0.76f, 0.56f, 1f, 1f);
        [SerializeField] Color _secondaryColor = new Color(1f, 0.86f, 0.54f, 1f);
        [SerializeField, Min(0.5f)] float _lightReach = 8f;
        [SerializeField] SmallLight _light;
        [SerializeField] Material _memoryMaterial;

        readonly List<Material> _runtimeMaterials = new List<Material>();
        readonly List<Renderer> _silhouetteRenderers = new List<Renderer>();
        readonly List<Renderer> _crownRenderers = new List<Renderer>();
        readonly List<Transform> _shards = new List<Transform>();
        readonly List<Transform> _lanterns = new List<Transform>();
        readonly List<Renderer> _lanternCoreRenderers = new List<Renderer>();
        readonly List<Transform> _blossoms = new List<Transform>();
        readonly List<Transform> _haloMotes = new List<Transform>();

        EchoVignetteState _state;
        Transform _visualRoot;
        Transform _actorsRoot;
        Transform _persistentRoot;

        EchoFigure _primaryFigure;
        EchoFigure _secondaryFigure;

        // Kind-specific props
        Transform _goldenRing;
        Transform _crownGroup;
        Transform _heldLantern;
        Transform _tableLantern;
        Transform _tableLanternCore;
        Transform _heldShard;
        Transform _skyBeam;
        Transform _skyBeamCore;
        Transform _twinBanner;
        Transform _bannerGold;
        Transform _bannerViolet;
        Transform _haloRing;
        Transform _groundSeal;
        Transform _emptyChair;

        Material _primaryMat;
        Material _secondaryFigureMat;
        Material _accentMat;
        Material _lanternMat;
        Material _persistentGoldMat;
        Material _persistentVioletMat;
        Material _beamMat;
        Material _blossomMat;

        float _intensity = EchoVignetteState.DefaultAmbientIntensity;
        bool _isNear;
        bool _secondaryChimePlayed;
        float _phase;
        float _animTime;

        public VignetteKind Kind => _kind;
        public float TriggerRadius => _triggerRadius;
        public float LightReach => _lightReach;
        public float Intensity => _intensity;
        public bool IsActive => _isNear || (State.Phase == EchoVignettePhase.Playing);
        public bool IsActivated => State.HasActivated;
        public bool IsSettled => State.HasSettled;
        public EchoVignettePhase Phase => State.Phase;
        public float Progress => State.Progress;
        public float PersistentChangeAlpha => State.PersistentChangeAlpha;
        public float Duration => State.Duration;

        EchoVignetteState State => _state ??= new EchoVignetteState(_kind);

        void Awake()
        {
            _state = new EchoVignetteState(_kind);
            _phase = (transform.position.x * 0.29f + transform.position.z * 0.17f) % (Mathf.PI * 2f);
            EnsureLight();
            BuildVisuals();
            ApplyVisualState(0f);
        }

        void OnDestroy()
        {
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                if (_runtimeMaterials[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_runtimeMaterials[i]);
                    }
                    else
                    {
                        DestroyImmediate(_runtimeMaterials[i]);
                    }
                }
            }

            _runtimeMaterials.Clear();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _animTime += dt;
            _isNear = HasNearbyPlayer();

            bool activated = State.Tick(_isNear, dt);
            if (activated)
            {
                PlayActivationChime();
            }

            if (_kind == VignetteKind.ShatteredCrown
                && !_secondaryChimePlayed
                && State.Phase == EchoVignettePhase.Playing
                && State.Progress >= 0.45f)
            {
                _secondaryChimePlayed = true;
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.28f, pitchJitter: 0.03f, cooldown: 0.2f, worldPos: transform.position);
            }

            _intensity = Mathf.MoveTowards(_intensity, State.DisplayIntensity, _fadeSpeed * dt);
            ApplyVisualState(_animTime);
        }

        void PlayActivationChime()
        {
            if (_kind == VignetteKind.CrownShard)
            {
                SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.40f, pitchJitter: 0.02f, cooldown: 0.25f, worldPos: transform.position);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.36f, pitchJitter: 0.02f, cooldown: 0.25f, worldPos: transform.position);
            }
        }

        bool HasNearbyPlayer()
        {
            if (_joinManager == null || _joinManager.Players == null)
            {
                return false;
            }

            Vector3 origin = transform.position;
            return PartyFight.Anyone(_joinManager.Players, pos =>
                EchoVignetteState.IsWithinRadius(origin.x, origin.z, pos.x, pos.z, _triggerRadius));
        }

        /// <summary>Ensures a child <see cref="SmallLight"/> exists and applies <see cref="LightReach"/>.</summary>
        public SmallLight EnsureLight()
        {
            if (_light == null)
            {
                _light = GetComponentInChildren<SmallLight>();
            }

            if (_light == null)
            {
                var lightGo = new GameObject("Vignette Light");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = Vector3.up * 1.4f;
                _light = lightGo.AddComponent<SmallLight>();
            }

            _light.SetReach(_lightReach);
            return _light;
        }

        void BuildVisuals()
        {
            _visualRoot = new GameObject("Vignette Visuals").transform;
            _visualRoot.SetParent(transform, false);

            _actorsRoot = new GameObject("Echo Silhouettes").transform;
            _actorsRoot.SetParent(_visualRoot, false);

            _persistentRoot = new GameObject("Persistent World Change").transform;
            _persistentRoot.SetParent(_visualRoot, false);

            _primaryMat = CreateMemoryMaterial(
                new Color(_primaryColor.r * 0.34f, _primaryColor.g * 0.22f, _primaryColor.b * 0.62f, 1f),
                _primaryColor,
                new Color(0.96f, 0.90f, 1f, 1f),
                0.68f);

            _secondaryFigureMat = CreateMemoryMaterial(
                Color.Lerp(new Color(_primaryColor.r * 0.30f, _primaryColor.g * 0.24f, _primaryColor.b * 0.56f, 1f), CyanDeep, 0.42f),
                Color.Lerp(_primaryColor, CyanBright, 0.38f),
                CyanRim,
                0.64f);

            _accentMat = CreateMemoryMaterial(
                new Color(_secondaryColor.r * 0.50f, _secondaryColor.g * 0.34f, _secondaryColor.b * 0.20f, 1f),
                _secondaryColor,
                new Color(1f, 0.96f, 0.84f, 1f),
                0.78f);

            _lanternMat = CreateMemoryMaterial(WarmLanternDeep, WarmLanternBright, WarmLanternRim, 0.86f);
            _persistentGoldMat = CreateMemoryMaterial(WarmLanternDeep, _secondaryColor, WarmLanternRim, 0.78f);
            _persistentVioletMat = CreateMemoryMaterial(
                new Color(_primaryColor.r * 0.38f, _primaryColor.g * 0.22f, _primaryColor.b * 0.66f, 1f),
                _primaryColor,
                new Color(0.96f, 0.92f, 1f, 1f),
                0.66f);
            _beamMat = CreateMemoryMaterial(
                Color.Lerp(_primaryColor * 0.5f, _secondaryColor * 0.5f, 0.35f),
                Color.Lerp(_primaryColor, _secondaryColor, 0.45f),
                Color.white,
                0.56f);
            _blossomMat = CreateMemoryMaterial(BlossomDeep, BlossomBright, Color.white, 0.82f);

            switch (_kind)
            {
                case VignetteKind.ShatteredCrown:
                    BuildShatteredCrown();
                    break;
                case VignetteKind.SplitCrest:
                    BuildSplitCrest();
                    break;
                case VignetteKind.EmptyTable:
                    BuildEmptyTable();
                    break;
                case VignetteKind.CrownShard:
                    BuildCrownShard();
                    break;
            }
        }

        // -------------------------------------------------------------------------------------------------------------
        // Scene 1: ShatteredCrown — Kneeling monarch releases golden ring, guard protests, crown splinters,
        //          and 6 golden plaza lanterns ignite around the ring and stay lit permanently.
        // -------------------------------------------------------------------------------------------------------------

        void BuildShatteredCrown()
        {
            // Left monarch facing right-and-slightly-camera so profile silhouette reads sharply from elevated camera.
            _primaryFigure = BuildFigure(
                "Monarch Silhouette", _actorsRoot, new Vector3(-1.05f, 0f, 0.08f), 104f, 1.12f,
                _primaryMat, _accentMat, withCrown: true, withGreatsword: false, withLantern: false, withShard: false);

            // Right guard reaching across toward monarch.
            _secondaryFigure = BuildFigure(
                "Protesting Guard Silhouette", _actorsRoot, new Vector3(1.18f, 0f, -0.05f), -104f, 0.98f,
                _secondaryFigureMat, _accentMat, withCrown: false, withGreatsword: true, withLantern: false, withShard: false);

            // Floating golden ring of light offered by the kneeling monarch.
            _goldenRing = new GameObject("Golden Ring of Light").transform;
            _goldenRing.SetParent(_actorsRoot, false);
            _goldenRing.localPosition = new Vector3(-0.35f, 1.25f, 0.02f);
            BuildRingSegments(_goldenRing, "Ring Arc", 12, 0.48f, 0.075f, 0.075f, _accentMat, _silhouetteRenderers);

            // Splintering crown shards that lift and spiral upward as the monarch kneels.
            _crownGroup = new GameObject("Shattering Crown Shards").transform;
            _crownGroup.SetParent(_visualRoot, false);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 2f / 5f;
                Transform shard = Piece(
                    PrimitiveType.Cube, $"Crown Shard {i + 1}", _crownGroup,
                    new Vector3(Mathf.Cos(angle) * 0.22f, 2.2f, Mathf.Sin(angle) * 0.22f),
                    new Vector3(0.11f, 0.36f, 0.20f),
                    Quaternion.Euler(12f, -angle * Mathf.Rad2Deg, 0f),
                    _accentMat);
                _shards.Add(shard);
                _crownRenderers.Add(shard.GetComponent<Renderer>());
            }

            // Persistent world change: ring of 6 warm golden plaza lanterns + soft ground seal ring.
            _groundSeal = new GameObject("Plaza Seal Glow").transform;
            _groundSeal.SetParent(_persistentRoot, false);
            _groundSeal.localPosition = new Vector3(0f, 0.06f, 0f);
            BuildRingSegments(_groundSeal, "Seal Arc", 16, 2.65f, 0.14f, 0.04f, _persistentGoldMat, null);

            const int lanternCount = 6;
            for (int i = 0; i < lanternCount; i++)
            {
                float angle = (i * Mathf.PI * 2f / lanternCount) + Mathf.PI / 6f;
                Vector3 at = new Vector3(Mathf.Cos(angle) * 2.65f, 0f, Mathf.Sin(angle) * 2.65f);
                Transform lanternRoot = BuildWorldLantern($"Plaza Lantern {i + 1}", _persistentRoot, at, 1.05f, _lanternMat, _persistentGoldMat, out Renderer coreRenderer);
                _lanterns.Add(lanternRoot);
                _lanternCoreRenderers.Add(coreRenderer);
            }
        }

        // -------------------------------------------------------------------------------------------------------------
        // Scene 2: SplitCrest — Two royal guards back-to-back with greatswords planted; one turns away holding a
        //          faint flickering lantern (D63 assassin clue) while the other lowers their blade. Twin banner glows.
        // -------------------------------------------------------------------------------------------------------------

        void BuildSplitCrest()
        {
            // Loyal guard stays left, lowering blade as partner departs.
            _primaryFigure = BuildFigure(
                "Loyal Guard Silhouette", _actorsRoot, new Vector3(-0.52f, 0f, 0.04f), -135f, 1.0f,
                _primaryMat, _accentMat, withCrown: false, withGreatsword: true, withLantern: false, withShard: false);

            // Departing Keeper guard turns away carrying a faint flickering amber lantern (subtle D63 clue).
            _secondaryFigure = BuildFigure(
                "Keeper Guard Silhouette", _actorsRoot, new Vector3(0.52f, 0f, -0.04f), 135f, 1.02f,
                _secondaryFigureMat, _accentMat, withCrown: false, withGreatsword: true, withLantern: true, withShard: false);
            _heldLantern = _secondaryFigure.Lantern;

            // Persistent world change: twin gold-and-violet banner light rising between their parting paths.
            _twinBanner = new GameObject("Twin Crest Banner").transform;
            _twinBanner.SetParent(_persistentRoot, false);
            _twinBanner.localPosition = new Vector3(0f, 0f, 0.35f);

            _bannerGold = new GameObject("Gold Crest Arc").transform;
            _bannerGold.SetParent(_twinBanner, false);
            Piece(PrimitiveType.Cube, "Gold Shaft", _bannerGold, new Vector3(-0.34f, 1.65f, 0f), new Vector3(0.16f, 2.8f, 0.16f), Quaternion.Euler(0f, 0f, 8f), _persistentGoldMat);
            Piece(PrimitiveType.Cube, "Gold Banner", _bannerGold, new Vector3(-0.62f, 2.35f, 0f), new Vector3(0.46f, 1.15f, 0.06f), Quaternion.Euler(0f, 14f, 12f), _persistentGoldMat);
            Piece(PrimitiveType.Cube, "Gold Diamond", _bannerGold, new Vector3(-0.78f, 3.12f, 0f), new Vector3(0.24f, 0.24f, 0.24f), Quaternion.Euler(45f, 45f, 0f), _persistentGoldMat);

            _bannerViolet = new GameObject("Violet Crest Arc").transform;
            _bannerViolet.SetParent(_twinBanner, false);
            Piece(PrimitiveType.Cube, "Violet Shaft", _bannerViolet, new Vector3(0.34f, 1.65f, 0f), new Vector3(0.16f, 2.8f, 0.16f), Quaternion.Euler(0f, 0f, -8f), _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Violet Banner", _bannerViolet, new Vector3(0.62f, 2.35f, 0f), new Vector3(0.46f, 1.15f, 0.06f), Quaternion.Euler(0f, -14f, -12f), _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Violet Diamond", _bannerViolet, new Vector3(0.78f, 3.12f, 0f), new Vector3(0.24f, 0.24f, 0.24f), Quaternion.Euler(45f, 45f, 0f), _persistentVioletMat);

            // Ground threshold glow tying the split crest together.
            _groundSeal = new GameObject("Split Threshold Glow").transform;
            _groundSeal.SetParent(_persistentRoot, false);
            _groundSeal.localPosition = new Vector3(0f, 0.05f, 0.35f);
            BuildRingSegments(_groundSeal, "Crest Ring", 12, 1.6f, 0.10f, 0.04f, _persistentVioletMat, null);
        }

        // -------------------------------------------------------------------------------------------------------------
        // Scene 3: EmptyTable — Lone hooded silhouette places a small glowing lantern beside an empty chair and bows
        //          while pear-blossom motes drift upward; the hearth lantern stays warmly lit forever.
        // -------------------------------------------------------------------------------------------------------------

        void BuildEmptyTable()
        {
            // Table silhouette (open 4-leg profile so it never reads as a solid cube from above).
            var table = new GameObject("Table Echo Silhouette").transform;
            table.SetParent(_persistentRoot, false);
            Piece(PrimitiveType.Cube, "Tabletop", table, new Vector3(0f, 0.78f, 0f), new Vector3(1.55f, 0.09f, 0.88f), Quaternion.identity, _persistentVioletMat);
            float[] lx = { -0.66f, 0.66f };
            float[] lz = { -0.34f, 0.34f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    Piece(PrimitiveType.Cube, $"Table Leg {ix}{iz}", table, new Vector3(lx[ix], 0.39f, lz[iz]), new Vector3(0.08f, 0.78f, 0.08f), Quaternion.identity, _persistentVioletMat);
                }
            }

            // Empty chair tucked slightly pulled back on the left side.
            _emptyChair = new GameObject("Empty Chair Silhouette").transform;
            _emptyChair.SetParent(_persistentRoot, false);
            _emptyChair.localPosition = new Vector3(-1.05f, 0f, 0.06f);
            _emptyChair.localRotation = Quaternion.Euler(0f, 18f, 0f);
            Piece(PrimitiveType.Cube, "Chair Seat", _emptyChair, new Vector3(0f, 0.46f, 0f), new Vector3(0.52f, 0.07f, 0.48f), Quaternion.identity, _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Chair Back", _emptyChair, new Vector3(-0.22f, 0.86f, 0f), new Vector3(0.07f, 0.82f, 0.48f), Quaternion.Euler(0f, 0f, 6f), _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Chair Leg FL", _emptyChair, new Vector3(0.2f, 0.23f, 0.18f), new Vector3(0.06f, 0.46f, 0.06f), Quaternion.identity, _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Chair Leg FR", _emptyChair, new Vector3(0.2f, 0.23f, -0.18f), new Vector3(0.06f, 0.46f, 0.06f), Quaternion.identity, _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Chair Leg BL", _emptyChair, new Vector3(-0.2f, 0.23f, 0.18f), new Vector3(0.06f, 0.46f, 0.06f), Quaternion.identity, _persistentVioletMat);
            Piece(PrimitiveType.Cube, "Chair Leg BR", _emptyChair, new Vector3(-0.2f, 0.23f, -0.18f), new Vector3(0.06f, 0.46f, 0.06f), Quaternion.identity, _persistentVioletMat);

            // Lone grieving hooded figure standing to the right, holding the small lantern.
            _primaryFigure = BuildFigure(
                "Grieving Silhouette", _actorsRoot, new Vector3(1.12f, 0f, 0.04f), -96f, 0.98f,
                _primaryMat, _lanternMat, withCrown: false, withGreatsword: false, withLantern: true, withShard: false);
            _heldLantern = _primaryFigure.Lantern;

            // Persistent hearth lantern resting on the table beside the empty chair.
            _tableLantern = new GameObject("Hearth Lantern").transform;
            _tableLantern.SetParent(_persistentRoot, false);
            _tableLantern.localPosition = new Vector3(-0.34f, 0.84f, 0.02f);
            Piece(PrimitiveType.Cylinder, "Lantern Base", _tableLantern, new Vector3(0f, 0.03f, 0f), new Vector3(0.24f, 0.03f, 0.24f), Quaternion.identity, _persistentGoldMat);
            Transform core = Piece(PrimitiveType.Sphere, "Lantern Flame", _tableLantern, new Vector3(0f, 0.20f, 0f), new Vector3(0.20f, 0.28f, 0.20f), Quaternion.identity, _lanternMat);
            _tableLanternCore = core;
            Piece(PrimitiveType.Cylinder, "Lantern Cap", _tableLantern, new Vector3(0f, 0.37f, 0f), new Vector3(0.26f, 0.03f, 0.26f), Quaternion.identity, _persistentGoldMat);
            _lanternCoreRenderers.Add(core.GetComponent<Renderer>());

            // Drifting pear-blossom motes rising gently above the hearth.
            var blossomRoot = new GameObject("Pear Blossom Motes").transform;
            blossomRoot.SetParent(_persistentRoot, false);
            for (int i = 0; i < 10; i++)
            {
                Transform mote = Piece(
                    PrimitiveType.Cube, $"Blossom Mote {i + 1}", blossomRoot,
                    new Vector3(0f, 0.9f, 0f),
                    new Vector3(0.08f, 0.04f, 0.11f),
                    Quaternion.Euler(18f, i * 36f, 24f),
                    _blossomMat);
                _blossoms.Add(mote);
            }
        }

        // -------------------------------------------------------------------------------------------------------------
        // Scene 4: CrownShard — Lone guard lifts a broken shard skyward as a violet-gold beam arcs up, settling into
        //          a calm persistent floating halo of memory motes.
        // -------------------------------------------------------------------------------------------------------------

        void BuildCrownShard()
        {
            // Angled slightly toward camera/east so the lifted arm and tilted head read clearly in silhouette.
            _primaryFigure = BuildFigure(
                "Shard Bearer Silhouette", _actorsRoot, new Vector3(-0.08f, 0f, -0.14f), 32f, 1.04f,
                _primaryMat, _accentMat, withCrown: false, withGreatsword: false, withLantern: false, withShard: true);
            _heldShard = _primaryFigure.Shard;

            // Transient violet-gold skyward arc beam surging straight from the lifted shard.
            _skyBeam = new GameObject("Skyward Memory Beam").transform;
            _skyBeam.SetParent(_visualRoot, false);
            _skyBeam.localPosition = new Vector3(0.22f, 2.08f, -0.10f);
            _skyBeam.localRotation = Quaternion.Euler(10f, 0f, -8f);
            _skyBeamCore = Piece(PrimitiveType.Cylinder, "Beam Shaft", _skyBeam, new Vector3(0f, 2.6f, 0f), new Vector3(0.28f, 2.6f, 0.28f), Quaternion.identity, _beamMat);
            Piece(PrimitiveType.Cylinder, "Beam Outer Veil", _skyBeam, new Vector3(0f, 2.9f, 0f), new Vector3(0.56f, 2.9f, 0.56f), Quaternion.identity, _beamMat);

            // Persistent world change: floating halo ring + 8 gently orbiting violet-gold memory motes.
            _haloRing = new GameObject("Memory Halo").transform;
            _haloRing.SetParent(_persistentRoot, false);
            _haloRing.localPosition = new Vector3(0f, 2.15f, 0f);
            BuildRingSegments(_haloRing, "Halo Segment", 14, 0.92f, 0.06f, 0.05f, _persistentVioletMat, null);

            for (int i = 0; i < 8; i++)
            {
                Transform mote = Piece(
                    PrimitiveType.Cube, $"Halo Mote {i + 1}", _haloRing,
                    Vector3.zero,
                    new Vector3(0.13f, 0.13f, 0.13f),
                    Quaternion.Euler(45f, 45f, 0f),
                    i % 2 == 0 ? _persistentGoldMat : _persistentVioletMat);
                _haloMotes.Add(mote);
            }
        }

        // -------------------------------------------------------------------------------------------------------------
        // Procedural Articulated Humanoid Silhouette Builder (hooded head, cape, torso, arms, legs, props)
        // -------------------------------------------------------------------------------------------------------------

        EchoFigure BuildFigure(
            string figureName,
            Transform parent,
            Vector3 localPos,
            float yawDegrees,
            float scale,
            Material bodyMat,
            Material accentMat,
            bool withCrown,
            bool withGreatsword,
            bool withLantern,
            bool withShard)
        {
            var root = new GameObject(figureName).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            root.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            root.localScale = Vector3.one * scale;

            var fig = new EchoFigure
            {
                Root = root,
                BasePosition = localPos,
                BaseYaw = yawDegrees,
            };

            fig.Pelvis = Pivot("Pelvis", root, new Vector3(0f, 0.90f, 0f));
            AddSilhouettePiece(PrimitiveType.Cube, "Belt", fig.Pelvis, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.12f, 0.24f), Quaternion.identity, bodyMat);

            // Legs
            fig.LeftLeg = Pivot("Left Leg", fig.Pelvis, new Vector3(-0.12f, -0.02f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Left Thigh", fig.LeftLeg, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Quaternion.identity, bodyMat);
            fig.LeftKnee = Pivot("Left Knee", fig.LeftLeg, new Vector3(0f, -0.44f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Left Shin", fig.LeftKnee, new Vector3(0f, -0.23f, 0f), new Vector3(0.13f, 0.24f, 0.13f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Cube, "Left Boot", fig.LeftKnee, new Vector3(0f, -0.43f, 0.07f), new Vector3(0.13f, 0.09f, 0.24f), Quaternion.identity, bodyMat);

            fig.RightLeg = Pivot("Right Leg", fig.Pelvis, new Vector3(0.12f, -0.02f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Right Thigh", fig.RightLeg, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), Quaternion.identity, bodyMat);
            fig.RightKnee = Pivot("Right Knee", fig.RightLeg, new Vector3(0f, -0.44f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Right Shin", fig.RightKnee, new Vector3(0f, -0.23f, 0f), new Vector3(0.13f, 0.24f, 0.13f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Cube, "Right Boot", fig.RightKnee, new Vector3(0f, -0.43f, 0.07f), new Vector3(0.13f, 0.09f, 0.24f), Quaternion.identity, bodyMat);

            // Torso & shoulders
            fig.Torso = Pivot("Torso", fig.Pelvis, new Vector3(0f, 0.08f, 0f));
            AddSilhouettePiece(PrimitiveType.Cylinder, "Waist", fig.Torso, new Vector3(0f, 0.18f, 0f), new Vector3(0.32f, 0.18f, 0.22f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Cube, "Chest", fig.Torso, new Vector3(0f, 0.39f, 0.01f), new Vector3(0.46f, 0.30f, 0.25f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Sphere, "Left Pauldron", fig.Torso, new Vector3(-0.29f, 0.48f, 0f), new Vector3(0.22f, 0.18f, 0.22f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Sphere, "Right Pauldron", fig.Torso, new Vector3(0.29f, 0.48f, 0f), new Vector3(0.22f, 0.18f, 0.22f), Quaternion.identity, bodyMat);

            // Draped cloak / cape (two segments for sweeping silhouette)
            fig.UpperCloak = Pivot("Upper Cloak", fig.Torso, new Vector3(0f, 0.50f, -0.14f));
            AddSilhouettePiece(PrimitiveType.Cube, "Cape Mantle", fig.UpperCloak, new Vector3(0f, -0.28f, -0.05f), new Vector3(0.56f, 0.58f, 0.07f), Quaternion.Euler(8f, 0f, 0f), bodyMat);
            fig.LowerCloak = Pivot("Lower Cloak", fig.UpperCloak, new Vector3(0f, -0.54f, -0.09f));
            AddSilhouettePiece(PrimitiveType.Cube, "Cape Hem", fig.LowerCloak, new Vector3(0f, -0.34f, -0.07f), new Vector3(0.72f, 0.68f, 0.06f), Quaternion.Euler(10f, 0f, 0f), bodyMat);

            // Hooded head with pointed rear cowl silhouette
            fig.Head = Pivot("Head", fig.Torso, new Vector3(0f, 0.58f, 0.01f));
            AddSilhouettePiece(PrimitiveType.Sphere, "Hood Dome", fig.Head, new Vector3(0f, 0.15f, 0f), new Vector3(0.28f, 0.30f, 0.30f), Quaternion.identity, bodyMat);
            AddSilhouettePiece(PrimitiveType.Cube, "Hood Peak", fig.Head, new Vector3(0f, 0.20f, -0.13f), new Vector3(0.18f, 0.18f, 0.22f), Quaternion.Euler(-28f, 0f, 0f), bodyMat);
            AddSilhouettePiece(PrimitiveType.Cylinder, "Collar", fig.Head, new Vector3(0f, 0.02f, 0f), new Vector3(0.26f, 0.06f, 0.26f), Quaternion.identity, bodyMat);

            if (withCrown)
            {
                fig.Crown = Pivot("Royal Crown", fig.Head, new Vector3(0f, 0.31f, 0.01f));
                AddSilhouettePiece(PrimitiveType.Cylinder, "Crown Band", fig.Crown, Vector3.zero, new Vector3(0.26f, 0.04f, 0.26f), Quaternion.identity, accentMat, _crownRenderers);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    AddSilhouettePiece(
                        PrimitiveType.Cube, $"Crown Point {i + 1}", fig.Crown,
                        new Vector3(Mathf.Cos(a) * 0.11f, 0.09f, Mathf.Sin(a) * 0.11f),
                        new Vector3(0.055f, 0.18f, 0.055f),
                        Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f),
                        accentMat, _crownRenderers);
                }
            }

            // Articulated left arm
            fig.LeftShoulder = Pivot("Left Shoulder", fig.Torso, new Vector3(-0.30f, 0.46f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Left Upper Arm", fig.LeftShoulder, new Vector3(0f, -0.14f, 0f), new Vector3(0.12f, 0.16f, 0.12f), Quaternion.identity, bodyMat);
            fig.LeftElbow = Pivot("Left Elbow", fig.LeftShoulder, new Vector3(0f, -0.28f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Left Forearm", fig.LeftElbow, new Vector3(0f, -0.135f, 0f), new Vector3(0.10f, 0.15f, 0.10f), Quaternion.identity, bodyMat);
            fig.LeftHand = Pivot("Left Hand", fig.LeftElbow, new Vector3(0f, -0.27f, 0f));
            AddSilhouettePiece(PrimitiveType.Sphere, "Left Fist", fig.LeftHand, Vector3.zero, Vector3.one * 0.10f, Quaternion.identity, bodyMat);

            // Articulated right arm
            fig.RightShoulder = Pivot("Right Shoulder", fig.Torso, new Vector3(0.30f, 0.46f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Right Upper Arm", fig.RightShoulder, new Vector3(0f, -0.14f, 0f), new Vector3(0.12f, 0.16f, 0.12f), Quaternion.identity, bodyMat);
            fig.RightElbow = Pivot("Right Elbow", fig.RightShoulder, new Vector3(0f, -0.28f, 0f));
            AddSilhouettePiece(PrimitiveType.Capsule, "Right Forearm", fig.RightElbow, new Vector3(0f, -0.135f, 0f), new Vector3(0.10f, 0.15f, 0.10f), Quaternion.identity, bodyMat);
            fig.RightHand = Pivot("Right Hand", fig.RightElbow, new Vector3(0f, -0.27f, 0f));
            AddSilhouettePiece(PrimitiveType.Sphere, "Right Fist", fig.RightHand, Vector3.zero, Vector3.one * 0.10f, Quaternion.identity, bodyMat);

            if (withGreatsword)
            {
                fig.Sword = Pivot("Greatsword", fig.RightHand, Vector3.zero);
                AddSilhouettePiece(PrimitiveType.Cube, "Pommel", fig.Sword, new Vector3(0f, 0.14f, 0f), new Vector3(0.08f, 0.08f, 0.08f), Quaternion.Euler(45f, 45f, 0f), accentMat);
                AddSilhouettePiece(PrimitiveType.Cylinder, "Grip", fig.Sword, new Vector3(0f, 0.02f, 0f), new Vector3(0.045f, 0.14f, 0.045f), Quaternion.identity, bodyMat);
                AddSilhouettePiece(PrimitiveType.Cube, "Crossguard", fig.Sword, new Vector3(0f, -0.10f, 0f), new Vector3(0.32f, 0.06f, 0.07f), Quaternion.identity, accentMat);
                AddSilhouettePiece(PrimitiveType.Cube, "Blade", fig.Sword, new Vector3(0f, -0.68f, 0f), new Vector3(0.10f, 1.12f, 0.035f), Quaternion.identity, accentMat);
            }

            if (withLantern)
            {
                fig.Lantern = Pivot("Held Lantern", fig.LeftHand, new Vector3(0f, -0.18f, 0.02f));
                AddSilhouettePiece(PrimitiveType.Cylinder, "Lantern Top", fig.Lantern, new Vector3(0f, 0.14f, 0f), new Vector3(0.20f, 0.025f, 0.20f), Quaternion.identity, bodyMat);
                Transform core = AddSilhouettePiece(PrimitiveType.Sphere, "Lantern Core", fig.Lantern, Vector3.zero, new Vector3(0.16f, 0.22f, 0.16f), Quaternion.identity, _lanternMat, _lanternCoreRenderers);
                AddSilhouettePiece(PrimitiveType.Cylinder, "Lantern Base", fig.Lantern, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.025f, 0.18f), Quaternion.identity, bodyMat);
                fig.LanternCore = core;
            }

            if (withShard)
            {
                fig.Shard = Pivot("Crown Shard", fig.RightHand, new Vector3(0f, -0.05f, 0.10f));
                AddSilhouettePiece(PrimitiveType.Cube, "Shard Crystal", fig.Shard, Vector3.zero, new Vector3(0.20f, 0.44f, 0.18f), Quaternion.Euler(22f, 45f, 16f), accentMat);
            }

            return fig;
        }

        Transform BuildWorldLantern(string lanternName, Transform parent, Vector3 localPos, float height, Material coreMat, Material frameMat, out Renderer coreRenderer)
        {
            var root = new GameObject(lanternName).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            Piece(PrimitiveType.Cylinder, "Post", root, new Vector3(0f, height * 0.44f, 0f), new Vector3(0.10f, height * 0.44f, 0.10f), Quaternion.identity, frameMat);
            Piece(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.32f, 0.08f, 0.32f), Quaternion.identity, frameMat);
            Transform core = Piece(PrimitiveType.Sphere, "Core", root, new Vector3(0f, height + 0.06f, 0f), new Vector3(0.24f, 0.30f, 0.24f), Quaternion.identity, coreMat);
            Piece(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, height + 0.26f, 0f), new Vector3(0.30f, 0.04f, 0.30f), Quaternion.identity, frameMat);
            coreRenderer = core.GetComponent<Renderer>();
            return root;
        }

        void BuildRingSegments(Transform parent, string prefix, int count, float radius, float width, float height, Material mat, List<Renderer> trackList)
        {
            float segLen = 2f * Mathf.PI * radius / count * 0.86f;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Quaternion rot = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                Transform seg = Piece(PrimitiveType.Cube, $"{prefix} {i + 1}", parent, pos, new Vector3(width, height, segLen), rot, mat);
                trackList?.Add(seg.GetComponent<Renderer>());
            }
        }

        Transform AddSilhouettePiece(
            PrimitiveType primitive,
            string pieceName,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material material,
            List<Renderer> extraList = null)
        {
            Transform t = Piece(primitive, pieceName, parent, localPos, localScale, localRot, material);
            Renderer r = t.GetComponent<Renderer>();
            if (r != null)
            {
                _silhouetteRenderers.Add(r);
                extraList?.Add(r);
            }

            return t;
        }

        static Transform Pivot(string pivotName, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(pivotName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        static Transform Piece(PrimitiveType primitive, string pieceName, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = pieceName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go.transform;
        }

        Material CreateMemoryMaterial(Color deep, Color bright, Color rim, float alpha)
        {
            Material mat;
            if (_memoryMaterial != null)
            {
                mat = new Material(_memoryMaterial);
            }
            else
            {
                Shader shader = Shader.Find("Echo/Memory") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
            }

            if (mat.HasProperty(DeepId))
            {
                mat.SetColor(DeepId, deep);
                mat.SetColor(BrightId, bright);
                mat.SetColor(RimId, rim);
                mat.SetFloat(RimStrengthId, 1.45f);
                mat.SetFloat(AlphaId, alpha);
                mat.SetFloat(FadeId, 1f);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, new Color(bright.r, bright.g, bright.b, alpha));
            }

            _runtimeMaterials.Add(mat);
            return mat;
        }

        // -------------------------------------------------------------------------------------------------------------
        // Per-Frame Choreography Application
        // -------------------------------------------------------------------------------------------------------------

        void ApplyVisualState(float animTime)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(animTime * 2.15f + _phase);
            float flicker = 0.88f + 0.12f * Mathf.Sin(animTime * 7.3f + _phase * 1.9f);
            float p = State.Progress;
            float silhouetteAlpha = State.SilhouetteAlpha * (0.92f + 0.08f * pulse);
            float persistAlpha = State.PersistentChangeAlpha;

            ApplyMaterialFade(_primaryMat, silhouetteAlpha, Mathf.Lerp(1.1f, 2.1f, silhouetteAlpha));
            ApplyMaterialFade(_secondaryFigureMat, silhouetteAlpha, Mathf.Lerp(1.05f, 2.15f, silhouetteAlpha));
            ApplyMaterialFade(_accentMat, Mathf.Clamp01(silhouetteAlpha * 1.15f), Mathf.Lerp(1.25f, 2.5f, silhouetteAlpha));

            // Keep dissolved silhouettes hidden so zero empty draw calls remain.
            bool showSilhouettes = silhouetteAlpha > 0.015f;
            SetRenderersEnabled(_silhouetteRenderers, showSilhouettes);

            switch (_kind)
            {
                case VignetteKind.ShatteredCrown:
                    AnimateShatteredCrown(p, persistAlpha, silhouetteAlpha, animTime, flicker, pulse);
                    break;
                case VignetteKind.SplitCrest:
                    AnimateSplitCrest(p, persistAlpha, silhouetteAlpha, animTime, flicker, pulse);
                    break;
                case VignetteKind.EmptyTable:
                    AnimateEmptyTable(p, persistAlpha, silhouetteAlpha, animTime, flicker, pulse);
                    break;
                case VignetteKind.CrownShard:
                    AnimateCrownShard(p, persistAlpha, silhouetteAlpha, animTime, flicker, pulse);
                    break;
            }

            if (_light != null)
            {
                float lightScale = State.HasSettled ? Mathf.Lerp(0.95f, 0.86f * flicker, persistAlpha) : Mathf.Lerp(0.24f, 1.38f, _intensity);
                _light.Glow = lightScale * (0.94f + 0.06f * pulse);
            }
        }

        void AnimateShatteredCrown(float p, float persistAlpha, float silhouetteAlpha, float animTime, float flicker, float pulse)
        {
            float kneel = EchoVignetteState.Window(p, 0.14f, 0.44f);
            float release = EchoVignetteState.Window(p, 0.30f, 0.56f);
            float protest = EchoVignetteState.Window(p, 0.24f, 0.52f);
            float shatter = EchoVignetteState.Window(p, 0.44f, 0.78f);
            float cloakWave = Mathf.Sin(animTime * 1.7f + _phase) * 5f;

            // Monarch kneels on right knee offering the golden ring forward and bowing head as crown splinters.
            if (_primaryFigure != null)
            {
                _primaryFigure.Pelvis.localPosition = new Vector3(0f, Mathf.Lerp(0.90f, 0.54f, kneel), 0f);
                _primaryFigure.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 22f, kneel), 0f, 0f);
                _primaryFigure.Head.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 26f, shatter) + Mathf.Lerp(0f, 8f, kneel), 0f, 0f);

                _primaryFigure.LeftLeg.localRotation = Quaternion.Euler(Mathf.Lerp(-4f, -82f, kneel), 0f, 0f);
                _primaryFigure.LeftKnee.localRotation = Quaternion.Euler(Mathf.Lerp(6f, 82f, kneel), 0f, 0f);
                _primaryFigure.RightLeg.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 8f, kneel), 0f, 0f);
                _primaryFigure.RightKnee.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 82f, kneel), 0f, 0f);

                _primaryFigure.LeftShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-46f, -82f, release), 0f, -18f);
                _primaryFigure.LeftElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-55f, -20f, release), 0f, 0f);
                _primaryFigure.RightShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-46f, -82f, release), 0f, 18f);
                _primaryFigure.RightElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-55f, -20f, release), 0f, 0f);

                _primaryFigure.UpperCloak.localRotation = Quaternion.Euler(10f + kneel * 16f + cloakWave, 0f, 0f);
                _primaryFigure.LowerCloak.localRotation = Quaternion.Euler(8f + kneel * 22f + cloakWave * 0.7f, 0f, 0f);

                if (_primaryFigure.Crown != null)
                {
                    bool crownIntact = p < 0.45f && !State.HasSettled;
                    for (int i = 0; i < _crownRenderers.Count; i++)
                    {
                        if (_crownRenderers[i] != null && _crownRenderers[i].transform.IsChildOf(_primaryFigure.Crown))
                        {
                            _crownRenderers[i].enabled = crownIntact && silhouetteAlpha > 0.015f;
                        }
                    }
                }
            }

            // Guard lunges slightly forward, reaching out left hand in protest while sword braces back.
            if (_secondaryFigure != null)
            {
                _secondaryFigure.Root.localPosition = _secondaryFigure.BasePosition + new Vector3(-0.36f * protest, 0f, 0f);
                _secondaryFigure.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(2f, 18f, protest), 0f, 0f);
                _secondaryFigure.Head.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -10f, shatter), 0f, 0f);

                _secondaryFigure.LeftLeg.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -26f, protest), 0f, 0f);
                _secondaryFigure.LeftKnee.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 20f, protest), 0f, 0f);
                _secondaryFigure.RightLeg.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 20f, protest), 0f, 0f);

                _secondaryFigure.LeftShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-12f, -92f, protest), 0f, -8f);
                _secondaryFigure.LeftElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-24f, -6f, protest), 0f, 0f);
                _secondaryFigure.RightShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 14f, protest), 0f, 20f);
                _secondaryFigure.RightElbow.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                if (_secondaryFigure.Sword != null)
                {
                    _secondaryFigure.Sword.localRotation = Quaternion.Euler(28f, 0f, 0f);
                }

                _secondaryFigure.UpperCloak.localRotation = Quaternion.Euler(14f + protest * 18f - cloakWave, 0f, 0f);
            }

            // Floating golden ring lifts and widens as it is released.
            if (_goldenRing != null)
            {
                float ringRise = Mathf.Lerp(1.22f, 2.08f, release) + Mathf.Sin(animTime * 2.2f) * 0.06f;
                float ringScale = Mathf.Lerp(0.75f, 1.55f, shatter);
                _goldenRing.localPosition = new Vector3(Mathf.Lerp(-0.32f, 0f, release), ringRise, 0f);
                _goldenRing.localRotation = Quaternion.Euler(Mathf.Lerp(78f, 20f, release), animTime * 34f, 0f);
                _goldenRing.localScale = Vector3.one * ringScale;
            }

            // Crown shards burst upward into an orbiting suspended halo.
            bool showShards = p >= 0.44f || State.HasSettled;
            float shardFade = State.HasSettled ? Mathf.Max(0.45f, persistAlpha) : EchoVignetteState.Window(p, 0.44f, 0.56f);
            ApplyMaterialFade(_persistentGoldMat, Mathf.Max(persistAlpha, EchoVignetteState.Window(p, 0.58f, 0.96f)) * (0.9f + 0.1f * pulse), 1.9f);
            ApplyMaterialFade(_lanternMat, Mathf.Max(persistAlpha, EchoVignetteState.Window(p, 0.65f, 1.0f)) * flicker, 2.35f);

            for (int i = 0; i < _shards.Count; i++)
            {
                Transform shard = _shards[i];
                Renderer sr = shard.GetComponent<Renderer>();
                if (sr != null)
                {
                    sr.enabled = showShards && shardFade > 0.02f;
                    sr.sharedMaterial = State.HasSettled ? _persistentGoldMat : _accentMat;
                }

                float angle = i * Mathf.PI * 2f / _shards.Count + animTime * 0.45f;
                float radius = Mathf.Lerp(0.14f, State.HasSettled ? 1.55f : 1.38f, shatter);
                float y = Mathf.Lerp(1.52f, 2.45f + Mathf.Sin(animTime * 1.8f + i * 1.2f) * 0.16f, shatter);
                shard.localPosition = new Vector3(Mathf.Cos(angle) * radius - Mathf.Lerp(0.82f, 0f, shatter), y, Mathf.Sin(angle) * radius);
                shard.localRotation = Quaternion.Euler(20f + animTime * 28f, -angle * Mathf.Rad2Deg, 24f * (i % 2 == 0 ? 1f : -1f));
            }

            // 6 plaza lanterns sequentially ignite during 0.62..0.98 and remain permanently lit at Settled.
            for (int i = 0; i < _lanterns.Count; i++)
            {
                float start = 0.60f + i * 0.055f;
                float lit = State.HasSettled ? Mathf.Max(persistAlpha, 0.85f) : EchoVignetteState.Window(p, start, start + 0.16f);
                if (_lanternCoreRenderers[i] != null)
                {
                    _lanternCoreRenderers[i].enabled = lit > 0.02f;
                }

                float s = Mathf.Lerp(0.86f, 1.04f, lit) * (0.95f + 0.05f * flicker);
                _lanterns[i].localScale = Vector3.one * s;
            }
        }

        void AnimateSplitCrest(float p, float persistAlpha, float silhouetteAlpha, float animTime, float flicker, float pulse)
        {
            float turnAway = EchoVignetteState.Window(p, 0.22f, 0.42f);
            float walkAway = EchoVignetteState.Window(p, 0.34f, 0.78f);
            float lowerBlade = EchoVignetteState.Window(p, 0.50f, 0.84f);
            float bannerRise = State.HasSettled ? Mathf.Max(persistAlpha, 0.88f) : EchoVignetteState.Window(p, 0.66f, 0.98f);
            float stride = Mathf.Sin(animTime * 5.2f) * (walkAway > 0.01f && walkAway < 0.99f ? 18f : 0f);
            float cloakWave = Mathf.Sin(animTime * 1.9f + _phase) * 5f;

            // Loyal guard stays left, slowly glances toward departing friend and lowers greatsword.
            if (_primaryFigure != null)
            {
                _primaryFigure.Head.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 22f, lowerBlade), Mathf.Lerp(0f, -52f, EchoVignetteState.Window(p, 0.38f, 0.65f)), 0f);
                _primaryFigure.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 16f, lowerBlade), 0f, 0f);
                _primaryFigure.RightShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-36f, -6f, lowerBlade), 0f, Mathf.Lerp(14f, 24f, lowerBlade));
                _primaryFigure.RightElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-54f, -12f, lowerBlade), 0f, 0f);
                _primaryFigure.LeftShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-8f, 8f, lowerBlade), 0f, -12f);
                _primaryFigure.UpperCloak.localRotation = Quaternion.Euler(8f + cloakWave, 0f, 0f);
                if (_primaryFigure.Sword != null)
                {
                    _primaryFigure.Sword.localRotation = Quaternion.Euler(Mathf.Lerp(90f, 118f, lowerBlade), 0f, 0f);
                }
            }

            // Departing Keeper guard turns away carrying a faint flickering amber lantern (subtle D63 clue).
            if (_secondaryFigure != null)
            {
                float yaw = Mathf.Lerp(135f, 68f, turnAway);
                _secondaryFigure.Root.localRotation = Quaternion.Euler(0f, yaw, 0f);
                _secondaryFigure.Root.localPosition = _secondaryFigure.BasePosition + new Vector3(1.85f * walkAway, 0f, 0.72f * walkAway);

                _secondaryFigure.LeftLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
                _secondaryFigure.RightLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
                _secondaryFigure.LeftKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, -stride * 0.6f), 0f, 0f);
                _secondaryFigure.RightKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, stride * 0.6f), 0f, 0f);

                // Left hand lifts the flickering lantern forward as clue; sword drags slightly lower behind.
                float raiseLantern = EchoVignetteState.Window(p, 0.24f, 0.48f);
                _secondaryFigure.LeftShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-10f, -68f, raiseLantern), 0f, -14f);
                _secondaryFigure.LeftElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, -28f, raiseLantern), 0f, 0f);
                _secondaryFigure.RightShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-36f, 16f, turnAway), 0f, 16f);
                _secondaryFigure.RightElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-54f, -18f, turnAway), 0f, 0f);
                if (_secondaryFigure.Sword != null)
                {
                    _secondaryFigure.Sword.localRotation = Quaternion.Euler(Mathf.Lerp(90f, 34f, turnAway), 0f, 0f);
                }

                _secondaryFigure.UpperCloak.localRotation = Quaternion.Euler(10f + walkAway * 16f - cloakWave, 0f, 0f);

                if (_heldLantern != null)
                {
                    _heldLantern.localScale = Vector3.one * (0.94f + 0.10f * flicker);
                }
            }

            float clueLanternFade = silhouetteAlpha * (0.85f + 0.15f * flicker);
            ApplyMaterialFade(_lanternMat, clueLanternFade, 2.3f * flicker);
            for (int i = 0; i < _lanternCoreRenderers.Count; i++)
            {
                if (_lanternCoreRenderers[i] != null)
                {
                    _lanternCoreRenderers[i].enabled = clueLanternFade > 0.02f;
                }
            }

            // Twin gold-and-violet banner light rises smoothly and stays softly glowing permanently.
            ApplyMaterialFade(_persistentGoldMat, bannerRise * (0.88f + 0.12f * pulse), 1.9f);
            ApplyMaterialFade(_persistentVioletMat, bannerRise * (0.88f + 0.12f * pulse), 1.9f);

            if (_twinBanner != null)
            {
                float yScale = Mathf.Lerp(0.05f, 1f, bannerRise);
                _twinBanner.localScale = new Vector3(1f, yScale, 1f);
                float sway = Mathf.Sin(animTime * 1.4f + _phase) * 2.5f;
                if (_bannerGold != null)
                {
                    _bannerGold.localRotation = Quaternion.Euler(0f, sway, 0f);
                }

                if (_bannerViolet != null)
                {
                    _bannerViolet.localRotation = Quaternion.Euler(0f, -sway, 0f);
                }
            }
        }

        void AnimateEmptyTable(float p, float persistAlpha, float silhouetteAlpha, float animTime, float flicker, float pulse)
        {
            float stepIn = EchoVignetteState.Window(p, 0.08f, 0.34f);
            float placeLantern = EchoVignetteState.Window(p, 0.30f, 0.56f);
            float handOff = EchoVignetteState.Window(p, 0.52f, 0.62f);
            float bow = EchoVignetteState.Window(p, 0.58f, 0.84f);
            float cloakWave = Mathf.Sin(animTime * 1.3f + _phase) * 4f;

            // Grieving silhouette leans gently forward to place lantern beside empty chair, then bows head.
            if (_primaryFigure != null)
            {
                _primaryFigure.Root.localPosition = _primaryFigure.BasePosition + new Vector3(-0.34f * stepIn, 0f, 0f);
                _primaryFigure.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 26f, placeLantern) + bow * 12f, 0f, 0f);
                _primaryFigure.Head.localRotation = Quaternion.Euler(Mathf.Lerp(6f, 20f, placeLantern) + bow * 24f, 0f, 0f);

                // Arms carry lantern out to table then pull gently back to chest while bowing.
                float retract = EchoVignetteState.Window(p, 0.58f, 0.78f);
                float shoulderX = Mathf.Lerp(Mathf.Lerp(-44f, -78f, placeLantern), -34f, retract);
                float elbowX = Mathf.Lerp(Mathf.Lerp(-52f, -14f, placeLantern), -68f, retract);
                _primaryFigure.LeftShoulder.localRotation = Quaternion.Euler(shoulderX, 0f, -16f);
                _primaryFigure.LeftElbow.localRotation = Quaternion.Euler(elbowX, 0f, 0f);
                _primaryFigure.RightShoulder.localRotation = Quaternion.Euler(shoulderX, 0f, 16f);
                _primaryFigure.RightElbow.localRotation = Quaternion.Euler(elbowX, 0f, 0f);
                _primaryFigure.UpperCloak.localRotation = Quaternion.Euler(10f + placeLantern * 14f + cloakWave, 0f, 0f);

                if (_heldLantern != null)
                {
                    bool carrying = handOff < 0.99f && silhouetteAlpha > 0.015f;
                    for (int i = 0; i < _heldLantern.childCount; i++)
                    {
                        Renderer r = _heldLantern.GetChild(i).GetComponent<Renderer>();
                        if (r != null)
                        {
                            r.enabled = carrying;
                        }
                    }
                }
            }

            // Table & empty chair stay softly visible as violet memory outlines, brightening cleanly at Settled.
            float furnitureFade = State.HasSettled ? Mathf.Max(0.70f, persistAlpha) : Mathf.Lerp(0.32f, 0.74f, Mathf.Max(stepIn, silhouetteAlpha));
            ApplyMaterialFade(_persistentVioletMat, furnitureFade, 1.55f);
            ApplyMaterialFade(_persistentGoldMat, Mathf.Max(persistAlpha, handOff) * (0.9f + 0.1f * pulse), 1.8f);

            // Warm hearth lantern beside empty chair ignites on hand-off and stays warmly lit forever.
            float hearthGlow = State.HasSettled ? Mathf.Max(0.92f, persistAlpha) : handOff;
            ApplyMaterialFade(_lanternMat, Mathf.Max(hearthGlow * flicker, silhouetteAlpha * 0.5f), 2.4f * flicker);
            if (_tableLanternCore != null)
            {
                Renderer r = _tableLanternCore.GetComponent<Renderer>();
                if (r != null)
                {
                    r.enabled = hearthGlow > 0.02f;
                }

                _tableLanternCore.localScale = new Vector3(0.20f, 0.28f * (0.92f + 0.08f * flicker), 0.20f);
            }

            // Drifting pear-blossom motes rise lazily above table and empty chair from placement onward.
            float blossomAlpha = State.HasSettled ? Mathf.Max(0.76f, persistAlpha) : EchoVignetteState.Window(p, 0.50f, 0.85f);
            ApplyMaterialFade(_blossomMat, blossomAlpha * (0.85f + 0.15f * pulse), 1.6f);
            for (int i = 0; i < _blossoms.Count; i++)
            {
                Transform mote = _blossoms[i];
                Renderer r = mote.GetComponent<Renderer>();
                if (r != null)
                {
                    r.enabled = blossomAlpha > 0.02f;
                }

                float cycle = (animTime * (0.22f + (i % 3) * 0.05f) + i * 0.13f) % 1f;
                float angle = i * 1.1f + animTime * 0.55f;
                float radius = 0.28f + cycle * 0.85f;
                mote.localPosition = new Vector3(
                    -0.38f + Mathf.Cos(angle) * radius,
                    0.96f + cycle * 2.15f,
                    Mathf.Sin(angle) * radius * 0.65f);
                mote.localRotation = Quaternion.Euler(22f + animTime * 28f, i * 42f + animTime * 36f, 18f);
            }
        }

        void AnimateCrownShard(float p, float persistAlpha, float silhouetteAlpha, float animTime, float flicker, float pulse)
        {
            float lift = EchoVignetteState.Window(p, 0.22f, 0.56f);
            float beamUp = EchoVignetteState.Window(p, 0.52f, 0.68f);
            float beamDown = 1f - EchoVignetteState.Window(p, 0.80f, 0.98f);
            float beamStrength = State.HasSettled ? 0f : beamUp * beamDown;
            float cloakWave = Mathf.Sin(animTime * 2.0f + _phase) * 7f;

            if (_primaryFigure != null)
            {
                _primaryFigure.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(6f, -12f, lift), 0f, 0f);
                _primaryFigure.Head.localRotation = Quaternion.Euler(Mathf.Lerp(14f, -34f, lift), 0f, 0f);

                _primaryFigure.LeftLeg.localRotation = Quaternion.Euler(-12f, 0f, -6f);
                _primaryFigure.RightLeg.localRotation = Quaternion.Euler(10f, 0f, 6f);

                // Right arm lifts the broken shard high overhead toward the horizon/sky.
                _primaryFigure.RightShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-44f, -158f, lift), 0f, Mathf.Lerp(12f, 22f, lift));
                _primaryFigure.RightElbow.localRotation = Quaternion.Euler(Mathf.Lerp(-52f, -10f, lift), 0f, 0f);

                // Left arm sweeps subtly outward for reverence/balance.
                _primaryFigure.LeftShoulder.localRotation = Quaternion.Euler(Mathf.Lerp(-24f, -52f, lift), 0f, Mathf.Lerp(-12f, -34f, lift));
                _primaryFigure.LeftElbow.localRotation = Quaternion.Euler(-30f, 0f, 0f);

                _primaryFigure.UpperCloak.localRotation = Quaternion.Euler(12f + lift * 14f + cloakWave, 0f, 0f);
                _primaryFigure.LowerCloak.localRotation = Quaternion.Euler(10f + lift * 18f + cloakWave * 0.8f, 0f, 0f);

                if (_heldShard != null)
                {
                    _heldShard.localRotation = Quaternion.Euler(0f, animTime * 75f, 0f);
                    _heldShard.localScale = Vector3.one * (0.95f + 0.35f * lift + 0.08f * pulse);
                }
            }

            // Skyward violet-gold arc beam flashes high upward, then settles peacefully away.
            ApplyMaterialFade(_beamMat, beamStrength * (0.85f + 0.15f * flicker), 2.5f);
            if (_skyBeam != null)
            {
                bool activeBeam = beamStrength > 0.015f;
                for (int i = 0; i < _skyBeam.childCount; i++)
                {
                    Renderer r = _skyBeam.GetChild(i).GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.enabled = activeBeam;
                    }
                }

                float h = Mathf.Lerp(0.1f, 1.35f, beamUp);
                float w = Mathf.Lerp(0.45f, 1.15f, beamStrength);
                _skyBeam.localScale = new Vector3(w, h, w);
            }

            // Calm persistent floating halo of violet-gold memory motes stays orbiting forever.
            float haloFade = State.HasSettled ? Mathf.Max(0.86f, persistAlpha) : Mathf.Lerp(0.28f, 0.96f, EchoVignetteState.Window(p, 0.56f, 0.98f));
            ApplyMaterialFade(_persistentVioletMat, haloFade * (0.86f + 0.14f * pulse), 1.95f);
            ApplyMaterialFade(_persistentGoldMat, haloFade * (0.90f + 0.10f * pulse), 2.2f);

            if (_haloRing != null)
            {
                _haloRing.localPosition = new Vector3(0f, 2.15f + Mathf.Sin(animTime * 1.4f + _phase) * 0.10f, 0f);
                _haloRing.localRotation = Quaternion.Euler(14f, animTime * 22f, 0f);
                float ringScale = Mathf.Lerp(0.68f, 1.08f, haloFade);
                _haloRing.localScale = Vector3.one * ringScale;
            }

            for (int i = 0; i < _haloMotes.Count; i++)
            {
                float a = i * Mathf.PI * 2f / _haloMotes.Count + animTime * 0.48f;
                float r = 0.92f + Mathf.Sin(animTime * 1.7f + i) * 0.10f;
                float y = Mathf.Sin(animTime * 2.1f + i * 1.3f) * 0.24f;
                _haloMotes[i].localPosition = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                _haloMotes[i].localRotation = Quaternion.Euler(45f + animTime * 35f, a * Mathf.Rad2Deg, 0f);
            }
        }

        static void ApplyMaterialFade(Material mat, float fade, float rimStrength)
        {
            if (mat == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(fade);
            if (mat.HasProperty(FadeId))
            {
                mat.SetFloat(FadeId, clamped);
                mat.SetFloat(RimStrengthId, rimStrength);
            }
            else if (mat.HasProperty(BaseColorId))
            {
                Color c = mat.GetColor(BaseColorId);
                c.a = clamped;
                mat.SetColor(BaseColorId, c);
            }
        }

        static void SetRenderersEnabled(List<Renderer> renderers, bool enabled)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = enabled;
                }
            }
        }

        sealed class EchoFigure
        {
            public Transform Root;
            public Vector3 BasePosition;
            public float BaseYaw;
            public Transform Pelvis;
            public Transform Torso;
            public Transform Head;
            public Transform LeftLeg;
            public Transform LeftKnee;
            public Transform RightLeg;
            public Transform RightKnee;
            public Transform LeftShoulder;
            public Transform LeftElbow;
            public Transform LeftHand;
            public Transform RightShoulder;
            public Transform RightElbow;
            public Transform RightHand;
            public Transform UpperCloak;
            public Transform LowerCloak;
            public Transform Crown;
            public Transform Sword;
            public Transform Lantern;
            public Transform LanternCore;
            public Transform Shard;
        }
    }
}
