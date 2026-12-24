using Echo.Enemies;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// The salt pans' own enemies, from Art/Blender/Claude/PansFoes: the Raker, who hooks you off the safe ground with a salt rake,
    /// and the Pan Skate, the Mirror Ray's young, whose low charge has to be jumped. Imports their models and clips, makes their
    /// configs (existing ones are kept) and builds their prefabs.
    /// </summary>
    public static class PansFoeBuilder
    {
        public const string RakerPrefabPath = "Assets/Echo/Prefabs/Raker.prefab";
        public const string SkatePrefabPath = "Assets/Echo/Prefabs/PanSkate.prefab";
        const string Source = "Art/Blender/Claude/PansFoes";

        [MenuItem("Echo/Build Pans Foes")]
        public static void Build()
        {
            HighmarchFoeBuilder.Import(Source, "Raker");
            HighmarchFoeBuilder.Import(Source, "PanSkate");
            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildRaker(back, fill);
            BuildSkate(back, fill);
            AssetDatabase.SaveAssets();
        }

        public static (Enemy raker, Enemy skate, Enemy crab, Enemy spitter, Enemy lunger) Load()
        {
            return (Saved(RakerPrefabPath), Saved(SkatePrefabPath), Saved(ArenaSceneBuilder.CrabPrefabPath), Saved(ArenaSceneBuilder.SpitterPrefabPath),
                Saved(ArenaSceneBuilder.LungerPrefabPath));
        }

        static Enemy Saved(string path) => AssetDatabase.LoadAssetAtPath<Enemy>(path);

        /// <summary>
        /// Swings its rake over its head and hauls you in: long and narrow, so step aside, or parry it. Close to, it sweeps wide.
        /// It climbs down after you, and jumps back up out of the tide's way.
        /// </summary>
        static void BuildRaker(Material back, Material fill)
        {
            const float scale = 1.08f;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Raker.asset", made =>
            {
                made.MaxHealth = 60f;
                made.MoveSpeed = 2.6f;
                made.TurnSpeed = 240f;
                made.Stride = 1.8f * scale;
                made.AggroRange = 10f;
                made.DisengageRange = 17f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KnockbackSpeed = 3f;
                made.HopHeight = 1.5f;
                made.WatchesItsStep = true;

                made.AttackRange = 2.9f;
                made.WindupTime = 0.833f;
                made.WindupLockTime = 0.25f;
                made.WindupStepBack = 0.15f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.167f;
                made.StrikeLungeDistance = 0.3f;
                made.RecoverTime = 1.1f;
                made.Damage = 14f;
                made.PlayerKnockbackSpeed = 11f;
                made.Hooks = true;
                made.HitboxCenter = new Vector3(0f, 0.8f, 1.95f);
                made.HitboxSize = new Vector3(1.05f, 1.5f, 1.9f);

                made.CutRange = 1.7f;
                made.SameAttackLimit = 2;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.667f, WindupLockTime = 0.15f, StrikeTime = 0.2f, StepDistance = 0.25f, RecoverTime = 0.8f, Damage = 12f,
                    PlayerKnockbackSpeed = 7f, HitboxCenter = new Vector3(0f, 0.9f, 1f), HitboxSize = new Vector3(3.8f, 1f, 2.2f),
                };

                made.WaitDistance = 3.4f;
                made.CircleSpeed = 1.4f;
                made.RestTime = 0.6f;
                made.LungePierceBonus = 1.45f;
                made.ChargedBonusDamage = 1.25f;
            });

            const float height = 1.9f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Raker", 0.45f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Raker", scale, afterimage: true);
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "Rake");
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.5f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, RakerPrefabPath, config, visual, bar, null, null, null, null);
        }

        /// <summary>
        /// Rears up on its tail, drops flat on the water and shoots along it, as wide as its wings: jump it. A smash from above only
        /// hits the water it was in. The tide does nothing to it, but it can't leave the low ground.
        /// </summary>
        static void BuildSkate(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/PanSkate.asset", made =>
            {
                made.MaxHealth = 35f;
                made.MoveSpeed = 4.4f;
                made.TurnSpeed = 320f;
                made.Stride = 3.8f;
                made.AggroRange = 12f;
                made.DisengageRange = 19f;
                made.AttackTurnGap = 0.8f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KnockbackSpeed = 5f;
                made.HitLandedStop = 0.08f;
                made.TideProof = true;

                made.Charges = true;
                made.WatchesItsStep = true;
                made.AttackRange = 7f;
                made.WindupTime = 0.7f;
                made.WindupLockTime = 0.2f;
                made.WindupStepBack = 0.25f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.8f;
                made.StrikeLungeDistance = 8.8f;
                made.ChargeStride = 11f;
                made.RecoverTime = 1f;
                made.RecoverStep = 1.4f;
                made.WallDazeTime = 1.867f;
                made.Damage = 14f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 0.26f, 0.3f);
                made.HitboxSize = new Vector3(2.2f, 0.44f, 0.8f);
                made.GuardCover = 120f;
                made.CatchTime = 0.6f;

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 6f;
                made.CircleSpeed = 3.6f;
                made.RestTime = 1.2f;
                made.AerialBonusDamage = 1.6f;
                made.AerialKnocksDown = true;
            });

            // Low, so that somebody who jumps its charge passes over all of it.
            const float height = 0.72f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Pan Skate", 0.36f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "PanSkate", 1f, afterimage: false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, SkatePrefabPath, config, visual, bar, null, null, null, null);
        }
    }
}
