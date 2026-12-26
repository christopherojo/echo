using System.Collections.Generic;
using Echo.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Highmarch's own enemies, from Art/Blender/Claude/HighmarchFoes: the Ramkin that charges, the Wayguard with its lance and
    /// the Rimebell that throws ice. Imports their models and clips, makes their configs (existing ones are kept) and
    /// builds their prefabs. The scene builder calls <see cref="Build"/> and then takes them from <see cref="Load"/>.
    /// </summary>
    public static class HighmarchFoeBuilder
    {
        public const string RamkinPrefabPath = "Assets/Echo/Prefabs/Ramkin.prefab";
        public const string WayguardPrefabPath = "Assets/Echo/Prefabs/Wayguard.prefab";
        public const string RimebellPrefabPath = "Assets/Echo/Prefabs/Rimebell.prefab";
        const string ShardPrefabPath = "Assets/Echo/Prefabs/RimeShard.prefab";
        const string Source = "Art/Blender/Claude/HighmarchFoes";

        // Highmarch reaches from its camp at -7.5 m up to the keep; whatever falls this far has fallen off it.
        const float Bottom = -30f;

        static readonly HashSet<string> Loops = new HashSet<string> { "Idle", "Move", "Move_Left", "Move_Right", "Charge", "Under" };

        [MenuItem("Echo/Build Highmarch Foes")]
        public static void Build()
        {
            foreach (string name in new[] { "Ramkin", "Wayguard", "Rimebell" })
            {
                Import(Source, name);
            }

            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildRamkin(back, fill);
            BuildWayguard(back, fill);
            BuildRimebell(back, fill, BuildShard());
            AssetDatabase.SaveAssets();
        }

        /// <summary>The prefabs as they were last built; null for one that hasn't been.</summary>
        public static (Enemy ramkin, Enemy wayguard, Enemy rimebell) Load()
        {
            return (LoadPrefab(RamkinPrefabPath), LoadPrefab(WayguardPrefabPath), LoadPrefab(RimebellPrefabPath));
        }

        static Enemy LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        /// <summary>Trots round you, lowers its head while its horns wind in two clicks, and charges. Dazed if it hits a wall.</summary>
        static void BuildRamkin(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Ramkin.asset", made =>
            {
                made.MaxHealth = 40f;
                made.MoveSpeed = 4.2f;
                made.TurnSpeed = 380f;
                made.Stride = 3f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.AttackTurnGap = 0.8f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KnockbackSpeed = 3.5f;
                made.HitLandedStop = 0.08f;

                made.Charges = true;
                made.WatchesItsStep = true;
                made.AttackRange = 6.5f;
                made.WindupTime = 0.7f;
                made.WindupLockTime = 0.2f;
                made.WindupStepBack = 0.25f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.72f;
                made.StrikeLungeDistance = 7.5f;
                made.ChargeStride = 10.5f;
                made.RecoverTime = 1f;
                made.RecoverStep = 1.2f;
                made.WallDazeTime = 1.867f;
                made.Damage = 14f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 0.65f, 0.75f);
                made.HitboxSize = new Vector3(0.9f, 1.1f, 0.9f);
                made.GuardCover = 130f;

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 5.5f;
                made.CircleSpeed = 3.2f;
                made.RestTime = 1.4f;
                made.FlankDashBonus = 1.7f;
                made.DashInterruptsTelegraph = true;
            });

            const float height = 1.2f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Ramkin", 0.5f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Ramkin", 1f);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.65f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, RamkinPrefabPath, config, visual, bar, null, null, null);
        }

        /// <summary>Keeps you at the end of its lance. Inside it the thrust can't reach you, only a shove. Catches smashes from above.</summary>
        static void BuildWayguard(Material back, Material fill)
        {
            const float scale = 1.12f;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Wayguard.asset", made =>
            {
                made.MaxHealth = 55f;
                made.MoveSpeed = 2.2f;
                made.TurnSpeed = 200f;
                made.Stride = 1.7f * scale;
                made.AggroRange = 9f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KillHeight = Bottom;
                made.KnockbackSpeed = 3f;
                made.WatchesItsStep = true;

                made.AttackRange = 3.9f;
                made.WindupTime = 0.95f;
                made.WindupLockTime = 0.3f;
                made.WindupStepBack = 0.15f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.167f;
                made.StrikeLungeDistance = 0.35f;
                made.RecoverTime = 1f;
                made.Damage = 16f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 1f, 2.7f);
                made.HitboxSize = new Vector3(0.5f, 1.3f, 2f);

                made.CutRange = 1.5f;
                made.SameAttackLimit = 0;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.467f, WindupLockTime = 0.12f, StrikeTime = 0.167f, StepDistance = 0.2f, RecoverTime = 0.733f, Damage = 6f,
                    PlayerKnockbackSpeed = 10f, HitboxCenter = new Vector3(0f, 1f, 0.75f), HitboxSize = new Vector3(1.8f, 1.3f, 1.1f), RecoverStep = -1.1f,
                };

                made.CatchTime = 0.45f;
                made.GuardCover = 180f;
                made.WaitDistance = 3.6f;
                made.CircleSpeed = 1.2f;
                made.RestTime = 0.6f;
                made.LungePierceBonus = 1.5f;
                made.LungeBreaksGuard = true;
                made.ChargedBonusDamage = 1.25f;
            });

            const float height = 1.9f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Wayguard", 0.45f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Wayguard", scale);
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "Lance");
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.6f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, WayguardPrefabPath, config, visual, bar, null, null, null);
        }

        /// <summary>Rooted. Its bell opens and it throws a fan of three slow shards, then needs a long while for the next.</summary>
        static void BuildRimebell(Material back, Material fill, IceShard shard)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<RangedEnemyConfig>("Assets/Echo/Config/Rimebell.asset", made =>
            {
                made.MaxHealth = 40f;
                made.MoveSpeed = 0f;
                made.TurnSpeed = 160f;
                made.AggroRange = 12f;
                made.DisengageRange = 15f;
                made.KillHeight = Bottom;
                made.AttackSpacing = 0.8f;
                made.ExtraAttackersTogether = 0;
                made.TurnGapTogether = 0.65f;
                made.KnockbackSpeed = 0f;

                made.PreferredMinDistance = 0f;
                made.PreferredMaxDistance = 12f;
                made.AimTime = 0.9f;
                made.AimLockTime = 0.25f;
                made.RecoverTime = 1f;
                made.ShotInterval = 3.6f;
                made.ChargeSwell = 0f;
                made.LaserDamage = 9f;
                made.PlayerKnockbackSpeed = 4f;
                made.ShardCount = 3;
                made.ClosedTurnsSmashes = true;
                made.LungePierceBonus = 1.55f;
                made.OpenSmashBonus = 2.2f;
            });

            const float scale = 1.1f;
            const float height = 1.5f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Rimebell", 0.5f, height, out Transform visual);
            Animator animator = ArenaSceneBuilder.AddEnemyModel(root, visual, "Rimebell", scale);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            var rooted = root.AddComponent<RootedBase>();
            Set(rooted, "_roots", ArenaSceneBuilder.FindChild(animator.transform, "roots"));
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, RimebellPrefabPath, config, visual, bar,
                ArenaSceneBuilder.FindChild(animator.transform, "muzzle"), null, null);
            Set(prefab, "_shardPrefab", shard);
            PrefabUtility.SavePrefabAsset(prefab.gameObject);
        }

        static IceShard BuildShard()
        {
            var root = new GameObject("RimeShard");
            Transform spun = new GameObject("Model").transform;
            spun.SetParent(root.transform, false);
            var shape = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShardModelPath));
            Quaternion imported = shape.transform.localRotation;
            shape.transform.SetParent(spun, false);
            // Exported facing -Z, like the enemies.
            shape.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * imported;
            spun.localScale = Vector3.one * 1.45f;

            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ArenaSceneBuilder.GlowMaterial("RimeTrail", new Color(0.4f, 0.68f, 1f), 0.45f);
            trail.time = 0.32f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.24f, 1f, 0f);
            trail.minVertexDistance = 0.08f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var shard = root.AddComponent<IceShard>();
            Set(shard, "_model", spun);
            Set(shard, "_debrisMaterial", ArenaSceneBuilder.DebrisMaterial());
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShardPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<IceShard>();
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static string Folder(string name) => $"{EnemyCharacterBuilder.Root}/{name}";
        static string ShardModelPath => $"{Folder("Rimebell")}/RimeShard.fbx";

        /// <summary>The same import as <see cref="EnemyCharacterBuilder"/> gives the other enemies, so its loaders find these too.</summary>
        internal static void Import(string source, string name)
        {
            string folder = Folder(name);
            CharacterBuilder.CopyModel($"{source}/{name}", folder, name);
            Dictionary<string, AnimationClip> clips = ImportClips($"{folder}/{name}_Animations.fbx");
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{folder}/{name}.materials.json", $"{folder}/Materials");

            var model = (ModelImporter)AssetImporter.GetAtPath($"{folder}/{name}.fbx");
            model.animationType = ModelImporterAnimationType.Generic;
            model.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            ImportShape(model, materials);
            EnemyCharacterBuilder.AddSteps(name, clips, ImportClips);
            BuildController($"{folder}/{name}.controller", clips);

            if (name == "Rimebell")
            {
                System.IO.File.Copy($"{source}/{name}/RimeShard.fbx", ShardModelPath, true);
                AssetDatabase.ImportAsset(ShardModelPath, ImportAssetOptions.ForceUpdate);
                var shard = (ModelImporter)AssetImporter.GetAtPath(ShardModelPath);
                shard.animationType = ModelImporterAnimationType.None;
                ImportShape(shard, materials);
            }
        }

        internal static void ImportShape(ModelImporter importer, Dictionary<string, Material> materials)
        {
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            CharacterBuilder.ClearRemaps(importer);
            foreach (KeyValuePair<string, Material> pair in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();
        }

        static Dictionary<string, AnimationClip> ImportClips(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var settings = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation clip in importer.defaultClipAnimations)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = Loops.Contains(clip.name);
                settings.Add(clip);
            }

            importer.clipAnimations = settings.ToArray();
            importer.SaveAndReimport();

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            return clips;
        }

        /// <summary>One state per clip; EnemyAnimator fades between them by name.</summary>
        static void BuildController(string path, Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = EnemyCharacterBuilder.SpeedParameter, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (KeyValuePair<string, AnimationClip> pair in clips)
            {
                AnimatorState state = machine.AddState(pair.Key);
                state.motion = pair.Value;
                state.speedParameter = EnemyCharacterBuilder.SpeedParameter;
                state.speedParameterActive = true;
                if (pair.Key == "Idle")
                {
                    machine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
        }
    }
}
