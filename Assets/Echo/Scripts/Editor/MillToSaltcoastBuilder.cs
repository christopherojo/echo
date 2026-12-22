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
    /// Stage 03 (docs/gameplay/opening/CLAUDE_NEXT.md): the mill court and the Mill Hare (Art/Blender/OrchardCrossing/MillRun),
    /// its crown shard, then a greybox of the First War Front, the Silent Road and Saltcoast Overlook from
    /// docs/gameplay/opening/mill-to-saltcoast.json. Floors and rails are invisible and simple; the court and race are
    /// the art; everything past the mill is a stand-in. Called by <see cref="VillageOrchardBuilder"/>.
    /// </summary>
    public static class MillToSaltcoastBuilder
    {
        public const string MillFolder = "Assets/Echo/Art/Environments/MillRun";
        public const string HareFolder = "Assets/Echo/Art/Characters/MillHare";
        public const string HarePath = HareFolder + "/MillHare.fbx";
        public const string HareConfigPath = "Assets/Echo/Config/MillHare.asset";
        public const string MillRootName = "Mill Court";
        public const string RouteRootName = "Mill to Saltcoast";

        const string MillSource = "Art/Blender/OrchardCrossing/MillRun";

        public static readonly Vector3 CourtCentre = new Vector3(13f, 0f, 208f);
        public const float CourtRadius = 9.1f;

        /// <summary>Where the arc of the court meets the corridor sides (X 11 and 15), south and north.</summary>
        public static readonly float CourtSouthZ = CourtCentre.z - Mathf.Sqrt(CourtRadius * CourtRadius - 4f);

        public static readonly float CourtNorthZ = CourtCentre.z + Mathf.Sqrt(CourtRadius * CourtRadius - 4f);

        public static readonly Vector3 HareHome = new Vector3(13f, 0f, 210f);
        public static readonly Vector3 WheelPosition = new Vector3(21.58f, 1.37f, 213f);

        /// <summary>From mill-to-saltcoast.json: the mill exit, First War Front, Silent Road, its bend and Saltcoast Overlook.</summary>
        public static readonly Rect[] Route =
        {
            Blockout.Area(11f, 15f, CourtNorthZ, 228f),
            Blockout.Area(5f, 21f, 228f, 260f),
            Blockout.Area(9f, 17f, 260f, 274f),
            Blockout.Area(6f, 14f, 274f, 290f),
            Blockout.Area(2f, 18f, 290f, 308f),
        };

        public const float StopZ = 308f;
        public static readonly Vector3 SentryPosition = new Vector3(10f, 0f, 303f);
        public static readonly Vector3 LighthousePosition = new Vector3(-10f, 0f, 316f);

        public static void ImportAssets()
        {
            foreach (string module in new[] { "MH_Court", "MH_Race", "MH_Shard" })
            {
                AwakeningSceneBuilder.ImportLayout($"{MillSource}/FBX/{module}.fbx", $"{MillFolder}/{module}.fbx");
            }

            string hare = $"{MillSource}/Actors/MillHare.fbx";
            if (File.Exists(hare))
            {
                AwakeningSceneBuilder.ImportLayout(hare, HarePath);
                TutorialStretchBuilder.ImportClips(HarePath, loop: false, keepMaterials: true);
            }
        }

        /// <summary>Builds the court, the Hare and the route; returns the scenery roots (for occlusion fading and collision).</summary>
        internal static GameObject[] Build(SharedAssets assets, PlayerJoinManager joinManager, GameObject hud, Transform root)
        {
            Material memory = AwakeningSceneBuilder.MemoryMaterial();
            var mill = new GameObject(MillRootName);
            foreach (string module in new[] { "MH_Court", "MH_Race" })
            {
                Place(module, mill.transform, CourtCentre, 0f);
            }

            GameObject wheel = Place("OC_MillWheel", mill.transform, WheelPosition, 0f, VillageOrchardBuilder.OrchardFolder);
            // The afterimage sits outside the scenery root: never solid, never faded.
            GameObject wheelGhost = wheel != null ? WheelGhost(wheel, root, memory) : null;

            Transform collision = new GameObject("Mill and Route Collision").transform;
            collision.SetParent(root, false);
            BuildCourtCollision(collision);

            MillHare hare = BuildHare(root, joinManager, hud);
            BuildArena(root, joinManager, hare, memory, wheel, wheelGhost);

            var route = new GameObject(RouteRootName);
            BuildRoute(route.transform, collision, joinManager, hud, memory);
            return new[] { mill, route };
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw, string folder = MillFolder)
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

            // Swords find it; it never blocks movement (a landing on a player mustn't trap them).
            var hitBox = wrapper.AddComponent<BoxCollider>();
            hitBox.isTrigger = true;
            hitBox.center = new Vector3(0f, 0.8f, 0f);
            hitBox.size = new Vector3(1.4f, 1.6f, 2.2f);

            Material warning = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("HareLanding", new Color(1f, 0.42f, 0.3f, 0.3f));
            Material line = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("HareLine", new Color(1f, 0.93f, 0.85f, 0.9f));
            Material echoLine = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("HareEchoLine", new Color(0.85f, 0.65f, 1f, 0.95f));
            // Red for the kick, with its own outline (pink is kept for the tutorial's lesson dots).
            Material wedge = Tinted("HareKick", new Color(0.9f, 0.22f, 0.18f, 0.32f));
            Material wedgeLine = Tinted("HareKickLine", new Color(1f, 0.42f, 0.36f, 0.95f));

            Transform warnings = new GameObject("Mill Hare Warnings").transform;
            warnings.SetParent(root, false);
            GameObject disc = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Landing Circle", warnings, warning);
            disc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            LineRenderer ring = Ring("Landing Ring", warnings, line);
            LineRenderer echoRing = Ring("Echo Ring", warnings, echoLine);
            LineRenderer echoBoundary = Ring("Echo Boundary", warnings, echoLine);
            echoBoundary.widthMultiplier = 0.06f;
            var wedgeObject = new GameObject("Kick Wedge", typeof(MeshFilter), typeof(MeshRenderer));
            wedgeObject.transform.SetParent(warnings, false);
            var wedgeRenderer = wedgeObject.GetComponent<MeshRenderer>();
            wedgeRenderer.sharedMaterial = wedge;
            wedgeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            LineRenderer wedgeOutline = Ring("Kick Outline", wedgeObject.transform, wedgeLine);
            wedgeOutline.transform.localPosition = Vector3.up * 0.01f;
            wedgeOutline.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wedgeOutline.widthMultiplier = 0.08f;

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
            serialized.FindProperty("_landingDisc").objectReferenceValue = disc.transform;
            serialized.FindProperty("_landingRing").objectReferenceValue = ring;
            serialized.FindProperty("_kickWedge").objectReferenceValue = wedgeObject.GetComponent<MeshFilter>();
            serialized.FindProperty("_echoRing").objectReferenceValue = echoRing;
            serialized.FindProperty("_echoBoundary").objectReferenceValue = echoBoundary;
            serialized.FindProperty("_kickOutline").objectReferenceValue = wedgeOutline;
            serialized.FindProperty("_echoGhost").objectReferenceValue = ghost;
            serialized.FindProperty("_echoGhostAnimator").objectReferenceValue = ghostAnimator;
            serialized.FindProperty("_bar").objectReferenceValue = bar;
            serialized.FindProperty("_barFill").objectReferenceValue = fill;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hare;
        }

        /// <summary>A see-through material whose colour is (re)set on every build, so a palette change reaches the asset.</summary>
        static Material Tinted(string name, Color color)
        {
            Material material = ArenaSceneBuilder.LoadOrCreateTransparentMaterial(name, color);
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static LineRenderer Ring(string name, Transform parent, Material material)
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

        static (RectTransform, RectTransform) BossBar(Transform hud, string label)
        {
            var bar = new GameObject("Mill Hare Bar", typeof(RectTransform)).GetComponent<RectTransform>();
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

        static void BuildArena(Transform root, PlayerJoinManager joinManager, MillHare hare, Material memory, GameObject wheel, GameObject wheelGhost)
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

            Material panelMaterial = faint ? ArenaSceneBuilder.LoadOrCreateTransparentMaterial("GatePanelFaint", new Color(0.78f, 0.7f, 1f, 0.12f)) : memory;
            GameObject panel = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Panel", gate.transform, panelMaterial);
            panel.transform.localScale = faint ? new Vector3(4f, 0.25f, 0.1f) : new Vector3(4f, 3f, 0.3f);
            panel.transform.localPosition = faint ? new Vector3(0f, -1.3f, 0f) : Vector3.zero;
            panel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Material stone = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_stone.mat") ?? memory;
            foreach (float x in new[] { -2.15f, 2.15f })
            {
                GameObject post = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Edge Post", gate.transform, stone);
                post.transform.localPosition = new Vector3(x, 0f, 0f);
                post.transform.localScale = new Vector3(0.3f, 3f, 0.5f);
            }

            gate.SetActive(false);
            return gate;
        }

        // ---- Mill exit to Saltcoast (greybox) -----------------------------------------------------------------------

        static void BuildRoute(Transform route, Transform collision, PlayerJoinManager joinManager, GameObject hud, Material memory)
        {
            Material ground = ArenaSceneBuilder.LoadOrCreateMaterial("RouteGround", new Color(0.62f, 0.56f, 0.6f));
            Material cliff = ArenaSceneBuilder.LoadOrCreateMaterial("RouteCliff", new Color(0.38f, 0.34f, 0.44f));
            foreach (Rect floor in Route)
            {
                Blockout.Floor(collision, floor);
                // A visible slab (the floors are invisible), sunk a hair so it never trips anyone.
                GameObject slab = ArenaSceneBuilder.CreateBlock("Road", route, new Vector3(floor.center.x, -0.26f, floor.center.y),
                    new Vector3(floor.width, 0.5f, floor.height), ground);
                Object.DestroyImmediate(slab.GetComponent<Collider>());
                GameObject under = ArenaSceneBuilder.CreateBlock("Cliff", route, new Vector3(floor.center.x, -3.5f, floor.center.y),
                    new Vector3(floor.width - 0.4f, 6f, floor.height), cliff);
                Object.DestroyImmediate(under.GetComponent<Collider>());
            }

            Blockout.Outline(collision, Route, Blockout.Area(4f, 22f, 200f, CourtNorthZ), null);
            Material plaster = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_plaster.mat") ?? ground;
            Rect last = Route[Route.Length - 1];
            ArenaSceneBuilder.CreateBlock("Saltcoast (end of build)", route, new Vector3(last.center.x, 1.2f, StopZ + 0.3f),
                new Vector3(last.width + 1f, 2.4f, 0.6f), plaster);

            // Low parapets so the edges read (the rails are invisible).
            Material wall = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_stone.mat") ?? ground;
            foreach (Rect floor in Route)
            {
                foreach (float x in new[] { floor.xMin + 0.15f, floor.xMax - 0.15f })
                {
                    GameObject lip = ArenaSceneBuilder.CreateBlock("Edge", route, new Vector3(x, 0.2f, floor.center.y), new Vector3(0.3f, 0.4f, floor.height), wall);
                    Object.DestroyImmediate(lip.GetComponent<Collider>());
                }
            }

            BuildWarFront(route, joinManager, memory);
            BuildCoast(route);
            BuildSentry(route, joinManager, hud);
        }

        static void BuildWarFront(Transform route, PlayerJoinManager joinManager, Material memory)
        {
            Material strip = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("ChargeStrip", new Color(1f, 0.5f, 0.45f, 0.22f));
            Material spearMaterial = ArenaSceneBuilder.LoadOrCreateMaterial("SpearShaft", new Color(0.86f, 0.8f, 0.7f));
            (float z, float from, float to, float delay)[] bands = { (238f, 5f, 21f, 0f), (250f, 21f, 5f, 2.4f) };
            var front = new GameObject("First War Front");
            front.transform.SetParent(route, false);
            var strips = new List<WarFront.Strip>();
            foreach ((float z, float from, float to, float delay) in bands)
            {
                GameObject lane = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Charge Strip {z}", front.transform, strip);
                lane.transform.position = new Vector3(13f, 0.02f, z);
                lane.transform.localScale = new Vector3(16f, 0.02f, 3f);
                lane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                var formation = new GameObject($"Formation {z}").transform;
                formation.SetParent(front.transform, false);
                formation.SetPositionAndRotation(new Vector3(from, 0f, z), Quaternion.LookRotation(new Vector3(Mathf.Sign(to - from), 0f, 0f)));
                var spears = new List<Transform>();
                for (int i = -1; i <= 1; i++)
                {
                    GameObject soldier = ArenaSceneBuilder.CreateVisual(PrimitiveType.Capsule, "Remembered Soldier", formation, memory);
                    soldier.transform.localPosition = new Vector3(i * 1f, 0.95f, 0f);
                    soldier.transform.localScale = new Vector3(0.7f, 0.95f, 0.7f);
                    soldier.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var pivot = new GameObject("Spear").transform;
                    pivot.SetParent(formation, false);
                    pivot.localPosition = new Vector3(i * 1f + 0.35f, 1.25f, 0.1f);
                    GameObject shaft = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Shaft", pivot, spearMaterial);
                    shaft.transform.localPosition = new Vector3(0f, 0f, 1.1f);
                    shaft.transform.localScale = new Vector3(0.06f, 0.06f, 2.4f);
                    spears.Add(pivot);
                }

                formation.gameObject.SetActive(false);
                strips.Add(new WarFront.Strip { Z = z, Depth = 3f, FromX = from, ToX = to, Delay = delay, Formation = formation, Spears = spears.ToArray() });
            }

            // The arch onto the Silent Road, its opening clear of the road.
            Material stone = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_stone.mat") ?? memory;
            foreach (float x in new[] { 8.2f, 17.8f })
            {
                ArenaSceneBuilder.CreateBlock("War Arch Pillar", front.transform, new Vector3(x, 1.8f, 258f), new Vector3(1f, 3.6f, 1f), stone);
            }

            GameObject lintel = ArenaSceneBuilder.CreateBlock("War Arch", front.transform, new Vector3(13f, 3.9f, 258f), new Vector3(10.6f, 0.6f, 1f), stone);
            Object.DestroyImmediate(lintel.GetComponent<Collider>());

            var warFront = front.AddComponent<WarFront>();
            var serialized = new SerializedObject(warFront);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            SerializedProperty list = serialized.FindProperty("_strips");
            list.arraySize = strips.Count;
            for (int i = 0; i < strips.Count; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Z").floatValue = strips[i].Z;
                element.FindPropertyRelative("Depth").floatValue = strips[i].Depth;
                element.FindPropertyRelative("FromX").floatValue = strips[i].FromX;
                element.FindPropertyRelative("ToX").floatValue = strips[i].ToX;
                element.FindPropertyRelative("Delay").floatValue = strips[i].Delay;
                element.FindPropertyRelative("Formation").objectReferenceValue = strips[i].Formation;
                SerializedProperty spears = element.FindPropertyRelative("Spears");
                spears.arraySize = strips[i].Spears.Length;
                for (int s = 0; s < strips[i].Spears.Length; s++)
                {
                    spears.GetArrayElementAtIndex(s).objectReferenceValue = strips[i].Spears[s];
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildCoast(Transform route)
        {
            Material sea = ArenaSceneBuilder.LoadOrCreateMaterial("Sea", new Color(0.32f, 0.55f, 0.68f));
            GameObject water = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Sea (west)", route, sea);
            water.transform.position = new Vector3(-40f, -6f, 290f);
            water.transform.localScale = new Vector3(90f, 0.2f, 90f);

            Material white = ArenaSceneBuilder.LoadOrCreateMaterial("Lighthouse", new Color(0.95f, 0.94f, 0.9f));
            Material rock = ArenaSceneBuilder.LoadOrCreateMaterial("RouteCliff", new Color(0.38f, 0.34f, 0.44f));
            var lighthouse = new GameObject("White Lighthouse (stand-in)").transform;
            lighthouse.SetParent(route, false);
            lighthouse.position = LighthousePosition;
            GameObject headland = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Headland", lighthouse, rock);
            headland.transform.localPosition = new Vector3(0f, -3f, 0f);
            headland.transform.localScale = new Vector3(9f, 3f, 9f);
            GameObject tower = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, "Tower", lighthouse, white);
            tower.transform.localPosition = new Vector3(0f, 6f, 0f);
            tower.transform.localScale = new Vector3(2.6f, 6f, 2.6f);
            GameObject lamp = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Lamp", lighthouse,
                ArenaSceneBuilder.LoadOrCreateMaterial("LighthouseLamp", new Color(1f, 0.92f, 0.65f)));
            lamp.transform.localPosition = new Vector3(0f, 12.8f, 0f);
            lamp.transform.localScale = Vector3.one * 2f;
        }

        static void BuildSentry(Transform route, PlayerJoinManager joinManager, GameObject hud)
        {
            Material armour = ArenaSceneBuilder.LoadOrCreateMaterial("SentryArmour", new Color(0.36f, 0.44f, 0.56f));
            Material skin = ArenaSceneBuilder.LoadOrCreateMaterial("SentrySkin", new Color(0.86f, 0.7f, 0.58f));
            var sentry = new GameObject("Saltcoast Sentry (stand-in)").transform;
            sentry.SetParent(route, false);
            // Looking out to sea until the party arrives.
            sentry.SetPositionAndRotation(SentryPosition, Quaternion.LookRotation(Vector3.left));
            GameObject bodyPart = ArenaSceneBuilder.CreateVisual(PrimitiveType.Capsule, "Body", sentry, armour);
            bodyPart.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            bodyPart.transform.localScale = new Vector3(0.75f, 0.95f, 0.6f);
            GameObject head = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Head", sentry, skin);
            head.transform.localPosition = new Vector3(0f, 2.05f, 0.05f);
            head.transform.localScale = Vector3.one * 0.42f;
            GameObject spear = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Spear", sentry, armour);
            spear.transform.localPosition = new Vector3(0.45f, 1.3f, 0.1f);
            spear.transform.localScale = new Vector3(0.06f, 2.6f, 0.06f);
            var solid = sentry.gameObject.AddComponent<CapsuleCollider>();
            solid.center = new Vector3(0f, 1f, 0f);
            solid.radius = 0.4f;
            solid.height = 2f;

            Text subtitle = new GameObject("Subtitle", typeof(RectTransform)).AddComponent<Text>();
            subtitle.transform.SetParent(hud.transform, false);
            subtitle.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subtitle.fontSize = 34;
            subtitle.alignment = TextAnchor.LowerCenter;
            subtitle.color = new Color(1f, 0.96f, 0.88f);
            subtitle.raycastTarget = false;
            subtitle.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            var rect = subtitle.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 210f);
            rect.sizeDelta = new Vector2(1400f, 80f);
            subtitle.gameObject.SetActive(false);

            var cue = sentry.gameObject.AddComponent<SentryCue>();
            var serialized = new SerializedObject(cue);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_sentry").objectReferenceValue = sentry;
            serialized.FindProperty("_subtitle").objectReferenceValue = subtitle;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
