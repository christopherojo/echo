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
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the Buried Pass (docs/design/levels/buried-pass.md): behind Highmarch's keep, over a hollow full of Ramkins, up
    /// a road where only a wagon gives shelter from the gale, and into the Clockhorn Ram's court. The land is
    /// Art/Blender/Claude/BuriedPassLand, at Unity's own coordinates; its places.json says where the moving parts go.
    /// Run with -executeMethod Echo.Editor.BuriedPassSceneBuilder.Build.
    /// </summary>
    public static class BuriedPassSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/BuriedPass.unity";
        const string Source = "Art/Blender/Claude/BuriedPassLand/FBX";
        const string P0FixSource = "Art/Blender/Antigravity/p0_fixes/FBX";
        internal const string Folder = "Assets/Echo/Art/Environments/BuriedPassLand";
        const string LandName = "Buried Pass Land";

        static readonly string[] Modules = { "BP_Land", "BP_Cliff", "BP_Stone", "BP_Plants", "BP_Light", "BP_Far", "BP_Sky", "BP_Cloud", "BP_Glow", "BP_Rail" };
        static readonly string[] BackdropShadowExclusions =
        {
            "BP_Land", "BP_Cliff", "BP_Plants", "BP_Light", "BP_Far",
            "BP_Sky", "BP_Cloud", "BP_Glow", "BP_BannerCleanCloth",
        };
        static readonly string[] InstancedFolders = { "Assets/Echo/Art/Environments/BuriedPassLand/" };
        static readonly string[] P0Fixes = { "BP_KeepFoundation", "BP_BannerCleanStone", "BP_BannerCleanCloth" };
        static readonly string[] Parts = { "BP_Wagon", "BP_Wall", "BP_Rubble", "BP_Lump", "BP_Bars", "BP_Boulder", "BP_Rock", "BP_Snowball" };

        /// <summary>The opening under the arch north-west of the court.</summary>
        static readonly Vector3 WayOut = new Vector3(0f, 16f, 167.9f);
        public static readonly Vector3 SpawnPosition = new Vector3(-4.2f, 0.05f, 2f);

        /// <summary>The arch the court is entered by, above its feet, and the lamp that stands against it.</summary>
        static readonly Bounds CourtArch = Within(new Vector3(25.6f, 14.4f, 118.3f), new Vector3(34.4f, 21.5f, 120.5f));
        static readonly Bounds ArchLamp = Within(new Vector3(26.6f, 14.4f, 118.7f), new Vector3(27.3f, 15.65f, 119.25f));

        /// <summary>The wagon's way ends here (x): before the road opens out into the lee.</summary>
        const float WagonStops = 19.4f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public ClockhornRamBuilder.WallPlace[] walls;
            public Point[] gale;
        }

        [Serializable]
        sealed class Point
        {
            public float[] at;
        }

        static Vector3 Land(float x, float z) => OnLand(x, z, LandName);

        internal static Bounds Within(Vector3 low, Vector3 high) => new Bounds((low + high) / 2f, high - low);

        [MenuItem("Echo/Build Buried Pass")]
        public static void Build()
        {
            Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "BP_Land", "BP_Rail", new[] { "BP_Sky", "BP_Cloud", "BP_Far", "BP_Light", "BP_Glow" }, places.solids, Folder);
            ApplyP0VisualFixes(land);
            Physics.SyncTransforms();

            View("Door", joinManager, SpawnPosition, 0.5f, 22f, 0.6f, "BuriedPass");
            View("Windbreak", joinManager, Land(7f, 49.4f), 2f, 22f, 0.58f, "BuriedPass");
            View("Causeway", joinManager, Land(30.8f, 112f), 3f, 21f, 0.56f, "BuriedPass");
            int order = 0;
            foreach ((string name, float x, float z) in new[] { ("Windbreak", 8f, 49f), ("Causeway", 31f, 112f) })
            {
                WarFrontSceneBuilder.CreateCheckpoint(joinManager, $"{name} Checkpoint", Land(x, z), ++order);
            }

            CaveWay.WalkOn(WarFrontSceneBuilder.CreateExit(null, joinManager, hud, CaveWay.Leave(WayOut, 4.2f, 14f), Echo.Menus.SceneNames.TangledMile, null));

            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Pass Message", 1f, -225f);
            Transform guards = new GameObject("Buried Pass Guards").transform;
            GuardPost[] called = PostGuards(guards, joinManager);
            // One can fall off the road and out of the court, but not at the doors, the snow the wagon breaks, and where the court is left.
            CliffEdgeBuilder.Open(land, "BP_Rail", new[] { "BP_Cliff", "BP_Stone" }, new[]
            {
                Rect.MinMaxRect(-9f, -8f, 9f, 6f), Rect.MinMaxRect(16.6f, 93f, 24.4f, 101.5f), Rect.MinMaxRect(23f, 117.5f, 37f, 124.6f), Rect.MinMaxRect(8f, 140f, 23f, 155f),
                Rect.MinMaxRect(20f, 151f, 40f, 175f), Rect.MinMaxRect(-9f, 155f, 12f, 186f),
                // Behind these the ground goes on as high as the road, and one got away into the snow: the bend before the causeway, the court's east wall.
                Rect.MinMaxRect(22.5f, 101f, 27.6f, 106f), Rect.MinMaxRect(43f, 141.5f, 48f, 149f),
            }, joinManager, ArenaSceneBuilder.LoadOrCreateAsset<HighmarchConfig>("Assets/Echo/Config/Highmarch.asset"), guards.GetComponentsInChildren<GuardPost>(), Folder);
            SnowBank(land);
            StandAlone(land.Find("BP_Stone"), "Court Arch", CourtArch, ArchLamp, Folder);
            BuildGale(places, joinManager, called);
            ClockhornRamBuilder.Build(joinManager, hud, words, places.walls, Folder, Land);
            CaveWay.Build(land, "Pass Cave", WayOut, width: 4.2f, height: 4.2f, length: 14f, AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/BP_painted.mat"), Folder);

            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyPass();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1500f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_ground").floatValue = -4f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            var mist = new SerializedObject(new GameObject("Gorge Mist").AddComponent<GorgeMist>());
            mist.FindProperty("_top").floatValue = -6f;
            mist.FindProperty("_depth").floatValue = 7f;
            mist.ApplyModifiedPropertiesWithoutUndo();
            RisingSnow(camera.transform);
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);
            LamplighterStages.BuriedPass(joinManager);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The Buried Pass written to {ScenePath}");
        }

        /// <summary>Snow lies along the bend before the causeway, where the hidden rail stops one: the ground goes on behind it.</summary>
        static void SnowBank(Transform land)
        {
            Transform bank = Child("Snow Bank", land, Vector3.zero).transform;
            for (int i = 0; i < SnowBankAt.Length; i++)
            {
                GameObject lump = Child("Lump", bank, SnowBankAt[i], Quaternion.Euler(0f, i * 73f, 0f));
                ClockhornRamBuilder.Part("BP_Lump", lump.transform, Folder);
                lump.transform.localScale = Vector3.one * (0.95f + 0.15f * Mathf.Sin(i * 1.9f));
            }
        }

        static readonly Vector3[] SnowBankAt = { new Vector3(22.7f, 11f, 104.2f), new Vector3(23.8f, 10.9f, 105f), new Vector3(25.1f, 10.9f, 105.6f), new Vector3(26.5f, 11f, 105.9f) };

        /// <summary>
        /// Makes the stones that stand in a box a piece of their own beside the land. What belongs to the land never fades, as the
        /// ground would go with it; the arch hides whoever comes out of it into the court, so it has to.
        /// </summary>
        internal static void StandAlone(Transform from, string name, Bounds box, Bounds except, string folder)
        {
            Transform root = new GameObject(name).transform;
            foreach (MeshFilter filter in from.GetComponentsInChildren<MeshFilter>())
            {
                Mesh whole = filter.sharedMesh;
                Vector3[] at = System.Array.ConvertAll(whole.vertices, filter.transform.TransformPoint);
                int[] stone = Stones(at, whole);
                var bounds = new Dictionary<int, Bounds>();
                for (int i = 0; i < at.Length; i++)
                {
                    Bounds grown = bounds.TryGetValue(stone[i], out Bounds known) ? known : new Bounds(at[i], Vector3.zero);
                    grown.Encapsulate(at[i]);
                    bounds[stone[i]] = grown;
                }

                var taken = new HashSet<int>(bounds.Where(one => box.Contains(one.Value.center) && !except.Contains(one.Value.center)).Select(one => one.Key));
                if (taken.Count == 0)
                {
                    continue;
                }

                GameObject piece = Object.Instantiate(filter.gameObject, filter.transform.position, filter.transform.rotation, root);
                piece.name = name;
                foreach (LooseGood twin in piece.GetComponentsInChildren<LooseGood>(true))
                {
                    // The crates of the road stay with the road.
                    Object.DestroyImmediate(twin.gameObject);
                }

                piece.transform.localScale = filter.transform.lossyScale;
                piece.GetComponent<MeshFilter>().sharedMesh = Only(whole, i => taken.Contains(stone[i]), name, folder);
                filter.sharedMesh = Only(whole, i => !taken.Contains(stone[i]), $"{whole.name} Without {name}", folder);
                Debug.Log($"[Echo] {name}: {taken.Count} stones stand by themselves.");
            }

            if (root.childCount == 0)
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        /// <summary>Which stone each corner belongs to: those that hang together by their faces are one.</summary>
        static int[] Stones(Vector3[] at, Mesh mesh)
        {
            int[] up = Enumerable.Range(0, at.Length).ToArray();
            int Top(int i)
            {
                while (up[i] != i)
                {
                    i = up[i] = up[up[i]];
                }

                return i;
            }

            var first = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < at.Length; i++)
            {
                Vector3Int place = Vector3Int.RoundToInt(at[i] * 1000f);
                if (first.TryGetValue(place, out int same))
                {
                    up[Top(i)] = Top(same);
                }
                else
                {
                    first[place] = i;
                }
            }

            int[] faces = mesh.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                up[Top(faces[i + 1])] = Top(faces[i]);
                up[Top(faces[i + 2])] = Top(faces[i]);
            }

            return Enumerable.Range(0, at.Length).Select(Top).ToArray();
        }

        /// <summary>The part of a mesh whose corners are wanted, kept as an asset.</summary>
        static Mesh Only(Mesh whole, Func<int, bool> wanted, string name, string folder)
        {
            int[] kept = Enumerable.Range(0, whole.vertexCount).Where(wanted).ToArray();
            var now = new Dictionary<int, int>();
            foreach (int i in kept)
            {
                now[i] = now.Count;
            }

            T[] Pick<T>(T[] all) => all.Length == 0 ? all : System.Array.ConvertAll(kept, i => all[i]);
            var mesh = new Mesh
            {
                name = name, indexFormat = kept.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                vertices = Pick(whole.vertices), normals = Pick(whole.normals), tangents = Pick(whole.tangents), colors = Pick(whole.colors), uv = Pick(whole.uv),
                subMeshCount = whole.subMeshCount,
            };
            for (int s = 0; s < whole.subMeshCount; s++)
            {
                mesh.SetTriangles(whole.GetTriangles(s).Where(now.ContainsKey).Select(i => now[i]).ToArray(), s);
            }

            mesh.RecalculateBounds();
            string path = $"{folder}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void OptimizeScene(Scene scene)
        {
            Transform[] roots = System.Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            int shadowsOff = ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            int instanced = ScenePerfOptimizer.EnableGpuInstancing(roots, InstancedFolders);
            int deduped = ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            foreach (Transform moving in roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Where(one => one.GetComponent<GalePennant>() != null || one.GetComponent<GaleSnowball>() != null || one.name == "Falling Rock"))
            {
                dynamicRoots.UnionWith(moving.GetComponentsInChildren<Transform>(true));
            }

            int cleared = ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            int batched = 0;
            foreach (Transform root in roots)
            {
                batched += ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log($"[EchoPerf] BuriedPass optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["BP_painted"] = MillToSaltcoastBuilder.PaintedMaterial("BP_painted", outlined: true, Folder),
                ["BP_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("BP_leafy", outlined: false, Folder),
                ["BP_far"] = MillToSaltcoastBuilder.PaintedMaterial("BP_far", outlined: false, Folder),
                ["BP_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("BP_cloud", outlined: false, Folder),
                ["BP_sky"] = Unshaded("BP_sky", Color.white, Folder),
                ["BP_light"] = Unshaded("BP_light", new Color(2.1f, 1.15f, 0.62f), Folder),
                ["BP_glow"] = Unshaded("BP_glow", new Color(1.7f, 1.35f, 2.2f), Folder),
            };
            Material ground = MillToSaltcoastBuilder.PaintedMaterial("BP_ground", outlined: false, Folder);
            materials["BP_unseen"] = ground;
            foreach (string name in new[] { "BP_glow", "BP_light", "BP_sky" })
            {
                materials[name].SetFloat("_Gloom", 0f);
            }

            foreach (Material snowy in new[] { materials["BP_painted"], materials["BP_leafy"], materials["BP_far"], ground })
            {
                // In the evening the shade on snow is violet.
                snowy.SetFloat("_ShadowTint", 0.7f);
                snowy.SetColor("_ShadowHue", new Color(0.84f, 0.84f, 1.2f));
            }

            Material cloud = materials["BP_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.93f, 0.9f, 1.1f));
            cloud.SetFloat("_Threshold", 0.12f);
            foreach (string name in new[] { "BP_far", "BP_sky" })
            {
                materials[name].SetFloat("_Haze", 0f);
            }

            cloud.SetFloat("_Haze", 0.35f);
            foreach (string module in Modules.Concat(Parts))
            {
                var own = new Dictionary<string, Material>(materials);
                if (module == "BP_Land" || module == "BP_Cliff" || module == "BP_Lump" || module == "BP_Snowball")
                {
                    own["BP_painted"] = ground; // its shade is painted on
                }

                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", own);
            }

            foreach (string fix in P0Fixes)
            {
                string src = $"{P0FixSource}/{fix}.fbx";
                string dst = $"{Folder}/{fix}.fbx";
                if (File.Exists(src) || File.Exists(dst))
                {
                    MillToSaltcoastBuilder.ImportModel(src, dst, materials);
                }
            }
        }

        /// <summary>
        /// The banner is modelled on the near rim, where it hid the second player at the start: on the far rim of the same
        /// round terrace, between its two lanterns, it hangs behind them.
        /// </summary>
        static readonly Vector3 BannerOnFarRim = new Vector3(0.65f, 0f, 14.63f);

        /// <summary>
        /// Places P0 visual fixes (zero collider, checkpoint, wagon, or RamArena changes):
        /// BP_KeepFoundation grounds the west keep wall and south tower deep into the snow slope, and BP_BannerClean
        /// stands clear of the parapet/lanterns (the colliding banner at (-4.6, -3.6) and hard rock/snow checkerboard
        /// were fixed directly in Art/Blender/Claude/BuriedPassLand/build.py).
        /// </summary>
        static void ApplyP0VisualFixes(Transform land)
        {
            foreach (string fix in P0Fixes)
            {
                Vector3 at = fix.StartsWith("BP_BannerClean") ? BannerOnFarRim : Vector3.zero;
                GameObject placed = MillToSaltcoastBuilder.Place(fix, land, at, 0f, Folder);
                if (placed == null)
                {
                    continue;
                }

                bool isCloth = fix == "BP_BannerCleanCloth";
                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = isCloth ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                    r.gameObject.isStatic = true;
                }
            }
        }

        // ---- The gale road -----------------------------------------------------------------------------------------

        static void BuildGale(Places places, PlayerJoinManager joinManager, GuardPost[] called)
        {
            Vector3[] road = places.gale.Select(point => At(point.at)).TakeWhile(at => at.x < WagonStops || at.z < 90f).ToArray();
            GameObject root = Child("Gale Road", null, Vector3.zero);
            GameObject wagon = Child("Wagon", root.transform, road[0]);
            ClockhornRamBuilder.Part("BP_Wagon", wagon.transform, Folder);
            var solid = wagon.AddComponent<BoxCollider>();
            solid.center = new Vector3(-0.16f, 1.6f, 0f);
            solid.size = new Vector3(2.8f, 3.2f, 3.8f);
            wagon.AddComponent<Rigidbody>().isKinematic = true;

            // Snow across the whole road, just beyond where the wagon stops.
            Vector3 last = road[road.Length - 1], way = last - road[road.Length - 2];
            GameObject block = Child("Snow Block", root.transform, last + way.normalized * 0.9f, Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)));
            var wall = block.AddComponent<BoxCollider>();
            wall.center = Vector3.up * 2.1f;
            wall.size = new Vector3(11f, 4.2f, 3.0f);
            for (int i = 0; i < 9; i++)
            {
                GameObject lump = Child("Lump", block.transform, block.transform.TransformPoint(new Vector3((i - 4) * 1.15f, -0.25f, 0.35f * Mathf.Sin(i * 2.4f))), Quaternion.Euler(0f, i * 67f, 0f));
                ClockhornRamBuilder.Part("BP_Lump", lump.transform, Folder);
                lump.transform.localScale = Vector3.one * (1.25f + 0.3f * Mathf.Sin(i * 1.9f));
            }

            var serialized = new SerializedObject(root.AddComponent<GaleWagon>());
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<GaleConfig>("Assets/Echo/Config/Gale.asset");
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            Fill(serialized.FindProperty("_road"), road.Length, (point, i) => point.vector3Value = road[i]);
            serialized.FindProperty("_wagon").objectReferenceValue = wagon.transform;
            Fill(serialized.FindProperty("_guards"), called);
            serialized.FindProperty("_block").objectReferenceValue = block;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_streaks").objectReferenceValue = Streaks(root.transform);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var gale = (GaleWagon)serialized.targetObject;

            GameObject ball = Child("Snowball", root.transform, road[0]);
            ClockhornRamBuilder.Part("BP_Snowball", ball.transform, Folder);
            var round = ball.AddComponent<SphereCollider>();
            round.radius = 1f;
            round.isTrigger = true;
            ball.AddComponent<Rigidbody>().isKinematic = true;
            var balls = new SerializedObject(root.AddComponent<GaleSnowballs>());
            balls.FindProperty("_config").objectReferenceValue = serialized.FindProperty("_config").objectReferenceValue;
            balls.FindProperty("_joinManager").objectReferenceValue = joinManager;
            balls.FindProperty("_wagon").objectReferenceValue = gale;
            balls.FindProperty("_ball").objectReferenceValue = ball.AddComponent<GaleSnowball>();
            balls.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            balls.FindProperty("_shade").objectReferenceValue = GreenwoodFoeBuilder.Shade();
            balls.ApplyModifiedPropertiesWithoutUndo();
            ball.SetActive(false);

            // Cloth that shows the wind: one on the wagon, the others on poles along the uphill side of the road.
            Pennant("Wagon Pennant", wagon.transform, wagon.transform.TransformPoint(new Vector3(0.9f, 3.3f, -1.5f)), 1.5f, gale, 2.2f);
            var measure = new GaleRoad((GaleConfig)serialized.FindProperty("_config").objectReferenceValue, road);
            for (float along = 5f; along < measure.Length - 3f; along += 11f)
            {
                Vector3 middle = measure.At(along, out Vector3 ahead);
                // As far aside as there is still ground at the road's own height.
                foreach (float aside in new[] { 5f, 4.4f, 3.8f })
                {
                    Vector3 beside = middle - Vector3.Cross(Vector3.up, ahead) * aside;
                    if (Physics.Raycast(beside + Vector3.up * 1.5f, Vector3.down, out RaycastHit ground, 2.5f) && ground.collider.transform.root.name == LandName)
                    {
                        Pennant("Road Pennant", root.transform, ground.point + Vector3.down * 0.3f, 3.9f, gale, 2.8f);
                        break;
                    }
                }
            }
        }

        /// <summary>A pole with a strip of cloth at its top.</summary>
        static void Pennant(string name, Transform parent, Vector3 foot, float tall, GaleWagon gale, float cloth)
        {
            GameObject root = Child(name, parent, foot);
            var painted = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/BP_painted.mat");
            GameObject pole = Child("Pole", root.transform, foot + Vector3.up * (tall * 0.5f));
            pole.transform.localScale = new Vector3(0.1f, tall, 0.1f);
            pole.AddComponent<MeshFilter>().sharedMesh = PoleMesh();
            var wood = pole.AddComponent<MeshRenderer>();
            wood.sharedMaterial = painted;
            wood.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject strip = Child("Cloth", root.transform, foot + Vector3.up * (tall - 0.3f));
            strip.AddComponent<MeshFilter>();
            var renderer = strip.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = painted;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var serialized = new SerializedObject(strip.AddComponent<GalePennant>());
            serialized.FindProperty("_wagon").objectReferenceValue = gale;
            serialized.FindProperty("_long").floatValue = cloth;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Mesh PoleMesh()
        {
            const string path = Folder + "/BP_Pole.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            return mesh != null ? mesh : CreateVertexColoredBox("BP_Pole", new Color(0.13f, 0.075f, 0.05f), path);
        }

        /// <summary>The wind drawn as long thin strokes; the wagon throws them.</summary>
        static ParticleSystem Streaks(Transform parent)
        {
            ParticleSystem streaks = Flakes("Gale Streaks", parent, 0f, 0.05f, 0f, 0f);
            streaks.transform.localPosition = Vector3.zero;
            ParticleSystem.MainModule main = streaks.main;
            main.loop = false;
            main.prewarm = false;
            ParticleSystem.EmissionModule emission = streaks.emission;
            emission.enabled = false;
            ParticleSystem.VelocityOverLifetimeModule fall = streaks.velocityOverLifetime;
            fall.enabled = false;
            ParticleSystem.NoiseModule drift = streaks.noise;
            drift.enabled = false;
            var renderer = streaks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.11f;
            renderer.maxParticleSize = 0.6f;
            Material streak = MillToSaltcoastBuilder.ModelMaterial("BP_streak", "Universal Render Pipeline/Particles/Unlit", Folder);
            streak.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            streak.SetColor("_BaseColor", new Color(1.25f, 1.25f, 1.25f, 0.85f));
            streak.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = streak;
            return streaks;
        }

        // ---- Who is in the way -------------------------------------------------------------------------------------

        /// <summary>First those who are always there, then those who join them while two play. Returns the posts the wagon calls.</summary>
        static GuardPost[] PostGuards(Transform guards, PlayerJoinManager joinManager)
        {
            (Enemy r, Enemy w, Enemy b) = HighmarchFoeBuilder.Load();
            GuardPost Post(string name, (Enemy, float, float, float)[] always, (Enemy, float, float, float)[] forTwo, bool called = false) =>
                PostGuard(name, guards, joinManager, always, forTwo, called, Land, called ? ArenaSceneBuilder.DebrisMaterial() : null);

            // The hollow: Ramkins, and stones to stand behind.
            Post("Hollow", new[] { (r, 33.6f, 37.4f, 190f), (r, 36.4f, 35.6f, 200f), (w, 29f, 37.2f, 180f), (b, 41f, 30.6f, 250f) },
                new[] { (r, 24.4f, 29.4f, 130f), (r, 40.4f, 22.6f, 280f), (w, 34.6f, 33.4f, 210f), (b, 40.2f, 35f, 230f), (r, 30.6f, 38.6f, 190f) });
            Post("Shoulder", new[] { (w, 17.6f, 45.6f, 110f), (b, 12.8f, 48f, 110f) }, new[] { (w, 20.6f, 44.4f, 120f), (r, 14.8f, 46.8f, 110f) });
            return new[]
            {
                Post("First Gale", new[] { (r, -1.4f, 71f, 180f), (r, -3f, 73f, 175f) }, new[] { (w, 0.6f, 72.4f, 180f), (b, -1f, 76f, 180f), (r, 3.2f, 57f, 330f) }, called: true),
                Post("Second Gale", new[] { (w, 1.6f, 85.4f, 200f), (b, 4.4f, 88.4f, 210f), (r, 0f, 84f, 190f) }, new[] { (w, 3.4f, 84.6f, 210f), (r, -2f, 67f, 0f), (b, 6f, 87f, 220f) }, called: true),
                Post("Third Gale", new[] { (r, 14f, 95.6f, 250f), (r, 15f, 93.6f, 260f) }, new[] { (w, 12.6f, 93.6f, 240f), (w, 13f, 95.4f, 240f), (b, 16.6f, 95.4f, 250f), (r, 2.4f, 84f, 40f) }, called: true),
                // They wait beyond the snow until the wagon goes through it, or they would strike across it.
                Post("Lee", new[] { (w, 25.6f, 98.4f, 250f), (r, 26.6f, 95f, 270f), (b, 30.6f, 100.4f, 240f) }, new[] { (w, 28.6f, 96.6f, 260f), (r, 26.8f, 102f, 240f), (b, 31.2f, 97f, 260f), (w, 29.4f, 98.8f, 250f) }, called: true),
            };
        }

        /// <summary>Thin snow that floats upward and goes where the camera goes.</summary>
        static void RisingSnow(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            Flakes("Rising Snow", camera, 90f, Between(0.05f, 0.12f), Between(-0.4f, 0.4f), Between(0.35f, 1.1f));
        }
    }
}
