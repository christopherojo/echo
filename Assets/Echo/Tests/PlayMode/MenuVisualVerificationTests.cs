using System.Collections;
using System.IO;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Captures real Unity screenshots of the Title screen and Levels screen (highlighting multiple stages) using a
    /// batchmode-safe ScreenSpaceCamera + RenderTexture pass so the owner and agents can visually verify painted living
    /// backdrops, per-stage preview crossfades, and menu legibility.
    /// </summary>
    public class MenuVisualVerificationTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;

        [UnityTest]
        public IEnumerator Capture_TitleAndStagePreviewMenus_ToPlaytestFolder()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();

            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return WaitFrames(8);

            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title, Is.Not.Null);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "playtests", "menus-live"));
            Directory.CreateDirectory(outDir);

            RenderMenuToPng(Path.Combine(outDir, "01_title_live.png"));

            // Open Testing -> Levels and verify stage previews crossfade as selection moves.
            Click(title.Stack, TestingPanel.Name);
            yield return WaitFrames(4);
            Click(title.Stack, LevelsPanel.Name);
            yield return WaitSecondsUnscaled(0.55f);
            RenderMenuToPng(Path.Combine(outDir, "02_levels_awakening_preview.png"));

            Selectable ashforge = title.Stack.Current.Find("Ashforge");
            if (ashforge != null)
            {
                EventSystem.current.SetSelectedGameObject(ashforge.gameObject);
                yield return WaitSecondsUnscaled(0.55f);
                RenderMenuToPng(Path.Combine(outDir, "03_levels_ashforge_preview.png"));
            }

            Selectable greenwood = title.Stack.Current.Find("Greenwood");
            if (greenwood != null)
            {
                EventSystem.current.SetSelectedGameObject(greenwood.gameObject);
                yield return WaitSecondsUnscaled(0.55f);
                RenderMenuToPng(Path.Combine(outDir, "04_levels_greenwood_preview.png"));
            }

            Assert.That(File.Exists(Path.Combine(outDir, "01_title_live.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(outDir, "02_levels_awakening_preview.png")), Is.True);
        }

        static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        static IEnumerator WaitSecondsUnscaled(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        static void RenderMenuToPng(string path)
        {
            Camera cam = Camera.main;
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Assert.That(cam, Is.Not.Null);
            Assert.That(canvas, Is.Not.Null);

            const int width = 1280;
            const int height = 720;
            RenderMode prevMode = canvas.renderMode;
            Camera prevWorldCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;
                Canvas.ForceUpdateCanvases();

                cam.targetTexture = rt;
                cam.Render();
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.Destroy(tex);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevWorldCam;
                canvas.planeDistance = prevPlane;
                rt.Release();
                Object.Destroy(rt);
            }
        }
    }
}
