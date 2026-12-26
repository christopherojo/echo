using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.FenlightSceneBuilder;
using Object = UnityEngine.Object;

namespace Echo.Editor
{
    /// <summary>
    /// The friend on the way: the Lantern Keeper's own model in his kind look, with the clips of Art/Blender/Claude/LanternKeeper/onway.py.
    /// Run <see cref="Build"/> with -executeMethod Echo.Editor.LamplighterBuilder.Build, after the Lantern Keeper's builder and before the stages.
    /// </summary>
    public static class LamplighterBuilder
    {
        const string Source = "Art/Blender/Claude/LanternKeeper", Folder = "Assets/Echo/Art/Characters/LanternKeeper";
        const string ModelPath = Folder + "/LanternKeeper.fbx", FightClips = Folder + "/LanternKeeper_Animations.fbx", ClipsPath = Folder + "/LanternFriend_Animations.fbx";
        const string PrefabFolder = "Assets/Echo/Prefabs/Characters";

        /// <summary>The figure alone (<see cref="LanternFriend"/>), for whoever wants him in a scene.</summary>
        public const string FriendPath = PrefabFolder + "/LanternFriend.prefab";

        static readonly string[] Meshes = { "LK_Body", "LK_KindFace", "LK_KindCloak", "LK_KindHat", "LK_KindLight", "LK_Pole", "LK_Lantern", "LK_SmallLamp" };
        static readonly string[] KeepersClips = { "Idle", "Walk", "TurnR", "TurnL", "HangLamp" };

        [MenuItem("Echo/Build Friend on the Way")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(PrefabFolder);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                LanternKeeperBuilder.Build();
            }

            File.Copy($"{Source}/LanternFriend_Animations.fbx", ClipsPath, true);
            AssetDatabase.ImportAsset(ClipsPath, ImportAssetOptions.ForceUpdate);
            TutorialStretchBuilder.ImportClips(ClipsPath, loop: false);
            BuildFriend();
            LamplighterStages.ImportModels();
            AssetDatabase.SaveAssets();
        }

        /// <summary>His own clips, "Hail" among them, for another model on the same bones.</summary>
        internal static IEnumerable<AnimationClip> Clips() => TutorialStretchBuilder.LoadClips(ClipsPath);

        static void BuildFriend()
        {
            var friend = new GameObject("LanternFriend");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), friend.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // The file looks the other way.
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!Meshes.Contains(skin.name))
                {
                    Object.DestroyImmediate(skin.gameObject);
                    continue;
                }

                skin.enabled = skin.name != "LK_SmallLamp";
                skin.localBounds = new Bounds(skin.localBounds.center, skin.localBounds.size * 1.6f);
                if (skin.name.EndsWith("Light"))
                {
                    skin.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            Animator animator = model.TryGetComponent(out Animator own) ? own : model.AddComponent<Animator>();
            AnimationClip[] clips = TutorialStretchBuilder.LoadClips(FightClips)
                .Where(clip => KeepersClips.Contains(clip.name.Substring(clip.name.LastIndexOf('|') + 1))).Concat(Clips()).ToArray();
            clips.First(clip => clip.name.EndsWith("Idle")).SampleAnimation(model, 0f);
            Set(friend.AddComponent<LanternFriend>(), ("_animator", animator), ("_clips", clips), ("_light", LanternKeeperBuilder.Light()));
            PrefabUtility.SaveAsPrefabAsset(friend, FriendPath);
            Object.DestroyImmediate(friend);
        }

        /// <summary>The friend's figure in the open scene, looking at a place. It does nothing by itself.</summary>
        internal static LanternFriend PlaceFriend(Transform parent, Vector3 at, Vector3 looksAt)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FriendPath) == null)
            {
                Build();
            }

            var friend = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FriendPath), parent);
            Vector3 way = Vector3.ProjectOnPlane(looksAt - at, Vector3.up);
            friend.transform.SetPositionAndRotation(at, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : Quaternion.identity);
            return friend.GetComponent<LanternFriend>();
        }
    }
}
