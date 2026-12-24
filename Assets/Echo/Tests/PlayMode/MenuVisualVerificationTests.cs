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
    /// Captures real Unity screenshots of the Title screen and Levels screen (highlighting multiple stages) so the owner
    /// and agents can visually verify painted living backdrops, per-stage preview crossfades, and menu legibility.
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
            yield return new WaitForSecondsRealtime(0.4f);

            var title = Object.FindAnyObjectByType<TitleMenu>();
            Assert.That(title, Is.Not.Null);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "playtests", "menus-live"));
            Directory.CreateDirectory(outDir);

            yield return CaptureFrame(Path.Combine(outDir, "01_title_live.png"));

            // Open Testing -> Levels and verify stage previews crossfade as selection moves.
            Click(title.Stack, TestingPanel.Name);
            yield return new WaitForSecondsRealtime(0.2f);
            Click(title.Stack, LevelsPanel.Name);
            yield return new WaitForSecondsRealtime(0.55f);
            yield return CaptureFrame(Path.Combine(outDir, "02_levels_awakening_preview.png"));

            // Highlight Ashforge and wait for crossfade.
            Selectable ashforge = title.Stack.Current.Find("Ashforge");
            if (ashforge != null)
            {
                EventSystem.current.SetSelectedGameObject(ashforge.gameObject);
                yield return new WaitForSecondsRealtime(0.55f);
                yield return CaptureFrame(Path.Combine(outDir, "03_levels_ashforge_preview.png"));
            }

            // Highlight Greenwood and wait for crossfade.
            Selectable greenwood = title.Stack.Current.Find("Greenwood");
            if (greenwood != null)
            {
                EventSystem.current.SetSelectedGameObject(greenwood.gameObject);
                yield return new WaitForSecondsRealtime(0.55f);
                yield return CaptureFrame(Path.Combine(outDir, "04_levels_greenwood_preview.png"));
            }

            Assert.That(File.Exists(Path.Combine(outDir, "01_title_live.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(outDir, "02_levels_awakening_preview.png")), Is.True);
        }

        static void Click(MenuStack stack, string label)
        {
            var button = (Button)stack.Current.Find(label);
            Assert.That(button, Is.Not.Null, $"No '{label}' on {stack.Current.Name}.");
            button.onClick.Invoke();
        }

        static IEnumerator CaptureFrame(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            if (shot != null)
            {
                byte[] png = shot.EncodeToPNG();
                File.WriteAllBytes(path, png);
                Object.Destroy(shot);
            }
        }
    }
}
