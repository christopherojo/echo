using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Awakening;
using Echo.Capital;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// Adds the lessons to the Awakening scene, from the first gate to the stone bridge (docs/gameplay/opening/CLAUDE_TUTORIAL.md):
    /// the hurdle, the remembered guard and assassin (today's guard and the hooded one of the comics, in the takes of
    /// Art/Blender/OpeningCast and Claude/LostBattle), the seams in the gates
    /// between the gardens and the <see cref="TutorialDirector"/>. The ground itself is
    /// <see cref="AwakeningSceneBuilder"/>'s. What stands in the way and teaches is
    /// <see cref="LessonBuilder"/>, the road on to the Forgotten Village and Orchard Crossing is
    /// <see cref="VillageOrchardBuilder"/>. Called by
    /// <see cref="AwakeningSceneBuilder"/>; existing config is kept. The memory models are copied into their own folder,
    /// so the player's character pipeline is untouched.
    /// </summary>
    public static class TutorialStretchBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/Tutorial.asset";
        public const string MemoriesFolder = "Assets/Echo/Art/Characters/Memories";
        public const string MemoriesPath = MemoriesFolder + "/TutorialMemories.fbx";
        public const string LostBattlePath = MemoriesFolder + "/LostBattle.fbx";
        public const string DodgeLessonPath = MemoriesFolder + "/DodgeLesson.fbx";
        public const string GuardModelPath = MemoriesFolder + "/MemoryGuardModel.fbx";
        public const string AssassinModelPath = MemoriesFolder + "/MemoryAssassinModel.fbx";
        public const string AssassinMaterialPath = MemoriesFolder + "/MemoryAssassin.mat";
        public const string RootName = "Tutorial Stretch";

        public const string StreetFolder = "Assets/Echo/Art/Environments/FracturedBridge";
        public const string DuelStreetPath = StreetFolder + "/DuelStreet.fbx";
        /// <summary>The old street and bridge are not in the scene any more; <see cref="AwakeningW9Capture"/> still asks for them.</summary>
        public const string DuelStreetRootName = "Duel Street";
        public const string BridgeRootName = "Fractured Bridge";

        const string MemoriesSource = "Art/Blender/OpeningCast/Tutorial/FBX/TutorialMemories.fbx";
        const string LostBattleSource = "Art/Blender/Claude/LostBattle/FBX/LostBattle.fbx";
        const string DodgeLessonSource = "Art/Blender/Claude/DodgeLesson/FBX/DodgeLesson.fbx";
        const string GuardSource = "Art/Blender/Claude/EchoGuard/EchoGuard.fbx";
        const string AssassinSource = "Art/Blender/Claude/RememberedFigures/FBX/Assassin.fbx";
        const string DuelStreetSource = "Art/Blender/FracturedBridge/DuelStreet.fbx";

        /// <summary>The dying memory's pear tree on the old street; the two fight in front of it, clear of its roots.</summary>
        const float DeathTreeZ = 88f;

        /// <summary>Where the stone bridge to the village begins.</summary>
        public const float ForkZ = 100f;

        /// <summary>Where the village road meets the village.</summary>
        public static readonly Vector3 VillageRoadEnd = new Vector3(13f, 0f, 120f);

        /// <summary>The broken rubble hurdle across the road: both flanks are shut, so players must jump over it (PT-15).</summary>
        public static readonly Rect Hurdle = Blockout.Area(-1.55f, 1.55f, 27.655f, 28.345f);
        public static readonly Rect HurdleFlankWest = Blockout.Area(-3.6f, -1.55f, 27.55f, 28.45f);
        public static readonly Rect HurdleFlankEast = Blockout.Area(1.55f, 4.1f, 27.55f, 28.45f);

        public const float HurdleHeight = 0.63f;

        /// <summary>In the round refuge on the east side of the bridge.</summary>
        static readonly Vector3 Relic = new Vector3(11.35f, 0f, 105.7f);

        /// <summary>Imports the memories and the dead pear tree before the scene is created (NewScene unloads unused assets).</summary>
        public static void ImportAssets()
        {
            ImportModel(GuardSource, GuardModelPath);
            ImportModel(AssassinSource, AssassinModelPath);
            ImportMemories();
            AwakeningSceneBuilder.ImportLayout(DuelStreetSource, DuelStreetPath);
            AssassinMaterial();
            LessonBuilder.ImportAssets();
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
            foreach ((string source, string path) in new[] { (MemoriesSource, MemoriesPath), (LostBattleSource, LostBattlePath), (DodgeLessonSource, DodgeLessonPath) })
            {
                if (CopyIfChanged(source, path))
                {
                    ImportClips(path, loop: false);
                }
            }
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

        /// <summary>The three petals over the remembered guard in the combo memory (built at runtime).</summary>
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
            Material ivory, GameObject houses)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<TutorialConfig>(ConfigPath);
            MatchConfigToLayout(config);
            Transform root = new GameObject(RootName).transform;

            BuildHurdle(root);
            BuildRelic(root, joinManager);

            GameObject[] seams =
            {
                Seam(root, config.Combo), Seam(root, config.Dodge), Seam(root, config.Parry),
            };

            // PT-14: Stray brass Replay Seal discs removed from Combo, Dodge, and Parry courts.

            Material glint = ArenaSceneBuilder.ParryGlintMaterial();
            MemoryReplay replay = BuildMemoryPair(root, GuardMaterial());
            GameObject[] vision = DeathVision(root);
            ParticleSystem stream = Petals("Petal Stream", root, new Vector3(-1.4f, 3.9f, 87.3f), true);
            ParticleSystem burst = Petals("Petal Burst", root, Vector3.zero, false);

            var director = new GameObject("Tutorial Director").AddComponent<TutorialDirector>();
            director.transform.SetParent(root, false);
            var serialized = new SerializedObject(director);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_opening").objectReferenceValue = opening;
            serialized.FindProperty("_replay").objectReferenceValue = replay;
            SetArray(serialized.FindProperty("_seams"), seams);
            serialized.FindProperty("_demoDots").objectReferenceValue = CreateDemoDots(root);
            SetArray(serialized.FindProperty("_attackers"), new Object[] { CreatePracticeAttacker(root, 1), CreatePracticeAttacker(root, 2) });
            serialized.FindProperty("_glintMaterial").objectReferenceValue = glint;
            SetArray(serialized.FindProperty("_deathVision"), vision);
            serialized.FindProperty("_petalStream").objectReferenceValue = stream;
            serialized.FindProperty("_petalBurst").objectReferenceValue = burst;
            serialized.FindProperty("_closeLook").objectReferenceValue = CloseLook(root, joinManager);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            LessonBuilder.Build(director.transform, config, joinManager, glint);
            BuildFirstUpgrade(root, config, joinManager, director);

            GameObject mill = VillageOrchardBuilder.Build(assets, joinManager, hud, root, houses);

            // The mill's wheel and trees have no boxes of their own among the land's.
            int solid = SceneryCollision.Add(new[] { mill });
            Debug.Log($"[Echo] Scenery collision on {solid} pieces.");

            FadeOccluders(joinManager, new List<Object> { houses.transform, mill.transform });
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
        /// Seams, memories and checkpoints follow the land (Art/Blender/Claude/AwakeningLand/WIRING.md). Updates a config made
        /// for an earlier one.
        /// </summary>
        static void MatchConfigToLayout(TutorialConfig config)
        {
            var fresh = ScriptableObject.CreateInstance<TutorialConfig>();
            bool changed = false;
            foreach (Lesson lesson in (Lesson[])System.Enum.GetValues(typeof(Lesson)))
            {
                LessonSettings current = config.Settings(lesson);
                LessonSettings wanted = fresh.Settings(lesson);
                if (current.SeamX != wanted.SeamX || current.SeamZ != wanted.SeamZ || current.Origin != wanted.Origin || current.Yaw != wanted.Yaw
                    || current.FollowsGround != wanted.FollowsGround || current.Take != wanted.Take || current.PracticeZ != wanted.PracticeZ)
                {
                    current.Take = wanted.Take;
                    current.SeamX = wanted.SeamX;
                    current.SeamZ = wanted.SeamZ;
                    current.Origin = wanted.Origin;
                    current.Yaw = wanted.Yaw;
                    current.FollowsGround = wanted.FollowsGround;
                    current.PracticeZ = wanted.PracticeZ;
                    changed = true;
                }
            }

            if (!System.Linq.Enumerable.SequenceEqual(config.Checkpoints, fresh.Checkpoints))
            {
                config.Checkpoints = fresh.Checkpoints;
                changed = true;
            }

            if (!System.Linq.Enumerable.SequenceEqual(config.DeathContacts, fresh.DeathContacts) || !config.DeathBlow.Equals(fresh.DeathBlow))
            {
                config.DeathContacts = fresh.DeathContacts;
                config.DeathBlow = fresh.DeathBlow;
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
                Debug.Log("[Echo] Tutorial config moved to the land (seams, memories, checkpoints).");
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

        /// <summary>What one has to jump over, between two sculpted piers that shut the road beside it.</summary>
        static void BuildHurdle(Transform root)
        {
            Transform hurdle = new GameObject("Hurdle").transform;
            hurdle.SetParent(root, false);
            Blockout.Solid(hurdle, "Hurdle", Hurdle, HurdleHeight);
            Blockout.Solid(hurdle, "Hurdle Flank West", HurdleFlankWest, 2.4f);
            Blockout.Solid(hurdle, "Hurdle Flank East", HurdleFlankEast, 2.4f);
            MillToSaltcoastBuilder.Place("AW_HurdleFlanks", hurdle, Vector3.zero, 0f, SculptedEarlyLandBuilder.AwFolder);

            // The piers were made for a narrower road (they end 3.1 m out). A second pair, wider and a little lower, stands in the
            // first and reaches the hedges, so that nothing is shut that looks open.
            const float shallower = 0.92f;
            GameObject outer = MillToSaltcoastBuilder.Place("AW_HurdleFlanks", hurdle, new Vector3(0f, 0f, Hurdle.center.y * (1f - shallower)), 0f, SculptedEarlyLandBuilder.AwFolder);
            outer.transform.localScale = Vector3.Scale(outer.transform.localScale, new Vector3(1.31f, 0.94f, shallower));
            foreach (Renderer renderer in hurdle.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.isStatic = true;
            }
        }

        /// <summary>PT-16: a real reward on the plinth in the bridge's refuge (<see cref="BridgeRelicPickup"/>), and the light over it.</summary>
        static void BuildRelic(Transform root, PlayerJoinManager joinManager)
        {
            var dressing = new GameObject("Bridge Refuge").transform;
            dressing.SetParent(root, false);
            Blockout.Box(dressing, "Relic Plinth", Relic + Vector3.up * 0.36f, new Vector3(1.1f, 0.72f, 1.1f), Quaternion.identity);

            var relicHost = new GameObject("Bridge Lookout Relic");
            relicHost.transform.SetParent(dressing, false);
            relicHost.transform.position = Relic;

            // It used to be the hare's piece of the crown. What it gives is a flask, so that is what stands there.
            Transform visual = FlaskModel(relicHost.transform, Relic + Vector3.up * 0.72f);

            var pickup = relicHost.AddComponent<BridgeRelicPickup>();
            var pickupSo = new SerializedObject(pickup);
            pickupSo.FindProperty("_joinManager").objectReferenceValue = joinManager;
            pickupSo.FindProperty("_visual").objectReferenceValue = visual;
            pickupSo.ApplyModifiedPropertiesWithoutUndo();

            var lampGo = new GameObject("Bridge Alcove Lantern");
            lampGo.transform.SetParent(dressing, false);
            lampGo.transform.position = Relic + new Vector3(-0.3f, 1.55f, 0f);
            var lamp = lampGo.AddComponent<SmallLight>();
            var so = new SerializedObject(lamp);
            so.FindProperty("_color").colorValue = new Color(1.45f, 0.96f, 0.55f);
            so.FindProperty("_reach").floatValue = 8.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A round flask with a cork, two thirds full of the golden drink, as in the players' corner of the screen. Its foot is at <paramref name="at"/>.</summary>
        static Transform FlaskModel(Transform parent, Vector3 at)
        {
            Transform flask = new GameObject("Flask").transform;
            flask.SetParent(parent, false);
            flask.position = at;
            flask.localScale = Vector3.one * 0.8f;
            var cork = new Color(0.62f, 0.42f, 0.24f);
            var cord = new Color(0.78f, 0.3f, 0.26f);
            var rim = new Color(0.9f, 0.95f, 1f);
            Material painted = ArenaSceneBuilder.DebrisMaterial();
            Turned("Drink", flask, ArenaSceneBuilder.GlowMaterial("FlaskDrink", new Color(1f, 0.72f, 0.24f), 1f), Color.white,
                (0f, 0.05f), (0.13f, 0.055f), (0.225f, 0.12f), (0.262f, 0.22f), (0.262f, 0.3f), (0.238f, 0.38f), (0f, 0.385f));
            MeshRenderer glass = Turned("Glass", flask, ArenaSceneBuilder.GlowMaterial("FlaskGlass", new Color(0.82f, 0.93f, 1f), 0.26f), Color.white,
                (0f, 0f), (0.16f, 0.005f), (0.265f, 0.09f), (0.305f, 0.21f), (0.3f, 0.32f), (0.24f, 0.43f), (0.13f, 0.51f), (0.095f, 0.58f), (0.095f, 0.72f));
            glass.sortingOrder = 1; // over the drink in it
            Turned("Rim", flask, painted, rim, (0.095f, 0.69f), (0.135f, 0.7f), (0.135f, 0.745f), (0.09f, 0.755f));
            Turned("Cord", flask, painted, cord, (0.1f, 0.565f), (0.128f, 0.575f), (0.128f, 0.62f), (0.1f, 0.63f));
            Turned("Cork", flask, painted, cork, (0.085f, 0.73f), (0.09f, 0.76f), (0.1f, 0.84f), (0.085f, 0.86f), (0f, 0.865f));
            return flask;
        }

        /// <summary>Something turned on a lathe: how wide it is (m) at which height, from the foot up.</summary>
        static MeshRenderer Turned(string name, Transform parent, Material material, Color color, params (float Wide, float High)[] profile)
        {
            const int sides = 20;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach ((float wide, float high) in profile)
            {
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * wide, high, Mathf.Sin(angle) * wide));
                }
            }

            for (int ring = 0; ring + 1 < profile.Length; ring++)
            {
                for (int i = 0; i < sides; i++)
                {
                    int low = ring * (sides + 1) + i, up = low + sides + 1;
                    triangles.AddRange(new[] { low, up, low + 1, low + 1, up, up + 1 });
                }
            }

            string path = $"{LessonBuilder.Folder}/TL_Flask{name}.asset";
            ArenaSceneBuilder.EnsureFolder(LessonBuilder.Folder);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            mesh = isNew ? new Mesh() : mesh;
            mesh.Clear();
            mesh.name = "TL_Flask" + name;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetColors(Enumerable.Repeat(color, vertices.Count).ToList());
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = part.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return look;
        }

        /// <summary>The pear tree, its bloom and the seal under it (from the old Duel Street, Z 88): hidden until the death memory shows them.</summary>
        static GameObject[] DeathVision(Transform root)
        {
            GameObject street = AwakeningSceneBuilder.PlaceLayout(DuelStreetPath, "Duel Street");
            PrefabUtility.UnpackPrefabInstance(street, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform vision = new GameObject("Death Vision").transform;
            vision.SetParent(root, false);
            var parts = new List<GameObject>();
            foreach (Renderer renderer in street.GetComponentsInChildren<Renderer>(true))
            {
                string name = renderer.name;
                bool pear = name.StartsWith("AW_PearTree") || name.StartsWith("AW_PearBloom") || name.StartsWith("AW_PearSeal");
                if (pear && Mathf.Abs(renderer.transform.position.z - DeathTreeZ) < 1.5f)
                {
                    parts.Add(renderer.gameObject);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            foreach (GameObject part in parts)
            {
                part.transform.SetParent(vision, true);
            }

            Object.DestroyImmediate(street);
            if (parts.Count == 0)
            {
                Debug.LogWarning("[Echo] Duel Street has no pear tree at Z 88; the death memory shows only the pair.");
            }

            return parts.ToArray();
        }

        /// <summary>The camera that shows the end of the lost battle from near by. Whoever walks on for a moment has their own view back.</summary>
        static CapitalLook CloseLook(Transform root, PlayerJoinManager joinManager)
        {
            var look = new GameObject("Close Look").AddComponent<CinemachineCamera>().gameObject.AddComponent<CapitalLook>();
            look.transform.SetParent(root, false);
            var eye = look.GetComponent<CinemachineCamera>();
            LensSettings lens = eye.Lens;
            lens.FarClipPlane = 1200f; // as far as the game's own camera
            eye.Lens = lens;
            FenlightSceneBuilder.Set(look, ("_joinManager", joinManager), ("_walkEnds", 0.8f));
            return look;
        }

        /// <summary>Mist across the way into the orchard, until everybody has used their first upgrade (N323). The orchard's own gate comes in the same place when the fight begins.</summary>
        static void BuildFirstUpgrade(Transform root, TutorialConfig config, PlayerJoinManager joinManager, TutorialDirector director)
        {
            var lesson = new GameObject("First Upgrade").AddComponent<FirstUpgrade>();
            lesson.transform.SetParent(root, false);
            Vector3 way = VillageOrchardBuilder.WayIn;
            FenlightSceneBuilder.Set(lesson,
                ("_config", config),
                ("_joinManager", joinManager),
                ("_director", director),
                ("_trials", director.GetComponentInChildren<ExpandedMechanicsTrials>()),
                ("_gate", MistGateBuilder.Build("Upgrade Gate", lesson.transform, new Vector3(way.x, 0f, way.y), way.z)));
        }

        static GameObject Seam(Transform root, LessonSettings lesson) =>
            MistGateBuilder.Build($"Memory Seam {lesson.SeamZ}", root, new Vector3(lesson.SeamX, 0f, lesson.SeamZ), 6f, deep: 0.3f);

        // ---- Memories ---------------------------------------------------------------------------------------------

        /// <summary>The past guard: warm gold, shaded like the players' own, brown toward his edges, to be seen on pale stone.</summary>
        static Material GuardMaterial()
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial("MemoryGuard", "Echo/Remembered", MemoriesFolder);
            material.SetColor("_Deep", new Color(0.62f, 0.23f, 0.04f));
            material.SetColor("_Bright", new Color(1f, 0.72f, 0.24f));
            material.SetColor("_Rim", new Color(0.3f, 0.12f, 0.07f));
            material.SetFloat("_RimStrength", 0.6f);
            material.SetVector("_Tone", new Vector4(0.03f, 0.36f));
            material.SetFloat("_Alpha", 0.95f);
            return material;
        }

        /// <summary>The one in the hood: night blue and nearly solid, with pale violet light along the edges to be seen in the dark.</summary>
        static Material AssassinMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssassinMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Echo/Remembered")) { name = "MemoryAssassin" };
                AssetDatabase.CreateAsset(material, AssassinMaterialPath);
            }

            material.shader = Shader.Find("Echo/Remembered");
            material.renderQueue = -1;
            material.SetColor("_Deep", new Color(0.045f, 0.035f, 0.1f));
            material.SetColor("_Bright", new Color(0.3f, 0.25f, 0.5f));
            material.SetColor("_Rim", new Color(0.62f, 0.5f, 0.95f));
            material.SetFloat("_RimStrength", 0.55f);
            material.SetVector("_Tone", new Vector4(0.15f, 0.9f)); // painted much lighter than the guard is
            material.SetFloat("_Alpha", 0.95f);
            material.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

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
            var clips = new List<Object>(LoadClips(MemoriesPath));
            clips.AddRange(LoadClips(LostBattlePath));
            clips.AddRange(LoadClips(DodgeLessonPath));
            SetArray(serialized.FindProperty("_clips"), clips);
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

        /// <summary>An unpacked model with no colliders or animators, every slot one material. Only <see cref="Remembered"/> people have a shadow.</summary>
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
                renderer.shadowCastingMode = Remembered(material) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    skin.updateWhenOffscreen = true;
                }
            }

            return instance;
        }

        /// <summary>Drawn like somebody who stands there: then a shadow belongs to them, a light one (Echo/Remembered).</summary>
        internal static bool Remembered(Material material) => material != null && material.shader.name == "Echo/Remembered";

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
            main.startSpeed = stream ? new ParticleSystem.MinMaxCurve(1f, 2.4f) : 2f;
            main.startSize = stream ? new ParticleSystem.MinMaxCurve(0.13f, 0.22f) : 0.12f;
            main.startColor = stream ? new ParticleSystem.MinMaxGradient(new Color(0.94f, 0.3f, 0.5f), new Color(1f, 0.6f, 0.72f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.75f), new Color(1f, 0.92f, 0.85f));
            main.gravityModifier = stream ? 0.02f : 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = stream ? 32f : 0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = stream ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            shape.angle = 12f;
            shape.radius = stream ? 1.1f : 0.5f;
            if (stream)
            {
                // Out of the remembered tree's crown, over the two and down.
                go.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, -0.3f, -0.4f));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = PetalMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return particles;
        }

        internal static Material PetalMaterial()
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
