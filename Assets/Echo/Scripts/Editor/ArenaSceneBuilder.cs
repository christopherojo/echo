using System.Collections.Generic;
using System.IO;
using Echo.Arena;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the placeholder arena scene, player prefab and default configs so their contents are reviewable
    /// in code and reproducible. Existing config assets are kept, so tuning done in the inspector survives a rebuild.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.ArenaSceneBuilder.Build
    /// </summary>
    public static class ArenaSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Arena.unity";
        public const string PlayerPrefabPath = "Assets/Echo/Prefabs/Player.prefab";
        public const string MovementConfigPath = "Assets/Echo/Config/PlayerMovement.asset";
        public const string PartyConfigPath = "Assets/Echo/Config/Party.asset";
        public const string ComboConfigPath = "Assets/Echo/Config/SwordAttacks.asset";
        public const string VitalsConfigPath = "Assets/Echo/Config/PlayerVitals.asset";
        public const string EchoConfigPath = "Assets/Echo/Config/PlantedEcho.asset";
        public const string EchoGhostPrefabPath = "Assets/Echo/Prefabs/EchoGhost.prefab";
        public const string LungerConfigPath = "Assets/Echo/Config/Lunger.asset";
        public const string SpitterConfigPath = "Assets/Echo/Config/Spitter.asset";
        public const string LungerPrefabPath = "Assets/Echo/Prefabs/Lunger.prefab";
        public const string SpitterPrefabPath = "Assets/Echo/Prefabs/Spitter.prefab";
        public const string BossConfigPath = "Assets/Echo/Config/Bulwark.asset";
        public const string WaveConfigPath = "Assets/Echo/Config/Waves.asset";
        public const string BossPrefabPath = "Assets/Echo/Prefabs/Bulwark.prefab";
        public const string CrabConfigPath = "Assets/Echo/Config/QuayCrab.asset";
        public const string CrabPrefabPath = "Assets/Echo/Prefabs/QuayCrab.prefab";
        public static readonly Vector3 StartPadPosition = new Vector3(0f, 0.02f, 6f);
        public const string ControlsPath = "Assets/Echo/Input/EchoControls.inputactions";
        public const string GroundName = "Ground";

        const string MaterialsFolder = "Assets/Echo/Materials";
        const float ArenaSize = 40f;
        const float WallHeight = 3f;

        // Fixed elevated three-quarter view (D4 in docs/DECISIONS.md).
        // Distances and framing come from PartyConfig via SharedCameraRig, so they can be tuned live.
        const float CameraPitch = 50f;
        const float CameraFieldOfView = 40f;

        // Character dimensions (m).
        const float PlayerHeight = 1.8f;
        const float PlayerRadius = 0.4f;

        [MenuItem("Echo/Build Arena Scene")]
        public static void Build()
        {
            // Import the character model and its animations before anything holds asset references.
            CharacterBuilder.Build();
            EnemyCharacterBuilder.Build();

            // Create the scene first: NewScene unloads unused assets, which would invalidate references loaded earlier.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SharedAssets assets = LoadSharedAssets();
            var waves = LoadOrCreateAsset<WaveConfig>(WaveConfigPath);
            Material dummyMaterial = LoadOrCreateMaterial("Dummy", new Color(0.78f, 0.62f, 0.42f));

            CreateArena(assets.Ground, assets.Obstacle);
            CreateTrainingDummy("Training Dummy A", new Vector3(-2.5f, 0f, -6f), dummyMaterial);
            CreateTrainingDummy("Training Dummy B", new Vector3(2.5f, 0f, -6f), dummyMaterial);
            (PlayerJoinManager joinManager, GameObject hud) = CreatePartyCameraAndHud(assets, new Vector3(0f, 0.05f, 0f));

            var encounter = new GameObject("Wave Arena").transform;
            GameObject pad = CreateVisual(PrimitiveType.Cylinder, "Start Circle", encounter, assets.StartCircle);
            pad.transform.position = StartPadPosition;
            pad.transform.localScale = new Vector3(waves.StartPadRadius * 2f, 0.02f, waves.StartPadRadius * 2f);
            Vector3[] spawnPositions =
            {
                new Vector3(-14f, 0.05f, 14f), new Vector3(14f, 0.05f, 14f), new Vector3(0f, 0.05f, 17f),
                new Vector3(-16f, 0.05f, 4f), new Vector3(16f, 0.05f, 4f), new Vector3(-7f, 0.05f, 17f),
                new Vector3(7f, 0.05f, 17f),
            };
            WaveArena arena = CreateEncounter(encounter.gameObject, waves, joinManager, assets, pad.transform, spawnPositions,
                new Vector3(0f, 0.05f, 15f), null);
            AddArenaHud(hud, new[] { arena }, showStartPrompt: true);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterBuildScenes();
            AssetDatabase.SaveAssets();

            Debug.Log($"[Echo] Arena scene written to {ScenePath}");
        }

        /// <summary>
        /// Loads (or creates) the shared configs, materials and prefabs. Call after creating the new scene: NewScene unloads
        /// unused assets, which would invalidate references loaded earlier.
        /// </summary>
        /// <param name="rebuildPrefabs">
        /// True (the arena builder, which owns them): regenerate the shared player and enemy prefabs. False: load the saved
        /// ones and only build a missing one, so a scene builder leaves them untouched (Unity re-saves some with new
        /// internal IDs even when nothing changed).
        /// </param>
        internal static SharedAssets LoadSharedAssets(bool rebuildPrefabs = true)
        {
            var movement = LoadOrCreateAsset<MovementConfig>(MovementConfigPath);
            var combo = LoadOrCreateAsset<ComboConfig>(ComboConfigPath);
            var vitals = LoadOrCreateAsset<PlayerVitalsConfig>(VitalsConfigPath);
            var echo = LoadOrCreateAsset<EchoConfig>(EchoConfigPath);
            var lungerConfig = LoadOrCreateAsset<MeleeEnemyConfig>(LungerConfigPath);
            var spitterConfig = LoadOrCreateAsset<RangedEnemyConfig>(SpitterConfigPath, made =>
            {
                made.FlankDashBonus = 1.5f;
            });
            var bossConfig = LoadOrCreateAsset<BossConfig>(BossConfigPath);
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null)
            {
                throw new FileNotFoundException($"Input actions not found at {ControlsPath}");
            }

            Material healthBack = LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material healthFill = LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            Material danger = LoadOrCreateMaterial("Danger", new Color(0.95f, 0.2f, 0.15f));
            return new SharedAssets
            {
                Party = LoadOrCreateAsset<PartyConfig>(PartyConfigPath),
                Controls = controls,
                PlantedEcho = echo,
                PlayerPrefab = Saved<PlayerController>(PlayerPrefabPath, rebuildPrefabs)
                    ?? BuildPlayerPrefab(movement, combo, vitals, echo, LoadOrCreateMaterial("Player", Color.white)),
                LungerPrefab = Saved<Enemy>(LungerPrefabPath, rebuildPrefabs)
                    ?? BuildLungerPrefab(lungerConfig, LoadOrCreateMaterial("Lunger", new Color(0.82f, 0.32f, 0.26f)), healthBack, healthFill),
                SpitterPrefab = Saved<Enemy>(SpitterPrefabPath, rebuildPrefabs)
                    ?? BuildSpitterPrefab(spitterConfig, LoadOrCreateMaterial("Spitter", new Color(0.52f, 0.34f, 0.78f)), healthBack, healthFill),
                BossPrefab = Saved<Enemy>(BossPrefabPath, rebuildPrefabs)
                    ?? BuildBossPrefab(bossConfig, LoadOrCreateMaterial("Bulwark", new Color(0.38f, 0.42f, 0.5f)), healthBack, healthFill),
                CrabPrefab = Saved<Enemy>(CrabPrefabPath, rebuildPrefabs) ?? BuildCrabPrefab(healthBack, healthFill),
                Ground = LoadOrCreateMaterial("Ground", new Color(0.72f, 0.72f, 0.7f)),
                Obstacle = LoadOrCreateMaterial("Obstacle", new Color(0.42f, 0.47f, 0.55f)),
                StartCircle = LoadOrCreateMaterial("StartCircle", new Color(0.35f, 0.85f, 1f)),
                Danger = danger,
            };
        }

        /// <summary>Light, shared camera rig, party spawn point and join manager, and the HUD canvas.</summary>
        internal static (PlayerJoinManager joinManager, GameObject hud) CreatePartyCameraAndHud(SharedAssets assets, Vector3 spawnPosition)
        {
            CreateLight();
            (Transform mainCamera, CinemachineTargetGroup targetGroup) = CreateCameraRig(assets.Party, spawnPosition);
            Transform spawnPoint = new GameObject("Player Spawn").transform;
            spawnPoint.position = spawnPosition;
            PlayerJoinManager joinManager = CreateJoinManager(assets.PlayerPrefab, assets.Controls, assets.Party, spawnPoint, targetGroup, mainCamera);
            GameObject hud = CreateHud(joinManager, mainCamera.GetComponent<Camera>(), assets.Party);

            var pause = new GameObject("Pause Menu").AddComponent<Echo.Menus.PauseMenu>();
            var serializedPause = new SerializedObject(pause);
            serializedPause.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serializedPause.ApplyModifiedPropertiesWithoutUndo();
            return (joinManager, hud);
        }

        /// <summary>
        /// Build scenes: the title screen first (what the Windows build starts in), then Awakening (the campaign's first
        /// scene), the War Front it leads to, the arena and the training ground. Level 01 is no longer built; its scene stays as a test setup.
        /// </summary>
        internal static void RegisterBuildScenes()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(MenuSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AwakeningSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(AwakeningSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(WarFrontSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(WarFrontSceneBuilder.ScenePath, true));
            }

            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TrainingSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(TrainingSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TideLockSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(TideLockSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HighmarchSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(HighmarchSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SaltPansSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(SaltPansSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BuriedPassSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(BuriedPassSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AshforgeSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(AshforgeSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FenlightSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(FenlightSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GreenwoodSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(GreenwoodSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LostValleySceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(LostValleySceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OldCapitalSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(OldCapitalSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LastSpanSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(LastSpanSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MusterGroundSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(MusterGroundSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FenFerrySceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(FenFerrySceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TangledMileSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(TangledMileSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CombatArenaSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(CombatArenaSceneBuilder.ScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TrainingGroundSceneBuilder.ScenePath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(TrainingGroundSceneBuilder.ScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static PlayerController BuildPlayerPrefab(MovementConfig movement, ComboConfig combo, PlayerVitalsConfig vitals, EchoConfig echo, Material material)
        {
            var root = new GameObject("Player");
            var characterController = root.AddComponent<CharacterController>();
            characterController.height = PlayerHeight;
            characterController.radius = PlayerRadius;
            characterController.center = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            characterController.stepOffset = 0.3f;
            characterController.slopeLimit = 45f;
            characterController.skinWidth = 0.04f;
            // Default 1 mm would drop the small per-frame ground-stick move at high frame rates and flicker isGrounded.
            characterController.minMoveDistance = 0f;

            // Visual pivot at mid-height so the placeholder roll tumbles around the body's centre.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = new Vector3(0f, PlayerHeight * 0.5f, 0f);

            // The echo guard model (D27) when it has been exported from Blender; otherwise the capsule placeholder.
            GameObject model = CharacterBuilder.LoadModel();
            RuntimeAnimatorController animatorController = CharacterBuilder.LoadController();
            Animator animator = null;
            if (model != null && animatorController != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.name = "Echo Guard";
                instance.transform.SetParent(visual, false);
                instance.transform.localPosition = new Vector3(0f, -PlayerHeight * 0.5f, 0f);
                // The model is exported facing -Z (Blender's +Y); turn it to face the player's forward.
                instance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                animator = instance.GetComponent<Animator>();
                animator.runtimeAnimatorController = animatorController;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            else
            {
                GameObject body = CreateVisual(PrimitiveType.Capsule, "Body", visual, material);
                body.transform.localPosition = Vector3.zero;
                body.transform.localScale = new Vector3(PlayerRadius * 2f, PlayerHeight * 0.5f, PlayerRadius * 2f);

                // Shows which way the character faces until there is a real model.
                GameObject facing = CreateVisual(PrimitiveType.Cube, "Facing", visual, material);
                facing.transform.localPosition = new Vector3(0f, PlayerHeight * 0.22f, PlayerRadius);
                facing.transform.localScale = new Vector3(0.3f, 0.2f, 0.35f);
            }

            // Sword pivot at the right hand; PlayerCombat swings its yaw. The placeholder blade shows the swing when
            // there is no model (the model's own sword is animated by its clips).
            var swordPivot = new GameObject("Sword Pivot").transform;
            swordPivot.SetParent(visual, false);
            swordPivot.localPosition = new Vector3(PlayerRadius * 0.9f, 0.1f, 0.1f);
            if (animator == null)
            {
                GameObject blade = CreateVisual(PrimitiveType.Cube, "Blade", swordPivot, material);
                blade.transform.localPosition = new Vector3(0f, 0f, 0.6f);
                blade.transform.localScale = new Vector3(0.08f, 0.05f, 1.1f);
            }

            var controller = root.AddComponent<PlayerController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("_config").objectReferenceValue = movement;
            serialized.FindProperty("_vitals").objectReferenceValue = vitals;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = DebrisMaterial();
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (animator != null)
            {
                var driver = root.AddComponent<PlayerAnimator>();
                var serializedDriver = new SerializedObject(driver);
                serializedDriver.FindProperty("_animator").objectReferenceValue = animator;
                serializedDriver.ApplyModifiedPropertiesWithoutUndo();
            }

            MeshFilter swordMesh = FindWeapon(animator != null ? animator.transform : null, "Greatsword");
            if (swordMesh != null)
            {
                AddSwordTrail(root, swordMesh, TrailMaterial(CharacterBuilder.MaterialsFolder + "/SwordTrail.mat"));
            }

            AddPlayerRing(root.transform);

            var combat = root.AddComponent<PlayerCombat>();
            var serializedCombat = new SerializedObject(combat);
            serializedCombat.FindProperty("_config").objectReferenceValue = combo;
            serializedCombat.FindProperty("_swordPivot").objectReferenceValue = swordPivot;
            serializedCombat.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder(Path.GetDirectoryName(PlayerPrefabPath));
            var caster = root.AddComponent<EchoCaster>();
            var serializedCaster = new SerializedObject(caster);
            serializedCaster.FindProperty("_config").objectReferenceValue = echo;
            serializedCaster.FindProperty("_visual").objectReferenceValue = visual;
            serializedCaster.FindProperty("_ghostPrefab").objectReferenceValue = BuildEchoGhostPrefab(visual);
            serializedCaster.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PlayerController>();
        }

        /// <summary>
        /// The ring of light each player stands in, as in the gameplay mockups. It tells two hooded guards apart from any
        /// angle. PlayerController gives it the player's colour along with the rest of the echo light.
        /// </summary>
        static void AddPlayerRing(Transform root)
        {
            var glow = AssetDatabase.LoadAssetAtPath<Material>(CharacterBuilder.MaterialsFolder + "/EG_echo.mat");
            if (glow == null)
            {
                return;
            }

            // A wider dark ring underneath keeps the amber one readable on pale stone and brass.
            Material edge = GlowMaterial("PlayerRingEdge", Color.white, 0.6f);
            edge.SetFloat("_Shade", 0.12f);
            Ring("Player Ring Edge", edge, 0.03f, 0.1f);
            Ring("Player Ring", glow, 0.04f, 0.045f);

            void Ring(string name, Material material, float height, float width)
            {
                LineRenderer ring = MillToSaltcoastBuilder.Ring(name, root, material);
                ring.transform.localPosition = Vector3.up * height;
                ring.widthMultiplier = width;
                ring.positionCount = 40;
                for (int i = 0; i < ring.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2f / ring.positionCount;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.55f);
                }
            }
        }

        /// <summary>
        /// The planted echo's body: a copy of the player's visual, all in the translucent glow material, posed by
        /// <see cref="EchoGhost"/> instead of an Animator.
        /// </summary>
        static EchoGhost BuildEchoGhostPrefab(Transform playerVisual)
        {
            var root = new GameObject("Echo Ghost");
            Transform visual = Object.Instantiate(playerVisual, root.transform, false);
            visual.name = playerVisual.name;
            foreach (Animator animator in visual.GetComponentsInChildren<Animator>())
            {
                Object.DestroyImmediate(animator);
            }

            MakeGhostly(visual);
            foreach (SkinnedMeshRenderer skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.updateWhenOffscreen = true;
            }

            var ghost = root.AddComponent<EchoGhost>();
            var serialized = new SerializedObject(ghost);
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, EchoGhostPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<EchoGhost>();
        }

        /// <summary>Puts everything under <paramref name="model"/> in the translucent afterimage material, without shadows.</summary>
        static void MakeGhostly(Transform model)
        {
            Material ghostMaterial = AfterimageMaterial();
            foreach (Renderer ghostRenderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = new Material[ghostRenderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = ghostMaterial;
                }

                ghostRenderer.sharedMaterials = materials;
                ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>The model's weapon mesh, or null for a placeholder.</summary>
        static MeshFilter FindWeapon(Transform model, string name)
        {
            if (model == null)
            {
                return null;
            }

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name.StartsWith(name))
                {
                    return filter;
                }
            }

            return null;
        }

        /// <summary>
        /// Swing trail from a third of the way up the blade to its tip. The tip is the end of the sword's long axis
        /// farther from the hand holding it.
        /// </summary>
        static void AddSwordTrail(GameObject root, MeshFilter sword, Material material)
        {
            Bounds bounds = sword.sharedMesh.bounds;
            Vector3 size = bounds.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            Vector3 half = Vector3.zero;
            half[axis] = size[axis] * 0.5f;
            Vector3 hand = sword.transform.InverseTransformPoint(sword.transform.parent.position);
            Vector3 tip = bounds.center + half;
            Vector3 grip = bounds.center - half;
            if ((grip - hand).sqrMagnitude > (tip - hand).sqrMagnitude)
            {
                (tip, grip) = (grip, tip);
            }

            var trail = root.AddComponent<SwordTrail>();
            var serialized = new SerializedObject(trail);
            serialized.FindProperty("_sword").objectReferenceValue = sword.transform;
            serialized.FindProperty("_basePoint").vector3Value = Vector3.Lerp(grip, tip, 0.35f);
            serialized.FindProperty("_tipPoint").vector3Value = tip;
            serialized.FindProperty("_material").objectReferenceValue = material;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>An enemy's strikes leave a red-violet ribbon, so the arc of the swing reads.</summary>
        internal static void AddEnemyTrail(GameObject root, Transform visual, string weapon)
        {
            MeshFilter blade = FindWeapon(visual, weapon);
            if (blade == null)
            {
                return;
            }

            Material material = TrailMaterial(EnemyCharacterBuilder.Root + "/EnemyTrail.mat");
            material.SetColor("_BaseColor", new Color(1f, 0.32f, 0.5f));
            EditorUtility.SetDirty(material);
            AddSwordTrail(root, blade, material);
        }

        static Material TrailMaterial(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Echo/Trail"));
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>The gold of "parry now": the glint on a blade about to land, and the lesson's chevrons.</summary>
        internal static Material ParryGlintMaterial() => GlowMaterial("ParryGlint", new Color(1f, 0.74f, 0.22f), 1f);

        /// <summary>Unlit, see-through light: the star, the laser and its aim line. Colour and strength are set again on every build.</summary>
        internal static Material GlowMaterial(string name, Color color, float alpha)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(MaterialsFolder);
                material = new Material(Shader.Find("Echo/Glow"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Strength", 2f);
            material.SetFloat("_Alpha", alpha);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>White toon with vertex colour: chips and shards take each burst's own colours.</summary>
        internal static Material DebrisMaterial()
        {
            string path = $"{MaterialsFolder}/Debris.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(MaterialsFolder);
                material = new Material(Shader.Find("Echo/Toon"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_Albedo", Color.white);
            material.SetFloat("_UseShade", 1f);
            material.SetFloat("_ShadowTint", 0.62f);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static TrainingDummy CreateTrainingDummy(string name, Vector3 position, Material material)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var collider = root.AddComponent<CapsuleCollider>();
            collider.radius = 0.45f;
            collider.height = 1.8f;
            collider.center = new Vector3(0f, 0.9f, 0f);

            // Pivot at the base so hits tilt the dummy like a weighted punching bag.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            GameObject body = CreateVisual(PrimitiveType.Capsule, "Body", visual, material);
            body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            body.transform.localScale = new Vector3(0.9f, 0.8f, 0.9f);
            GameObject head = CreateVisual(PrimitiveType.Sphere, "Head", visual, material);
            head.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            head.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            var dummy = root.AddComponent<TrainingDummy>();
            var serialized = new SerializedObject(dummy);
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return dummy;
        }

        internal static GameObject CreateVisual(PrimitiveType shape, string name, Transform parent, Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(shape);
            visual.name = name;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = material;
            visual.transform.SetParent(parent, false);
            return visual;
        }

        static void CreateLight()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void CreateArena(Material groundMaterial, Material obstacleMaterial)
        {
            var arena = new GameObject("Arena").transform;

            CreateBlock(GroundName, arena, new Vector3(0f, -0.5f, 0f), new Vector3(ArenaSize, 1f, ArenaSize), groundMaterial);

            float half = ArenaSize * 0.5f;
            CreateBlock("Wall North", arena, new Vector3(0f, WallHeight * 0.5f, half), new Vector3(ArenaSize, WallHeight, 1f), obstacleMaterial);
            CreateBlock("Wall South", arena, new Vector3(0f, WallHeight * 0.5f, -half), new Vector3(ArenaSize, WallHeight, 1f), obstacleMaterial);
            CreateBlock("Wall East", arena, new Vector3(half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, ArenaSize), obstacleMaterial);
            CreateBlock("Wall West", arena, new Vector3(-half, WallHeight * 0.5f, 0f), new Vector3(1f, WallHeight, ArenaSize), obstacleMaterial);

            // Jump test course: each step is reachable from the one before; the tall block tests a full jump.
            CreateBlock("Step Low", arena, new Vector3(6f, 0.25f, 3f), new Vector3(3f, 0.5f, 3f), obstacleMaterial);
            CreateBlock("Step Mid", arena, new Vector3(9f, 0.6f, 3f), new Vector3(3f, 1.2f, 3f), obstacleMaterial);
            CreateBlock("Step High", arena, new Vector3(9f, 1f, 6.5f), new Vector3(3f, 2f, 4f), obstacleMaterial);
            CreateBlock("Full Jump Block", arena, new Vector3(-7f, 0.7f, -4f), new Vector3(4f, 1.4f, 4f), obstacleMaterial);

            GameObject ramp = CreateBlock("Ramp", arena, new Vector3(-8f, 0.75f, 6f), new Vector3(3f, 0.3f, 6f), obstacleMaterial);
            ramp.transform.rotation = Quaternion.Euler(-14f, 0f, 0f);
        }

        internal static GameObject CreateBlock(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(block, StaticEditorFlags.BatchingStatic);
            return block;
        }

        /// <summary>The rig stands ready at the spawn: from anywhere else, the first seconds of a scene would be a swoop to the players.</summary>
        static (Transform mainCamera, CinemachineTargetGroup targetGroup) CreateCameraRig(PartyConfig party, Vector3 spawn)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.AddComponent<Camera>().fieldOfView = CameraFieldOfView;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();
            var shake = cameraObject.AddComponent<CameraShake>();
            var serializedShake = new SerializedObject(shake);
            serializedShake.FindProperty("_config").objectReferenceValue = party;
            serializedShake.ApplyModifiedPropertiesWithoutUndo();

            var groupObject = new GameObject("Player Group");
            groupObject.transform.position = spawn;
            var targetGroup = groupObject.AddComponent<CinemachineTargetGroup>();

            Quaternion rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            Vector3 offset = rotation * new Vector3(0f, 0f, -party.CameraClosestDistance);

            var virtualCameraObject = new GameObject("Shared Camera");
            virtualCameraObject.transform.SetPositionAndRotation(spawn + offset, rotation);
            cameraObject.transform.SetPositionAndRotation(spawn + offset, rotation);

            var virtualCamera = virtualCameraObject.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = groupObject.transform;
            LensSettings lens = virtualCamera.Lens;
            lens.FieldOfView = CameraFieldOfView;
            virtualCamera.Lens = lens;

            var follow = virtualCameraObject.AddComponent<CinemachineFollow>();
            follow.FollowOffset = offset;
            TrackerSettings tracker = follow.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.6f, 0.6f, 0.6f);
            follow.TrackerSettings = tracker;

            // Pulls the camera in/out so every player stays in frame.
            var framing = virtualCameraObject.AddComponent<CinemachineGroupFraming>();
            framing.FramingMode = CinemachineGroupFraming.FramingModes.HorizontalAndVertical;
            framing.SizeAdjustment = CinemachineGroupFraming.SizeAdjustmentModes.DollyOnly;
            framing.FramingSize = party.CameraFramingSize;
            framing.DollyRange = SharedCameraRig.DollyRangeFor(party.CameraClosestDistance, party.CameraFarthestDistance);

            var rig = virtualCameraObject.AddComponent<SharedCameraRig>();
            var serializedRig = new SerializedObject(rig);
            serializedRig.FindProperty("_config").objectReferenceValue = party;
            serializedRig.FindProperty("_follow").objectReferenceValue = follow;
            serializedRig.FindProperty("_framing").objectReferenceValue = framing;
            serializedRig.ApplyModifiedPropertiesWithoutUndo();

            return (cameraObject.transform, targetGroup);
        }

        static PlayerJoinManager CreateJoinManager(PlayerController playerPrefab, InputActionAsset controls, PartyConfig party,
            Transform spawnPoint, CinemachineTargetGroup targetGroup, Transform mainCamera)
        {
            var managerObject = new GameObject("Player Join Manager");
            var manager = managerObject.AddComponent<PlayerJoinManager>();
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("_playerPrefab").objectReferenceValue = playerPrefab;
            serialized.FindProperty("_controls").objectReferenceValue = controls;
            serialized.FindProperty("_partyConfig").objectReferenceValue = party;
            serialized.FindProperty("_spawnPoint").objectReferenceValue = spawnPoint;
            serialized.FindProperty("_targetGroup").objectReferenceValue = targetGroup;
            serialized.FindProperty("_cameraTransform").objectReferenceValue = mainCamera;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return manager;
        }

        static GameObject CreateHud(PlayerJoinManager joinManager, Camera camera, PartyConfig party)
        {
            var hud = new GameObject("HUD", typeof(RectTransform));
            var canvas = hud.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var indicators = hud.AddComponent<OffscreenPlayerIndicators>();
            var serialized = new SerializedObject(indicators);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_camera").objectReferenceValue = camera;
            serialized.FindProperty("_partyConfig").objectReferenceValue = party;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var healthBars = hud.AddComponent<PlayerHealthBars>();
            var serializedBars = new SerializedObject(healthBars);
            serializedBars.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serializedBars.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        /// <summary>
        /// Adds a <see cref="WaveArena"/> to <paramref name="root"/> with its spawn points, optional boss spawn and gates.
        /// </summary>
        internal static WaveArena CreateEncounter(GameObject root, WaveConfig config, PlayerJoinManager joinManager, SharedAssets assets,
            Transform startPad, Vector3[] spawnPositions, Vector3? bossPosition, GameObject[] gates, Enemy small = null)
        {
            var arena = root.AddComponent<WaveArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_lungerPrefab").objectReferenceValue = small != null ? small : assets.LungerPrefab;
            serialized.FindProperty("_spitterPrefab").objectReferenceValue = assets.SpitterPrefab;
            serialized.FindProperty("_bossPrefab").objectReferenceValue = assets.BossPrefab;
            serialized.FindProperty("_startPad").objectReferenceValue = startPad;

            SerializedProperty points = serialized.FindProperty("_spawnPoints");
            points.arraySize = spawnPositions.Length;
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                var point = new GameObject($"Spawn {i + 1}").transform;
                point.SetParent(root.transform, false);
                point.SetPositionAndRotation(spawnPositions[i], Quaternion.Euler(0f, 180f, 0f));
                points.GetArrayElementAtIndex(i).objectReferenceValue = point;
            }

            var bossPoint = new GameObject("Boss Spawn").transform;
            bossPoint.SetParent(root.transform, false);
            bossPoint.SetPositionAndRotation(bossPosition ?? root.transform.position, Quaternion.Euler(0f, 180f, 0f));
            serialized.FindProperty("_bossSpawnPoint").objectReferenceValue = bossPoint;

            SerializedProperty gateList = serialized.FindProperty("_gates");
            gateList.arraySize = gates?.Length ?? 0;
            for (int i = 0; i < gateList.arraySize; i++)
            {
                gateList.GetArrayElementAtIndex(i).objectReferenceValue = gates[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arena;
        }

        internal static void AddArenaHud(GameObject hud, WaveArena[] arenas, bool showStartPrompt)
        {
            var arenaHud = hud.AddComponent<ArenaHud>();
            var serialized = new SerializedObject(arenaHud);
            SerializedProperty list = serialized.FindProperty("_arenas");
            list.arraySize = arenas.Length;
            for (int i = 0; i < arenas.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = arenas[i];
            }

            serialized.FindProperty("_showStartPrompt").boolValue = showStartPrompt;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Enemy BuildBossPrefab(BossConfig config, Material material, Material healthBack, Material healthFill)
        {
            const float height = 2.8f;
            GameObject root = CreateEnemyRoot("Bulwark", 1f, height, out Transform visual);
            // The model is authored at the player's size; the captain's echo stands 1.65 times as tall.
            if (AddEnemyModel(root, visual, "Bulwark", 1.65f) == null)
            {
                GameObject body = CreateVisual(PrimitiveType.Cube, "Body", visual, material);
                body.transform.localPosition = new Vector3(0f, 1.3f, 0f);
                body.transform.localScale = new Vector3(2f, 1.8f, 1.4f);
                GameObject head = CreateVisual(PrimitiveType.Cube, "Head", visual, material);
                head.transform.localPosition = new Vector3(0f, 2.5f, 0.3f);
                head.transform.localScale = new Vector3(0.9f, 0.7f, 0.9f);
                foreach (float side in new[] { -1f, 1f })
                {
                    GameObject arm = CreateVisual(PrimitiveType.Cube, side < 0f ? "Arm L" : "Arm R", visual, material);
                    arm.transform.localPosition = new Vector3(1.3f * side, 1.2f, 0.2f);
                    arm.transform.localScale = new Vector3(0.6f, 1.6f, 0.6f);
                }
            }

            Transform fill = CreateEnemyHealthBar(root.transform, height + 0.5f, healthBack, healthFill);

            AddEnemyTrail(root, visual, "Maul");
            Enemy prefab = SaveEnemyPrefab(root, BossPrefabPath, config, visual, fill, null, null, null);
            return prefab;
        }

        static Enemy BuildLungerPrefab(MeleeEnemyConfig config, Material material, Material healthBack, Material healthFill)
        {
            // The hollow echo model (hunched, so a little shorter than the player), or the placeholder block.
            bool modelled = EnemyCharacterBuilder.LoadModel("Lunger") != null;
            float height = modelled ? 1.55f : 1.3f;
            GameObject root = CreateEnemyRoot("Lunger", modelled ? 0.45f : 0.55f, height, out Transform visual);
            if (AddEnemyModel(root, visual, "Lunger", 1f) == null)
            {
                GameObject body = CreateVisual(PrimitiveType.Cube, "Body", visual, material);
                body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                body.transform.localScale = new Vector3(1.1f, 0.9f, 1.2f);
                GameObject jaw = CreateVisual(PrimitiveType.Cube, "Jaw", visual, material);
                jaw.transform.localPosition = new Vector3(0f, 0.45f, 0.7f);
                jaw.transform.localScale = new Vector3(0.8f, 0.3f, 0.4f);
            }
            Transform fill = CreateEnemyHealthBar(root.transform, height + 0.45f, healthBack, healthFill);
            AddEnemyTrail(root, visual, "Blade");

            return SaveEnemyPrefab(root, LungerPrefabPath, config, visual, fill, null, null, null);
        }

        /// <summary>
        /// The quay crab: a small customs machine with a shell (Art/Blender/Claude/QuayCrab). It fights by the Lunger's
        /// rules with its own numbers; its press thrusts and its pincer cuts wide. No patches on the ground: its claws are
        /// plain to see.
        /// </summary>
        static Enemy BuildCrabPrefab(Material healthBack, Material healthFill)
        {
            const float scale = 1.5f;
            var config = LoadOrCreateAsset<MeleeEnemyConfig>(CrabConfigPath, made =>
            {
                made.MaxHealth = 45f;
                made.MoveSpeed = 3.7f;
                made.TurnSpeed = 300f;
                made.Stride = 2.53f * scale;
                made.AttackRange = 2.5f;
                made.WindupTime = 0.6f;
                made.WindupLockTime = 0.2f;
                made.StrikeTime = 0.167f;
                made.StrikeLungeDistance = 1f;
                made.RecoverTime = 0.8f;
                made.Damage = 14f;
                made.HitboxCenter = new Vector3(0f, 0.45f, 1.1f);
                made.HitboxSize = new Vector3(0.9f, 0.9f, 1.8f);
                made.CutRange = 1.8f;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.733f, WindupLockTime = 0.2f, StrikeTime = 0.2f, StepDistance = 0.3f, RecoverTime = 0.7f, Damage = 11f,
                    PlayerKnockbackSpeed = 6f, HitboxCenter = new Vector3(0f, 0.4f, 0.6f), HitboxSize = new Vector3(3.1f, 0.8f, 2.1f),
                };
                made.WaitDistance = 3f;
                made.KnockbackSpeed = 3f;
                made.ShellDamage = 0.3f;
                made.ChargedArmorBreak = true;
                made.OpenSmashBonus = 1.6f;
            });

            const float height = 1.1f;
            GameObject root = CreateEnemyRoot("Quay Crab", 0.54f, height, out Transform visual);
            Animator animator = AddEnemyModel(root, visual, "QuayCrab", scale);
            var claws = new List<Transform>();
            if (animator != null)
            {
                // The rest pose, in the model's own space: its press ahead on the right, its pincer ahead on the left.
                foreach ((string bone, Vector3 at) in new[] { ("press", new Vector3(0.34f, 0.33f, 0.845f)), ("pincer", new Vector3(-0.22f, 0.32f, 0.945f)) })
                {
                    Transform claw = new GameObject(bone + " tip").transform;
                    claw.SetParent(FindChild(animator.transform, bone), false);
                    claw.position = root.transform.TransformPoint(at * scale);
                    var trail = claw.gameObject.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = GlowMaterial("HookTrail", new Color(1f, 0.93f, 0.8f), 0.6f);
                    trail.time = 0.14f;
                    trail.widthCurve = AnimationCurve.Linear(0f, 0.26f, 1f, 0f);
                    trail.minVertexDistance = 0.05f;
                    trail.emitting = false;
                    trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    claws.Add(claw);
                }
            }

            Transform fill = CreateEnemyHealthBar(root.transform, height + 0.55f, healthBack, healthFill);
            return SaveEnemyPrefab(root, CrabPrefabPath, config, visual, fill, null, null, null, claws.ToArray());
        }

        static Enemy BuildSpitterPrefab(RangedEnemyConfig config, Material material, Material healthBack, Material healthFill)
        {
            bool modelled = EnemyCharacterBuilder.LoadModel("Spitter") != null;
            float height = modelled ? 1.5f : 2f;
            GameObject root = CreateEnemyRoot("Spitter", modelled ? 0.55f : 0.4f, height, out Transform visual);
            var muzzle = new GameObject("Muzzle").transform;
            Animator animator = AddEnemyModel(root, visual, "Spitter", 1f);
            Transform barrel = animator != null ? FindChild(animator.transform, "muzzle") : null;
            if (barrel != null)
            {
                // Shots leave from just in front of the barrel, which rears and aims with the animation.
                muzzle.SetParent(barrel, false);
                muzzle.position = barrel.position + root.transform.forward * 0.05f;
            }
            else
            {
                GameObject body = CreateVisual(PrimitiveType.Cylinder, "Body", visual, material);
                body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                body.transform.localScale = new Vector3(0.8f, 0.85f, 0.8f);
                GameObject head = CreateVisual(PrimitiveType.Sphere, "Head", visual, material);
                head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
                head.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                muzzle.SetParent(visual, false);
                muzzle.localPosition = new Vector3(0f, 1.3f, 0.5f);
                GameObject nozzle = CreateVisual(PrimitiveType.Sphere, "Nozzle", muzzle, material);
                nozzle.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            }

            // Aim telegraph: a thin level line from the muzzle to whatever the laser will reach (Enemy.Laser places it).
            GameObject aimLine = CreateVisual(PrimitiveType.Cube, "Aim Line", root.transform,
                GlowMaterial("LaserAim", new Color(0.66f, 0.32f, 1f), 0.45f));
            aimLine.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Transform fill = CreateEnemyHealthBar(root.transform, height + 0.45f, healthBack, healthFill);

            return SaveEnemyPrefab(root, SpitterPrefabPath, config, visual, fill, muzzle, aimLine, GlowMaterial("Laser", new Color(0.66f, 0.32f, 1f), 1f));
        }

        /// <summary>
        /// Puts an enemy's Blender model (EnemyCharacterBuilder) under <paramref name="visual"/> with an EnemyAnimator.
        /// Returns the model's Animator, or null when the model has not been exported (the caller then builds placeholder shapes).
        /// </summary>
        internal static Animator AddEnemyModel(GameObject root, Transform visual, string name, float scale)
        {
            GameObject model = EnemyCharacterBuilder.LoadModel(name);
            RuntimeAnimatorController controller = EnemyCharacterBuilder.LoadController(name);
            if (model == null || controller == null)
            {
                return null;
            }

            Animator animator = PlaceEnemyModel(model, visual, name, scale, controller);
            var driver = root.AddComponent<EnemyAnimator>();
            var serialized = new SerializedObject(driver);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return animator;
        }

        internal static Animator PlaceEnemyModel(GameObject model, Transform parent, string name, float scale, RuntimeAnimatorController controller)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            // Exported facing -Z (Blender's +Y): turn it to face the enemy's forward.
            instance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            instance.transform.localScale = Vector3.one * scale;
            Animator animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        /// <summary>Translucent network-glow material for echoes.</summary>
        static Material AfterimageMaterial()
        {
            string path = EnemyCharacterBuilder.Root + "/Afterimage.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Echo/Glow")) { name = "Afterimage" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.85f, 0.78f, 1f));
            material.SetFloat("_Strength", 1.4f);
            material.SetFloat("_Alpha", 0.4f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Transform FindChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }

                Transform found = FindChild(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        internal static GameObject CreateEnemyRoot(string name, float radius, float height, out Transform visual)
        {
            var root = new GameObject(name);
            var characterController = root.AddComponent<CharacterController>();
            characterController.radius = radius;
            characterController.height = height;
            characterController.center = new Vector3(0f, height * 0.5f, 0f);
            characterController.stepOffset = 0.3f;
            characterController.skinWidth = 0.04f;
            characterController.minMoveDistance = 0f;

            visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            return root;
        }

        internal static Transform CreateEnemyHealthBar(Transform root, float height, Material back, Material fill)
        {
            var bar = new GameObject("Health Bar").transform;
            bar.SetParent(root, false);
            bar.localPosition = new Vector3(0f, height, 0f);
            bar.localScale = new Vector3(1.2f, 0.14f, 0.06f);
            CreateVisual(PrimitiveType.Cube, "Back", bar, back);
            GameObject fillObject = CreateVisual(PrimitiveType.Cube, "Fill", bar, fill);

            // Slightly toward the camera (which looks north) so it draws over the back.
            fillObject.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            fillObject.transform.localScale = new Vector3(1f, 0.75f, 0.2f);
            return fillObject.transform;
        }

        internal static Enemy SaveEnemyPrefab(GameObject root, string path, EnemyConfig config, Transform visual, Transform healthFill,
            Transform muzzle, GameObject aimLine, Material laser, Transform[] claws = null)
        {
            var enemy = root.AddComponent<Enemy>();
            var serialized = new SerializedObject(enemy);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.FindProperty("_healthBarFill").objectReferenceValue = healthFill;
            serialized.FindProperty("_muzzle").objectReferenceValue = muzzle;
            serialized.FindProperty("_aimLine").objectReferenceValue = aimLine;
            serialized.FindProperty("_laserMaterial").objectReferenceValue = laser;
            serialized.FindProperty("_glintMaterial").objectReferenceValue = root.GetComponent<SwordTrail>() != null || claws != null ? ParryGlintMaterial() : null;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = DebrisMaterial();
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_claws"), claws ?? new Transform[0]);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder(Path.GetDirectoryName(path));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Enemy>();
        }

        static T Saved<T>(string path, bool rebuild) where T : Component
        {
            if (rebuild)
            {
                return null;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<T>() : null;
        }

        internal static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            return LoadOrCreateAsset<T>(path, null);
        }

        /// <summary>Loads the asset, or creates it and applies <paramref name="initialize"/> (only on creation).</summary>
        internal static T LoadOrCreateAsset<T>(string path, System.Action<T> initialize) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            initialize?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static Material LoadOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            EnsureFolder(MaterialsFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>A see-through unlit material (alpha blended, no depth write) for overlays such as attack zones.</summary>
        internal static Material LoadOrCreateTransparentMaterial(string name, Color color)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            EnsureFolder(MaterialsFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
