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

        /// <summary>
        /// Those that come up when more than two play: the third of three in the middle, then the third and the fourth of four in the
        /// court's front corners. So each stands apart, and the way to the gate stays free.
        /// </summary>
        public static readonly Vector3[] MoreBells = { new Vector3(12f, 0f, 352f), new Vector3(5.3f, 0f, 346.3f), new Vector3(18.7f, 0f, 346.3f) };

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
            ["plaster"] = "efe2cd", ["sand"] = "d8c3a4", ["chalk"] = "bfb3ad", ["lime"] = "f6ecdc", ["pearl"] = "efe2cd", ["turquoise"] = "4f6fb0",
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

            WarFrontSceneBuilder.CreateExit(null, joinManager, hud, Rect.MinMaxRect(Passage.xMin, 357f, Passage.xMax, Passage.yMax + 0.5f), "", null);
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
        /// <param name="hud">Not used any more: the lock says nothing in words.</param>
        internal static List<Object> BuildLock(float height, Rect[] floors, Rect? before, Rect? after, PlayerJoinManager joinManager, GameObject hud)
        {
            TideLockConfig config = Config();
            Transform court = new GameObject("Tide Lock").transform;
            BuildCourt(court);
            Transform collision = new GameObject("Tide Lock Collision").transform;
            BuildCollision(collision, floors, before, after);
            Transform pieces = new GameObject("Tide Lock Pieces").transform;
            BuildBells(pieces, config, joinManager);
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

        static void BuildBells(Transform pieces, TideLockConfig config, PlayerJoinManager joinManager)
        {
            GameObject gate = Place("TL_LiftGate", pieces, Gate);
            var block = Blockout.Solid(pieces, "Lift Gate Block", Blockout.Area(Bridge.xMin, Bridge.xMax, Gate.z - 0.4f, Gate.z + 0.3f));
            Blockout.ClearStatic(block);

            // Under the pieces, so that the lock's floor height lifts what hangs on it too. It keeps its own parts movable.
            var tideLock = new GameObject("Twin Bells").AddComponent<TideLock>();
            tideLock.transform.SetParent(pieces, false);
            Material glow = Glow();
            var bells = new Object[BellVoices.Bells];
            var dials = new Object[BellVoices.Bells];
            var lines = new Object[BellVoices.Bells];
            var echoDials = new Object[BellVoices.Bells];
            var echoLines = new Object[BellVoices.Bells];
            for (int i = 0; i < BellVoices.Bells; i++)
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

                // For two: the echo's dial under the other, and its line along the outer side of the first.
                GameObject echoDial = Place("TL_Receiver", tideLock.transform, new Vector3(Gate.x + 2.72f * side, 1.6f, 355.07f));
                foreach (Renderer part in echoDial.GetComponentsInChildren<Renderer>())
                {
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                foreach (Transform part in echoDial.GetComponentsInChildren<Transform>())
                {
                    Blockout.ClearStatic(part.gameObject);
                }

                echoDials[i] = echoDial.GetComponentInChildren<Renderer>();
                Vector3 beside = Vector3.right * 0.34f * side;
                echoLines[i] = LitLine(tideLock.transform, from + beside, to + beside, glow);
            }

            var serialized = new SerializedObject(tideLock);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_bells"), bells);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_dials"), dials);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_lines"), lines);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_echoDials"), echoDials);
            TutorialStretchBuilder.SetArray(serialized.FindProperty("_echoLines"), echoLines);
            BuildMoreBells(tideLock.transform, serialized.FindProperty("_moreBells"), glow);
            serialized.FindProperty("_gate").objectReferenceValue = gate.transform;
            serialized.FindProperty("_gateBlock").objectReferenceValue = block.GetComponent<Collider>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The bells that only three and four need. They lie ready, switched off and movable, and the lock lets them up out of the
        /// floor (<see cref="LockBell"/>). Their dials, smaller, are on the beam over the gate.
        /// </summary>
        static void BuildMoreBells(Transform tideLock, SerializedProperty list, Material glow)
        {
            // Where on the beam the blade's dial is, where the echo's, and where the line ends; the same order as the places.
            float[] blades = { -0.45f, -1.5f, 1.5f }, echoes = { 0.45f, -0.7f, 0.7f }, ends = { 0f, -4.1f, 4.1f };
            list.arraySize = MoreBells.Length;
            for (int i = 0; i < MoreBells.Length; i++)
            {
                Transform stand = new GameObject("Bell for More").transform;
                stand.SetParent(tideLock, false);
                stand.position = MoreBells[i];
                Place("TL_Stand", stand, MoreBells[i]);
                StrikeBell bell = Bell(stand, MoreBells[i], $"Bell {BellVoices.Bells + 1 + Mathf.Max(0, i - 1)} of {(i == 0 ? 3 : BellVoices.MostBells)}");
                Vector3 place = MoreBells[i];
                var block = Blockout.Solid(stand, "Bell Stand", Blockout.Area(place.x - 0.92f, place.x + 0.92f, place.z - 0.32f, place.z + 0.32f));
                foreach (Transform part in stand.GetComponentsInChildren<Transform>())
                {
                    Blockout.ClearStatic(part.gameObject);
                }

                Vector3 from = place + Vector3.forward * 0.45f;
                var to = new Vector3(Gate.x + ends[i], 0f, 354.9f);
                Vector3 beside = Vector3.right * (0.34f * (place.x < Gate.x ? -1f : 1f));
                SerializedProperty one = list.GetArrayElementAtIndex(i);
                one.FindPropertyRelative("_bell").objectReferenceValue = bell;
                one.FindPropertyRelative("_stand").objectReferenceValue = stand;
                one.FindPropertyRelative("_block").objectReferenceValue = block.GetComponent<Collider>();
                one.FindPropertyRelative("_dial").objectReferenceValue = SmallDial(tideLock, blades[i]);
                one.FindPropertyRelative("_echoDial").objectReferenceValue = SmallDial(tideLock, echoes[i]);
                Transform line = LitLine(tideLock, from, to, glow), echoLine = LitLine(tideLock, from + beside, to + beside, glow);
                one.FindPropertyRelative("_line").objectReferenceValue = line;
                one.FindPropertyRelative("_echoLine").objectReferenceValue = echoLine;
                foreach (GameObject hidden in new[] { stand.gameObject, line.gameObject, echoLine.gameObject })
                {
                    hidden.SetActive(false);
                }
            }
        }

        /// <summary>A dial on the front of the beam over the gate, so far beside its middle; off until it is needed.</summary>
        static Renderer SmallDial(Transform tideLock, float aside)
        {
            GameObject dial = Place("TL_Receiver", tideLock, new Vector3(Gate.x + aside, 3.86f, 355.47f));
            dial.transform.localScale *= 0.72f;
            foreach (Transform part in dial.GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }

            var face = dial.GetComponentInChildren<Renderer>();
            face.shadowCastingMode = ShadowCastingMode.Off;
            face.gameObject.SetActive(false);
            return face;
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

            // Faceted glowing violet crystalline Echo Essence orb hovering above the center of the spring (PT-26):
            // double-terminated crystal octahedron core using Echo/Memory (royal violet core + luminous lavender Fresnel rim),
            // translucent tilted outer halo ring, tiny crystal shards, and rising violet spark motes.
            Material essenceMat = EssenceMaterial();
            Mesh crystalMesh = EssenceCrystalMesh();
            Mesh ringMesh = EssenceRingMesh();

            Transform orbRoot = new GameObject("Echo Essence Orb").transform;
            orbRoot.SetParent(spring.transform, false);
            orbRoot.localPosition = Vector3.up * 1.58f;

            var core = new GameObject("Essence Crystal", typeof(MeshFilter), typeof(MeshRenderer));
            core.transform.SetParent(orbRoot, false);
            core.transform.localScale = new Vector3(0.46f, 0.66f, 0.46f);
            core.transform.localRotation = Quaternion.Euler(10f, 0f, 8f);
            core.GetComponent<MeshFilter>().sharedMesh = crystalMesh;
            var coreRenderer = core.GetComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = essenceMat;
            coreRenderer.shadowCastingMode = ShadowCastingMode.Off;

            Transform orbitRoot = new GameObject("Essence Halo").transform;
            orbitRoot.SetParent(orbRoot, false);

            var ring = new GameObject("Essence Ring", typeof(MeshFilter), typeof(MeshRenderer));
            ring.transform.SetParent(orbitRoot, false);
            ring.transform.localRotation = Quaternion.Euler(24f, 0f, 16f);
            ring.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            var ringRenderer = ring.GetComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = essenceMat;
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;

            for (int i = 0; i < 2; i++)
            {
                float ang = i * Mathf.PI;
                var shard = new GameObject($"Essence Shard {i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                shard.transform.SetParent(orbitRoot, false);
                shard.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.64f, (i == 0 ? 0.14f : -0.14f), Mathf.Sin(ang) * 0.64f);
                shard.transform.localRotation = Quaternion.Euler(18f, i * 180f, -22f);
                shard.transform.localScale = new Vector3(0.11f, 0.22f, 0.11f);
                shard.GetComponent<MeshFilter>().sharedMesh = crystalMesh;
                var shardRenderer = shard.GetComponent<MeshRenderer>();
                shardRenderer.sharedMaterial = essenceMat;
                shardRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Rising luminous violet spark motes drifting up from the spring basin around the crystal.
            BuildEssenceMotes(orbRoot);

            Light essenceLight = new GameObject("Essence Light").AddComponent<Light>();
            essenceLight.transform.SetParent(orbRoot, false);
            essenceLight.type = LightType.Point;
            essenceLight.color = new Color(0.72f, 0.34f, 1f);
            essenceLight.range = 6.8f;
            essenceLight.intensity = 2.6f;
            essenceLight.shadows = LightShadows.None;

            var serialized = new SerializedObject(spring.AddComponent<EchoSpring>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_essenceOrb").objectReferenceValue = orbRoot;
            serialized.FindProperty("_essenceOrbit").objectReferenceValue = orbitRoot;
            serialized.FindProperty("_essenceCore").objectReferenceValue = coreRenderer;
            serialized.FindProperty("_essenceRing").objectReferenceValue = ringRenderer;
            serialized.FindProperty("_essenceLight").objectReferenceValue = essenceLight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return spring.transform;
        }

        internal static Material EssenceMaterial()
        {
            Material mat = MillToSaltcoastBuilder.ModelMaterial("TL_essence", "Echo/Memory", Folder);
            mat.SetColor("_Deep", new Color(0.28f, 0.08f, 0.56f, 1f));
            mat.SetColor("_Bright", new Color(0.66f, 0.36f, 1f, 1f));
            mat.SetColor("_Rim", new Color(0.95f, 0.80f, 1f, 1f));
            mat.SetFloat("_RimStrength", 2.5f);
            mat.SetFloat("_Alpha", 0.86f);
            mat.SetFloat("_Fade", 1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh EssenceCrystalMesh()
        {
            const string path = Folder + "/TL_EssenceCrystal.asset";
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            const int sides = 8;
            const float midR = 0.62f;
            const float bevelH = 0.20f;
            const float tipH = 0.92f;
            Vector3 topTip = Vector3.up * tipH;
            Vector3 botTip = Vector3.down * tipH;

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 u0 = new Vector3(Mathf.Cos(a0) * midR, bevelH, Mathf.Sin(a0) * midR);
                Vector3 u1 = new Vector3(Mathf.Cos(a1) * midR, bevelH, Mathf.Sin(a1) * midR);
                Vector3 l0 = new Vector3(Mathf.Cos(a0) * midR * 0.94f, -bevelH, Mathf.Sin(a0) * midR * 0.94f);
                Vector3 l1 = new Vector3(Mathf.Cos(a1) * midR * 0.94f, -bevelH, Mathf.Sin(a1) * midR * 0.94f);

                float facetTone = (i % 2 == 0) ? 0.92f : 0.64f;
                // Upper pyramid facet (bright lavender-violet top)
                AddTri(topTip, u1, u0, 1.0f, facetTone, facetTone);
                // Equatorial prism bevel facet (mid royal violet)
                AddTri(u0, u1, l1, facetTone, facetTone, facetTone * 0.62f);
                AddTri(u0, l1, l0, facetTone, facetTone * 0.62f, facetTone * 0.62f);
                // Lower pyramid facet (deep royal violet base)
                AddTri(botTip, l0, l1, 0.25f, facetTone * 0.55f, facetTone * 0.55f);
            }

            return SaveProceduralMesh(path, "TL_EssenceCrystal", verts, colors, tris);

            void AddTri(Vector3 a, Vector3 b, Vector3 c, float sa, float sb, float sc)
            {
                int idx = verts.Count;
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                colors.Add(new Color(sa, sa, sa, 1f));
                colors.Add(new Color(sb, sb, sb, 1f));
                colors.Add(new Color(sc, sc, sc, 1f));
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
            }
        }

        static Mesh EssenceRingMesh()
        {
            const string path = Folder + "/TL_EssenceRing.asset";
            var verts = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            const int segs = 20;
            const float rInner = 0.56f;
            const float rOuter = 0.66f;
            const float halfH = 0.032f;

            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs;
                float a1 = (i + 1) * Mathf.PI * 2f / segs;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                Vector3 it0 = d0 * rInner + Vector3.up * halfH;
                Vector3 it1 = d1 * rInner + Vector3.up * halfH;
                Vector3 ot0 = d0 * rOuter + Vector3.up * halfH;
                Vector3 ot1 = d1 * rOuter + Vector3.up * halfH;
                Vector3 ib0 = d0 * rInner - Vector3.up * halfH;
                Vector3 ib1 = d1 * rInner - Vector3.up * halfH;
                Vector3 ob0 = d0 * rOuter - Vector3.up * halfH;
                Vector3 ob1 = d1 * rOuter - Vector3.up * halfH;

                AddQuad(it0, it1, ot1, ot0, 0.95f);
                AddQuad(ob0, ob1, ib1, ib0, 0.45f);
                AddQuad(ot0, ot1, ob1, ob0, 0.85f);
                AddQuad(ib0, ib1, it1, it0, 0.70f);
            }

            return SaveProceduralMesh(path, "TL_EssenceRing", verts, colors, tris);

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float shade)
            {
                int idx = verts.Count;
                Color col = new Color(shade, shade, shade, 1f);
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                verts.Add(d);
                colors.Add(col);
                colors.Add(col);
                colors.Add(col);
                colors.Add(col);
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
                tris.Add(idx);
                tris.Add(idx + 2);
                tris.Add(idx + 3);
            }
        }

        static Mesh SaveProceduralMesh(string path, string name, List<Vector3> verts, List<Color> colors, List<int> tris)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created)
            {
                mesh = new Mesh { name = name };
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (created)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }

            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void BuildEssenceMotes(Transform orbRoot)
        {
            var go = new GameObject("Essence Motes");
            go.transform.SetParent(orbRoot, false);
            go.transform.localPosition = Vector3.down * 0.45f;
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.74f, 0.38f, 1f, 0.9f), new Color(0.96f, 0.84f, 1f, 0.85f));
            main.maxParticles = 32;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 11f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.52f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArenaSceneBuilder.DebrisMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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
