using System.IO;
using System.Text;
using Echo.Tutorial;
using Echo.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Wave 9 Awakening rebuild, scene audit, and real URP verification screenshot capture tool.
    /// Run WITHOUT -nographics: -executeMethod Echo.Editor.AwakeningW9Capture.RebuildAndCapture
    /// </summary>
    public static class AwakeningW9Capture
    {
        [MenuItem("Echo/W9 Rebuild Awakening + Capture Verification")]
        public static void RebuildAndCapture()
        {
            AwakeningSceneBuilder.Build();
            CaptureAll();
        }

        public static void CaptureAll()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w9-awakening");
            Directory.CreateDirectory(outDir);

            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Single);

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.enabled = false;
            }

            foreach (GorgeMist mist in Object.FindObjectsByType<GorgeMist>(FindObjectsSortMode.None))
            {
                mist.enabled = false;
                mist.enabled = true;
            }

            // Temporarily instantiate ExpandedMechanicsTrials visuals for the verification captures (never saved).
            var tempHost = new GameObject("W9PreviewTrials");
            var previewTrials = tempHost.AddComponent<ExpandedMechanicsTrials>();
            previewTrials.Initialize(null, null);

            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if (cam == null)
            {
                throw new System.InvalidOperationException($"No MainCamera found in {AwakeningSceneBuilder.ScenePath}");
            }

            foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.Contains("Cinemachine"))
                {
                    mb.enabled = false;
                }
            }

            const int width = 1280;
            const int height = 720;
            cam.fieldOfView = 40f;
            cam.farClipPlane = 1200f;

            (string FileName, Vector3 Target, Vector3 Offset)[] shots =
            {
                ("01_jump_brick_blocked.png", new Vector3(0f, 0.3f, 28f), new Vector3(0f, 9.5f, -14.5f)),
                ("02_combo_court_no_gold_circle_and_ward.png", new Vector3(0f, 0.3f, 38.5f), new Vector3(0f, 11f, -17.5f)),
                ("03_dodge_court_bells_and_heal_station.png", new Vector3(0f, 0.3f, 60.5f), new Vector3(0f, 11.5f, -18.5f)),
                ("04_parry_court_plunge_seal_no_gold_circle.png", new Vector3(0f, 0.3f, 74.5f), new Vector3(0f, 11f, -17.5f)),
                ("05_death_court_clean_and_aerial_banner.png", new Vector3(0f, 0.5f, 92.0f), new Vector3(0f, 11f, -17.5f)),
                ("06_bridge_no_floating_houses_and_alcove.png", new Vector3(7.0f, 0.2f, 106.0f), new Vector3(-2.5f, 11.5f, -18.5f)),
                ("07_village_echo_plaza_and_enterable_houses.png", new Vector3(13.5f, 0.5f, 141.0f), new Vector3(0f, 11.5f, -18.5f)),
                ("08_post_hare_extended_horizon_and_fog.png", new Vector3(13f, 0.5f, 224.0f), new Vector3(0f, 10.5f, -18.5f)),
            };

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                Vector3 wp = shots[0].Target + shots[0].Offset;
                cam.transform.SetPositionAndRotation(wp, Quaternion.LookRotation(shots[0].Target - wp, Vector3.up));
                cam.Render();
                cam.Render();

                foreach ((string fileName, Vector3 target, Vector3 offset) in shots)
                {
                    Vector3 pos = target + offset;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
                    float down = -cam.transform.forward.y;
                    if (down > 0.1f)
                    {
                        float ground = cam.transform.position.y / down;
                        RenderSettings.fogStartDistance = ground + 2.0f;
                        RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + 34f;
                    }

                    cam.Render();
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    string outPath = Path.Combine(outDir, fileName);
                    File.WriteAllBytes(outPath, tex.EncodeToPNG());
                    Debug.Log($"[Echo] W9 saved {outPath}");
                }
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(tempHost);
            }
        }

        public static void InspectScene()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("=== DUEL STREET / BRIDGE Z=80..118 ===");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != TutorialStretchBuilder.DuelStreetRootName && root.name != TutorialStretchBuilder.BridgeRootName)
                {
                    continue;
                }

                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds b = r.bounds;
                    if (r.name.StartsWith("FB_ValleyHouse") || (b.center.z >= 78f && b.center.z <= 118f))
                    {
                        bool hasCol = r.GetComponent<Collider>() != null || r.GetComponentInParent<Collider>() != null;
                        sb.AppendLine($"[{root.name}] {r.name} enabled={r.enabled} col={hasCol} center={b.center:F2} size={b.size:F2}");
                    }
                }
            }

            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "w9_inspect.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log($"[W9Inspect] Wrote {outPath}");
        }
    }
}
