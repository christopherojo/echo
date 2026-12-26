using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// Puts the Lantern Heron into the drowned court in Fenlight. The model, its clips and the bill of water are
    /// Art/Blender/Claude/LanternHeron.
    /// </summary>
    static class LanternHeronBuilder
    {
        const string Source = "Art/Blender/Claude/LanternHeron";
        const string Name = "LanternHeron", Bill = "HeronSpear";
        static readonly string Folder = $"Assets/Echo/Art/Characters/{Name}";

        /// <summary>Builds the fight; returns its ground, on which nothing else may speak.</summary>
        internal static HeronArena Build(PlayerJoinManager joinManager, GameObject hud, Caption words, FireSpot[] lanterns, Dusk dusk, Flame flame)
        {
            CharacterBuilder.CopyModel(Source, Folder, Name);
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{Name}.materials.json", $"{Folder}/Materials");
            foreach (Material material in materials.Values.Where(material => material.HasProperty("_Gloom")))
            {
                material.SetFloat("_Gloom", 0.5f); // it keeps some of its own light, until the night comes
                EditorUtility.SetDirty(material);
            }

            TutorialStretchBuilder.ImportClips($"{Folder}/{Name}_Animations.fbx", loop: false);
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);
            // Water and nothing else: what the court's pool does must not look like magic.
            Material plain = Unshaded("Heron_ring", new Color(0.2f, 0.36f, 0.6f), Folder);
            Material foam = Unshaded("Heron_foam", new Color(0.66f, 0.8f, 0.95f), Folder);
            foreach (Material own in new[] { plain, foam })
            {
                own.SetFloat("_Gloom", 0f);
                EditorUtility.SetDirty(own);
            }

            File.Copy($"{Source}/{Bill}.fbx", $"{Folder}/{Bill}.fbx", overwrite: true);
            AssetDatabase.ImportAsset($"{Folder}/{Bill}.fbx", ImportAssetOptions.ForceUpdate);
            HighmarchFoeBuilder.ImportShape((ModelImporter)AssetImporter.GetAtPath($"{Folder}/{Bill}.fbx"), materials.Keys.ToDictionary(key => key, _ => foam));

            Vector3 middle = FenlightSceneBuilder.Court;
            Transform court = new GameObject("Drowned Court").transform;
            var holder = new GameObject("Lantern Heron");
            holder.transform.SetParent(court, false);
            holder.transform.position = middle;
            GameObject model = Place(Name, holder.transform);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation; // the file faces the other way
            if (!model.TryGetComponent(out Animator animator))
            {
                animator = model.AddComponent<Animator>();
            }

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 1.8f); // its neck goes far from where it rests
            }

            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => bones.First(bone => bone.name == name);
            foreach (string side in new[] { "r", "l" })
            {
                Touchable(Bone($"leg_{side}_a"), Bone($"leg_{side}_a").position, Bone($"leg_{side}_b").position, 0.42f);
                Touchable(Bone($"leg_{side}_b"), Bone($"leg_{side}_b").position, Bone($"leg_{side}_c").position, 0.42f);
            }

            Transform head = Bone("head"), end = Tip(Bone("bill"), holder.transform);
            Touchable(head, head.position, head.position + (end.position - head.position) * 0.2f, 0.85f);
            Touchable(head, head.position + (end.position - head.position) * 0.2f, end.position, 0.5f);

            // The slits of its eyes, where the drawing has them: beside its head, along the bill and a little inward.
            Vector3 fore = (Bone("bill").position - head.position).normalized, over = Vector3.Cross(fore, Vector3.right);
            Transform Eye(float side)
            {
                Transform eye = new GameObject("Eye").transform;
                eye.SetParent(head, false);
                Vector3 scale = eye.lossyScale;
                eye.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                eye.SetPositionAndRotation(head.position + fore * 0.42f + over * 0.1f + Vector3.right * (side * 0.24f), Quaternion.LookRotation(fore + Vector3.right * (side * -0.2f), over));
                return eye;
            }

            // Light in the shape of the bird, and bright enough for a blue night: nobody takes it for the real one.
            Material echo = MillToSaltcoastBuilder.ModelMaterial("Heron_echo", "Echo/Memory", Folder);
            echo.SetColor("_Deep", new Color(0.56f, 0.24f, 1f));
            echo.SetColor("_Bright", new Color(1.05f, 0.84f, 1.15f));
            echo.SetColor("_Rim", new Color(1f, 0.82f, 1f));
            echo.SetFloat("_RimStrength", 1.1f);
            echo.SetFloat("_Alpha", 0.6f);
            echo.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10; // after the court's water, which would lie over it

            Material shadow = ArenaSceneBuilder.GlowMaterial("HeronShadow", new Color(0.03f, 0.04f, 0.13f), 0.5f);
            shadow.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 5; // it lies on the pool

            GameObject bill = Place(Bill, court);
            bill.transform.position = middle;
            bill.SetActive(false);

            var config = ArenaSceneBuilder.LoadOrCreateAsset<HeronConfig>("Assets/Echo/Config/LanternHeron.asset");
            var heron = holder.AddComponent<LanternHeron>();
            FenlightSceneBuilder.Set(heron, ("_config", config), ("_joinManager", joinManager), ("_middle", new Vector2(middle.x, middle.z)), ("_radius", FenlightSceneBuilder.CourtRadius - 0.7f),
                ("_lanterns", lanterns), ("_animator", animator), ("_clips", TutorialStretchBuilder.LoadClips($"{Folder}/{Name}_Animations.fbx").ToArray()), ("_head", head), ("_bill", end),
                ("_feet", new Object[] { Bone("leg_r_c"), Bone("leg_l_c") }), ("_wingTips", new Object[] { Tip(Bone("feather_r9"), holder.transform, 3f), Tip(Bone("feather_l9"), holder.transform, 3f) }),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()),
                ("_eyes", new Object[] { Eye(1f), Eye(-1f) }), ("_echoMaterial", echo), ("_eyeMaterial", ArenaSceneBuilder.ParryGlintMaterial()),
                ("_flame", flame), ("_plain", plain), ("_foam", foam), ("_waterBill", bill), ("_shadowMaterial", shadow), ("_bar", SaltcoastUpperBuilder.Bar(hud, "The Lantern Heron")));
            return BuildArena(court, heron, joinManager, words, dusk, flame, middle);
        }

        static GameObject Place(string name, Transform holder)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.fbx"), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            return model;
        }

        /// <summary>The end of a bone: the file gives only where each begins. The bill's is where the drawing has it.</summary>
        static Transform Tip(Transform bone, Transform holder, float along = 0f)
        {
            var tip = new GameObject("Tip").transform;
            tip.SetParent(bone, false);

            // Every bone points along its own Y in the file, and lies as drawn: the bill 2.55 m ahead of where its bone begins.
            tip.position = bone.position + bone.up * (along > 0f ? along : 2.55f);
            return tip;
        }

        /// <summary>What swords touch, from one point to another, moving with a bone.</summary>
        static void Touchable(Transform bone, Vector3 from, Vector3 to, float radius)
        {
            var part = new GameObject("Touch").transform;
            part.SetParent(bone, false);
            Vector3 scale = part.lossyScale;
            part.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            part.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, (to - from).normalized));
            var shape = part.gameObject.AddComponent<CapsuleCollider>();
            shape.isTrigger = true;
            shape.radius = radius;
            shape.height = (to - from).magnitude + radius * 2f;
        }

        static HeronArena BuildArena(Transform court, LanternHeron heron, PlayerJoinManager joinManager, Caption words, Dusk dusk, Flame flame, Vector3 middle)
        {
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, middle + new Vector3(0f, 0f, -17.3f), 7f, 0f, MistGateBuilder.Lamps, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, middle + new Vector3(0f, 0f, 17.4f), 7f, 0f, MistGateBuilder.Lamps);

            // From high over the middle, so that the heron is seen coming from every side.
            const string viewPath = "Assets/Echo/Config/FenlightCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 44f;
                config.Distance = 29f;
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
            FenlightSceneBuilder.Set(view, ("_joinManager", joinManager), ("_rig", Object.FindAnyObjectByType<SharedCameraRig>()), ("_config", config));

            Vector2[] places = { new Vector2(-9f, 6f), new Vector2(9f, 6f), new Vector2(0f, 10f) };
            var arena = court.gameObject.AddComponent<HeronArena>();
            FenlightSceneBuilder.Set(arena, ("_joinManager", joinManager), ("_heron", heron), ("_startZ", 155f), ("_wayBack", back), ("_wayOn", on), ("_view", view),
                ("_entryView", GameObject.Find("Gate Overlook").GetComponent<CameraOverlook>()), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_words", words), ("_hint", ""), ("_hintTime", 0f),
                ("_endTime", 4f), ("_dusk", dusk), ("_flame", flame), ("_moth", FenlightFoeBuilder.Load().Item2), ("_places", places.Select(at => middle + new Vector3(at.x, 1.4f, at.y)).ToArray()), ("_shards", ArenaSceneBuilder.DebrisMaterial()));
            return arena;
        }
    }
}
