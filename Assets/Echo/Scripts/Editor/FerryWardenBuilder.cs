using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>Puts the Ferry Warden at the oar of her ferry. The model and its clips are Art/Blender/Claude/FerryWarden.</summary>
    static class FerryWardenBuilder
    {
        const string Source = "Art/Blender/Claude/FerryWarden";
        const string Name = "FerryWarden", OarName = "SteeringOar", YokeName = "BallastYoke";
        const string Sounds = "Assets/Echo/Audio/Ferry";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";
        internal const string ConfigPath = "Assets/Echo/Config/FerryWarden.asset";

        /// <summary>Her walking speeds in FerryWarden.cs count on this.</summary>
        const float Scale = 1.4f;

        /// <summary>The numbers, made once; from then on they belong to whoever tunes them.</summary>
        internal static FerryWardenConfig Config()
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<FerryWardenConfig>(ConfigPath);
            AudioClip Clip(AudioClip now, string name) => now != null ? now : AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sounds}/Ferry{name}.wav");
            config.Creak = Clip(config.Creak, "Creak");
            config.Thump = Clip(config.Thump, "Thump");
            config.Skid = Clip(config.Skid, "Skid");
            config.Splinter = Clip(config.Splinter, "Splinter");
            config.Splash = Clip(config.Splash, "Splash");
            EditorUtility.SetDirty(config);
            return config;
        }

        internal static void Import()
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
            foreach (string piece in new[] { OarName, YokeName })
            {
                CharacterBuilder.CopyModel(Source, Folder, piece);
                HighmarchFoeBuilder.ImportShape((ModelImporter)AssetImporter.GetAtPath($"{Folder}/{piece}.fbx"), materials);
            }
        }

        /// <summary>One of her things by itself, its own middle at a place.</summary>
        static GameObject Piece(string file, string name, Transform parent, Vector3 at, Quaternion turned)
        {
            GameObject holder = Child(name, parent, at, turned);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{file}.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localScale *= Scale;
            return holder;
        }

        /// <summary>The ballast as it stands at the mast until she takes it.</summary>
        internal static GameObject Ballast(Transform parent, Vector3 at, Quaternion turned) => Piece(YokeName, "Ballast", parent, at, turned);

        /// <param name="post">Where she stands at the oar, looking where the ferry goes (+X).</param>
        internal static FerryWarden Build(Transform ferry, Vector3 middle, float water, Vector3 post, PlayerJoinManager joinManager, GameObject hud,
            LeaningWorld leaning, IReadOnlyList<Object> rails, IReadOnlyList<Object> loads, GameObject ballast)
        {
            GameObject holder = Child("Ferry Warden", ferry, post, Quaternion.LookRotation(Vector3.right));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Name}.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            model.transform.localScale *= Scale;
            if (!model.TryGetComponent(out Animator animator))
            {
                animator = model.AddComponent<Animator>();
            }

            SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer renderer in skins)
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // the oar swings wide
            }

            var body = holder.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.6f, 0f);
            body.radius = 1f;
            body.height = 3.2f;

            var warden = holder.AddComponent<FerryWarden>();
            var serialized = new SerializedObject(warden);
            serialized.FindProperty("_config").objectReferenceValue = Config();
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector3Value = middle;
            serialized.FindProperty("_water").floatValue = water;
            serialized.FindProperty("_leaning").objectReferenceValue = leaning;
            Fill(serialized.FindProperty("_rails"), rails);
            Fill(serialized.FindProperty("_loads"), loads);
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            Fill(serialized.FindProperty("_clips"), TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx"));
            serialized.FindProperty("_yoke").objectReferenceValue = skins.First(skin => skin.name == "FW_Yoke");
            serialized.FindProperty("_float").objectReferenceValue = skins.First(skin => skin.name == "FW_Float");
            serialized.FindProperty("_ballast").objectReferenceValue = ballast;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "The Ferry Warden");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return warden;
        }
    }
}
