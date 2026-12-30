using System;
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
    /// Puts the Clockhorn Ram into its court in the Buried Pass, with the walls it breaks and the avalanche that crosses it. The
    /// model and its clips are Art/Blender/Claude/ClockhornRam; the walls and the snow belong to the pass's land.
    /// </summary>
    static class ClockhornRamBuilder
    {
        const string Source = "Art/Blender/Claude/ClockhornRam";
        const string Name = "ClockhornRam";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";

        /// <summary>The model is drawn 1.35 m high at the shoulder.</summary>
        const float Scale = 2.6f;

        // From Art/Blender/Claude/BuriedPassLand/land.py.
        internal static readonly Vector3 Middle = new Vector3(30f, 13.5f, 138f);
        const float Radius = 16.7f;
        static readonly Vector2 Perch = new Vector2(30f, 161f);

        [Serializable]
        internal sealed class WallPlace
        {
            public float[] at;
            public float half, yaw;
        }

        internal static void Build(PlayerJoinManager joinManager, GameObject hud, Caption words, WallPlace[] walls, string landFolder, Func<float, float, Vector3> onLand)
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);

            Transform court = new GameObject("Clockhorn Court").transform;
            ClockhornRam ram = Place(court, Middle, Radius, walls, landFolder, onLand(Perch.x, Perch.y), joinManager, hud, guest: false);
            BuildArena(court, ram, joinManager, words, landFolder);
        }

        /// <summary>The ram with the walls it breaks and the stones that fall; the model is imported by <see cref="Build"/>.</summary>
        /// <param name="guest">Away from its court: no slope, so no avalanche, and no wall before the first boulders fall.</param>
        internal static ClockhornRam Place(Transform court, Vector3 middle, float radius, WallPlace[] walls, string landFolder, Vector3 perch, PlayerJoinManager joinManager, GameObject hud, bool guest)
        {
            var holder = new GameObject("Clockhorn Ram");
            holder.transform.SetParent(court, false);
            holder.transform.position = middle;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Name}.fbx"), holder.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            model.transform.localScale *= Scale;
            if (!model.TryGetComponent(out Animator animator))
            {
                animator = model.AddComponent<Animator>();
            }

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f); // it rears and leaps far from where it rests
            }

            var body = holder.AddComponent<BoxCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 1.9f, 0.1f);
            body.size = new Vector3(2.5f, 3.6f, 5.8f);

            var ram = holder.AddComponent<ClockhornRam>();
            var serialized = new SerializedObject(ram);
            serialized.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<RamConfig>("Assets/Echo/Config/ClockhornRam.asset");
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_middle").vector2Value = new Vector2(middle.x, middle.z);
            serialized.FindProperty("_radius").floatValue = radius;
            serialized.FindProperty("_isGuest").boolValue = guest;
            Fill(serialized.FindProperty("_wallCentres"), walls.Length, (item, i) => item.vector2Value = new Vector2(walls[i].at[0], walls[i].at[2]));
            Fill(serialized.FindProperty("_wallHalves"), walls.Length, (item, i) => item.floatValue = walls[i].half);
            Fill(serialized.FindProperty("_wallYaws"), walls.Length, (item, i) => item.floatValue = walls[i].yaw);
            serialized.FindProperty("_perch").vector3Value = perch;
            serialized.FindProperty("_animator").objectReferenceValue = animator;
            Fill(serialized.FindProperty("_clips"), TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx"));
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Fill(serialized.FindProperty("_coils"), new Object[] { bones.First(bone => bone.name == "coil_r"), bones.First(bone => bone.name == "coil_l") });
            serialized.FindProperty("_touchable").objectReferenceValue = body;
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.FindProperty("_glintMaterial").objectReferenceValue = ArenaSceneBuilder.ParryGlintMaterial();
            serialized.FindProperty("_snowMaterial").objectReferenceValue = SaltcoastUpperBuilder.Painted("CR_snow", "e9ecff", Folder, sheet: true);
            serialized.FindProperty("_bar").objectReferenceValue = SaltcoastUpperBuilder.Bar(hud, "The Clockhorn Ram");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BuildStones(court, ram, middle, walls, landFolder);
            return ram;
        }

        static void BuildStones(Transform court, ClockhornRam ram, Vector3 middle, WallPlace[] walls, string landFolder)
        {
            GameObject root = Child("Court Stones", court, Vector3.zero);
            var standing = new List<Object>();
            var broken = new List<Object>();
            var masonry = new List<Object>();
            var boulders = new List<Object>();
            foreach (WallPlace place in walls)
            {
                Quaternion turn = Quaternion.Euler(0f, place.yaw, 0f);
                GameObject wall = Child("Low Wall", root.transform, At(place.at), turn);
                GameObject built = Child("Masonry", wall.transform, wall.transform.position, turn);
                Part("BP_Wall", built.transform, landFolder);
                masonry.Add(built);
                GameObject boulder = Child("Boulder", wall.transform, wall.transform.position, turn);
                Part("BP_Boulder", boulder.transform, landFolder);
                boulder.SetActive(false);
                boulders.Add(boulder);
                var solid = wall.AddComponent<BoxCollider>();
                solid.center = Vector3.up * 1.6f;
                solid.size = new Vector3(place.half * 2f, 3.2f, 0.9f); // higher than it looks: nobody fights from its top
                standing.Add(wall);

                GameObject rubble = Child("Rubble", root.transform, At(place.at), turn);
                Part("BP_Rubble", rubble.transform, landFolder);
                broken.Add(rubble);
            }

            GameObject lump = Child("Snow Lump", root.transform, middle);
            Part("BP_Lump", lump.transform, landFolder);

            GameObject rock = Child("Falling Rock", root.transform, middle);
            Part("BP_Rock", rock.transform, landFolder);
            rock.SetActive(false);

            var serialized = new SerializedObject(root.AddComponent<RamStones>());
            serialized.FindProperty("_ram").objectReferenceValue = ram;
            Fill(serialized.FindProperty("_walls"), standing);
            Fill(serialized.FindProperty("_rubble"), broken);
            Fill(serialized.FindProperty("_masonry"), masonry);
            Fill(serialized.FindProperty("_boulders"), boulders);
            serialized.FindProperty("_lump").objectReferenceValue = lump;
            serialized.FindProperty("_rock").objectReferenceValue = rock;
            serialized.FindProperty("_shade").objectReferenceValue = GreenwoodFoeBuilder.Shade();
            serialized.FindProperty("_debrisMaterial").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A model that moves with its holder: nothing in it is baked into the scene.</summary>
        internal static void Part(string module, Transform holder, string folder)
        {
            foreach (Transform part in Model(module, holder, folder).GetComponentsInChildren<Transform>())
            {
                Blockout.ClearStatic(part.gameObject);
            }
        }

        static void BuildArena(Transform court, ClockhornRam ram, PlayerJoinManager joinManager, Caption words, string landFolder)
        {
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(30f, 13.5f, 121.7f), 6f, 0f, MistGateBuilder.Snow, low: true);
            GameObject on = Child("Way On", court, Vector3.zero);
            SaltcoastUpperBuilder.Barrier("Court Side", on.transform, new Vector3(15.8f, 13.5f, 147f), 6.4f, -57f, MistGateBuilder.Snow);
            GameObject bars = Child("Arch Bars", on.transform, new Vector3(0f, 16f, 167.6f));
            Part("BP_Bars", bars.transform, landFolder);
            var barsBox = bars.AddComponent<BoxCollider>();
            barsBox.center = Vector3.up * 2.7f;
            barsBox.size = new Vector3(4.6f, 5.4f, 0.4f);

            // From high over the middle, so that the whole court and what comes out of the south are in view.
            const string viewPath = "Assets/Echo/Config/BuriedPassCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 36f;
                config.Distance = 31f;
                config.Below = 0.15f;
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

            var serialized = new SerializedObject(court.gameObject.AddComponent<RamArena>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_ram").objectReferenceValue = ram;
            serialized.FindProperty("_startZ").floatValue = 125.5f;
            serialized.FindProperty("_wayBack").objectReferenceValue = back;
            serialized.FindProperty("_wayOn").objectReferenceValue = on;
            serialized.FindProperty("_view").objectReferenceValue = view;
            serialized.FindProperty("_entryView").objectReferenceValue = GameObject.Find("Causeway Overlook").GetComponent<CameraOverlook>();
            serialized.FindProperty("_group").objectReferenceValue = Object.FindAnyObjectByType<CinemachineTargetGroup>();
            serialized.FindProperty("_words").objectReferenceValue = words;
            serialized.FindProperty("_hint").stringValue = "";
            serialized.FindProperty("_endTime").floatValue = 3.8f;
            serialized.FindProperty("_calf").objectReferenceValue = HighmarchFoeBuilder.Load().Item1;
            Vector2[] herd = { new Vector2(22.5f, 148f), new Vector2(37.5f, 148f), new Vector2(30f, 150.4f) };
            Fill(serialized.FindProperty("_places"), herd.Length, (item, i) => item.vector3Value = new Vector3(herd[i].x, Middle.y + 0.05f, herd[i].y));
            serialized.FindProperty("_shards").objectReferenceValue = ArenaSceneBuilder.DebrisMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
