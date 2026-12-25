using System.Collections.Generic;
using System.IO;
using Echo.Awakening;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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
            Blockout.Area(-3f, 6.3f, 44f, 50f), // post-combo Heavy Ward sanctuary bay (PT-15)
            Blockout.Area(-7f, 7f, 50f, 62f),   // dodge court
            Blockout.Area(-3f, 3f, 62f, 68f),   // post-dodge Health Orb sanctuary neck
            Blockout.Area(-7f, 7f, 68f, 80f),   // parry court
            Blockout.Area(-3f, 3f, 80f, 84f),   // the death memory plays past here
            Blockout.Area(-6f, 6f, 84f, ForkZ), // the fork
        };

        /// <summary>The broken rubble hurdle across the pursuit street: flanks are blocked so players must jump over it (PT-15).</summary>
        public static readonly Rect Hurdle = Blockout.Area(-1.55f, 1.55f, 27.655f, 28.345f);
        public static readonly Rect HurdleFlankWest = Blockout.Area(-3.05f, -1.55f, 27.55f, 28.45f);
        public static readonly Rect HurdleFlankEast = Blockout.Area(1.55f, 3.05f, 27.55f, 28.45f);

        public const float HurdleHeight = 0.63f;

        /// <summary>Side lookout alcove branching east off the Fractured Bridge road, clear of canopies (PT-16).</summary>
        public static readonly Rect BridgeAlcove = Blockout.Area(7.6f, 12.6f, 103.6f, 107.8f);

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
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = false;
                }

                animator = instance.AddComponent<Animator>();
            }

            var attacker = wrapper.AddComponent<PracticeAttacker>();
            var serialized = new SerializedObject(attacker);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            SetArray(serialized.FindProperty("_clips"), LoadClips(MemoriesPath));
            serialized.FindProperty("_bladeTip").vector3Value = animator != null ? BladeTip(wrapper, "hand_r") : Vector3.zero;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return attacker;
        }

        /// <summary>
        /// The tip of a blade skinned to <paramref name="handName"/>, in that bone's space: of everything that moves only with
        /// the hand, the point farthest from it.
        /// </summary>
        static Vector3 BladeTip(GameObject model, string handName)
        {
            Vector3 tip = Vector3.zero;
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int hand = System.Array.FindIndex(skin.bones, bone => bone != null && bone.name == handName);
                if (hand < 0)
                {
                    continue;
                }

                Vector3[] vertices = skin.sharedMesh.vertices;
                BoneWeight[] weights = skin.sharedMesh.boneWeights;
                Matrix4x4 toHand = skin.sharedMesh.bindposes[hand];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = toHand.MultiplyPoint3x4(vertices[i]);
                    if (weights[i].boneIndex0 == hand && weights[i].weight0 > 0.99f && point.sqrMagnitude > tip.sqrMagnitude)
                    {
                        tip = point;
                    }
                }
            }

            if (tip == Vector3.zero)
            {
                throw new System.InvalidOperationException($"{model.name}: nothing is held by {handName}.");
            }

            return tip;
        }

        /// <summary>Two pairs of gold chevrons with a dark edge, pointing in at the blade between them. The director closes them.</summary>
        static Transform Chevrons(Transform root, int number, Material edge, Material gold)
        {
            Transform cue = new GameObject($"Parry Chevrons {number}").transform;
            cue.SetParent(root, false);
            foreach (int side in new[] { -1, 1 })
            {
                Transform half = new GameObject(side < 0 ? "Left" : "Right").transform;
                half.SetParent(cue, false);
                foreach ((Material material, float width, float depth, int order) in new[] { (edge, 0.2f, 0.01f, 0), (gold, 0.1f, 0f, 1) })
                {
                    for (int i = 0; i < 2; i++)
                    {
                        LineRenderer line = MillToSaltcoastBuilder.Ring("Chevron", half, material);
                        line.transform.localRotation = Quaternion.identity;
                        line.transform.localPosition = new Vector3(side * 0.26f * i, 0f, depth);
                        line.loop = false;
                        line.widthMultiplier = width;
                        line.numCornerVertices = 2;
                        line.numCapVertices = 2;
                        line.sortingOrder = order;
                        line.positionCount = 3;
                        line.SetPositions(new[] { new Vector3(side * 0.22f, 0.28f, 0f), Vector3.zero, new Vector3(side * 0.22f, -0.28f, 0f) });
                    }
                }
            }

            return cue;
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

            GameObject street = AwakeningSceneBuilder.PlaceLayout(DuelStreetPath, DuelStreetRootName);
            CleanDuelStreet(street);
            GameObject bridge = AwakeningSceneBuilder.PlaceLayout(BridgePath, BridgeRootName);
            DressBridge(bridge);
            BuildCollision(root);
            BuildHurdleFlankVisuals(root);
            BuildBridgeDepthAndAlcove(root, joinManager);

            GameObject[] seams =
            {
                Seam(root, config.Combo.SeamZ, memory), Seam(root, config.Dodge.SeamZ, memory), Seam(root, config.Parry.SeamZ, memory),
            };

            // PT-14: Stray brass Replay Seal discs removed from Combo, Dodge, and Parry courts.

            // The three notches sit on the street's chain marks.
            var notches = new Renderer[3];
            for (int i = 0; i < notches.Length; i++)
            {
                Vector3 at = new Vector3(-0.6f + 0.6f * i, 0.06f, 36.68f);
                notches[i] = Disc($"Combo Notch {i + 1}", root, at, 0.4f, memory).GetComponent<Renderer>();
            }

            Material trace = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("TutorialTrace", new Color(1f, 0.82f, 0.88f, 0.45f));
            Material traceEdge = ArenaSceneBuilder.LoadOrCreateTransparentMaterial("TutorialTraceEdge", new Color(0.72f, 0.1f, 0.3f, 0.9f));
            Material glint = ArenaSceneBuilder.ParryGlintMaterial();
            Material cueEdge = ArenaSceneBuilder.GlowMaterial("ParryCueEdge", new Color(1f, 0.6f, 0.3f), 0.75f);
            cueEdge.SetFloat("_Shade", 0.1f);
            var traces = new Transform[2];
            var chevrons = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                traces[i] = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, $"Dodge Trace {i + 1}", root, trace).transform;
                // Its sides and its end are drawn, so the safe ground beside it is plain on any paving.
                foreach ((Vector3 at, Vector3 size) in new[]
                {
                    (new Vector3(-0.5f, 0.2f, 0f), new Vector3(0.04f, 1f, 1f)), (new Vector3(0.5f, 0.2f, 0f), new Vector3(0.04f, 1f, 1f)),
                    (new Vector3(0f, 0.2f, 0.5f), new Vector3(1.04f, 1f, 0.015f)),
                })
                {
                    Transform side = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Edge", traces[i], traceEdge).transform;
                    side.localPosition = at;
                    side.localScale = size;
                }

                foreach (Renderer part in traces[i].GetComponentsInChildren<Renderer>())
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }

                chevrons[i] = Chevrons(root, i + 1, cueEdge, glint);
                traces[i].gameObject.SetActive(false);
                chevrons[i].gameObject.SetActive(false);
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
            SetArray(serialized.FindProperty("_parryChevrons"), chevrons);
            serialized.FindProperty("_glintMaterial").objectReferenceValue = glint;
            SetArray(serialized.FindProperty("_deathVision"), vision);
            serialized.FindProperty("_petalStream").objectReferenceValue = stream;
            serialized.FindProperty("_petalBurst").objectReferenceValue = burst;
            serialized.FindProperty("_hint").objectReferenceValue = WarFrontSceneBuilder.CreateCaption(hud.transform, "Tutorial Hint", 0f, 150f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            WireExpandedTrialPrefabs(director.transform);

            var skipSceneryCollision = new HashSet<GameObject>(vision);
            GameObject[] villageScenery = VillageOrchardBuilder.Build(assets, joinManager, hud, root, skipSceneryCollision);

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

            // Solid props from the art (the death memory's tree only appears for a moment, so it stays ghostly;
            // enterable village houses use BuildVillageCollision's open-door perimeter rails).
            var solidRoots = new List<GameObject>(openingScenery) { street, bridge };
            solidRoots.AddRange(villageScenery);
            int solid = SceneryCollision.Add(solidRoots, skipSceneryCollision);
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

            // PT-15: Sync fast-lunge dodge, 3-in-a-row streaks, non-lethal dodge damage, and 5s death memory fade.
            if (config.DodgeRequiredStreak != fresh.DodgeRequiredStreak
                || config.ParryRequiredStreak != fresh.ParryRequiredStreak
                || !Mathf.Approximately(config.DodgeDamage, fresh.DodgeDamage)
                || !Mathf.Approximately(config.DodgeStrikeDelay, fresh.DodgeStrikeDelay)
                || !Mathf.Approximately(config.DodgeLaneHalfWidth, fresh.DodgeLaneHalfWidth)
                || !Mathf.Approximately(config.DodgeAimTime, fresh.DodgeAimTime)
                || !Mathf.Approximately(config.DodgeCooldown, fresh.DodgeCooldown)
                || !Mathf.Approximately(config.ParryWindup, fresh.ParryWindup)
                || !Mathf.Approximately(config.ParryCooldown, fresh.ParryCooldown)
                || !Mathf.Approximately(config.DeathFadeDuration, fresh.DeathFadeDuration))
            {
                config.DodgeRequiredStreak = fresh.DodgeRequiredStreak;
                config.DodgeDamage = fresh.DodgeDamage;
                config.DodgeAimTime = fresh.DodgeAimTime;
                config.DodgeStrikeDelay = fresh.DodgeStrikeDelay;
                config.DodgeLaneHalfWidth = fresh.DodgeLaneHalfWidth;
                config.DodgeOvershoot = fresh.DodgeOvershoot;
                config.DodgeCooldown = fresh.DodgeCooldown;
                config.ParryRequiredStreak = fresh.ParryRequiredStreak;
                config.ParryWindup = fresh.ParryWindup;
                config.ParryCooldown = fresh.ParryCooldown;
                config.DeathFadeDuration = fresh.DeathFadeDuration;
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
            // PT-15: Block walking around the jump hurdle on both sides so players must jump over it.
            Blockout.Solid(collision, "Hurdle Flank West", HurdleFlankWest, 2.4f);
            Blockout.Solid(collision, "Hurdle Flank East", HurdleFlankEast, 2.4f);

            // Left: the last intact stones, then nothing. The ghost spans have no collision.
            Vector3 leftStart = new Vector3(-3f, 0f, ForkZ);
            Vector3 leftEnd = new Vector3(-3f - 0.5f * (BrokenEdgeZ - ForkZ), 0f, BrokenEdgeZ);
            Blockout.Deck(collision, "Broken Deck", leftStart, leftEnd, 4f);
            Blockout.Rail(collision, leftEnd + Vector3.left * 2f, leftEnd + Vector3.right * 2f, (leftStart + leftEnd) * 0.5f, "Broken Edge");

            // Right: the village road with an open east doorway into the Fractured Bridge side lookout alcove (PT-16).
            Vector3 roadStart = new Vector3(3f, 0f, ForkZ);
            Vector3 roadEnd = VillageRoadEnd;
            Vector3 along = roadEnd - roadStart;
            float length = along.magnitude;
            Vector3 direction = along / length;
            float width = 4f * Mathf.Abs(direction.z);
            Vector3 middle = (roadStart + roadEnd) * 0.5f;
            Blockout.Box(collision, "Village Road Floor", middle + Vector3.down * 0.2f,
                new Vector3(width, 0.4f, length + 2f), Quaternion.LookRotation(direction));
            Vector3 half = Vector3.right * 2f;
            Blockout.Rail(collision, roadStart - half, roadEnd - half, middle, "Village Road Rail West", flush: true);
            Vector3 eastA = roadStart + half;
            Vector3 eastB = roadEnd + half;
            Vector3 alcoveSouth = Vector3.Lerp(eastA, eastB, 0.20f);
            Vector3 alcoveNorth = Vector3.Lerp(eastA, eastB, 0.38f);
            Blockout.Rail(collision, eastA, alcoveSouth, middle, "Village Road Rail East South", flush: true);
            Blockout.Rail(collision, alcoveNorth, eastB, middle, "Village Road Rail East North", flush: true);

            // Bridge side alcove floor and perimeter safety rails.
            Blockout.Floor(collision, BridgeAlcove, "Bridge Alcove Floor");
            Vector3 alcoveCenter = new Vector3(BridgeAlcove.center.x, 0f, BridgeAlcove.center.y);
            Blockout.Rail(collision, new Vector3(alcoveSouth.x, 0f, BridgeAlcove.yMin), new Vector3(BridgeAlcove.xMax, 0f, BridgeAlcove.yMin), alcoveCenter, "Bridge Alcove South");
            Blockout.Rail(collision, new Vector3(alcoveNorth.x, 0f, BridgeAlcove.yMax), new Vector3(BridgeAlcove.xMax, 0f, BridgeAlcove.yMax), alcoveCenter, "Bridge Alcove North");
            Blockout.Rail(collision, new Vector3(BridgeAlcove.xMax, 0f, BridgeAlcove.yMin), new Vector3(BridgeAlcove.xMax, 0f, BridgeAlcove.yMax), alcoveCenter, "Bridge Alcove East");
        }

        /// <summary>PT-14 &amp; PT-15: Removes collisionless AX_Breach bricks cluttering the Death court and clears the
        /// east-side AX_MemoryFacade frame blocking entry into the Post-Combo East Sanctuary Bay.</summary>
        static void CleanDuelStreet(GameObject street)
        {
            if (street == null)
            {
                return;
            }

            var remove = new List<GameObject>();
            foreach (Transform t in street.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("AX_Breach"))
                {
                    remove.Add(t.gameObject);
                    continue;
                }

                if (t.name.StartsWith("AX_MemoryFacade"))
                {
                    Renderer r = t.GetComponent<Renderer>();
                    if (r != null && r.bounds.center.x > 2.0f && r.bounds.center.z >= 44.0f && r.bounds.center.z <= 50.5f)
                    {
                        remove.Add(t.gameObject);
                    }
                }
            }

            foreach (GameObject go in remove)
            {
                Object.DestroyImmediate(go);
            }

            Debug.Log($"[Echo] Removed {remove.Count} collisionless AX_Breach / bay-blocking facade pieces from Duel Street.");
        }

        /// <summary>Pre-creates ExpandedMechanicsTrials on TutorialDirector wired with sculpted Blender 4.2 FBX prefabs.</summary>
        static void WireExpandedTrialPrefabs(Transform directorTransform)
        {
            var host = new GameObject(ExpandedMechanicsTrials.RootObjectName);
            host.transform.SetParent(directorTransform, false);
            var trials = host.AddComponent<ExpandedMechanicsTrials>();
            var so = new SerializedObject(trials);
            GameObject Load(string module) => AssetDatabase.LoadAssetAtPath<GameObject>($"{SculptedEarlyLandBuilder.AwFolder}/{module}.fbx");
            so.FindProperty("_wardBodyPrefab").objectReferenceValue = Load("AW_PracticeWard");
            so.FindProperty("_wardShieldPrefab").objectReferenceValue = Load("AW_PracticeWardShield");
            so.FindProperty("_bellFramePrefab").objectReferenceValue = Load("AW_ResonanceBellFrame");
            so.FindProperty("_bellBodyPrefab").objectReferenceValue = Load("AW_ResonanceBellBody");
            so.FindProperty("_plungeMedallionPrefab").objectReferenceValue = Load("AW_PlungeMedallion");
            so.FindProperty("_plungeCorePrefab").objectReferenceValue = Load("AW_PlungeCore");
            so.FindProperty("_chimeArchPrefab").objectReferenceValue = Load("AW_ChimeArch");
            so.FindProperty("_chimePendantPrefab").objectReferenceValue = Load("AW_ChimePendant");
            so.FindProperty("_pedestalPrefab").objectReferenceValue = Load("AW_SanctuaryPedestal");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sculpted Blender 4.2 weathered mossy limestone piers flanking the jump hurdle + Post-Combo bay stonework.</summary>
        static void BuildHurdleFlankVisuals(Transform root)
        {
            var masonry = new GameObject("Hurdle & Bay Masonry").transform;
            masonry.SetParent(root, false);
            foreach (string module in new[] { "AW_HurdleFlanks", "AW_TrialBays" })
            {
                GameObject placed = MillToSaltcoastBuilder.Place(module, masonry, Vector3.zero, 0f, SculptedEarlyLandBuilder.AwFolder);
                if (placed == null)
                {
                    continue;
                }

                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.gameObject.isStatic = true;
                }
            }
        }

        /// <summary>
        /// PT-16: Places Blender 4.2 sculpted Fractured Bridge cliff strata, broken arch ribs, east lookout terrace,
        /// lush chasm foliage, warm lantern, and a real interactive BridgeRelicPickup (+30 EXP + Flask pickup).
        /// </summary>
        static void BuildBridgeDepthAndAlcove(Transform root, PlayerJoinManager joinManager)
        {
            var dressing = new GameObject("Bridge Depth & Alcove").transform;
            dressing.SetParent(root, false);

            foreach (string module in new[] { "AW_BridgeTerrace", "AW_BridgeTerracePlants" })
            {
                GameObject placed = MillToSaltcoastBuilder.Place(module, dressing, Vector3.zero, 0f, SculptedEarlyLandBuilder.AwFolder);
                if (placed == null)
                {
                    continue;
                }

                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.gameObject.isStatic = true;
                }
            }

            // Real interactive Echo Relic reward resting on the carved stone reliquary plinth (11.35, 0, 105.7).
            Vector3 shrinePos = new Vector3(11.35f, 0f, 105.7f);
            var relicHost = new GameObject("Bridge Lookout Relic");
            relicHost.transform.SetParent(dressing, false);
            relicHost.transform.position = shrinePos;

            Material memory = AwakeningSceneBuilder.MemoryMaterial();
            GameObject visual = MillToSaltcoastBuilder.Place("MH_Shard", relicHost.transform, shrinePos + new Vector3(0f, 1.15f, 0f), 0f, MillToSaltcoastBuilder.MillFolder);
            if (visual == null)
            {
                visual = ArenaSceneBuilder.CreateVisual(PrimitiveType.Cube, "Relic Crystal", relicHost.transform, memory);
                visual.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                visual.transform.localScale = new Vector3(0.38f, 0.58f, 0.38f);
            }
            else
            {
                visual.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                visual.transform.localScale = Vector3.one * 1.45f;
            }

            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            var pickup = relicHost.AddComponent<BridgeRelicPickup>();
            var pickupSo = new SerializedObject(pickup);
            pickupSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
            pickupSo.FindProperty("_visual").objectReferenceValue = visual.transform;
            pickupSo.ApplyModifiedPropertiesWithoutUndo();

            var lampGo = new GameObject("Bridge Alcove Lantern");
            lampGo.transform.SetParent(dressing, false);
            lampGo.transform.position = shrinePos + new Vector3(-0.3f, 1.55f, 0f);
            var lamp = lampGo.AddComponent<SmallLight>();
            var so = new SerializedObject(lamp);
            so.FindProperty("_color").colorValue = new Color(1.45f, 0.96f, 0.55f);
            so.FindProperty("_reach").floatValue = 8.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The three spans disagree about where the road went: translucent, two-sided, shadowless, no collision. Also strips floating FB_ValleyHouse props (PT-14) and awkward chasm-clipping canopies (PT-16).</summary>
        static void DressBridge(GameObject bridge)
        {
            var removeProps = new List<GameObject>();
            foreach (Transform t in bridge.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("FB_ValleyHouse"))
                {
                    removeProps.Add(t.gameObject);
                }
                else if (t.name.StartsWith("FB_MarketCanopy") && t.TryGetComponent(out Renderer cr) && cr.bounds.center.z < 112.5f)
                {
                    // Remove market canopy overhanging the east bridge lookout chasm (PT-16).
                    removeProps.Add(t.gameObject);
                }
            }

            foreach (GameObject prop in removeProps)
            {
                Object.DestroyImmediate(prop);
            }

            Debug.Log($"[Echo] Removed {removeProps.Count} floating FB_ValleyHouse / overhanging canopy meshes from Fractured Bridge.");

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
        internal static MemoryReplay BuildMemoryPair(Transform root, Material ivory)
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
            // Hidden in EditMode so the opening plaza is clear; MemoryReplay.Awake() caches and controls all renderers.
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = false;
            }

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
    }
}
