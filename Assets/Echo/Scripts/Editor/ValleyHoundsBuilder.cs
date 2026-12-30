using System.Collections.Generic;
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
using UnityEngine.UI;
using static Echo.Editor.FenlightSceneBuilder;
using static Echo.Editor.HighmarchSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The two Hounds under the Lost Valley's ring tower. Models and clips are Art/Blender/Claude/ValleyHounds: two shapes on the same
    /// bones, and one file of clips for both. <see cref="Build"/> makes the prefabs, <see cref="Place"/> puts the fight into the open scene.
    /// </summary>
    public static class ValleyHoundsBuilder
    {
        const string Source = "Art/Blender/Claude/ValleyHounds";
        const string Folder = "Assets/Echo/Art/Characters/ValleyHounds";
        const string ClipsPath = Folder + "/Hounds_Animations.fbx";
        const string PrefabFolder = "Assets/Echo/Prefabs/Bosses";
        const string ConfigPath = "Assets/Echo/Config/ValleyHounds.asset";
        const string ViewPath = "Assets/Echo/Config/LostValleyCourtView.asset";
        const float Radius = 17.5f;

        // From Art/Blender/Claude/LostValleyLand/land.py: the arches behind the court, and the pear tree.
        static readonly Vector3[] Perches = { new Vector3(-3.6f, 26.4f, 224f), new Vector3(3.4f, 26.4f, 225.4f) };
        static readonly Vector3 Home = new Vector3(-6.6f, 19f, 214.6f);
        const float HomeHeading = 128f;

        static readonly Color Gold = new Color(1f, 0.72f, 0.28f), Blue = new Color(0.25f, 0.88f, 0.86f);

        [MenuItem("Echo/Build Valley Hounds")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(PrefabFolder);
            ArenaSceneBuilder.LoadOrCreateAsset<HoundsConfig>(ConfigPath);
            CharacterBuilder.CopyModel(Source, Folder, "HoundDawn");
            CharacterBuilder.CopyModel(Source, Folder, "HoundDusk");
            CharacterBuilder.CopyModel(Source, Folder, "Hounds");
            TutorialStretchBuilder.ImportClips(ClipsPath, loop: false);
            BuildHound("HoundDawn", "DA", Gold, new Color(0.62f, 0.4f, 0.2f), new Color(1f, 0.88f, 0.62f), new Color(1f, 0.84f, 0.5f));
            BuildHound("HoundDusk", "DU", Blue, new Color(0.2f, 0.18f, 0.52f), new Color(0.56f, 0.74f, 1f), new Color(0.4f, 0.95f, 0.95f));
            AssetDatabase.SaveAssets();
        }

        static void BuildHound(string name, string prefix, Color light, Color deep, Color bright, Color rim)
        {
            Dictionary<string, Material> materials = CharacterBuilder.BuildMaterials($"{Folder}/{name}.materials.json", $"{Folder}/Materials");
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{Folder}/{name}.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            HighmarchFoeBuilder.ImportShape(importer, materials);

            Material memory = MillToSaltcoastBuilder.ModelMaterial($"{prefix}_memory", "Echo/Memory", $"{Folder}/Materials");
            memory.SetColor("_Deep", deep);
            memory.SetColor("_Bright", bright);
            memory.SetColor("_Rim", rim);
            memory.SetFloat("_Alpha", 0.24f);
            memory.SetFloat("_RimStrength", 0.9f);
            EditorUtility.SetDirty(memory);

            var hound = new GameObject(name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.fbx"), hound.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform Bone(string bone) => bones.First(one => one.name == bone);
            FaceForward(model.transform, hound.transform);
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.localBounds = new Bounds(renderer.localBounds.center, renderer.localBounds.size * 2f);
            }

            Vector3 heart = hound.transform.InverseTransformPoint(Bone("heart").position), head = hound.transform.InverseTransformPoint(Bone("head").position);
            Debug.Log($"[Echo] {name}: heart {heart}, head {head}, right paw {hound.transform.InverseTransformPoint(Bone("toe_f_r").position)}");
            Animator animator = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            Renderer[] flames = model.GetComponentsInChildren<Renderer>().Where(one => one.name.EndsWith("Flame")).ToArray();
            foreach (Renderer flame in flames)
            {
                flame.shadowCastingMode = ShadowCastingMode.Off;
                flame.receiveShadows = false;
            }

            // Its plates: head, chest, back and rump. As drawn; the whole dog grows by HoundsConfig.Size when it wakes.
            var body = hound.AddComponent<BoxCollider>();
            body.isTrigger = true;
            body.center = new Vector3(0f, 0.95f, 0.15f);
            body.size = new Vector3(0.8f, 1.7f, 2.5f);

            // The open ribs stick out to both sides, so that a blade from there reaches them first.
            GameObject ribs = Child("Ribs", hound.transform, new Vector3(0f, 1.16f, 0f));
            var opening = ribs.AddComponent<BoxCollider>();
            opening.isTrigger = true;
            opening.size = new Vector3(1.3f, 1f, 1f);

            var part = hound.AddComponent<ValleyHound>();
            Set(part, ("_animator", animator), ("_clips", TutorialStretchBuilder.LoadClips(ClipsPath).ToArray()), ("_body", body), ("_ribs", opening), ("_heart", Bone("heart")),
                ("_heartShape", model.GetComponentsInChildren<Renderer>().First(one => one.name.EndsWith("Heart"))), ("_jaw", Bone("jaw")), ("_memory", memory), ("_forgotten", flames.Cast<Object>().ToArray()),
                ("_light", light), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_glintMaterial", ArenaSceneBuilder.ParryGlintMaterial()));
            Set(ribs.AddComponent<HoundRibs>(), ("_hound", part));
            PrefabUtility.SaveAsPrefabAsset(hound, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(hound);
        }

        /// <summary>The file may face the other way.</summary>
        static void FaceForward(Transform model, Transform holder)
        {
            Transform head = model.GetComponentsInChildren<Transform>().First(one => one.name == "head");
            if (holder.InverseTransformPoint(head.position).z < 0f)
            {
                model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;
            }
        }

        // ---- In the scene ---------------------------------------------------------------------------------------------------

        /// <summary>The whole fight, in the Lost Valley's court. <paramref name="morning"/> is told when it is over.</summary>
        public static HoundsCourt Place(PlayerJoinManager joinManager, GameObject hud, Vector3 middle, ValleyMorning morning)
        {
            Build();
            Transform court = new GameObject("Hounds' Court").transform;
            ValleyHounds both = PlaceHounds(court, middle, Radius, Perches, Home, HomeHeading, joinManager, hud, guest: false);

            GameObject back = SaltcoastUpperBuilder.Barrier("Way Back", court, new Vector3(2f, middle.y, 186.8f), 7f, 0f, MistGateBuilder.Valley, low: true);
            GameObject on = SaltcoastUpperBuilder.Barrier("Way On", court, new Vector3(8.4f, middle.y, 221.4f), 9f, 14f, MistGateBuilder.Valley);

            bool made = AssetDatabase.LoadAssetAtPath<OverlookConfig>(ViewPath) == null;
            var config = ArenaSceneBuilder.LoadOrCreateAsset<OverlookConfig>(ViewPath);
            if (made)
            {
                config.Pitch = 34f;
                config.Distance = 18f;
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

            // The ground says something through a caption; this fight has nothing to say.
            Caption silent = Caption.CreateRuntime(hud.transform, "Silent", new Vector2(0.5f, 0f), Vector2.zero);
            silent.Show("");

            var arena = court.gameObject.AddComponent<HoundsCourt>();
            Set(arena, ("_joinManager", joinManager), ("_startZ", middle.z - 13.5f), ("_wayBack", back), ("_wayOn", on), ("_view", view), ("_entryView", GameObject.Find("NorthBank Overlook").GetComponent<CameraOverlook>()),
                ("_group", Object.FindAnyObjectByType<CinemachineTargetGroup>()), ("_middleWeight", 0.8f), ("_words", silent), ("_hint", ""), ("_hintTime", 0f), ("_endTime", 9.5f),
                ("_hounds", both), ("_morning", morning), ("_sun", AtmosphereBuilder.Sun()), ("_camera", GameObject.FindWithTag("MainCamera").GetComponent<Camera>()));
            return arena;
        }

        /// <summary>The two of them and their bar; their prefabs are made by <see cref="Build"/>.</summary>
        /// <param name="home">Where they lie down when it is over, and which way they look there.</param>
        /// <param name="guest">Away from their court: the camera there isn't theirs to turn.</param>
        internal static ValleyHounds PlaceHounds(Transform court, Vector3 middle, float radius, Vector3[] perches, Vector3 home, float homeHeading, PlayerJoinManager joinManager, GameObject hud, bool guest)
        {
            GameObject pair = Child("Hounds", court, middle);
            var hounds = new List<Object>();
            foreach (string name in new[] { "HoundDawn", "HoundDusk" })
            {
                var hound = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab"), pair.transform);
                hound.transform.position = middle;
                hounds.Add(hound.GetComponent<ValleyHound>());
            }

            var both = pair.AddComponent<ValleyHounds>();
            Set(both, ("_config", ArenaSceneBuilder.LoadOrCreateAsset<HoundsConfig>(ConfigPath)), ("_joinManager", joinManager), ("_hounds", hounds.ToArray()), ("_middle", new Vector2(middle.x, middle.z)),
                ("_radius", radius), ("_isGuest", guest), ("_perches", perches), ("_home", home), ("_homeHeading", homeHeading), ("_debrisMaterial", ArenaSceneBuilder.DebrisMaterial()), ("_bar", Bar(hud)));

            return both;
        }

        /// <summary>
        /// All through the stage they are seen ahead, on the ridges and then on the very way the party will go. After <see cref="Place"/>,
        /// which imports them.
        /// </summary>
        public static void PlaceRuns(PlayerJoinManager joinManager, ValleyConfig valley, Material mote, string land)
        {
            (string name, Vector2 near, float reach, Vector2[] corners)[] runs =
            {
                // Over the meadow to the bell; round the back of the mill's court; up the hill before the last bridge. All where the camera looks.
                ("On the Pear Road", new Vector2(-7f, -9f), 5f, new[] { new Vector2(24f, 6f), new Vector2(14f, 11f), new Vector2(5f, 15f), new Vector2(-2f, 19f), new Vector2(-4f, 26f), new Vector2(0f, 33f) }),
                ("Past the Mill", new Vector2(-44f, 60f), 7f, new[] { new Vector2(-56.5f, 68f), new Vector2(-53.5f, 73f), new Vector2(-47f, 75.6f), new Vector2(-40.5f, 74.6f), new Vector2(-36f, 70.5f), new Vector2(-34.6f, 66f) }),
                ("Up the Hill", new Vector2(0f, 157f), 6f, new[] { new Vector2(26f, 172f), new Vector2(14f, 174f), new Vector2(4f, 172f), new Vector2(-6f, 171f), new Vector2(-13f, 173f), new Vector2(-17f, 180f), new Vector2(-14f, 187f), new Vector2(-7f, 190f), new Vector2(1f, 194f) }),
            };

            AnimationClip run = TutorialStretchBuilder.LoadClips(ClipsPath).First(clip => clip.name.Substring(clip.name.LastIndexOf('|') + 1) == "Run");
            float size = ArenaSceneBuilder.LoadOrCreateAsset<HoundsConfig>(ConfigPath).Size;
            Transform all = new GameObject("Hounds Running Ahead").transform;
            foreach ((string name, Vector2 near, float reach, Vector2[] corners) in runs)
            {
                GameObject root = Child(name, all, OnLand(near.x, near.y, land));
                Vector3[] places = Trail(corners, land);
                var animators = new List<Object>();
                foreach (string dog in new[] { "HoundDawn", "HoundDusk" })
                {
                    GameObject holder = Child(dog, root.transform, places[0]);
                    holder.transform.localScale = Vector3.one * size;
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{dog}.fbx"), holder.transform);
                    PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    FaceForward(model.transform, holder.transform);
                    animators.Add(model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>());
                }

                var hounds = root.AddComponent<HoundsRun>();
                Set(hounds, ("_joinManager", joinManager), ("_config", valley), ("_places", places), ("_reach", reach), ("_hounds", animators.ToArray()), ("_run", run), ("_moteMaterial", mote));
                var serialized = new SerializedObject(hounds);
                SerializedProperty lights = serialized.FindProperty("_lights");
                lights.arraySize = 2;
                lights.GetArrayElementAtIndex(0).colorValue = Gold;
                lights.GetArrayElementAtIndex(1).colorValue = Blue;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>A place every metre between the corners, rounded off, on the ground and not on what stands on it.</summary>
        static Vector3[] Trail(Vector2[] corners, string land)
        {
            var row = new List<Vector2>();
            for (int i = 1; i < corners.Length; i++)
            {
                int steps = Mathf.Max(1, Mathf.RoundToInt((corners[i] - corners[i - 1]).magnitude));
                for (int k = i == 1 ? 0 : 1; k <= steps; k++)
                {
                    row.Add(Vector2.Lerp(corners[i - 1], corners[i], (float)k / steps));
                }
            }

            // They also run where it is too steep to stand.
            float Ground(Vector2 at) => Physics.RaycastAll(new Vector3(at.x, 90f, at.y), Vector3.down, 130f).Where(hit => hit.collider.transform.root.name == land).Max(hit => hit.point.y);

            // At its ends a place has fewer neighbours, the same number on both sides.
            IEnumerable<int> Around(int i, int reach)
            {
                int near = Mathf.Min(reach, Mathf.Min(i, row.Count - 1 - i));
                return Enumerable.Range(i - near, near * 2 + 1);
            }

            Vector2[] rounded = row.Select((_, i) => Around(i, 3).Aggregate(Vector2.zero, (sum, k) => sum + row[k]) / Around(i, 3).Count()).ToArray();
            float[] ground = rounded.Select(Ground).ToArray();
            float[] bare = ground.Select((_, i) => Around(i, 4).Select(k => ground[k]).OrderBy(y => y).ElementAt(Around(i, 4).Count() / 2)).ToArray();
            return rounded.Select((at, i) => new Vector3(at.x, Around(i, 2).Average(k => bare[k]), at.y)).ToArray();
        }

        /// <summary>Two halves that meet in the middle, without a name.</summary>
        static HoundsBar Bar(GameObject hud)
        {
            var bar = new GameObject("Hounds Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(hud.transform, false);
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 60f);
            // As wide as the lower two players' own bars leave free.
            bar.sizeDelta = new Vector2(820f, 24f);
            var fills = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                Image back = Part("Back", bar, new Color(0.08f, 0.05f, 0.12f, 0.62f));
                back.rectTransform.anchorMin = new Vector2(i * 0.5f, 0f);
                back.rectTransform.anchorMax = new Vector2(0.5f + i * 0.5f, 1f);
                back.rectTransform.offsetMin = new Vector2(i == 0 ? 0f : 5f, 0f);
                back.rectTransform.offsetMax = new Vector2(i == 0 ? -5f : 0f, 0f);
                RectTransform room = new GameObject("Room", typeof(RectTransform)).GetComponent<RectTransform>();
                room.SetParent(back.transform, false);
                room.anchorMin = Vector2.zero;
                room.anchorMax = Vector2.one;
                room.offsetMin = new Vector2(3f, 3f);
                room.offsetMax = new Vector2(-3f, -3f);
                Image fill = Part(i == 0 ? "Dawn" : "Dusk", room, i == 0 ? Gold : Blue);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                fills[i] = fill;
            }

            var component = bar.gameObject.AddComponent<HoundsBar>();
            Set(component, ("_fills", fills));
            bar.gameObject.SetActive(false);
            return component;

            static Image Part(string name, Transform parent, Color color)
            {
                Image image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
                image.rectTransform.SetParent(parent, false);
                image.rectTransform.anchorMin = Vector2.zero;
                image.rectTransform.anchorMax = Vector2.one;
                image.color = color;
                image.raycastTarget = false;
                return image;
            }
        }
    }
}
