using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Rebuilds the 5 Wave 9 Track 5 scenes (Highmarch, BuriedPass, Ashforge, Fenlight, Greenwood) and captures
    /// real URP verification screenshots into docs/playtests/w9-midstages/.
    /// Run WITHOUT -nographics via -executeMethod Echo.Editor.MidstagesW9Capture.RebuildAndCapture.
    /// </summary>
    public static class MidstagesW9Capture
    {
        const string OutDir = "docs/playtests/w9-midstages";

        public static void RebuildAll()
        {
            HighmarchSceneBuilder.Build();
            BuriedPassSceneBuilder.Build();
            AshforgeSceneBuilder.Build();
            FenlightSceneBuilder.Build();
            GreenwoodSceneBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] W9 Track 5: All 5 scenes rebuilt cleanly.");
        }

        public static void RebuildAndCapture()
        {
            RebuildAll();
            Capture();
        }

        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);

            CaptureFromScene(HighmarchSceneBuilder.ScenePath, new[]
            {
                ("01_highmarch_bridge_stairs.png", new Vector3(31.8f, 25.0f, 71.0f), new Vector3(30.5f, 18.2f, 82.8f)),
                ("02_highmarch_end_doors.png", new Vector3(32.0f, 32.5f, 139.0f), new Vector3(32.0f, 29.0f, 152.2f)),
            });

            CaptureFromScene(BuriedPassSceneBuilder.ScenePath, new[]
            {
                ("03_buriedpass_court_exit.png", new Vector3(22.0f, 25.0f, 129.0f), new Vector3(6.0f, 16.0f, 164.0f)),
            });

            CaptureFromScene(AshforgeSceneBuilder.ScenePath, new[]
            {
                ("04_ashforge_yard_molten.png", new Vector3(54.0f, 24.0f, 74.0f), new Vector3(54.0f, 10.0f, 93.0f)),
                ("05_ashforge_hoist.png", new Vector3(-13.5f, 14.5f, 33.5f), new Vector3(-22.9f, 4.0f, 46.6f)),
                ("06_ashforge_slag_mains.png", new Vector3(44.0f, 16.0f, 17.0f), new Vector3(47.0f, 1.8f, 38.0f)),
            });

            CaptureFromScene(FenlightSceneBuilder.ScenePath, new[]
            {
                ("07_fenlight_water_clean.png", new Vector3(-16.0f, 10.5f, 12.0f), new Vector3(-24.0f, 0.2f, 27.0f)),
                ("08_fenlight_basin_clear.png", new Vector3(-10.0f, 13.0f, 52.0f), new Vector3(-14.0f, -2.0f, 70.0f)),
            });

            CaptureFromScene(GreenwoodSceneBuilder.ScenePath, new[]
            {
                ("09_greenwood_pond.png", new Vector3(42.0f, 21.0f, 132.0f), new Vector3(42.0f, 6.0f, 155.0f)),
                ("10_greenwood_exit_trail.png", new Vector3(2.0f, 26.0f, 206.0f), new Vector3(-2.0f, 16.0f, 224.0f)),
            });

            Debug.Log($"[Echo] W9 Track 5 screenshots saved to {OutDir}");
        }

        static void CaptureFromScene(string scenePath, (string File, Vector3 CamPos, Vector3 LookAt)[] shots)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = Object.FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                Debug.LogWarning($"[Echo] No camera in {scene.name}");
                return;
            }

            // Disable CinemachineBrain temporarily so direct verification placement holds cleanly.
            var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            if (brain != null)
            {
                brain.enabled = false;
            }

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prev = RenderTexture.active;

            // Warm-up render ensures URP shaders/globals settle cleanly on freshly opened scenes before ReadPixels.
            if (shots.Length > 0)
            {
                cam.transform.position = shots[0].CamPos;
                cam.transform.LookAt(shots[0].LookAt, Vector3.up);
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
            }

            foreach ((string file, Vector3 pos, Vector3 target) in shots)
            {
                cam.transform.position = pos;
                cam.transform.LookAt(target, Vector3.up);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(OutDir, file), png);
                Debug.Log($"[EchoCapture] Saved {file} ({png.Length} bytes)");
            }

            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
