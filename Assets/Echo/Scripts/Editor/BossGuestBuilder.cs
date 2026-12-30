using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Session;
using UnityEditor;
using UnityEngine;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts every boss that can fight on open round ground into a scene, unseen until it is called, and keeps the list of small foes. The
    /// models are those the stages have imported; each boss is put together by the builder of its own stage.
    /// </summary>
    public static class BossGuestBuilder
    {
        public const string FoesPath = "Assets/Echo/Config/Foes.asset";
        const string PrefabFolder = "Assets/Echo/Prefabs";

        /// <summary>An enemy's prefab, and no small foe: the Bulwark is a boss.</summary>
        public static readonly IReadOnlyList<string> NoFoes = new[] { "Bulwark" };

        // ---- The bosses -----------------------------------------------------------------------------------------------------

        // The Belfry Stag's four posts, the Leafwings, the Ram's walls and calves: as they stand at home, seen from the middle.
        static readonly Vector2[] StagPosts = { new Vector2(5.4f, 6f), new Vector2(-5.4f, 6f), new Vector2(-5.4f, -6f), new Vector2(5.4f, -6f) };
        static readonly (Vector2 At, float Yaw)[] RamWalls = { (new Vector2(-9f, -4.6f), 12f), (new Vector2(9.6f, -5.8f), -14f), (new Vector2(0.6f, 8f), 3f) };
        static readonly Vector2[] Calves = { new Vector2(-7.5f, 10f), new Vector2(7.5f, 10f), new Vector2(0f, 12.4f) };
        static readonly Vector2[] Cinders = { new Vector2(-5.6f, 0f), new Vector2(5.6f, 0f) };
        const float RamWallHalf = 2.7f, RamCourt = 16.7f, StagCourt = 13.5f;

        /// <param name="middle">Of the floor, on the ground.</param>
        /// <param name="radius">How far it is flat and free (m): 14 in both places.</param>
        /// <param name="hud">Gets their bars, switched off.</param>
        public static BossGuests Build(Transform parent, Vector3 middle, float radius, PlayerJoinManager joinManager, GameObject hud)
        {
            GameObject root = Child("Boss Guests", parent, Vector3.zero);
            var all = new List<Object>();
            Vector3 At(float x, float z) => middle + new Vector3(x, 0f, z);
            Vector3[] Around(Vector2[] places, float share, float up) => places.Select(at => At(at.x * share, at.y * share) + Vector3.up * up).ToArray();

            // They keep a little inside the edge, so that nobody has to follow them off the floor.
            float floor = radius - 0.3f;

            Guest("Mill Hare", 2.6f, rig => MillToSaltcoastBuilder.PlaceHare(rig, joinManager, hud, At(0f, 2f), middle, openGround: floor));
            Guest("Bulwark", 1.4f, rig => Bulwark(rig, At(0f, 3f), joinManager, hud));
            Guest("Customs Machine", 3f, rig => SaltcoastUpperBuilder.PlaceMachine(rig, joinManager, hud, middle, openGround: floor));
            Guest("Guard-lord", 3f, rig =>
            {
                // She keeps to a square inside the round; her water runs out to its edge.
                float half = (radius - 1.2f) * 0.7f;
                return SaltcoastUpperBuilder.PlaceLord(joinManager, hud, rig, TideLockSceneBuilder.Glow(), middle, Square(half), Square(radius), Array.Empty<Vector3>(), guest: true);
            });
            Guest("Belfry Stag", 3.2f, rig =>
            {
                float round = Mathf.Min(StagCourt, floor);
                BelfryStag stag = BelfryStagBuilder.Place(rig, middle, round, Around(StagPosts, round / StagCourt, 0f), joinManager, hud, guest: true);
                Herd(rig, GreenwoodFoeBuilder.Load().leafwing, Around(BelfryStagBuilder.Herd, round / StagCourt, 0.05f), joinManager);
                return stag;
            });
            Guest("Drum Captain", 9f, rig =>
            {
                rig.gameObject.AddComponent<GuestSilence>();
                return DrumCaptainBuilder.Place(rig, middle, radius, At(0f, radius * 0.4f), null, joinManager, hud);
            });
            Guest("Clockhorn Ram", 3f, rig =>
            {
                float share = Mathf.Min(1f, floor / RamCourt);
                ClockhornRamBuilder.WallPlace[] walls = Array.ConvertAll(RamWalls, wall => new ClockhornRamBuilder.WallPlace
                {
                    at = new[] { middle.x + wall.At.x * share, middle.y, middle.z + wall.At.y * share },
                    half = RamWallHalf,
                    yaw = wall.Yaw,
                });
                ClockhornRam ram = ClockhornRamBuilder.Place(rig, middle, Mathf.Min(RamCourt, floor), walls, BuriedPassSceneBuilder.Folder, At(0f, radius), joinManager, hud, guest: true);
                Herd(rig, HighmarchFoeBuilder.Load().ramkin, Around(Calves, share, 0.05f), joinManager);
                return ram;
            });
            Guest("Kiln Pangolin", 4f, rig =>
            {
                KilnPangolin pangolin = KilnPangolinBuilder.Place(rig, middle, floor, joinManager, hud, AshforgeSceneBuilder.Molten(), AshforgeSceneBuilder.StreamMesh(), guest: true);
                Herd(rig, AshforgeFoeBuilder.Load().cinderfin, Around(Cinders, 1f, 0.05f), joinManager);
                return pangolin;
            });
            Guest("Valley Hounds", 7f, rig =>
            {
                // Where they get up when it begins, and where they lie down together when it is over.
                Vector3[] places = { At(-2.2f, 3f), At(2.2f, 3f) };
                ValleyHounds hounds = ValleyHoundsBuilder.PlaceHounds(rig, middle, floor, places, At(0f, radius * 0.5f), 180f, joinManager, hud, guest: true);
                for (int i = 0; i < places.Length; i++)
                {
                    hounds[i].transform.position = places[i];
                }

                return hounds;
            });
            Guest("The Double", 4f, rig =>
            {
                DoubleFight fight = DoubleBuilder.Place(rig, middle, floor);
                Set(fight, ("_joinManager", joinManager), ("_isGuest", true), ("_startsWhenEntered", false));
                return fight;
            });

            var guests = root.AddComponent<BossGuests>();
            Set(guests, ("_guests", all.ToArray()));
            return guests;

            Rect Square(float half) => new Rect(middle.x - half, middle.z - half, half * 2f, half * 2f);

            void Guest(string title, float falls, Func<Transform, Component> place)
            {
                GameObject holder = Child(title, root.transform, Vector3.zero);
                GameObject rig = Child($"{title} Rig", holder.transform, Vector3.zero);
                rig.SetActive(false);
                Component boss = place(rig.transform);
                var guest = holder.AddComponent<BossGuest>();
                GameObject bar = BarOf(boss, rig.transform);
                if (bar != null)
                {
                    bar.name = $"{title} Bar";
                    bar.SetActive(false);
                    Set(guest, ("_bar", bar));
                }

                Set(guest, ("_title", title), ("_joinManager", joinManager), ("_rig", rig), ("_body", Child("Body", holder.transform, middle).transform),
                    ("_falls", falls), ("_shards", ArenaSceneBuilder.DebrisMaterial()), ("_glint", ArenaSceneBuilder.ParryGlintMaterial()));
                all.Add(guest);
            }
        }

        /// <summary>The bar in the HUD a boss was given; null if it has its own with it.</summary>
        static GameObject BarOf(Component boss, Transform rig)
        {
            var bar = (Component)new SerializedObject(boss).FindProperty("_bar").objectReferenceValue;
            return bar.transform.IsChildOf(rig) ? null : bar.gameObject;
        }

        static GuestBulwark Bulwark(Transform rig, Vector3 at, PlayerJoinManager joinManager, GameObject hud)
        {
            var bulwark = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.BossPrefabPath), rig);
            bulwark.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.back));
            var guest = rig.gameObject.AddComponent<GuestBulwark>();
            Set(guest, ("_joinManager", joinManager), ("_bulwark", bulwark.GetComponent<Enemy>()), ("_helper", AssetDatabase.LoadAssetAtPath<GameObject>(ArenaSceneBuilder.LungerPrefabPath).GetComponent<Enemy>()),
                ("_bar", SaltcoastUpperBuilder.Bar(hud, "The Bulwark")), ("_shards", ArenaSceneBuilder.DebrisMaterial()));
            return guest;
        }

        static void Herd(Transform rig, Enemy kind, Vector3[] places, PlayerJoinManager joinManager) =>
            Set(rig.gameObject.AddComponent<GuestHerd>(), ("_joinManager", joinManager), ("_kind", kind), ("_places", places), ("_shards", ArenaSceneBuilder.DebrisMaterial()));

        // ---- The small foes -------------------------------------------------------------------------------------------------

        /// <summary>Easy ones first: whoever fights through the waves meets a new one now and then, and the hardest last.</summary>
        static readonly (string Prefab, string Name, int Weight, int FromWave, bool Shoots, int Most)[] Known =
        {
            ("Lunger", "Lunger", 1, 1, false, 0),
            ("QuayCrab", "Quay Crab", 1, 1, false, 0),
            ("Spitter", "Spitter", 1, 2, true, 2),
            ("PanSkate", "Pan Skate", 1, 2, false, 3),
            ("Pipback", "Pipback", 2, 3, false, 2),
            ("Raker", "Raker", 2, 4, false, 3),
            ("Ramkin", "Ramkin", 2, 4, false, 2),
            ("FrontGuardGold", "Golden Spear", 2, 5, false, 2),
            ("FrontGuardTide", "Tide Spear", 2, 5, false, 2),
            ("Rimebell", "Rimebell", 2, 6, true, 2),
            ("Leafwing", "Leafwing", 2, 6, false, 2),
            ("Slagtoad", "Slagtoad", 2, 7, true, 1),
            ("Cinderfin", "Cinderfin", 2, 7, false, 2),
            ("Snuffwing", "Snuffwing", 1, 8, false, 3),
            ("Snarebloom", "Snarebloom", 2, 8, false, 1),
            ("Hookhand", "Hookhand", 3, 9, false, 2),
            ("Wayguard", "Wayguard", 3, 10, false, 2),
            ("Tollbell", "Tollbell", 3, 10, false, 1),
            ("Stumplash", "Stumplash", 3, 11, false, 1),
            ("Wakeblade", "Wakeblade", 3, 12, false, 2),
            ("Falselight", "Falselight", 4, 13, false, 1),
            ("Gleaner", "Gleaner", 4, 14, false, 1),
        };

        /// <summary>The list, with every foe in it that is missing. What stands in it already is left as it is: it may have been tuned.</summary>
        public static FoeList Foes()
        {
            var list = ArenaSceneBuilder.LoadOrCreateAsset<FoeList>(FoesPath);
            var serialized = new SerializedObject(list);
            SerializedProperty foes = serialized.FindProperty("_foes");
            var there = new HashSet<Object>(list.Foes.Where(foe => foe.Prefab != null).Select(foe => (Object)foe.Prefab));
            foreach ((string prefab, string name, int weight, int fromWave, bool shoots, int most) in Known)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefab}.prefab");
                if (asset == null || !asset.TryGetComponent(out Enemy foe))
                {
                    Debug.LogError($"[Echo] {prefab} has no prefab and can't be among the foes.");
                    continue;
                }

                if (!there.Add(foe))
                {
                    continue;
                }

                foes.arraySize++;
                SerializedProperty one = foes.GetArrayElementAtIndex(foes.arraySize - 1);
                one.FindPropertyRelative("Name").stringValue = name;
                one.FindPropertyRelative("Prefab").objectReferenceValue = foe;
                one.FindPropertyRelative("Weight").intValue = weight;
                one.FindPropertyRelative("FromWave").intValue = fromWave;
                one.FindPropertyRelative("Shoots").boolValue = shoots;
                one.FindPropertyRelative("Most").intValue = most;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(list);
            return list;
        }
    }
}
