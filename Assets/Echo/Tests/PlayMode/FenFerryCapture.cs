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
    /// <summary>Pictures of the Ferry Warden as two players see her, and the whole fight once. Only with -ferryPictures FOLDER.</summary>
    public class FenFerryCapture : FenFerryHands
    {
        readonly HashSet<FerryPhase> _signs = new HashSet<FerryPhase>();
        List<(FerryPhase phase, float time, string name)> _wanted;
        float _shown;
        string _folder;

        /// <summary>A test goes on before the frame's last updates: everything still lies as the frame before was drawn.</summary>
        void Take(string name, int width = 1280)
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
        void TakeNear(string name)
        {
            Transform eye = Camera.main.transform;
            (Vector3 at, Quaternion turn) = (eye.position, eye.rotation);
            Vector3 aim = Warden.transform.position + Vector3.up * 1.6f;
            eye.position = aim + new Vector3(-1.5f, 3.6f, -8f);
            eye.LookAt(aim);
            Take(name);
            eye.SetPositionAndRotation(at, turn);
        }

        void Prepare()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-ferryPictures");
            if (at < 0 || at + 1 >= args.Length)
            {
                Assert.Ignore("Start Unity with -ferryPictures FOLDER to take them.");
            }

            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Looks()
        {
            Prepare();
            yield return Begin(two: true);
            // The first picture only makes the Editor compile the shaders.
            Take("a1-aboard");
            yield return For(4f);
            Take("a1-aboard", 1920);
            for (float t = 0f; t < 6f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = Pad.Stick = Vector2.right;
                yield return Frame();
            }

            Rest();
            foreach ((float at, string name) in new[] { (0.8f, "a2-looks-back"), (2.6f, "a3-turns"), (4.3f, "a4-steps"), (5.6f, "a5-ready") })
            {
                yield return Until(() => Brain.PhaseTime >= at || Brain.Phase != FerryPhase.Entrance, 4f, name);
                Take(name);
                TakeNear("n" + name);
            }

            // How far it leans, each way.
            foreach ((Vector2 at, string name) in new[] { (new Vector2(0f, -8.4f), "b1-near-side-down"), (new Vector2(0f, 8.4f), "b2-far-side-down"), (new Vector2(11.6f, 0f), "b3-east-down"), (new Vector2(-11.6f, 0f), "b4-west-down") })
            {
                Vector2 beside = at.x == 0f ? new Vector2(2.4f, 0f) : new Vector2(0f, 2.4f);
                for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                {
                    Heal();
                    Brain.Force(FerryPhase.Rise);
                    Brain.Place(at, -at.normalized);
                    Put(One, AtDeck(at + beside));
                    Put(Two, AtDeck(at - beside));
                    yield return Frame();
                }

                Take(name);
            }

            // Where it lands, and what lies between.
            foreach (float far in new[] { 20f, 40f, 60f })
            {
                Transform marsh = GameObject.Find("Marsh").transform;
                Vector3 home = marsh.position;
                marsh.position = home + Vector3.left * (far - Warden.Travelled);
                Take($"c-after-{far:F0}-m");
                marsh.position = home;
            }
        }

        void Want()
        {
            _signs.Clear();
            _shown = 0f;
            _wanted = new List<(FerryPhase phase, float time, string name)>
            {
                (FerryPhase.Chop, 0.7f, "chop-lifts"), (FerryPhase.Chop, 0.95f, "chop-lands"), (FerryPhase.Butt, 0.45f, "butt-draws"), (FerryPhase.Butt, 0.68f, "butt-lands"),
                (FerryPhase.Scoop, 0.6f, "scoop-draws"), (FerryPhase.Scoop, 0.95f, "scoop-lifts"), (FerryPhase.Stamp, 0.95f, "stamp-high"), (FerryPhase.Stamp, 1.3f, "stamp-down"),
                (FerryPhase.Leap, 0.6f, "leap-crouch"), (FerryPhase.Leap, 1.2f, "leap-flies"), (FerryPhase.Leap, 1.8f, "leap-lands"), (FerryPhase.Lance, 0.9f, "lance-aims"), (FerryPhase.Lance, 1.5f, "lance-runs"),
                (FerryPhase.Shove, 0.5f, "shove-draws"), (FerryPhase.Shove, 0.8f, "shove-sends"), (FerryPhase.Burst, 1f, "lashings-burst"), (FerryPhase.TakeYoke, 1f, "takes-the-ballast"),
                (FerryPhase.Rock, 0.7f, "rocks-1"), (FerryPhase.Rock, 1.7f, "rocks-2"), (FerryPhase.Rock, 2.8f, "rocks-3"), (FerryPhase.Slide, 0.35f, "slides"), (FerryPhase.Crashed, 0.6f, "crashed"),
                (FerryPhase.Brink, 0.6f, "brink"), (FerryPhase.Reel, 0.5f, "reels"), (FerryPhase.Down, 0.8f, "down"), (FerryPhase.Brace, 1f, "holds-on"),
            };
        }

        /// <summary>Takes whatever is wanted of this moment.</summary>
        void Watch(string who)
        {
            _shown = Warden.HeavySign.gameObject.activeSelf ? _shown + Time.deltaTime : 0f;
            bool shoots = false;
            for (int i = _wanted.Count - 1; i >= 0; i--)
            {
                if (Brain.Phase == _wanted[i].phase && Brain.PhaseTime >= _wanted[i].time && Brain.PhaseTime < _wanted[i].time + 0.2f)
                {
                    shoots = true;
                    Take($"{who}-{_wanted[i].name}");
                    TakeNear($"{who}n-{_wanted[i].name}");
                    _wanted.RemoveAt(i);
                }
            }

            if (!shoots && _shown > 0.18f && _signs.Add(Brain.Phase))
            {
                Take($"{who}-red-sign-{Brain.Phase}", 1920);
            }
        }

        /// <summary>Two who keep away from her, one of them standing still: she comes to them all the same.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator WhoKeepsAway()
        {
            Prepare();
            yield return BeginFight(two: true);
            Want();
            for (float t = 0f; t < 75f; t += Time.deltaTime)
            {
                if (t > 25f && Warden.Health.Fraction > 0.6f)
                {
                    Warden.Health.Damage(Warden.Health.Current - Warden.Health.Max * 0.6f);
                    Brain.HealthLeft = Warden.Health.Fraction;
                }

                Heal();
                KeepAway();
                Watch("k");
                yield return Frame();
            }

            Rest();
            Debug.Log($"[FenFerry] keeping away: struck {Warden.HitsDealt} times, {Warden.Overboards} overboard, steepest {Steepest:F1}, saw {string.Join(" ", Seen)}");
            Assert.That(Seen, Does.Contain(FerryPhase.Lance));
            Assert.That(Seen, Does.Contain(FerryPhase.Shove));
            Assert.That(Warden.HitsDealt, Is.GreaterThan(4), "Far away is no safe spot.");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheFight([Values(true, false)] bool two)
        {
            Prepare();
            yield return BeginFight(two);
            string who = two ? "f" : "s";
            Want();
            float beaten = -1f, began = Time.time;
            var stages = new List<string>();
            int stage = 0;
            var ends = new List<(float time, string name)> { (0.8f, "g1-lets-go"), (2f, "g2-lets-go"), (3.2f, "g3-lets-go"), (4.1f, "g4-breaks"), (5f, "g5-pieces") };
            for (float t = 0f; t < 420f && ends.Count > 0; t += Time.deltaTime)
            {
                Heal();
                Fight();
                if (Brain.Stage != stage)
                {
                    stage = Brain.Stage;
                    stages.Add($"{t:F0} s");
                }

                Watch(who);
                if (Warden.IsBeaten)
                {
                    beaten = beaten < 0f ? t : beaten;
                    if (t - beaten >= ends[0].time)
                    {
                        Take($"{who}-{ends[0].name}");
                        ends.RemoveAt(0);
                    }
                }

                yield return Frame();
            }

            Rest();
            Debug.Log($"[FenFerry] whole fight, {(two ? "two" : "one")}: beaten after {beaten:F0} s (stages at {string.Join(", ", stages)}), open {Openings} times, {Warden.HitsDealt} hits dealt, {Warden.Overboards} overboard, steepest {Steepest:F1}, saw {string.Join(" ", Seen)}; not pictured: {string.Join(", ", _wanted.ConvertAll(one => one.name))}; ran {Time.time - began:F0} s");
            yield return TakeClasp(Arena, 12);
            yield return Until(() => Arena.HasLanded, 45f, "It lands");
            yield return For(0.5f);
            Take($"{who}-h-landed", 1920);
        }
    }
}
