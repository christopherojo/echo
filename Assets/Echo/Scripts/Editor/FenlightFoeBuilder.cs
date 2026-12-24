using Echo.Enemies;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Fenlight's own enemies, from Art/Blender/Claude/FenlightFoes: the Wakeblade whose cut the water repeats, the Snuffwing that
    /// goes for the party's light, and the Falselight that waits in the mud under a lantern of its own. Imports their models and
    /// clips, makes their configs (existing ones are kept) and builds their prefabs.
    /// </summary>
    public static class FenlightFoeBuilder
    {
        public const string WakebladePrefabPath = "Assets/Echo/Prefabs/Wakeblade.prefab";
        public const string SnuffwingPrefabPath = "Assets/Echo/Prefabs/Snuffwing.prefab";
        public const string FalselightPrefabPath = "Assets/Echo/Prefabs/Falselight.prefab";
        const string Source = "Art/Blender/Claude/FenlightFoes";

        // The lagoon's deepest ground is at -4.6 m.
        const float Bottom = -20f;

        [MenuItem("Echo/Build Fenlight Foes")]
        public static void Build()
        {
            foreach (string name in new[] { "Wakeblade", "Snuffwing", "Falselight" })
            {
                HighmarchFoeBuilder.Import(Source, name);
                Stand(name);
            }

            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildWakeblade(back, fill);
            BuildSnuffwing(back, fill);
            BuildFalselight(back, fill);
            AssetDatabase.SaveAssets();
        }

        /// <summary>They keep some of their own light, so that they can be read against the dusk.</summary>
        static void Stand(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { $"{EnemyCharacterBuilder.Root}/{name}/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.HasProperty("_Gloom"))
                {
                    material.SetFloat("_Gloom", 0.4f);
                    EditorUtility.SetDirty(material);
                }
            }
        }

        /// <summary>The prefabs as they were last built; null for one that hasn't been.</summary>
        public static (Enemy wakeblade, Enemy snuffwing, Enemy falselight) Load()
        {
            return (LoadPrefab(WakebladePrefabPath), LoadPrefab(SnuffwingPrefabPath), LoadPrefab(FalselightPrefabPath));
        }

        static Enemy LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        /// <summary>A long step and a thrust, or a wide cut. On wet ground the water does either once more in the same place.</summary>
        static void BuildWakeblade(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Wakeblade.asset", made =>
            {
                made.MaxHealth = 58f;
                made.MoveSpeed = 3.3f;
                made.TurnSpeed = 300f;
                made.Stride = 2.4f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 4f;
                made.ParriedStaggerDuration = 1.6f;
                made.WatchesItsStep = true;

                made.AttackRange = 3.6f;
                made.WindupTime = 0.75f;
                made.WindupLockTime = 0.18f;
                made.WindupStepBack = 0.3f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.22f;
                made.StrikeLungeDistance = 2.4f;
                made.RecoverTime = 1f;
                made.Damage = 16f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 1f, 1.15f);
                made.HitboxSize = new Vector3(1.1f, 1.4f, 2.2f);

                made.CutRange = 2.3f;
                made.SameAttackLimit = 2;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.62f, WindupLockTime = 0.14f, StrikeTime = 0.18f, StepDistance = 0.4f, RecoverTime = 0.8f, Damage = 14f,
                    PlayerKnockbackSpeed = 6f, HitboxCenter = new Vector3(0f, 1f, 0.85f), HitboxSize = new Vector3(3.6f, 1.4f, 2.3f), RecoverStep = -0.9f,
                };

                made.WakeDelay = 0.85f;
                made.WakeStrength = 0.8f;
                made.CatchTime = 0.45f;
                made.GuardCover = 200f;
                made.WaitDistance = 4.2f;
                made.CircleSpeed = 1.9f;
                made.RestTime = 0.6f;
                made.FlankDashBonus = 1.6f;
            });

            const float height = 1.9f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Wakeblade", 0.42f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Wakeblade", 1f, afterimage: false);
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "WakebladeBlade");
            Animator twin = ArenaSceneBuilder.PlaceEnemyModel(EnemyCharacterBuilder.LoadModel("Wakeblade"), root.transform, "Water Double", 1f,
                EnemyCharacterBuilder.LoadController("Wakeblade"));
            Material water = StillWater();
            foreach (Renderer part in twin.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = System.Array.ConvertAll(part.sharedMaterials, _ => water);
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            twin.gameObject.SetActive(false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.6f, back, fill);
            var wake = root.AddComponent<EnemyWake>();
            var serialized = new SerializedObject(wake);
            serialized.FindProperty("_double").objectReferenceValue = twin;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ArenaSceneBuilder.SaveEnemyPrefab(root, WakebladePrefabPath, config, visual, bar, null, null, null, null);
        }

        /// <summary>Clear water in the shape of a body.</summary>
        static Material StillWater()
        {
            Material water = MillToSaltcoastBuilder.ModelMaterial("WB_water", "Echo/Memory", $"{EnemyCharacterBuilder.Root}/Wakeblade/Materials");
            water.SetColor("_Deep", new Color(0.2f, 0.27f, 0.72f));
            water.SetColor("_Bright", new Color(0.55f, 0.7f, 1f));
            water.SetColor("_Rim", new Color(0.9f, 0.96f, 1f));
            water.SetFloat("_RimStrength", 1.7f);
            water.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(water);
            return water;
        }

        /// <summary>Flies at the light and claps its snuffer over it. With no light about, at you. One good blow is the end of it.</summary>
        static void BuildSnuffwing(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Snuffwing.asset", made =>
            {
                made.MaxHealth = 22f;
                made.MoveSpeed = 4.6f;
                made.TurnSpeed = 420f;
                made.Stride = 4.6f;
                made.AggroRange = 12f;
                made.DisengageRange = 20f;
                made.KillHeight = Bottom;
                made.MaxAttackers = 2;
                made.ExtraAttackersTogether = 0;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KnockbackSpeed = 6f;
                made.ResistLightHits = false;

                made.Flies = true;
                made.HoverHeight = 1.9f;
                made.SeeksLight = true;
                made.LightRange = 16f;
                made.AttackRange = 2.6f;
                made.WindupTime = 0.7f;
                made.WindupLockTime = 0.12f;
                made.WindupStepBack = 0.5f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.26f;
                made.StrikeLungeDistance = 2.7f;
                made.RecoverTime = 1.1f;
                made.RecoverStep = -1.2f;
                made.Damage = 8f;
                made.PlayerKnockbackSpeed = 4f;
                made.HitboxCenter = new Vector3(0f, 1.05f, 0.5f);
                made.HitboxSize = new Vector3(1.2f, 1.6f, 1.5f);

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 3.2f;
                made.CircleSpeed = 2.8f;
                made.RestTime = 1f;
                made.AerialBonusDamage = 1.8f;
            });

            const float height = 1.9f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Snuffwing", 0.45f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Snuffwing", 1f, afterimage: false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.35f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, SnuffwingPrefabPath, config, visual, bar, null, null, null, null);
        }

        /// <summary>A hump under a lantern. Whoever comes to its light is bitten; whoever stays away never sees it move.</summary>
        static void BuildFalselight(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Falselight.asset", made =>
            {
                made.MaxHealth = 70f;
                made.MoveSpeed = 1.5f;
                made.TurnSpeed = 150f;
                made.Stride = 1.5f;
                made.AggroRange = 3.4f;
                made.DisengageRange = 6.5f;
                made.KillHeight = Bottom;
                made.ExtraAttackersTogether = 1;
                made.KnockbackSpeed = 1f;
                made.WatchesItsStep = true;
                made.ParriedStaggerDuration = 1.6f;

                made.Lurks = true;
                made.AttackRange = 2.6f;
                made.WindupTime = 0.6f;
                made.WindupLockTime = 0.16f;
                made.WindupStepBack = 0.1f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.24f;
                made.StrikeLungeDistance = 1.5f;
                made.RecoverTime = 1.3f;
                made.Damage = 24f;
                made.PlayerKnockbackSpeed = 9f;
                made.HitboxCenter = new Vector3(0f, 0.6f, 0.65f);
                made.HitboxSize = new Vector3(1.5f, 1.2f, 1.5f);

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 2.8f;
                made.CircleSpeed = 0.8f;
                made.RestTime = 0.4f;
                made.ChargedBonusDamage = 1.4f;
                made.OpenSmashBonus = 1.6f;
            });

            const float scale = 1.15f, height = 1.1f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Falselight", 0.7f, height, out Transform visual);
            Animator animator = ArenaSceneBuilder.AddEnemyModel(root, visual, "Falselight", scale, afterimage: false);
            var light = new GameObject("False Light").AddComponent<SmallLight>();
            light.transform.SetParent(ArenaSceneBuilder.FindChild(animator.transform, "lamp"), false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 1.35f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, FalselightPrefabPath, config, visual, bar, null, null, null, null);
        }
    }
}
