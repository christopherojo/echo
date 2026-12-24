using System.Collections.Generic;
using System.IO;
using Echo.Bosses;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Stage 03 (docs/gameplay/opening/CLAUDE_NEXT.md): the mill court and the Mill Hare (Art/Blender/Claude/MillCourt and
    /// MillHare), its crown shard, and a landing in front of the First War Front, where Awakening ends and the party
    /// travels to that stage (<see cref="WarFrontSceneBuilder"/>). Floors and rails are invisible and simple. Called by
    /// <see cref="VillageOrchardBuilder"/>.
    /// </summary>
    public static class MillToSaltcoastBuilder
    {
        public const string MillFolder = "Assets/Echo/Art/Environments/MillRun";
        const string CourtSource = "Art/Blender/Claude/MillCourt";
        internal const string CourtFolder = "Assets/Echo/Art/Environments/MillCourt";
        internal const string BlossomModule = "MC_Blossom";
        const string HareSource = "Art/Blender/Claude/MillHare";
        public const string HareFolder = "Assets/Echo/Art/Characters/MillHare";
        public const string HarePath = HareFolder + "/MillHare.fbx";
        public const string HareConfigPath = "Assets/Echo/Config/MillHare.asset";
        public const string MillRootName = "Mill Court";

        const string MillSource = "Art/Blender/OrchardCrossing/MillRun";

        public static readonly Vector3 CourtCentre = new Vector3(13f, 0f, 208f);
        public const float CourtRadius = 9.1f;

        /// <summary>Where the arc of the court meets the corridor sides (X 11 and 15), south and north.</summary>
        public static readonly float CourtSouthZ = CourtCentre.z - Mathf.Sqrt(CourtRadius * CourtRadius - 4f);

        public static readonly float CourtNorthZ = CourtCentre.z + Mathf.Sqrt(CourtRadius * CourtRadius - 4f);

        public static readonly Vector3 HareHome = new Vector3(13f, 0f, 210f);

        /// <summary>Past the court: the road between its walls, then the landing that looks over the field.</summary>
        static readonly Rect[] Landing = { Blockout.Area(11f, 15f, CourtNorthZ, 222f), Blockout.Area(9f, 17f, 222f, 229f) };

        public static void ImportAssets()
        {
            AwakeningSceneBuilder.ImportLayout($"{MillSource}/FBX/MH_Shard.fbx", $"{MillFolder}/MH_Shard.fbx");
            ArenaSceneBuilder.EnsureFolder(CourtFolder);
            var materials = new Dictionary<string, Material> { ["MC_painted"] = PaintedMaterial("MC_painted", outlined: true), ["MC_leafy"] = PaintedMaterial("MC_leafy", outlined: false), ["MC_water"] = WaterMaterial() };
            foreach (string module in new[] { "MC_Court", "MC_Path", "MC_LowWall", "MC_Plants", "MC_Meadow", "MC_Water", "MC_Wheel", BlossomModule, "MC_GatePost" })
            {
                ImportModel($"{CourtSource}/FBX/{module}.fbx", $"{CourtFolder}/{module}.fbx", materials);
            }

            ImportHare();
            WarFrontSceneBuilder.ImportField();
        }

        /// <summary>White toon times the model's painted vertex colour, with cool shadows. Thin two-sided pieces go without the ink outline: it would fill them in.</summary>
        internal static Material PaintedMaterial(string name, bool outlined, string folder = CourtFolder)
        {
            Material material = ModelMaterial(name, "Echo/Toon", folder);
            material.SetShaderPassEnabled("SRPDefaultUnlit", outlined);
            material.SetColor("_Albedo", Color.white);
            material.SetFloat("_UseShade", 1f);
            material.SetFloat("_ShadowTint", 0.68f);
            material.SetColor("_ShadowHue", new Color(0.9f, 0.84f, 1.05f));
            material.SetFloat("_Threshold", 0.18f);
            material.SetFloat("_OutlineWidth", 0.008f);
            material.SetColor("_OutlineColor", new Color(0.13f, 0.09f, 0.13f));
            return material;
        }

        static Material WaterMaterial() => ModelMaterial("MC_water", "Echo/Water", CourtFolder);

        internal static Material ModelMaterial(string name, string shader, string folder)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Copies one of my models in and gives it these materials by name.</summary>
        internal static void ImportModel(string source, string destination, IEnumerable<KeyValuePair<string, Material>> materials)
        {
            if (File.Exists(source))
            {
                File.Copy(source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            }
            else if (!File.Exists(destination))
            {
                throw new FileNotFoundException($"Model not found at {source}");
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(destination);
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            CharacterBuilder.ClearRemaps(importer);
            foreach (KeyValuePair<string, Material> pair in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();
        }

        /// <summary>The Hare modelled and animated in Art/Blender/Claude/MillHare: toon materials with painted shade, 60 samples a second.</summary>
        static void ImportHare()
        {
            if (!File.Exists($"{HareSource}/MillHare.fbx"))
            {
                return;
            }

            ArenaSceneBuilder.EnsureFolder(HareFolder);
            ImportModel($"{HareSource}/MillHare.fbx", HarePath,
                CharacterBuilder.BuildMaterials($"{HareSource}/MillHare.materials.json", $"{HareFolder}/Materials"));
            TutorialStretchBuilder.ImportClips(HarePath, loop: false, keepMaterials: true);
        }

        /// <summary>Builds the court, the Hare and the landing; returns the mill's scenery root (for occlusion fading and collision).</summary>
        internal static GameObject Build(SharedAssets assets, PlayerJoinManager joinManager, GameObject hud, Transform root)
        {
            Material memory = AwakeningSceneBuilder.MemoryMaterial();
            // The pit itself is one mesh, so it stays out of the scenery that hides when it covers a player; the wheel and the
            // trees are in it. None of it is solid: the rail round the court already keeps players in.
            var pit = new GameObject("Mill Pit");
            Place("MC_Court", pit.transform, CourtCentre, 0f, CourtFolder);
            Place("MC_Path", pit.transform, CourtCentre, 0f, CourtFolder);
            Place("MC_Plants", pit.transform, CourtCentre, 0f, CourtFolder);
            // Grass under and round the orchard. It shares the court's origin, so the two hills run into each other.
            Place("MC_Meadow", pit.transform, CourtCentre, 0f, CourtFolder);
            GameObject water = Place("MC_Water", pit.transform, CourtCentre, 0f, CourtFolder);
            if (water != null)
            {
                water.GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var mill = new GameObject(MillRootName);
            var placement = JsonUtility.FromJson<CourtPlacement>(File.ReadAllText($"{CourtSource}/placement.json"));
            GameObject wheel = Place("MC_Wheel", mill.transform, CourtCentre + placement.wheel.At, placement.wheel.yaw, CourtFolder);
            foreach (CourtPiece tree in placement.trees)
            {
                GameObject blossom = Place(BlossomModule, mill.transform, CourtCentre + tree.At, tree.yaw, CourtFolder);
                if (blossom != null)
                {
                    blossom.transform.localScale *= tree.scale;
                }
            }

            // The afterimage sits outside the scenery root: never solid, never faded.
            GameObject wheelGhost = wheel != null ? WheelGhost(wheel, root, memory) : null;

            Transform collision = new GameObject("Mill Collision").transform;
            collision.SetParent(root, false);
            BuildCourtCollision(collision);

            MillHare hare = BuildHare(root, joinManager, hud);
            MillHareArena arena = BuildArena(root, joinManager, hare, memory, wheel, wheelGhost);
            BuildLanding(root, collision, joinManager, hud, arena);
            return mill;
        }

        /// <summary>Written by Art/Blender/Claude/MillCourt/build.py, relative to the court's centre.</summary>
        [System.Serializable]
        sealed class CourtPlacement
        {
            public CourtPiece wheel;
            public CourtPiece[] trees;
        }

        [System.Serializable]
        sealed class CourtPiece
        {
            public float x;
            public float y;
            public float z;
            public float yaw;
            public float scale = 1f;

            public Vector3 At => new Vector3(x, y, z);
        }

        internal static GameObject Place(string module, Transform parent, Vector3 position, float yaw, string folder = MillFolder)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{module}.fbx");
            if (model == null)
            {
                Debug.LogWarning($"[Echo] {module} not found in {folder}; skipped.");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.name = module;
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            return instance;
        }

        /// <summary>A translucent copy of the wheel, knocked off its axle, until the shard is taken.</summary>
        static GameObject WheelGhost(GameObject wheel, Transform parent, Material memory)
        {
            GameObject ghost = Object.Instantiate(wheel, parent);
            ghost.name = "Mill Wheel Afterimage";
            ghost.transform.SetPositionAndRotation(wheel.transform.position + new Vector3(0.5f, 0.35f, 0.9f), wheel.transform.rotation * Quaternion.Euler(22f, 0f, 8f));
            foreach (Renderer renderer in ghost.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = memory;
                }

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return ghost;
        }

        // ---- Court ------------------------------------------------------------------------------------------------

        static void BuildCourtCollision(Transform collision)
        {
            Blockout.Floor(collision, Blockout.Area(CourtCentre.x - CourtRadius - 0.5f, CourtCentre.x + CourtRadius + 0.5f,
                CourtCentre.z - CourtRadius - 0.5f, CourtCentre.z + CourtRadius + 0.5f), "Court Floor");

            // Two arcs round the court, open where the corridor (X 11-15) meets it at both ends.
            float gap = Mathf.Asin(2f / CourtRadius) * Mathf.Rad2Deg;
            Arc(collision, -90f + gap, 90f - gap, "Court Rail East");
            Arc(collision, 90f + gap, 270f - gap, "Court Rail West");

            // PT-14: Solid terrain collision on the flanking mossy hills & rim just before Mill Hare (Z 182..201)
            // so players can never clip into the sculpted approach hill or rim slopes.
            Blockout.Solid(collision, "Mill Approach Hill West", Blockout.Area(4.5f, 10.95f, 182.2f, 199.0f), 3.6f);
            Blockout.Solid(collision, "Mill Approach Hill East", Blockout.Area(15.05f, 21.5f, 182.2f, 199.0f), 3.6f);
            Blockout.Solid(collision, "Mill Rim Hill SW", Blockout.Area(4.5f, 10.8f, 196.8f, 200.5f), 3.2f);
            Blockout.Solid(collision, "Mill Rim Hill SE", Blockout.Area(15.2f, 21.5f, 196.8f, 200.5f), 3.2f);
        }

        static void Arc(Transform parent, float fromDegrees, float toDegrees, string name)
        {
            const int segments = 14;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(fromDegrees, toDegrees, i / (float)segments) * Mathf.Deg2Rad;
                float b = Mathf.Lerp(fromDegrees, toDegrees, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                Vector3 from = CourtCentre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * CourtRadius;
                Vector3 to = CourtCentre + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * CourtRadius;
                Blockout.Rail(parent, from, to, CourtCentre, name);
            }
        }

        // ---- The Hare ---------------------------------------------------------------------------------------------

        static MillHare BuildHare(Transform root, PlayerJoinManager joinManager, GameObject hud)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<MillHareConfig>(HareConfigPath);
            var wrapper = new GameObject("Mill Hare");
            wrapper.transform.SetParent(root, false);
            wrapper.transform.SetPositionAndRotation(HareHome, Quaternion.LookRotation(Vector3.back));

            Animator animator = null;
            SkinnedMeshRenderer body = null;
            int core = -1;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HarePath);
            AnimationClip[] clips = TutorialStretchBuilder.LoadClips(HarePath);
            Transform ghost = null;
            Animator ghostAnimator = null;
            if (model != null)
            {
                // Modelled facing Blender -Y; the -Z-forward export already turns that to Unity +Z (checked by
                // MillRunTests: the head leads toward the target). The axis wrapper stays for any later correction.
                var axis = new GameObject("Mill Hare Axis").transform;
                axis.SetParent(wrapper.transform, false);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "Mill Hare Model";
                instance.transform.SetParent(axis, false);
                foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(collider);
                }

                foreach (Animator existing in instance.GetComponentsInChildren<Animator>(true))
                {
                    Object.DestroyImmediate(existing);
                }

                animator = instance.AddComponent<Animator>();
                body = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (body != null)
                {
                    body.updateWhenOffscreen = true;
                    for (int i = 0; i < body.sharedMaterials.Length; i++)
                    {
                        if (body.sharedMaterials[i] != null && body.sharedMaterials[i].name.ToLowerInvariant().Contains("core"))
                        {
                            core = i;
                        }
                    }
                }

                // The echo: the same body in violet, posed at touchdown, never solid.
                Material violet = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("HareEcho", new Color(0.72f, 0.45f, 1f, 0.45f));
                var ghostRoot = new GameObject("Mill Hare Echo").transform;
                ghostRoot.SetParent(root, false);
                var ghostAxis = new GameObject("Echo Axis").transform;
                ghostAxis.SetParent(ghostRoot, false);
                GameObject ghostModel = TutorialStretchBuilder.InstantiateVisual(model, ghostAxis, "Echo Model", violet);
                ghostAnimator = ghostModel.AddComponent<Animator>();
                ghostRoot.gameObject.SetActive(false);
                ghost = ghostRoot;
            }
            else
            {
                Debug.LogWarning("[Echo] MillHare.fbx missing: the Mill Hare is a stand-in block.");
                GameObject block = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Mill Hare Stand-in", wrapper.transform,
                    ArenaSceneBuilder.LoadOrCreateMaterial("HareStandIn", new Color(0.62f, 0.5f, 0.44f)));
                block.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                block.transform.localScale = new Vector3(1.2f, 1.4f, 2f);
            }

            // Swords find it. Players are kept out of the body and legs by MillHare itself (HareBody), not by this box: a
            // landing on a player must push them aside, never trap them.
            var hitBox = wrapper.AddComponent<BoxCollider>();
            hitBox.isTrigger = true;
            hitBox.center = new Vector3(0f, 1f, 0f);
            hitBox.size = new Vector3(2f, 2f, 3.4f);

            (RectTransform bar, RectTransform fill) = BossBar(hud.transform, "The Mill Hare");

            var hare = wrapper.AddComponent<MillHare>();
            var serialized = new SerializedObject(hare);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_arenaCentre").vector3Value = CourtCentre;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SerializedProperty clipList = serialized.FindProperty("_clips");
            clipList.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
            {
                clipList.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }

            serialized.FindProperty("_body").objectReferenceValue = body;
            serialized.FindProperty("_coreMaterialIndex").intValue = core;
            SetBones(serialized.FindProperty("_paws"), wrapper.transform, "ForePawL", "ForePawR", "HindPawL", "HindPawR");
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_echoGhost").objectReferenceValue = ghost;
            serialized.FindProperty("_echoGhostAnimator").objectReferenceValue = ghostAnimator;
            serialized.FindProperty("_bar").objectReferenceValue = bar;
            serialized.FindProperty("_barFill").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hare;
        }

        static void SetBones(SerializedProperty list, Transform root, params string[] names)
        {
            var found = new List<Transform>();
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                if (System.Array.IndexOf(names, bone.name) >= 0)
                {
                    found.Add(bone);
                }
            }

            list.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            }
        }

        /// <summary>A see-through material whose colour is (re)set on every build, so a palette change reaches the asset.</summary>
        internal static Material Tinted(string name, Color color)
        {
            Material material = ArenaSceneBuilder.LoadOrCreateTransparentMaterial(name, color);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A glowing line that lies flat on the ground; the caller sets its points.</summary>
        internal static LineRenderer Ring(string name, Transform parent, Material material)
        {
            var ring = new GameObject(name).AddComponent<LineRenderer>();
            ring.transform.SetParent(parent, false);
            ring.sharedMaterial = material;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = 0.1f;
            ring.alignment = LineAlignment.TransformZ;
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            return ring;
        }

        internal static (RectTransform, RectTransform) BossBar(Transform hud, string label)
        {
            var bar = new GameObject(label + " Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(hud, false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 60f);
            bar.sizeDelta = new Vector2(900f, 26f);
            Image back = new GameObject("Back", typeof(RectTransform)).AddComponent<Image>();
            back.rectTransform.SetParent(bar, false);
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.sizeDelta = Vector2.zero;
            back.color = new Color(0f, 0f, 0f, 0.6f);
            back.raycastTarget = false;
            Image fill = new GameObject("Health", typeof(RectTransform)).AddComponent<Image>();
            fill.rectTransform.SetParent(bar, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            fill.color = new Color(0.85f, 0.3f, 0.25f);
            fill.raycastTarget = false;
            Text name = new GameObject("Name", typeof(RectTransform)).AddComponent<Text>();
            name.rectTransform.SetParent(bar, false);
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0.5f, 0f);
            name.rectTransform.sizeDelta = new Vector2(0f, 34f);
            name.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            name.fontSize = 26;
            name.fontStyle = FontStyle.Bold;
            name.alignment = TextAnchor.LowerCenter;
            name.color = Color.white;
            name.raycastTarget = false;
            name.text = label;
            name.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            bar.gameObject.SetActive(false);
            return (bar, fill.rectTransform);
        }

        static MillHareArena BuildArena(Transform root, PlayerJoinManager joinManager, MillHare hare, Material memory, GameObject wheel, GameObject wheelGhost)
        {
            var arenaObject = new GameObject("Mill Court Fight");
            arenaObject.transform.SetParent(root, false);
            GameObject south = Gate("Mill Gate Behind", arenaObject.transform, CourtSouthZ - 0.1f, memory, faint: true);
            GameObject north = Gate("Mill Gate Ahead", arenaObject.transform, CourtNorthZ + 0.1f, memory, faint: false);
            north.SetActive(true);

            GameObject shard = Place("MH_Shard", arenaObject.transform, CourtCentre, 0f);
            if (shard == null)
            {
                shard = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "MH_Shard", arenaObject.transform,
                    ArenaSceneBuilder.LoadOrCreateMaterial("ShardStandIn", new Color(1f, 0.85f, 0.4f)));
                shard.transform.position = CourtCentre + Vector3.up * 0.5f;
                shard.transform.localScale = Vector3.one * 0.5f;
            }

            shard.name = "Crown Shard";
            shard.transform.localScale *= 1.8f;
            Material beamMaterial = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("ShardBeam", new Color(1f, 0.9f, 0.6f, 0.25f));
            GameObject beam = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Beam", shard.transform, beamMaterial);
            beam.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            beam.transform.localScale = new Vector3(0.35f, 1.2f, 0.35f);
            beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            shard.SetActive(false);

            var arena = arenaObject.AddComponent<MillHareArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_hare").objectReferenceValue = hare;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_centre").vector3Value = CourtCentre;
            serialized.FindProperty("_courtRadius").floatValue = CourtRadius;
            serialized.FindProperty("_southGate").objectReferenceValue = south;
            serialized.FindProperty("_northGate").objectReferenceValue = north;
            serialized.FindProperty("_shard").objectReferenceValue = shard;
            serialized.FindProperty("_wheelGhost").objectReferenceValue = wheelGhost != null ? wheelGhost.transform : null;
            serialized.FindProperty("_wheel").objectReferenceValue = wheel != null ? wheel.transform : null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arena;
        }

        /// <summary>
        /// A memory gate across the corridor: one solid box collider, two stone edge posts and a panel. The near gate
        /// (<paramref name="faint"/>) sits between the camera and the fight, so its panel is barely there: the posts
        /// show it is shut while both players and the warnings stay visible (review R04).
        /// </summary>
        static GameObject Gate(string name, Transform parent, float z, Material memory, bool faint)
        {
            var gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.position = new Vector3(13f, 1.5f, z);
            var solid = gate.AddComponent<BoxCollider>();
            solid.size = new Vector3(4.6f, 3f, 0.4f);

            Material panelMaterial = faint
                ? ArenaSceneBuilder.LoadOrCreateTransparentMaterial("GatePanelFaint", new Color(0.78f, 0.7f, 1f, 0.12f))
                : memory;
            if (!faint)
            {
                // Framed translucent violet-gold echo veil (replaces the flat pale-lavender cube while preserving exact collider).
                panelMaterial = ModelMaterial("MillExitVeil", "Echo/Memory", CourtFolder);
                AwakeningSceneBuilder.ConfigureMemoryMaterial(panelMaterial, new Color(0.28f, 0.14f, 0.58f), new Color(0.84f, 0.64f, 1f), 0.44f);
                panelMaterial.SetColor("_Rim", new Color(1f, 0.86f, 0.46f, 1f));
                panelMaterial.SetFloat("_RimStrength", 1.85f);
                EditorUtility.SetDirty(panelMaterial);

                Material frameStone = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_stone.mat")
                    ?? ModelMaterial("MillGateStone", "Echo/Toon", CourtFolder);
                Material frameGold = ModelMaterial("MillGateGold", "Echo/Toon", CourtFolder);
                frameGold.SetColor("_Albedo", new Color(0.92f, 0.72f, 0.30f));
                frameGold.SetFloat("_ShadowTint", 0.58f);
                frameGold.SetColor("_ShadowHue", new Color(0.85f, 0.68f, 0.48f));
                frameGold.SetFloat("_OutlineWidth", 0.004f);
                frameGold.SetColor("_OutlineColor", new Color(0.24f, 0.14f, 0.06f));
                frameGold.SetFloat("_RimStrength", 0.22f);
                frameGold.SetColor("_RimColor", new Color(1f, 0.90f, 0.58f));
                EditorUtility.SetDirty(frameGold);

                Material veilGoldRibbon = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("MillGateGoldVeil", new Color(1f, 0.84f, 0.38f, 0.42f));
                veilGoldRibbon.SetColor("_BaseColor", new Color(1f, 0.84f, 0.38f, 0.42f));
                EditorUtility.SetDirty(veilGoldRibbon);

                GameObject panel = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Panel", gate.transform, panelMaterial);
                panel.transform.localScale = new Vector3(3.84f, 2.74f, 0.14f);
                panel.transform.localPosition = Vector3.zero;
                panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                // Vertical translucent gold echo shimmer bands inside the veil.
                foreach (float rx in new[] { -1.35f, -0.45f, 0.45f, 1.35f })
                {
                    GameObject ribbon = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Veil Ribbon", gate.transform, veilGoldRibbon);
                    ribbon.transform.localPosition = new Vector3(rx, 0f, -0.02f);
                    ribbon.transform.localScale = new Vector3(0.09f, 2.66f, 0.18f);
                    ribbon.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                // Stone threshold sill + top cross-lintel bridging the existing MC_GatePost pillars.
                GameObject lintel = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Frame Lintel", gate.transform, frameStone);
                lintel.transform.localPosition = new Vector3(0f, 1.50f, 0f);
                lintel.transform.localScale = new Vector3(4.55f, 0.32f, 0.50f);
                GameObject sill = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Frame Sill", gate.transform, frameStone);
                sill.transform.localPosition = new Vector3(0f, -1.42f, 0f);
                sill.transform.localScale = new Vector3(4.30f, 0.18f, 0.46f);

                // Inner antique-gold frame bars + corner brackets + diamond keystone crest.
                foreach ((string part, Vector3 pos, Vector3 scale) in new[]
                {
                    ("Gold Bar Top", new Vector3(0f, 1.34f, 0f), new Vector3(4.06f, 0.10f, 0.28f)),
                    ("Gold Bar Bottom", new Vector3(0f, -1.32f, 0f), new Vector3(4.06f, 0.08f, 0.26f)),
                    ("Gold Bar Left", new Vector3(-1.98f, 0.01f, 0f), new Vector3(0.10f, 2.74f, 0.28f)),
                    ("Gold Bar Right", new Vector3(1.98f, 0.01f, 0f), new Vector3(0.10f, 2.74f, 0.28f)),
                    ("Corner TL", new Vector3(-1.86f, 1.22f, -0.04f), new Vector3(0.32f, 0.32f, 0.32f)),
                    ("Corner TR", new Vector3(1.86f, 1.22f, -0.04f), new Vector3(0.32f, 0.32f, 0.32f)),
                    ("Corner BL", new Vector3(-1.86f, -1.20f, -0.04f), new Vector3(0.28f, 0.28f, 0.30f)),
                    ("Corner BR", new Vector3(1.86f, -1.20f, -0.04f), new Vector3(0.28f, 0.28f, 0.30f)),
                })
                {
                    GameObject trim = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, part, gate.transform, frameGold);
                    trim.transform.localPosition = pos;
                    trim.transform.localScale = scale;
                    trim.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                GameObject keystone = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Keystone Crest", gate.transform, frameGold);
                keystone.transform.localPosition = new Vector3(0f, 1.48f, -0.18f);
                keystone.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                keystone.transform.localScale = new Vector3(0.42f, 0.42f, 0.22f);
                keystone.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                GameObject panel = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Panel", gate.transform, panelMaterial);
                panel.transform.localScale = new Vector3(4f, 0.25f, 0.1f);
                panel.transform.localPosition = new Vector3(0f, -1.3f, 0f);
                panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            foreach (float x in new[] { -2.3f, 2.3f })
            {
                GameObject post = Place("MC_GatePost", gate.transform, new Vector3(13f + x, 0f, z), 0f, CourtFolder);
                if (post != null)
                {
                    post.name = "Edge Post";
                }
            }

            gate.SetActive(false);
            return gate;
        }

        // ---- The way out ------------------------------------------------------------------------------------------

        /// <summary>
        /// A short safe landing past the court, in front of the war front's field, and the way on to its own scene. Players
        /// can turn back until everyone stands at the far end of it.
        /// </summary>
        static void BuildLanding(Transform root, Transform collision, PlayerJoinManager joinManager, GameObject hud, MillHareArena arena)
        {
            foreach (Rect floor in Landing)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, Landing, Blockout.Area(4f, 22f, 200f, CourtNorthZ), null);
            var approach = new GameObject("War Front Approach").transform;
            approach.SetParent(root, false);
            WarFrontSceneBuilder.PlaceApproach(approach);
            BuildExtendedPostHareHorizon(approach);
            WarFrontSceneBuilder.CreateExit(root, joinManager, hud, Blockout.Area(9f, 17f, 224.5f, 230f), Echo.Menus.SceneNames.WarFront, arena);
        }

        /// <summary>
        /// PT-14: Extends continuous sculpted meadow, road continuation, and distant lavender-mist ridges far north of
        /// Mill Hare (Z = 224..350, X = -85..115) so the camera NEVER sees the cut-off edge of the world after defeating
        /// the Mill Hare. Uses existing AW_ground / AW_stone materials with shadow casting off (0 budget cost).
        /// </summary>
        static void BuildExtendedPostHareHorizon(Transform parent)
        {
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>($"{SculptedEarlyLandBuilder.AwFolder}/AW_ground.mat")
                ?? AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_grass.mat");
            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_stone.mat");
            if (groundMat == null)
            {
                return;
            }

            const string meshPath = SculptedEarlyLandBuilder.AwFolder + "/AW_PostHareHorizon.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool created = mesh == null;
            if (created)
            {
                mesh = new Mesh { name = "AW_PostHareHorizon" };
            }

            const int cols = 44;
            const int rows = 36;
            const float xMin = -85f;
            const float xMax = 115f;
            const float zMin = 224f;
            const float zMax = 352f;

            var verts = new Vector3[(cols + 1) * (rows + 1)];
            var colors = new Color[verts.Length];
            var tris = new List<int>(cols * rows * 6);

            Color meadow = new Color(0.45f, 0.56f, 0.28f, 1f);
            Color warmRoad = new Color(0.72f, 0.62f, 0.48f, 1f);
            Color ridgeStone = new Color(0.54f, 0.48f, 0.66f, 1f);
            Color farMist = new Color(0.62f, 0.53f, 0.76f, 1f);

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float z = Mathf.Lerp(zMin, zMax, v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float x = Mathf.Lerp(xMin, xMax, u);
                    float dx = Mathf.Abs(x - 13f);

                    // Keep the War Front approach road corridor smoothly flush near Y = -0.15 so WF_Approach blends seamlessly.
                    float roadMask = 1f - Mathf.SmoothStep(4.5f, 14f, dx);
                    float farBlend = Mathf.SmoothStep(246f, 338f, z);
                    float sideRise = Mathf.SmoothStep(14f, 65f, dx) * 14f;
                    float rolling = Mathf.Sin(x * 0.065f + z * 0.045f) * 2.4f + Mathf.Cos(x * 0.11f - z * 0.08f) * 1.3f;
                    float farRidge = farBlend * (8.5f + Mathf.Abs(Mathf.Sin(x * 0.055f + 0.9f)) * 18f);

                    float y = -0.22f + (sideRise + rolling) * (1f - roadMask * 0.92f) + farRidge * (0.45f + 0.55f * (1f - roadMask));
                    // Tuck just below the walkable landing at Z = 224..232 so it never z-fights the landing paving.
                    float landingTuck = 1f - Mathf.SmoothStep(224f, 234f, z);
                    if (dx < 11f)
                    {
                        y = Mathf.Lerp(y, -0.32f, landingTuck);
                    }

                    int idx = r * (cols + 1) + c;
                    verts[idx] = new Vector3(x, y, z);

                    Color col = Color.Lerp(meadow, warmRoad, roadMask * (1f - farBlend * 0.75f));
                    col = Color.Lerp(col, ridgeStone, Mathf.Clamp01((y - 2.5f) / 14f));
                    col = Color.Lerp(col, farMist, farBlend * 0.65f);
                    colors[idx] = col;
                }
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * (cols + 1) + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + (cols + 1);
                    int i3 = i2 + 1;
                    tris.Add(i0);
                    tris.Add(i2);
                    tris.Add(i1);
                    tris.Add(i1);
                    tris.Add(i2);
                    tris.Add(i3);
                }
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(SculptedEarlyLandBuilder.AwFolder);
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            var horizonGo = new GameObject("AW_SculptedGround_PostHareHorizon", typeof(MeshFilter), typeof(MeshRenderer));
            horizonGo.transform.SetParent(parent, false);
            horizonGo.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = horizonGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = groundMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            horizonGo.isStatic = true;

            // Distant weathered stone ruins flanking the continuing road into the violet mist (road painted seamlessly in vertex colors).
            if (stoneMat != null)
            {
                (Vector3 pos, Vector3 scale, float yaw)[] landmarks =
                {
                    (new Vector3(6.6f, 1.0f, 250f), new Vector3(1.0f, 2.8f, 1.0f), 12f),
                    (new Vector3(19.8f, 1.2f, 254f), new Vector3(1.1f, 3.2f, 1.1f), -18f),
                    (new Vector3(4.2f, 1.5f, 276f), new Vector3(2.2f, 3.8f, 1.2f), 22f),
                    (new Vector3(22.4f, 1.6f, 280f), new Vector3(2.0f, 4.0f, 1.2f), -15f),
                };
                for (int i = 0; i < landmarks.Length; i++)
                {
                    GameObject pillar = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"PostHare Landmark {i + 1}", parent, stoneMat);
                    pillar.transform.SetPositionAndRotation(landmarks[i].pos, Quaternion.Euler(0f, landmarks[i].yaw, 0f));
                    pillar.transform.localScale = landmarks[i].scale;
                    pillar.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    pillar.isStatic = true;
                }
            }
        }
    }
}
