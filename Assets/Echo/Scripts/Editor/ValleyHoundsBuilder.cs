using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Session;
using Echo.UI;
using Echo.Valley;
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
    /// The two Hounds of the Lost Valley (docs/design/levels/lost-valley.md): seen running along the way ahead all through the stage, and
    /// met on the ring tower's hill. Models and clips are Art/Blender/Claude/ValleyHounds. Called by <see cref="LostValleySceneBuilder"/>.
    /// </summary>
    static class ValleyHoundsBuilder
    {
        const string Source = "Art/Blender/Claude/ValleyHounds";
        const string Folder = "Assets/Echo/Art/Characters/ValleyHounds";
        const string Clips = Folder + "/Hounds_Animations.fbx";
        const string ConfigPath = "Assets/Echo/Config/ValleyHounds.asset";
        static readonly string[] Names = { "HoundDawn", "HoundDusk" };
        static readonly Color[] Lights = { new Color(1f, 0.7f, 0.3f), new Color(0.3f, 0.95f, 0.92f) };

        // From Art/Blender/Claude/LostValleyLand/land.py: the court, where the hill's way comes in and where the way on leaves it.
        static readonly Vector2 Middle = new Vector2(4f, 204f);
        const float Radius = 17.5f, StartZ = 190f;
        internal const float BossScale = 1.65f;
        const float RidgeRunScale = 1.4f;

        internal static HoundsHill Build(PlayerJoinManager joinManager, GameObject hud, Vector3 rest, Material mote, ValleyConfig valley, System.Func<float, float, Vector3> land)
        {
            Import();
            var houndsConfig = ArenaSceneBuilder.LoadOrCreateAsset<HoundsConfig>(ConfigPath);
            houndsConfig.MaxHealth = Mathf.Max(houndsConfig.MaxHealth, 340f);
            houndsConfig.BiteReach = Mathf.Max(houndsConfig.BiteReach, 3.1f);
            houndsConfig.GrabReach = Mathf.Max(houndsConfig.GrabReach, 2.7f);
            houndsConfig.BodyReach = Mathf.Max(houndsConfig.BodyReach, 1.65f);
            houndsConfig.LandReach = Mathf.Max(houndsConfig.LandReach, 3.3f);
            houndsConfig.PounceReach = Mathf.Max(houndsConfig.PounceReach, 3.1f);
            EditorUtility.SetDirty(houndsConfig);

            Transform court = new GameObject("Ring Tower Court").transform;
            Vector3 middle = land(Middle.x, Middle.y);
            ValleyHounds hounds = BuildPair(court, joinManager, hud, middle, rest);
            BuildRuns(joinManager, valley, mote, land);
            return BuildHill(court, hounds, joinManager, hud, middle, land);
        }

        static void Import()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            foreach (string name in Names)
            {
                CharacterBuilder.CopyModel(Source, Folder, name);
                Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{name}.materials.json", $"{Folder}/Materials");
                var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{name}.fbx");
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.preserveHierarchy = true;
                HighmarchFoeBuilder.ImportShape(importer, materials);
            }

            File.Copy($"{Source}/Hounds_Animations.fbx", Clips, true);
            AssetDatabase.ImportAsset(Clips, ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(Clips, loop: false);
        }

        /// <summary>
        /// A dog's model on a holder that the game moves. Checks the exported rig's head-vs-rump local Z axis so both
        /// robotic hounds strictly face holder +Z (fixing backwards running, PT-47) and scales them to imposing boss size
        /// while keeping paws firmly grounded at y = 0.
        /// </summary>
        static Animator Body(int index, Transform holder, float scale)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Names[index]}.fbx"), holder);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale *= scale;

            // Verify actual bone orientation in holder local space: Blender +Y exports as Unity -Z, so rotate 180° around Y if head is behind rump.
            Transform[] bones = model.GetComponentsInChildren<Transform>(true);
            Transform head = bones.FirstOrDefault(b => b.name == "head");
            Transform rump = bones.FirstOrDefault(b => b.name == "rump");
            if (head == null || rump == null || holder.InverseTransformPoint(head.position).z < holder.InverseTransformPoint(rump.position).z)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            }

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // It leaps and rolls far from where it rests.
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2.5f);
                if (renderer.name.EndsWith("Flame"))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            return model.TryGetComponent(out Animator animator) ? animator : model.AddComponent<Animator>();
        }

        static ValleyHounds BuildPair(Transform court, PlayerJoinManager joinManager, GameObject hud, Vector3 middle, Vector3 rest)
        {
            GameObject root = Child("Hounds", court, middle);
            var holders = new Object[2];
            var animators = new Object[2];
            var touchables = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject holder = Child(i == 0 ? "Hound of the Morning" : "Hound of the Night", root.transform, middle);
                animators[i] = Body(i, holder.transform, BossScale);
                var body = holder.AddComponent<BoxCollider>();
                body.isTrigger = true;
                body.center = new Vector3(0f, 1.05f * BossScale, 0.1f * BossScale);
                body.size = new Vector3(1.05f * BossScale, 1.5f * BossScale, 2.35f * BossScale);
                holders[i] = holder.transform;
                touchables[i] = body;
            }

            Material shade = MillToSaltcoastBuilder.ModelMaterial("LV_houndShade", "Echo/Memory", "Assets/Echo/Art/Environments/LostValleyLand");
            shade.SetColor("_Deep", new Color(0.46f, 0.36f, 0.86f));
            shade.SetColor("_Bright", new Color(0.7f, 0.6f, 1f));
            shade.SetColor("_Rim", new Color(0.92f, 0.86f, 1f));
            shade.SetFloat("_Alpha", 0.32f);
            shade.SetFloat("_RimStrength", 1f);
            EditorUtility.SetDirty(shade);

            var hounds = root.AddComponent<ValleyHounds>();
            BossBar bar = SaltcoastUpperBuilder.Bar(hud, "The Two Hounds");
            bar.name = "Hounds Bar";
            Set(hounds, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<HoundsConfig>(ConfigPath)), ("_joinManager", joinManager), ("_middle", Middle), ("_radius", Radius),
                ("_rest", new Vector2(rest.x, rest.z)), ("_restHeading", 160f), ("_holders", holders), ("_animators", animators), ("_touchables", touchables),
                ("_clips", TutorialStretchBuilder.LoadClips(Clips).Cast<Object>().ToArray()), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()), ("_memory", shade), ("_bar", bar));
            for (int i = 0; i < 2; i++)
            {
                Set(((Transform)holders[i]).gameObject.AddComponent<HoundBody>(), ("_pair", hounds), ("_index", i));
            }

            return hounds;
        }

        /// <summary>All through the stage they are seen ahead, running the way you will go, never close.</summary>
        static void BuildRuns(PlayerJoinManager joinManager, ValleyConfig valley, Material mote, System.Func<float, float, Vector3> land)
        {
            Transform runs = new GameObject("Hounds Running Ahead").transform;
            // Up the hill's way on the far side of the deep, seen from the bell bank and from the market; then over the court and away.
            (string name, Vector2 from, float reach, Vector2[] way)[] all =
            {
                ("From the Bell", new Vector2(0f, 34f), 9f, new[] { new Vector2(-34f, 150f), new Vector2(-18f, 154f), new Vector2(-4f, 158f), new Vector2(-8f, 167f), new Vector2(-15f, 174f), new Vector2(-13f, 183f) }),
                ("From the Market", new Vector2(23f, 103f), 10f, new[] { new Vector2(30f, 150f), new Vector2(14f, 154f), new Vector2(0f, 160f), new Vector2(-8f, 167f), new Vector2(-15f, 174f), new Vector2(-13f, 183f), new Vector2(-5f, 189f) }),
                ("From the North Bank", new Vector2(0f, 156f), 6f, new[] { new Vector2(-8f, 167f), new Vector2(-15f, 174f), new Vector2(-13f, 183f), new Vector2(-5f, 189f), new Vector2(2f, 194f), new Vector2(4f, 206f), new Vector2(8f, 220f), new Vector2(11f, 226f) }),
            };

            AnimationClip run = TutorialStretchBuilder.LoadClips(Clips).First(clip => clip.name == "Run");
            foreach ((string name, Vector2 from, float reach, Vector2[] way) in all)
            {
                GameObject root = Child(name, runs, land(from.x, from.y));
                var animators = new Object[2];
                for (int i = 0; i < 2; i++)
                {
                    GameObject holder = Child(Names[i], root.transform, land(way[0].x, way[0].y));
                    animators[i] = Body(i, holder.transform, RidgeRunScale);
                }

                var hounds = root.AddComponent<HoundsRun>();
                Set(hounds, ("_joinManager", joinManager), ("_config", valley), ("_places", way.Select(at => land(at.x, at.y)).ToArray()), ("_reach", reach), ("_hounds", animators), ("_run", run), ("_moteMaterial", mote));
                var serialized = new SerializedObject(hounds);
                Fill(serialized.FindProperty("_lights"), 2, (item, i) => item.colorValue = Lights[i]);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static HoundsHill BuildHill(Transform court, ValleyHounds hounds, PlayerJoinManager joinManager, GameObject hud, Vector3 middle, System.Func<float, float, Vector3> land)
        {
            // In from the south-west where the hill's way comes up, on to the north-east where the last of the morning waits.
            Material glow = TideLockSceneBuilder.Glow();
            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, land(-5.8f, 188.4f), 8f, Mathf.Atan2(7f, 5f) * Mathf.Rad2Deg, glow);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, land(8.8f, 221.6f), 7.5f, Mathf.Atan2(3f, 6f) * Mathf.Rad2Deg, glow);

            const string viewPath = "Assets/Echo/Config/LostValleyCourtView.asset";
            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(viewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(viewPath);
            if (made)
            {
                config.Pitch = 46f;
                config.Distance = 27f;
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

            GameObject crownObj = Child("Hounds Crown Piece", court, middle);
            var crownDrop = crownObj.AddComponent<BossCrownDrop>();
            Set(crownDrop,
                ("_joinManager", joinManager),
                ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()),
                ("_pieceTitle", "CROWN PIECE RECOVERED"),
                ("_pieceSubtitle", "The Two Hounds rest by the pear tree — 8 of 9 crown fragments restored."),
                ("_filledShards", 8),
                ("_totalShards", 9));

            Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(one => one.type == LightType.Directional);
            Caption words = WarFrontSceneBuilder.CreateCaption(hud.transform, "Valley Message", 1f, -225f);
            var hill = court.gameObject.AddComponent<HoundsHill>();
            Set(hill, ("_joinManager", joinManager), ("_hounds", hounds), ("_crownDrop", crownDrop), ("_startZ", StartZ), ("_wayBack", back), ("_wayOn", on), ("_view", view),
                ("_entryView", GameObject.Find("NorthBank Overlook").GetComponent<CameraOverlook>()), ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_words", words),
                ("_hint", ""), ("_hintTime", 0f), ("_endTime", 1.5f));
            if (sun != null)
            {
                Set(hill, ("_sun", sun));
            }

            return hill;
        }
    }
}
