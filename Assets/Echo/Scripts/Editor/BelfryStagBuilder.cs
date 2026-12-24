using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Belfry Stag into the Root Hall's court in Greenwood. The model and its clips are Art/Blender/Claude/BelfryStag;
    /// the court's posts, the boughs and the roots come with the wood.
    /// </summary>
    static class BelfryStagBuilder
    {
        const string Source = "Art/Blender/Claude/BelfryStag";
        const string Name = "BelfryStag";
        const float Scale = 2f, Radius = 13.5f, PostRadius = 0.56f, PostHeight = 3.7f;
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";

        internal static StagArena Build(PlayerJoinManager joinManager, GameObject hud, Caption words, GreenwoodKit.Upper upper)
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);

            Vector3 middle = upper["courtMiddle"];
            Transform court = new GameObject("Root Hall Court").transform;
            GameObject holder = Child("Belfry Stag", court, middle);
            Animator animator = Body(holder.transform);
            var body = holder.AddComponent<BoxCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 2.1f, 0.2f);
            body.size = new Vector3(2.4f, 4f, 6f);

            GameObject echo = Child("Echo Stag", court, middle);
            Material memory = GreenwoodKit.Memory();
            foreach (Renderer renderer in Body(echo.transform).GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = Enumerable.Repeat(memory, renderer.sharedMaterials.Length).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            echo.SetActive(false);

            Vector3[] posts = Enumerable.Range(0, 4).Select(i => upper[$"post{i}"]).ToArray();
            Transform[] bones = animator.GetComponentsInChildren<Transform>();
            var stag = holder.AddComponent<BelfryStag>();
            Set(stag, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<StagConfig>("Assets/Echo/Config/BelfryStag.asset")), ("_joinManager", joinManager), ("_middle", new Vector2(middle.x, middle.z)), ("_radius", Radius),
                ("_postRadius", PostRadius), ("_animator", animator), ("_clips", TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx").ToArray()),
                ("_lanterns", new Object[] { bones.First(bone => bone.name == "bell_r4"), bones.First(bone => bone.name == "bell_l4") }), ("_touchable", body), ("_echo", echo),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()), ("_shadeMaterial", GreenwoodFoeBuilder.Shade()),
                ("_bar", SaltcoastUpperBuilder.Bar(hud, "The Belfry Stag")));
            var serialized = new SerializedObject(stag);
            Fill(serialized.FindProperty("_posts"), posts.Length, (item, i) => item.vector2Value = new Vector2(posts[i].x, posts[i].z));
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildGrove(court, stag, posts);
            return BuildArena(court, stag, joinManager, words, middle, upper);
        }

        /// <summary>Its model, facing the holder's way, on bones a clip can move.</summary>
        static Animator Body(Transform holder)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Name}.fbx"), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            model.transform.localScale *= Scale;
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // it rears and leaps far from where it rests
            }

            return model.TryGetComponent(out Animator animator) ? animator : model.AddComponent<Animator>();
        }

        static void BuildGrove(Transform court, BelfryStag stag, Vector3[] posts)
        {
            GameObject root = Child("Grove", court, Vector3.zero);
            var standing = new List<Object>();
            var torn = new List<Object>();
            foreach (Vector3 at in posts)
            {
                standing.Add(Post("Post", "GU_Post", PostHeight));
                torn.Add(Post("Stub", "GU_Stub", 1f));

                GameObject Post(string name, string module, float height)
                {
                    GameObject post = Child(name, root.transform, at);
                    ClockhornRamBuilder.Part(module, post.transform, GreenwoodKit.Folder);
                    var solid = post.AddComponent<CapsuleCollider>();
                    solid.radius = PostRadius;
                    solid.height = height + PostRadius;
                    solid.center = Vector3.up * (height * 0.5f);
                    return post;
                }
            }

            GameObject bough = Child("Bough", root.transform, stag.transform.position);
            ClockhornRamBuilder.Part("GU_Bough", bough.transform, GreenwoodKit.Folder);
            ClockhornRamBuilder.Part("GU_BoughLight", bough.transform, GreenwoodKit.Folder);
            GameObject claw = Child("Roots", root.transform, stag.transform.position);
            ClockhornRamBuilder.Part("GU_Root", claw.transform, GreenwoodKit.Folder);
            bough.SetActive(false);
            claw.SetActive(false);
            Set(root.AddComponent<StagGrove>(), ("_stag", stag), ("_posts", standing.ToArray()), ("_stubs", torn.ToArray()), ("_bough", bough), ("_root", claw),
                ("_shadeMaterial", GreenwoodFoeBuilder.Shade()), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()));
        }

        static StagArena BuildArena(Transform court, BelfryStag stag, PlayerJoinManager joinManager, Caption words, Vector3 middle, GreenwoodKit.Upper upper)
        {
            // In over the felled cedar from the east, on through the bells in the north-west.
            Material glow = TideLockSceneBuilder.Glow();
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(26.5f, middle.y, upper["courtIn"].z), 4.4f, 90f, glow);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, new Vector3(6f, middle.y, 206.4f), 6f, -38f, glow);

            View("Ringwood", joinManager, upper["brink"], 18f, 22f, 0.5f, "Greenwood");

            // From high over the middle, so that the stag is seen coming from every side.
            const string viewPath = "Assets/Echo/Config/GreenwoodCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 46f;
                config.Distance = 26f;
                config.Below = 0f;
                config.ClearAir = 40f;
                config.Inner = 40f;
                config.Outer = 60f;
                config.Smoothing = 0.7f;
                EditorUtility.SetDirty(config);
            }

            var view = new GameObject("Court View").AddComponent<CameraOverlook>();
            view.transform.SetParent(court, false);
            view.transform.position = middle;
            Set(view, ("_joinManager", joinManager), ("_rig", Object.FindAnyObjectByType<SharedCameraRig>()), ("_config", config));

            Vector2[] places = { new Vector2(-9f, 5f), new Vector2(9f, 5f), new Vector2(0f, 10.5f) };
            var arena = court.gameObject.AddComponent<StagArena>();
            Set(arena, ("_joinManager", joinManager), ("_stag", stag), ("_startZ", 0f), ("_wayBack", back), ("_wayOn", on), ("_view", view),
                ("_entryView", GameObject.Find("Ringwood Overlook").GetComponent<CameraOverlook>()), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_words", words), ("_hint", ""), ("_hintTime", 0f),
                ("_endTime", 4.4f), ("_wing", GreenwoodFoeBuilder.Load().Item2), ("_places", places.Select(at => middle + new Vector3(at.x, 0.05f, at.y)).ToArray()), ("_shards", ArenaSceneBuilder.DebrisMaterial()));
            return arena;
        }
    }
}
