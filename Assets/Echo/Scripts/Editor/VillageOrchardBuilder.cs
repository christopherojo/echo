using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Arena;
using Echo.Awakening;
using Echo.Enemies;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Editor
{
    /// <summary>
    /// The road past the stone bridge (docs/gameplay/opening/CLAUDE_NEXT.md): the Forgotten Village with its looping villagers
    /// and two houses to walk into, the orchard court with one fight against the existing enemies, and the way on to the mill.
    /// The ground, the houses and their boxes are <see cref="AwakeningSceneBuilder"/>'s. Called by
    /// <see cref="TutorialStretchBuilder"/>.
    /// </summary>
    public static class VillageOrchardBuilder
    {
        public const string VillagersFolder = "Assets/Echo/Art/Characters/Villagers";
        public const string FightConfigPath = "Assets/Echo/Config/Orchard/OrchardFight.asset";
        public const string PackConfigPath = "Assets/Echo/Config/Orchard/OrchardPack.asset";
        public const string OrchardRootName = "Orchard Crossing";

        const string ActorsSource = "Art/Blender/ForgottenVillage/Actors";
        /// <summary>Villagers from Art/Blender/ForgottenVillage/actors.json: where each repeats its chore, and its facing.</summary>
        public static readonly (string Name, Vector3 Position, float Yaw)[] Villagers =
        {
            ("PearSeller", new Vector3(9.88f, 0f, 130.1f), 90f),
            ("Baker", new Vector3(16.14f, 0f, 129f), -90f),
            ("Gardener", new Vector3(16f, 0f, 141f), -90f),
            ("Host", new Vector3(20.79f, 0.04f, 137.73f), -90f),
            ("Visitor", new Vector3(17.28f, 0.045f, 137f), -90f),
        };

        /// <summary>
        /// The houses that stand open. While somebody is inside, the module with the roof and the upper half of the front thins out
        /// (PT-16); floor, walls and furniture are another one and stay as they are.
        /// </summary>
        public static readonly (string Name, Rect Area, string Roof)[] EnterableHouses =
        {
            ("House West 125", Blockout.Area(1.7f, 7.4f, 122.3f, 127.7f), "WK_WestRoof"),
            ("Open Cottage", Blockout.Area(18.6f, 24.3f, 134.3f, 139.7f), "WK_CottageRoof"),
        };

        /// <summary>The walled court of the orchard fight. Its two openings lie where the land's walls leave them.</summary>
        public static readonly Rect FightCourt = Blockout.Area(-1f, 27f, 162f, 182f);

        /// <summary>Middle, z and width of the court's openings (places.json, "orchard in" and "orchard out").</summary>
        internal static readonly Vector3 WayIn = new Vector3(14.05f, 161.7f, 10.9f), WayOut = new Vector3(12.75f, 182.3f, 8.3f);

        static readonly Vector3 PipbackEntrance = new Vector3(13f, 0f, 176.5f);
        public static readonly Vector3 FightCentre = new Vector3(13f, 0f, 167f);

        public static void ImportAssets()
        {
            MillToSaltcoastBuilder.ImportAssets();
            TideLockSceneBuilder.ImportSpring();
            if (Directory.Exists(ActorsSource))
            {
                foreach (string source in Directory.GetFiles(ActorsSource, "*.fbx"))
                {
                    string destination = $"{VillagersFolder}/{Path.GetFileName(source)}";
                    if (TutorialStretchBuilder.CopyIfChanged(source.Replace('\\', '/'), destination))
                    {
                        TutorialStretchBuilder.ImportClips(destination, loop: true);
                    }
                }
            }
        }

        /// <summary>Builds the village and the orchard; returns the mill's scenery root (for the camera's occlusion fade).</summary>
        internal static GameObject Build(SharedAssets assets, PlayerJoinManager joinManager, GameObject hud, Transform tutorialRoot, GameObject houses)
        {
            OpenHouses(tutorialRoot, houses.transform, joinManager);
            PlaceVillagers(tutorialRoot);
            BuildOrchard(new GameObject(OrchardRootName).transform, assets, joinManager);
            BuildSpring(tutorialRoot, joinManager);
            return MillToSaltcoastBuilder.Build(assets, joinManager, hud, tutorialRoot);
        }

        // ---- Village ----------------------------------------------------------------------------------------------

        static void OpenHouses(Transform root, Transform houses, PlayerJoinManager joinManager)
        {
            foreach ((string name, Rect area, string roof) in EnterableHouses)
            {
                var reveal = new GameObject($"Interior Reveal - {name}").AddComponent<InteriorReveal>();
                reveal.transform.SetParent(root, false);
                var serialized = new SerializedObject(reveal);
                serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
                serialized.FindProperty("_interior").boundsValue = new Bounds(
                    new Vector3(area.center.x, 1f, area.center.y), new Vector3(area.width, 4f, area.height));
                serialized.FindProperty("_semiTransparentFade").boolValue = true;
                serialized.FindProperty("_fadedAlpha").floatValue = 0.2f;
                serialized.FindProperty("_fadeSpeed").floatValue = 5.5f;
                TutorialStretchBuilder.SetArray(serialized.FindProperty("_hideWhileInside"), houses.Find(roof).GetComponentsInChildren<Renderer>());
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AddSmallLight(root, "House West Hearth Glow", new Vector3(5.6f, 1.2f, 127f), new Color(1.48f, 0.92f, 0.42f), 7.2f);
        }

        static void PlaceVillagers(Transform root)
        {
            Material lilac = VillagerMaterial();
            var parent = new GameObject("Villagers").transform;
            parent.SetParent(root, false);
            for (int i = 0; i < Villagers.Length; i++)
            {
                (string name, Vector3 position, float yaw) = Villagers[i];
                string path = $"{VillagersFolder}/{name}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                AnimationClip[] clips = TutorialStretchBuilder.LoadClips(path);
                if (model == null || clips.Length == 0)
                {
                    Debug.LogWarning($"[Echo] Villager {name} missing ({path}); skipped.");
                    continue;
                }

                // A stationary wrapper; the clip's root bone carries any walking (the visitor's trip to the door and back).
                var wrapper = new GameObject(name).transform;
                wrapper.SetParent(parent, false);
                wrapper.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                // Exported facing -Z, like the memories: one turn on an axis wrapper the clip never touches.
                var axis = new GameObject(name + " Axis").transform;
                axis.SetParent(wrapper, false);
                axis.localRotation = Quaternion.Euler(0f, 180f, 0f);
                GameObject instance = TutorialStretchBuilder.InstantiateVisual(model, axis, name + " Model", lilac);
                Animator animator = instance.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var actor = wrapper.gameObject.AddComponent<LoopingActor>();
                var serialized = new SerializedObject(actor);
                serialized.FindProperty("_animator").objectReferenceValue = animator;
                serialized.FindProperty("_clip").objectReferenceValue = clips[0];
                serialized.FindProperty("_phase").floatValue = 0.23f * i % 1f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Material VillagerMaterial()
        {
            string path = $"{VillagersFolder}/Villager.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
            {
                ArenaSceneBuilder.EnsureFolder(VillagersFolder);
                material = new Material(Shader.Find("Echo/Memory"));
                material.name = "Villager";
            }

            AwakeningSceneBuilder.ConfigureMemoryMaterial(material, new Color(0.42f, 0.24f, 0.68f), new Color(0.86f, 0.74f, 1f), 0.74f);
            if (created)
            {
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        // ---- Orchard Crossing ---------------------------------------------------------------------------------------

        static void BuildOrchard(Transform orchard, SharedAssets assets, PlayerJoinManager joinManager)
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<WaveConfig>(FightConfigPath, created =>
            {
                // Everybody who comes for two; the pack config says who of them waits, and who stays away from one player. The "boss" is the Pipback.
                created.Waves = new[] { new Wave { Lungers = 4, Spitters = 1 }, new Wave { Lungers = 3, Spitters = 1, Boss = true } };
                created.FirstWaveDelay = 0.5f;
                created.IntermissionTime = 1.35f;
                created.ResultTime = 2.5f;
                created.StartPadRadius = 5f;
                created.ClearedBanner = "";
                created.RestartAfterClear = false;
            });

            var fightRoot = new GameObject("Orchard Fight");
            fightRoot.transform.SetParent(orchard, false);
            fightRoot.transform.position = FightCentre;
            var pad = new GameObject("Trigger").transform;
            pad.SetParent(fightRoot.transform, false);

            // While the fight runs, the way back and the way on close; they open when it is won.
            // The one behind stands between the camera and the fight: its mist is only as high as somebody's hips.
            GameObject Gate(string name, Vector3 at, float high) =>
                MistGateBuilder.Build(name, fightRoot.transform, new Vector3(at.x, 0f, at.y), at.z, high);

            GameObject entry = Gate("Gate Behind", WayIn, 1.4f);
            GameObject exit = Gate("Gate Ahead", WayOut, 3f);
            foreach (GameObject gate in new[] { entry, exit })
            {
                gate.SetActive(false);
            }

            Vector3[] spawns =
            {
                new Vector3(8f, 0f, 177f), new Vector3(18f, 0f, 177f), new Vector3(13f, 0f, 179.5f), new Vector3(10.5f, 0f, 174f),
            };

            WaveArena arena = ArenaSceneBuilder.CreateEncounter(fightRoot, config, joinManager, assets, pad, spawns, PipbackEntrance, new[] { entry, exit });
            Rect court = FightCourt;
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("_area").boundsValue = new Bounds(new Vector3(court.center.x, 1f, court.center.y), new Vector3(court.width, 4f, court.height));
            serialized.FindProperty("_bossPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Enemy>(LostValleyFoeBuilder.PipbackPrefabPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var pack = new SerializedObject(fightRoot.AddComponent<OrchardPack>());
            pack.FindProperty("_config").objectReferenceValue = ArenaSceneBuilder.LoadOrCreateAsset<OrchardPackConfig>(PackConfigPath);
            pack.FindProperty("_joinManager").objectReferenceValue = joinManager;
            pack.FindProperty("_arena").objectReferenceValue = arena;
            TutorialStretchBuilder.SetArray(pack.FindProperty("_entrances"),
                fightRoot.GetComponentsInChildren<Transform>().Where(at => at.name.StartsWith("Spawn ")).ToArray());
            pack.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>An Echo Spring beside the road over the knoll, so players enter the Mill Hare's fight with echo charges ready.</summary>
        static void BuildSpring(Transform root, PlayerJoinManager joinManager)
        {
            var at = new Vector3(6f, 1.56f, 193f);
            Transform spring = TideLockSceneBuilder.BuildSpring(at, TideLockSceneBuilder.Config(), joinManager);
            spring.SetParent(root, false);
            AddSmallLight(root, "Mill Gate Spring Glow", at + Vector3.up, new Color(0.55f, 0.92f, 1.35f), 6.5f);
        }

        static void AddSmallLight(Transform parent, string name, Vector3 at, Color color, float reach)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var lamp = go.AddComponent<SmallLight>();
            var so = new SerializedObject(lamp);
            so.FindProperty("_color").colorValue = color;
            so.FindProperty("_reach").floatValue = reach;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
