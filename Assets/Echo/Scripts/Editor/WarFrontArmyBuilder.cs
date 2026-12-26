using System.Collections.Generic;
using Echo.Enemies;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Who fights on the War Front: the ranks that charge across, the archers at both sides, the two armies locked in the ruined
    /// gate, and the soldiers of both who turn on the party. All of their places are at the top of this file, so that they can
    /// move with the land. <see cref="WarFrontSceneBuilder"/> calls it; numbers for the designer are in
    /// Assets/Echo/Config/WarFront.asset, WarFrontGuard.asset.
    /// </summary>
    static class WarFrontArmyBuilder
    {
        // ---- Where they are ---------------------------------------------------------------------------------------

        /// <summary>
        /// The charging ranks, from south to north. The two of a pair come from opposite sides a little after each other: whoever
        /// slips behind the first meets the second, unless they wait on the ground between.
        /// </summary>
        static readonly (string label, string army, float z, float depth, float from, float to, float delay)[] Ranks =
        {
            ("Gold", "Gold", 238f, 3f, 5f, 21f, 0.6f),
            ("Tide", "Tide", 250f, 3f, 21f, 5f, 1.7f),
            ("Tide Vanguard", "Tide", 233.6f, 2.4f, 21f, 5f, 0f),
            ("Gold Rearguard", "Gold", 254.2f, 2.4f, 5f, 21f, 2.3f),
        };

        /// <summary>
        /// The archers' strips, either side of the safe ground round Z 244: three archers each, outside the field on its rising
        /// edge. <c>from</c> is where they stand, <c>to</c> the far edge of the field.
        /// </summary>
        static readonly (string army, float z, float from, float to, float wait)[] Archers =
        {
            ("Gold", 241.35f, 3.1f, 22f, 0.8f),
            ("Tide", 246.7f, 22.8f, 4f, 2f),
        };

        const float LaneDepth = 2.4f;
        const float ArcherGap = 0.78f;

        /// <summary>The fight fills the gate, from the west to the east jamb, as knots beside each other.</summary>
        const float GateWest = 9.05f, GateEast = 16.95f, GateZ = 259.2f, GateDepth = 2.4f;

        /// <summary>How far into its first round each knot starts (s): the gaps come one after another, not in a row.</summary>
        static readonly float[] KnotsAhead = { 3f, 0f, 6f };

        /// <summary>Who turns on the party: those who are always there, then those who join them for two.</summary>
        static readonly (string name, (string army, float x, float z, float yaw)[] always, (string army, float x, float z, float yaw)[] forTwo)[] Posts =
        {
            ("WarFront Flank", new[] { ("Tide", 17.8f, 244.1f, 215f) }, new[] { ("Gold", 8.2f, 244.1f, 145f) }),
            ("WarFront Gate", new[] { ("Gold", 11f, 265f, 175f), ("Tide", 15.6f, 265.6f, 190f) }, new[] { ("Gold", 13.2f, 267.6f, 180f) }),
            ("Silent Road", new[] { ("Tide", 12.6f, 272f, 190f) }, new[] { ("Gold", 9.8f, 277f, 175f) }),
        };

        // ---- Assets -----------------------------------------------------------------------------------------------

        const string ConfigPath = "Assets/Echo/Config/WarFront.asset";
        const string GuardConfigPath = "Assets/Echo/Config/WarFrontGuard.asset";
        const string ArcherSource = "Art/Blender/Claude/FrontArcher";
        const string ArcherClips = WarFrontSceneBuilder.SoldierFolder + "/FrontArcher_Animations.fbx";
        const string FightClips = "Assets/Echo/Art/Characters/Enemies/Wayguard/Wayguard_Animations.fbx";

        internal static string GuardPrefabPath(string army) => $"Assets/Echo/Prefabs/FrontGuard{army}.prefab";

        static Material Memory(string army) => AssetDatabase.LoadAssetAtPath<Material>($"{WarFrontSceneBuilder.SoldierFolder}/Memory{army}.mat");

        /// <summary>Call it after the soldiers themselves are in.</summary>
        internal static void Import()
        {
            foreach (string thing in new[] { "FrontBow", "FrontArrow" })
            {
                WarFrontSceneBuilder.ImportPerson(ArcherSource, WarFrontSceneBuilder.SoldierFolder, thing, "SD", Memory("Gold"));
            }

            WarFrontSceneBuilder.ImportPersonClips($"{ArcherSource}/FrontArcher_Animations.fbx", ArcherClips);
            BuildGuard("Gold", new Color(0.95f, 0.66f, 0.24f), new Color(1f, 0.88f, 0.55f));
            BuildGuard("Tide", new Color(0.34f, 0.54f, 0.95f), new Color(0.7f, 0.9f, 1f));
        }

        // ---- The soldiers who fight the party ---------------------------------------------------------------------

        /// <summary>
        /// A soldier of the ranks who can be fought: the same body in solid colour, moving like the Wayguard, whose bones it has.
        /// Its spear is shorter than the Wayguard's lance, and it is quicker on its feet.
        /// </summary>
        static void BuildGuard(string army, Color color, Color rim)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{WarFrontSceneBuilder.SoldierFolder}/Front{army}.fbx");
            RuntimeAnimatorController controller = EnemyCharacterBuilder.LoadController("Wayguard");
            if (model == null || controller == null)
            {
                Debug.LogWarning($"[Echo] No model or no moves for the {army} soldiers; run Echo.Editor.HighmarchFoeBuilder.Build first.");
                return;
            }

            const float scale = 1.05f;
            const float height = 1.9f;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MeleeEnemyConfig>(GuardConfigPath, made =>
            {
                made.MaxHealth = 45f;
                made.MoveSpeed = 2.7f;
                made.TurnSpeed = 230f;
                made.Stride = 1.7f * scale;
                made.AggroRange = 9f;
                made.ExtraAttackersTogether = 1;
                made.TurnGapTogether = 0.65f;
                made.AttackSpacing = 0.45f;
                made.KillHeight = -30f;
                made.KnockbackSpeed = 3.5f;
                made.WatchesItsStep = true;

                made.AttackRange = 2.9f;
                made.WindupTime = 0.95f;
                made.WindupLockTime = 0.3f;
                made.WindupStepBack = 0.15f;
                made.ParryCueTime = 0.3f;
                made.StrikeTime = 0.167f;
                made.StrikeLungeDistance = 0.45f;
                made.RecoverTime = 0.9f;
                made.Damage = 14f;
                made.PlayerKnockbackSpeed = 6f;
                // The spear reaches 2.1 m at full stretch.
                made.HitboxCenter = new Vector3(0f, 1f, 1.5f);
                made.HitboxSize = new Vector3(0.5f, 1.3f, 1.4f);

                made.CutRange = 1.3f;
                made.SameAttackLimit = 0;
                made.Cut = new MeleeAttack
                {
                    WindupTime = 0.467f, WindupLockTime = 0.12f, StrikeTime = 0.167f, StepDistance = 0.2f, RecoverTime = 0.733f, Damage = 6f,
                    PlayerKnockbackSpeed = 9f, HitboxCenter = new Vector3(0f, 1f, 0.75f), HitboxSize = new Vector3(1.7f, 1.3f, 1.1f), RecoverStep = -0.9f,
                };

                made.CatchTime = 0.45f;
                made.GuardCover = 180f;
                made.WaitDistance = 3.2f;
                made.CircleSpeed = 1.5f;
                made.RestTime = 0.5f;
                made.LungePierceBonus = 1.5f;
                made.LungeBreaksGuard = true;
                made.ChargedBonusDamage = 1.25f;
            });

            Material body = MillToSaltcoastBuilder.PaintedMaterial($"FrontGuard{army}", outlined: true, WarFrontSceneBuilder.SoldierFolder);
            body.SetColor("_Albedo", color);
            body.SetColor("_RimColor", rim);
            body.SetFloat("_RimStrength", 0.45f);
            body.SetFloat("_OutlineWidth", 0.006f);

            GameObject root = ArenaSceneBuilder.CreateEnemyRoot($"FrontGuard{army}", 0.42f, height, out Transform visual);
            Animator animator = ArenaSceneBuilder.PlaceEnemyModel(model, visual, $"Front{army}", scale, controller);
            foreach (Renderer renderer in animator.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, _ => body);
            }

            var driver = new SerializedObject(root.AddComponent<EnemyAnimator>());
            driver.FindProperty("_animator").objectReferenceValue = animator;
            driver.ApplyModifiedPropertiesWithoutUndo();
            ArenaSceneBuilder.AddEnemyTrail(root, visual, "Spear");
            Material back = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarBack", new Color(0.12f, 0.12f, 0.12f));
            Material fill = ArenaSceneBuilder.LoadOrCreateMaterial("HealthBarFill", new Color(0.4f, 0.9f, 0.4f));
            Transform bar = ArenaSceneBuilder.CreateEnemyHealthBar(root.transform, height + 0.6f, back, fill);
            ArenaSceneBuilder.SaveEnemyPrefab(root, GuardPrefabPath(army), config, visual, bar, null, null, null);
        }

        static Enemy Guard(string army)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardPrefabPath(army));
            return prefab != null ? prefab.GetComponent<Enemy>() : null;
        }

        internal static void PostGuards(PlayerJoinManager joinManager)
        {
            var army = new Dictionary<string, Enemy> { ["Gold"] = Guard("Gold"), ["Tide"] = Guard("Tide") };
            if (army["Gold"] == null || army["Tide"] == null)
            {
                Debug.LogError("[Echo] The War Front's soldiers have no prefab; nobody is posted there.");
                return;
            }

            Transform guards = new GameObject("WarFront Active Soldiers").transform;
            foreach ((string name, (string army, float x, float z, float yaw)[] always, (string army, float x, float z, float yaw)[] forTwo) in Posts)
            {
                HighmarchSceneBuilder.PostGuard(name, guards, joinManager,
                    System.Array.ConvertAll(always, one => (army[one.army], one.x, one.z, one.yaw)),
                    System.Array.ConvertAll(forTwo, one => (army[one.army], one.x, one.z, one.yaw)),
                    called: false, onLand: (x, z) => new Vector3(x, 0f, z));
            }
        }

        // ---- The memory of the battle -----------------------------------------------------------------------------

        internal static WarFront BuildFront(PlayerJoinManager joinManager)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<WarFrontConfig>(ConfigPath);
            var front = new GameObject("First War Front").AddComponent<WarFront>();
            var serialized = new SerializedObject(front);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_ready").objectReferenceValue = WarFrontSceneBuilder.Clip(WarFrontSceneBuilder.ClipsPath, "Ready");
            serialized.FindProperty("_charge").objectReferenceValue = WarFrontSceneBuilder.Clip(WarFrontSceneBuilder.ClipsPath, "Charge");
            SerializedProperty list = serialized.FindProperty("_strips");
            list.arraySize = Ranks.Length;
            for (int i = 0; i < Ranks.Length; i++)
            {
                (string label, string army, float z, float depth, float from, float to, float delay) = Ranks[i];
                var formation = new GameObject($"{label} Rank").transform;
                formation.SetParent(front.transform, false);
                formation.SetPositionAndRotation(new Vector3(from, 0f, z), Quaternion.LookRotation(new Vector3(Mathf.Sign(to - from), 0f, 0f)));
                var soldiers = new List<Object>();
                foreach (Vector2 spot in WarFrontSceneBuilder.Rank)
                {
                    soldiers.Add(WarFrontSceneBuilder.PlaceSoldier($"Front{army}", formation, new Vector3(spot.y, 0f, spot.x), shadows: false));
                }

                formation.gameObject.SetActive(false);
                SerializedProperty strip = list.GetArrayElementAtIndex(i);
                strip.FindPropertyRelative("Z").floatValue = z;
                strip.FindPropertyRelative("Depth").floatValue = depth;
                strip.FindPropertyRelative("FromX").floatValue = from;
                strip.FindPropertyRelative("ToX").floatValue = to;
                strip.FindPropertyRelative("Delay").floatValue = delay;
                strip.FindPropertyRelative("Formation").objectReferenceValue = formation;
                TutorialStretchBuilder.SetArray(strip.FindPropertyRelative("Soldiers"), soldiers);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            BuildArchers(front, config, joinManager);
            BuildFight(front, config, joinManager);
            return front;
        }

        static void BuildArchers(WarFront front, WarFrontConfig config, PlayerJoinManager joinManager)
        {
            var line = new GameObject("Archers").AddComponent<ArcherLine>();
            line.transform.SetParent(front.transform, false);
            var serialized = new SerializedObject(line);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_front").objectReferenceValue = front;
            AnimationClip rest = WarFrontSceneBuilder.Clip(ArcherClips, "Rest");
            serialized.FindProperty("_rest").objectReferenceValue = rest;
            serialized.FindProperty("_draw").objectReferenceValue = WarFrontSceneBuilder.Clip(ArcherClips, "Draw");
            serialized.FindProperty("_loose").objectReferenceValue = WarFrontSceneBuilder.Clip(ArcherClips, "Loose");
            SerializedProperty lanes = serialized.FindProperty("_lanes");
            lanes.arraySize = Archers.Length;
            for (int i = 0; i < Archers.Length; i++)
            {
                (string army, float z, float from, float to, float wait) = Archers[i];
                float way = Mathf.Sign(to - from);
                Transform row = new GameObject($"{army} Archers").transform;
                row.SetParent(line.transform, false);
                var archers = new List<Object>();
                var bows = new List<Object>();
                var nocked = new List<Object>();
                var flying = new List<Object>();
                for (int k = -1; k <= 1; k++)
                {
                    // One of them a step behind, so that they don't stand like a fence.
                    float x = from - way * (k == 0 ? 0.3f : 0f);
                    Transform place = new GameObject($"{army} Archer {k + 2}").transform;
                    place.SetParent(row, false);
                    place.SetPositionAndRotation(OnLand(x, z + k * ArcherGap), Quaternion.LookRotation(new Vector3(way, 0f, 0f)));
                    Animator archer = WarFrontSceneBuilder.PlacePerson(WarFrontSceneBuilder.SoldierFolder, $"Front{army}", place, Vector3.zero, shadows: false, rest);
                    foreach (MeshRenderer part in archer.GetComponentsInChildren<MeshRenderer>())
                    {
                        // The spear stays at home.
                        part.enabled &= !part.name.StartsWith("Spear");
                    }

                    archers.Add(archer);
                    bows.Add(Held("FrontBow", $"Bow {k + 2}", row, army));
                    nocked.Add(Held("FrontArrow", $"Nocked Arrow {k + 2}", row, army));
                    flying.Add(Held("FrontArrow", $"Flying Arrow {k + 2}", row, army));
                }

                SerializedProperty lane = lanes.GetArrayElementAtIndex(i);
                lane.FindPropertyRelative("Z").floatValue = z;
                lane.FindPropertyRelative("Depth").floatValue = LaneDepth;
                // The arrowhead starts a little ahead of the archer.
                lane.FindPropertyRelative("FromX").floatValue = from + way;
                lane.FindPropertyRelative("ToX").floatValue = to;
                lane.FindPropertyRelative("Wait").floatValue = wait;
                lane.FindPropertyRelative("Army").colorValue = army == "Gold" ? new Color(1f, 0.8f, 0.34f) : new Color(0.5f, 0.78f, 1f);
                TutorialStretchBuilder.SetArray(lane.FindPropertyRelative("Archers"), archers);
                TutorialStretchBuilder.SetArray(lane.FindPropertyRelative("Bows"), bows);
                TutorialStretchBuilder.SetArray(lane.FindPropertyRelative("Nocked"), nocked);
                TutorialStretchBuilder.SetArray(lane.FindPropertyRelative("Flying"), flying);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A bow or an arrow, pointing along Z under a holder the archers' script moves.</summary>
        static Transform Held(string model, string name, Transform parent, string army)
        {
            Transform holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            Animator thing = WarFrontSceneBuilder.PlacePerson(WarFrontSceneBuilder.SoldierFolder, model, holder, Vector3.zero, shadows: false, null);
            foreach (Renderer renderer in thing.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = System.Array.ConvertAll(renderer.sharedMaterials, _ => Memory(army));
            }

            Object.DestroyImmediate(thing);
            return holder;
        }

        static void BuildFight(WarFront front, WarFrontConfig config, PlayerJoinManager joinManager)
        {
            AnimationClip idle = WarFrontSceneBuilder.Clip(FightClips, "Idle");
            float width = (GateEast - GateWest) / KnotsAhead.Length;
            for (int i = 0; i < KnotsAhead.Length; i++)
            {
                var knot = new GameObject($"Gate Fight {i + 1}").AddComponent<MeleeKnot>();
                knot.transform.SetParent(front.transform, false);
                knot.transform.position = new Vector3(GateWest + width * (i + 0.5f), 0f, GateZ);
                var ground = knot.gameObject.AddComponent<BoxCollider>();
                // Too high to jump over, and shut against its neighbours.
                ground.center = new Vector3(0f, 1.3f, 0f);
                ground.size = new Vector3(width, 2.6f, GateDepth);

                var gold = new List<Object>();
                var tide = new List<Object>();
                foreach (float row in new[] { -1f, 1f })
                {
                    // Two pairs, one before the other, not quite in line.
                    float shift = row * 0.14f * (i % 2 == 0 ? 1f : -1f);
                    gold.Add(Fighter(knot.transform, "Gold", new Vector3(-0.92f + shift, 0f, row * 0.62f), 1f, idle));
                    tide.Add(Fighter(knot.transform, "Tide", new Vector3(0.92f + shift, 0f, row * 0.62f), -1f, idle));
                }

                var serialized = new SerializedObject(knot);
                serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                serialized.FindProperty("_config").objectReferenceValue = config;
                serialized.FindProperty("_front").objectReferenceValue = front;
                serialized.FindProperty("_ground").objectReferenceValue = ground;
                serialized.FindProperty("_ahead").floatValue = KnotsAhead[i];
                serialized.FindProperty("_idle").objectReferenceValue = idle;
                serialized.FindProperty("_windup").objectReferenceValue = WarFrontSceneBuilder.Clip(FightClips, "Windup");
                serialized.FindProperty("_strike").objectReferenceValue = WarFrontSceneBuilder.Clip(FightClips, "Strike");
                serialized.FindProperty("_fall").objectReferenceValue = WarFrontSceneBuilder.Clip(FightClips, "Death");
                TutorialStretchBuilder.SetArray(serialized.FindProperty("_gold"), gold);
                TutorialStretchBuilder.SetArray(serialized.FindProperty("_tide"), tide);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Animator Fighter(Transform knot, string army, Vector3 at, float way, AnimationClip check)
        {
            Transform place = new GameObject($"{army} Fighter").transform;
            place.SetParent(knot, false);
            place.localPosition = at;
            place.localRotation = Quaternion.LookRotation(new Vector3(way, 0f, 0f));
            return WarFrontSceneBuilder.PlacePerson(WarFrontSceneBuilder.SoldierFolder, $"Front{army}", place, Vector3.zero, shadows: false, check);
        }

        /// <summary>A place on the land beside the field, never below the field itself.</summary>
        static Vector3 OnLand(float x, float z)
        {
            Vector3 place = SaltcoastUpperBuilder.OnLand(x, z);

            // A little into the slope, so that no foot hangs in the air.
            place.y = Mathf.Max(0f, place.y - 0.1f);
            return place;
        }
    }
}
