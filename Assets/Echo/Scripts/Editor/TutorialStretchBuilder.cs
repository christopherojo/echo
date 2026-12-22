using System.Collections.Generic;
using System.IO;
using Echo.Awakening;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Echo.Editor
{
    /// <summary>
    /// Adds the stretch from the first arch to the Fractured Bridge to the Awakening scene
    /// (docs/gameplay/opening/CLAUDE_TUTORIAL.md, Art/Blender/FracturedBridge/README.md): Duel Street and the Fractured
    /// Bridge art with invisible collision, the remembered guard and assassin (a visual replay from
    /// Art/Blender/OpeningCast), the practice cues, seams and the <see cref="TutorialDirector"/>. The road on to the
    /// Forgotten Village and Orchard Crossing is <see cref="VillageOrchardBuilder"/>. Called by
    /// <see cref="AwakeningSceneBuilder"/>; existing config is kept. The memory models are copied into their own folder,
    /// so the player's character pipeline is untouched.
    /// </summary>
    public static class TutorialStretchBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/Tutorial.asset";
        public const string MemoriesFolder = "Assets/Echo/Art/Characters/Memories";
        public const string MemoriesPath = MemoriesFolder + "/TutorialMemories.fbx";
        public const string GuardModelPath = MemoriesFolder + "/MemoryGuardModel.fbx";
        public const string AssassinModelPath = MemoriesFolder + "/MemoryAssassinModel.fbx";
        public const string AssassinMaterialPath = MemoriesFolder + "/MemoryAssassin.mat";
        public const string RootName = "Tutorial Stretch";

        public const string StreetFolder = "Assets/Echo/Art/Environments/FracturedBridge";
        public const string DuelStreetPath = StreetFolder + "/DuelStreet.fbx";
        public const string BridgePath = StreetFolder + "/FracturedBridge.fbx";
        public const string DuelStreetRootName = "Duel Street";
        public const string BridgeRootName = "Fractured Bridge";

        const string MemoriesSource = "Art/Blender/OpeningCast/Tutorial/FBX/TutorialMemories.fbx";
        const string GuardSource = "Art/Blender/OpeningCast/FBX/EchoGuard.fbx";
        const string AssassinSource = "Art/Blender/OpeningCast/FBX/Assassin.fbx";
        const string DuelStreetSource = "Art/Blender/FracturedBridge/DuelStreet.fbx";
        const string BridgeSource = "Art/Blender/FracturedBridge/FracturedBridge.fbx";

        /// <summary>The fork: the street ends here; the broken left deck and the village road start.</summary>
        public const float ForkZ = 100f;

        /// <summary>The left deck stops at the last intact stones.</summary>
        public const float BrokenEdgeZ = 104f;

        /// <summary>Where the village road meets the village.</summary>
        public static readonly Vector3 VillageRoadEnd = new Vector3(13f, 0f, 120f);

        /// <summary>Walkable floors (x min..max, z min..max), top at Y 0, from the Duel Street paving. The first arch's road ends at Z 20.</summary>
        public static readonly Rect[] Floors =
        {
            Blockout.Area(-3f, 3f, 20f, 32f),   // narrow street, pursuit
            Blockout.Area(-7f, 7f, 32f, 44f),   // combo court
            Blockout.Area(-3f, 3f, 44f, 50f),
            Blockout.Area(-7f, 7f, 50f, 62f),   // dodge court
            Blockout.Area(-3f, 3f, 62f, 68f),
            Blockout.Area(-7f, 7f, 68f, 80f),   // parry court
            Blockout.Area(-3f, 3f, 80f, 84f),   // the death memory plays past here
            Blockout.Area(-6f, 6f, 84f, ForkZ), // the fork
        };

        /// <summary>The broken rubble course across the pursuit street: both sides stay open.</summary>
        public static readonly Rect Hurdle = Blockout.Area(-1.035f, 1.035f, 27.655f, 28.345f);

        public const float HurdleHeight = 0.63f;

        /// <summary>Imports the memories and the street art before the scene is created (NewScene unloads unused assets).</summary>
        public static void ImportAssets()
        {
            ImportModel(GuardSource, GuardModelPath);
            ImportModel(AssassinSource, AssassinModelPath);
            ImportMemories();
            AwakeningSceneBuilder.ImportLayout(DuelStreetSource, DuelStreetPath);
            AwakeningSceneBuilder.ImportLayout(BridgeSource, BridgePath);
            if (AssetDatabase.LoadAssetAtPath<Material>(AssassinMaterialPath) == null)
            {
                var material = new Material(Shader.Find("Echo/Glow")) { name = "MemoryAssassin" };
                material.SetColor("_BaseColor", new Color(0.16f, 0.12f, 0.2f));
                material.SetFloat("_Strength", 1f);
                material.SetFloat("_Alpha", 0.8f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.renderQueue = (int)RenderQueue.Transparent + 1;
                AssetDatabase.CreateAsset(material, AssassinMaterialPath);
            }

            VillageOrchardBuilder.ImportAssets();
        }

        internal static bool CopyIfChanged(string source, string destination)
        {
            if (!File.Exists(source))
            {
                Debug.LogWarning($"[Echo] {source} not found; that part of the tutorial stays empty.");
                return false;
            }

            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(destination).Replace('\\', '/'));
            if (!File.Exists(destination) || new FileInfo(source).Length != new FileInfo(destination).Length
                || File.GetLastWriteTimeUtc(source) > File.GetLastWriteTimeUtc(destination))
            {
                File.Copy(source, destination, true);
                AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceUpdate);
            }

            return true;
        }

        static void ImportModel(string source, string destination)
        {
            if (!CopyIfChanged(source, destination))
            {
                return;
            }

            var importer = (ModelImporter)AssetImporter.GetAtPath(destination);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        static void ImportMemories()
        {
            if (!CopyIfChanged(MemoriesSource, MemoriesPath))
            {
                return;
            }

            ImportClips(MemoriesPath, loop: false);
        }

        /// <summary>
        /// Generic, hierarchy kept, full-precision keys, take names split at the last '|', root curves kept. With
        /// <paramref name="keepMaterials"/> the palette materials set up by the layout import stay.
        /// </summary>
        /// <summary>The dark assassin for dodge and parry practice: the memory model, posed by the drills.</summary>
        static PracticeAttacker CreatePracticeAttacker(Transform root, int number)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AssassinModelPath);
            var wrapper = new GameObject($"Practice Attacker {number}");
            wrapper.transform.SetParent(root, false);
            Animator animator = null;
            if (model != null)
            {
                // The same axis correction as the memory pair, under a wrapper the drills turn and place.
                var axis = new GameObject("Axis").transform;
                axis.SetParent(wrapper.transform, false);
                axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
                GameObject instance = InstantiateVisual(model, axis, "Assassin", AssetDatabase.LoadAssetAtPath<Material>(AssassinMaterialPath));
                animator = instance.AddComponent<Animator>();
            }

            var attacker = wrapper.AddComponent<PracticeAttacker>();
            var serialized = new SerializedObject(attacker);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetArray(serialized.FindProperty("_clips"), LoadClips(MemoriesPath));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return attacker;
        }

        /// <summary>The three pink lesson dots over the remembered guard in the combo memory (built at runtime).</summary>
        static DemoDots CreateDemoDots(Transform root)
        {
            Material material = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("LessonDot", Color.white);
            material.SetFloat("_Cull", 0f); // seen from either side
            EditorUtility.SetDirty(material);
            var dots = new GameObject("Combo Lesson Dots").AddComponent<DemoDots>();
            dots.transform.SetParent(root, false);
            var serialized = new SerializedObject(dots);
            serialized.FindProperty("_material").objectReferenceValue = material;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return dots;
        }

        internal static void ImportClips(string path, bool loop, bool keepMaterials = false)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            // Full-precision keys: compression makes feet slide and the paired blades drift apart.
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            if (!keepMaterials)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
            }

            importer.addCollider = false;
            importer.SaveAndReimport();

            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation clip in importer.defaultClipAnimations)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = loop;
                clip.lockRootRotation = false;
                clip.lockRootHeightY = false;
                clip.lockRootPositionXZ = false;
                clips.Add(clip);
            }

            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();
        }

        internal static AnimationClip[] LoadClips(string path)
        {
            var clips = new List<AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips.Add(clip);
                }
            }

            return clips.ToArray();
        }

        // ---- Scene ------------------------------------------------------------------------------------------------

        internal static void Build(SharedAssets assets, PlayerJoinManager joinManager, AwakeningDirector opening, GameObject hud,
            Material memory, Material ivory, GameObject[] openingScenery)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<TutorialConfig>(ConfigPath);
            MatchConfigToLayout(config);
            Transform root = new GameObject(RootName).transform;
            Material brass = AssetDatabase.LoadAssetAtPath<Material>(AwakeningSceneBuilder.Folder + "/Materials/AW_brass.mat") ?? assets.StartCircle;

            GameObject street = AwakeningSceneBuilder.PlaceLayout(DuelStreetPath, DuelStreetRootName);
            GameObject bridge = AwakeningSceneBuilder.PlaceLayout(BridgePath, BridgeRootName);
            DressBridge(bridge);
            BuildCollision(root);

            GameObject[] seams =
            {
                Seam(root, config.Combo.SeamZ, memory), Seam(root, config.Dodge.SeamZ, memory), Seam(root, config.Parry.SeamZ, memory),
            };

            foreach (LessonSettings lesson in new[] { config.Combo, config.Dodge, config.Parry })
            {
                Disc("Replay Seal", root, lesson.ReplaySeal, config.ReplaySealRadius * 2f, brass);
            }

            // The three notches sit on the street's chain marks.
            var notches = new Renderer[3];
            for (int i = 0; i < notches.Length; i++)
            {
                Vector3 at = new Vector3(-0.6f + 0.6f * i, 0.06f, 36.68f);
                notches[i] = Disc($"Combo Notch {i + 1}", root, at, 0.4f, memory).GetComponent<Renderer>();
            }

            Material trace = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("TutorialTrace", new Color(1f, 0.82f, 0.88f, 0.45f));
            Material ring = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("TutorialRing", new Color(1f, 0.96f, 0.86f, 0.35f));
            var traces = new Transform[2];
            var rings = new Transform[2];
            var blades = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                traces[i] = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Dodge Trace {i + 1}", root, trace).transform;
                rings[i] = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, $"Parry Ring {i + 1}", root, ring).transform;
                Transform blade = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Parry Blade {i + 1}", root, ivory).transform;
                blade.localScale = new Vector3(0.07f, 0.8f, 0.07f);
                blades[i] = blade;
                foreach (Transform cue in new[] { traces[i], rings[i], blade })
                {
                    cue.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            MemoryReplay replay = BuildMemoryPair(root, ivory);
            GameObject[] vision = DeathVision(street, config.Death.Origin.z);
            ParticleSystem stream = Petals("Petal Stream", root, new Vector3(0f, 1.2f, 92f), true);
            ParticleSystem burst = Petals("Petal Burst", root, Vector3.zero, false);

            var director = new GameObject("Tutorial Director").AddComponent<TutorialDirector>();
            director.transform.SetParent(root, false);
            var serialized = new SerializedObject(director);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_opening").objectReferenceValue = opening;
            serialized.FindProperty("_replay").objectReferenceValue = replay;
            SetArray(serialized.FindProperty("_seams"), seams);
            SetArray(serialized.FindProperty("_comboNotches"), notches);
            serialized.FindProperty("_demoDots").objectReferenceValue = CreateDemoDots(root);
            SetArray(serialized.FindProperty("_attackers"), new Object[] { CreatePracticeAttacker(root, 1), CreatePracticeAttacker(root, 2) });
            serialized.FindProperty("_notchOff").objectReferenceValue = memory;
            serialized.FindProperty("_notchOn").objectReferenceValue = ivory;
            SetArray(serialized.FindProperty("_dodgeTraces"), traces);
            SetArray(serialized.FindProperty("_parryRings"), rings);
            SetArray(serialized.FindProperty("_parryBlades"), blades);
            SetArray(serialized.FindProperty("_deathVision"), vision);
            serialized.FindProperty("_petalStream").objectReferenceValue = stream;
            serialized.FindProperty("_petalBurst").objectReferenceValue = burst;
            serialized.FindProperty("_hint").objectReferenceValue = Hint(hud.transform);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject[] villageScenery = VillageOrchardBuilder.Build(assets, joinManager, hud, root);

            // Keep the players in view under arches, aqueducts and roofs.
            var scenery = new List<Object>();
            foreach (GameObject part in openingScenery)
            {
                scenery.Add(part.transform);
            }

            scenery.Add(street.transform);
            scenery.Add(bridge.transform);
            foreach (GameObject part in villageScenery)
            {
                scenery.Add(part.transform);
            }

            // Solid props from the art (the death memory's tree only appears for a moment, so it stays ghostly).
            var solidRoots = new List<GameObject>(openingScenery) { street, bridge };
            solidRoots.AddRange(villageScenery);
            int solid = SceneryCollision.Add(solidRoots, new HashSet<GameObject>(vision));
            Debug.Log($"[Echo] Scenery collision on {solid} pieces.");

            FadeOccluders(joinManager, scenery);
        }

        /// <summary>Scenery that comes between the camera and a player turns to shadow only.</summary>
        internal static void FadeOccluders(PlayerJoinManager joinManager, List<Object> scenery)
        {
            var fade = GameObject.FindWithTag("MainCamera").AddComponent<CameraOccluderFade>();
            var fadeSettings = new SerializedObject(fade);
            fadeSettings.FindProperty("_joinManager").objectReferenceValue = joinManager;
            SetArray(fadeSettings.FindProperty("_sceneryRoots"), scenery);
            fadeSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Seams and checkpoints follow the street's geometry (Art/Blender/FracturedBridge): the narrow necks start at Z 44,
        /// 62 and 80, and the road runs on to the village and Orchard. Updates a config made for the earlier greybox.
        /// </summary>
        static void MatchConfigToLayout(TutorialConfig config)
        {
            var fresh = ScriptableObject.CreateInstance<TutorialConfig>();
            bool changed = false;
            foreach (Lesson lesson in new[] { Lesson.Combo, Lesson.Dodge, Lesson.Parry })
            {
                LessonSettings current = config.Settings(lesson);
                LessonSettings wanted = fresh.Settings(lesson);
                if (!Mathf.Approximately(current.SeamZ, wanted.SeamZ) || current.ReplaySeal != wanted.ReplaySeal)
                {
                    current.SeamZ = wanted.SeamZ;
                    current.ReplaySeal = wanted.ReplaySeal;
                    changed = true;
                }
            }

            if (config.Checkpoints.Length != fresh.Checkpoints.Length)
            {
                config.Checkpoints = fresh.Checkpoints;
                changed = true;
            }

            Object.DestroyImmediate(fresh);
            if (changed)
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
                Debug.Log("[Echo] Tutorial config moved to the Duel Street layout (seams, replay seals, checkpoints).");
            }
        }

        internal static void SetArray(SerializedProperty property, IReadOnlyList<Object> values)
        {
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        // ---- Collision --------------------------------------------------------------------------------------------

        static void BuildCollision(Transform root)
        {
            Transform collision = new GameObject("Street Collision").transform;
            collision.SetParent(root, false);
            foreach (Rect floor in Floors)
            {
                Blockout.Floor(collision, floor);
            }

            // The fork: the left opening leads to the broken deck, the right one to the village road.
            Blockout.Outline(collision, Floors, AwakeningSceneBuilder.RoadArea, null, new[] { new Vector2(-5f, -1f), new Vector2(1f, 5f) });

            // Angled corners on the outer sides, so a diagonal slides into each deck instead of catching on the square corner.
            Vector3 forkMiddle = new Vector3(0f, 0f, 92f);
            Blockout.Rail(collision, new Vector3(6f, 0f, 98f), new Vector3(5f, 0f, ForkZ), forkMiddle, "Road Corner", flush: true);
            Blockout.Rail(collision, new Vector3(-6f, 0f, 98f), new Vector3(-5f, 0f, ForkZ), forkMiddle, "Deck Corner", flush: true);

            Blockout.Solid(collision, "Hurdle", Hurdle, HurdleHeight);

            // Left: the last intact stones, then nothing. The ghost spans have no collision.
            Vector3 leftStart = new Vector3(-3f, 0f, ForkZ);
            Vector3 leftEnd = new Vector3(-3f - 0.5f * (BrokenEdgeZ - ForkZ), 0f, BrokenEdgeZ);
            Blockout.Deck(collision, "Broken Deck", leftStart, leftEnd, 4f);
            Blockout.Rail(collision, leftEnd + Vector3.left * 2f, leftEnd + Vector3.right * 2f, (leftStart + leftEnd) * 0.5f, "Broken Edge");

            // Right: the village road.
            Blockout.Deck(collision, "Village Road", new Vector3(3f, 0f, ForkZ), VillageRoadEnd, 4f);
        }

        /// <summary>The three spans disagree about where the road went: translucent, two-sided, shadowless, no collision.</summary>
        static void DressBridge(GameObject bridge)
        {
            var spans = new Dictionary<string, Color>
            {
                { "FB_OldSpan", new Color(1f, 0.84f, 0.52f, 0.42f) },
                { "FB_FloodSpan", new Color(0.61f, 0.91f, 0.93f, 0.42f) },
                { "FB_SpiralSpan", new Color(0.84f, 0.63f, 1f, 0.42f) },
            };

            foreach (Renderer renderer in bridge.GetComponentsInChildren<Renderer>(true))
            {
                foreach (KeyValuePair<string, Color> span in spans)
                {
                    if (!renderer.name.StartsWith(span.Key))
                    {
                        continue;
                    }

                    Material material = SpanMaterial(span.Key, span.Value);
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = material;
                    }

                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        static Material SpanMaterial(string name, Color color)
        {
            string path = $"{StreetFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = AwakeningSceneBuilder.TransparentLit(color);
                material.SetFloat("_Cull", 0f);
                material.SetFloat("_EmissionEnabled", 1f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * 0.35f);
                material.name = name;
                ArenaSceneBuilder.EnsureFolder(StreetFolder);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>Duel Street's pear tree, bloom and seal at Z 88: hidden until the death memory shows them.</summary>
        static GameObject[] DeathVision(GameObject street, float z)
        {
            var parts = new List<Object>();
            foreach (Renderer renderer in street.GetComponentsInChildren<Renderer>(true))
            {
                string name = renderer.name;
                bool pear = name.StartsWith("AW_PearTree") || name.StartsWith("AW_PearBloom") || name.StartsWith("AW_PearSeal");
                if (pear && Mathf.Abs(renderer.transform.position.z - z) < 1.5f)
                {
                    parts.Add(renderer.gameObject);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            if (parts.Count == 0)
            {
                Debug.LogWarning("[Echo] Duel Street has no pear tree at Z 88; the death memory shows only the pair.");
            }

            var result = new GameObject[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                result[i] = (GameObject)parts[i];
            }

            return result;
        }

        static GameObject Seam(Transform root, float z, Material memory)
        {
            GameObject seam = ArenaSceneBuilder.CreateBlock($"Memory Seam {z}", root, new Vector3(0f, 1.5f, z), new Vector3(6f, 3f, 0.3f), memory);
            Blockout.ClearStatic(seam);
            seam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return seam;
        }

        static GameObject Disc(string name, Transform parent, Vector3 at, float diameter, Material material)
        {
            GameObject disc = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cylinder, name, parent, material);
            disc.transform.position = new Vector3(at.x, 0.015f + at.y, at.z);
            disc.transform.localScale = new Vector3(diameter, 0.01f, diameter);
            disc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return disc;
        }

        // ---- Memories ---------------------------------------------------------------------------------------------

        /// <summary>Both models under one parent, at the same transform, with the same axis correction.</summary>
        static MemoryReplay BuildMemoryPair(Transform root, Material ivory)
        {
            var pair = new GameObject("Memory Pair");
            pair.transform.SetParent(root, false);
            Transform guard = PlaceMemoryModel(pair.transform, GuardModelPath, "Remembered Guard", ivory);
            Transform assassin = PlaceMemoryModel(pair.transform, AssassinModelPath, "Remembered Assassin",
                AssetDatabase.LoadAssetAtPath<Material>(AssassinMaterialPath));

            var replay = pair.AddComponent<MemoryReplay>();
            var serialized = new SerializedObject(replay);
            serialized.FindProperty("_guard").objectReferenceValue = guard;
            serialized.FindProperty("_assassin").objectReferenceValue = assassin;
            SetArray(serialized.FindProperty("_clips"), LoadClips(MemoriesPath));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return replay;
        }

        static Transform PlaceMemoryModel(Transform parent, string path, string name, Material material)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                return null;
            }

            // Exported facing -Z (Blender's +Y): the same correction for both, on a wrapper the clips never touch.
            var axis = new GameObject(name + " Axis").transform;
            axis.SetParent(parent, false);
            axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
            GameObject instance = InstantiateVisual(model, axis, name, material);

            // A bare Animator (no controller, no root motion) that MemoryReplay drives from its one clock.
            Animator bare = instance.AddComponent<Animator>();
            bare.applyRootMotion = false;
            bare.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return instance.transform;
        }

        /// <summary>An unpacked model with no colliders or animators, every slot one shadowless material.</summary>
        internal static GameObject InstantiateVisual(GameObject model, Transform parent, string name, Material material)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
            {
                Object.DestroyImmediate(animator);
            }

            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    skin.updateWhenOffscreen = true;
                }
            }

            return instance;
        }

        static ParticleSystem Petals(string name, Transform root, Vector3 position, bool stream)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = stream;
            main.duration = 4f;
            main.startLifetime = stream ? 4f : 1.4f;
            main.startSpeed = stream ? 2.4f : 2f;
            main.startSize = 0.12f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.75f), new Color(1f, 0.92f, 0.85f));
            main.gravityModifier = stream ? 0.02f : 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = stream ? 18f : 0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = stream ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = 12f;
            shape.radius = stream ? 0.6f : 0.5f;
            if (stream)
            {
                // Along the village road: right, then north-east.
                go.transform.rotation = Quaternion.LookRotation(new Vector3(0.5f, 0f, 1f));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = PetalMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return particles;
        }

        static Material PetalMaterial()
        {
            const string path = AwakeningSceneBuilder.Folder + "/Materials/Petal.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Petal" };
                material.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        static Text Hint(Transform hud)
        {
            var text = new GameObject("Tutorial Hint", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(hud, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 32;
            text.alignment = TextAnchor.LowerCenter;
            text.color = new Color(1f, 0.97f, 0.9f, 0.92f);
            text.raycastTarget = false;
            text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            var rect = (RectTransform)text.transform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 150f);
            rect.sizeDelta = new Vector2(1200f, 120f);
            text.text = "";
            return text;
        }
    }
}
