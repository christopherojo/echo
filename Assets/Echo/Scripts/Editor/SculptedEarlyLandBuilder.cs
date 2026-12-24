using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Imports and places Antigravity's TRUE D51 sculpted landscapes (<c>Art/Blender/Antigravity/AwakeningLand</c>
    /// and <c>Art/Blender/Antigravity/WarFrontLand</c>) directly at walkable Y = 0.0, and disables the legacy flat
    /// kit ground/floor/road renderers so players walk directly on sculpted mossy earth, flagstones, cliff gorges,
    /// terraced orchard slopes, blast-cratered battlefield berms, and chalk sea cliffs.
    ///
    /// Zero colliders are added to these meshes — all existing PlayMode/EditMode collision boxes and triggers stay
    /// untouched so campaign tests remain 100% compatible.
    /// </summary>
    public static class SculptedEarlyLandBuilder
    {
        const string AwSource = "Art/Blender/Antigravity/AwakeningLand/FBX";
        public const string AwFolder = "Assets/Echo/Art/Environments/AwakeningLand";
        public const string AwRootName = "Awakening Sculpted Land";

        const string WfSource = "Art/Blender/Antigravity/WarFrontLand/FBX";
        public const string WfFolder = "Assets/Echo/Art/Environments/WarFrontLand";
        public const string WfRootName = "WarFront Sculpted Land";

        static readonly string[] AwModules =
        {
            "AW_SculptedGround",
            "AW_SculptedProps",
            "AW_SculptedPlants",
            "AW_SculptedWater",
        };

        static readonly string[] AwEarlyDressingModules =
        {
            "AW_EarlyDressing_Flags",
            "AW_EarlyDressing_Props",
            "AW_EarlyDressing_Backdrop",
            "AW_EarlyDressing_Plants",
            "AW_EarlyDressing_Water",
        };

        /// <summary>Wave 9 Blender 4.2 sculpted props & architectural modules for Awakening (PT-14, PT-15, PT-16).</summary>
        public static readonly string[] AwW9CraftModules =
        {
            "AW_HurdleFlanks",
            "AW_TrialBays",
            "AW_PracticeWard",
            "AW_PracticeWardShield",
            "AW_ResonanceBellFrame",
            "AW_ResonanceBellBody",
            "AW_PlungeMedallion",
            "AW_PlungeCore",
            "AW_ChimeArch",
            "AW_ChimePendant",
            "AW_SanctuaryPedestal",
            "AW_BridgeTerrace",
            "AW_BridgeTerracePlants",
            "AW_PostHareRuins",
            "AW_CottageFloor",
            "AW_CottageFurniture",
        };

        static readonly string[] WfModules =
        {
            "WF_SculptedGround",
            "WF_SculptedProps",
            "WF_SculptedPlants",
            "WF_SculptedWater",
        };

        // Flat kit ground/floor/cliff/skirt prefixes replaced by AwakeningLand (all vertical architecture stays visible).
        static readonly string[] AwHiddenPrefixes =
        {
            "AW_Flagstone",
            "AW_Grass",
            "AW_Rim",
            "FB_Cliff",
            "FB_GrassBank",
            "FB_BrokenLanding",
            "FB_VillageRoad",
            "FB_PracticeLane",
            "MC_Path",
            "MC_Meadow",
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

        public static void ImportAwakening()
        {
            ArenaSceneBuilder.EnsureFolder(AwFolder);
            Material ground = ConfigureGroundMaterial("AW_ground", AwFolder,
                shadowTint: 0.68f, shadowHue: new Color(0.84f, 0.78f, 1.06f), threshold: 0.18f, haze: 1f, rimStrength: 0.04f);
            Material painted = ConfigurePaintedMaterial("AW_painted", AwFolder,
                shadowTint: 0.66f, shadowHue: new Color(0.86f, 0.80f, 1.05f), threshold: 0.18f, outlineWidth: 0.0045f);
            Material leafy = ConfigureLeafyMaterial("AW_leafy", AwFolder,
                shadowTint: 0.70f, shadowHue: new Color(0.88f, 0.82f, 1.04f), threshold: 0.16f);
            Material mcWater = AssetDatabase.LoadAssetAtPath<Material>("Assets/Echo/Art/Environments/MillCourt/MC_water.mat");
            Material water = mcWater != null ? mcWater : MillToSaltcoastBuilder.ModelMaterial("AW_water", "Echo/Water", AwFolder);
            if (mcWater == null)
            {
                water.SetColor("_Deep", new Color(0.20f, 0.36f, 0.56f));
                water.SetColor("_Bright", new Color(0.46f, 0.62f, 0.82f));
                water.SetColor("_Foam", new Color(0.92f, 0.94f, 1f));
                water.SetFloat("_Speed", 2.4f);
                water.SetFloat("_ShadowTint", 0.72f);
                EditorUtility.SetDirty(water);
            }

            var mats = new Dictionary<string, Material>
            {
                ["AW_ground"] = ground,
                ["AW_painted"] = painted,
                ["AW_leafy"] = leafy,
                ["AW_water"] = water,
            };

            foreach (string module in AwModules)
            {
                ImportFbx($"{AwSource}/{module}.fbx", $"{AwFolder}/{module}.fbx", mats);
            }

            foreach (string module in AwEarlyDressingModules)
            {
                if (File.Exists($"{AwSource}/{module}.fbx") || File.Exists($"{AwFolder}/{module}.fbx"))
                {
                    ImportFbx($"{AwSource}/{module}.fbx", $"{AwFolder}/{module}.fbx", mats);
                }
            }

            foreach (string module in AwW9CraftModules)
            {
                if (File.Exists($"{AwSource}/{module}.fbx") || File.Exists($"{AwFolder}/{module}.fbx"))
                {
                    ImportFbx($"{AwSource}/{module}.fbx", $"{AwFolder}/{module}.fbx", mats);
                }
            }

            Debug.Log($"[Echo] AwakeningLand imported into {AwFolder}");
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

        public static GameObject PlaceAwakening(Transform parent = null)
        {
            var root = new GameObject(AwRootName);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            foreach (string module in AwModules)
            {
                bool isWater = module.Contains("Water");
                bool isPlants = module.Contains("Plants");
                PlaceModule(module, AwFolder, root.transform, castShadows: !isWater && !isPlants);
            }

            foreach (string module in AwEarlyDressingModules)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{AwFolder}/{module}.fbx") != null)
                {
                    bool castShadows = module == "AW_EarlyDressing_Props";
                    PlaceModule(module, AwFolder, root.transform, castShadows: castShadows);
                }
            }

            StripColliders(root);
            return root;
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
        /// Disables MeshRenderers of legacy flat kit ground/flagstone/grass/cliff slabs across Awakening while leaving
        /// all vertical architecture, ruins, arches, cottages, bridge ghost spans, colliders, and root names intact.
        /// </summary>
        public static int HideLegacyAwakeningGround(params GameObject[] roots)
        {
            int hidden = 0;
            foreach (GameObject root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    string n = r.name;
                    for (int i = 0; i < AwHiddenPrefixes.Length; i++)
                    {
                        if (n.StartsWith(AwHiddenPrefixes[i]))
                        {
                            r.enabled = false;
                            r.shadowCastingMode = ShadowCastingMode.Off;
                            hidden++;
                            break;
                        }
                    }
                }
            }

            Debug.Log($"[Echo] Hidden {hidden} legacy flat kit floor/skirt renderers on Awakening.");
            return hidden;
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

        [MenuItem("Echo/W8 Rebuild Awakening + Capture Early Terrain")]
        public static void RebuildAwakeningAndCaptureW8()
        {
            AwakeningSceneBuilder.Build();
            CaptureW8EarlyTerrainAfter();
        }

        public static void CaptureW8EarlyTerrainAfter()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w8-early-terrain");
            Directory.CreateDirectory(outDir);

            UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                AwakeningSceneBuilder.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            foreach (Echo.World.GorgeMist mist in Object.FindObjectsByType<Echo.World.GorgeMist>(FindObjectsSortMode.None))
            {
                mist.enabled = false;
                mist.enabled = true;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam == null)
            {
                throw new System.InvalidOperationException($"No MainCamera found in {AwakeningSceneBuilder.ScenePath}");
            }

            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            const int width = 1280;
            const int height = 720;
            Vector3 offset = new Vector3(0f, 11f, -18f);
            cam.fieldOfView = 40f;
            cam.farClipPlane = 1200f;

            (string FileName, Vector3 Target)[] shots =
            {
                ("01_tutorial_street_after.png", new Vector3(0f, 0f, 38f)),
                ("01b_tutorial_neck_after.png", new Vector3(0f, 0f, 27f)),
                ("02_fractured_bridge_after.png", new Vector3(0f, 0f, 95f)),
                ("03_village_after.png", new Vector3(13f, 0f, 146f)),
                ("04_orchard_after.png", new Vector3(13f, 0f, 170f)),
                ("05_mill_approach_after.png", new Vector3(13f, 0f, 198f)),
            };

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                Vector3 wp = shots[0].Target + offset;
                cam.transform.SetPositionAndRotation(wp, Quaternion.LookRotation(shots[0].Target - wp, Vector3.up));
                cam.Render();
                cam.Render();

                foreach ((string fileName, Vector3 target) in shots)
                {
                    Vector3 pos = target + offset;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
                    float down = -cam.transform.forward.y;
                    if (down > 0.1f)
                    {
                        float ground = cam.transform.position.y / down;
                        RenderSettings.fogStartDistance = ground + 8f;
                        RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 64f;
                    }

                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    string outPath = Path.Combine(outDir, fileName);
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    Debug.Log($"[Echo] W8 saved {outPath} (cam={pos}, target={target})");
                }
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }

            var stats = ScenePerfOptimizer.MeasureScene(scene);
            Debug.Log(ScenePerfOptimizer.FormatStats(stats));
            if (stats.UniqueMaterials > 58)
            {
                var matNames = new System.Collections.Generic.SortedSet<string>();
                foreach (GameObject go in scene.GetRootGameObjects())
                {
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>(false))
                    {
                        if (!r.enabled || (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)))
                        {
                            continue;
                        }

                        foreach (Material m in r.sharedMaterials)
                        {
                            if (m != null)
                            {
                                matNames.Add($"{m.name} ({AssetDatabase.GetAssetPath(m)})");
                            }
                        }
                    }
                }

                Debug.Log("[EchoMats] " + string.Join(" | ", matNames));
            }
        }
    }
}
