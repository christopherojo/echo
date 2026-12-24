using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.CameraRig;
using Echo.Echoes;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Generates the twin-bell test stage (docs/production/tasks/005-lock.md): a bridge, a flat court with two bells and a
    /// spring, and a gate that both bells open. Uses the kit in Art/Blender/Saltcoast/TideLock at the kit's own X and Z. This
    /// scene has its floor at Y 0; the same lock stands behind the market's salt gate (<see cref="SaltcoastUpperBuilder"/>).
    /// Run with -executeMethod Echo.Editor.TideLockSceneBuilder.Build.
    /// </summary>
    public static class TideLockSceneBuilder
    {
        public const string ScenePath = "Assets/Echo/Scenes/TideLock.unity";
        const string ConfigPath = "Assets/Echo/Config/TideLock.asset";
        const string Source = "Art/Blender/Saltcoast/TideLock/FBX";
        internal const string Folder = "Assets/Echo/Art/Environments/TideLock";
        const string SpringSource = "Art/Blender/Claude/Spring/FBX";
        const string CoveSource = "Art/Blender/Antigravity/TideLockLand/FBX";
        public const string CoveFolder = "Assets/Echo/Art/Environments/TideLockLand";
        public const string CoveRootName = "TideLock Sculpted Cove";
        static readonly string[] CoveModules = { "TL_SculptedLand", "TL_SculptedPlants", "TL_SculptedWater" };
        static readonly string[] BackdropShadowExclusions =
        {
            "TL_Terrain", "TL_SculptedPlants", "TL_SculptedWater", "TL_SeaSurface", "TL_SeaFoam", "SP_Water",
        };
        static readonly string[] InstancedFolders =
        {
            "Assets/Echo/Art/Environments/TideLock/",
            "Assets/Echo/Art/Environments/TideLockLand/",
        };

        public static readonly Vector3 SpawnPosition = new Vector3(12f, 0.05f, 341.5f);
        public static readonly Vector3 SpringPosition = new Vector3(12f, 0f, 346.2f);

        /// <summary>
        /// The bells stand 9 m apart. The kit has them 5 m apart, where one player between them can strike both without an
        /// echo: a cut to each side is 0.4 s apart.
        /// </summary>
        public static readonly Vector3[] Bells = { new Vector3(7.5f, 0f, 350f), new Vector3(16.5f, 0f, 350f) };

        static readonly Vector3 Gate = new Vector3(12f, 0f, 356f);
        const float AxleHeight = 1.7f;

        /// <summary>The bell hangs this far below its axle; a sword reaches it here.</summary>
        const float BellDrop = 0.59f;
        const float BellRadius = 0.44f;

        internal static readonly Rect Bridge = Blockout.Area(10f, 14f, 339.5f, 343.2f);
        /// <summary>Expanded Twin Bells court (16 m wide x 12.3 m deep) for generous camera & movement breathing room (PT-26).</summary>
        internal static readonly Rect Court = Blockout.Area(4.0f, 20.0f, 343.2f, 355.5f);
        internal static readonly Rect Passage = Blockout.Area(10f, 14f, 355.5f, 359.4f);

        static readonly string[] Modules =
        {
            "TL_Bridge", "TL_Court", "TL_Exit", "TL_Portal", "TL_LiftGate", "TL_Stand", "TL_Bell", "TL_Receiver", "TL_Conduit", "TL_Curb",
        };

        /// <summary>The kit's colour names in the market's colours: limewash, warm paving, blue cloth and slate.</summary>
        internal static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["plaster"] = "f0e4d2", ["sand"] = "d8c3a4", ["chalk"] = "bfb3ad", ["lime"] = "f6ecdc", ["pearl"] = "efe2cd", ["turquoise"] = "4f6fb0",
            ["navy"] = "2f4f9c", ["wood"] = "744636", ["oak"] = "935e40", ["bronze"] = "9a6134", ["brass"] = "dca956", ["bright"] = "ffe097",
        };

        [MenuItem("Echo/Build Twin Bells Test")]
        public static void Build()
        {
            Import();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SharedAssets assets = ArenaSceneBuilder.LoadSharedAssets(rebuildPrefabs: false);
            (PlayerJoinManager joinManager, GameObject hud) = ArenaSceneBuilder.CreatePartyCameraAndHud(assets, SpawnPosition);
            AwakeningSceneBuilder.AimCampaignCamera(Object.FindAnyObjectByType<SharedCameraRig>(),
                ArenaSceneBuilder.LoadOrCreateAsset<AwakeningConfig>(AwakeningSceneBuilder.ConfigPath), SpawnPosition);

            List<Object> scenery = BuildLock(0f, new[] { Bridge, Court, Passage }, null, null, joinManager, hud);
            BuildCove();
            TutorialStretchBuilder.FadeOccluders(joinManager, scenery);

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(Passage.xMin, 357f, Passage.xMax, Passage.yMax + 0.5f), "", null,
                "The lock is open. This is the end of the test.");
            hud.AddComponent<SceneFadeIn>();
            AtmosphereBuilder.ApplyCoast();
            SceneCollisionSanitizer.Sanitize(scene);
            OptimizeScene(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ArenaSceneBuilder.RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Twin-bell test stage written to {ScenePath}");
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

            Debug.Log($"[EchoPerf] TideLock optimized: shadowsOff={shadowsOff}, instancedMats={instanced}, dedupedMatSlots={deduped}, staticCleared={cleared}, staticBatchedAdded={batched}");
            Debug.Log(ScenePerfOptimizer.FormatStats(ScenePerfOptimizer.MeasureScene(scene)));
        }

        internal static TideLockConfig Config() => ArenaSceneBuilder.LoadOrCreateAsset<TideLockConfig>(ConfigPath);

        /// <summary>
        /// The whole lock with its floor at this height: court, bells, gate and spring. Call it after opening a new scene, which
        /// unloads fresh assets. Returns the scenery that may hide a player.
        /// </summary>
        /// <param name="before">The floor it joins in the south, if any.</param>
        /// <param name="after">The floor it joins in the north, if any.</param>
        internal static List<Object> BuildLock(float height, Rect[] floors, Rect? before, Rect? after, PlayerJoinManager joinManager, GameObject hud)
        {
            TideLockConfig config = Config();
            Transform court = new GameObject("Tide Lock").transform;
            BuildCourt(court);
            Transform collision = new GameObject("Tide Lock Collision").transform;
            BuildCollision(collision, floors, before, after);
            Transform pieces = new GameObject("Tide Lock Pieces").transform;
            BuildBells(pieces, config, joinManager, hud);
            Transform spring = BuildSpring(SpringPosition, config, joinManager);
            foreach (Transform root in new[] { court, collision, pieces, spring })
            {
                root.position += Vector3.up * height;
            }

            // Gentle camera pull-back inside the expanded Twin Bells court so both bells & Echo Essence orb breathe (PT-26).
            SharedCameraRig rig = Object.FindAnyObjectByType<SharedCameraRig>();
            if (rig != null)
            {
                var viewCfg = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>("Assets/Echo/Config/TideLockCourtView.asset", created =>
                {
                    created.Inner = 5.5f;
                    created.Outer = 9.0f;
                    created.Pitch = 31f;
                    created.Distance = 24.0f;
                    created.Below = 0.08f;
                    created.ClearAir = 35f;
                    created.Smoothing = 0.55f;
                });
                var viewGo = new GameObject("Twin Bells Camera View");
                viewGo.transform.position = new Vector3(12f, height, 349.5f);
                var overlook = viewGo.AddComponent<CameraOverlook>();
                var overSo = new SerializedObject(overlook);
                overSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
                overSo.FindProperty("_rig").objectReferenceValue = rig;
                overSo.FindProperty("_config").objectReferenceValue = viewCfg;
                overSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return new List<Object> { court, pieces };
        }

        internal static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            var materials = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, string> pair in Colors)
            {
                Material material = MillToSaltcoastBuilder.PaintedMaterial($"TL_{pair.Key}", outlined: true, Folder);
                material.SetFloat("_UseShade", 0f);
                ColorUtility.TryParseHtmlString("#" + pair.Value, out Color color);
                material.SetColor("_Albedo", color);
                materials[material.name] = material;
            }

            foreach (string module in Modules)
            {
                string src = $"{Source}/{module}.fbx";
                if (File.Exists(src))
                {
                    MillToSaltcoastBuilder.ImportModel(src, $"{Folder}/{module}.fbx", materials);
                }
            }

            ImportSpring();
        }

        internal static void ImportSpring()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            Material water = MillToSaltcoastBuilder.ModelMaterial("SP_water", "Echo/Water", Folder);
            water.SetColor("_Deep", new Color(0.12f, 0.55f, 0.66f));
            water.SetColor("_Bright", new Color(0.62f, 0.95f, 1f));
            var spring = new Dictionary<string, Material>
            {
                ["SP_painted"] = MillToSaltcoastBuilder.PaintedMaterial("SP_painted", outlined: true, Folder),
                ["SP_water"] = water,
            };
            foreach (string module in new[] { "SP_Basin", "SP_Water" })
            {
                string src = $"{SpringSource}/{module}.fbx";
                if (File.Exists(src))
                {
                    MillToSaltcoastBuilder.ImportModel(src, $"{Folder}/{module}.fbx", spring);
                }
            }
        }

        static GameObject Place(string module, Transform parent, Vector3 position, float yaw = 0f) =>
            MillToSaltcoastBuilder.Place(module, parent, position, yaw, Folder);

        static void BuildCourt(Transform court)
        {
            Place("TL_Bridge", court, new Vector3(12f, 0f, 341.5f));
            // Stretch court slab cleanly to fill the expanded 16 m x 12.3 m Twin Bells room (PT-26).
            Transform floorWrap = new GameObject("Expanded Court Floor").transform;
            floorWrap.SetParent(court, false);
            floorWrap.position = new Vector3(12f, 0f, 349.35f);
            GameObject slab = Place("TL_Court", floorWrap, new Vector3(12f, 0f, 349.35f));
            floorWrap.localScale = new Vector3(16.0f / 11.08f, 1f, 12.3f / 11.7f);

            Place("TL_Exit", court, new Vector3(12f, 0f, 357.5f));
            Place("TL_Portal", court, Gate);
            foreach (float side in new[] { -1f, 1f })
            {
                Place("TL_Curb", court, new Vector3(12f + 2.23f * side, 0f, 341.5f));
                Place("TL_Curb", court, new Vector3(12f + 2.23f * side, 0f, 357.5f));
                foreach (float z in new[] { 345.3f, 349.35f, 353.4f })
                {
                    Place("TL_Curb", court, new Vector3(12f + 8.18f * side, 0f, z));
                }

                Place("TL_Curb", court, new Vector3(12f + 4.0f * side, 0f, 343.35f), -90f);
                Place("TL_Curb", court, new Vector3(12f + 6.6f * side, 0f, 343.35f), -90f).GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Place("TL_Curb", court, new Vector3(12f + 4.0f * side, 0f, 355.40f), -90f);
                Place("TL_Curb", court, new Vector3(12f + 6.6f * side, 0f, 355.40f), -90f).GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            foreach (Renderer renderer in court.GetComponentsInChildren<Renderer>())
            {
                renderer.gameObject.isStatic = true;
            }
        }

        static void BuildCollision(Transform collision, Rect[] floors, Rect? before, Rect? after)
        {
            foreach (Rect floor in floors)
            {
                Blockout.Floor(collision, floor);
            }

            Blockout.Outline(collision, floors, before, after);
            foreach (Vector3 bell in Bells)
            {
                StandBlock(collision, bell);
            }
        }

        internal static void StandBlock(Transform collision, Vector3 bell) =>
            Blockout.Solid(collision, "Bell Stand", Blockout.Area(bell.x - 0.92f, bell.x + 0.92f, bell.z - 0.32f, bell.z + 0.32f));

        static void BuildBells(Transform pieces, TideLockConfig config, PlayerJoinManager joinManager, GameObject hud)
        {
            GameObject gate = Place("TL_LiftGate", pieces, Gate);
            var block = Blockout.Solid(pieces, "Lift Gate Block", Blockout.Area(Bridge.xMin, Bridge.xMax, Gate.z - 0.4f, Gate.z + 0.3f));
            Blockout.ClearStatic(block);

            Material glow = Glow();
            var bells = new Object[PairedBells.Count];
            var dials = new Object[PairedBells.Count];
            var lines = new Object[PairedBells.Count];
            for (int i = 0; i < PairedBells.Count; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Place("TL_Stand", pieces, Bells[i]);
                bells[i] = Bell(pieces, Bells[i], i == 0 ? "Bell West" : "Bell East");
                GameObject dial = Place("TL_Receiver", pieces, new Vector3(Gate.x + 2.72f * side, 2.75f, 355.07f));
                dials[i] = dial.GetComponentInChildren<Renderer>();

                // The line runs from the bell to the foot of its dial. A lit copy lies on it and draws in toward the dial.
                Vector3 from = Bells[i] + Vector3.forward * 0.45f;
                var to = new Vector3(Gate.x + 2.9f * side, 0f, 354.9f);
                Vector3 along = to - from;
                float yaw = Quaternion.LookRotation(along).eulerAngles.y;
                GameObject line = Place("TL_Conduit", pieces, (from + to) * 0.5f, yaw);
                line.transform.localScale = Vector3.Scale(line.transform.localScale, new Vector3(1f, 1f, along.magnitude / 4.69f));
                lines[i] = LitLine(pieces, from, to, glow);
            }

            var tideLock = new GameObject("Twin Bells").AddComponent<TideLock>();
            var serialized = new SerializedObject(tideLock);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_bells"), bells);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_dials"), dials);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_lines"), lines);
            serialized.FindProperty("_gate").objectReferenceValue = gate.transform;
            serialized.FindProperty("_gateBlock").objectReferenceValue = block.GetComponent<Collider>();
            serialized.FindProperty("_message").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Bell Message", 0f, 110f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Material Glow()
        {
            Material glow = MillToSaltcoastBuilder.ModelMaterial("TL_glow", "Echo/Glow", Folder);
            glow.SetColor("_BaseColor", new Color(1f, 0.72f, 0.24f));
            glow.SetFloat("_Strength", 1.8f);
            return glow;
        }

        /// <summary>A lit strip on the floor with its pivot at <paramref name="to"/>, so that it draws in toward it as its Z scale shrinks.</summary>
        internal static Transform LitLine(Transform parent, Vector3 from, Vector3 to, Material glow)
        {
            float length = (to - from).magnitude;
            var lit = new GameObject("Lit Line").transform;
            lit.SetParent(parent, false);
            lit.SetPositionAndRotation(to + Vector3.up * 0.04f, Quaternion.LookRotation(to - from));
            GameObject strip = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Strip", lit, glow);
            strip.transform.localPosition = Vector3.back * length * 0.5f;
            strip.transform.localScale = new Vector3(0.2f, 0.03f, length);
            strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return lit;
        }

        internal static StrikeBell Bell(Transform pieces, Vector3 stand, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(pieces, false);
            root.transform.position = stand + Vector3.up * AxleHeight;
            GameObject model = Place("TL_Bell", root.transform, root.transform.position);
            foreach (Transform part in root.GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }

            var reach = root.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.down * BellDrop;
            reach.radius = BellRadius;
            var bell = root.AddComponent<StrikeBell>();
            var serialized = new SerializedObject(bell);
            serialized.FindProperty("_bell").objectReferenceValue = model.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return bell;
        }

        /// <summary>A solid basin that gives a charge to whoever has none, crowned with a vivid floating glowing purple Echo Essence orb (PT-26).</summary>
        internal static Transform BuildSpring(Vector3 place, TideLockConfig config, PlayerJoinManager joinManager)
        {
            var spring = new GameObject("Echo Spring");
            spring.transform.position = place;
            Place("SP_Basin", spring.transform, place);
            Place("SP_Water", spring.transform, place).GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Round enough: eight sides.
            foreach (float turn in new[] { 0f, 45f })
            {
                Blockout.Box(spring.transform, "Spring", place + Vector3.up * 0.3f, new Vector3(1.95f, 0.6f, 0.8f), Quaternion.Euler(0f, turn, 0f));
                Blockout.Box(spring.transform, "Spring", place + Vector3.up * 0.3f, new Vector3(0.8f, 0.6f, 1.95f), Quaternion.Euler(0f, turn, 0f));
            }

            // Floating glowing purple Echo Essence orb hovering above the center of the spring (PT-26).
            // Reuses TL_glow with per-renderer purple MaterialPropertyBlock tint in EchoSpring so zero extra unique material is created.
            Material glowMat = Glow();
            Transform orbRoot = new GameObject("Echo Essence Orb").transform;
            orbRoot.SetParent(spring.transform, false);
            orbRoot.localPosition = Vector3.up * 1.50f;

            GameObject core = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, "Essence Core", orbRoot, glowMat);
            core.transform.localScale = Vector3.one * 0.50f;
            core.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform orbitRoot = new GameObject("Essence Orbit").transform;
            orbitRoot.SetParent(orbRoot, false);
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 120f * Mathf.Deg2Rad;
                GameObject wisp = ArenaSceneBuilder.CreateVisual(PrimitiveType.Sphere, $"Essence Wisp {i + 1}", orbitRoot, glowMat);
                wisp.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.54f, Mathf.Sin(ang) * 0.16f, Mathf.Sin(ang) * 0.54f);
                wisp.transform.localScale = Vector3.one * 0.15f;
                wisp.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            Light essenceLight = new GameObject("Essence Light").AddComponent<Light>();
            essenceLight.transform.SetParent(orbRoot, false);
            essenceLight.type = LightType.Point;
            essenceLight.color = new Color(0.76f, 0.32f, 1f);
            essenceLight.range = 6.5f;
            essenceLight.intensity = 2.6f;
            essenceLight.shadows = LightShadows.None;

            var serialized = new SerializedObject(spring.AddComponent<EchoSpring>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_essenceOrb").objectReferenceValue = orbRoot;
            serialized.FindProperty("_essenceOrbit").objectReferenceValue = orbitRoot;
            serialized.FindProperty("_essenceLight").objectReferenceValue = essenceLight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return spring.transform;
        }

        /// <summary>Replaces the old flat harbour/sea planes with the sculpted D51 Saltcoast cove (zero colliders).</summary>
        static void BuildCove()
        {
            ImportCove();
            var cove = new GameObject(CoveRootName);
            foreach (string module in CoveModules)
            {
                GameObject placed = MillToSaltcoastBuilder.Place(module, cove.transform, Vector3.zero, 0f, CoveFolder);
                if (placed == null)
                {
                    continue;
                }

                bool castShadows = module == "TL_SculptedLand";
                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.gameObject.isStatic = true;
                }
            }

            foreach (Collider c in cove.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(c);
            }
        }

        internal static void ImportCove()
        {
            ArenaSceneBuilder.EnsureFolder(CoveFolder);
            Material ground = ConfigureCoveMaterial("TL_land_ground", outlined: false, shadowTint: 0.70f,
                shadowHue: new Color(0.86f, 0.88f, 1.04f), rimStrength: 0.03f, doubleSided: false, outlineWidth: 0f);
            Material painted = ConfigureCoveMaterial("TL_land_painted", outlined: true, shadowTint: 0.68f,
                shadowHue: new Color(0.88f, 0.88f, 1.04f), rimStrength: 0.05f, doubleSided: false, outlineWidth: 0.0032f);
            Material leafy = ConfigureCoveMaterial("TL_land_leafy", outlined: false, shadowTint: 0.72f,
                shadowHue: new Color(0.90f, 0.90f, 1.02f), rimStrength: 0.06f, doubleSided: true, outlineWidth: 0f);

            Material sea = MillToSaltcoastBuilder.ModelMaterial("TL_sea", "Echo/Water", CoveFolder);
            sea.SetFloat("_Painted", 1f);
            sea.SetFloat("_Calm", 0f);
            sea.SetFloat("_Cover", 1f);
            sea.SetFloat("_Speed", 0.42f);
            sea.SetFloat("_ShadowTint", 0.78f);
            sea.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(sea);

            Material foam = MillToSaltcoastBuilder.ModelMaterial("TL_foam", "Echo/Water", CoveFolder);
            foam.SetFloat("_Painted", 0f);
            foam.SetFloat("_Calm", 0f);
            foam.SetFloat("_Cover", 0f);
            foam.SetColor("_Deep", new Color(0.76f, 0.95f, 0.97f));
            foam.SetColor("_Bright", new Color(0.95f, 0.99f, 1f));
            foam.SetColor("_Foam", new Color(0.99f, 1f, 1f));
            foam.SetFloat("_Speed", 0.60f);
            foam.SetFloat("_ShadowTint", 0.86f);
            foam.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(foam);

            var mats = new Dictionary<string, Material>
            {
                ["TL_land_ground"] = ground,
                ["TL_land_painted"] = painted,
                ["TL_land_leafy"] = leafy,
                ["TL_sea"] = sea,
                ["TL_foam"] = foam,
            };

            foreach (string module in CoveModules)
            {
                string source = $"{CoveSource}/{module}.fbx";
                string destination = $"{CoveFolder}/{module}.fbx";
                if (File.Exists(source))
                {
                    MillToSaltcoastBuilder.ImportModel(source, destination, mats);
                }
                else if (File.Exists(destination))
                {
                    string tmp = Path.GetTempFileName();
                    File.Copy(destination, tmp, true);
                    MillToSaltcoastBuilder.ImportModel(tmp, destination, mats);
                    File.Delete(tmp);
                }
                else
                {
                    throw new FileNotFoundException($"TideLock cove FBX missing: {source}");
                }
            }
        }

        static Material ConfigureCoveMaterial(string name, bool outlined, float shadowTint, Color shadowHue, float rimStrength, bool doubleSided, float outlineWidth)
        {
            Material mat = MillToSaltcoastBuilder.PaintedMaterial(name, outlined, CoveFolder);
            mat.SetColor("_Albedo", Color.white);
            mat.SetFloat("_UseShade", 1f);
            mat.SetFloat("_ShadowTint", shadowTint);
            mat.SetColor("_ShadowHue", shadowHue);
            mat.SetFloat("_Threshold", doubleSided ? 0.16f : 0.18f);
            mat.SetFloat("_OutlineWidth", outlineWidth);
            if (outlined)
            {
                mat.SetColor("_OutlineColor", new Color(0.14f, 0.10f, 0.16f));
            }

            mat.SetFloat("_Cull", (float)(doubleSided ? CullMode.Off : CullMode.Back));
            mat.SetFloat("_Haze", 1f);
            mat.SetFloat("_Gloom", 1f);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetShaderPassEnabled("SRPDefaultUnlit", outlined);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Rebuilds TideLock.unity with the sculpted cove and captures after previews.</summary>
        public static void BuildAndCaptureAfter()
        {
            Build();
            CaptureAfter();
        }

        /// <summary>Captures the existing TideLock scene before D51 coastal terrain replacement.</summary>
        public static void CaptureBefore()
        {
            CapturePreview("before_tidelock.png", new Vector3(12f, 0f, 347.5f), 20.5f, 29f, logInventory: true);
        }

        /// <summary>Captures the upgraded TideLock scene from the 29° gameplay camera (court and gate vistas).</summary>
        public static void CaptureAfter()
        {
            CapturePreview("after_tidelock.png", new Vector3(12f, 0f, 347.5f), 20.5f, 29f, logInventory: true);
            CapturePreview("after_tidelock_gate.png", new Vector3(12f, 0.5f, 355.0f), 21.0f, 29f, logInventory: false);
            CapturePreview("after_tidelock_overview.png", new Vector3(12f, 0f, 350.0f), 42.0f, 36f, logInventory: false);
        }

        static void CapturePreview(string fileName, Vector3 focus, float distance, float pitch, bool logInventory)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (logInventory)
            {
                LogSceneStats(scene);
            }

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam == null)
            {
                throw new System.InvalidOperationException($"No MainCamera found in {ScenePath}");
            }

            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 pos = focus - rotation * Vector3.forward * distance;
            cam.transform.SetPositionAndRotation(pos, rotation);
            cam.fieldOfView = 40f;
            cam.farClipPlane = 1200f;

            float down = -cam.transform.forward.y;
            if (down > 0.1f)
            {
                float ground = cam.transform.position.y / down;
                RenderSettings.fogStartDistance = ground + 12f;
                RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 95f;
            }

            string folder = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "docs", "playtests", "tidelock-terrain");
            Directory.CreateDirectory(folder);
            string outPath = Path.Combine(folder, fileName);

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                cam.Render();
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Debug.Log($"[Echo] Saved {outPath} (cam={pos}, focus={focus}, pitch={pitch:F1})");
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        static void LogSceneStats(Scene scene)
        {
            long totalTris = 0;
            int enabledRenderers = 0;
            var rootTris = new Dictionary<string, long>();
            foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                Renderer r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null)
                {
                    continue;
                }

                long tris = 0;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                {
                    tris += mf.sharedMesh.GetIndexCount(s) / 3;
                }

                totalTris += tris;
                enabledRenderers++;
                string rootName = mf.transform.root.name;
                rootTris[rootName] = (rootTris.TryGetValue(rootName, out long cur) ? cur : 0) + tris;
            }

            Debug.Log($"[EchoStats] Scene={scene.name} EnabledRenderers={enabledRenderers} TotalTris={totalTris}");
            foreach (KeyValuePair<string, long> kv in rootTris.OrderByDescending(k => k.Value))
            {
                Debug.Log($"[EchoStats]   Root {kv.Key}: {kv.Value} tris");
            }
        }
    }
}
