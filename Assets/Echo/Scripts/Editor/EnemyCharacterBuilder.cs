using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Sets up the enemy models exported from Blender (Art/Blender/Claude/&lt;Name&gt;/build.py; the Lunger's and Bulwark's clips
    /// are still from Art/Blender/build_hollow_echoes.py): for each enemy it copies the files into
    /// Assets/Echo/Art/Characters/Enemies/&lt;Name&gt;/, imports the model and clips as a Generic rig, makes its
    /// toon and glow materials and builds an Animator Controller with one state per clip. EnemyAnimator cross-fades
    /// between the states by name, so the controller needs no transitions. ArenaSceneBuilder calls this before it
    /// builds the enemy prefabs; an enemy that has not been exported keeps its placeholder shapes.
    /// </summary>
    public static class EnemyCharacterBuilder
    {
        public const string Root = "Assets/Echo/Art/Characters/Enemies";
        public const string SpeedParameter = "ClipSpeed";
        const string Source = "Art/Blender/Claude";
        public static readonly string[] Names = { "Lunger", "Spitter", "Bulwark", "QuayCrab" };

        // Clips that loop; every other clip plays once and holds its last pose.
        static readonly HashSet<string> Loops = new HashSet<string> { "Idle", "Move", "Move_Left", "Move_Right", "Charge", "Flipped" };

        static string ModelPath(string name) => $"{Root}/{name}/{name}.fbx";
        static string AnimationsPath(string name) => $"{Root}/{name}/{name}_Animations.fbx";
        static string ControllerPath(string name) => $"{Root}/{name}/{name}.controller";

        /// <summary>The imported model, or null when it has not been exported from Blender yet.</summary>
        public static GameObject LoadModel(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(name));
        }

        public static RuntimeAnimatorController LoadController(string name)
        {
            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath(name));
        }

        [MenuItem("Echo/Build Enemy Characters")]
        public static void Build()
        {
            foreach (string name in Names)
            {
                CharacterBuilder.CopyModel($"{Source}/{name}", $"{Root}/{name}", name);
                if (!File.Exists(ModelPath(name)) || !File.Exists(AnimationsPath(name)))
                {
                    Debug.LogWarning($"[Echo] No model for the {name}; it keeps its placeholder.");
                    continue;
                }

                Dictionary<string, AnimationClip> clips = ImportAnimations(AnimationsPath(name));
                AddSteps(name, clips, ImportAnimations);
                ImportModel(name);
                BuildController(name, clips);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Side steps and what else came later (Art/Blender/Claude/FoeSteps): on top of its clips, and in place of those of the same name.</summary>
        internal static void AddSteps(string name, Dictionary<string, AnimationClip> clips, System.Func<string, Dictionary<string, AnimationClip>> import)
        {
            string path = $"{Root}/{name}/{name}_Steps.fbx";
            if (!File.Exists(path))
            {
                return;
            }

            foreach (KeyValuePair<string, AnimationClip> later in import(path))
            {
                clips[later.Key] = later.Value;
            }
        }

        static Dictionary<string, AnimationClip> ImportAnimations(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var settings = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation clip in importer.defaultClipAnimations)
            {
                string clipName = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.name = clipName;
                clip.loopTime = Loops.Contains(clipName);
                settings.Add(clip);
            }

            importer.clipAnimations = settings.ToArray();
            importer.SaveAndReimport();

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    clips[clip.name] = clip;
                }
            }

            return clips;
        }

        static void ImportModel(string name)
        {
            string path = ModelPath(name);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            CharacterBuilder.ClearRemaps(importer);
            string folder = $"{Root}/{name}";
            foreach (KeyValuePair<string, Material> pair in CharacterBuilder.BuildMaterials($"{folder}/{name}.materials.json", $"{folder}/Materials"))
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }

            importer.SaveAndReimport();
        }

        static void BuildController(string name, Dictionary<string, AnimationClip> clips)
        {
            string path = ControllerPath(name);
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter(new AnimatorControllerParameter { name = SpeedParameter, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (KeyValuePair<string, AnimationClip> pair in clips)
            {
                AnimatorState state = machine.AddState(pair.Key);
                state.motion = pair.Value;
                state.speedParameter = SpeedParameter;
                state.speedParameterActive = true;
                if (pair.Key == "Idle")
                {
                    machine.defaultState = state;
                }
            }

            EditorUtility.SetDirty(controller);
        }
    }
}
