using Echo.Combat;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Creates or refreshes <c>Assets/Echo/Config/EchoFlask.asset</c> and its Resources link.
    /// Run with -executeMethod Echo.Editor.EchoFlaskBuilder.Build.
    /// </summary>
    public static class EchoFlaskBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/EchoFlask.asset";
        public const string LinkPath = "Assets/Echo/Resources/EchoFlaskLink.asset";

        [MenuItem("Echo/Build Echo Flask Config")]
        public static void Build()
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<EchoFlaskConfig>(ConfigPath);
            ArenaSceneBuilder.EnsureFolder("Assets/Echo/Resources");
            var link = AssetDatabase.LoadAssetAtPath<EchoFlaskLink>(LinkPath);
            if (link == null)
            {
                link = ScriptableObject.CreateInstance<EchoFlaskLink>();
                AssetDatabase.CreateAsset(link, LinkPath);
            }

            link.Config = config;
            EditorUtility.SetDirty(link);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] EchoFlask config ready at {ConfigPath} (linked at {LinkPath}).");
        }
    }
}
