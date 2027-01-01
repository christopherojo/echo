using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Drum Captain onto the Muster Ground, with her lost company and her drum by itself. The model and its takes are
    /// Art/Blender/Claude/DrumCaptain, the sounds Art/Audio/Claude/make_drum.py and make_bosses.py.
    /// </summary>
    static class DrumCaptainBuilder
    {
        const string Source = "Art/Blender/Claude/DrumCaptain";
        const string Name = "DrumCaptain", DrumName = "WarDrum";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";
        const string SoundFolder = "Assets/Echo/Audio/DrumCaptain";
        const string SoldierFolder = "Assets/Echo/Art/Characters/Enemies/Wayguard";
        internal const string ConfigPath = "Assets/Echo/Config/DrumCaptain.asset";
        internal const string SoundsPath = "Assets/Echo/Config/DrumCaptainSounds.asset";

        /// <summary>The model is drawn at a person's height.</summary>
        const float Scale = 1.6f, SoldierScale = 1.12f;

        /// <summary>From the fist to the middle of a beater's head in the model at rest: down and ahead (m).</summary>
        static readonly Vector3 BeaterHead = new Vector3(0f, -0.01f, 0.45f);

        static void ImportRigged(string name, Dictionary<string, Material> materials)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
        }

        internal static void Import()
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            ImportRigged(Name, materials);
            CharacterBuilder.CopyModel(Source, Folder, DrumName);
            HighmarchFoeBuilder.ImportShape((ModelImporter)AssetImporter.GetAtPath($"{Folder}/{DrumName}.fbx"), materials);
        }

        static DrumSounds Sounds()
        {
            var sounds = ArenaSceneBuilder.LoadOrCreateAsset<DrumSounds>(SoundsPath);
            sounds.Voices = Array.ConvertAll((DrumSound[])Enum.GetValues(typeof(DrumSound)), which => new DrumSounds.Voice
            {
                Sound = which,
                Takes = Directory.GetFiles(SoundFolder, $"Drum{which}*.wav").Select(path => path.Replace('\\', '/')).OrderBy(path => path)
                    .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray(),
            });
            EditorUtility.SetDirty(sounds);
            return sounds;
        }

        static GameObject Model(string path, Transform parent, float scale)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            model.transform.localScale *= scale;
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                Blockout.ClearStatic(part.gameObject);
            }

            return model;
        }

        static Animator Animated(GameObject model)
        {
            Animator animator = model.TryGetComponent(out Animator there) ? there : model.AddComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        /// <param name="post">Where she drums before anybody comes, her back to the ground.</param>
        internal static void Build(Transform court, Vector3 middle, float radius, Vector3 post, BeatCloth cloth, PlayerJoinManager joinManager, GameObject hud, Caption words, GameObject wayBack, GameObject wayOn, string entryView)
        {
            DrumCaptain captain = Place(court, middle, radius, post, cloth, joinManager, hud);
            var arena = new SerializedObject(court.gameObject.AddComponent<DrumCaptainArena>());
            arena.FindProperty("_joinManager").objectReferenceValue = joinManager;
            arena.FindProperty("_captain").objectReferenceValue = captain;
            arena.FindProperty("_startZ").floatValue = middle.z - radius + 3.4f;
            arena.FindProperty("_wayBack").objectReferenceValue = wayBack;
            arena.FindProperty("_wayOn").objectReferenceValue = wayOn;
            arena.FindProperty("_view").objectReferenceValue = Overlook(court, middle, joinManager);
            arena.FindProperty("_entryView").objectReferenceValue = GameObject.Find(entryView).GetComponent<CameraOverlook>();
            arena.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            arena.FindProperty("_words").objectReferenceValue = words;
            arena.FindProperty("_hint").stringValue = "";
            // She drums one last time, sets the drum down and goes: the way opens behind that.
            arena.FindProperty("_endTime").floatValue = 7.6f;
            arena.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>She, her drum and her company; the model is imported by <see cref="Import"/>.</summary>
        /// <param name="cloth">The banners round her ground; null where there are none.</param>
        internal static DrumCaptain Place(Transform court, Vector3 middle, float radius, Vector3 post, BeatCloth cloth, PlayerJoinManager joinManager, GameObject hud)
        {
            var holder = new GameObject("Drum Captain");
            holder.transform.SetParent(court, false);
            holder.transform.position = post;
            GameObject model = Model($"{Folder}/{Name}.fbx", holder.transform, Scale);
            Animator animator = Animated(model);
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // beaters and gown swing wide
            }

            var body = holder.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.6f, 0.4f);
            body.radius = 1.1f;
            body.height = 3.3f;

            GameObject left = Child("Her Drum", court, post);
            Model($"{Folder}/{DrumName}.fbx", left.transform, Scale);

            var captain = holder.AddComponent<DrumCaptain>();
            var serialized = new SerializedObject(captain);
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<DrumCaptainConfig>(ConfigPath);
            serialized.FindProperty("_sounds").objectReferenceValue = Sounds();
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector3Value = middle;
            serialized.FindProperty("_radius").floatValue = radius;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            Fill(serialized.FindProperty("_clips"), TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx"));
            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            string[] beaters = { "Beater_r", "Beater_l" };
            Fill(serialized.FindProperty("_tips"), beaters.Length, (item, i) =>
            {
                Transform bone = bones.First(one => one.name == beaters[i]);
                item.vector3Value = bone.InverseTransformPoint(bone.position + holder.transform.rotation * BeaterHead * Scale);
            });
            serialized.FindProperty("_scale").floatValue = Scale;
            serialized.FindProperty("_cloth").objectReferenceValue = cloth;
            serialized.FindProperty("_company").objectReferenceValue = Company(court);
            serialized.FindProperty("_drumLeft").objectReferenceValue = left;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_shade").objectReferenceValue = GreenwoodFoeBuilder.Shade();
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "Drum Captain");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return captain;
        }

        /// <summary>Those she drums for: watchmen of snow with their lances level.</summary>
        static DrumCompany Company(Transform court)
        {
            GameObject root = Child("Lost Company", court, Vector3.zero);
            var one = new GameObject("Watchman of Snow");
            one.transform.SetParent(root.transform, false);
            GameObject model = Model($"{SoldierFolder}/Wayguard.fbx", one.transform, SoldierScale);
            Animator animator = Animated(model);
            Material snow = MillToSaltcoastBuilder.ModelMaterial("DC_company", "Echo/Memory", $"{Folder}/Materials");
            snow.SetColor("_Deep", new Color(0.26f, 0.39f, 0.66f));
            snow.SetColor("_Bright", new Color(0.72f, 0.84f, 1f));
            snow.SetColor("_Rim", Color.white);
            snow.SetFloat("_RimStrength", 0.9f);
            snow.SetFloat("_Alpha", 0.95f);
            snow.SetFloat("_Fade", 1f);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = Enumerable.Repeat(snow, renderer.sharedMaterials.Length).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var touch = one.AddComponent<CapsuleCollider>();
            touch.isTrigger = true;
            touch.center = new Vector3(0f, 1.05f, 0.1f);
            touch.radius = 0.6f;
            touch.height = 2.1f;

            AnimationClip[] clips = TutorialStretchBuilder.LoadClips($"{SoldierFolder}/Wayguard_Animations.fbx");
            AnimationClip Clip(string name) => clips.First(clip => clip.name.Substring(clip.name.LastIndexOf('|') + 1) == name);
            var ghost = one.AddComponent<DrumGhost>();
            var serialized = new SerializedObject(ghost);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            serialized.FindProperty("_march").objectReferenceValue = Clip("Move");
            serialized.FindProperty("_stand").objectReferenceValue = Clip("Idle");
            serialized.FindProperty("_touchable").objectReferenceValue = touch;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var company = root.AddComponent<DrumCompany>();
            serialized = new SerializedObject(company);
            serialized.FindProperty("_one").objectReferenceValue = ghost;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return company;
        }

        /// <summary>From over the southern edge: the whole round ground, and the pass with its banners behind it.</summary>
        static CameraOverlook Overlook(Transform court, Vector3 middle, PlayerJoinManager joinManager)
        {
            const string path = "Assets/Echo/Config/MusterGroundCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(path);
            if (made)
            {
                config.Pitch = 36f;
                config.Distance = 22f;
                config.Below = 0.22f;
                config.ClearAir = 40f;
                config.Inner = 40f;
                config.Outer = 60f;
                config.Smoothing = 0.7f;
                EditorUtility.SetDirty(config);
            }

            var view = new GameObject("Court View").AddComponent<CameraOverlook>();
            view.transform.SetParent(court, false);
            view.transform.position = middle;
            var sight = new SerializedObject(view);
            sight.FindProperty("_joinManager").objectReferenceValue = joinManager;
            sight.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            sight.FindProperty("_config").objectReferenceValue = config;
            sight.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
