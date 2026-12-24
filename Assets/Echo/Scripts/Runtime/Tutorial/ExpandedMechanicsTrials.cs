using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Awakening;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.Vfx;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Tutorial
{
    /// <summary>
    /// Self-attaching Awakening runtime controller hosting all revamped spacious interactive mechanics stations (PT-15):
    ///   - Heavy &amp; Charged Heavy Practice Ward/Anvil (Combo Court)
    ///   - Hit-Bell -> Dodge-Attack -> Second Bell Combo Trial (Dodge Court)
    ///   - Immediate Post-Dodge Health Orb Healing Station (Dodge -> Parry Neck)
    ///   - Jump-Slam (Plunging Smash) Cracked Golden Floor Seal (Parry Court)
    ///   - Aerial Slash Suspended Chime Banner Arch (Fork Court right across main path)
    ///   - Planted Echo Mastery (Forgotten Village South Plaza)
    ///   - Echo Flask Healing Shrine (Orchard Entry Plaza)
    /// Zero solid blocking colliders; attached cleanly from <see cref="TutorialDirector"/>.
    /// </summary>
    public sealed class ExpandedMechanicsTrials : MonoBehaviour
    {
        public const string RootObjectName = "Expanded Mechanics Trials";
        public const string CaptionObjectName = "Expanded Trials Caption";

        static readonly Color WarmGold = new Color(1.00f, 0.84f, 0.38f, 1f);
        static readonly Color BrightIvoryGold = new Color(1.00f, 0.96f, 0.78f, 1f);
        static readonly Color DeepAmber = new Color(0.92f, 0.56f, 0.16f, 1f);
        static readonly Color AerialSkyGold = new Color(0.70f, 0.94f, 1.00f, 1f);
        static readonly Color EchoViolet = new Color(0.74f, 0.50f, 1.00f, 1f);
        static readonly Color EchoCyan = new Color(0.42f, 0.92f, 1.00f, 1f);
        static readonly Color FlaskEmerald = new Color(0.38f, 0.96f, 0.66f, 1f);
        static readonly Color WeatheredStone = new Color(0.56f, 0.52f, 0.50f, 1f);
        static readonly Color BurnishedBronze = new Color(0.44f, 0.34f, 0.24f, 1f);
        static readonly Color AntiqueBrass = new Color(0.84f, 0.66f, 0.28f, 1f);
        static readonly Color DeflectTint = new Color(0.96f, 0.78f, 0.52f, 1f);

        const int RingSegments = 48;

        readonly List<Material> _runtimeMaterials = new List<Material>();
        readonly List<Vector3> _livingPositions = new List<Vector3>(PlayerDeviceRoster.MaxPlayers);
        readonly Dictionary<int, bool> _wasDrinkingFlask = new Dictionary<int, bool>(PlayerDeviceRoster.MaxPlayers);
        readonly Dictionary<int, float> _healStationCooldown = new Dictionary<int, float>(PlayerDeviceRoster.MaxPlayers);
        readonly Gradient _lineGradient = new Gradient();
        readonly GradientColorKey[] _colorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[2];

        ExpandedMechanicsTrialsState _state;
        PlayerJoinManager _joinManager;
        Caption _tutorialHint;
        Caption _caption;
        GameObject _ownedCanvasGo;
        AbilityGuide _abilityGuide;
        bool _bossFightActive;
        float _animTime;
        float _healCaptionTimer;

        // Trial 1 — Aerial Chime Banner Arch
        Transform _aerialRoot;
        LineRenderer _aerialOuterRing;
        LineRenderer _aerialInnerRing;
        readonly AerialChimeTarget[] _aerialTargets = new AerialChimeTarget[ExpandedMechanicsTrialsState.AerialCrystalCount];
        readonly Transform[] _aerialVisuals = new Transform[ExpandedMechanicsTrialsState.AerialCrystalCount];
        readonly float[] _aerialBaseY = new float[ExpandedMechanicsTrialsState.AerialCrystalCount];
        readonly float[] _aerialWobble = new float[ExpandedMechanicsTrialsState.AerialCrystalCount];

        // Trial 2 — Heavy & Charged Heavy Practice Ward
        Transform _wardRoot;
        LineRenderer _wardRing;
        PracticeWardTarget _wardTarget;
        Transform _wardShieldGroup;
        Transform _wardCoreCrystal;
        Material _wardCrackMaterial;
        float _wardRecoil;

        // Trial 3 — Planted Echo Mastery
        Transform _echoRoot;
        Transform _springCrystal;
        LineRenderer _springRing;
        readonly HarmonicSealTarget[] _sealTargets = new HarmonicSealTarget[2];
        readonly Transform[] _sealCores = new Transform[2];
        readonly LineRenderer[] _sealRings = new LineRenderer[2];
        LineRenderer _sealTether;
        Material _sealActiveMat;
        Material _sealIdleMat;
        float _springPulseTimer;

        // Trial 4 — Echo Flask Shrine
        Transform _shrineRoot;
        Transform _shrineCrystal;
        LineRenderer _shrineRing;
        SmallLight _shrineLight;
        bool _shrineApproachHaloShown;
        float _shrineAmbientHaloTimer;

        // Trial 5 — Hit-Bell -> Dodge-Attack -> Second Bell
        Transform _dodgeBellsRoot;
        readonly DodgeBellTarget[] _dodgeBellTargets = new DodgeBellTarget[2];
        readonly Transform[] _dodgeBellBodies = new Transform[2];
        readonly LineRenderer[] _dodgeBellRings = new LineRenderer[2];
        readonly float[] _dodgeBellSwing = new float[2];
        LineRenderer _dodgeBellFlowLine;

        // Trial 6 — Jump-Slam (Plunging Smash) Ground Target
        Transform _plungeRoot;
        PlungeSealTarget _plungeTarget;
        Transform _plungeIntactCap;
        Transform _plungeRevealedCore;
        LineRenderer _plungeOuterRing;
        LineRenderer _plungeHaloRing;
        float _plungeBounce;

        // Post-Dodge Health Orb Healing Station
        Transform _healStationRoot;
        Transform _healOrbVisual;
        LineRenderer _healStationRing;
        SmallLight _healStationLight;

        // Shared celebratory shard burst particle system
        ParticleSystem _burstParticles;
        ParticleSystem.EmitParams _burstParams;

        // Cached shared runtime materials
        Material _ringMaterial;
        Material _goldGlowMat;
        Material _emeraldGlowMat;
        Material _cyanGlowMat;
        Material _stoneMat;
        Material _bronzeMat;
        Material _brassMat;

        public ExpandedMechanicsTrialsState State => _state;
        public Caption Caption => _caption;
        public Transform AerialStationRoot => _aerialRoot;
        public Transform GuardBreakStationRoot => _wardRoot;
        public Transform EchoHarmonyStationRoot => _echoRoot;
        public Transform FlaskShrineStationRoot => _shrineRoot;
        public Transform DodgeBellStationRoot => _dodgeBellsRoot;
        public Transform PlungeSealStationRoot => _plungeRoot;
        public Transform HealStationRoot => _healStationRoot;

        public IHittable AerialCrystalTarget(int index) =>
            index >= 0 && index < _aerialTargets.Length ? _aerialTargets[index] : null;

        public IHittable GuardBreakWardTarget => _wardTarget;

        public IHittable EchoSealTarget(int index) =>
            index >= 0 && index < _sealTargets.Length ? _sealTargets[index] : null;

        public IHittable DodgeBellTargetAt(int index) =>
            index >= 0 && index < _dodgeBellTargets.Length ? _dodgeBellTargets[index] : null;

        public IHittable PlungeSealTargetHit => _plungeTarget;

        /// <summary>
        /// Self-attaches all expanded mechanics stations when running inside the Awakening scene.
        /// Called once from <see cref="TutorialDirector"/>.
        /// </summary>
        public static ExpandedMechanicsTrials AttachIfAwakening(
            TutorialDirector director,
            PlayerJoinManager joinManager,
            Caption tutorialHint = null)
        {
            if (director == null)
            {
                return null;
            }

            string sceneName = director.gameObject.scene.IsValid()
                ? director.gameObject.scene.name
                : SceneManager.GetActiveScene().name;
            if (!string.Equals(sceneName, SceneNames.Awakening, StringComparison.Ordinal))
            {
                return null;
            }

            Transform existing = director.transform.Find(RootObjectName);
            if (existing != null && existing.TryGetComponent(out ExpandedMechanicsTrials current))
            {
                return current;
            }

            var host = new GameObject(RootObjectName);
            host.transform.SetParent(director.transform, false);
            var trials = host.AddComponent<ExpandedMechanicsTrials>();
            trials.Initialize(joinManager, tutorialHint);
            return trials;
        }

        /// <summary>Initialises state, visuals, and editorial caption (also safe for isolated test rigs).</summary>
        public void Initialize(PlayerJoinManager joinManager, Caption tutorialHint = null)
        {
            if (_state != null)
            {
                return;
            }

            _state = new ExpandedMechanicsTrialsState();
            _joinManager = joinManager;
            _tutorialHint = tutorialHint;
            _abilityGuide = _joinManager != null ? _joinManager.GetComponentInChildren<AbilityGuide>(true) : null;

            BuildSharedMaterials();
            BuildBurstParticles();
            BuildCaption(tutorialHint != null ? tutorialHint.transform.parent : null);

            BuildGuardBreakWardTrial();
            BuildDodgeAttackBellsTrial();
            BuildHealOrbStation();
            BuildPlungingSmashTrial();
            BuildAerialChimesTrial();
            BuildPlantedEchoTrial();
            BuildEchoFlaskShrineTrial();
        }

        void OnEnable()
        {
            BossGround.FightStarted += OnBossFightStarted;
            BossGround.FightEnded += OnBossFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnBossFightStarted;
            BossGround.FightEnded -= OnBossFightEnded;
        }

        void OnDestroy()
        {
            if (_ownedCanvasGo != null)
            {
                DestroySafe(_ownedCanvasGo);
                _ownedCanvasGo = null;
            }
            else if (_caption != null)
            {
                DestroySafe(_caption.gameObject);
            }

            _caption = null;

            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                DestroySafe(_runtimeMaterials[i]);
            }

            _runtimeMaterials.Clear();
        }

        void OnBossFightStarted() => _bossFightActive = true;
        void OnBossFightEnded() => _bossFightActive = false;

        void Update()
        {
            if (_state == null || GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _animTime += dt;
            _state.Tick(dt);

            if (_healCaptionTimer > 0f)
            {
                _healCaptionTimer = Mathf.Max(0f, _healCaptionTimer - dt);
            }

            SamplePlayers(out bool anyKeyboard, out bool anyGamepad);
            TickHealOrbStation(dt);
            TickEchoSpring(dt);
            TickFlaskShrine(dt, anyKeyboard, anyGamepad);
            AnimateStations(dt);
            UpdateCaption(anyKeyboard, anyGamepad);
        }

        void SamplePlayers(out bool anyKeyboard, out bool anyGamepad)
        {
            _livingPositions.Clear();
            anyKeyboard = false;
            anyGamepad = false;

            if (_joinManager == null || _joinManager.Players == null)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                _livingPositions.Add(player.transform.position);
                bool pad = AwakeningDirector.UsesGamepad(player);
                anyGamepad |= pad;
                anyKeyboard |= !pad;
            }
        }

        // ---- Post-Dodge Health Orb Healing Station ----------------------------------------------------------------

        void BuildHealOrbStation()
        {
            _healStationRoot = new GameObject("Post-Dodge Health Orb Station").transform;
            _healStationRoot.SetParent(transform, false);
            _healStationRoot.position = ExpandedMechanicsTrialsState.HealStationPosition;

            _healStationRing = CreateGroundRing("Heal Station Ring", _healStationRoot, Vector3.zero, 1.45f, 0.08f, FlaskEmerald, 0.88f);

            // Low circular stone basin right on the center path between Dodge & Parry courts (zero solid colliders).
            CreateVisualPiece(PrimitiveType.Cylinder, "Heal Basin Rim", _healStationRoot, new Vector3(0f, 0.06f, 0f),
                new Vector3(1.55f, 0.06f, 1.55f), Quaternion.identity, _stoneMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cylinder, "Heal Pool", _healStationRoot, new Vector3(0f, 0.13f, 0f),
                new Vector3(1.18f, 0.02f, 1.18f), Quaternion.identity, _emeraldGlowMat, castShadows: false);

            // Unmistakable floating emerald Health Orb crystal hovering above the basin.
            _healOrbVisual = new GameObject("Floating Health Orb").transform;
            _healOrbVisual.SetParent(_healStationRoot, false);
            _healOrbVisual.localPosition = new Vector3(0f, 1.15f, 0f);
            CreateVisualPiece(PrimitiveType.Sphere, "Orb Core", _healOrbVisual, Vector3.zero,
                new Vector3(0.42f, 0.42f, 0.42f), Quaternion.identity, _emeraldGlowMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cube, "Orb Halo", _healOrbVisual, Vector3.zero,
                new Vector3(0.56f, 0.04f, 0.56f), Quaternion.Euler(20f, 45f, 16f), _goldGlowMat, castShadows: false);

            _healStationLight = AddLocalGlow(_healStationRoot, "Heal Station Glow", new Vector3(0f, 1.25f, 0f), new Color(0.45f, 1.38f, 0.78f), 7.0f);
        }

        void TickHealOrbStation(float dt)
        {
            if (_joinManager == null || _joinManager.Players == null)
            {
                return;
            }

            Vector3 stationPos = ExpandedMechanicsTrialsState.HealStationPosition;
            float radiusSq = ExpandedMechanicsTrialsState.HealStationRadius * ExpandedMechanicsTrialsState.HealStationRadius;
            IReadOnlyList<PlayerController> players = _joinManager.Players;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                int id = player.GetInstanceID();
                if (_healStationCooldown.TryGetValue(id, out float cd) && cd > 0f)
                {
                    _healStationCooldown[id] = Mathf.Max(0f, cd - dt);
                    continue;
                }

                Vector3 delta = player.transform.position - stationPos;
                delta.y = 0f;
                if (delta.sqrMagnitude > radiusSq)
                {
                    continue;
                }

                float missing = player.Life.Health.Max - player.Life.Health.Current;
                if (missing > 0.5f)
                {
                    float healed = player.ReceiveHeal(missing);
                    _healStationCooldown[id] = 1.5f;
                    _healCaptionTimer = 3.2f;
                    SoundPlayer.PlayCue(lib => lib.HealthMote, volume: 0.75f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: player.transform.position);
                    CheckpointRefugeVfx.SpawnRefuge(stationPos, flaskRefilled: false);
                    EmitShardBurst(stationPos + Vector3.up * 1.15f, FlaskEmerald, BrightIvoryGold, 20, 5.2f);
                    FloatingText.Spawn(player.transform.position + Vector3.up * 2.5f, $"Health Orb +{Mathf.RoundToInt(healed)} HP!", FlaskEmerald);
                }
            }
        }

        // ---- Trial 1: Jump & Aerial Slash (Unmistakable Suspended Chime Banner Arch) ------------------------------

        void BuildAerialChimesTrial()
        {
            _aerialRoot = new GameObject("Trial 1 - Aerial Chimes").transform;
            _aerialRoot.SetParent(transform, false);
            _aerialRoot.position = ExpandedMechanicsTrialsState.AerialPlazaCenter;

            _aerialOuterRing = CreateGroundRing("Aerial Outer Ring", _aerialRoot, Vector3.zero, 2.55f, 0.085f, WarmGold, 0.85f);
            _aerialInnerRing = CreateGroundRing("Aerial Inner Ring", _aerialRoot, Vector3.zero, 1.85f, 0.05f, BrightIvoryGold, 0.60f);

            // Ornate overhead timber-and-brass chime gantry spanning across the wide Fork path (zero solid colliders).
            CreateVisualPiece(PrimitiveType.Cube, "Gantry Pillar W", _aerialRoot, new Vector3(-3.8f, 1.85f, 0f),
                new Vector3(0.32f, 3.7f, 0.32f), Quaternion.identity, _bronzeMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Gantry Pillar E", _aerialRoot, new Vector3(3.8f, 1.85f, 0f),
                new Vector3(0.32f, 3.7f, 0.32f), Quaternion.identity, _bronzeMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Gantry Beam", _aerialRoot, new Vector3(0f, 3.62f, 0f),
                new Vector3(8.2f, 0.24f, 0.34f), Quaternion.identity, _brassMat, castShadows: false);

            AddLocalGlow(_aerialRoot, "Aerial Plaza Glow", new Vector3(0f, 2.0f, 0f), new Color(1.15f, 0.94f, 0.56f), 7.5f);

            Vector3[] worldPositions =
            {
                ExpandedMechanicsTrialsState.AerialCrystalLeft,
                ExpandedMechanicsTrialsState.AerialCrystalRight,
            };

            for (int i = 0; i < ExpandedMechanicsTrialsState.AerialCrystalCount; i++)
            {
                var crystalGo = new GameObject($"Resonance Chime Crystal {i + 1}");
                crystalGo.transform.SetParent(_aerialRoot, false);
                crystalGo.transform.position = worldPositions[i];

                // Elevated trigger sphere (bottom at y = 2.12 - 0.36 = 1.76 m -> above grounded swings, inside Jump + Aerial Slash).
                var col = crystalGo.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = ExpandedMechanicsTrialsState.AerialCrystalColliderRadius;

                var target = crystalGo.AddComponent<AerialChimeTarget>();
                target.Bind(this, i);
                _aerialTargets[i] = target;
                _aerialBaseY[i] = worldPositions[i].y;

                // Unmistakable suspended chime banner + glowing crystal prism + tether from overhead beam!
                var visual = new GameObject("Visual").transform;
                visual.SetParent(crystalGo.transform, false);
                _aerialVisuals[i] = visual;

                CreateVisualPiece(PrimitiveType.Cube, "Banner Cloth", visual, new Vector3(0f, 0.38f, 0f),
                    new Vector3(0.72f, 0.88f, 0.08f), Quaternion.identity, _goldGlowMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Cube, "Core Spire", visual, Vector3.zero,
                    new Vector3(0.36f, 0.58f, 0.36f), Quaternion.Euler(45f, 45f, 0f), _goldGlowMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Cube, "Inner Prism", visual, Vector3.zero,
                    new Vector3(0.24f, 0.74f, 0.24f), Quaternion.Euler(0f, 45f, 45f), _cyanGlowMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Cylinder, "Halo Ring", visual, Vector3.zero,
                    new Vector3(0.76f, 0.03f, 0.76f), Quaternion.Euler(18f, i * 60f, 12f), _goldGlowMat, castShadows: false);

                // Vertical hanging cord up to gantry + subtle ground target disc directly underneath.
                Vector3 groundPos = new Vector3(worldPositions[i].x, 0.04f, worldPositions[i].z);
                var anchor = new GameObject($"Chime Anchor {i + 1}").transform;
                anchor.SetParent(_aerialRoot, false);
                anchor.position = groundPos;
                CreateVisualPiece(PrimitiveType.Cylinder, "Ground Disc", anchor, Vector3.zero,
                    new Vector3(0.72f, 0.02f, 0.72f), Quaternion.identity, _goldGlowMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Cylinder, "Light Thread", anchor, new Vector3(0f, 1.80f, 0f),
                    new Vector3(0.04f, 1.72f, 0.04f), Quaternion.identity, _cyanGlowMat, castShadows: false);
            }
        }

        internal void OnAerialCrystalHit(int index, in HitInfo hit, Vector3 hitPos)
        {
            if (_state == null)
            {
                return;
            }

            bool isAerial = hit.IsAerialSlash || hit.Kind == AttackKind.AerialHeavy;
            AerialHitOutcome outcome = _state.RegisterCrystalHit(index, isAerial);

            switch (outcome.Kind)
            {
                case AerialHitKind.GroundedBounce:
                    _aerialWobble[index] = 1f;
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.65f, pitchJitter: 0.04f, cooldown: 0.06f, worldPos: hitPos);
                    FloatingText.Spawn(hitPos + Vector3.up * 0.55f, "Jump + Aerial Slash!", DeflectTint);
                    break;

                case AerialHitKind.CrystalShattered:
                case AerialHitKind.TrialCompleted:
                    ShatterCrystalVisual(index, hitPos, hit);
                    bool east = index == 1;
                    SoundPlayer.PlayCue(lib => east ? lib.BellEast : lib.BellWest, volume: 0.90f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: hitPos);
                    FloatingText.Spawn(hitPos + Vector3.up * 0.55f, "AERIAL!", AerialSkyGold);

                    if (outcome.Kind == AerialHitKind.TrialCompleted)
                    {
                        SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: hitPos);
                        AwardExp(outcome.ExpAwarded, ExpandedMechanicsTrialsState.AerialPlazaCenter + Vector3.up * 2.5f);
                        MarkAbilityLearned(PlayerAbility.AerialSlash);
                    }

                    break;
            }
        }

        void ShatterCrystalVisual(int index, Vector3 pos, in HitInfo hit)
        {
            if (_aerialTargets[index] != null)
            {
                _aerialTargets[index].gameObject.SetActive(false);
            }

            Transform anchor = _aerialRoot != null ? _aerialRoot.Find($"Chime Anchor {index + 1}") : null;
            if (anchor != null)
            {
                Transform thread = anchor.Find("Light Thread");
                if (thread != null)
                {
                    thread.gameObject.SetActive(false);
                }
            }

            CombatImpactVfx.SpawnHit(pos, hit.Direction, hit);
            EmitShardBurst(pos, WarmGold, AerialSkyGold, 22, 6.2f);
        }

        // ---- Trial 2: Heavy & Charged Heavy Practice Ward / Anvil -------------------------------------------------

        void BuildGuardBreakWardTrial()
        {
            _wardRoot = new GameObject("Trial 2 - Charged Heavy Practice Ward").transform;
            _wardRoot.SetParent(transform, false);
            _wardRoot.SetPositionAndRotation(
                ExpandedMechanicsTrialsState.GuardBreakWardPosition,
                Quaternion.Euler(0f, ExpandedMechanicsTrialsState.GuardBreakWardYaw, 0f));

            _wardRing = CreateGroundRing("Ward Ground Ring", _wardRoot, Vector3.zero, 1.75f, 0.08f, WarmGold, 0.85f);
            AddLocalGlow(_wardRoot, "Ward Shrine Glow", new Vector3(0f, 1.4f, 0.25f), new Color(1.35f, 0.90f, 0.36f), 6.8f);

            // Trigger hitbox so swords hit cleanly while never blocking movement or tests.
            var hitbox = _wardRoot.gameObject.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.center = new Vector3(0f, 1.05f, 0.1f);
            hitbox.size = new Vector3(1.65f, 2.05f, 1.65f);

            _wardTarget = _wardRoot.gameObject.AddComponent<PracticeWardTarget>();
            _wardTarget.Bind(this);

            // Weathered stone-and-brass sentinel anvil construct body.
            CreateVisualPiece(PrimitiveType.Cylinder, "Stone Plinth", _wardRoot, new Vector3(0f, 0.16f, 0f),
                new Vector3(1.25f, 0.16f, 1.25f), Quaternion.identity, _stoneMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Sentinel Torso", _wardRoot, new Vector3(0f, 1.02f, -0.05f),
                new Vector3(0.82f, 1.46f, 0.56f), Quaternion.identity, _stoneMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Brass Mantle", _wardRoot, new Vector3(0f, 1.70f, -0.04f),
                new Vector3(1.12f, 0.24f, 0.68f), Quaternion.identity, _brassMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Crest Helm", _wardRoot, new Vector3(0f, 2.06f, -0.04f),
                new Vector3(0.44f, 0.46f, 0.46f), Quaternion.Euler(0f, 45f, 0f), _stoneMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Horn Left", _wardRoot, new Vector3(-0.36f, 2.28f, -0.04f),
                new Vector3(0.11f, 0.44f, 0.11f), Quaternion.Euler(0f, 0f, 24f), _brassMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Horn Right", _wardRoot, new Vector3(0.36f, 2.28f, -0.04f),
                new Vector3(0.11f, 0.44f, 0.11f), Quaternion.Euler(0f, 0f, -24f), _brassMat, castShadows: true);

            // Glowing golden core revealed once the front shield shatters.
            _wardCoreCrystal = CreateVisualPiece(PrimitiveType.Cube, "Sentinel Core", _wardRoot, new Vector3(0f, 1.15f, 0.12f),
                new Vector3(0.34f, 0.48f, 0.34f), Quaternion.Euler(45f, 45f, 0f), _goldGlowMat, castShadows: false);

            // Prominent armored front shield with brass trim and 3 glowing amber cracks.
            _wardShieldGroup = new GameObject("Front Ward Shield").transform;
            _wardShieldGroup.SetParent(_wardRoot, false);
            _wardShieldGroup.localPosition = new Vector3(0f, 1.05f, 0.46f);

            CreateVisualPiece(PrimitiveType.Cube, "Shield Slab", _wardShieldGroup, Vector3.zero,
                new Vector3(1.22f, 1.52f, 0.18f), Quaternion.identity, _bronzeMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cube, "Shield Rim Top", _wardShieldGroup, new Vector3(0f, 0.74f, 0.03f),
                new Vector3(1.28f, 0.10f, 0.22f), Quaternion.identity, _brassMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cube, "Shield Rim Bottom", _wardShieldGroup, new Vector3(0f, -0.74f, 0.03f),
                new Vector3(1.28f, 0.10f, 0.22f), Quaternion.identity, _brassMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cube, "Shield Boss", _wardShieldGroup, new Vector3(0f, 0.08f, 0.11f),
                new Vector3(0.36f, 0.36f, 0.08f), Quaternion.Euler(0f, 0f, 45f), _brassMat, castShadows: false);

            _wardCrackMaterial = CreateGlowMaterial("WardCrackGlow", DeepAmber, 1.6f, 0.92f);
            (Vector3 pos, Vector3 scale, float roll)[] cracks =
            {
                (new Vector3(-0.22f, 0.26f, 0.105f), new Vector3(0.07f, 0.68f, 0.04f), 28f),
                (new Vector3(0.20f, -0.18f, 0.105f), new Vector3(0.07f, 0.74f, 0.04f), -34f),
                (new Vector3(0.02f, -0.34f, 0.105f), new Vector3(0.60f, 0.06f, 0.04f), 14f),
            };
            for (int i = 0; i < cracks.Length; i++)
            {
                CreateVisualPiece(PrimitiveType.Cube, $"Shield Crack {i + 1}", _wardShieldGroup,
                    cracks[i].pos, cracks[i].scale, Quaternion.Euler(0f, 0f, cracks[i].roll), _wardCrackMaterial, castShadows: false);
            }
        }

        internal void OnPracticeWardHit(in HitInfo hit, Vector3 hitPos)
        {
            if (_state == null)
            {
                return;
            }

            WardHitOutcome outcome = _state.RegisterWardHit(hit.IsHeavy, hit.ChargeLevel);
            switch (outcome.Kind)
            {
                case WardHitKind.LightDeflected:
                    _wardRecoil = 1f;
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: hitPos);
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, "Hold Heavy (K/Y) to Shatter!", DeflectTint);
                    EmitShardBurst(hitPos, BrightIvoryGold, WarmGold, 8, 4.5f);
                    break;

                case WardHitKind.Cracked:
                    _wardRecoil = 1.4f;
                    SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.90f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: hitPos);
                    CombatImpactVfx.SpawnHit(hitPos, hit.Direction, hit);
                    UpdateWardCrackGlow(outcome.HeavyHitsLanded);
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, $"Uncharged crack ({outcome.HeavyHitsLanded}/{outcome.HeavyHitsRequired}) — Hold to Shatter!", WarmGold);
                    EmitShardBurst(hitPos, WarmGold, DeepAmber, 14, 6.2f);
                    break;

                case WardHitKind.Shattered:
                    if (_wardShieldGroup != null)
                    {
                        _wardShieldGroup.gameObject.SetActive(false);
                    }

                    CombatImpactVfx.SpawnGuardBreak(hitPos, hit.Direction, playAudio: true);
                    SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.90f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: hitPos);
                    EmitShardBurst(hitPos, BrightIvoryGold, DeepAmber, 30, 8.8f);
                    FloatingText.Spawn(hitPos + Vector3.up * 1.35f, "GUARD BREAK!", WarmGold);
                    AwardExp(outcome.ExpAwarded, hitPos + Vector3.up * 0.90f);
                    MarkAbilityLearned(PlayerAbility.ChargedHeavy);
                    break;
            }
        }

        void UpdateWardCrackGlow(int hits)
        {
            if (_wardCrackMaterial == null)
            {
                return;
            }

            float intensity = Mathf.Lerp(1.6f, 3.6f, hits / (float)ExpandedMechanicsTrialsState.HeavyHitsToBreakWard);
            if (_wardCrackMaterial.HasProperty("_Strength"))
            {
                _wardCrackMaterial.SetFloat("_Strength", intensity);
            }

            Color crackColor = Color.Lerp(DeepAmber, BrightIvoryGold, hits / (float)ExpandedMechanicsTrialsState.HeavyHitsToBreakWard);
            SetMaterialColor(_wardCrackMaterial, crackColor);
        }

        // ---- Trial 5: Hit-Bell -> Dodge-Attack -> Second Bell Combo Trial -----------------------------------------

        void BuildDodgeAttackBellsTrial()
        {
            _dodgeBellsRoot = new GameObject("Trial 5 - Dodge-Attack Bells").transform;
            _dodgeBellsRoot.SetParent(transform, false);
            _dodgeBellsRoot.position = Vector3.zero;

            Vector3[] positions =
            {
                ExpandedMechanicsTrialsState.DodgeBellWestPosition,
                ExpandedMechanicsTrialsState.DodgeBellEastPosition,
            };

            for (int i = 0; i < 2; i++)
            {
                string label = i == 0 ? "Combo Bell West" : "Combo Bell East";
                var bellGo = new GameObject(label);
                bellGo.transform.SetParent(_dodgeBellsRoot, false);
                bellGo.transform.position = positions[i];

                var col = bellGo.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.05f, 0f);
                col.size = new Vector3(1.35f, 1.95f, 1.35f);

                var target = bellGo.AddComponent<DodgeBellTarget>();
                target.Bind(this, i);
                _dodgeBellTargets[i] = target;

                _dodgeBellRings[i] = CreateGroundRing($"Bell Ring {i + 1}", bellGo.transform, Vector3.zero, 1.18f, 0.075f, WarmGold, 0.85f);

                // Sculpted bronze timber gantry with suspended glowing brass bell.
                CreateVisualPiece(PrimitiveType.Cube, "Frame Left", bellGo.transform, new Vector3(-0.52f, 1.05f, 0f),
                    new Vector3(0.14f, 2.10f, 0.14f), Quaternion.identity, _bronzeMat, castShadows: true);
                CreateVisualPiece(PrimitiveType.Cube, "Frame Right", bellGo.transform, new Vector3(0.52f, 1.05f, 0f),
                    new Vector3(0.14f, 2.10f, 0.14f), Quaternion.identity, _bronzeMat, castShadows: true);
                CreateVisualPiece(PrimitiveType.Cube, "Frame Crossbar", bellGo.transform, new Vector3(0f, 2.08f, 0f),
                    new Vector3(1.28f, 0.16f, 0.18f), Quaternion.identity, _brassMat, castShadows: false);

                var body = new GameObject("Bell Body").transform;
                body.SetParent(bellGo.transform, false);
                body.localPosition = new Vector3(0f, 1.85f, 0f);
                _dodgeBellBodies[i] = body;

                CreateVisualPiece(PrimitiveType.Cylinder, "Bell Dome", body, new Vector3(0f, -0.52f, 0f),
                    new Vector3(0.56f, 0.36f, 0.56f), Quaternion.identity, _brassMat, castShadows: true);
                CreateVisualPiece(PrimitiveType.Cylinder, "Bell Rim", body, new Vector3(0f, -0.84f, 0f),
                    new Vector3(0.72f, 0.08f, 0.72f), Quaternion.identity, _goldGlowMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Sphere, "Bell Clapper", body, new Vector3(0f, -0.92f, 0f),
                    new Vector3(0.22f, 0.22f, 0.22f), Quaternion.identity, _goldGlowMat, castShadows: false);

                AddLocalGlow(bellGo.transform, $"Combo Bell Glow {i + 1}", new Vector3(0f, 1.25f, 0f), new Color(1.22f, 0.90f, 0.38f), 5.2f);
            }

            // Luminous floor line linking the two bells so the Hit -> Roll+Attack bridge is unmistakable.
            var flowGo = new GameObject("Dodge Bell Flow Line");
            flowGo.transform.SetParent(_dodgeBellsRoot, false);
            _dodgeBellFlowLine = flowGo.AddComponent<LineRenderer>();
            _dodgeBellFlowLine.useWorldSpace = true;
            _dodgeBellFlowLine.loop = false;
            _dodgeBellFlowLine.positionCount = 2;
            _dodgeBellFlowLine.SetPosition(0, ExpandedMechanicsTrialsState.DodgeBellWestPosition + Vector3.up * 0.08f);
            _dodgeBellFlowLine.SetPosition(1, ExpandedMechanicsTrialsState.DodgeBellEastPosition + Vector3.up * 0.08f);
            _dodgeBellFlowLine.sharedMaterial = _ringMaterial;
            _dodgeBellFlowLine.shadowCastingMode = ShadowCastingMode.Off;
            _dodgeBellFlowLine.receiveShadows = false;
            _dodgeBellFlowLine.alignment = LineAlignment.View;
            _dodgeBellFlowLine.startWidth = 0.07f;
            _dodgeBellFlowLine.endWidth = 0.07f;
            ApplyLineColor(_dodgeBellFlowLine, WarmGold, BrightIvoryGold, 0.45f);
        }

        internal void OnDodgeBellHit(int bellIndex, in HitInfo hit, Vector3 hitPos)
        {
            if (_state == null)
            {
                return;
            }

            _dodgeBellSwing[bellIndex] = 1f;
            bool isEast = bellIndex == 1;
            SoundPlayer.PlayCue(lib => isEast ? lib.BellEast : lib.BellWest, volume: 0.90f, pitchJitter: 0f, cooldown: 0.04f, worldPos: hitPos);
            EmitShardBurst(hitPos, WarmGold, BrightIvoryGold, 12, 5.2f);

            bool isDodgeAttack = hit.IsDashSlash || hit.IsRollingLunge;
            DodgeBellOutcome outcome = _state.RegisterDodgeBellHit(bellIndex, isDodgeAttack);
            switch (outcome.Kind)
            {
                case DodgeBellKind.FirstBellLit:
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, "Now Dodge-Attack the 2nd Bell!", WarmGold);
                    break;

                case DodgeBellKind.NeedDodgeAttack:
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, "Roll + Attack (Shift+J / LT+X)!", DeflectTint);
                    break;

                case DodgeBellKind.ComboCompleted:
                    Vector3 mid = ExpandedMechanicsTrialsState.DodgeBellMidpoint;
                    SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.90f, pitchJitter: 0f, cooldown: 0.01f, worldPos: ExpandedMechanicsTrialsState.DodgeBellWestPosition);
                    SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.90f, pitchJitter: 0f, cooldown: 0.01f, worldPos: ExpandedMechanicsTrialsState.DodgeBellEastPosition);
                    SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.90f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: mid);
                    EmitShardBurst(mid + Vector3.up * 1.1f, WarmGold, AerialSkyGold, 28, 7.6f);
                    FloatingText.Spawn(mid + Vector3.up * 2.2f, "DODGE-ATTACK COMBO!", WarmGold);
                    AwardExp(outcome.ExpAwarded, mid + Vector3.up * 1.6f);
                    break;
            }
        }

        // ---- Trial 6: Jump-Slam (Plunging Smash) Cracked Golden Floor Seal ----------------------------------------

        void BuildPlungingSmashTrial()
        {
            _plungeRoot = new GameObject("Trial 6 - Jump-Slam Floor Seal").transform;
            _plungeRoot.SetParent(transform, false);
            _plungeRoot.position = ExpandedMechanicsTrialsState.PlungeSealPosition;

            _plungeOuterRing = CreateGroundRing("Plunge Outer Ring", _plungeRoot, Vector3.zero, ExpandedMechanicsTrialsState.PlungeSealRadius, 0.085f, WarmGold, 0.88f);
            _plungeHaloRing = CreateGroundRing("Plunge Halo Ring", _plungeRoot, new Vector3(0f, 0.85f, 0f), 1.05f, 0.055f, DeepAmber, 0.55f);

            var col = _plungeRoot.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.45f, 0f);
            col.radius = ExpandedMechanicsTrialsState.PlungeSealRadius;

            _plungeTarget = _plungeRoot.gameObject.AddComponent<PlungeSealTarget>();
            _plungeTarget.Bind(this);

            // Base stone rim inlaid into the court floor.
            CreateVisualPiece(PrimitiveType.Cylinder, "Seal Rim", _plungeRoot, new Vector3(0f, 0.05f, 0f),
                new Vector3(2.85f, 0.05f, 2.85f), Quaternion.identity, _stoneMat, castShadows: false);

            // Intact cracked golden medallion cap (shatters on Plunging Smash!).
            _plungeIntactCap = new GameObject("Cracked Golden Seal Cap").transform;
            _plungeIntactCap.SetParent(_plungeRoot, false);
            CreateVisualPiece(PrimitiveType.Cylinder, "Medallion Slab", _plungeIntactCap, new Vector3(0f, 0.11f, 0f),
                new Vector3(2.30f, 0.07f, 2.30f), Quaternion.identity, _bronzeMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cylinder, "Brass Crest", _plungeIntactCap, new Vector3(0f, 0.16f, 0f),
                new Vector3(1.10f, 0.04f, 1.10f), Quaternion.identity, _brassMat, castShadows: false);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 45f + 22f;
                CreateVisualPiece(PrimitiveType.Cube, $"Floor Crack {i + 1}", _plungeIntactCap,
                    new Vector3(0f, 0.19f, 0f), new Vector3(2.15f, 0.03f, 0.09f), Quaternion.Euler(0f, angle, 0f), _goldGlowMat, castShadows: false);
            }

            // Glowing revealed core underneath after shattering.
            _plungeRevealedCore = CreateVisualPiece(PrimitiveType.Cylinder, "Revealed Core", _plungeRoot, new Vector3(0f, 0.08f, 0f),
                new Vector3(1.85f, 0.03f, 1.85f), Quaternion.identity, _goldGlowMat, castShadows: false);
            _plungeRevealedCore.gameObject.SetActive(false);

            AddLocalGlow(_plungeRoot, "Plunge Seal Glow", new Vector3(0f, 0.9f, 0f), new Color(1.30f, 0.86f, 0.32f), 6.2f);
        }

        internal void OnPlungeSealHit(in HitInfo hit, Vector3 hitPos)
        {
            if (_state == null)
            {
                return;
            }

            bool isPlunge = hit.Kind == AttackKind.AerialHeavy;
            PlungeSealOutcome outcome = _state.RegisterPlungeSealHit(isPlunge);
            switch (outcome.Kind)
            {
                case PlungeSealKind.WrongAttack:
                    _plungeBounce = 1f;
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.78f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: hitPos);
                    FloatingText.Spawn(hitPos + Vector3.up * 1.1f, "Jump + Heavy (Space+K / A+Y)!", DeflectTint);
                    EmitShardBurst(hitPos + Vector3.up * 0.25f, WarmGold, DeepAmber, 8, 4.2f);
                    break;

                case PlungeSealKind.Shattered:
                    if (_plungeIntactCap != null)
                    {
                        _plungeIntactCap.gameObject.SetActive(false);
                    }

                    if (_plungeRevealedCore != null)
                    {
                        _plungeRevealedCore.gameObject.SetActive(true);
                    }

                    CombatImpactVfx.SpawnGuardBreak(hitPos + Vector3.up * 0.2f, Vector3.up, playAudio: true);
                    SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: hitPos);
                    EmitShardBurst(hitPos + Vector3.up * 0.4f, BrightIvoryGold, DeepAmber, 32, 8.5f);
                    FloatingText.Spawn(hitPos + Vector3.up * 1.45f, "PLUNGING SMASH!", WarmGold);
                    AwardExp(outcome.ExpAwarded, hitPos + Vector3.up * 1.0f);
                    break;
            }
        }

        // ---- Trial 3: Planted Echo Mastery ------------------------------------------------------------------------

        void BuildPlantedEchoTrial()
        {
            _echoRoot = new GameObject("Trial 3 - Planted Echo Mastery").transform;
            _echoRoot.SetParent(transform, false);
            _echoRoot.position = Vector3.zero;

            _sealIdleMat = CreateGlowMaterial("HarmonicSealIdle", WarmGold, 1.35f, 0.88f);
            _sealActiveMat = CreateGlowMaterial("HarmonicSealActive", EchoViolet, 2.50f, 0.96f);

            // Free Echo Spring beside the two Harmonic Practice Seals.
            var springRoot = new GameObject("Free Echo Spring").transform;
            springRoot.SetParent(_echoRoot, false);
            springRoot.position = ExpandedMechanicsTrialsState.EchoSpringPosition;

            _springRing = CreateGroundRing("Echo Spring Ring", springRoot, Vector3.zero, 1.15f, 0.065f, EchoCyan, 0.85f);
            CreateVisualPiece(PrimitiveType.Cylinder, "Spring Basin", springRoot, new Vector3(0f, 0.14f, 0f),
                new Vector3(1.10f, 0.14f, 1.10f), Quaternion.identity, _stoneMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cylinder, "Spring Pool", springRoot, new Vector3(0f, 0.29f, 0f),
                new Vector3(0.84f, 0.02f, 0.84f), Quaternion.identity, _cyanGlowMat, castShadows: false);
            _springCrystal = CreateVisualPiece(PrimitiveType.Cube, "Spring Crystal", springRoot, new Vector3(0f, 0.95f, 0f),
                new Vector3(0.24f, 0.42f, 0.24f), Quaternion.Euler(45f, 45f, 0f), _cyanGlowMat, castShadows: false);
            AddLocalGlow(springRoot, "Echo Spring Glow", new Vector3(0f, 1.1f, 0f), new Color(0.58f, 0.88f, 1.40f), 5.8f);

            // Two Harmonic Practice Seals spaced 6.5 m apart across the wide Village plaza.
            Vector3[] sealPositions =
            {
                ExpandedMechanicsTrialsState.EchoSealAPosition,
                ExpandedMechanicsTrialsState.EchoSealBPosition,
            };

            for (int i = 0; i < 2; i++)
            {
                string label = i == 0 ? "Harmonic Practice Seal A" : "Harmonic Practice Seal B";
                var sealGo = new GameObject(label);
                sealGo.transform.SetParent(_echoRoot, false);
                sealGo.transform.position = sealPositions[i];

                var col = sealGo.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.0f, 0f);
                col.size = new Vector3(1.30f, 1.90f, 1.30f);

                var target = sealGo.AddComponent<HarmonicSealTarget>();
                target.Bind(this, i);
                _sealTargets[i] = target;

                _sealRings[i] = CreateGroundRing($"Seal Ring {(i == 0 ? "A" : "B")}", sealGo.transform, Vector3.zero, 1.15f, 0.075f, WarmGold, 0.85f);

                CreateVisualPiece(PrimitiveType.Cylinder, "Pedestal Base", sealGo.transform, new Vector3(0f, 0.14f, 0f),
                    new Vector3(0.86f, 0.14f, 0.86f), Quaternion.identity, _stoneMat, castShadows: false);
                CreateVisualPiece(PrimitiveType.Cube, "Tuning Fork Left", sealGo.transform, new Vector3(-0.24f, 0.96f, 0f),
                    new Vector3(0.10f, 1.48f, 0.14f), Quaternion.identity, _brassMat, castShadows: true);
                CreateVisualPiece(PrimitiveType.Cube, "Tuning Fork Right", sealGo.transform, new Vector3(0.24f, 0.96f, 0f),
                    new Vector3(0.10f, 1.48f, 0.14f), Quaternion.identity, _brassMat, castShadows: true);
                CreateVisualPiece(PrimitiveType.Cube, "Tuning Crossbar", sealGo.transform, new Vector3(0f, 0.34f, 0f),
                    new Vector3(0.60f, 0.12f, 0.16f), Quaternion.identity, _brassMat, castShadows: false);

                _sealCores[i] = CreateVisualPiece(PrimitiveType.Cube, "Resonant Core", sealGo.transform, new Vector3(0f, 1.15f, 0f),
                    new Vector3(0.26f, 0.44f, 0.26f), Quaternion.Euler(45f, 45f, 0f), _sealIdleMat, castShadows: false);
                AddLocalGlow(sealGo.transform, $"Seal {(i == 0 ? "A" : "B")} Glow", new Vector3(0f, 1.25f, 0f), new Color(1.05f, 0.78f, 1.35f), 5.0f);
            }

            var tetherGo = new GameObject("Harmonic Seal Tether");
            tetherGo.transform.SetParent(_echoRoot, false);
            _sealTether = tetherGo.AddComponent<LineRenderer>();
            _sealTether.useWorldSpace = true;
            _sealTether.loop = false;
            _sealTether.positionCount = 2;
            _sealTether.SetPosition(0, ExpandedMechanicsTrialsState.EchoSealAPosition + Vector3.up * 0.08f);
            _sealTether.SetPosition(1, ExpandedMechanicsTrialsState.EchoSealBPosition + Vector3.up * 0.08f);
            _sealTether.sharedMaterial = _ringMaterial;
            _sealTether.shadowCastingMode = ShadowCastingMode.Off;
            _sealTether.receiveShadows = false;
            _sealTether.alignment = LineAlignment.View;
            _sealTether.startWidth = 0.055f;
            _sealTether.endWidth = 0.055f;
            ApplyLineColor(_sealTether, WarmGold, EchoViolet, 0.38f);
        }

        internal void OnHarmonicSealHit(int sealIndex, in HitInfo hit, Vector3 hitPos)
        {
            if (_state == null)
            {
                return;
            }

            bool isEast = sealIndex == 1;
            SoundPlayer.PlayCue(lib => isEast ? lib.BellEast : lib.BellWest, volume: 0.88f, pitchJitter: 0f, cooldown: 0.04f, worldPos: hitPos);
            EmitShardBurst(hitPos, hit.IsEcho ? EchoViolet : WarmGold, BrightIvoryGold, 12, 5.2f);

            EchoSealOutcome outcome = _state.RegisterSealHit(sealIndex, hit.IsEcho, hit.AttackerIndex);
            switch (outcome.Kind)
            {
                case EchoSealKind.SealLit:
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, hit.IsEcho ? "Echo Seal!" : "Resonating!", hit.IsEcho ? EchoViolet : WarmGold);
                    break;

                case EchoSealKind.NeedEchoOrPartner:
                    FloatingText.Spawn(hitPos + Vector3.up * 1.15f, "Plant Echo on one seal!", EchoViolet);
                    break;

                case EchoSealKind.HarmonyCompleted:
                    Vector3 mid = ExpandedMechanicsTrialsState.EchoCourtMidpoint;
                    SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.90f, pitchJitter: 0f, cooldown: 0.01f, worldPos: ExpandedMechanicsTrialsState.EchoSealAPosition);
                    SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.90f, pitchJitter: 0f, cooldown: 0.01f, worldPos: ExpandedMechanicsTrialsState.EchoSealBPosition);
                    SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.92f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: mid);

                    CombatImpactVfx.SpawnParry(ExpandedMechanicsTrialsState.EchoSealAPosition + Vector3.up * 1.15f, Vector3.up);
                    CombatImpactVfx.SpawnParry(ExpandedMechanicsTrialsState.EchoSealBPosition + Vector3.up * 1.15f, Vector3.up);
                    CheckpointRefugeVfx.SpawnRefuge(mid, flaskRefilled: true);
                    EmitShardBurst(mid + Vector3.up * 1.1f, EchoViolet, WarmGold, 32, 8.0f);

                    FloatingText.Spawn(mid + Vector3.up * 2.25f, "ECHO HARMONY!", EchoViolet);
                    AwardExp(outcome.ExpAwarded, mid + Vector3.up * 1.65f);

                    if (outcome.GrantBonusFlask && _joinManager != null && _joinManager.Players != null)
                    {
                        FlaskPickup.Spawn(mid, _joinManager.Players);
                    }

                    MarkAbilityLearned(PlayerAbility.PlantedEcho);
                    break;
            }
        }

        void TickEchoSpring(float dt)
        {
            if (_springPulseTimer > 0f)
            {
                _springPulseTimer = Mathf.Max(0f, _springPulseTimer - dt);
            }

            if (_joinManager == null || _joinManager.Players == null)
            {
                return;
            }

            Vector3 springPos = ExpandedMechanicsTrialsState.EchoSpringPosition;
            float radiusSq = ExpandedMechanicsTrialsState.EchoSpringRadius * ExpandedMechanicsTrialsState.EchoSpringRadius;
            IReadOnlyList<PlayerController> players = _joinManager.Players;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 delta = player.transform.position - springPos;
                delta.y = 0f;
                if (delta.sqrMagnitude > radiusSq)
                {
                    continue;
                }

                if (player.TryGetComponent(out EchoCaster caster) && caster.Charges != null && caster.Charges.Refill())
                {
                    _springPulseTimer = 0.75f;
                    SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.80f, pitchJitter: 0f, cooldown: 0.08f, worldPos: springPos);
                    FloatingText.Spawn(player.transform.position + Vector3.up * 2.65f, "+1 Echo", EchoCyan);
                    EmitShardBurst(springPos + Vector3.up * 0.9f, EchoCyan, EchoViolet, 14, 4.2f);
                }
            }
        }

        // ---- Trial 4: Echo Flask Healing Shrine -------------------------------------------------------------------

        void BuildEchoFlaskShrineTrial()
        {
            _shrineRoot = new GameObject("Trial 4 - Echo Flask Shrine").transform;
            _shrineRoot.SetParent(transform, false);
            _shrineRoot.position = ExpandedMechanicsTrialsState.FlaskShrinePosition;

            _shrineRing = CreateGroundRing("Flask Shrine Ring", _shrineRoot, Vector3.zero, 1.50f, 0.075f, FlaskEmerald, 0.85f);

            CreateVisualPiece(PrimitiveType.Cylinder, "Pedestal Step", _shrineRoot, new Vector3(0f, 0.09f, 0f),
                new Vector3(1.18f, 0.09f, 1.18f), Quaternion.identity, _stoneMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cylinder, "Pedestal Column", _shrineRoot, new Vector3(0f, 0.38f, 0f),
                new Vector3(0.68f, 0.28f, 0.68f), Quaternion.identity, _stoneMat, castShadows: true);
            CreateVisualPiece(PrimitiveType.Cylinder, "Pedestal Brass Rim", _shrineRoot, new Vector3(0f, 0.68f, 0f),
                new Vector3(0.78f, 0.05f, 0.78f), Quaternion.identity, _brassMat, castShadows: false);

            _shrineCrystal = new GameObject("Shrine Flask Crystal").transform;
            _shrineCrystal.SetParent(_shrineRoot, false);
            _shrineCrystal.localPosition = new Vector3(0f, 1.28f, 0f);
            CreateVisualPiece(PrimitiveType.Cube, "Emerald Core", _shrineCrystal, Vector3.zero,
                new Vector3(0.30f, 0.44f, 0.30f), Quaternion.Euler(22f, 45f, 22f), _emeraldGlowMat, castShadows: false);
            CreateVisualPiece(PrimitiveType.Cube, "Gold Crown", _shrineCrystal, new Vector3(0f, 0.26f, 0f),
                new Vector3(0.18f, 0.14f, 0.18f), Quaternion.Euler(0f, 45f, 0f), _goldGlowMat, castShadows: false);

            _shrineLight = AddLocalGlow(_shrineRoot, "Flask Shrine Glow", new Vector3(0f, 1.35f, 0f), new Color(0.58f, 1.35f, 0.88f), 7.0f);
        }

        void TickFlaskShrine(float dt, bool anyKeyboard, bool anyGamepad)
        {
            if (_joinManager == null || _joinManager.Players == null)
            {
                return;
            }

            Vector3 shrinePos = ExpandedMechanicsTrialsState.FlaskShrinePosition;
            float approachRadiusSq = ExpandedMechanicsTrialsState.FlaskShrineHintRadius * ExpandedMechanicsTrialsState.FlaskShrineHintRadius;
            float collectRadiusSq = ExpandedMechanicsTrialsState.FlaskShrineCollectRadius * ExpandedMechanicsTrialsState.FlaskShrineCollectRadius;
            IReadOnlyList<PlayerController> players = _joinManager.Players;

            bool anyoneNearShrine = false;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                int id = player.GetInstanceID();
                bool drinkingNow = player.IsDrinkingFlask;
                bool wasDrinking = _wasDrinkingFlask.TryGetValue(id, out bool prev) && prev;
                _wasDrinkingFlask[id] = drinkingNow;

                Vector3 delta = player.transform.position - shrinePos;
                delta.y = 0f;
                float distSq = delta.sqrMagnitude;
                if (distSq <= approachRadiusSq)
                {
                    anyoneNearShrine = true;
                }

                if (drinkingNow && !wasDrinking && distSq <= 36f)
                {
                    CheckpointRefugeVfx.SpawnFlaskRefill(player.transform.position);
                    FloatingText.Spawn(player.transform.position + Vector3.up * 2.55f, "ECHO FLASK!", FlaskEmerald);
                    if (!_state.IsCompleted(TrialKind.EchoFlaskShrine))
                    {
                        ClaimFlaskShrine(player, anyKeyboard, anyGamepad, spawnPickup: false);
                    }
                }

                if (!_state.IsCompleted(TrialKind.EchoFlaskShrine) && distSq <= collectRadiusSq)
                {
                    ClaimFlaskShrine(player, anyKeyboard, anyGamepad, spawnPickup: true);
                }
            }

            if (anyoneNearShrine)
            {
                if (!_shrineApproachHaloShown)
                {
                    _shrineApproachHaloShown = true;
                    _shrineAmbientHaloTimer = 3.2f;
                    CheckpointRefugeVfx.SpawnRefuge(shrinePos, flaskRefilled: true);
                }
                else
                {
                    _shrineAmbientHaloTimer -= dt;
                    if (_shrineAmbientHaloTimer <= 0f)
                    {
                        _shrineAmbientHaloTimer = 3.6f;
                        CheckpointRefugeVfx.SpawnFlaskRefill(shrinePos);
                    }
                }
            }
        }

        void ClaimFlaskShrine(PlayerController player, bool anyKeyboard, bool anyGamepad, bool spawnPickup)
        {
            ShrineVisitOutcome outcome = _state.RegisterShrineClaim(anyKeyboard, anyGamepad);
            if (outcome.Kind != ShrineVisitKind.Completed)
            {
                return;
            }

            Vector3 shrinePos = ExpandedMechanicsTrialsState.FlaskShrinePosition;
            if (_shrineCrystal != null)
            {
                _shrineCrystal.gameObject.SetActive(false);
            }

            CheckpointRefugeVfx.SpawnFlaskRefill(shrinePos);
            SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.06f, worldPos: shrinePos);
            EmitShardBurst(shrinePos + Vector3.up * 1.25f, FlaskEmerald, WarmGold, 22, 5.5f);

            if (spawnPickup && _joinManager != null && _joinManager.Players != null)
            {
                FlaskPickup.Spawn(shrinePos + Vector3.up * 0.25f, _joinManager.Players);
            }

            Vector3 textPos = player != null ? player.transform.position + Vector3.up * 2.55f : shrinePos + Vector3.up * 2.0f;
            FloatingText.Spawn(textPos, "ECHO FLASK!", FlaskEmerald);
            AwardExp(outcome.ExpAwarded, shrinePos + Vector3.up * 1.5f);
        }

        /// <summary>Public helper for PlayMode verification: triggers claiming the Echo Flask Shrine for <paramref name="player"/>.</summary>
        public void TriggerFlaskShrineClaim(PlayerController player)
        {
            bool pad = player != null && AwakeningDirector.UsesGamepad(player);
            ClaimFlaskShrine(player, !pad, pad, spawnPickup: true);
        }

        // ---- Animations & Editorial Caption -----------------------------------------------------------------------

        void AnimateStations(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * 2.8f);

            // Post-Dodge Health Orb Station
            if (_healOrbVisual != null)
            {
                float hBob = Mathf.Sin(_animTime * 3.0f) * 0.10f;
                _healOrbVisual.localPosition = new Vector3(0f, 1.15f + hBob, 0f);
                _healOrbVisual.localRotation = Quaternion.Euler(0f, _animTime * 75f, 0f);
            }

            if (_healStationRing != null)
            {
                ApplyLineColor(_healStationRing, FlaskEmerald, BrightIvoryGold, 0.72f + 0.22f * pulse);
            }

            if (_healStationLight != null)
            {
                _healStationLight.Glow = 0.90f + 0.18f * pulse;
            }

            // Trial 1: hovering Resonance Chime Banners
            for (int i = 0; i < _aerialTargets.Length; i++)
            {
                if (_aerialTargets[i] == null || !_aerialTargets[i].gameObject.activeSelf)
                {
                    continue;
                }

                float bob = Mathf.Sin(_animTime * 2.6f + i * Mathf.PI) * 0.08f;
                Vector3 pos = _aerialTargets[i].transform.position;
                pos.y = _aerialBaseY[i] + bob;
                _aerialTargets[i].transform.position = pos;

                if (_aerialWobble[i] > 0f)
                {
                    _aerialWobble[i] = Mathf.Max(0f, _aerialWobble[i] - dt * 3.5f);
                }

                if (_aerialVisuals[i] != null)
                {
                    float wobbleAngle = Mathf.Sin(_animTime * 34f) * _aerialWobble[i] * 16f;
                    _aerialVisuals[i].localRotation = Quaternion.Euler(wobbleAngle, _animTime * 45f + i * 90f, wobbleAngle * 0.5f);
                }
            }

            if (_aerialOuterRing != null)
            {
                bool done = _state.IsCompleted(TrialKind.AerialChimes);
                ApplyLineColor(_aerialOuterRing, done ? BrightIvoryGold : WarmGold, done ? AerialSkyGold : DeepAmber, done ? 0.52f : 0.65f + 0.25f * pulse);
                ApplyLineColor(_aerialInnerRing, BrightIvoryGold, WarmGold, done ? 0.35f : 0.45f + 0.20f * pulse);
            }

            // Trial 2: Ancient Practice Ward recoil + glowing shield cracks
            if (_wardRecoil > 0f)
            {
                _wardRecoil = Mathf.Max(0f, _wardRecoil - dt * 4.5f);
            }

            if (_wardShieldGroup != null && _wardShieldGroup.gameObject.activeSelf)
            {
                float shake = Mathf.Sin(_animTime * 42f) * _wardRecoil * 0.05f;
                _wardShieldGroup.localPosition = new Vector3(shake, 1.05f, 0.46f - _wardRecoil * 0.07f);
            }

            if (_wardCoreCrystal != null)
            {
                _wardCoreCrystal.localRotation = Quaternion.Euler(45f, _animTime * 55f, 0f);
            }

            if (_wardRing != null)
            {
                bool done = _state.IsCompleted(TrialKind.ChargedGuardBreak);
                ApplyLineColor(_wardRing, done ? BrightIvoryGold : WarmGold, done ? WarmGold : DeepAmber, done ? 0.48f : 0.65f + 0.25f * pulse);
            }

            // Trial 5: Dodge-Attack Bells
            float maxBellResonance = 0f;
            for (int i = 0; i < 2; i++)
            {
                float res = _state.DodgeBellResonance(i);
                maxBellResonance = Mathf.Max(maxBellResonance, res);
                if (_dodgeBellSwing[i] > 0f)
                {
                    _dodgeBellSwing[i] = Mathf.Max(0f, _dodgeBellSwing[i] - dt * 2.6f);
                }

                if (_dodgeBellBodies[i] != null)
                {
                    float sway = Mathf.Sin(_animTime * 18f) * _dodgeBellSwing[i] * 24f;
                    _dodgeBellBodies[i].localRotation = Quaternion.Euler(0f, 0f, sway);
                }

                if (_dodgeBellRings[i] != null)
                {
                    ApplyLineColor(_dodgeBellRings[i], Color.Lerp(WarmGold, AerialSkyGold, res), BrightIvoryGold, Mathf.Lerp(0.62f + 0.2f * pulse, 0.98f, res));
                }
            }

            if (_dodgeBellFlowLine != null)
            {
                ApplyLineColor(_dodgeBellFlowLine, Color.Lerp(WarmGold, AerialSkyGold, maxBellResonance), BrightIvoryGold, Mathf.Lerp(0.35f + 0.15f * pulse, 0.95f, maxBellResonance));
            }

            // Trial 6: Plunging Smash Ground Seal
            if (_plungeBounce > 0f)
            {
                _plungeBounce = Mathf.Max(0f, _plungeBounce - dt * 4f);
            }

            if (_plungeHaloRing != null)
            {
                bool done = _state.IsCompleted(TrialKind.PlungingSmashSeal);
                float h = done ? 0.25f : 0.45f + 0.45f * (0.5f + 0.5f * Mathf.Sin(_animTime * 3.4f));
                _plungeHaloRing.transform.localPosition = new Vector3(0f, h, 0f);
                ApplyLineColor(_plungeHaloRing, done ? BrightIvoryGold : DeepAmber, WarmGold, done ? 0.25f : 0.65f);
            }

            if (_plungeOuterRing != null)
            {
                bool done = _state.IsCompleted(TrialKind.PlungingSmashSeal);
                ApplyLineColor(_plungeOuterRing, done ? BrightIvoryGold : WarmGold, DeepAmber, done ? 0.50f : 0.72f + 0.2f * pulse);
            }

            // Trial 3: Free Echo Spring & Harmonic Practice Seals
            if (_springCrystal != null)
            {
                float sBob = Mathf.Sin(_animTime * 3.1f) * 0.07f;
                _springCrystal.localPosition = new Vector3(0f, 0.95f + sBob, 0f);
                _springCrystal.localRotation = Quaternion.Euler(45f, _animTime * 95f, 0f);
            }

            if (_springRing != null)
            {
                float boost = _springPulseTimer > 0f ? 1f : 0.65f + 0.25f * pulse;
                ApplyLineColor(_springRing, EchoCyan, EchoViolet, boost);
            }

            float maxResonance = 0f;
            for (int i = 0; i < 2; i++)
            {
                float resonance = _state.SealResonance(i);
                if (resonance > maxResonance)
                {
                    maxResonance = resonance;
                }

                if (_sealCores[i] != null)
                {
                    float speed = Mathf.Lerp(50f, 220f, resonance);
                    _sealCores[i].localRotation = Quaternion.Euler(45f, _animTime * speed + i * 75f, 0f);
                    float scale = Mathf.Lerp(1f, 1.28f, resonance);
                    _sealCores[i].localScale = new Vector3(0.26f * scale, 0.44f * scale, 0.26f * scale);
                    Renderer r = _sealCores[i].GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sharedMaterial = resonance > 0.05f ? _sealActiveMat : _sealIdleMat;
                    }
                }

                if (_sealRings[i] != null)
                {
                    Color ringStart = Color.Lerp(WarmGold, EchoViolet, resonance);
                    Color ringEnd = Color.Lerp(DeepAmber, BrightIvoryGold, resonance);
                    ApplyLineColor(_sealRings[i], ringStart, ringEnd, Mathf.Lerp(0.62f + 0.20f * pulse, 0.98f, resonance));
                }
            }

            if (_sealTether != null)
            {
                float tetherAlpha = Mathf.Lerp(0.30f + 0.14f * pulse, 0.95f, maxResonance);
                float tetherWidth = Mathf.Lerp(0.05f, 0.11f, maxResonance);
                _sealTether.startWidth = tetherWidth;
                _sealTether.endWidth = tetherWidth;
                ApplyLineColor(_sealTether, Color.Lerp(WarmGold, EchoViolet, maxResonance), Color.Lerp(EchoViolet, BrightIvoryGold, maxResonance), tetherAlpha);
            }

            // Trial 4: Echo Flask Shrine
            if (_shrineCrystal != null && _shrineCrystal.gameObject.activeSelf)
            {
                float fBob = Mathf.Sin(_animTime * 2.9f) * 0.09f;
                _shrineCrystal.localPosition = new Vector3(0f, 1.28f + fBob, 0f);
                _shrineCrystal.localRotation = Quaternion.Euler(0f, _animTime * 80f, 0f);
            }

            if (_shrineRing != null)
            {
                bool done = _state.IsCompleted(TrialKind.EchoFlaskShrine);
                ApplyLineColor(_shrineRing, FlaskEmerald, WarmGold, done ? 0.50f : 0.72f + 0.22f * pulse);
            }

            if (_shrineLight != null)
            {
                _shrineLight.Glow = 0.92f + 0.16f * pulse;
            }
        }

        void UpdateCaption(bool anyKeyboard, bool anyGamepad)
        {
            if (_caption == null)
            {
                return;
            }

            bool duelHintActive = _tutorialHint != null && !string.IsNullOrEmpty(_tutorialHint.Shown);
            bool bossVictoryActive = BossVictoryOverlay.Current != null && BossVictoryOverlay.Current.IsPlaying;
            bool suppress = GamePause.IsPaused || StageTravel.IsTravelling || _bossFightActive || bossVictoryActive || duelHintActive;

            string text;
            if (!suppress && _healCaptionTimer > 0f)
            {
                text = "Health Orb — emerald orbs restore lost HP (defeated foes drop them too)";
            }
            else
            {
                text = _state.EvaluateCaption(_livingPositions, anyKeyboard, anyGamepad, suppress);
            }

            if (_caption.Shown != text)
            {
                _caption.Show(text);
            }
        }

        // ---- Progression & AbilityGuide Helpers -------------------------------------------------------------------

        void AwardExp(int amount, Vector3 floatingPos)
        {
            if (amount <= 0)
            {
                return;
            }

            JourneyProgression.Current.AddMemory(amount);
            FloatingText.Spawn(floatingPos, $"+{amount} EXP", BrightIvoryGold);
        }

        void MarkAbilityLearned(PlayerAbility ability)
        {
            if (_abilityGuide == null && _joinManager != null)
            {
                _abilityGuide = _joinManager.GetComponentInChildren<AbilityGuide>(true);
            }

            _abilityGuide?.State?.MarkLearned(ability);
        }

        // ---- Shared Builders (Zero Colliders, Clean Disposal) -----------------------------------------------------

        void BuildCaption(Transform hudParent)
        {
            Transform parent = hudParent;
            if (parent == null)
            {
                _ownedCanvasGo = new GameObject("Expanded Trials Canvas");
                _ownedCanvasGo.transform.SetParent(transform, false);
                var canvas = _ownedCanvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 46;
                var scaler = _ownedCanvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                parent = _ownedCanvasGo.transform;
            }

            _caption = Caption.CreateRuntime(
                parent,
                CaptionObjectName,
                new Vector2(0.5f, 0f),
                new Vector2(0f, 118f),
                fontSize: 23);
        }

        void BuildSharedMaterials()
        {
            Shader spriteShader = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Transparent");

            _ringMaterial = new Material(spriteShader)
            {
                name = "ExpandedTrialRingMat",
                color = Color.white,
                hideFlags = HideFlags.DontSave,
            };
            _runtimeMaterials.Add(_ringMaterial);

            _goldGlowMat = CreateGlowMaterial("ExpandedTrialGoldGlow", WarmGold, 1.85f, 0.94f);
            _emeraldGlowMat = CreateGlowMaterial("ExpandedTrialEmeraldGlow", FlaskEmerald, 2.0f, 0.95f);
            _cyanGlowMat = CreateGlowMaterial("ExpandedTrialCyanGlow", EchoCyan, 1.9f, 0.92f);

            _stoneMat = CreateToonMaterial("ExpandedTrialStone", WeatheredStone, outline: true);
            _bronzeMat = CreateToonMaterial("ExpandedTrialBronze", BurnishedBronze, outline: true);
            _brassMat = CreateToonMaterial("ExpandedTrialBrass", AntiqueBrass, outline: true);
        }

        Material CreateGlowMaterial(string matName, Color color, float strength, float alpha)
        {
            Shader shader = Shader.Find("Echo/Glow")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader)
            {
                name = matName,
                hideFlags = HideFlags.DontSave,
            };
            SetMaterialColor(mat, new Color(color.r, color.g, color.b, alpha));
            if (mat.HasProperty("_Strength"))
            {
                mat.SetFloat("_Strength", strength);
            }

            if (mat.HasProperty("_Alpha"))
            {
                mat.SetFloat("_Alpha", alpha);
            }

            _runtimeMaterials.Add(mat);
            return mat;
        }

        Material CreateToonMaterial(string matName, Color albedo, bool outline)
        {
            Shader shader = Shader.Find("Echo/Toon")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            var mat = new Material(shader)
            {
                name = matName,
                hideFlags = HideFlags.DontSave,
            };

            if (mat.HasProperty("_Albedo"))
            {
                mat.SetColor("_Albedo", albedo);
                mat.SetFloat("_ShadowTint", 0.62f);
                mat.SetColor("_ShadowHue", new Color(0.76f, 0.70f, 0.92f, 1f));
                mat.SetFloat("_Threshold", 0.22f);
                mat.SetFloat("_UseShade", 0f);
                mat.SetFloat("_OutlineWidth", outline ? 0.004f : 0f);
                mat.SetColor("_OutlineColor", new Color(0.11f, 0.08f, 0.16f, 1f));
                mat.SetFloat("_RimStrength", 0.18f);
                mat.SetColor("_RimColor", new Color(1.0f, 0.92f, 0.68f, 1f));
                mat.SetShaderPassEnabled("SRPDefaultUnlit", outline);
            }
            else
            {
                SetMaterialColor(mat, albedo);
            }

            _runtimeMaterials.Add(mat);
            return mat;
        }

        static void SetMaterialColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }
        }

        void BuildBurstParticles()
        {
            var go = new GameObject("Trial Shard Burst");
            go.transform.SetParent(transform, false);
            _burstParticles = go.AddComponent<ParticleSystem>();
            _burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _burstParticles.main;
            main.loop = true;
            main.duration = 1f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.75f;
            main.maxParticles = 160;
            main.startLifetime = 0.55f;
            main.startSpeed = 0f;
            main.startSize = 0.16f;

            ParticleSystem.EmissionModule emission = _burstParticles.emission;
            emission.enabled = false;

            ParticleSystem.ColorOverLifetimeModule col = _burstParticles.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;

            ParticleSystem.SizeOverLifetimeModule size = _burstParticles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0.12f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _ringMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _burstParticles.Play();
        }

        void EmitShardBurst(Vector3 center, Color colorA, Color colorB, int count, float speed)
        {
            if (_burstParticles == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float lift = UnityEngine.Random.Range(0.25f, 0.95f);
                Vector3 dir = new Vector3(Mathf.Cos(theta), lift, Mathf.Sin(theta)).normalized;
                _burstParams.position = center;
                _burstParams.velocity = dir * (speed * UnityEngine.Random.Range(0.55f, 1.15f));
                _burstParams.startLifetime = UnityEngine.Random.Range(0.32f, 0.65f);
                _burstParams.startSize = UnityEngine.Random.Range(0.10f, 0.22f);
                _burstParams.startColor = Color.Lerp(colorA, colorB, UnityEngine.Random.value);
                _burstParticles.Emit(_burstParams, 1);
            }
        }

        LineRenderer CreateGroundRing(string ringName, Transform parent, Vector3 localCenter, float radius, float width, Color color, float alpha)
        {
            var go = new GameObject(ringName);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = RingSegments;
            line.sharedMaterial = _ringMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 2;
            line.startWidth = width;
            line.endWidth = width;

            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * step;
                line.SetPosition(i, new Vector3(
                    localCenter.x + Mathf.Sin(angle) * radius,
                    localCenter.y + 0.05f,
                    localCenter.z + Mathf.Cos(angle) * radius));
            }

            ApplyLineColor(line, color, color, alpha);
            return line;
        }

        void ApplyLineColor(LineRenderer line, Color start, Color end, float alpha)
        {
            if (line == null)
            {
                return;
            }

            float a = Mathf.Clamp01(alpha);
            _colorKeys[0] = new GradientColorKey(start, 0f);
            _colorKeys[1] = new GradientColorKey(end, 1f);
            _alphaKeys[0] = new GradientAlphaKey(a, 0f);
            _alphaKeys[1] = new GradientAlphaKey(a, 1f);
            _lineGradient.SetKeys(_colorKeys, _alphaKeys);
            line.colorGradient = _lineGradient;
        }

        static Transform CreateVisualPiece(
            PrimitiveType primitive,
            string pieceName,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material material,
            bool castShadows)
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
                DestroySafe(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = castShadows;
            }

            return go.transform;
        }

        static SmallLight AddLocalGlow(Transform parent, string lightName, Vector3 localPos, Color color, float reach)
        {
            var go = new GameObject(lightName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var lamp = go.AddComponent<SmallLight>();
            lamp.SetColor(color);
            lamp.SetReach(reach);
            return lamp;
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        // ---- Nested IHittable Target Adapters ---------------------------------------------------------------------

        sealed class AerialChimeTarget : MonoBehaviour, IHittable
        {
            ExpandedMechanicsTrials _owner;
            int _index;

            public bool IsFoe => false;

            public void Bind(ExpandedMechanicsTrials owner, int index)
            {
                _owner = owner;
                _index = index;
            }

            public bool ReceiveHit(in HitInfo hit)
            {
                _owner?.OnAerialCrystalHit(_index, hit, transform.position);
                return false;
            }
        }

        sealed class PracticeWardTarget : MonoBehaviour, IHittable
        {
            ExpandedMechanicsTrials _owner;

            public bool IsFoe => false;

            public void Bind(ExpandedMechanicsTrials owner)
            {
                _owner = owner;
            }

            public bool ReceiveHit(in HitInfo hit)
            {
                _owner?.OnPracticeWardHit(hit, transform.position + Vector3.up * 1.05f);
                return false;
            }
        }

        sealed class HarmonicSealTarget : MonoBehaviour, IHittable
        {
            ExpandedMechanicsTrials _owner;
            int _sealIndex;

            public bool IsFoe => false;

            public void Bind(ExpandedMechanicsTrials owner, int sealIndex)
            {
                _owner = owner;
                _sealIndex = sealIndex;
            }

            public bool ReceiveHit(in HitInfo hit)
            {
                _owner?.OnHarmonicSealHit(_sealIndex, hit, transform.position + Vector3.up * 1.15f);
                return false;
            }
        }

        sealed class DodgeBellTarget : MonoBehaviour, IHittable
        {
            ExpandedMechanicsTrials _owner;
            int _bellIndex;

            public bool IsFoe => false;

            public void Bind(ExpandedMechanicsTrials owner, int bellIndex)
            {
                _owner = owner;
                _bellIndex = bellIndex;
            }

            public bool ReceiveHit(in HitInfo hit)
            {
                _owner?.OnDodgeBellHit(_bellIndex, hit, transform.position + Vector3.up * 1.15f);
                return false;
            }
        }

        sealed class PlungeSealTarget : MonoBehaviour, IHittable
        {
            ExpandedMechanicsTrials _owner;

            public bool IsFoe => false;

            public void Bind(ExpandedMechanicsTrials owner)
            {
                _owner = owner;
            }

            public bool ReceiveHit(in HitInfo hit)
            {
                _owner?.OnPlungeSealHit(hit, transform.position);
                return false;
            }
        }
    }
}
