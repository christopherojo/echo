using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>Pictures of the Last Span and the Cablewright as two players see them. Only with -spanPictures FOLDER.</summary>
    public class LastSpanCapture : LastSpanHands
    {
        string _folder;

        void Shoot(string name, int width = 1280)
        {
            Camera camera = Camera.main;
            RenderTexture before = camera.targetTexture, active = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(width, width * 9 / 16, 24);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), pixels.EncodeToPNG());
            camera.targetTexture = before;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }

        /// <summary>The same moment from close by.</summary>
        void ShootNear(string name, Vector3 from)
        {
            Transform eye = Camera.main.transform;
            (Vector3 at, Quaternion turn) = (eye.position, eye.rotation);
            Vector3 aim = Wright.transform.position + Vector3.up * 1.5f;
            eye.position = aim + from;
            eye.LookAt(aim);
            Shoot(name);
            eye.SetPositionAndRotation(at, turn);
        }

        void Prepare()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-spanPictures");
            if (at < 0 || at + 1 >= args.Length)
            {
                Assert.Ignore("Start Unity with -spanPictures FOLDER to take them.");
            }

            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheWay()
        {
            Prepare();
            yield return Begin(two: true, guards: true);
            yield return For(1f);
            Shoot("w01-gate");
            SendGuardsAway();
            foreach ((string name, float x, float y, float z) in new[] { ("w02-descent", -2f, 7.3f, 8.6f), ("w03-landing", 19f, 4f, 24f), ("w04-ledge", 10.6f, 3.6f, 35.2f), ("w05-shelf", -1.6f, 3f, 42f) })
            {
                Put(One, new Vector3(x, y, z));
                Put(Two, new Vector3(x + 1.5f, y + 0.2f, z + 0.4f));
                yield return For(2.2f);
                Shoot(name);
            }

            Keys.Stick = new Vector2(-1f, 0.2f);
            yield return For(0.15f);
            Keys.Stick = Vector2.zero;
            for (int i = 1; i <= 3; i++)
            {
                Bridge.PinBody.ReceiveHit(new Combat.HitInfo(10f, Combat.AttackKind.Light, 0, Vector3.left, 0f));
                yield return For(0.18f);
                Shoot($"w06-pin-{i}");
                yield return For(1f);
            }

            Shoot("w07-bridge-up");
            foreach ((string name, float x, float y, float z) in new[] { ("w08-on-it", 0f, 3f, 51f), ("w09-farside", 6f, 3.2f, 59.4f), ("w10-stack", 15.6f, 5.8f, 70f), ("w11-last", 0.6f, 9.4f, 87f), ("w12-approach", 0f, 10.4f, 95f) })
            {
                Put(One, new Vector3(x, y, z));
                Put(Two, new Vector3(x + 1f, y + 0.1f, z - 1f));
                yield return For(2.4f);
                Shoot(name);
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheFight()
        {
            Prepare();
            yield return BeginFight(two: true);
            var wanted = new List<(WrightPhase phase, float time, string name)>
            {
                (WrightPhase.Entrance, 0.9f, "f01-entrance"), (WrightPhase.Entrance, 2.4f, "f02-takes-the-pin"),
                (WrightPhase.Cast, 0.55f, "f03-cast-swings"), (WrightPhase.Cast, 1.05f, "f04-cast-flies"), (WrightPhase.Cast, 1.3f, "f05-pin-sticks"),
                (WrightPhase.Round, 0.6f, "f06-round-leans"), (WrightPhase.Round, 1.2f, "f07-round-mows"), (WrightPhase.Round, 2f, "f08-round-mows"),
                (WrightPhase.Ripple, 0.65f, "f09-ripple-lifts"), (WrightPhase.Ripple, 1f, "f10-ripple-runs"), (WrightPhase.Zip, 0.7f, "f11-zip-crouch"), (WrightPhase.Zip, 0.95f, "f12-zip-flies"),
                (WrightPhase.Haul, 0.65f, "f13-haul"), (WrightPhase.Nailed, 0.5f, "f14-nailed"), (WrightPhase.Nailed, 2f, "f15-strains"), (WrightPhase.Cuff, 0.62f, "f16-cuff"),
                (WrightPhase.Shove, 0.55f, "f17-shove"), (WrightPhase.Gather, 0.8f, "f18-gathers"), (WrightPhase.CastAgain, 0.75f, "f19-second-pin"),
            };
            float beaten = -1f;
            var ends = new List<(float time, string name)> { (0.6f, "g1-lets-go"), (1.6f, "g2-lets-go"), (2.6f, "g3-breaks"), (3.2f, "g4-pieces"), (6f, "g5-bridge-rests") };
            for (float t = 0f; t < 420f && ends.Count > 0; t += Time.deltaTime)
            {
                Heal();
                Fight();
                for (int i = wanted.Count - 1; i >= 0; i--)
                {
                    if (Brain.Phase == wanted[i].phase && Brain.PhaseTime >= wanted[i].time && Brain.PhaseTime < wanted[i].time + 0.2f)
                    {
                        Shoot(wanted[i].name);
                        ShootNear("n" + wanted[i].name, new Vector3(-1.5f, 3.4f, -7f));
                        wanted.RemoveAt(i);
                    }
                }

                if (Wright.IsBeaten)
                {
                    beaten = beaten < 0f ? t : beaten;
                    if (t - beaten >= ends[0].time)
                    {
                        Shoot(ends[0].name);
                        ends.RemoveAt(0);
                    }
                }

                yield return Frame();
            }

            Debug.Log($"[LastSpan] beaten after {beaten:F0} s; not pictured: {string.Join(", ", wanted.ConvertAll(one => one.name))}; nailed {Nailings}; saw {string.Join(" ", Seen)}");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator WhatItDoesWhenNobodyHammers()
        {
            Prepare();
            yield return BeginFight(two: true);
            Hammers = false;
            var wanted = new List<(WrightPhase phase, float time, string name)>
            {
                (WrightPhase.Zip, 0.7f, "h1-zip-crouch"), (WrightPhase.Zip, 0.95f, "h2-zip-flies"), (WrightPhase.Haul, 0.7f, "h3-haul"),
                (WrightPhase.Shove, 0.3f, "h4-shove-dips"), (WrightPhase.Shove, 0.55f, "h5-shove"), (WrightPhase.CuffBack, 0.5f, "h6-cuff-back"),
            };
            for (float t = 0f; t < 70f && wanted.Count > 0; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (t > 25f)
                {
                    // One of them stays at its back.
                    Vector2 back = Brain.Position - Brain.Facing * 1.8f;
                    Vector2 to = back - Flat(Two.transform.position);
                    Pad.Stick = to.magnitude > 0.4f ? to.normalized : Vector2.zero;
                }

                for (int i = wanted.Count - 1; i >= 0; i--)
                {
                    if (Brain.Phase == wanted[i].phase && Brain.PhaseTime >= wanted[i].time && Brain.PhaseTime < wanted[i].time + 0.15f)
                    {
                        Shoot(wanted[i].name);
                        ShootNear("n" + wanted[i].name, new Vector3(-1.5f, 3.4f, -7f));
                        wanted.RemoveAt(i);
                    }
                }

                yield return Frame();
            }

            Hammers = true;
            Debug.Log($"[LastSpan] not pictured: {string.Join(", ", wanted.ConvertAll(one => one.name))}");
        }
    }
}
