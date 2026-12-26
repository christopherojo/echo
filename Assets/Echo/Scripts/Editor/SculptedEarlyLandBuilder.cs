using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Antigravity's sculpted land of the War Front (<c>Art/Blender/Antigravity/WarFrontLand</c>), placed at walkable Y = 0
    /// in place of the flat kit ground, without colliders of its own. Of its Awakening land only the paint is left, which the
    /// lessons' models use, and the two piers beside the hurdle: the Awakening has a new land
    /// (<see cref="AwakeningSceneBuilder"/>).
    /// </summary>
    public static class SculptedEarlyLandBuilder
    {
        const string AwSource = "Art/Blender/Antigravity/AwakeningLand/FBX";
        public const string AwFolder = "Assets/Echo/Art/Environments/AwakeningLand";

        const string WfSource = "Art/Blender/Antigravity/WarFrontLand/FBX";
        public const string WfFolder = "Assets/Echo/Art/Environments/WarFrontLand";
        public const string WfRootName = "WarFront Sculpted Land";

        static readonly string[] WfModules =
        {
            "WF_SculptedGround",
            "WF_SculptedProps",
            "WF_SculptedPlants",
            "WF_SculptedWater",
        };

        // Flat/superseded ground, prism cliffs, and sea meshes replaced by WarFrontLand (keep WF_Arch, WF_Terrace, WF_Timber, WF_Lighthouse, Saltcoast Market & SaltcoastLand).
        static readonly string[] WfHiddenExact =
        {
            "WF_Land",
            "WF_Stones",
            "WF_Sea",
        };

        [MenuItem("Echo/Import Sculpted Early Lands")]
        public static void ImportAll()
        {
            ImportAwakening();
            ImportWarFront();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The paint of the Awakening's lessons and the piers of its hurdle.</summary>
        public static void ImportAwakening()
        {
            ArenaSceneBuilder.EnsureFolder(AwFolder);
            var mats = new Dictionary<string, Material>
            {
                ["AW_painted"] = ConfigurePaintedMaterial("AW_painted", AwFolder,
                    shadowTint: 0.66f, shadowHue: new Color(0.86f, 0.80f, 1.05f), threshold: 0.18f, outlineWidth: 0.0045f),
                ["AW_leafy"] = ConfigureLeafyMaterial("AW_leafy", AwFolder,
                    shadowTint: 0.70f, shadowHue: new Color(0.88f, 0.82f, 1.04f), threshold: 0.16f),
            };
            ImportFbx($"{AwSource}/AW_HurdleFlanks.fbx", $"{AwFolder}/AW_HurdleFlanks.fbx", mats);
        }

        public static void ImportWarFront()
        {
            ArenaSceneBuilder.EnsureFolder(WfFolder);
            Material ground = ConfigureGroundMaterial("WF_ground", WfFolder,
                shadowTint: 0.70f, shadowHue: new Color(0.86f, 0.88f, 1.04f), threshold: 0.18f, haze: 1f, rimStrength: 0.03f);
            Material painted = ConfigurePaintedMaterial("WF_painted_land", WfFolder,
                shadowTint: 0.68f, shadowHue: new Color(0.88f, 0.88f, 1.04f), threshold: 0.18f, outlineWidth: 0.005f);
            Material leafy = ConfigureLeafyMaterial("WF_leafy_land", WfFolder,
                shadowTint: 0.72f, shadowHue: new Color(0.90f, 0.90f, 1.02f), threshold: 0.16f);
            Material sea = MillToSaltcoastBuilder.ModelMaterial("WF_sea_land", "Echo/Water", WfFolder);
            sea.SetColor("_Deep", new Color(0.11f, 0.44f, 0.56f));
            sea.SetColor("_Bright", new Color(0.30f, 0.68f, 0.74f));
            sea.SetColor("_Foam", new Color(0.94f, 0.98f, 1f));
            sea.SetFloat("_Speed", 1.8f);
            sea.SetFloat("_ShadowTint", 0.78f);
            EditorUtility.SetDirty(sea);

            var mats = new Dictionary<string, Material>
            {
                ["WF_ground"] = ground,
                ["WF_painted"] = painted,
                ["WF_leafy"] = leafy,
                ["WF_sea"] = sea,
            };

            foreach (string module in WfModules)
            {
                ImportFbx($"{WfSource}/{module}.fbx", $"{WfFolder}/{module}.fbx", mats);
            }

            Debug.Log($"[Echo] WarFrontLand imported into {WfFolder}");
        }

        public static GameObject PlaceWarFront(Transform parent = null)
        {
            var root = new GameObject(WfRootName);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            foreach (string module in WfModules)
            {
                bool isWater = module.Contains("Water");
                bool isPlants = module.Contains("Plants");
                PlaceModule(module, WfFolder, root.transform, castShadows: !isWater && !isPlants);
            }

            StripColliders(root);
            return root;
        }

        /// <summary>
        /// Disables legacy flat WF_Land, prism WF_Stones, and WF_Sea inside War Front Field (keeping WF_Arch, WF_Timber,
        /// WF_Terrace, WF_GateWest, WF_GateEast, WF_Lighthouse, SaltcoastMarket, and SaltcoastLand untouched).
        /// </summary>
        public static int HideLegacyWarFrontGround(GameObject fieldRoot)
        {
            if (fieldRoot == null)
            {
                return 0;
            }

            int hidden = 0;
            foreach (Transform child in fieldRoot.transform)
            {
                bool hide = false;
                for (int i = 0; i < WfHiddenExact.Length; i++)
                {
                    if (child.name == WfHiddenExact[i])
                    {
                        hide = true;
                        break;
                    }
                }

                if (!hide)
                {
                    continue;
                }

                foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = false;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    hidden++;
                }
            }

            Debug.Log($"[Echo] Hidden {hidden} legacy WarFront ground/cliff/sea renderers.");
            return hidden;
        }

        static Material ConfigureGroundMaterial(string name, string folder, float shadowTint, Color shadowHue, float threshold, float haze, float rimStrength)
        {
            Material mat = MillToSaltcoastBuilder.PaintedMaterial(name, outlined: false, folder);
            mat.SetColor("_Albedo", Color.white);
            mat.SetFloat("_UseShade", 1f);
            mat.SetFloat("_ShadowTint", shadowTint);
            mat.SetColor("_ShadowHue", shadowHue);
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Haze", haze);
            mat.SetFloat("_Gloom", 1f);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetShaderPassEnabled("SRPDefaultUnlit", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material ConfigurePaintedMaterial(string name, string folder, float shadowTint, Color shadowHue, float threshold, float outlineWidth)
        {
            Material mat = MillToSaltcoastBuilder.PaintedMaterial(name, outlined: outlineWidth > 0f, folder);
            mat.SetColor("_Albedo", Color.white);
            mat.SetFloat("_UseShade", 1f);
            mat.SetFloat("_ShadowTint", shadowTint);
            mat.SetColor("_ShadowHue", shadowHue);
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetColor("_OutlineColor", new Color(0.14f, 0.10f, 0.16f));
            mat.SetFloat("_Haze", 1f);
            mat.SetFloat("_Gloom", 1f);
            mat.SetFloat("_RimStrength", 0.05f);
            mat.SetShaderPassEnabled("SRPDefaultUnlit", outlineWidth > 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material ConfigureLeafyMaterial(string name, string folder, float shadowTint, Color shadowHue, float threshold)
        {
            Material mat = MillToSaltcoastBuilder.PaintedMaterial(name, outlined: false, folder);
            mat.SetColor("_Albedo", Color.white);
            mat.SetFloat("_UseShade", 1f);
            mat.SetFloat("_ShadowTint", shadowTint);
            mat.SetColor("_ShadowHue", shadowHue);
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_OutlineWidth", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetFloat("_Haze", 1f);
            mat.SetFloat("_Gloom", 1f);
            mat.SetFloat("_RimStrength", 0.06f);
            mat.SetShaderPassEnabled("SRPDefaultUnlit", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ImportFbx(string source, string destination, Dictionary<string, Material> materials)
        {
            if (File.Exists(source))
            {
                MillToSaltcoastBuilder.ImportModel(source, destination, materials);
            }
            else if (File.Exists(destination))
            {
                string tmp = Path.GetTempFileName();
                File.Copy(destination, tmp, true);
                MillToSaltcoastBuilder.ImportModel(tmp, destination, materials);
                File.Delete(tmp);
            }
            else
            {
                throw new FileNotFoundException($"Sculpted terrain FBX missing: {source}");
            }
        }

        static void PlaceModule(string module, string folder, Transform parent, bool castShadows)
        {
            GameObject placed = MillToSaltcoastBuilder.Place(module, parent, Vector3.zero, 0f, folder);
            if (placed == null)
            {
                return;
            }

            foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.gameObject.isStatic = true;
            }
        }

        static void StripColliders(GameObject root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
        }
    }
}
