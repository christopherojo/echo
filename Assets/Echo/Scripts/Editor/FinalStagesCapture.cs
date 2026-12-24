using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Editor
{
    /// <summary>
    /// Captures real URP gameplay-camera screenshots of the Lost Valley and Old Capital final stages into
    /// <c>docs/playtests/w8-final-stages/</c>. Must be run WITHOUT <c>-nographics</c>.
    /// </summary>
    public static class FinalStagesCapture
    {
        const int Width = 1280;
        const int Height = 720;
        const float Fov = 40f;
        const string OutputDir = "docs/playtests/w8-final-stages";

        public static void BuildAndCaptureAll()
        {
            OldCapitalSceneBuilder.BuildAllFinalStages();
            CaptureAll();
        }

        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputDir);

            // 1. Lost Valley: spawn vista + Ring Tower Hounds court.
            EditorSceneManager.OpenScene(LostValleySceneBuilder.ScenePath, OpenSceneMode.Single);
            RenderView(Path.Combine(OutputDir, "01_lostvalley_spawn.png"),
                LostValleySceneBuilder.SpawnPosition + new Vector3(0f, 1.4f, 6f),
                new Vector3(0f, 11.5f, -18.5f));
            RenderView(Path.Combine(OutputDir, "02_lostvalley_court.png"),
                LostValleySceneBuilder.Court + new Vector3(0f, 1.6f, 0f),
                new Vector3(0f, 16.5f, -22.5f));

            // 2. Old Capital: hollow root spawn looking over the mirror lake + Lantern Keeper's grand hall.
            EditorSceneManager.OpenScene(OldCapitalSceneBuilder.ScenePath, OpenSceneMode.Single);
            RenderView(Path.Combine(OutputDir, "03_oldcapital_spawn.png"),
                OldCapitalSceneBuilder.SpawnPosition + new Vector3(-2f, 0.8f, 16f),
                new Vector3(0f, 12.5f, -21f));
            RenderView(Path.Combine(OutputDir, "04_oldcapital_lanternkeeper_court.png"),
                OldCapitalSceneBuilder.HallCentre + new Vector3(0f, 1.8f, 3f),
                new Vector3(0f, 13.5f, -21.5f));

            Debug.Log($"[Echo] Final stages URP screenshots captured in {OutputDir}");
        }

        static void RenderView(string outputPath, Vector3 lookTarget, Vector3 cameraOffset)
        {
            Camera cam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>() ?? Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                Debug.LogError($"[Echo] No camera found in scene {SceneManager.GetActiveScene().name} for {outputPath}");
                return;
            }

            Vector3 prevPos = cam.transform.position;
            Quaternion prevRot = cam.transform.rotation;
            float prevFov = cam.fieldOfView;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            CinemachineBrain brain = cam.GetComponent<CinemachineBrain>();
            bool prevBrain = brain != null && brain.enabled;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                if (brain != null)
                {
                    brain.enabled = false;
                }

                Vector3 camPos = lookTarget + cameraOffset;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookTarget - camPos, Vector3.up));
                cam.fieldOfView = Fov;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                // Warm up two URP passes so shadows and post-processing settle cleanly.
                cam.Render();
                cam.Render();

                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                cam.transform.SetPositionAndRotation(prevPos, prevRot);
                cam.fieldOfView = prevFov;
                if (brain != null)
                {
                    brain.enabled = prevBrain;
                }

                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
