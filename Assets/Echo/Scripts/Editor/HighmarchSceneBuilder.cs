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
            "HM_Glow", "HM_Day", "HM_CaveTop", "HM_GateHouse", "HM_GateCloth", "HM_GateLight" };
        static readonly string[] BackdropShadowExclusions =
        {
            "HM_Land", "HM_Cliff", "HM_CaveTop", "HM_GateCloth", "HM_Plants",
            "HM_Light", "HM_Far", "HM_Sky", "HM_Cloud", "HM_Cable", "HM_Glow", "HM_Day", "HM_GateLight",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/HighmarchLand/" };

        const string Car = "HM_Car", Board = "HM_Board", LiftFloor = "HM_LiftFloor", Wheel = "HM_Wheel", Lever = "HM_Lever", Parcel = "HM_Parcel";
        static readonly string[] Leaves = { "HM_LeafL", "HM_LeafR" };
        static readonly string[] Parts = { Car, Board, LiftFloor, Wheel, Lever, Parcel, Leaves[0], Leaves[1] };

        public static readonly Vector3 SpawnPosition = new Vector3(-0.6f, 0.05f, 0.4f);
        static readonly Vector3 Turn = new Vector3(38f, 10f, 41.4f);
        static readonly Vector3 Tarn = new Vector3(5.6f, 14.5f, 58f);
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
                ("Landing", SpawnPosition), ("Turn", Turn), ("Tarn", Tarn), ("Cave", CaveStart), ("Stair", StairFoot), ("Gate", Passage),
            })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", place, ++order);
            }

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(29.8f, 155.5f, 34.2f, 160.2f), Echo.Menus.SceneNames.BuriedPass, null,
                travel: WarFrontSceneBuilder.TravelConfig("Assets/Echo/Config/BuriedPassTravel.asset", "BuriedPass/", "The Buried Pass"));

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Road Message", 1f, -225f);
            Transform parts = new GameObject("Highmarch Parts").transform;
            BuildBridges(parts, places, joinManager, config);
            BuildLift(parts, places.lift, joinManager, config);
            LiftGate[] gate = BuildGate(parts, land, joinManager);
            BuildParcels(parts, joinManager, config, words);
            GuardPost[] relief = PostGuards(new GameObject("Highmarch Guards").transform, joinManager, out GuardPost winchHallGuard, out GuardPost yardGuard);
            BuildInnerDoubleDoors(parts, land, joinManager, yardGuard, words);
            BuildDarkTunnel(parts, "Buried Pass Tunnel", new Vector3(32f, 27.6f, 151.6f), width: 4.8f, height: 5.0f, length: 9.0f,
                AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HM_far.mat"), $"{PolishFolder}/HM_ExitTunnel.asset");
            GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.Highmarch, joinManager);
            Winch winch = BuildWinch(parts, places.winch, joinManager, config, gate, relief, winchHallGuard, words);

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
            BuildNotice(parts, joinManager, winch, words);
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);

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
                if (module == "HM_Land" || module == "HM_Cliff" || module == "HM_CaveTop")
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
            PlaceModules(land, Modules, "HM_Land", "HM_Rail", new[] { "HM_Sky", "HM_Cloud", "HM_Far", "HM_Light", "HM_Cable", "HM_Glow", "HM_Day", "HM_GateLight" }, places.solids, Folder);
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

        /// <summary>Real solid hinged double doors at the keep exit (DOOR_Z = 151.6), opening once the Yard guard post is cleared.</summary>
        static void BuildInnerDoubleDoors(Transform parts, Transform land, PlayerJoinManager joinManager, GuardPost yardGuard, Caption words)
        {
            const float floorY = 27.6f;
            const float doorZ = 152.2f;
            const float centerX = 32f;
            const float leafWidth = 1.9f;
            const float leafHeight = 4.4f;
            Material doorMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HM_painted.mat");
            Material sealMat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/HM_glow.mat");

            GameObject root = Child("Highmarch Inner Doors", parts, new Vector3(centerX, floorY, doorZ));
            Transform leftHinge = Child("Left Hinge", root.transform, new Vector3(centerX - leafWidth, floorY, doorZ)).transform;
            Transform rightHinge = Child("Right Hinge", root.transform, new Vector3(centerX + leafWidth, floorY, doorZ)).transform;

            BoxCollider BuildLeaf(Transform hinge, float dir, string name)
            {
                GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leaf.name = name;
                leaf.transform.SetParent(hinge, false);
                leaf.transform.localPosition = new Vector3(dir * leafWidth * 0.5f, leafHeight * 0.5f, 0f);
                leaf.transform.localScale = new Vector3(leafWidth, leafHeight, 0.28f);
                Mesh woodMesh = CreateVertexColoredBox($"{name}_Mesh", new Color(0.42f, 0.16f, 0.18f), $"{PolishFolder}/{name}.asset");
                leaf.GetComponent<MeshFilter>().sharedMesh = woodMesh;
                var r = leaf.GetComponent<Renderer>();
                if (doorMat != null)
                {
                    r.sharedMaterial = doorMat;
                }

                r.shadowCastingMode = ShadowCastingMode.Off;

                Mesh goldBandMesh = CreateVertexColoredBox($"{name}_GoldBand", new Color(0.76f, 0.58f, 0.26f), $"{PolishFolder}/{name}_Gold.asset");
                foreach (float bandY in new[] { 0.85f, 2.2f, 3.55f })
                {
                    GameObject band = new GameObject($"{name} Band");
                    band.transform.SetParent(leaf.transform, false);
                    band.transform.localPosition = new Vector3(0f, (bandY - leafHeight * 0.5f) / leafHeight, -0.56f);
                    band.transform.localScale = new Vector3(0.94f, 0.042f, 0.22f);
                    band.AddComponent<MeshFilter>().sharedMesh = goldBandMesh;
                    var br = band.AddComponent<MeshRenderer>();
                    if (doorMat != null)
                    {
                        br.sharedMaterial = doorMat;
                    }

                    br.shadowCastingMode = ShadowCastingMode.Off;
                }

                // Ring knocker boss near center meeting seam.
                GameObject boss = new GameObject($"{name} Handle");
                boss.transform.SetParent(leaf.transform, false);
                boss.transform.localPosition = new Vector3(dir * 0.34f, -0.1f, -0.64f);
                boss.transform.localScale = new Vector3(0.11f, 0.09f, 0.26f);
                boss.AddComponent<MeshFilter>().sharedMesh = goldBandMesh;
                var hr = boss.AddComponent<MeshRenderer>();
                if (doorMat != null)
                {
                    hr.sharedMaterial = doorMat;
                }

                hr.shadowCastingMode = ShadowCastingMode.Off;

                return leaf.GetComponent<BoxCollider>();
            }

            BoxCollider leftCol = BuildLeaf(leftHinge, 1f, "InnerDoorLeft");
            BoxCollider rightCol = BuildLeaf(rightHinge, -1f, "InnerDoorRight");

            // Subtle violet seal bar spanning the closed keep doors until the Yard guards are cleared.
            Mesh sealMesh = CreateVertexColoredBox("InnerDoorSeal", new Color(0.58f, 0.28f, 0.86f), $"{PolishFolder}/InnerDoorSeal.asset");
            GameObject sealBar = new GameObject("Door Seal Bar");
            sealBar.transform.SetParent(root.transform, false);
            sealBar.transform.localPosition = new Vector3(0f, 1.95f, -0.26f);
            sealBar.transform.localScale = new Vector3(3.45f, 0.14f, 0.14f);
            sealBar.AddComponent<MeshFilter>().sharedMesh = sealMesh;
            var sr = sealBar.AddComponent<MeshRenderer>();
            if (doorMat != null)
            {
                sr.sharedMaterial = doorMat;
            }

            sr.shadowCastingMode = ShadowCastingMode.Off;

            var innerDoor = root.AddComponent<HighmarchInnerDoor>();
            var so = new SerializedObject(innerDoor);
            so.FindProperty("_joinManager").objectReferenceValue = joinManager;
            so.FindProperty("_yardGuard").objectReferenceValue = yardGuard;
            so.FindProperty("_leftHinge").objectReferenceValue = leftHinge;
            so.FindProperty("_rightHinge").objectReferenceValue = rightHinge;
            so.FindProperty("_leftBlock").objectReferenceValue = leftCol;
            so.FindProperty("_rightBlock").objectReferenceValue = rightCol;
            so.FindProperty("_sealBar").objectReferenceValue = sealBar;
            so.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            so.FindProperty("_message").objectReferenceValue = words;
            so.FindProperty("_noticeArea").rectValue = Rect.MinMaxRect(28f, 145f, 36f, 152.5f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Reuses an existing ground material with dark vertex colors to build a pitch-dark receding cave/tunnel exit (zero new materials).</summary>
        internal static GameObject BuildDarkTunnel(Transform parent, string name, Vector3 entranceCenter, float width, float height, float length, Material groundMaterial, string assetPrefix)
        {
            GameObject root = Child(name, parent, entranceCenter);
            Color darkStone = new Color(0.03f, 0.03f, 0.045f, 1f);
            Color pitchBlack = new Color(0.0f, 0.0f, 0.0f, 1f);
            Mesh darkMesh = CreateVertexColoredBox($"{name}_Dark", darkStone, assetPrefix);
            Mesh blackMesh = CreateVertexColoredBox($"{name}_Back", pitchBlack, assetPrefix.Replace(".asset", "_Back.asset"));

            void AddWall(string partName, Vector3 localCenter, Vector3 size, Mesh mesh, bool solid)
            {
                GameObject part = new GameObject(partName);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = localCenter;
                part.transform.localScale = size;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = part.AddComponent<MeshRenderer>();
                if (groundMaterial != null)
                {
                    mr.sharedMaterial = groundMaterial;
                }

                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (solid)
                {
                    part.AddComponent<BoxCollider>();
                }
            }

            AddWall("Floor", new Vector3(0f, -0.25f, length * 0.5f), new Vector3(width + 0.8f, 0.5f, length + 0.6f), darkMesh, solid: true);
            AddWall("Ceiling", new Vector3(0f, height + 0.25f, length * 0.5f), new Vector3(width + 1.2f, 0.5f, length + 0.6f), darkMesh, solid: false);
            AddWall("West Wall", new Vector3(-width * 0.5f - 0.35f, height * 0.5f, length * 0.5f), new Vector3(0.7f, height + 0.6f, length + 0.6f), darkMesh, solid: true);
            AddWall("East Wall", new Vector3(width * 0.5f + 0.35f, height * 0.5f, length * 0.5f), new Vector3(0.7f, height + 0.6f, length + 0.6f), darkMesh, solid: true);
            AddWall("Pitch Dark End", new Vector3(0f, height * 0.5f, length + 0.1f), new Vector3(width + 1.0f, height + 0.6f, 0.4f), blackMesh, solid: true);
            return root;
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
        static LiftGate[] BuildGate(Transform parts, Transform land, PlayerJoinManager joinManager)
        {
            GameObject root = Child("Highmarch Gate", parts, Vector3.zero);
            var gates = new LiftGate[Leaves.Length];
            var hidden = new List<Object>();
            for (int i = 0; i < Leaves.Length; i++)
            {
                GameObject holder = Child($"Gate Leaf {i + 1}", root.transform, Vector3.zero);
                Model(Leaves[i], holder.transform);
                GameObject block = Block($"Gate Block {i + 1}", root.transform, new Vector3(i == 0 ? 29f : 32f, 24.5f, 119.6f), new Vector3(i == 0 ? 32f : 35f, 31f, 120.2f));
                gates[i] = SaltcoastUpperBuilder.Gate(Child($"Gate Slide {i + 1}", root.transform, Vector3.zero), holder.transform, block.GetComponent<Collider>(), Vector3.right * (i == 0 ? -2.75f : 2.75f));
                var slow = new SerializedObject(gates[i]);
                slow.FindProperty("_time").floatValue = 3.2f;
                slow.ApplyModifiedPropertiesWithoutUndo();
                hidden.AddRange(holder.GetComponentsInChildren<Renderer>());
            }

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
            return gates;
        }

        static Winch BuildWinch(Transform parts, WinchPlace place, PlayerJoinManager joinManager, HighmarchConfig config, LiftGate[] gates, GuardPost[] relief, GuardPost roomGuard, Caption words)
        {
            GameObject root = Child("Winch", parts, new Vector3(place.wheel[0], place.levers[0].at[1], place.levers[0].at[2]));
            GameObject wheel = Child("Wheel", root.transform, At(place.wheel));
            Model(Wheel, wheel.transform);
            var levers = new List<Object>();
            foreach (CablePoint point in place.levers)
            {
                GameObject lever = Child("Lever", root.transform, At(point.at));
                GameObject arm = Child("Arm", lever.transform, lever.transform.position, Quaternion.Euler(-48f, 0f, 0f));
                Model(Lever, arm.transform);
                var leverBox = lever.AddComponent<BoxCollider>();
                leverBox.center = new Vector3(0f, 0.50f, -0.45f);
                leverBox.size = new Vector3(0.80f, 1.80f, 1.60f);
                var lone = new SerializedObject(lever.AddComponent<WinchLever>());
                lone.FindProperty("_arm").objectReferenceValue = arm.transform;
                lone.ApplyModifiedPropertiesWithoutUndo();
                levers.Add(lone.targetObject);
            }

            var winch = root.AddComponent<Winch>();
            var serialized = new SerializedObject(winch);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            Fill(serialized.FindProperty("_levers"), levers);
            serialized.FindProperty("_wheel").objectReferenceValue = wheel.transform;
            Fill(serialized.FindProperty("_gates"), gates);
            Fill(serialized.FindProperty("_relief"), relief);
            serialized.FindProperty("_roomGuard").objectReferenceValue = roomGuard;
            serialized.FindProperty("_gateFocusPosition").vector3Value = new Vector3(32f, 28f, 120f);
            serialized.FindProperty("_playGateCutscene").boolValue = true;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_message").objectReferenceValue = words;
            serialized.FindProperty("_words").stringValue = "Far above, the gate grinds open.";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return winch;
        }

        /// <summary>Six parcels the carriers lost, each off the straight way.</summary>
        static void BuildParcels(Transform parts, PlayerJoinManager joinManager, HighmarchConfig config, Caption words)
        {
            GameObject root = Child("Lost Parcels", parts, Vector3.zero);
            var parcels = new List<Object>();
            foreach (Vector2 place in new[]
            {
                new Vector2(18.8f, -24f), new Vector2(51.8f, 61.4f), new Vector2(-5.4f, 61.2f), new Vector2(-12.4f, 80.4f), new Vector2(0.9f, 101.4f), new Vector2(22.8f, 128f),
            })
            {
                GameObject parcel = Child("Lost Parcel", root.transform, OnLand(place.x, place.y) + Vector3.up * 0.75f);
                Model(Parcel, parcel.transform);
                parcels.Add(parcel.transform);
            }

            var serialized = new SerializedObject(root.AddComponent<LostParcels>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            Fill(serialized.FindProperty("_parcels"), parcels);
            serialized.FindProperty("_message").objectReferenceValue = words;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildNotice(Transform parts, PlayerJoinManager joinManager, Winch winch, Caption words)
        {
            var serialized = new SerializedObject(Child("Barred Gate", parts, Forecourt).AddComponent<BarredGate>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_winch").objectReferenceValue = winch;
            serialized.FindProperty("_area").rectValue = Rect.MinMaxRect(28f, 113.5f, 36f, 120f);
            serialized.FindProperty("_message").objectReferenceValue = words;
            serialized.FindProperty("_words").stringValue = "Barred. Its chains run down into the rock, toward the frozen fall.";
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
            serialized.FindProperty("_sun").objectReferenceValue = Object.FindAnyObjectByType<Light>();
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
            foreach (string module in new[] { "HM_CaveTop", "HM_Sky", "HM_Cloud", "HM_Far", "HM_Plants", "HM_Cable" })
            {
                outdoors.Add(land.Find(module).gameObject);
            }

            Fill(serialized.FindProperty("_outdoors"), outdoors);
            Fill(serialized.FindProperty("_indoors"), new Object[] { inside, motes, land.Find("HM_Glow").gameObject, land.Find("HM_Day").gameObject });
            Fill(serialized.FindProperty("_lamps"), places.lamps.Length, (lamp, i) =>
            {
                lamp.FindPropertyRelative("At").vector3Value = At(places.lamps[i].at);
                lamp.FindPropertyRelative("Reach").floatValue = places.lamps[i].reach;
                lamp.FindPropertyRelative("Kind").enumValueIndex = places.lamps[i].kind == "fire" ? 0 : places.lamps[i].kind == "ice" ? 1 : 2;
            });
            serialized.FindProperty("_hud").objectReferenceValue = hud.transform;
            serialized.FindProperty("_message").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Cave Message", 1f, -150f);
            serialized.FindProperty("_name").stringValue = "The Winch Cave";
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
                foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>())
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
