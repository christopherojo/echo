using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>Pictures of the Drum Captain as two players see her. Only with -musterPictures FOLDER.</summary>
    public class MusterGroundCapture : MusterGroundHands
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
        void ShootNear(string name)
        {
            Transform eye = Camera.main.transform;
            (Vector3 at, Quaternion turn) = (eye.position, eye.rotation);
            Vector3 aim = Captain.transform.position + Vector3.up * 1.5f;
            eye.position = aim + new Vector3(-1.5f, 3.4f, -7f);
            eye.LookAt(aim);
            Shoot(name);
            eye.SetPositionAndRotation(at, turn);
        }

        void Prepare()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-musterPictures");
            if (at < 0 || at + 1 >= args.Length)
            {
                Assert.Ignore("Start Unity with -musterPictures FOLDER to take them.");
            }

            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
        }

        /// <summary>Within a move, so many beats after it began.</summary>
        Func<bool> In(DrumMove move, float beat, int stage = -1) => () =>
            Brain.Move == move && (stage < 0 || Brain.Stage == stage) && Brain.Clock.Beats - _began >= beat && Brain.Clock.Beats - _began < beat + 0.25d;

        Func<bool> Since(DrumPhase phase, float time) => () => Brain.Phase == phase && Brain.PhaseTime >= time && Brain.PhaseTime < time + 0.25f;

        double _began;
        DrumMove _was;

        [UnityTest, Timeout(600000)]
        public IEnumerator TheFight()
        {
            Prepare();
            yield return Begin(two: true);
            yield return For(1.4f);
            Shoot("a1-gate");
            for (float t = 0f; t < 2.2f && Arena.State == CourtState.Waiting; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            Shoot("a2-ramp");
            for (float t = 0f; t < 9f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.up;
                yield return Frame();
            }

            LetGo();
            var wanted = new List<(string name, Func<bool> now)>
            {
                ("b1-halts", Since(DrumPhase.Halting, 0.9f)), ("b2-faces", In(DrumMove.Face, 1.9f)),
                ("c1-march", () => Brain.Phase == DrumPhase.Marching && Brain.Clock.InBeat < 0.06f), ("c2-march-loose", () => Brain.Phase == DrumPhase.Marching && Brain.IsLoose(true) && Brain.Clock.InBeat > 0.5f),
                ("d1-strokes-up", In(DrumMove.Strokes, 0.75f)), ("d2-strokes", In(DrumMove.Strokes, 1.02f)), ("d3-second-stroke", In(DrumMove.Strokes, 2.02f)),
                ("e1-downbeat-up", In(DrumMove.Downbeat, 1.3f)), ("e2-downbeat-sign", In(DrumMove.Downbeat, 1.82f)), ("e3-downbeat", In(DrumMove.Downbeat, 2.05f)),
                ("f1-broadside-wide", In(DrumMove.Broadside, 1.6f)), ("f2-broadside", In(DrumMove.Broadside, 2.05f)), ("f3-wave", In(DrumMove.Broadside, 2.5f)),
                ("g1-roll", In(DrumMove.EverybodyUp, 2.2f)), ("g2-arms-up", In(DrumMove.EverybodyUp, 3.7f)), ("g3-slam", In(DrumMove.EverybodyUp, 4.06f)),
                ("h1-about-turn", In(DrumMove.AboutTurn, 0.9f)), ("i1-call", In(DrumMove.Call, 1.05f)),
                ("i2-company-stands", () => Brain.Ranks.Count > 0 && Brain.Ranks[0].Gone > 2f && !Brain.Ranks[0].Steps), ("i3-company-steps", () => Brain.Ranks.Count > 0 && Brain.Ranks[0].Gone > 10f && Brain.Ranks[0].Steps),
                ("i4-two-rows", () => Brain.Ranks.Count > 1 && Brain.Ranks[1].Gone > 4f),
                ("j1-trip", () => Brain.SinceTrip > 0.12f && Brain.SinceTrip < 0.3f && Brain.Phase == DrumPhase.Marching),
                ("k1-loses-it", Since(DrumPhase.OutOfStep, 0.35f)), ("k2-reels", Since(DrumPhase.OutOfStep, 1.8f)), ("k3-reels", Since(DrumPhase.OutOfStep, 2.7f)), ("k4-knee", Since(DrumPhase.OnKnee, 1.1f)),
                ("l1-find", In(DrumMove.Find, 1.5f)), ("l2-found", In(DrumMove.Find, 2.05f)), ("m1-gathers", In(DrumMove.Gather, 0.6f, 1)), ("m2-gathers", In(DrumMove.Gather, 2.05f, 2)),
                ("n1-hole-in-the-bar", () => Brain.Stage == 1 && Brain.Phase == DrumPhase.Marching && Brain.Clock.Beats % 4d > 1.95d && Brain.Clock.Beats % 4d < 2.2d),
            };
            float beaten = -1f, began = Time.time, healths = 0f;
            var stages = new float[3];
            var ends = new List<(float time, string name)> { (1.2f, "z1-lets-go"), (3.6f, "z2-lets-go"), (5.4f, "z3-drum-down"), (6.95f, "z4-pieces"), (9f, "z5-drum-left") };
            for (float t = 0f; t < 420f && ends.Count > 0; t += Time.deltaTime)
            {
                foreach (Echo.Player.PlayerController player in Party.Players)
                {
                    healths += player.Life.Health.Max - player.Life.Health.Current;
                }

                Heal();
                Fight();
                if (Brain.Fighting)
                {
                    stages[Brain.Stage] += Time.deltaTime;
                }

                if (Brain.Move != _was)
                {
                    _was = Brain.Move;
                    _began = Brain.Move == DrumMove.None ? 0d : Brain.Cue.Start;
                }

                for (int i = wanted.Count - 1; i >= 0; i--)
                {
                    if (wanted[i].now())
                    {
                        Shoot(wanted[i].name);
                        ShootNear("n" + wanted[i].name);
                        wanted.RemoveAt(i);
                        break;
                    }
                }

                if (Captain.IsBeaten)
                {
                    beaten = beaten < 0f ? Time.time : beaten;
                    if (Time.time - beaten >= ends[0].time)
                    {
                        Shoot(ends[0].name);
                        if (!Captain.IsGone)
                        {
                            ShootNear("n" + ends[0].name);
                        }

                        ends.RemoveAt(0);
                    }
                }

                yield return Frame();
            }

            Debug.Log($"[Muster] beaten after {beaten - began:F0} s ({string.Join(" / ", stages.Select(one => one.ToString("F0")))}), {healths:F0} damage taken in {Captain.HitsDealt} hits, lost the beat {Lost} times, knees {Knees}; {string.Join(" ", Moves.Select(one => $"{one.Key}:{one.Value}"))}; not pictured: {string.Join(", ", wanted.ConvertAll(one => one.name))}");
        }

        /// <summary>What she does when nobody strikes, and one of them stays at her back.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator WhatSheDoesByHerself()
        {
            Prepare();
            yield return BeginFight(two: true);
            Strikes = Holds = false;
            Brain.HealthLeft = 0.6f;
            var wanted = new List<(string name, Func<bool> now)>
            {
                ("q1-about-turn", In(DrumMove.AboutTurn, 0.6f)), ("q2-about-turn", In(DrumMove.AboutTurn, 1.02f)), ("q3-roll", In(DrumMove.EverybodyUp, 2.6f)), ("q4-slam", In(DrumMove.EverybodyUp, 4.05f)),
                ("q5-company", () => Brain.Ranks.Count > 0 && Brain.Ranks[0].Gone > 7f), ("q6-wave", In(DrumMove.Broadside, 2.4f)),
            };
            for (float t = 0f; t < 80f && wanted.Count > 0; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (t > 30f && Brain.Phase == DrumPhase.Marching)
                {
                    Vector2 to = Brain.Position - Brain.Facing * 1.9f - Flat(Two.transform.position);
                    Pad.Stick = to.magnitude > 0.4f ? to.normalized : Vector2.zero;
                }

                if (Brain.Move != _was)
                {
                    _was = Brain.Move;
                    _began = Brain.Move == DrumMove.None ? 0d : Brain.Cue.Start;
                }

                for (int i = wanted.Count - 1; i >= 0; i--)
                {
                    if (wanted[i].now())
                    {
                        Shoot(wanted[i].name);
                        ShootNear("n" + wanted[i].name);
                        wanted.RemoveAt(i);
                        break;
                    }
                }

                yield return Frame();
            }

            Strikes = Holds = true;
            Debug.Log($"[Muster] by herself: {string.Join(" ", Moves.Select(one => $"{one.Key}:{one.Value}"))}; not pictured: {string.Join(", ", wanted.ConvertAll(one => one.name))}");
        }
    }
}
