using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Wave 6 Track 1 visual verification capture: renders real URP spawn + landmark screenshots for
    /// Greenwood, Fenlight, and WarFront into <c>docs/playtests/w6-visual/</c> using <see cref="CampaignVisualAudit"/>.
    /// Run in batchmode WITHOUT <c>-nographics</c>:
    /// <c>-executeMethod Echo.Editor.W6VisualCapture.Run</c>.
    /// </summary>
    public static class W6VisualCapture
    {
        public static void BuildAll()
        {
            GreenwoodSceneBuilder.Build();
            FenlightSceneBuilder.Build();
            RefreshWarFront();
            Debug.Log("[Echo] Wave 6 Track 1: rebuilt Greenwood, Fenlight, and WarFront.");
        }

        public static void BuildFenlightAndWarFront()
        {
            FenlightSceneBuilder.Build();
            RefreshWarFront();
            Debug.Log("[Echo] Wave 6 Track 1: rebuilt Fenlight and refreshed WarFront.");
        }

        static void RefreshWarFront()
        {
            SculptedEarlyLandBuilder.ImportWarFront();
            Scene scene = EditorSceneManager.OpenScene(WarFrontSceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == SculptedEarlyLandBuilder.WfRootName)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            SculptedEarlyLandBuilder.PlaceWarFront();
            MethodInfo opt = typeof(WarFrontSceneBuilder).GetMethod("OptimizeScene", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("WarFrontSceneBuilder.OptimizeScene not found.");
            opt.Invoke(null, new object[] { scene });
            EditorSceneManager.SaveScene(scene, WarFrontSceneBuilder.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Echo] WarFront refreshed and saved to {WarFrontSceneBuilder.ScenePath}");
        }

        public static void Run()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w6-visual");
            Directory.CreateDirectory(outDir);

            Type audit = typeof(CampaignVisualAudit);
            MethodInfo auditStage = audit.GetMethod("AuditStage", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("CampaignVisualAudit.AuditStage not found.");
            MethodInfo resetGlobals = audit.GetMethod("ResetShaderGlobals", BindingFlags.Static | BindingFlags.NonPublic);

            (string Index, string Name, string Slug, string Path)[] targets =
            {
                ("02", "WarFront", "warfront", WarFrontSceneBuilder.ScenePath),
                ("07", "Fenlight", "fenlight", FenlightSceneBuilder.ScenePath),
                ("08", "Greenwood", "greenwood", GreenwoodSceneBuilder.ScenePath),
            };

            try
            {
                foreach (var stage in targets)
                {
                    auditStage.Invoke(null, new object[] { stage, outDir });
                }

                Debug.Log($"[EchoAudit] Wave 6 Track 1 visual captures written to {outDir}");
            }
            finally
            {
                resetGlobals?.Invoke(null, null);
            }
        }
    }
}
