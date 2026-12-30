using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Kiln Pangolin into its court in Ashforge. The model, its clips, the ball it rolls up into and the blade it throws are
    /// Art/Blender/Claude/KilnPangolin.
    /// </summary>
    static class KilnPangolinBuilder
    {
        const string Source = "Art/Blender/Claude/KilnPangolin";
        const string Name = "KilnPangolin";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";

        /// <summary>The model is drawn 1.35 m high at the back, and .8 m from middle to rim when it is rolled up.</summary>
        const float Scale = 2.2f, BallDrawn = 0.8f, BladeScale = 1.9f;

        // From Art/Blender/Claude/AshforgeLand/land.py.
        internal static readonly Vector3 Middle = new Vector3(-40f, 22f, 114f);
        const float Radius = 16.7f;

        /// <summary>Builds the fight; returns its ground, on which nothing else may speak.</summary>
        internal static KilnArena Build(PlayerJoinManager joinManager, GameObject hud, Caption words, Material molten, Mesh streamMesh)
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
            foreach (string loose in new[] { "PangolinBall", "PangolinBlade" })
            {
                System.IO.File.Copy($"{Source}/{loose}.fbx", $"{Folder}/{loose}.fbx", overwrite: true);
                AssetDatabase.ImportAsset($"{Folder}/{loose}.fbx", ImportAssetOptions.ForceUpdate);
                HighmarchFoeBuilder.ImportShape((ModelImporter)AssetImporter.GetAtPath($"{Folder}/{loose}.fbx"), materials);
            }

            Transform court = new GameObject("Kiln Court").transform;
            KilnPangolin pangolin = Place(court, Middle, Radius, joinManager, hud, molten, streamMesh, guest: false);
            return BuildArena(court, pangolin, joinManager, words);
        }

        /// <summary>The pangolin with its ball, its blade and the furnace's stream; the models are imported by <see cref="Build"/>.</summary>
        /// <param name="guest">Away from its court: it leaves no piece of the crown.</param>
        internal static KilnPangolin Place(Transform court, Vector3 middle, float radius, PlayerJoinManager joinManager, GameObject hud, Material molten, Mesh streamMesh, bool guest)
        {
            var holder = new GameObject("Kiln Pangolin");
            holder.transform.SetParent(court, false);
            holder.transform.position = middle;
            GameObject model = Place(Name, holder.transform, Scale, turned: true);
            if (!model.TryGetComponent(out Animator animator))
            {
                animator = model.AddComponent<Animator>();
            }

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // its tail goes far from where it rests
            }

            var body = holder.AddComponent<BoxCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.5f, -0.1f);
            body.size = new Vector3(2.9f, 3f, 5.4f);

            // The blades lie the way it rolls if the ball is left as the file has it.
            var config = ArenaSceneBuilder.LoadOrCreateAsset<PangolinConfig>("Assets/Echo/Config/KilnPangolin.asset");
            var ball = new GameObject("Ball");
            ball.transform.SetParent(holder.transform, false);
            ball.transform.localPosition = Vector3.up * config.BallRadius;
            Place("PangolinBall", ball.transform, config.BallRadius / BallDrawn, turned: false);
            var round = holder.AddComponent<SphereCollider>();
            round.isTrigger = true;
            round.center = Vector3.up * config.BallRadius;
            round.radius = config.BallRadius;

            var stream = new GameObject("Furnace Stream");
            stream.transform.SetParent(court, false);
            stream.AddComponent<MeshFilter>().sharedMesh = streamMesh;
            var running = stream.AddComponent<MeshRenderer>();
            running.sharedMaterial = molten;
            running.shadowCastingMode = ShadowCastingMode.Off;
            stream.SetActive(false);

            var pangolin = holder.AddComponent<KilnPangolin>();
            var serialized = new SerializedObject(pangolin);
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector2Value = new Vector2(middle.x, middle.z);
            serialized.FindProperty("_radius").floatValue = radius;
            serialized.FindProperty("_isGuest").boolValue = guest;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            Fill(serialized.FindProperty("_clips"), TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx"));
            serialized.FindProperty("_touchable").objectReferenceValue = body;
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Object Bone(string name) => bones.First(bone => bone.name == name);
            Fill(serialized.FindProperty("_rows"), Enumerable.Range(0, 6).Select(i => Bone($"row_{i}")).ToArray());
            Fill(serialized.FindProperty("_claws"), new[] { Bone("leg_fr_c"), Bone("leg_fl_c") });
            serialized.FindProperty("_ball").objectReferenceValue = ball.transform;
            serialized.FindProperty("_ballTouchable").objectReferenceValue = round;
            serialized.FindProperty("_blade").objectReferenceValue = BuildBlade(court);
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_molten").objectReferenceValue = molten;
            serialized.FindProperty("_stream").objectReferenceValue = stream.transform;
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "The Kiln Pangolin");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return pangolin;
        }

        static GameObject Place(string name, Transform holder, float scale, bool turned)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.fbx"), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            if (turned)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            }

            model.transform.localScale *= scale;
            return model;
        }

        static PangolinBlade BuildBlade(Transform court)
        {
            var holder = new GameObject("Blade");
            holder.transform.SetParent(court, false);
            Place("PangolinBlade", holder.transform, BladeScale, turned: true);
            var touchable = holder.AddComponent<BoxCollider>();
            touchable.isTrigger = true;
            touchable.center = new Vector3(0f, 0f, -0.2f);
            touchable.size = new Vector3(0.9f, 0.9f, 2f);
            var blade = holder.AddComponent<PangolinBlade>();
            var serialized = new SerializedObject(blade);
            serialized.FindProperty("_touchable").objectReferenceValue = touchable;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            holder.SetActive(false);
            return blade;
        }

        static KilnArena BuildArena(Transform court, KilnPangolin pangolin, PlayerJoinManager joinManager, Caption words)
        {
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(-39.5f, 22f, 97.7f), 6f, 0f, MistGateBuilder.Embers, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, new Vector3(-42f, 22f, 130.3f), 6.4f, -7f, MistGateBuilder.Embers);

            // From high over the middle, so that the ball is seen on every edge.
            const string viewPath = "Assets/Echo/Config/AshforgeCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 46f;
                config.Distance = 28f;
                config.Below = 0f;
                config.ClearAir = 40f;
                config.Inner = 40f;
                config.Outer = 60f;
                config.Smoothing = 0.7f;
                EditorUtility.SetDirty(config);
            }

            var view = new GameObject("Court View").AddComponent<CameraOverlook>();
            view.transform.SetParent(court, false);
            view.transform.position = Middle;
            var sight = new SerializedObject(view);
            sight.FindProperty("_joinManager").objectReferenceValue = joinManager;
            sight.FindProperty("_rig").objectReferenceValue = Object.FindAnyObjectByType<SharedCameraRig>();
            sight.FindProperty("_config").objectReferenceValue = config;
            sight.ApplyModifiedPropertiesWithoutUndo();

            var arena = court.gameObject.AddComponent<KilnArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_pangolin").objectReferenceValue = pangolin;
            serialized.FindProperty("_startZ").floatValue = 101.6f;
            serialized.FindProperty("_wayBack").objectReferenceValue = back;
            serialized.FindProperty("_wayOn").objectReferenceValue = on;
            serialized.FindProperty("_view").objectReferenceValue = view;
            serialized.FindProperty("_entryView").objectReferenceValue = GameObject.Find("Landing Overlook").GetComponent<CameraOverlook>();
            serialized.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            serialized.FindProperty("_words").objectReferenceValue = words;
            serialized.FindProperty("_hint").stringValue = "";
            serialized.FindProperty("_hintTime").floatValue = 0f;
            serialized.FindProperty("_endTime").floatValue = 3.6f;
            serialized.FindProperty("_cinder").objectReferenceValue = AshforgeFoeBuilder.Load().Item1;
            Vector2[] herd = { new Vector2(-45.6f, 114f), new Vector2(-34.4f, 114f) };
            Fill(serialized.FindProperty("_places"), herd.Length, (item, i) => item.vector3Value = new Vector3(herd[i].x, Middle.y + 0.05f, herd[i].y));
            serialized.FindProperty("_shards").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return arena;
        }
    }
}
