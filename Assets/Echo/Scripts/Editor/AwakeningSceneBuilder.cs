using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Session;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Generates Awakening, the campaign's first scene (docs/gameplay/opening/AWAKENING.md): the plaza and the road to
    /// the broken arch from the two Blender layouts (Art/Blender/Awakening), invisible collision blockout, the usual
    /// party, shared camera and HUD, and the harmless past guard that runs to the arch.
    /// Run with -executeMethod Echo.Editor.AwakeningSceneBuilder.Build (it also rebuilds the shared prefabs). Existing
    /// config, look and material assets are kept, so tuning and a swapped guide look survive a rebuild.
    /// </summary>
    public static class AwakeningSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/Awakening.unity";
        public const string ConfigPath = "Assets/Echo/Config/Awakening.asset";
        public const string GuideLookPath = "Assets/Echo/Config/AwakeningGuideLook.asset";
        public const string Folder = "Assets/Echo/Art/Environments/Awakening";
        public const string LayoutPath = Folder + "/AwakeningLayout.fbx";
        public const string SceneryPath = Folder + "/AwakeningScenery.fbx";
        public const string GuideMaterialPath = Folder + "/Guide/AwakeningGuide.mat";
        public const string GuideControllerPath = Folder + "/Guide/AwakeningGuide.controller";
        const string MaterialsFolder = Folder + "/Materials";

        const string LayoutSource = "Art/Blender/Awakening/AwakeningLayout.fbx";
        const string ScenerySource = "Art/Blender/Awakening/Expansion/Scenery.fbx";
        static readonly string[] PaletteSources =
        {
            "Art/Blender/Awakening/modules.json", "Art/Blender/Awakening/Expansion/modules.json", "Art/Blender/FracturedBridge/modules.json",
            "Art/Blender/ForgottenVillage/modules.json", "Art/Blender/OrchardCrossing/modules.json",
            "Art/Blender/OrchardCrossing/MillRun/modules.json",
        };

        public const string LayoutRootName = "Awakening Layout";
        public const string SceneryRootName = "Awakening Scenery";
        public const string CollisionRootName = "Awakening Collision";

        /// <summary>Player 1's feet: below the tree, left of the seal.</summary>
        public static readonly Vector3 SpawnPosition = new Vector3(-3f, 0.05f, -2f);

        // Spatial contract (AWAKENING.md), Unity metres, +Z toward the arch.
        public static readonly Vector3 PlazaCentre = new Vector3(0f, -0.2f, 0f);
        public static readonly Vector3 PlazaSize = new Vector3(16f, 0.4f, 12f);
        public static readonly Vector3 RoadCentre = new Vector3(0f, -0.2f, 13f);
        public static readonly Vector3 RoadSize = new Vector3(4f, 0.4f, 14f);
        public static readonly Vector3 TreeTrunk = new Vector3(-5.48f, 0f, 0.8f);
        public const float TrunkRadius = 0.8f;
        /// <summary>The first arch's road, as a floor rectangle (x, z). The tutorial street continues from its north end.</summary>
        public static Rect RoadArea => Rect.MinMaxRect(RoadCentre.x - RoadSize.x * 0.5f, RoadCentre.z - RoadSize.z * 0.5f,
            RoadCentre.x + RoadSize.x * 0.5f, RoadCentre.z + RoadSize.z * 0.5f);

        /// <summary>Invisible rails along every edge; taller than any jump.</summary>
        public const float RailHeight = 4f;
        const float RailThickness = 0.5f;

        // Materials that read as memory rather than matter: low-opacity lavender, no shadows.
        static readonly HashSet<string> MemoryPalette = new HashSet<string> { "ghost", "mist", "faint", "lilac" };
        static readonly Color MemoryColor = new Color(0.78f, 0.66f, 1f, 0.28f);

        [MenuItem("Echo/Build Awakening")]
        public static void Build()
        {
            // Import before the scene exists: NewScene unloads unused assets, which would invalidate references.
            ImportLayout(LayoutSource, LayoutPath);
            ImportLayout(ScenerySource, SceneryPath);
            BuildGuideAssets();
            TutorialStretchBuilder.ImportAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            var config = ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(ConfigPath);
            AwakeningGuideLook look = LoadOrCreateGuideLook();

            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            AimCampaignCamera(rig, config, config.OpeningFocus);

            GameObject layout = PlaceLayout(LayoutPath, LayoutRootName);
            GameObject scenery = PlaceLayout(SceneryPath, SceneryRootName);
            OrientLayouts(layout, scenery);
            CutAqueductOverTheRoad(layout, scenery);
            CreateCollision(assets);

            var guideObject = new GameObject("Awakening Guide");
            var guide = guideObject.AddComponent<AwakeningGuide>();
            Set(guide, "_look", look);

            var director = new GameObject("Awakening Director").AddComponent<AwakeningDirector>();
            Set(director, "_config", config);
            Set(director, "_joinManager", joinManager);
            Set(director, "_guide", guide);
            Set(director, "_cameraRig", rig);
            Set(director, "_hint", CreateHint(hud.transform));
            TutorialStretchBuilder.Build(assets, joinManager, director, hud, MemoryMaterial(),
                AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath), new[] { layout, scenery });
            GoldenHareBuilder.PlaceForScene(Echo.Menus.SceneNames.Awakening, joinManager);
            hud.AddComponent<Echo.UI.SceneFadeIn>();
            AtmosphereBuilder.Apply();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Awakening scene written to {ScenePath}");
        }

        static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The campaign's view, lower than the arena's: about 29 degrees down, as in the gameplay mockups. In Awakening it
        /// opens like the Blender view, from (0, 10, -14) toward (0, 0, 3.9).
        /// </summary>
        internal static void AimCampaignCamera(SharedCameraRig rig, AwakeningConfig config, Vector3 focus)
        {
            Quaternion rotation = Quaternion.Euler(config.CameraPitch, 0f, 0f);
            Vector3 position = focus - rotation * Vector3.forward * config.CameraDistance;
            rig.transform.SetPositionAndRotation(position, rotation);
            GameObject.FindWithTag("MainCamera").transform.SetPositionAndRotation(position, rotation);
            var serialized = new SerializedObject(rig);
            serialized.FindProperty("_closestOverride").floatValue = config.CameraDistance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Layouts ---------------------------------------------------------------------------------------------

        /// <summary>Copies a Blender layout into the project (when it changed) and imports it in metres, without colliders.</summary>
        internal static void ImportLayout(string source, string destination)
        {
            if (!File.Exists(source))
            {
                throw new FileNotFoundException($"Awakening layout not found at {source}");
            }

            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(destination));
            if (!File.Exists(destination) || !SameBytes(source, destination))
            {
                File.Copy(source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            }

            var importer = (ModelImporter)AssetImporter.GetAtPath(destination);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.addCollider = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.SaveAndReimport();

            // Flat URP materials by palette name instead of the Blender preview shading.
            Dictionary<string, Color> palette = LoadPalette();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(destination))
            {
                if (asset is Material embedded)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name),
                        PaletteMaterial(embedded.name, palette));
                }
            }

            importer.SaveAndReimport();
        }

        static bool SameBytes(string a, string b)
        {
            var infoA = new FileInfo(a);
            var infoB = new FileInfo(b);
            if (infoA.Length != infoB.Length)
            {
                return false;
            }

            byte[] bytesA = File.ReadAllBytes(a);
            byte[] bytesB = File.ReadAllBytes(b);
            for (int i = 0; i < bytesA.Length; i++)
            {
                if (bytesA[i] != bytesB[i])
                {
                    return false;
                }
            }

            return true;
        }

        static Dictionary<string, Color> LoadPalette()
        {
            var palette = new Dictionary<string, Color>();
            foreach (string path in PaletteSources)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                // "palette": { "stone": "a08c92", ... } (Orchard Crossing calls it "colors_sRGB"). The first kit to name a colour wins.
                Match block = Regex.Match(File.ReadAllText(path), "\"(?:palette|colors_sRGB)\"\\s*:\\s*\\{([^}]*)\\}");
                foreach (Match entry in Regex.Matches(block.Groups[1].Value, "\"(\\w+)\"\\s*:\\s*\"([0-9a-fA-F]{6})\""))
                {
                    if (!palette.ContainsKey(entry.Groups[1].Value) && ColorUtility.TryParseHtmlString("#" + entry.Groups[2].Value, out Color color))
                    {
                        palette[entry.Groups[1].Value] = color;
                    }
                }
            }

            return palette;
        }

        /// <summary>AW_stone, AX_stone and so on all share one material per palette name.</summary>
        static Material PaletteMaterial(string blenderName, Dictionary<string, Color> palette)
        {
            string key = Regex.Replace(blenderName, "^(A[WX]|FB|FV|OC|MH)_", "");
            key = Regex.Replace(key, "\\.\\d+$", "");
            string path = $"{MaterialsFolder}/AW_{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            ArenaSceneBuilder.EnsureFolder(MaterialsFolder);
            Color color = palette.TryGetValue(key, out Color found) ? found : new Color(0.6f, 0.6f, 0.6f);
            if (MemoryPalette.Contains(key))
            {
                material = TransparentLit(new Color(color.r, color.g, color.b, MemoryColor.a));
            }
            else if (key == "water")
            {
                material = TransparentLit(new Color(color.r, color.g, color.b, 0.55f));
            }
            else
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.1f);
            }

            material.name = $"AW_{key}";
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static Material TransparentLit(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        internal static Material MemoryMaterial()
        {
            string path = $"{MaterialsFolder}/AW_Memory.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                ArenaSceneBuilder.EnsureFolder(MaterialsFolder);
                material = TransparentLit(MemoryColor);
                material.name = "AW_Memory";
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>One instance of a layout at the origin. Memory architecture turns translucent; small drifting bits cast no shadow.</summary>
        /// <summary>
        /// The expansion's aqueduct crosses the street at Z 29 with its tops above the paving: a false wall in the
        /// pursuit lane (tutorial review R02). The two spans over the road (centres within 4 m of X 0) go; the outer
        /// arches stay. No collider or second jump replaces them.
        /// </summary>
        static void CutAqueductOverTheRoad(params GameObject[] roots)
        {
            var cut = new List<GameObject>();
            foreach (GameObject root in roots)
            {
                foreach (Transform piece in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!piece.name.StartsWith("AX_Aqueduct") || !piece.TryGetComponent(out Renderer renderer))
                    {
                        continue;
                    }

                    Vector3 centre = renderer.bounds.center;
                    if (Mathf.Abs(centre.x) < 4f && Mathf.Abs(centre.z - 29f) < 3f)
                    {
                        cut.Add(piece.gameObject);
                    }
                }
            }

            foreach (GameObject piece in cut)
            {
                Object.DestroyImmediate(piece);
            }

            Debug.Log($"[Echo] Aqueduct spans cut over the road: {cut.Count}.");
        }

        internal static GameObject PlaceLayout(string path, string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Material memory = MemoryMaterial();
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                string objectName = renderer.name;
                bool isMemory = objectName.StartsWith("AW_HouseMemory") || objectName.StartsWith("AX_Memory");
                if (isMemory)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = memory;
                    }

                    renderer.sharedMaterials = materials;
                }

                bool castsNoShadow = isMemory || objectName.StartsWith("AW_Drift") || objectName.StartsWith("AW_Drop")
                    || objectName.StartsWith("AW_Petals") || objectName.StartsWith("AX_MemoryThread") || objectName.StartsWith("AX_RisingWater");
                foreach (Material material in renderer.sharedMaterials)
                {
                    castsNoShadow |= material != null && material.renderQueue >= (int)RenderQueue.Transparent;
                }

                if (castsNoShadow)
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return instance;
        }

        /// <summary>
        /// The tree belongs on the left and the arch ahead. If the importer turned the layouts round on both axes, turn
        /// their visual roots 180 degrees about Y (collision is built separately, in Unity coordinates).
        /// </summary>
        static void OrientLayouts(GameObject layout, GameObject scenery)
        {
            Bounds? tree = BoundsOf(layout, "AW_PearTree");
            Bounds? arch = BoundsOf(layout, "AW_ArchLeft");
            if (tree == null || arch == null)
            {
                Debug.LogWarning("[Echo] Awakening layout has no AW_PearTree or AW_ArchLeft; orientation not checked.");
                return;
            }

            if (tree.Value.center.x > 0f && arch.Value.center.z < 0f)
            {
                layout.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                scenery.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                Debug.Log("[Echo] Awakening layouts turned 180 degrees to put the tree left and the arch ahead.");
            }
        }

        public static Bounds? BoundsOf(GameObject root, string prefix)
        {
            Bounds? bounds = null;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.name.StartsWith(prefix))
                {
                    continue;
                }

                if (bounds == null)
                {
                    bounds = renderer.bounds;
                }
                else
                {
                    Bounds grown = bounds.Value;
                    grown.Encapsulate(renderer.bounds);
                    bounds = grown;
                }
            }

            return bounds;
        }

        // ---- Collision ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Two continuous floors, rails along every edge (open only into the 4 m road), the trunk, and a visible
        /// temporary end at Z 19. Floors and rails are invisible: the layout is the picture.
        /// </summary>
        static void CreateCollision(SharedAssets assets)
        {
            Transform root = new GameObject(CollisionRootName).transform;
            Collider("Plaza Floor", root, PlazaCentre, PlazaSize);
            Collider("Road Floor", root, RoadCentre, RoadSize);

            float plazaWest = PlazaCentre.x - PlazaSize.x * 0.5f;
            float plazaEast = PlazaCentre.x + PlazaSize.x * 0.5f;
            float plazaSouth = PlazaCentre.z - PlazaSize.z * 0.5f;
            float plazaNorth = PlazaCentre.z + PlazaSize.z * 0.5f;
            float roadWest = RoadCentre.x - RoadSize.x * 0.5f;
            float roadEast = RoadCentre.x + RoadSize.x * 0.5f;
            float roadNorth = RoadCentre.z + RoadSize.z * 0.5f;
            float half = RailThickness * 0.5f;
            float railY = RailHeight * 0.5f;

            Collider("Rail West", root, new Vector3(plazaWest - half, railY, PlazaCentre.z), new Vector3(RailThickness, RailHeight, PlazaSize.z + RailThickness * 2f));
            Collider("Rail East", root, new Vector3(plazaEast + half, railY, PlazaCentre.z), new Vector3(RailThickness, RailHeight, PlazaSize.z + RailThickness * 2f));
            Collider("Rail South", root, new Vector3(PlazaCentre.x, railY, plazaSouth - half), new Vector3(PlazaSize.x, RailHeight, RailThickness));

            // North edge: shoulders either side of the road's opening.
            float westShoulder = roadWest - plazaWest;
            float eastShoulder = plazaEast - roadEast;
            Collider("Rail North West", root, new Vector3(plazaWest + westShoulder * 0.5f, railY, plazaNorth + half), new Vector3(westShoulder, RailHeight, RailThickness));
            Collider("Rail North East", root, new Vector3(roadEast + eastShoulder * 0.5f, railY, plazaNorth + half), new Vector3(eastShoulder, RailHeight, RailThickness));

            float roadLength = roadNorth - plazaNorth;
            float roadMid = (roadNorth + plazaNorth) * 0.5f;
            Collider("Road Rail West", root, new Vector3(roadWest - half, railY, roadMid), new Vector3(RailThickness, RailHeight, roadLength + RailThickness));
            Collider("Road Rail East", root, new Vector3(roadEast + half, railY, roadMid), new Vector3(RailThickness, RailHeight, roadLength + RailThickness));

            // The road continues into the tutorial street (TutorialStretchBuilder); the old temporary end at Z 19 is gone.

            var trunk = new GameObject("Tree Trunk");
            trunk.transform.SetParent(root, false);
            trunk.transform.position = TreeTrunk;
            var capsule = trunk.AddComponent<CapsuleCollider>();
            capsule.radius = TrunkRadius;
            capsule.height = 4f;
            capsule.center = new Vector3(0f, 2f, 0f);
            trunk.isStatic = true;
        }

        static void Collider(string name, Transform parent, Vector3 centre, Vector3 size)
        {
            var block = new GameObject(name);
            block.transform.SetParent(parent, false);
            block.transform.position = centre;
            block.AddComponent<BoxCollider>().size = size;
            block.isStatic = true;
        }

        // ---- Guide ---------------------------------------------------------------------------------------------

        /// <summary>
        /// The guide's own material and animator, made once from the current guard's clips. Kept apart from the player's
        /// controller and the combat echo's material, so either can change without the other.
        /// </summary>
        static void BuildGuideAssets()
        {
            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(GuideMaterialPath));
            if (AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath) == null)
            {
                var material = new Material(Shader.Find("Echo/Glow")) { name = "AwakeningGuide" };
                material.SetColor("_BaseColor", new Color(0.97f, 0.93f, 0.82f));
                material.SetFloat("_Strength", 1.2f);
                material.SetFloat("_Alpha", 0.6f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(material, GuideMaterialPath);
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(GuideControllerPath) != null)
            {
                return;
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(CharacterBuilder.AnimationsPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            if (clips.Count == 0)
            {
                Debug.LogWarning($"[Echo] No guard clips at {CharacterBuilder.AnimationsPath}; the guide will stand still.");
                return;
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GuideControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AddState(machine, "Idle", clips, "Guard_Idle", true);
            AddState(machine, "Jog", clips, "Jog_Fwd_Loop", false);
            AddState(machine, "Hold", clips, "Parry", false);
            AddState(machine, "Strike", clips, "Parry_Deflect", false);
        }

        static void AddState(AnimatorStateMachine machine, string name, Dictionary<string, AnimationClip> clips, string clip, bool isDefault)
        {
            AnimatorState state = machine.AddState(name);
            clips.TryGetValue(clip, out AnimationClip motion);
            state.motion = motion;
            if (isDefault)
            {
                machine.defaultState = state;
            }
        }

        static AwakeningGuideLook LoadOrCreateGuideLook()
        {
            return ArenaSceneBuilder.LoadOrCreateAsset<AwakeningGuideLook>(GuideLookPath, look =>
            {
                look.Model = CharacterBuilder.LoadModel();
                look.Controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(GuideControllerPath);
                look.Material = AssetDatabase.LoadAssetAtPath<Material>(GuideMaterialPath);
            });
        }

        // ---- HUD ---------------------------------------------------------------------------------------------

        static Text CreateHint(Transform hud)
        {
            var text = new GameObject("Movement Hint", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(hud, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.97f, 0.9f, 0.9f);
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2f, -2f);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 90f);
            rect.sizeDelta = new Vector2(900f, 60f);
            text.text = "";
            return text;
        }
    }
}
