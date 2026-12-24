using Echo.Progression;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Creates or refreshes <c>Assets/Echo/Config/Progression.asset</c> and its Resources link.
    /// Run with -executeMethod Echo.Editor.ProgressionBuilder.Build.
    /// </summary>
    public static class ProgressionBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/Progression.asset";
        public const string LinkPath = "Assets/Echo/Resources/ProgressionLink.asset";

        [MenuItem("Echo/Build Progression Config")]
        public static void Build()
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<ProgressionConfig>(ConfigPath);
            ArenaSceneBuilder.EnsureFolder("Assets/Echo/Resources");
            var link = AssetDatabase.LoadAssetAtPath<ProgressionLink>(LinkPath);
            if (link == null)
            {
                link = ScriptableObject.CreateInstance<ProgressionLink>();
                AssetDatabase.CreateAsset(link, LinkPath);
            }

            link.Config = config;
            EditorUtility.SetDirty(link);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Progression config ready at {ConfigPath} (linked at {LinkPath}).");
        }
    }
}
