using Echo.Bosses;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Creates or refreshes <c>Assets/Echo/Config/BossNotices.asset</c>, how each boss notices the party, and its Resources link.
    /// Run with -executeMethod Echo.Editor.BossNoticeBuilder.Build.
    /// </summary>
    public static class BossNoticeBuilder
    {
        public const string ConfigPath = "Assets/Echo/Config/BossNotices.asset";
        public const string LinkPath = "Assets/Echo/Resources/BossNoticeLink.asset";

        public static void Build()
        {
            var config = ArenaSceneBuilder.LoadOrCreateAsset<BossNoticeConfig>(ConfigPath);
            var link = ArenaSceneBuilder.LoadOrCreateAsset<BossNoticeLink>(LinkPath);
            link.Config = config;
            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(link);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] Boss notices ready at {ConfigPath} (linked at {LinkPath}).");
        }
    }
}
