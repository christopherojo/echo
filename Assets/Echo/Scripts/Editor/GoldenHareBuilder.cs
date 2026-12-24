using System.Collections.Generic;
using System.IO;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Builds the committed tiny golden hare assets (D63): <see cref="GoldenHareConfig"/> at
    /// <c>Assets/Echo/Config/GoldenHare.asset</c>, a bright gold toon material, and the runtime prefab at
    /// <c>Assets/Echo/Resources/GoldenHare.prefab</c> using the Mill Hare stand-in model until bespoke art arrives.
    /// Run with -executeMethod Echo.Editor.GoldenHareBuilder.Build.
    /// </summary>
    public static class GoldenHareBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/GoldenHare.asset";
        public const string PrefabPath = "Assets/Echo/Resources/GoldenHare.prefab";
        public const string MaterialPath = "Assets/Echo/Art/Characters/MillHare/Materials/GoldenHare.mat";

        const string MillHareModelPath = "Assets/Echo/Art/Characters/MillHare/MillHare.fbx";
        const string MillHareGoldMaterialPath = "Assets/Echo/Art/Characters/MillHare/Materials/MH2_gold.mat";
        const int IgnoreRaycastLayer = 2;

        [MenuItem("Echo/Build Golden Hare Assets")]
        public static void Build()
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<GoldenHareConfig>(ConfigPath);
            Material gold = LoadOrCreateGoldMaterial();
            Material sparkles = ArenaSceneBuilder.DebrisMaterial();

            var root = new GameObject("Golden Hare");

            var controller = root.AddComponent<CharacterController>();
            controller.radius = 0.28f;
            controller.height = 0.6f;
            controller.center = new Vector3(0f, 0.3f, 0f);
            controller.stepOffset = 0.25f;
            controller.slopeLimit = 45f;
            controller.skinWidth = 0.04f;

            // Slightly generous trigger collider so sword swings reliably connect with the tiny hare.
            var hitZone = root.AddComponent<SphereCollider>();
            hitZone.isTrigger = true;
            hitZone.radius = 0.55f;
            hitZone.center = new Vector3(0f, 0.35f, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            visual.localScale = Vector3.one * config.Scale;

            var renderers = new List<Renderer>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MillHareModelPath);
            if (model != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "MillHare Gold Model";
                instance.transform.SetParent(visual, false);

                foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(collider);
                }

                foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
                {
                    Object.DestroyImmediate(animator);
                }

                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var slots = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                    for (int i = 0; i < slots.Length; i++)
                    {
                        slots[i] = gold;
                    }

                    renderer.sharedMaterials = slots;
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        skinned.updateWhenOffscreen = true;
                    }

                    renderers.Add(renderer);
                }
            }
            else
            {
                Debug.LogWarning($"[Echo] {MillHareModelPath} missing; GoldenHare prefab uses a small golden stand-in.");
                GameObject standIn = ArenaSceneBuilder.CreateVisual(PrimitiveType.Capsule, "Golden Stand-In", visual, gold);
                standIn.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                standIn.transform.localScale = new Vector3(0.9f, 0.9f, 1.3f);
                renderers.Add(standIn.GetComponent<Renderer>());
            }

            var lightObject = new GameObject("Shimmer Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            var light = lightObject.AddComponent<SmallLight>();
            var lightSerialized = new SerializedObject(light);
            lightSerialized.FindProperty("_color").colorValue = new Color(1.5f, 1.15f, 0.35f, 1f);
            lightSerialized.FindProperty("_reach").floatValue = 3.5f;
            lightSerialized.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(root, IgnoreRaycastLayer);

            var hare = root.AddComponent<GoldenHare>();
            var serialized = new SerializedObject(hare);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_visual").objectReferenceValue = visual;
            serialized.FindProperty("_light").objectReferenceValue = light;
            serialized.FindProperty("_sparkleMaterial").objectReferenceValue = sparkles;
            SerializedProperty rendererList = serialized.FindProperty("_renderers");
            rendererList.arraySize = renderers.Count;
            for (int i = 0; i < renderers.Count; i++)
            {
                rendererList.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] GoldenHare assets built at {ConfigPath} and {PrefabPath}");
        }

        /// <summary>Places the stage's curated golden hares in a freshly built scene, snapped safely to walkable ground.</summary>
        internal static List<GoldenHare> PlaceForScene(string sceneName, PlayerJoinManager joinManager)
        {
            var placed = new List<GoldenHare>();
            IReadOnlyList<Vector3> spots = GoldenHareStageCatalog.SpotsFor(sceneName);
            if (spots.Count == 0)
            {
                return placed;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Build();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }

            if (prefab == null)
            {
                return placed;
            }

            Physics.SyncTransforms();
            var parent = new GameObject("Golden Hares").transform;
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 pos = spots[i];
                if (Physics.Raycast(pos + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 16f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    pos = hit.point + Vector3.up * 0.04f;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = $"Golden Hare {i + 1}";
                instance.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f + i * 75f, 0f));
                var hare = instance.GetComponent<GoldenHare>();
                if (hare != null && joinManager != null)
                {
                    var serialized = new SerializedObject(hare);
                    serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                if (hare != null)
                {
                    // Tiny golden collectibles stay shadow-off so placing them across every stage preserves shadow-pass budgets.
                    foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }

                    placed.Add(hare);
                }
            }

            return placed;
        }

        static Material LoadOrCreateGoldMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(MaterialPath));
                var template = AssetDatabase.LoadAssetAtPath<Material>(MillHareGoldMaterialPath);
                material = template != null
                    ? new Material(template) { name = "GoldenHare" }
                    : new Material(Shader.Find("Echo/Toon")) { name = "GoldenHare" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetColor("_Albedo", new Color(1f, 0.80f, 0.22f, 1f));
            material.SetFloat("_ShadowTint", 0.56f);
            material.SetColor("_ShadowHue", new Color(0.95f, 0.72f, 0.35f, 1f));
            material.SetFloat("_Threshold", 0.22f);
            material.SetFloat("_UseShade", 1f);
            material.SetFloat("_OutlineWidth", 0.004f);
            material.SetColor("_OutlineColor", new Color(0.28f, 0.16f, 0.04f, 1f));
            material.SetFloat("_Gloom", 0.25f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}
