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

        static Vector3 At(Vector2 place)
        {
            Physics.Raycast(new Vector3(place.x, 40f, place.y), Vector3.down, out RaycastHit hit, 80f);
            return hit.point;
        }

        IEnumerator Stand(string folder, string name, params Vector2[] places)
        {
            for (int i = 0; i < places.Length; i++)
            {
                Put(Party.Players[i], At(places[i]));
            }

            yield return For(name.Contains("ridge") ? 3.4f : 1.7f);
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
            foreach ((string name, Vector2 place) in new List<(string, Vector2)>
            {
                ("01-start", new Vector2(-16f, -20.5f)), ("02-ridge", new Vector2(-7.6f, -8.2f)), ("03-way-down", new Vector2(9.6f, -2f)), ("04-south-bridge", new Vector2(0f, 11f)), ("05-log-court", new Vector2(-1f, 21.5f)),
                ("06-main-rise", new Vector2(-3.6f, 31f)), ("07-mill-bridge", new Vector2(10.6f, 20.2f)), ("08-mill-road", new Vector2(18.6f, 29f)), ("09-felled-trunk", new Vector2(9.2f, 43.6f)),
            })
            {
                yield return Stand(folder, name, place);
            }

            Put(One, At(new Vector2(-1.5f, 38.6f)));
            yield return Until(() => cutter.Brain.Phase == WoodcutterPhase.Stroke && cutter.Brain.PhaseTime > 0.6f, 9f, "He cuts at his stump");
            Shoot(folder, "10-woodcutter-at-work");
            Put(One, At(new Vector2(-1f, 41f)));
            yield return Until(() => cutter.Brain.Hunting && cutter.Brain.Phase == WoodcutterPhase.Walk && cutter.Brain.PhaseTime > 0.35f, 8f, "He comes");
            Shoot(folder, "11-woodcutter-comes");
            yield return Until(() => cutter.Brain.TargetId == 0 && cutter.Brain.TimeToBlow > 0f && cutter.Brain.TimeToBlow < 0.22f, 8f, "He draws back");
            Shoot(folder, "12-woodcutter-windup");
            yield return Until(() => cutter.Brain.Phase == WoodcutterPhase.Stroke && cutter.Brain.PhaseTime > cutter.Config.CentreTime + 0.05f, 2f, "He strikes");
            Shoot(folder, "13-woodcutter-stroke");
            One.Life.Health.Restore();
            cutter.gameObject.SetActive(false);
            yield return Stand(folder, "14-stump-court", new Vector2(-.6f, 43.5f));
            yield return Stand(folder, "15-gate", new Vector2(2.6f, 58.4f));

            yield return Join();
            yield return Stand(folder, "16-both-log-court", new Vector2(-2f, 21f), new Vector2(3f, 22.5f));
            yield return Stand(folder, "17-both-ways-up", new Vector2(-3.6f, 32f), new Vector2(18.4f, 32f));
        }
    }
}
