using Echo.Enemies;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Greenwood's own enemies, from Art/Blender/Claude/GreenwoodFoes: the Stumplash that goes under the ground, the Leafwing that
    /// drops out of the leaves, and the Tollbell that sets the others off. Imports their models and clips, makes their configs
    /// (existing ones are kept) and builds their prefabs.
    /// </summary>
    public static class GreenwoodFoeBuilder
    {
        public const string StumplashPrefabPath = "Assets/Echo/Prefabs/Stumplash.prefab";
        public const string LeafwingPrefabPath = "Assets/Echo/Prefabs/Leafwing.prefab";
        public const string TollbellPrefabPath = "Assets/Echo/Prefabs/Tollbell.prefab";
        const string Source = "Art/Blender/Claude/GreenwoodFoes";

        // The river's bed is at about -6 m.
        const float Bottom = -20f;

        static readonly Color EarthLight = new Color(0.72f, 0.52f, 0.34f), EarthShade = new Color(0.44f, 0.3f, 0.2f);

        [MenuItem("Echo/Build Greenwood Foes")]
        public static void Build()
        {
            foreach (string name in new[] { "Stumplash", "Leafwing", "Tollbell" })
            {
                HighmarchFoeBuilder.Import(Source, name);
            }

            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildStumplash(back, fill);
            BuildLeafwing(back, fill);
            BuildTollbell(back, fill);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The prefabs as they were last built; null for one that hasn't been.</summary>
        public static (Enemy stumplash, Enemy leafwing, Enemy tollbell) Load()
        {
            return (LoadPrefab(StumplashPrefabPath), LoadPrefab(LeafwingPrefabPath), LoadPrefab(TollbellPrefabPath));
        }

        static Enemy LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        /// <summary>The dark of something in the air on the ground under it.</summary>
        internal static Material Shade() => ArenaSceneBuilder.GlowMaterial("ForestShade", new Color(0.03f, 0.07f, 0.08f), 0.3f);

        /// <summary>
        /// Rooted. Near it, its root sweeps once all the way round, low: jump it. Further off it digs itself in, runs along under
        /// the ground and bursts out beside you. Any cut stops it while it digs; its bud lies open after it has come up.
        /// </summary>
        static void BuildStumplash(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Stumplash.asset", made =>
            {
                made.MaxHealth = 64f;
                made.MoveSpeed = 0f;
                made.TurnSpeed = 220f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.MaxAttackers = 1;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 0f;
                made.StaggerDuration = 0.7f;
                made.ParriedStaggerDuration = 1.6f;
                made.WatchesItsStep = true;

                made.Digs = true;
                made.DigSpeed = 6.4f;
                made.DigTime = 2.6f;
                made.HeaveTime = 0.45f;
                made.DustLight = EarthLight;
                made.DustShade = EarthShade;

                made.AttackRange = 10.5f;
                made.WindupTime = 0.667f;
                made.WindupLockTime = 0.1f;
                made.WindupStepBack = 0f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.267f;
                made.StrikeLungeDistance = 0f;
                made.RecoverTime = 1.2f;
                made.Damage = 20f;
                made.PlayerKnockbackSpeed = 8f;
                made.HitboxCenter = new Vector3(0f, 0.9f, 0f);
                made.HitboxSize = new Vector3(2.7f, 1.8f, 2.7f);

                made.CutRange = 3.1f;
                made.SameAttackLimit = 2;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.9f, WindupLockTime = 0.3f, StrikeTime = 0.467f, StepDistance = 0f, RecoverTime = 1.13f, Damage = 15f,
                    PlayerKnockbackSpeed = 7f, HitboxCenter = new Vector3(0f, 0.28f, 0f), HitboxSize = new Vector3(6.2f, 0.56f, 6.2f), Round = 1f,
                };
                made.RestTime = 1.1f;
                made.AerialBonusDamage = 1.5f;
                made.ChargedBonusDamage = 1.25f;
                made.OpenSmashBonus = 1.8f;
            });

            const float height = 1.6f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Stumplash", 0.6f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Stumplash", 1f);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.9f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, StumplashPrefabPath, config, visual, bar, null, null, null);
        }

        /// <summary>
        /// Hangs over you with its leaves spread, follows until the last moment and falls onto its own shade. Then it lies there with
        /// its back open. A blow from a jump fetches it out of the air.
        /// </summary>
        static void BuildLeafwing(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Leafwing.asset", made =>
            {
                made.MaxHealth = 30f;
                made.MoveSpeed = 6f;
                made.TurnSpeed = 420f;
                made.Stride = 5f;
                made.AggroRange = 13f;
                made.DisengageRange = 20f;
                made.KillHeight = Bottom;
                made.MaxAttackers = 1;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 4f;
                made.ResistLightHits = false;
                made.StaggerDuration = 0.8f;

                made.Flies = true;
                made.Drops = true;
                made.HoverHeight = 2.5f;
                made.DustLight = new Color(0.72f, 0.82f, 0.5f);
                made.DustShade = new Color(0.42f, 0.58f, 0.34f);

                made.AttackRange = 4.5f;
                made.WindupTime = 1.1f;
                made.WindupLockTime = 0.18f;
                made.WindupStepBack = 0f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.26f;
                made.StrikeLungeDistance = 0f;
                made.RecoverTime = 1.3f;
                made.Damage = 16f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 0.45f, 0f);
                made.HitboxSize = new Vector3(2.6f, 1.1f, 2.6f);

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 3.4f;
                made.CircleSpeed = 3f;
                made.RestTime = 1f;
                made.AerialBonusDamage = 2.2f;
            });

            const float height = 1.1f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Leafwing", 0.5f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Leafwing", 1f);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.55f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, LeafwingPrefabPath, config, visual, bar, null, null, null);
            var serialized = new SerializedObject(prefab);
            serialized.FindProperty("_shade").objectReferenceValue = Shade();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Keeps well away, draws its mallet back and strikes its own bell: every other enemy near drops all manners and goes for you
        /// at once. Any blow stops it. When it has nobody left to ring for, it comes itself.
        /// </summary>
        static void BuildTollbell(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Tollbell.asset", made =>
            {
                made.MaxHealth = 46f;
                made.MoveSpeed = 4f;
                made.TurnSpeed = 320f;
                made.Stride = 2.2f;
                made.AggroRange = 14f;
                made.DisengageRange = 22f;
                made.KillHeight = Bottom;
                made.KnockbackSpeed = 5f;
                made.ResistLightHits = false;
                made.StaggerDuration = 0.55f;
                made.ParriedStaggerDuration = 1.6f;
                made.WatchesItsStep = true;

                made.Tolls = true;
                made.TollRadius = 14f;
                made.TollTime = 6f;
                made.TollHaste = 1.35f;
                made.RingRadius = 9f;
                made.RingSpeed = 13f;
                made.RingDamage = 6f;
                made.RingDaze = 1f;
                made.RingRest = 5f;
                made.DustLight = new Color(1f, 0.9f, 0.6f);
                made.DustShade = new Color(0.94f, 0.74f, 0.4f);

                made.AttackRange = 8.5f;
                made.WindupTime = 1.1f;
                made.WindupLockTime = 0f;
                made.WindupStepBack = 0f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.267f;
                made.StrikeLungeDistance = 0f;
                made.RecoverTime = 1.13f;
                made.Damage = 0f;
                made.PlayerKnockbackSpeed = 0f;
                made.HitboxCenter = new Vector3(0f, 0.8f, 0f);
                made.HitboxSize = new Vector3(0.1f, 0.1f, 0.1f);

                made.CutRange = 1.9f;
                made.SameAttackLimit = 0;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.567f, WindupLockTime = 0.12f, StrikeTime = 0.2f, StepDistance = 0.5f, RecoverTime = 0.8f, Damage = 13f,
                    PlayerKnockbackSpeed = 8f, HitboxCenter = new Vector3(0f, 0.9f, 0.9f), HitboxSize = new Vector3(1.4f, 1.7f, 1.7f), RecoverStep = -0.6f,
                };
                made.WaitDistance = 7.5f;
                made.CircleSpeed = 3.4f;
                made.RestTime = 6f;
                made.FlankDashBonus = 1.6f;
                made.DashInterruptsTelegraph = true;
            });

            const float height = 1.35f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Tollbell", 0.5f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Tollbell", 1f);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, TollbellPrefabPath, config, visual, bar, null, null, null);
        }
    }
}
