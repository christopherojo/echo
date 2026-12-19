using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Command-line build entry points.
    /// Usage: Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        public const string WindowsOutputPath = "Builds/Windows/Echo.exe";

        [MenuItem("Echo/Build/Windows")]
        public static void BuildWindows()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WindowsOutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Echo] Windows build succeeded: {summary.outputPath} ({summary.totalSize / (1024 * 1024)} MB)");
                return;
            }

            Debug.LogError($"[Echo] Windows build failed: {summary.result} with {summary.totalErrors} error(s).");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
