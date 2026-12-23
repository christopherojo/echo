using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Pictures of Greenwood from the game's own camera, to hold against the concept art. Judges nothing and is skipped
    /// unless Unity is started with -greenwoodPictures FOLDER.
    /// </summary>
    public class GreenwoodCapture : HandsOnTests
    {
        static string Folder()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int flag = System.Array.IndexOf(args, "-greenwoodPictures");
            return flag >= 0 && flag + 1 < args.Length ? args[flag + 1] : null;
        }

        static void Shoot(string folder, string name)
        {
            Camera camera = Camera.main;
            RenderTexture before = camera.targetTexture, active = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1600, 900, 24);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            camera.targetTexture = before;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }

        IEnumerator Stand(string folder, string name, params Vector3[] places)
        {
            for (int i = 0; i < places.Length; i++)
            {
                Put(Party.Players[i], places[i]);
            }

            yield return For(1.6f);
            Shoot(folder, name);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Pictures()
        {
            string folder = Folder();
            if (folder == null)
            {
                Assert.Ignore("Start Unity with -greenwoodPictures FOLDER to take them.");
            }

            Directory.CreateDirectory(folder);
            yield return Load(SceneNames.Greenwood);
            var cutter = Object.FindAnyObjectByType<Woodcutter>();
            yield return For(0.5f);
            foreach ((string name, Vector3 place) in new List<(string, Vector3)>
            {
                ("01-entry", new Vector3(0f, 0f, 3f)), ("02-log-court", new Vector3(1f, 0f, 11f)), ("03-main-rise", new Vector3(0f, 1f, 20f)), ("04-wheel", new Vector3(7f, 0f, 12f)),
                ("05-mill-rise", new Vector3(12f, 1f, 20f)), ("06-return", new Vector3(9f, 2f, 28f)),
            })
            {
                yield return Stand(folder, name, place);
            }

            Put(One, new Vector3(2.6f, 2f, 26.5f));
            yield return Until(() => cutter.Brain.Phase == WoodcutterPhase.Forming && cutter.Brain.PhaseTime > 0.75f, 4f, "He takes shape");
            Shoot(folder, "07-woodcutter-forms");
            yield return Until(() => cutter.Brain.Phase == WoodcutterPhase.Stroke && cutter.Brain.PhaseTime > 0.6f, 6f, "He cuts at his stump");
            Shoot(folder, "08-woodcutter-alone");
            Put(One, new Vector3(0.6f, 2f, 27.4f));
            yield return Until(() => cutter.Brain.TargetId == 0 && cutter.Brain.TimeToBlow > 0f && cutter.Brain.TimeToBlow < 0.22f, 8f, "He draws back");
            Shoot(folder, "09-woodcutter-windup");
            yield return Until(() => cutter.Brain.Phase == WoodcutterPhase.Stroke && cutter.Brain.PhaseTime > cutter.Config.CentreTime + 0.05f, 2f, "He strikes");
            Shoot(folder, "10-woodcutter-stroke");
            One.Life.Health.Restore();
            yield return Stand(folder, "11-gate", new Vector3(0f, 2f, 37.2f));

            yield return Join();
            yield return Stand(folder, "12-both-court", new Vector3(-1f, 0f, 11f), new Vector3(3f, 0f, 12.5f));
            yield return Stand(folder, "13-both-stairs", new Vector3(0f, 1f, 20f), new Vector3(12f, 1f, 20f));
            yield return Stand(folder, "14-both-far-apart", new Vector3(0f, 0f, 2f), new Vector3(12f, 2f, 28f));
        }
    }
}
