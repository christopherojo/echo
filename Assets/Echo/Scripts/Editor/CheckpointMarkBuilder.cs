using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Level;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Brings in the checkpoint marks modelled in Art/Blender/Claude/Checkpoints and fills Resources/CheckpointMarks with one for each
    /// stage. Run with -executeMethod Echo.Editor.CheckpointMarkBuilder.Build; no stage has to be built again for it.
    /// </summary>
    public static class CheckpointMarkBuilder
    {
        const string Source = "Art/Blender/Claude/Checkpoints";
        const string Folder = "Assets/Echo/Art/Environments/Checkpoints";
        const string AssetPath = "Assets/Echo/Resources/CheckpointMarks.asset";

        [Serializable]
        sealed class Mark
        {
            public string scene;
            public string model;
            public float x;
            public float y;
            public float z;
            public float size;
        }

        [Serializable]
        sealed class Marks
        {
            public Mark[] marks;
        }

        [MenuItem("Echo/Build Checkpoint Marks")]
        public static void Build()
        {
            ArenaSceneBuilder.EnsureFolder(Folder);
            ArenaSceneBuilder.EnsureFolder("Assets/Echo/Resources");
            var materials = new Dictionary<string, Material>
            {
                ["CM_painted"] = MillToSaltcoastBuilder.PaintedMaterial("CM_painted", outlined: true, Folder),
                ["CM_leafy"] = MillToSaltcoastBuilder.PaintedMaterial("CM_leafy", outlined: false, Folder),
                ["CM_flame"] = HighmarchSceneBuilder.Unshaded("CM_flame", Color.white, Folder),
            };
            foreach (string path in Directory.GetFiles($"{Source}/FBX", "CM_*.fbx"))
            {
                MillToSaltcoastBuilder.ImportModel($"{Source}/FBX/{Path.GetFileName(path)}", $"{Folder}/{Path.GetFileName(path)}", materials);
            }

            var asset = ArenaSceneBuilder.LoadOrCreateAsset<CheckpointMarks>(AssetPath);
            asset.Flame = Prefab("CM_Flame");
            asset.Stands = JsonUtility.FromJson<Marks>(File.ReadAllText($"{Source}/marks.json")).marks.Select(mark => new CheckpointMarks.Stand
            {
                Scene = mark.scene,
                Model = Prefab(mark.model),
                Flame = new Vector3(mark.x, mark.y, mark.z),
                Size = mark.size,
            }).ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] {asset.Stands.Length} checkpoint marks ready.");
        }

        /// <summary>The model and what grows or hangs on it, below one root that code may turn and scale.</summary>
        static GameObject Prefab(string name)
        {
            var root = new GameObject(name);
            foreach (string part in new[] { name, $"{name}_soft" })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{part}.fbx");
                if (model != null)
                {
                    PrefabUtility.InstantiatePrefab(model, root.transform);
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
