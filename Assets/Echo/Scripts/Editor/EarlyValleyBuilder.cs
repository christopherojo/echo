using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Imports and places the sculpted D51 surrounding vista meshes for Echo's early stages
    /// (<c>Art/Blender/Claude/EarlyValley/build.py</c>): the rolling terraced pear-valley hills, ruined gorge aqueducts,
    /// cascading waterfalls, blossom groves and far shattered-crown capital framing <see cref="AwakeningSceneBuilder"/>,
    /// plus the sculpted coastal headlands, ruined watchtower ridge and harbour panorama framing
    /// <see cref="WarFrontSceneBuilder"/>. Zero colliders; never interferes with walkable routes or camera occlusion.
    /// </summary>
    public static class EarlyValleyBuilder
    {
        const string Source = "Art/Blender/Claude/EarlyValley/FBX";
        public const string Folder = "Assets/Echo/Art/Environments/EarlyValley";

        public const string ValleyModule = "EV_AwakeningValley";
        public const string CliffsModule = "EV_WarFrontCliffs";
        public const string BlossomModule = "EV_BlossomCanopy";

        public const string ValleyRootName = "Valley Vista";
        public const string CoastRootName = "Coastal Vista";

        [MenuItem("Echo/Import Early Valley Vista")]
        public static void ImportAssets()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);

            Material valley = MillToSaltcoastBuilder.PaintedMaterial("EV_valley", outlined: false, Folder);
            valley.SetFloat("_ShadowTint", 0.66f);
            valley.SetColor("_ShadowHue", new Color(0.76f, 0.7f, 0.98f, 1f));
            valley.SetFloat("_Threshold", 0.2f);
            valley.SetFloat("_OutlineWidth", 0f);
            valley.SetFloat("_Haze", 0.42f);
            valley.SetFloat("_Gloom", 1f);
            valley.SetFloat("_RimStrength", 0.08f);
            valley.SetColor("_RimColor", new Color(0.92f, 0.84f, 1f, 1f));
            EditorUtility.SetDirty(valley);

            Material coast = MillToSaltcoastBuilder.PaintedMaterial("EV_coast", outlined: false, Folder);
            coast.SetFloat("_ShadowTint", 0.7f);
            coast.SetColor("_ShadowHue", new Color(0.84f, 0.88f, 1.02f, 1f));
            coast.SetFloat("_Threshold", 0.2f);
            coast.SetFloat("_OutlineWidth", 0f);
            coast.SetFloat("_Haze", 0.42f);
            coast.SetFloat("_Gloom", 1f);
            coast.SetFloat("_RimStrength", 0.07f);
            coast.SetColor("_RimColor", new Color(1f, 0.96f, 0.88f, 1f));
            EditorUtility.SetDirty(coast);

            Material blossom = MillToSaltcoastBuilder.PaintedMaterial("EV_blossom", outlined: false, Folder);
            blossom.SetFloat("_ShadowTint", 0.72f);
            blossom.SetColor("_ShadowHue", new Color(0.86f, 0.8f, 1.02f, 1f));
            blossom.SetFloat("_Threshold", 0.18f);
            blossom.SetFloat("_OutlineWidth", 0f);
            blossom.SetFloat("_Haze", 0.72f);
            blossom.SetFloat("_Gloom", 1f);
            blossom.SetFloat("_RimStrength", 0.08f);
            blossom.SetColor("_RimColor", new Color(1f, 0.9f, 0.95f, 1f));
            EditorUtility.SetDirty(blossom);

            var materials = new Dictionary<string, Material>
            {
                ["EV_valley"] = valley,
                ["EV_coast"] = coast,
                ["EV_blossom"] = blossom,
            };

            foreach (string module in new[] { ValleyModule, CliffsModule, BlossomModule })
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/{module}.fbx", $"{Folder}/{module}.fbx", materials);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] EarlyValley vista imported into {Folder} (3 FBXs, 3 Echo/Toon materials).");
        }

        /// <summary>
        /// Places the continuous sculpted pear valley and blossom ridge canopy under a dedicated root
        /// (<see cref="ValleyRootName"/>), kept separate from Awakening Layout/Scenery and completely collider-free.
        /// </summary>
        public static GameObject PlaceAwakeningValley(Transform parent = null)
        {
            var root = new GameObject(ValleyRootName);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            PlaceVistaModule(ValleyModule, root.transform, castShadows: true);
            PlaceVistaModule(BlossomModule, root.transform, castShadows: false);
            StripColliders(root);
            return root;
        }

        /// <summary>
        /// Places the continuous sculpted coastal headlands, ruined watchtower ridge and distant Saltcoast harbour
        /// panorama under <see cref="CoastRootName"/>, completely collider-free.
        /// </summary>
        public static GameObject PlaceWarFrontCliffs(Transform parent = null)
        {
            var root = new GameObject(CoastRootName);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            PlaceVistaModule(CliffsModule, root.transform, castShadows: true);
            StripColliders(root);
            return root;
        }

        static void PlaceVistaModule(string module, Transform parent, bool castShadows)
        {
            GameObject placed = MillToSaltcoastBuilder.Place(module, parent, Vector3.zero, 0f, Folder);
            if (placed == null)
            {
                return;
            }

            foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.gameObject.isStatic = true;
            }
        }

        static void StripColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }
        }
    }
}
