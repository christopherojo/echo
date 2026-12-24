using System.Collections.Generic;
using Echo.Enemies;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Ashforge's own enemies, from Art/Blender/Claude/AshforgeFoes: the Cinderfin that runs and leaves fire behind it, the
    /// Hookhand that throws its hook, and the Slagtoad that lobs molten metal. Imports their models and clips, makes their
    /// configs (existing ones are kept) and builds their prefabs.
    /// </summary>
    public static class AshforgeFoeBuilder
    {
        public const string CinderfinPrefabPath = "Assets/Echo/Prefabs/Cinderfin.prefab";
        public const string HookhandPrefabPath = "Assets/Echo/Prefabs/Hookhand.prefab";
        public const string SlagtoadPrefabPath = "Assets/Echo/Prefabs/Slagtoad.prefab";
        const string Source = "Art/Blender/Claude/AshforgeFoes";

        // Ashforge reaches from the quay at -3.2 m up to the arch; whatever falls this far has fallen off it.
        const float Bottom = -30f;

        [MenuItem("Echo/Build Ashforge Foes")]
        public static void Build()
        {
            foreach (string name in new[] { "Cinderfin", "Hookhand", "Slagtoad" })
            {
                HighmarchFoeBuilder.Import(Source, name);
            }

            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            BuildCinderfin(back, fill);
            BuildHookhand(back, fill);
            BuildSlagtoad(back, fill);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The prefabs as they were last built; null for one that hasn't been.</summary>
        public static (Enemy cinderfin, Enemy hookhand, Enemy slagtoad) Load()
        {
            return (LoadPrefab(CinderfinPrefabPath), LoadPrefab(HookhandPrefabPath), LoadPrefab(SlagtoadPrefabPath));
        }

        static Enemy LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        /// <summary>Opens its sail and dashes, turns, and dashes again, with fire where it ran. The open sail breaks a smash.</summary>
        static void BuildCinderfin(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Cinderfin.asset", made =>
            {
                made.MaxHealth = 44f;
                made.MoveSpeed = 4f;
                made.TurnSpeed = 460f;
                made.Stride = 2.6f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.AttackTurnGap = 0.8f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KnockbackSpeed = 4f;
                made.HitLandedStop = 0.08f;

                made.Charges = true;
                made.WatchesItsStep = true;
                made.AttackRange = 6f;
                made.WindupTime = 0.8f;
                made.WindupLockTime = 0.2f;
                made.WindupStepBack = 0.2f;
                made.ParryCueTime = 0f;
                made.StrikeTime = 0.5f;
                made.StrikeLungeDistance = 6.5f;
                made.ChargeStride = 9.3f;
                made.ChargeRuns = 2;
                made.ExtraRunsTogether = 1;
                made.NextRunWindupTime = 0.5f;
                made.RecoverTime = 1.1f;
                made.RecoverStep = 0.8f;
                made.WallDazeTime = 1.867f;
                made.Damage = 13f;
                made.PlayerKnockbackSpeed = 7f;
                made.HitboxCenter = new Vector3(0f, 0.5f, 0.7f);
                made.HitboxSize = new Vector3(0.9f, 0.9f, 1.1f);
                made.GuardCover = 120f;
                made.CatchTime = 0.45f;
                made.DustLight = new Color(0.66f, 0.55f, 0.52f);
                made.DustShade = new Color(0.45f, 0.35f, 0.36f);

                made.WakeRadius = 0.8f;
                made.WakeSpacing = 1.05f;
                made.WakeTime = 1.7f;
                made.WakeDamage = 5f;

                made.CutRange = 0f;
                made.SameAttackLimit = 0;
                made.WaitDistance = 5f;
                made.CircleSpeed = 2.6f;
                made.RestTime = 1.3f;
                made.FlankDashBonus = 1.6f;
            });

            const float height = 1f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Cinderfin", 0.5f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Cinderfin", 1f, afterimage: false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, CinderfinPrefabPath, config, visual, bar, null, null, null, null);
            Burns(prefab, "Cinderfin");
        }

        /// <summary>Keeps off and throws its hook along a line. Up close it sweeps it round. It catches smashes on its chain.</summary>
        static void BuildHookhand(Material back, Material fill)
        {
            const float scale = 1.08f;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>("Assets/Echo/Config/Hookhand.asset", made =>
            {
                made.MaxHealth = 55f;
                made.MoveSpeed = 2.6f;
                made.TurnSpeed = 240f;
                made.Stride = 2.6f;
                made.AggroRange = 11f;
                made.DisengageRange = 18f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.5f;
                made.KillHeight = Bottom;
                made.KnockbackSpeed = 4.5f;
                made.ParriedStaggerDuration = 1.6f;
                made.WatchesItsStep = true;

                made.Casts = true;
                made.Hooks = true;
                made.CastRadius = 0.5f;
                made.AttackRange = 6.2f;
                made.WindupTime = 1f;
                made.WindupLockTime = 0.28f;
                made.WindupStepBack = 0.25f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.36f;
                made.StrikeLungeDistance = 7f;
                made.RecoverTime = 1.25f;
                made.Damage = 15f;
                made.PlayerKnockbackSpeed = 20f;

                made.CutRange = 2.3f;
                made.SameAttackLimit = 0;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.62f, WindupLockTime = 0.14f, StrikeTime = 0.2f, StepDistance = 0.5f, RecoverTime = 0.8f, Damage = 12f,
                    PlayerKnockbackSpeed = 7f, HitboxCenter = new Vector3(0f, 0.95f, 0.75f), HitboxSize = new Vector3(3.3f, 1.3f, 2.1f), RecoverStep = -0.9f,
                };

                made.CatchTime = 0.45f;
                made.GuardCover = 200f;
                made.WaitDistance = 5f;
                made.CircleSpeed = 1.8f;
                made.RestTime = 0.7f;
                made.LungePierceBonus = 1.45f;
                made.LungeBreaksGuard = true;
            });

            const float height = 1.9f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Hookhand", 0.45f, height, out Transform visual);
            ArenaSceneBuilder.AddEnemyModel(root, visual, "Hookhand", scale, afterimage: false);
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "HookhandHook");
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.6f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, HookhandPrefabPath, config, visual, bar, null, null, null, null);
            Material painted = MaterialOf("Hookhand", "painted");
            Set(prefab, ("_hook", ArenaSceneBuilder.FindChild(prefab.transform, "HookhandHook")), ("_link", Link()), ("_linkMaterial", painted));
        }

        /// <summary>Squats at a distance and lobs a ladleful at where you are, one at each of you. Its pot spills when it dies.</summary>
        static void BuildSlagtoad(Material back, Material fill)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<RangedEnemyConfig>("Assets/Echo/Config/Slagtoad.asset", made =>
            {
                made.MaxHealth = 48f;
                made.MoveSpeed = 1.5f;
                made.TurnSpeed = 150f;
                made.AggroRange = 13f;
                made.DisengageRange = 18f;
                made.KillHeight = Bottom;
                made.AttackSpacing = 0.8f;
                made.ExtraAttackersTogether = 0;
                made.TurnGapTogether = 0.65f;
                made.KnockbackSpeed = 1.5f;

                made.PreferredMinDistance = 3.5f;
                made.PreferredMaxDistance = 10.5f;
                made.AimTime = 0.9f;
                made.AimLockTime = 0.2f;
                made.RecoverTime = 0.8f;
                made.ShotInterval = 3.4f;
                made.ChargeSwell = 0.1f;
                made.LaserDamage = 12f;
                made.PlayerKnockbackSpeed = 5f;
                made.Lobs = true;
                made.OpenSmashBonus = 1.6f;
            });

            const float scale = 1.05f, height = 1.05f;
            GameObject root = ArenaSceneBuilder.CreateEnemyRoot("Slagtoad", 0.62f, height, out Transform visual);
            Animator animator = ArenaSceneBuilder.AddEnemyModel(root, visual, "Slagtoad", scale, afterimage: false);
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.75f, back, fill);
            Enemy prefab = ArenaSceneBuilder.SaveEnemyPrefab(root, SlagtoadPrefabPath, config, visual, bar,
                ArenaSceneBuilder.FindChild(animator.transform, "muzzle"), null, null, null);
            Burns(prefab, "Slagtoad");
        }

        static void Burns(Enemy prefab, string name)
        {
            Set(prefab, ("_molten", AshforgeSceneBuilder.Molten()), ("_moltenGlow", MaterialOf(name, "echo")));
        }

        static Material MaterialOf(string name, string kind)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { $"{EnemyCharacterBuilder.Root}/{name}/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.name.EndsWith(kind))
                {
                    return material;
                }
            }

            throw new System.InvalidOperationException($"{name} has no {kind} material.");
        }

        /// <summary>One link lying along Z, 0.175 m long, so that it reaches through its neighbours.</summary>
        static Mesh Link()
        {
            const int Round = 10, Thick = 5;
            const float Long = 0.0875f, Wide = 0.052f, Wire = 0.0155f;
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            for (int i = 0; i < Round; i++)
            {
                float a = i * Mathf.PI * 2f / Round;
                var middle = new Vector3(Mathf.Sin(a) * (Wide - Wire), 0f, Mathf.Cos(a) * (Long - Wire));
                Vector3 outward = new Vector3(Mathf.Sin(a) / Wide, 0f, Mathf.Cos(a) / Long).normalized;
                for (int k = 0; k < Thick; k++)
                {
                    float b = k * Mathf.PI * 2f / Thick;
                    points.Add(middle + (outward * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b)) * Wire);
                    float light = 0.75f + 0.35f * Mathf.Sin(b);
                    colors.Add(new Color(0.108f * light, 0.073f * light, 0.078f * light, 1f));
                    int next = (i + 1) % Round, turn = (k + 1) % Thick;
                    int p = i * Thick + k, q = next * Thick + k, r = next * Thick + turn, s = i * Thick + turn;
                    triangles.AddRange(new[] { p, s, q, q, s, r });
                }
            }

            string path = $"{EnemyCharacterBuilder.Root}/Hookhand/HookhandLink.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "HookhandLink" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void Set(Enemy prefab, params (string field, Object value)[] parts)
        {
            var serialized = new SerializedObject(prefab);
            foreach ((string field, Object value) in parts)
            {
                serialized.FindProperty(field).objectReferenceValue = value != null ? value : throw new System.InvalidOperationException($"{prefab.name}: nothing for {field}.");
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(prefab.gameObject);
        }
    }
}
