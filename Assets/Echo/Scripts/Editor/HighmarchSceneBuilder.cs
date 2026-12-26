using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Highmarch's road: a whole mountain stage sculpted as one land (docs/DECISIONS.md D51), with a camp in the
    /// gorge, a watch rock and an ice cave to look into, and guards in all of it. The land is Art/Blender/Claude/HighmarchLand,
    /// at Unity's own coordinates; its ground is what people walk on, and its places.json says where the moving parts go.
    /// Not part of the campaign. Run with -executeMethod Echo.Editor.HighmarchSceneBuilder.Build.
    /// </summary>
    public static class HighmarchSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Highmarch.unity";
        const string Source = "Art/Blender/Claude/HighmarchLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/HighmarchLand";
        const string PolishSource = "Art/Blender/Antigravity/SaltHighPolish/FBX";
        const string PolishFolder = "Assets/Echo/Art/Environments/SaltHighPolish";
        const string PolishGate = "HM_Polish_Gate";
        const string SeatedGateMeshPath = PolishFolder + "/HM_GateHouse_Seated.asset";

        static readonly string[] Modules = { "HM_Land", "HM_Cliff", "HM_Stone", "HM_Plants", "HM_Light", "HM_Far", "HM_Sky", "HM_Cloud", "HM_Cable", "HM_Rail",
            "HM_Glow", "HM_Day", "HM_CaveTop", "HM_GateHouse", "HM_GateCloth", "HM_GateLight", "HM_MouthRock", "HM_MouthDeep", "HM_MouthIn" };
        static readonly string[] BackdropShadowExclusions =
        {
            "HM_Land", "HM_Cliff", "HM_CaveTop", "HM_GateCloth", "HM_Plants",
            "HM_Light", "HM_Far", "HM_Sky", "HM_Cloud", "HM_Cable", "HM_Glow", "HM_Day", "HM_GateLight",
            "HM_MouthRock", "HM_MouthDeep", "HM_MouthIn",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/HighmarchLand/" };

        const string Car = "HM_Car", Board = "HM_Board", LiftFloor = "HM_LiftFloor", Wheel = "HM_Wheel", Lever = "HM_Lever", Parcel = "HM_Parcel";
        static readonly string[] Leaves = { "HM_LeafL", "HM_LeafR" };
        static readonly string[] Parts =
        {
            Car, Board, LiftFloor, Wheel, Lever, Parcel, Leaves[0], Leaves[1],
            "HM_IceLever", "HM_IceWheel", "HM_Puddle", "HM_Chain", "HM_YardLeaf", "HM_YardPost", "HM_KeepLeaf", "HM_KeepBar", "HM_WinchWeight", "HM_WinchSnow",
        };

        public static readonly Vector3 SpawnPosition = new Vector3(-0.6f, 0.05f, 0.4f);
        static readonly Vector3 Turn = new Vector3(38f, 10f, 41.4f);
        static readonly Vector3 Tarn = new Vector3(5.6f, 14.5f, 58f);
        /// <summary>The opening behind the keep's inner doors.</summary>
        static readonly Vector3 WayOut = new Vector3(32f, 27.6f, 151.9f);
        static readonly Vector3 CaveStart = new Vector3(-5.9f, 13.4f, 74.6f);
        static readonly Vector3 StairFoot = new Vector3(32f, 18f, 86f);
        static readonly Vector3 Forecourt = new Vector3(32f, 25.5f, 110f);
        static readonly Vector3 Passage = new Vector3(32f, 25.5f, 123f);

        // ---- What build.py wrote down (places.json) --------------------------------------------------------------

        [Serializable]
        sealed class Places
        {
            public BoardPlace[] boards;
            public BridgePlace[] bridges;
            public SolidPlace[] solids;
            public LampPlace[] lamps;
            public LiftPlace lift;
            public WinchPlace winch;
            public CablePoint[] cablePoints;
        }

        [Serializable]
        sealed class BoardPlace
        {
            public string bridge;
            public float[] at;
            public float yaw, pitch, wide;
        }

        [Serializable]
        sealed class BridgePlace
        {
            public string name;
            public float[] from, to, fromBank, toBank;
            public float halfWidth;
        }

        [Serializable]
        internal sealed class SolidPlace
        {
            public float[] at, size;
            public float yaw;
        }

        [Serializable]
        sealed class LampPlace
        {
            public float[] at;
            public float reach;
            public string kind;
        }

        [Serializable]
        sealed class LiftPlace
        {
            public float[] area;
            public float bottom, top;
        }

        [Serializable]
        sealed class WinchPlace
        {
            public float[] wheel;
            public CablePoint[] levers;
        }

        [Serializable]
        sealed class CablePoint
        {
            public float[] at;
        }

        internal static Vector3 At(float[] point) => new Vector3(point[0], point[1], point[2]);

        [MenuItem("Echo/Build Highmarch Road")]
        public static void Build()
        {
            Import();
            HighmarchFoeBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            var config = ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>("Assets/Echo/Config/Highmarch.asset");
            config.OneShotTrigger = true;
            config.OneShotDropTime = 0.5f;
            EditorUtility.SetDirty(config);
            Transform land = new GameObject("Highmarch Land").transform;
            Transform cars = new GameObject("Cable Cars").transform;
            PlaceLand(land, cars, places);
            PlaceGoods(new GameObject("Highmarch Goods").transform);
            Physics.SyncTransforms();

            View("Landing", joinManager, SpawnPosition, 0.5f, 22f, 0.6f);
            View("Turn", joinManager, Turn, 0.5f, 23f, 0.58f);
            View("Forecourt", joinManager, Forecourt, 3f, 19f, 0.55f);
            int order = 0;
            foreach ((string name, Vector3 place) in new[]
            {
                ("Cave", CaveStart), ("Gate", Passage),
            })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", place, ++order);
            }

            CaveWay.WalkOn(WarFrontSceneBuilder.CreateExit(null, joinManager, hud, CaveWay.Leave(WayOut, 4.6f, 13f), Echo.Menus.SceneNames.BuriedPass, null));

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Road Message", 1f, -225f);
            Transform parts = new GameObject("Highmarch Parts").transform;
            BuildBridges(parts, places, joinManager, config);
            BuildLift(parts, places.lift, joinManager, config);
            HeavyGate gate = BuildGate(parts, land, joinManager, config);
            Transform guards = new GameObject("Highmarch Guards").transform;
            GuardPost[] relief = PostGuards(guards, joinManager, out GuardPost winchHallGuard, out GuardPost yardGuard);
            // One can fall off the road, but not in the cave, the lift's shaft, the gatehouse or the keep.
            CliffEdgeBuilder.Open(land, "HM_Rail", new[] { "HM_Cliff", "HM_Stone", "HM_GateHouse" }, new[]
            {
                Rect.MinMaxRect(-42f, 69f, -4.5f, 115f), Rect.MinMaxRect(2.4f, -13.6f, 7.6f, -2.4f), Rect.MinMaxRect(20f, 114.5f, 44f, 128f), Rect.MinMaxRect(20f, 142.4f, 44f, 160f),
                // Behind these the ground goes on as high as the road, and one got away into the hills: the start's parapet, the turn's boulders, the forecourt's wall.
                Rect.MinMaxRect(-9f, -5f, -3.4f, 13f), Rect.MinMaxRect(-1.5f, 11f, 4.6f, 13f), Rect.MinMaxRect(-8f, 52.9f, -2.9f, 58f), Rect.MinMaxRect(20f, 128f, 21.4f, 142.4f),
            }, joinManager, config, guards.GetComponentsInChildren<GuardPost>(), Folder);
            BuildInnerDoubleDoors(parts, joinManager, config, yardGuard);
            BuildYardDoor(parts, joinManager, config, yardGuard);
            CaveWay.Build(land, "Keep Passage", WayOut, width: 4.6f, height: 4.6f, length: 13f, rock: null, PolishFolder);
            Winch winch = BuildWinch(parts, places.winch, joinManager, config, gate, relief, winchHallGuard);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyPeaks();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1400f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -5f; // the camp lies at -7.5
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -9.4f;
            mist.FindProperty("_depth").floatValue = 6f;
            mist.ApplyModifiedPropertiesWithoutUndo();
            GameObject snow = Snowfall(camera.transform);
            CavePassage cave = BuildCave(parts, land, places, joinManager, hud, new[] { snow, cars.gameObject }, camera.transform);
            var winchSo = new SerializedObject(winch);
            winchSo.FindProperty("_cavePassage").objectReferenceValue = cave;
            winchSo.ApplyModifiedPropertiesWithoutUndo();
            BuildNotice(parts, joinManager, winch, gate);
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);
            MoveDoorBuilder.BuildLog(joinManager);
            LamplighterStages.Highmarch(joinManager);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Highmarch's road written to {ScenePath}");
        }

        static void OptimizeScene(Scene scene)
        {
            Transform[] roots = System.Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(roots, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            // Baked into one still mesh these would turn in the rules only, and be seen shut for ever.
            foreach (MonoBehaviour mover in roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Where(one => one is HeavyGate || one is YardDoor || one is HighmarchInnerDoor || one is WinchIce || one is WinchShow))
            {
                dynamicRoots.UnionWith(mover.GetComponentsInChildren<Transform>(true));
            }

            int cleared = ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            int batched = 0;
            foreach (Transform root in roots)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] Highmarch optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["HM_painted"] = MillToSaltcoastBuilder.PaintedMaterial("HM_painted", outlined: true, Folder),
                ["HM_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("HM_leafy", outlined: false, Folder),
                ["HM_far"] = MillToSaltcoastBuilder.PaintedMaterial("HM_far", outlined: false, Folder),
                ["HM_sky"] = Unshaded("HM_sky", Color.white),
                ["HM_light"] = Unshaded("HM_light", new Color(2.1f, 1.08f, 0.6f)),
                ["HM_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("HM_cloud", outlined: false, Folder),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("HM_ground", outlined: false, Folder);
            materials["HM_unseen"] = ground;
            materials["HM_dark"] = MillToSaltcoastBuilder.ModelMaterial("HM_dark", "Echo/Cave", Folder);
            materials["HM_glow"] = Unshaded("HM_glow", new Color(1.5f, 1.7f, 1.9f));
            foreach (string name in new[] { "HM_glow", "HM_light", "HM_sky" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material snowy in new[] { materials["HM_painted"], materials["HM_leafy"], materials["HM_far"], ground })
            {
                // Shade on snow is blue, and never dark.
                snowy.SetFloat("_ShadowTint", 0.72f);
                snowy.SetColor("_ShadowHue", new Color(0.8f, 0.9f, 1.16f));
            }

            Material cloud = materials["HM_cloud"];
            cloud.SetFloat("_ShadowTint", 0.93f);
            cloud.SetColor("_ShadowHue", new Color(0.9f, 0.96f, 1.06f));
            cloud.SetFloat("_Threshold", 0.12f);
            foreach (string name in new[] { "HM_far", "HM_sky" })
            {
                materials[name].SetFloat("_Haze", 0f);
            }

            cloud.SetFloat("_Haze", 0.35f);
            foreach (string module in Modules)
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "HM_Land" || module == "HM_Cliff" || module == "HM_CaveTop" || module == "HM_MouthRock" || module == "HM_MouthIn")
                {
                    own["HM_painted"] = ground; // its shade is painted on; an outline would draw every fold and chip of the rock
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            foreach (string part in Parts)
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/{part}.fbx", $"{Folder}/{part}.fbx", materials);
            }

            ArenaSceneBuilder.EnsureFolder(PolishFolder);
            MillToSaltcoastBuilder.ImportModel(
                $"{PolishSource}/{PolishGate}.fbx",
                $"{PolishFolder}/{PolishGate}.fbx",
                new Dictionary<string, Material> { ["HM_painted"] = materials["HM_painted"] });
        }

        internal static Material Unshaded(string name, Color color, string folder = Folder)
        {
            Material material = MillToSaltcoastBuilder.PaintedMaterial(name, outlined: false, folder);
            material.SetFloat("_ShadowTint", 1f);
            material.SetColor("_ShadowHue", Color.white);
            material.SetColor("_Albedo", color);
            return material;
        }

        static void PlaceLand(Transform land, Transform cars, Places places)
        {
            PlaceModules(land, Modules, "HM_Land", "HM_Rail", new[] { "HM_Sky", "HM_Cloud", "HM_Far", "HM_Light", "HM_Cable", "HM_Glow", "HM_Day", "HM_GateLight", "HM_MouthDeep" }, places.solids, Folder);
            SeatProtrudingArchJambStone(land);
            TrimBridgeOverlapAndBakedInnerDoors(land);
            WarFrontSceneBuilder.PlaceGround(PolishGate, land, PolishFolder);

            // The cable hangs between the second and the third of its points: the two pylons.
            Vector3 lower = At(places.cablePoints[1].at);
            Vector3 upper = At(places.cablePoints[2].at);
            for (int i = 0; i < 2; i++)
            {
                Vector3 beside = Vector3.right * (-3.8f * i);
                GameObject car = MillToSaltcoastBuilder.Place(Car, cars, lower + beside, 0f, Folder);
                var serialized = new SerializedObject(car.AddComponent<CableCar>());
                serialized.FindProperty("_from").vector3Value = lower + beside;
                serialized.FindProperty("_to").vector3Value = upper + beside;
                serialized.FindProperty("_sag").floatValue = (upper - lower).magnitude * 0.028f;
                serialized.FindProperty("_start").floatValue = 0.12f + 0.5f * i;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// Seats the single masonry wall block that protrudes past the right arch jamb (x in [34.16, 34.72], y in [28.06, 28.71])
        /// cleanly flush into the right arch jamb without mutating HM_GateHouse.fbx.
        /// </summary>
        static void SeatProtrudingArchJambStone(Transform land)
        {
            Transform gateHouse = land.Find("HM_GateHouse");
            if (gateHouse == null)
            {
                return;
            }

            MeshFilter mf = gateHouse.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                return;
            }

            Mesh seated = Object.Instantiate(mf.sharedMesh);
            seated.name = "HM_GateHouse_Seated";
            Vector3[] verts = seated.vertices;
            int moved = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = mf.transform.TransformPoint(verts[i]);
                if (w.x > 34.0f && w.x < 34.72f && w.y > 27.95f && w.y < 28.80f && w.z > 118.85f && w.z < 119.75f)
                {
                    w.x = 34.72f;
                    verts[i] = mf.transform.InverseTransformPoint(w);
                    moved++;
                }
            }

            if (moved == 0)
            {
                Object.DestroyImmediate(seated);
                return;
            }

            seated.vertices = verts;
            seated.RecalculateBounds();
            ArenaSceneBuilder.EnsureFolder(PolishFolder);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(SeatedGateMeshPath) != null)
            {
                AssetDatabase.DeleteAsset(SeatedGateMeshPath);
            }

            AssetDatabase.CreateAsset(seated, SeatedGateMeshPath);
            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(SeatedGateMeshPath);
            Debug.Log($"[Echo] Seated protruding Highmarch right arch jamb block ({moved} verts -> {SeatedGateMeshPath})");
        }

        /// <summary>
        /// Non-destructively strips two legacy baked artifacts from HM_Stone (saving HM_Stone_Trimmed.asset):
        /// 1) The overlapping last plank strip of High Bridge jutting over the stone stairs (04_highmarch_bridge_stairs_overlap.jpg).
        /// 2) The baked fake golden double-door leaves at DOOR_Z = 151.6 so real solid hinged doors can swing open there.
        /// </summary>
        static void TrimBridgeOverlapAndBakedInnerDoors(Transform land)
        {
            Transform stone = land.Find("HM_Stone");
            if (stone == null)
            {
                return;
            }

            MeshFilter mf = stone.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                return;
            }

            Mesh src = mf.sharedMesh;
            Vector3[] verts = src.vertices;
            Color[] cols = src.colors;
            int[] tris = src.triangles;
            var kept = new List<int>(tris.Length);
            int removedBridge = 0, removedDoor = 0;

            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = mf.transform.TransformPoint(verts[tris[i]]);
                Vector3 b = mf.transform.TransformPoint(verts[tris[i + 1]]);
                Vector3 c = mf.transform.TransformPoint(verts[tris[i + 2]]);
                Vector3 cen = (a + b + c) / 3f;

                // High Bridge runs east to x=31.75 overlapping the stone stair edge (x=28.0); Long Bridge clips the east steps (x~34.8..36.2).
                // Distinguish timber/plank/post geometry from PAVE stair slabs (PAVE max r/b <= 1.29, wide along X) so zero stone steps are eaten.
                bool inHighBridgeOverlap = cen.x > 27.75f && cen.x < 32.1f && cen.y > 17.35f && cen.y < 19.35f && cen.z > 80.7f && cen.z < 84.95f;
                bool inLongBridgeOverlap = cen.x > 34.2f && cen.x < 36.2f && cen.y > 17.35f && cen.y < 19.35f && cen.z > 82.0f && cen.z < 85.4f;
                if (inHighBridgeOverlap || inLongBridgeOverlap)
                {
                    bool isWarmTimber = false;
                    bool isDarkTimber = false;
                    if (cols != null && cols.Length == verts.Length)
                    {
                        Color avg = (cols[tris[i]] + cols[tris[i + 1]] + cols[tris[i + 2]]) / 3f;
                        isWarmTimber = (avg.r > avg.b * 1.36f && avg.r > 0.07f) || (avg.r > avg.b + 0.09f && avg.r > 0.14f);
                        isDarkTimber = (avg.r + avg.g + avg.b) < 0.18f;
                    }

                    float dx = Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                    float dz = Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                    bool isHighBridgePlank = inHighBridgeOverlap && cen.y > 17.80f && cen.y < 18.06f && dx < 0.55f && dz > 0.70f;
                    bool isBridgePost = inHighBridgeOverlap && dx < 0.24f && dz < 0.24f;
                    bool isSmallDarkSmudge = inHighBridgeOverlap && isDarkTimber && dx < 0.6f && dz < 0.6f;
                    bool isBridgeRailAbove = inHighBridgeOverlap && cen.y > 18.07f && cen.x < 32.1f;
                    if (isWarmTimber || isHighBridgePlank || isBridgePost || isSmallDarkSmudge || isBridgeRailAbove)
                    {
                        removedBridge++;
                        continue;
                    }
                }

                // Also strip the keep back wall behind the doorway so players see cleanly into the dark Buried Pass tunnel.
                bool inBakedDoubleDoors = cen.x > 30.08f && cen.x < 33.92f && cen.y > 27.55f && cen.y < 32.02f && cen.z > 151.6f && cen.z < 158.2f;
                if (inBakedDoubleDoors)
                {
                    removedDoor++;
                    continue;
                }

                kept.Add(tris[i]);
                kept.Add(tris[i + 1]);
                kept.Add(tris[i + 2]);
            }

            if (removedBridge == 0 && removedDoor == 0)
            {
                return;
            }

            Mesh trimmed = Object.Instantiate(src);
            trimmed.name = "HM_Stone_Trimmed";
            trimmed.triangles = kept.ToArray();
            trimmed.RecalculateBounds();
            const string trimmedPath = PolishFolder + "/HM_Stone_Trimmed.asset";
            ArenaSceneBuilder.EnsureFolder(PolishFolder);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(trimmedPath) != null)
            {
                AssetDatabase.DeleteAsset(trimmedPath);
            }

            AssetDatabase.CreateAsset(trimmed, trimmedPath);
            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(trimmedPath);
            Debug.Log($"[Echo] Trimmed HM_Stone: removedBridgeTris={removedBridge}, removedBakedDoorTris={removedDoor}");
        }

        /// <summary>Small moving things throw no shadow: every one of them would be drawn twice.</summary>
        internal static void NoShadows(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>A leaf on its hinge, drawn from there toward +x; <paramref name="mirrored"/> toward -x.</summary>
        static Transform HangLeaf(string name, string module, Transform parent, Vector3 hinge, float yaw, bool mirrored)
        {
            Transform holder = Child(name, parent, hinge, Quaternion.Euler(0f, yaw, 0f)).transform;
            Transform drawn = Child("Leaf", holder, hinge, holder.rotation).transform;
            ClockhornRamBuilder.Part(module, drawn, Folder);
            drawn.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);
            return holder;
        }

        /// <summary>The keep's own doors at the end, barred by a beam until the yard's guards are beaten.</summary>
        static void BuildInnerDoubleDoors(Transform parts, PlayerJoinManager joinManager, HighmarchConfig config, GuardPost yardGuard)
        {
            const float wide = 1.9f, tall = 4.4f;
            var middle = new Vector3(32f, 27.6f, 152.2f);
            GameObject root = Child("Highmarch Inner Doors", parts, middle);
            var hinges = new Transform[2];
            var blocks = new BoxCollider[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                hinges[i] = HangLeaf(i == 0 ? "Left Hinge" : "Right Hinge", "HM_KeepLeaf", root.transform, middle + Vector3.right * (side * wide), 0f, mirrored: i == 1);
                blocks[i] = hinges[i].gameObject.AddComponent<BoxCollider>();
                blocks[i].center = new Vector3(-side * wide * 0.5f, tall * 0.5f, 0f);
                blocks[i].size = new Vector3(wide, tall, 0.28f);
            }

            GameObject bar = Child("Bar", root.transform, middle + new Vector3(0f, 1.95f, -0.34f));
            ClockhornRamBuilder.Part("HM_KeepBar", bar.transform, Folder);

            NoShadows(root.transform);
            var so = new SerializedObject(root.AddComponent<HighmarchInnerDoor>());
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_yardGuard").objectReferenceValue = yardGuard;
            so.FindProperty("_leftHinge").objectReferenceValue = hinges[0];
            so.FindProperty("_rightHinge").objectReferenceValue = hinges[1];
            so.FindProperty("_leftBlock").objectReferenceValue = blocks[0];
            so.FindProperty("_rightBlock").objectReferenceValue = blocks[1];
            so.FindProperty("_bar").objectReferenceValue = bar.transform;
            so.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The low doors between the gate's passage and the yard. They stand open along the passage's walls.</summary>
        static void BuildYardDoor(Transform parts, PlayerJoinManager joinManager, HighmarchConfig config, GuardPost yardGuard)
        {
            const float west = 29.4f, east = 34.6f, floor = 25.5f, line = 125.7f;
            GameObject root = Child("Yard Door", parts, new Vector3((west + east) * 0.5f, floor, line));
            foreach (float x in new[] { west - 0.3f, east + 0.3f })
            {
                ClockhornRamBuilder.Part("HM_YardPost", Child("Post", root.transform, new Vector3(x, floor, line)).transform, Folder);
            }

            var so = new SerializedObject(root.AddComponent<YardDoor>());
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_guard").objectReferenceValue = yardGuard;
            so.FindProperty("_left").objectReferenceValue = HangLeaf("Left Hinge", "HM_YardLeaf", root.transform, new Vector3(west, floor, line), 90f, mirrored: false);
            so.FindProperty("_right").objectReferenceValue = HangLeaf("Right Hinge", "HM_YardLeaf", root.transform, new Vector3(east, floor, line), -90f, mirrored: true);
            NoShadows(root.transform);
            so.FindProperty("_block").objectReferenceValue = Block("Yard Door Block", root.transform, new Vector3(west - 0.3f, floor - 0.5f, line - 0.3f), new Vector3(east + 0.3f, floor + 4.5f, line + 0.3f)).GetComponent<Collider>();
            so.FindProperty("_insideZ").floatValue = line + 0.5f;
            so.FindProperty("_slamZ").floatValue = line + 2.6f;
            so.FindProperty("_farZ").floatValue = 133.5f;
            so.FindProperty("_middle").vector3Value = new Vector3(32f, floor, 134f);
            so.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Mesh CreateVertexColoredBox(string name, Color color, string assetPath)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);
            mesh.name = name;
            var colors = new Color[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = color;
            }

            mesh.colors = colors;
            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(assetPath));
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        /// <summary>A sculpted land: its modules at the origin, a mesh for its ground and its unseen edge, boxes for what stands on it.</summary>
        /// <param name="lit">Modules that neither throw a shadow nor take one.</param>
        internal static void PlaceModules(Transform land, string[] modules, string ground, string rail, string[] lit, SolidPlace[] solids, string folder)
        {
            foreach (string module in modules)
            {
                WarFrontSceneBuilder.PlaceGround(module, land, folder);
            }

            // Large ground comes in tiles: the module itself, and others with a number behind its name.
            foreach (string module in modules.Where(name => name == rail || name == ground || name.StartsWith(ground + "_")))
            {
                foreach (MeshFilter filter in land.Find(module).GetComponentsInChildren<MeshFilter>())
                {
                    filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    filter.GetComponent<Renderer>().enabled = module != rail;
                }
            }

            foreach (string module in lit)
            {
                foreach (Renderer renderer in land.Find(module).GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }

            foreach (SolidPlace place in solids)
            {
                var solid = new GameObject("Solid").AddComponent<BoxCollider>();
                solid.transform.SetParent(land, false);
                solid.transform.SetPositionAndRotation(At(place.at), Quaternion.Euler(0f, place.yaw, 0f));
                solid.size = At(place.size);
            }
        }

        static Vector3 OnLand(float x, float z) => OnLand(x, z, "Highmarch Land");

        /// <summary>The ground itself at a place, seen from above.</summary>
        internal static Vector3 OnLand(float x, float z, string land)
        {
            Vector3 best = new Vector3(x, float.MinValue, z);
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 90f, z), Vector3.down, 130f))
            {
                if (hit.collider.transform.root.name == land && hit.normal.y > 0.5f && hit.point.y > best.y)
                {
                    best = hit.point;
                }
            }

            if (best.y < -20f)
            {
                throw new InvalidOperationException($"There is no land at ({x}, {z}).");
            }

            return best;
        }

        // ---- What moves --------------------------------------------------------------------------------------------

        internal static GameObject Child(string name, Transform parent, Vector3 position) => Child(name, parent, position, Quaternion.identity);

        internal static GameObject Child(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.SetPositionAndRotation(position, rotation);
            return child;
        }

        /// <summary>A model as a child of something that moves it, standing in it as it was drawn.</summary>
        internal static GameObject Model(string module, Transform holder, string folder = Folder)
        {
            GameObject model = MillToSaltcoastBuilder.Place(module, holder, Vector3.zero, 0f, folder);
            Transform drawn = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{module}.fbx").transform;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = drawn.localRotation;
            model.transform.localScale = drawn.localScale;
            return model;
        }

        internal static GameObject Block(string name, Transform parent, Vector3 min, Vector3 max)
        {
            GameObject block = Child(name, parent, (min + max) / 2f);
            block.AddComponent<BoxCollider>().size = max - min;
            return block;
        }

        internal static void Fill(SerializedProperty list, int count, Action<SerializedProperty, int> set)
        {
            list.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                set(list.GetArrayElementAtIndex(i), i);
            }
        }

        internal static void Fill(SerializedProperty list, IReadOnlyList<Object> values) => Fill(list, values.Count, (item, i) => item.objectReferenceValue = values[i]);

        /// <summary>Every bridge with a hole or a weak board in it. The sound boards are the land's own.</summary>
        static void BuildBridges(Transform parts, Places places, PlayerJoinManager joinManager, HighmarchConfig config)
        {
            foreach (BridgePlace place in places.bridges)
            {
                GameObject bridge = Child(place.name, parts, Vector3.zero);
                var boards = new List<Object>();
                foreach (BoardPlace spot in places.boards)
                {
                    if (spot.bridge != place.name)
                    {
                        continue;
                    }

                    GameObject board = Child("Weak Board", bridge.transform, At(spot.at), Quaternion.Euler(spot.pitch, spot.yaw, 0f));
                    GameObject holder = Child("Wood", board.transform, board.transform.position, board.transform.rotation);
                    Model(Board, holder.transform);
                    holder.transform.localScale = new Vector3(spot.wide, 1f, 1f);
                    var solid = board.AddComponent<BoxCollider>();
                    solid.size = new Vector3(2f * spot.wide + 0.6f, 0.3f, 1.6f);
                    solid.center = Vector3.down * 0.15f;
                    boards.Add(board.transform);
                }

                var serialized = new SerializedObject(bridge.AddComponent<WeakBridge>());
                serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                serialized.FindProperty("_config").objectReferenceValue = config;
                Fill(serialized.FindProperty("_boards"), boards);
                serialized.FindProperty("_from").vector3Value = At(place.from);
                serialized.FindProperty("_to").vector3Value = At(place.to);
                serialized.FindProperty("_halfWidth").floatValue = place.halfWidth;
                serialized.FindProperty("_fromBank").vector3Value = At(place.fromBank);
                serialized.FindProperty("_toBank").vector3Value = At(place.toBank);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>The carriers' lift, from their camp up to the jetty beside the landing.</summary>
        static void BuildLift(Transform parts, LiftPlace place, PlayerJoinManager joinManager, HighmarchConfig config) =>
            BuildLift(parts, "Carriers' Lift", Rect.MinMaxRect(place.area[0], place.area[2], place.area[1], place.area[3]), place.bottom, place.top, joinManager, config, LiftFloor, Folder);

        /// <summary>Entered from the south at its foot, left to the north at its head.</summary>
        internal static PartyLift BuildLift(Transform parts, string name, Rect area, float bottom, float top, PlayerJoinManager joinManager, HighmarchConfig config, string floorModule, string folder)
        {
            GameObject root = Child(name, parts, Vector3.zero);
            GameObject platform = Child("Platform", root.transform, new Vector3(area.center.x, bottom, area.center.y));
            Model(floorModule, platform.transform, folder);
            var floor = platform.AddComponent<BoxCollider>();
            floor.size = new Vector3(area.width, 0.3f, area.height);
            floor.center = Vector3.down * 0.15f;
            platform.AddComponent<Rigidbody>().isKinematic = true;

            float low = bottom - 1f;
            float high = top + 3f;
            Block("West Side", root.transform, new Vector3(area.xMin - 0.3f, low, area.yMin), new Vector3(area.xMin, high, area.yMax));
            Block("East Side", root.transform, new Vector3(area.xMax, low, area.yMin), new Vector3(area.xMax + 0.3f, high, area.yMax));
            GameObject bottomGate = Block("Bottom Gate", root.transform, new Vector3(area.xMin, low, area.yMin - 0.3f), new Vector3(area.xMax, high, area.yMin));
            GameObject topGate = Block("Top Gate", root.transform, new Vector3(area.xMin, low, area.yMax), new Vector3(area.xMax, high, area.yMax + 0.3f));

            var lift = root.AddComponent<PartyLift>();
            var serialized = new SerializedObject(lift);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_platform").objectReferenceValue = platform.transform;
            serialized.FindProperty("_bottom").floatValue = bottom;
            serialized.FindProperty("_top").floatValue = top;
            serialized.FindProperty("_area").rectValue = area;
            serialized.FindProperty("_topGate").objectReferenceValue = topGate;
            serialized.FindProperty("_bottomGate").objectReferenceValue = bottomGate;
            serialized.FindProperty("_topWait").vector3Value = new Vector3(area.center.x, top, area.yMax + 1.6f);
            serialized.FindProperty("_bottomWait").vector3Value = new Vector3(area.center.x, bottom, area.yMin - 1.6f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return lift;
        }

        /// <summary>The gate's two leaves, barred until the winch is turned; the whole gate is taken away for whoever is behind it.</summary>
        static HeavyGate BuildGate(Transform parts, Transform land, PlayerJoinManager joinManager, HighmarchConfig config)
        {
            GameObject root = Child("Highmarch Gate", parts, Vector3.zero);
            var hidden = new List<Object>();
            var leaves = new Transform[Leaves.Length];
            var blocks = new List<Object>();
            var chains = new List<Object>();
            for (int i = 0; i < Leaves.Length; i++)
            {
                // The winch pulls at the outer one as it is wound, the gate itself moves the inner one.
                leaves[i] = Child($"Gate Leaf {i + 1}", Child($"Gate Pull {i + 1}", root.transform, Vector3.zero).transform, Vector3.zero).transform;
                ClockhornRamBuilder.Part(Leaves[i], leaves[i], Folder);
                blocks.Add(Block($"Gate Block {i + 1}", root.transform, new Vector3(i == 0 ? 29f : 32f, 24.5f, 119.6f), new Vector3(i == 0 ? 32f : 35f, 31f, 120.2f)).GetComponent<Collider>());

                // From the ring on the leaf sideways into the wall, where the winch pulls.
                float side = i == 0 ? -1f : 1f;
                GameObject chain = Child("Chain", leaves[i], new Vector3(32f + side * 0.5f, 27.25f, 119.5f), Quaternion.Euler(0f, 0f, side * 90f));
                ClockhornRamBuilder.Part("HM_Chain", chain.transform, Folder);
                NoShadows(chain.transform);
                chains.Add(chain.transform);
                hidden.AddRange(leaves[i].GetComponentsInChildren<Renderer>());
            }

            var gate = new SerializedObject(root.AddComponent<HeavyGate>());
            gate.FindProperty("_config").objectReferenceValue = config;
            gate.FindProperty("_left").objectReferenceValue = leaves[0];
            gate.FindProperty("_right").objectReferenceValue = leaves[1];
            Fill(gate.FindProperty("_chains"), chains);
            Fill(gate.FindProperty("_blocks"), blocks);
            gate.FindProperty("_sill").vector3Value = new Vector3(32f, 25.5f, 119.7f);
            gate.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            gate.ApplyModifiedPropertiesWithoutUndo();

            foreach (string module in new[] { "HM_GateHouse", "HM_GateCloth", "HM_GateLight", PolishGate })
            {
                Transform found = land.Find(module);
                if (found != null)
                {
                    hidden.AddRange(found.GetComponentsInChildren<Renderer>());
                }
            }

            var reveal = new SerializedObject(root.AddComponent<InteriorReveal>());
            reveal.FindProperty("_joinManager").objectReferenceValue = joinManager;
            reveal.FindProperty("_interior").boundsValue = new Bounds(new Vector3(32f, 25f, 131.1f), new Vector3(24f, 20f, 24.2f));
            Fill(reveal.FindProperty("_hideWhileInside"), hidden);
            reveal.ApplyModifiedPropertiesWithoutUndo();
            return (HeavyGate)gate.targetObject;
        }

        static Winch BuildWinch(Transform parts, WinchPlace place, PlayerJoinManager joinManager, HighmarchConfig config, HeavyGate gate, GuardPost[] relief, GuardPost roomGuard)
        {
            GameObject root = Child("Winch", parts, new Vector3(place.wheel[0], place.levers[0].at[1], place.levers[0].at[2]));
            GameObject wheel = Child("Wheel", root.transform, At(place.wheel));
            Model(Wheel, wheel.transform);
            var levers = new List<Object>();
            var knobs = new List<Object>();
            foreach (CablePoint point in place.levers)
            {
                GameObject lever = Child("Lever", root.transform, At(point.at));
                GameObject arm = Child("Arm", lever.transform, lever.transform.position, Quaternion.Euler(-48f, 0f, 0f));
                Model(Lever, arm.transform);
                GameObject knob = Child("Knob", arm.transform, arm.transform.TransformPoint(Vector3.up * 1.6f));
                knobs.Add(knob.transform);
                var leverBox = lever.AddComponent<BoxCollider>();
                leverBox.center = new Vector3(0f, 0.50f, -0.45f);
                leverBox.size = new Vector3(0.80f, 1.80f, 1.60f);
                var lone = new SerializedObject(lever.AddComponent<WinchLever>());
                lone.FindProperty("_arm").objectReferenceValue = arm.transform;
                lone.ApplyModifiedPropertiesWithoutUndo();
                levers.Add(lone.targetObject);
            }

            // All of it is frozen fast until the hall is free. What melts runs down to the floor.
            float hall = OnLand(place.wheel[0], place.wheel[2] - 4f).y + 0.03f;
            GameObject frozen = Child("Winch Ice", root.transform, At(place.wheel));
            var ice = new List<Object>();
            var puddles = new List<Object>();
            foreach ((string module, Vector3 at, Vector3 pool, float size) in place.levers.Select(point => ("HM_IceLever", At(point.at), At(point.at) + Vector3.back * 0.9f, 0.85f))
                .Append(("HM_IceWheel", At(place.wheel), At(place.wheel) + Vector3.back * 1.7f, 1.7f)))
            {
                GameObject lump = Child("Ice", frozen.transform, at);
                ClockhornRamBuilder.Part(module, lump.transform, Folder);
                ice.Add(lump.transform);
                GameObject puddle = Child("Puddle", frozen.transform, new Vector3(pool.x, hall, pool.z));
                ClockhornRamBuilder.Part("HM_Puddle", puddle.transform, Folder);
                puddle.transform.localScale = new Vector3(size, 1f, size);
                puddles.Add(puddle.transform);
            }

            NoShadows(frozen.transform);
            var cold = new SerializedObject(frozen.AddComponent<WinchIce>());
            Fill(cold.FindProperty("_ice"), ice);
            Fill(cold.FindProperty("_puddles"), puddles);
            cold.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            cold.ApplyModifiedPropertiesWithoutUndo();

            var winch = root.AddComponent<Winch>();
            var serialized = new SerializedObject(winch);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            Fill(serialized.FindProperty("_levers"), levers);
            serialized.FindProperty("_wheel").objectReferenceValue = wheel.transform;
            serialized.FindProperty("_greatGate").objectReferenceValue = gate;
            Fill(serialized.FindProperty("_relief"), relief);
            serialized.FindProperty("_roomGuard").objectReferenceValue = roomGuard;
            serialized.FindProperty("_gateFocusPosition").vector3Value = new Vector3(32f, 28f, 120f);
            serialized.FindProperty("_ice").objectReferenceValue = cold.targetObject;
            serialized.FindProperty("_show").objectReferenceValue = BuildWinchShow(root.transform, At(place.wheel), hall, knobs, gate);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return winch;
        }

        /// <summary>Two weights on their chains either side of the wheel, and the snow on the beam over it. Heights as in winch.py.</summary>
        static WinchShow BuildWinchShow(Transform winch, Vector3 axle, float hall, List<Object> knobs, HeavyGate gate)
        {
            const float axleHeight = 2.7f;
            float floor = axle.y - axleHeight;
            GameObject root = Child("Winch Show", winch, axle);
            var weights = new List<Object>();
            var loads = new List<Object>();
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject weight = Child("Weight", root.transform, new Vector3(axle.x + side * 2.9f, floor + 1.15f, axle.z - 1.1f));
                ClockhornRamBuilder.Part("HM_WinchWeight", weight.transform, Folder);
                weights.Add(weight.transform);
                GameObject load = Child("Snow Load", root.transform, new Vector3(axle.x + side * 1.45f, floor + 4.32f, axle.z + 0.2f));
                ClockhornRamBuilder.Part("HM_WinchSnow", load.transform, Folder);
                loads.Add(load.transform);
            }

            NoShadows(root.transform);
            var show = new SerializedObject(root.AddComponent<WinchShow>());
            Fill(show.FindProperty("_weights"), weights);
            Fill(show.FindProperty("_loads"), loads);
            Fill(show.FindProperty("_knobs"), knobs);
            var leaves = new SerializedObject(gate);
            Fill(show.FindProperty("_leaves"), new[] { "_left", "_right" }.Select(leaf => (Object)((Transform)leaves.FindProperty(leaf).objectReferenceValue).parent).ToList());
            show.FindProperty("_floor").floatValue = hall;
            show.FindProperty("_glow").objectReferenceValue = TideLockSceneBuilder.Glow();
            show.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            show.ApplyModifiedPropertiesWithoutUndo();
            return (WinchShow)show.targetObject;
        }

        static void BuildNotice(Transform parts, PlayerJoinManager joinManager, Winch winch, HeavyGate gate)
        {
            var serialized = new SerializedObject(Child("Barred Gate", parts, Forecourt).AddComponent<BarredGate>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_winch").objectReferenceValue = winch;
            serialized.FindProperty("_area").rectValue = Rect.MinMaxRect(28f, 113.5f, 36f, 120f);
            serialized.FindProperty("_gate").objectReferenceValue = gate;
            serialized.FindProperty("_chainsEnd").vector3Value = new Vector3(-3.1f, 17f, 70.7f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The cave ----------------------------------------------------------------------------------------------

        /// <summary>
        /// The winch cave, with a light and an air of its own. Its two doorways are walls: the party goes through them in the
        /// dark. From outside, the mountain lies over it.
        /// </summary>
        static CavePassage BuildCave(Transform parts, Transform land, Places places, PlayerJoinManager joinManager, GameObject hud, GameObject[] weather, Transform camera)
        {
            GameObject root = Child("Winch Cave", parts, Vector3.zero);
            GameObject inside = Child("Inside", root.transform, Vector3.zero);
            AtmosphereBuilder.Cave(inside);
            GameObject motes = Motes(camera);

            var passage = root.AddComponent<CavePassage>();
            var serialized = new SerializedObject(passage);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            serialized.FindProperty("_sun").objectReferenceValue = AtmosphereBuilder.Sun();
            serialized.FindProperty("_look").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<CaveLook>("Assets/Echo/Config/WinchCaveLook.asset");
            (Rect outside, Rect within, Vector2 toInside, Vector2 toOutside, Vector3 apart)[] doors =
            {
                (Rect.MinMaxRect(-6f, 69.1f, -0.4f, 70.7f), Rect.MinMaxRect(-7f, 70.7f, -0.6f, 72.4f), new Vector2(-6f, 75f), new Vector2(-1.4f, 66.6f), new Vector3(1.3f, 0f, 0.3f)),
                (Rect.MinMaxRect(-5.2f, 103f, -3.5f, 109.6f), Rect.MinMaxRect(-6.9f, 103f, -5.2f, 109.6f), new Vector2(-9.8f, 107.2f), new Vector2(-0.8f, 103.4f), new Vector3(0.3f, 0f, -1.2f)),
            };
            Fill(serialized.FindProperty("_doors"), doors.Length, (door, i) =>
            {
                door.FindPropertyRelative("Outside").rectValue = doors[i].outside;
                door.FindPropertyRelative("Inside").rectValue = doors[i].within;
                door.FindPropertyRelative("ToInside").vector3Value = OnLand(doors[i].toInside.x, doors[i].toInside.y);
                door.FindPropertyRelative("ToOutside").vector3Value = OnLand(doors[i].toOutside.x, doors[i].toOutside.y);
                door.FindPropertyRelative("Apart").vector3Value = doors[i].apart;
            });
            Rect[] floor = { Rect.MinMaxRect(-20f, 70.7f, 1f, 93f), Rect.MinMaxRect(-40f, 86f, -5.2f, 114f) };
            Fill(serialized.FindProperty("_cave"), floor.Length, (area, i) => area.rectValue = floor[i]);

            var outdoors = new List<Object>(weather);
            foreach (string module in new[] { "HM_CaveTop", "HM_MouthRock", "HM_MouthDeep", "HM_Sky", "HM_Cloud", "HM_Far", "HM_Plants", "HM_Cable" })
            {
                outdoors.Add(land.Find(module).gameObject);
            }

            Fill(serialized.FindProperty("_outdoors"), outdoors);
            Fill(serialized.FindProperty("_indoors"), new Object[] { inside, motes, land.Find("HM_Glow").gameObject, land.Find("HM_Day").gameObject, land.Find("HM_MouthIn").gameObject });
            Fill(serialized.FindProperty("_lamps"), places.lamps.Length, (lamp, i) =>
            {
                lamp.FindPropertyRelative("At").vector3Value = At(places.lamps[i].at);
                lamp.FindPropertyRelative("Reach").floatValue = places.lamps[i].reach;
                lamp.FindPropertyRelative("Kind").enumValueIndex = places.lamps[i].kind == "fire" ? 0 : places.lamps[i].kind == "ice" ? 1 : 2;
            });
            serialized.FindProperty("_hud").objectReferenceValue = hud.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return passage;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        /// <summary>
        /// The guards along the road: first those who are always there, then those who join them while two play. The last two groups
        /// stay away until two players work the winch; those are returned.
        /// </summary>
        static GuardPost[] PostGuards(Transform guards, PlayerJoinManager joinManager, out GuardPost winchHallGuard, out GuardPost yardGuard)
        {
            // Ramkins where there is snow to run on, Wayguards where there is something to hold, Rimebells off to the side.
            (Enemy r, Enemy w, Enemy b) = HighmarchFoeBuilder.Load();
            var none = new (Enemy, float, float, float)[0];
            var onCall = new List<GuardPost>();
            winchHallGuard = null;
            yardGuard = null;
            foreach ((string name, (Enemy prefab, float x, float z, float yaw)[] always, (Enemy prefab, float x, float z, float yaw)[] forTwo, bool called) in new (string, (Enemy, float, float, float)[], (Enemy, float, float, float)[], bool)[]
            {
                ("Camp", new[] { (r, 17.6f, -20.6f, 90f), (r, 11.2f, -22.8f, 60f), (w, 11.4f, -16.6f, 120f), (b, 15.4f, -25.2f, 45f) },
                    new[] { (w, 17.8f, -15.4f, 110f), (r, 9.2f, -20f, 80f), (b, 10f, -25f, 50f), (r, 8.2f, -17.4f, 90f) }, false),
                ("Watch Rock", new[] { (b, 52.4f, 59.2f, 230f) }, new[] { (w, 49.6f, 61.8f, 220f) }, false),
                ("Shelf", new[] { (r, 22f, 51.2f, 110f), (w, 13f, 53.2f, 100f) }, new[] { (w, 17.6f, 51.8f, 100f), (r, 10f, 54.2f, 100f), (b, 11.4f, 51.6f, 90f) }, false),
                ("Tarn", new[] { (r, 0.4f, 62.4f, 120f), (r, -1.4f, 58.2f, 90f), (b, -3.4f, 55.8f, 80f) }, new[] { (w, 1.2f, 65.4f, 150f), (b, 7f, 63.6f, 220f), (r, 4.2f, 62.4f, 190f), (w, -0.8f, 60.4f, 110f) }, false),
                ("Gallery", new[] { (w, -11.2f, 84.2f, 150f), (w, -7.6f, 84.6f, 180f) }, new[] { (r, -12.6f, 81.6f, 140f), (b, -5.6f, 82.4f, 220f), (w, -9.6f, 86.4f, 170f) }, false),
                ("Winch Hall", new[] { (w, -22f, 96f, 140f), (r, -29.6f, 95.6f, 110f), (w, -25f, 101f, 150f), (b, -32.2f, 98.6f, 110f), (b, -25f, 103.4f, 165f) },
                    new[] { (w, -28f, 98.6f, 140f), (r, -26.4f, 93.2f, 110f), (b, -18f, 98.4f, 220f), (r, -31.4f, 94.6f, 100f), (w, -24.6f, 98.2f, 150f), (b, -30.8f, 104.2f, 140f) }, false),
                ("Forecourt", new[] { (w, 29.6f, 109f, 180f), (w, 34.6f, 110.4f, 180f), (b, 25f, 110.6f, 150f), (b, 39f, 110.6f, 210f) },
                    new[] { (r, 27f, 115.4f, 170f), (r, 36.6f, 115.6f, 190f), (w, 32f, 112.6f, 180f), (w, 27.4f, 112f, 170f), (b, 35.6f, 113f, 190f) }, false),
                ("Yard", new[] { (w, 29f, 131f, 180f), (w, 35f, 131f, 180f), (r, 27.6f, 137f, 180f), (r, 36.4f, 137f, 180f), (b, 23.6f, 140f, 150f), (b, 40.4f, 140f, 210f) },
                    new[] { (w, 32f, 134.6f, 180f), (r, 24.6f, 132.6f, 160f), (r, 39.6f, 132.6f, 200f), (b, 32f, 141f, 180f), (w, 25.4f, 136f, 170f), (w, 38.8f, 136f, 190f), (r, 32f, 138f, 180f) }, false),
                ("First Relief", new[] { (r, -15.4f, 87.4f, 310f), (r, -13.8f, 86.2f, 310f), (w, -12.4f, 85f, 310f), (w, -10.6f, 83.6f, 310f) }, none, true),
                ("Second Relief", new[] { (r, -14.4f, 106.2f, 255f), (w, -12.8f, 106.8f, 260f), (r, -11.2f, 107.2f, 260f), (w, -9.6f, 107.2f, 260f) }, none, true),
            })
            {
                GuardPost post = PostGuard(name, guards, joinManager, always, forTwo, called, OnLand);
                if (name == "Winch Hall")
                {
                    winchHallGuard = post;
                }
                else if (name == "Yard")
                {
                    yardGuard = post;
                }

                if (called)
                {
                    onCall.Add(post);
                }
            }

            return onCall.ToArray();
        }

        /// <param name="forTwo">Those who join them while two play.</param>
        /// <param name="shards">Given for a post that is called in plain sight.</param>
        internal static GuardPost PostGuard(string name, Transform guards, PlayerJoinManager joinManager, (Enemy prefab, float x, float z, float yaw)[] always,
            (Enemy prefab, float x, float z, float yaw)[] forTwo, bool called, Func<float, float, Vector3> onLand, Material shards = null)
        {
            (Enemy prefab, float x, float z, float yaw)[] posts = always.Concat(forTwo).ToArray();
            var post = Child($"{name} Guard", guards, onLand(posts[0].x, posts[0].z)).AddComponent<GuardPost>();
            var serialized = new SerializedObject(post);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            Fill(serialized.FindProperty("_prefabs"), posts.Length, (item, i) => item.objectReferenceValue = posts[i].prefab);
            Fill(serialized.FindProperty("_places"), posts.Length, (item, i) => item.vector3Value = onLand(posts[i].x, posts[i].z) + Vector3.up * 0.05f);
            Fill(serialized.FindProperty("_yaws"), posts.Length, (item, i) => item.floatValue = posts[i].yaw);
            serialized.FindProperty("_forTwo").intValue = forTwo.Length;
            serialized.FindProperty("_onCall").boolValue = called;
            serialized.FindProperty("_shards").objectReferenceValue = shards;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return post;
        }

        /// <summary>What the carriers left: freight on the landing, and a convoy the snow has half covered by the tarn.</summary>
        static void PlaceGoods(Transform goods)
        {
            foreach ((string module, Vector3 position, Vector3 turn) in new[]
            {
                ("SM_Cart", new Vector3(-5.6f, 0f, 5.6f), new Vector3(0f, 130f, 0f)), ("SM_Barrels", new Vector3(-6.4f, 0f, 2.6f), new Vector3(0f, 40f, 0f)),
                ("SM_Baskets", new Vector3(-4.6f, 0f, 8f), new Vector3(0f, -20f, 0f)), ("SM_Barrels", new Vector3(36.2f, 10f, 45f), new Vector3(0f, 200f, 0f)),
                ("SM_Cart", new Vector3(-3.6f, 14.1f, 63.6f), new Vector3(9f, 62f, -7f)), ("SM_Cart", new Vector3(-4.8f, 13.9f, 59.4f), new Vector3(-6f, 100f, 12f)),
                ("SM_Baskets", new Vector3(-1.6f, 14.35f, 65.2f), new Vector3(8f, 10f, 0f)), ("SM_Cart", new Vector3(25.6f, 25.5f, 113.4f), new Vector3(0f, 25f, 0f)),
                ("SM_Barrels", new Vector3(38.6f, 25.5f, 114.6f), new Vector3(0f, 110f, 0f)),
            })
            {
                GameObject placed = MillToSaltcoastBuilder.Place(module, goods, position, 0f, SaltcoastMarketBuilder.Folder);
                Bounds bounds = placed.GetComponentInChildren<Renderer>().bounds;

                // What lies loose on a cart has a body of its own, which goes when it breaks.
                foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>().Where(one => one.GetComponent<LooseGood>() == null))
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                var solid = placed.AddComponent<BoxCollider>();
                solid.center = placed.transform.InverseTransformPoint(bounds.center);
                solid.size = Vector3.Scale(bounds.size, new Vector3(0.85f, 1f, 0.85f));
                placed.transform.rotation = Quaternion.Euler(turn);
            }
        }

        internal static void View(string name, PlayerJoinManager joinManager, Vector3 place, float pitch, float distance, float below, string stage = "Highmarch")
        {
            string path = $"Assets/Echo/Config/{stage}{name}View.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(path);
            if (made)
            {
                config.Pitch = pitch;
                config.Distance = distance;
                config.Below = below;
                config.ClearAir = 90f;
                config.Inner = 2.5f;
                config.Outer = 7.5f;
                EditorUtility.SetDirty(config);
            }

            var overlook = new GameObject($"{name} Overlook").AddComponent<CameraOverlook>();
            overlook.transform.position = place;
            var serialized = new SerializedObject(overlook);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A light, slow snowfall that goes where the camera goes.</summary>
        static GameObject Snowfall(Transform camera)
        {
            ParticleSystem snow = Flakes("Snowfall", camera, 130f, new ParticleSystem.MinMaxCurve(0.05f, 0.13f), new ParticleSystem.MinMaxCurve(-1.1f, -0.4f), new ParticleSystem.MinMaxCurve(-1.5f, -0.9f));
            return snow.gameObject;
        }

        /// <summary>Ice dust that hangs in the cave's air and glints.</summary>
        static GameObject Motes(Transform camera)
        {
            ParticleSystem motes = Flakes("Ice Dust", camera, 26f, new ParticleSystem.MinMaxCurve(0.03f, 0.07f), new ParticleSystem.MinMaxCurve(-0.12f, 0.12f), new ParticleSystem.MinMaxCurve(-0.2f, 0.02f));
            ParticleSystem.MainModule main = motes.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.85f, 1f, 0.75f));
            return motes.gameObject;
        }

        internal static ParticleSystem Flakes(string name, Transform camera, float rate, ParticleSystem.MinMaxCurve size, ParticleSystem.MinMaxCurve aside, ParticleSystem.MinMaxCurve down)
        {
            var snow = new GameObject(name).AddComponent<ParticleSystem>();
            snow.transform.SetParent(camera, false);
            snow.transform.localPosition = new Vector3(0f, 6f, 15f);
            ParticleSystem.MainModule main = snow.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 9f;
            main.startSpeed = 0f;
            main.startSize = size;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1600;
            ParticleSystem.EmissionModule emission = snow.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 16f, 28f);
            ParticleSystem.VelocityOverLifetimeModule fall = snow.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = aside;
            fall.y = down;
            fall.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.2f);
            ParticleSystem.NoiseModule drift = snow.noise;
            drift.enabled = true;
            drift.strength = 0.35f;
            drift.frequency = 0.3f;
            var renderer = snow.GetComponent<ParticleSystemRenderer>();
            Material flake = MillToSaltcoastBuilder.ModelMaterial("HM_flake", "Universal Render Pipeline/Particles/Unlit", Folder);
            flake.SetColor("_BaseColor", new Color(1.7f, 1.75f, 1.85f)); // brighter than the snow it falls in front of
            flake.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            flake.SetFloat("_Surface", 1f);
            flake.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            flake.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            flake.SetFloat("_ZWrite", 0f);
            flake.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            flake.renderQueue = (int)RenderQueue.Transparent;
            renderer.maxParticleSize = 0.006f;
            renderer.sharedMaterial = flake;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return snow;
        }
    }
}
