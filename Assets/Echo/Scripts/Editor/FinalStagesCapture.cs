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
    /// <c>docs/playtests/w9-final/</c>. Must be run WITHOUT <c>-nographics</c>.
    /// </summary>
    public static class FinalStagesCapture
    {
        const int Width = 1280;
        const int Height = 720;
        const float Fov = 40f;
        const string OutputDir = "docs/playtests/w9-final";

        public static void BuildAndCaptureAll()
        {
            LostValleySceneBuilder.Build();
            OldCapitalSceneBuilder.Build();
            CaptureAll();
        }

        public static void CaptureAll()
        {
            Directory.CreateDirectory(OutputDir);

            // 1. Lost Valley: unblocked north bridge mouth (PT-46), Mill & Ferris Wheel crank area, and scaled forward-facing Hounds (PT-47).
            EditorSceneManager.OpenScene(LostValleySceneBuilder.ScenePath, OpenSceneMode.Single);
            RenderView(Path.Combine(OutputDir, "01_lostvalley_bridge_unblocked.png"),
                new Vector3(0f, 12.6f, 154.5f),
                new Vector3(0f, 7.5f, -11.5f));
            RenderView(Path.Combine(OutputDir, "02_lostvalley_mill_ferris.png"),
                new Vector3(-53.5f, 5.5f, 54.0f),
                new Vector3(4.5f, 12.5f, -17.5f));

            // Temporarily spread the two scaled hounds in the court for a clear side-by-side inspection shot (scene is NOT saved).
            Transform morningHound = GameObject.Find("Hound of the Morning")?.transform;
            Transform nightHound = GameObject.Find("Hound of the Night")?.transform;
            if (morningHound != null && nightHound != null)
            {
                morningHound.SetPositionAndRotation(LostValleySceneBuilder.Court + new Vector3(-3.4f, 0f, 1.5f), Quaternion.Euler(0f, 160f, 0f));
                nightHound.SetPositionAndRotation(LostValleySceneBuilder.Court + new Vector3(3.4f, 0f, 1.5f), Quaternion.Euler(0f, 200f, 0f));
            }

            RenderView(Path.Combine(OutputDir, "03_lostvalley_hounds_scaled.png"),
                LostValleySceneBuilder.Court + new Vector3(0f, 1.8f, 1.5f),
                new Vector3(0f, 8.2f, -13.5f));

            // 2. Old Capital: King's Square sculpted Twin Echo Bells + props, Drowned Hand locked lake gates,
            // Lantern Keeper Grand Hall with all 15 physical lanterns, and Step of Choice finale altar (PT-48).
            EditorSceneManager.OpenScene(OldCapitalSceneBuilder.ScenePath, OpenSceneMode.Single);
            RenderView(Path.Combine(OutputDir, "04_oldcapital_kings_square.png"),
                new Vector3(0f, 12.8f, 54.5f),
                new Vector3(0f, 13.5f, -20.5f));
            RenderView(Path.Combine(OutputDir, "05_oldcapital_drowned_hand.png"),
                new Vector3(0f, 1.2f, 120.0f),
                new Vector3(0f, 15.0f, -24.0f));
            RenderView(Path.Combine(OutputDir, "06_oldcapital_lanternkeeper_hall.png"),
                OldCapitalSceneBuilder.HallCentre + new Vector3(0f, 2.2f, 4.5f),
                new Vector3(0f, 12.5f, -21.5f));
            RenderView(Path.Combine(OutputDir, "07_oldcapital_step_of_choice_altar.png"),
                new Vector3(0f, 3.2f, 227.0f),
                new Vector3(0f, 9.5f, -18.0f));

            Debug.Log($"[Echo] Wave 9 final stages URP screenshots captured in {OutputDir}");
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
