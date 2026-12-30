using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Arena;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the combat arena: a round theatre older than the kingdoms, gone back to the hills, where one fights wave after wave.
    /// A flat floor with eight stones that can rise out of it, terraces of three heights round it to jump from, and six mouths that foes
    /// step out of. The land is Art/Blender/Claude/CombatArenaLand, at Unity's own coordinates; its places.json says where the stones
    /// lie and what is solid. The fight itself is put in by <see cref="EndlessArenaBuilder"/>, the bosses by <see cref="BossGuestBuilder"/>.
    /// Run with -executeMethod Echo.Editor.CombatArenaSceneBuilder.Build.
    /// </summary>
    public static class CombatArenaSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/CombatArena.unity";
        public const string LandName = "Combat Arena Land";
        const string Source = "Art/Blender/Claude/CombatArenaLand/FBX";
        const string Folder = "Assets/Echo/Art/Environments/CombatArenaLand";

        // Whatever begins with AR_Land can be stood on; the rail can't be seen.
        static readonly string[] Modules = { "AR_Land", "AR_Land_Arch", "AR_Land_Seats", "AR_Paving", "AR_Wall", "AR_Cliff", "AR_Stone", "AR_Plants", "AR_Far", "AR_Sky", "AR_Cloud", "AR_Rail" };
        static readonly string[] BackdropShadowExclusions = { "AR_Paving", "AR_Cliff", "AR_Plants", "AR_Far", "AR_Sky", "AR_Cloud" };

        // From Art/Blender/Claude/CombatArenaLand/land.py.
        internal static readonly Vector3 SpawnPosition = new Vector3(0f, 0.05f, -20f), Middle = Vector3.zero;
        internal const float Radius = 14f;

        /// <summary>
        /// The ordinary view looks further down than the one on the road (degrees, m): from here one sees how high a terrace is, and
        /// what stands behind a stone that has risen.
        /// </summary>
        const float CameraPitch = 36f, CameraDistance = 21f;

        [Serializable]
        sealed class Places
        {
            public SolidPlace[] solids;
            public StonePlace[] stones;
        }

        [Serializable]
        sealed class StonePlace
        {
            public string name;
            public float[] at;
        }

        [MenuItem("Echo/Build Combat Arena")]
        public static void Build()
        {
            var places = JsonUtility.FromJson<Places>(File.ReadAllText($"{Source}/places.json"));
            string[] stoneNames = Array.ConvertAll(places.stones, stone => stone.name);
            Import(stoneNames);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AimCamera(Object.FindAnyObjectByType<SharedCameraRig>(), SpawnPosition);

            Transform land = new GameObject(LandName).transform;
            PlaceModules(land, Modules, "AR_Land", "AR_Rail", new[] { "AR_Sky", "AR_Cloud", "AR_Far" }, places.solids, Folder);
            foreach (Renderer ground in land.Find("AR_Land").GetComponentsInChildren<Renderer>())
            {
                ground.shadowCastingMode = ShadowCastingMode.Off; // the masonry and the rock along its edges cast theirs
            }

            Transform[] stones = Array.ConvertAll(places.stones, stone => PlaceStone(land, stone.name, At(stone.at)));
            Physics.SyncTransforms();
            // From the hollow one looks up at the whole theatre; on the way to the floor the camera climbs over it.
            View("Gate", joinManager, SpawnPosition, 14f, 22f, 0.5f, "CombatArena");

            hud.AddComponent<SceneFadeIn>();
            Atmosphere();

            BossGuests guests = BossGuestBuilder.Build(null, Middle, Radius, joinManager, hud);
            EndlessArenaBuilder.Build(land, joinManager, hud, guests, BossGuestBuilder.Foes());

            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene, stones.Append(guests.transform).ToArray());

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] The combat arena written to {ScenePath}");
        }

        static void AimCamera(SharedCameraRig rig, Vector3 focus)
        {
            Quaternion rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            Vector3 position = focus - rotation * Vector3.forward * CameraDistance;
            rig.transform.SetPositionAndRotation(position, rotation);
            GameObject.FindWithTag("MainCamera").transform.SetPositionAndRotation(position, rotation);
            var serialized = new SerializedObject(rig);
            serialized.FindProperty("_closestOverride").floatValue = CameraDistance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>One of the stones that rise: its place is the middle of its top, level with the floor, and nothing of it is static.</summary>
        static Transform PlaceStone(Transform land, string name, Vector3 at)
        {
            Transform stone = Child(name, land, at).transform;
            ClockhornRamBuilder.Part(name, stone, Folder);
            foreach (MeshFilter filter in stone.GetComponentsInChildren<MeshFilter>())
            {
                var solid = filter.gameObject.AddComponent<MeshCollider>();
                solid.sharedMesh = filter.sharedMesh;
                solid.convex = true;
            }

            return stone;
        }

        /// <summary>The late sun of the Last Span over red and gold woods, with clearer air: the far side of the theatre is part of the view.</summary>
        static void Atmosphere()
        {
            AtmosphereBuilder.ApplySpan();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            camera.farClipPlane = 1400f;
            var haze = new SerializedObject(camera.GetComponent<CameraHaze>());
            haze.FindProperty("_start").floatValue = 10f;
            haze.FindProperty("_depth").floatValue = 80f;
            haze.FindProperty("_ground").floatValue = 0f;
            haze.ApplyModifiedPropertiesWithoutUndo();
            Leaves(camera.transform);
        }

        /// <summary>A few leaves in the wind, gold and rust.</summary>
        static void Leaves(Transform camera)
        {
            ParticleSystem.MinMaxCurve Between(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
            ParticleSystem leaves = Flakes("Falling Leaves", camera, 9f, Between(0.08f, 0.16f), Between(0.4f, 1.3f), Between(-1f, -0.45f));
            ParticleSystem.MainModule main = leaves.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.93f, 0.7f, 0.33f), new Color(0.8f, 0.42f, 0.27f));
            Material leaf = MillToSaltcoastBuilder.ModelMaterial("AR_leaf", "Universal Render Pipeline/Particles/Unlit", Folder);
            var renderer = leaves.GetComponent<ParticleSystemRenderer>();
            leaf.CopyPropertiesFromMaterial(renderer.sharedMaterial);
            leaf.SetColor("_BaseColor", Color.white);
            leaf.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            renderer.sharedMaterial = leaf;
            EditorUtility.SetDirty(leaf);
        }

        static void OptimizeScene(Scene scene, params Transform[] moving)
        {
            Transform[] roots = Array.ConvertAll(scene.GetRootGameObjects(), go => go.transform);
            ScenePerfOptimizer.DisableBackdropShadows(scene, BackdropShadowExclusions);
            ScenePerfOptimizer.EnableGpuInstancing(roots, new[] { $"{Folder}/" });
            ScenePerfOptimizer.DeduplicateIdenticalMaterials(roots);
            HashSet<Transform> dynamicRoots = ScenePerfOptimizer.CollectDynamicRoots(scene);
            foreach (Transform one in moving)
            {
                dynamicRoots.UnionWith(one.GetComponentsInChildren<Transform>(true));
            }

            ScenePerfOptimizer.ClearBatchingStatic(dynamicRoots);
            foreach (Transform root in roots)
            {
                ScenePerfOptimizer.MarkStaticBatchingSafe(root, dynamicRoots);
            }

            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        static void Import(string[] stones)
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>
            {
                ["AR_ground"] = MillToSaltcoastBuilder.PaintedMaterial("AR_ground", outlined: false, Folder),
                ["AR_painted"] = MillToSaltcoastBuilder.PaintedMaterial("AR_painted", outlined: true, Folder),
                ["AR_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("AR_leafy", outlined: false, Folder),
                ["AR_far"] = MillToSaltcoastBuilder.PaintedMaterial("AR_far", outlined: false, Folder),
                ["AR_cloud"] = MillToSaltcoastBuilder.PaintedMaterial("AR_cloud", outlined: false, Folder),
                ["AR_sky"] = Unshaded("AR_sky", Color.white, Folder), // it goes dark with the rest when night falls over the waves
            };
            materials["AR_unseen"] = materials["AR_ground"];
            foreach (string name in new[] { "AR_ground", "AR_painted", "AR_leafy", "AR_far" })
            {
                // Late sun: what lies in the shade turns violet.
                materials[name].SetFloat("_ShadowTint", 0.68f);
                materials[name].SetColor("_ShadowHue", new Color(0.92f, 0.82f, 1.14f));
            }

            materials["AR_leafy"].SetFloat("_Cull", (float)CullMode.Off); // leaves, grass and banners are single sheets
            Material cloud = materials["AR_cloud"];
            cloud.SetFloat("_ShadowTint", 0.92f);
            cloud.SetColor("_ShadowHue", new Color(0.96f, 0.9f, 1.06f));
            cloud.SetFloat("_Threshold", 0.12f);
            cloud.SetFloat("_Haze", 0.35f);
            materials["AR_far"].SetFloat("_Haze", 0f); // its air is painted on
            materials["AR_sky"].SetFloat("_Haze", 0f);
            foreach (string module in Modules.Concat(stones))
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", materials);
            }
        }
    }
}
