using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Cablewright onto the bridgehead of the Last Span, with its two pins and the great bridge it holds. The model and
    /// its clips are Art/Blender/Claude/Cablewright; the places are the land's own (places.json).
    /// </summary>
    static class CablewrightBuilder
    {
        const string Source = "Art/Blender/Claude/Cablewright";
        const string Name = "Cablewright";
        const string PinName = "BridgePin";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";
        internal const string ConfigPath = "Assets/Echo/Config/Cablewright.asset";

        /// <summary>The model is drawn 2.2 m high. Its walking speeds in Cablewright.cs count on this.</summary>
        const float Scale = 1.4f, PinScale = 1.2f;

        [Serializable]
        internal sealed class CablePlace
        {
            public Spot[] ends, bollard;
        }

        [Serializable]
        internal sealed class Spot
        {
            public float[] at;
        }

        internal static CablewrightConfig Config() => ArenaSceneBuilder.LoadOrCreateAsset<CablewrightConfig>(ConfigPath);

        internal static Material Cable() => MillToSaltcoastBuilder.PaintedMaterial("CW_cable", outlined: true, Folder);

        internal static Dictionary<string, Material> Import()
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
            CharacterBuilder.CopyModel(Source, Folder, PinName);
            HighmarchFoeBuilder.ImportShape((ModelImporter)AssetImporter.GetAtPath($"{Folder}/{PinName}.fbx"), materials);
            return materials;
        }

        internal static void Build(Transform court, Vector3 middle, float radius, PlayerJoinManager joinManager, GameObject hud, Caption words, Transform bridge, CablePlace places, GameObject wayBack, GameObject wayOn, string entryView)
        {
            Transform head = court;
            var holder = new GameObject("Cablewright");
            holder.transform.SetParent(head, false);
            holder.transform.position = middle;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Name}.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            model.transform.localScale *= Scale;
            if (!model.TryGetComponent(out Animator animator))
            {
                animator = model.AddComponent<Animator>();
            }

            SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer renderer in skins)
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // it flies wheel first and swings wide
            }

            var body = holder.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.6f, -0.12f);
            body.radius = 1f;
            body.height = 3.2f;

            var wright = holder.AddComponent<Cablewright>();
            var serialized = new SerializedObject(wright);
            serialized.FindProperty("_config").objectReferenceValue = Config();
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector3Value = middle;
            serialized.FindProperty("_radius").floatValue = radius;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            Fill(serialized.FindProperty("_clips"), TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx"));
            serialized.FindProperty("_coil").objectReferenceValue = skins.First(skin => skin.name == "CW_Coil");
            serialized.FindProperty("_hub").objectReferenceValue = skins.First(skin => skin.name == "CW_Hub");
            Fill(serialized.FindProperty("_pins"), new Object[] { Pin("Pin", head, middle), Pin("Second Pin", head, middle) });
            serialized.FindProperty("_cableMaterial").objectReferenceValue = Cable();
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "The Cablewright");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Transform[] Spots(string name, Spot[] spots) => spots.Select((spot, i) => Child($"{name} {(i == 0 ? "West" : "East")}", head, At(spot.at)).transform).ToArray();
            var arena = new SerializedObject(court.gameObject.AddComponent<CablewrightArena>());
            arena.FindProperty("_joinManager").objectReferenceValue = joinManager;
            arena.FindProperty("_wright").objectReferenceValue = wright;
            arena.FindProperty("_startZ").floatValue = middle.z - radius + 3.4f;
            arena.FindProperty("_wayBack").objectReferenceValue = wayBack;
            arena.FindProperty("_wayOn").objectReferenceValue = wayOn;
            arena.FindProperty("_view").objectReferenceValue = Overlook(head, middle, joinManager);
            arena.FindProperty("_entryView").objectReferenceValue = GameObject.Find(entryView).GetComponent<CameraOverlook>();
            arena.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            arena.FindProperty("_words").objectReferenceValue = words;
            arena.FindProperty("_hint").stringValue = "";
            arena.FindProperty("_endTime").floatValue = 4.2f;
            Fill(arena.FindProperty("_ends"), Spots("Cable End", places.ends));
            Fill(arena.FindProperty("_bollard"), Spots("Bollard Top", places.bollard));
            arena.FindProperty("_cableMaterial").objectReferenceValue = Cable();
            arena.FindProperty("_bridge").objectReferenceValue = bridge;
            arena.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            arena.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A bridge pin with its eye at its own place, pointing down.</summary>
        internal static WrightPinBody Pin(string name, Transform parent, Vector3 at)
        {
            GameObject holder = Child(name, parent, at);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{PinName}.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localScale *= PinScale;
            foreach (Transform part in holder.GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }

            var touch = holder.AddComponent<CapsuleCollider>();
            touch.isTrigger = true;
            touch.radius = 0.5f;
            touch.height = 1.7f;
            touch.center = new Vector3(0f, -0.1f, 0f);
            var pin = holder.AddComponent<WrightPinBody>();
            var serialized = new SerializedObject(pin);
            serialized.FindProperty("_model").objectReferenceValue = model;
            serialized.FindProperty("_touchable").objectReferenceValue = touch;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return pin;
        }

        /// <summary>From high over the middle: the whole bridgehead, and the towers at its back.</summary>
        static CameraOverlook Overlook(Transform court, Vector3 middle, PlayerJoinManager joinManager)
        {
            const string path = "Assets/Echo/Config/LastSpanCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(path) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(path);
            if (made)
            {
                config.Pitch = 36f;
                config.Distance = 23.5f;
                config.Below = 0.15f;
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
