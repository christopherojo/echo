using System;
using System.Collections;
using System.IO;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>Pictures of the Lantern Keeper as the players see him. Only with -keeperPictures FOLDER.</summary>
    public class KeeperCapture : KeeperHands
    {
        string _folder;

        static string Folder()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-keeperPictures");
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        void Shoot(string name)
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
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), pixels.EncodeToPNG());
            camera.targetTexture = before;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }

        IEnumerator Begin()
        {
            _folder = Folder();
            if (_folder == null)
            {
                Assert.Ignore("Start Unity with -keeperPictures FOLDER to take them.");
            }

            Directory.CreateDirectory(_folder);
            yield return Enter(two: true);
        }

        IEnumerator Shot(string name, KeeperAct act, float time, Action each = null)
        {
            yield return Act(act, time, () =>
            {
                Heal();
                if (Brain.Act == act)
                {
                    each?.Invoke();
                }
            });
            Shoot(name);
        }

        void Stand(Vector2 one, Vector2 two)
        {
            Put(One, On(one));
            Put(Two, On(two));
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Entrance()
        {
            yield return Begin();
            Stand(new Vector2(-1.4f, -18f), new Vector2(1.4f, -18f));
            yield return For(0.6f);
            Shoot("01-he-waits");
            Stand(new Vector2(-1.4f, -13f), new Vector2(1.4f, -13f));
            yield return Shot("02-hangs-a-lamp", KeeperAct.HangLamp, 1.5f);
            Stand(new Vector2(0f, 0f), new Vector2(3.4f, 1f));
            yield return Shot("03-it-hangs", KeeperAct.HangLamp, 3f);
            yield return Shot("04-greets", KeeperAct.Greet, 1.5f);
            yield return Shot("05-hat-off", KeeperAct.Unveil, 1.5f);
            yield return Shot("06-crown", KeeperAct.Unveil, 3f);
            yield return Shot("07-changed", KeeperAct.Unveil, 3.75f);
            yield return Shot("08-stands", KeeperAct.Unveil, 4.8f);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Pole()
        {
            yield return Begin();
            yield return Into(KeeperPart.Pole, KeeperAct.Swing);
            Action near = () => Stand(Off(2.3f, -0.3f), Off(4.6f, 2.4f));
            yield return Shot("11-swing-windup", KeeperAct.Swing, 0.55f, near);
            yield return Shot("12-swing-pole", KeeperAct.Swing, 0.84f, near);
            yield return Shot("13-swing-lantern", KeeperAct.Swing, 1.0f, near);
            yield return Into(KeeperPart.Pole, KeeperAct.Drop);
            yield return Shot("14-drop-windup", KeeperAct.Drop, 0.8f, near);
            yield return Shot("15-drop-lands", KeeperAct.Drop, 1.06f, near);
            yield return Shot("16-drop-arc", KeeperAct.Drop, 1.6f, near);
            yield return Into(KeeperPart.Pole, KeeperAct.Prod);
            yield return Act(KeeperAct.Prod, 0f, () => Stand(Off(1.2f, -0.4f), Off(1.2f, 0.6f)));
            yield return Shot("17-prod", KeeperAct.Prod, 0.42f, () => Stand(Off(1.3f), Off(4f, 2f)));
            yield return Into(KeeperPart.Pole);
            yield return Shot("18-shuts-four-arcs", KeeperAct.Shut, 0.7f, () => Stand(Off(2.8f, 0.6f), Off(-4f, 2.4f)));
            yield return Shot("19-first-flares", KeeperAct.Shut, 1.12f);
            yield return Shot("20-second-cuts", KeeperAct.Shut, 1.42f);
            yield return Into(KeeperPart.Pole);
            Stand(new Vector2(0f, 1f), new Vector2(-5f, 9f));
            yield return While(() => Brain.Act == KeeperAct.Open && Brain.Time > 0.7f, 60f, "It bursts", () =>
            {
                Heal();
                if (Brain.Arcs.Count > 0)
                {
                    Brain.CutLoose(Brain.Arcs[0].Number, 1);
                }
            });
            Shoot("21-burst-open");
            FellAPiece();
            yield return For(0.35f);
            Shoot("22-piece-falls");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Hooks()
        {
            yield return Begin();
            yield return Into(KeeperPart.Pole, KeeperAct.Swing, fewer: 1);
            yield return ParryTheGreatOne(KeeperBlow.Lantern, () => Stand(Off(3f), Off(4f, 2f)));
            yield return For(0.4f);
            Shoot("23-parried-open");
            FellAPiece();
            yield return Shot("24-pole-breaks", KeeperAct.Break, 1.1f, () => Stand(Off(3f, -1f), Off(3.4f, 1.6f)));
            Action both = () => Stand(Off(2.4f, -2.6f), Off(2.8f, 2.6f));
            yield return Into(KeeperPart.Hooks, KeeperAct.Both);
            yield return While(() => Brain.Act == KeeperAct.Both, 20f, "One for each", Heal);
            yield return Shot("25-both-windup", KeeperAct.Both, 0.78f, both);
            yield return Shot("26-both-land", KeeperAct.Both, 0.99f, both);
            yield return While(() => Brain.HookAt(0).Landed && Brain.HookAt(1).Landed, 1f, "Both land", both);
            Brain.Parried(KeeperBlow.Hook, 0);
            Brain.Parried(KeeperBlow.Hook, 1);
            yield return Shot("27-strung", KeeperAct.Open, 0.9f, both);
            yield return Into(KeeperPart.Hooks, KeeperAct.Dance);
            Action dance = () => Stand(Off(2f, 0.2f), Off(4.5f, 3f));
            yield return Shot("28-dance-first", KeeperAct.Dance, 0.5f, dance);
            yield return Shot("29-dance-waits", KeeperAct.Dance, 1.35f, dance);
            yield return Shot("30-dance-last", KeeperAct.Dance, 1.64f, dance);
            yield return Into(KeeperPart.Hooks, KeeperAct.Snatch);
            Action close = () => Stand(Off(1.7f, 0.6f), Off(-1.2f, 1.6f));
            yield return Shot("31-snatch-windup", KeeperAct.Snatch, 0.45f, close);
            yield return Shot("32-snatch", KeeperAct.Snatch, 0.66f, close);
            yield return Into(KeeperPart.Hooks, KeeperAct.Bind);
            Stand(new Vector2(-3f, -4f), new Vector2(3f, -4f));
            yield return Shot("33-bind-whirls", KeeperAct.Bind, 1.2f);
            yield return While(() => Brain.IsTied, 3f, "Tied", Heal);
            yield return For(0.5f);
            Shoot("34-tied");
            Keys.Stick = Vector2.left;
            Pad.Stick = Vector2.right;
            yield return For(0.9f);
            Shoot("35-tied-tight");
            Keys.Stick = Pad.Stick = Vector2.zero;
            Brain.Wanted = KeeperAct.Snatch;
            yield return Act(KeeperAct.Snatch, 0.75f, () => Stand(Off(1f, 1.7f), Off(1f, -1.7f)));
            for (float away = 1f; Brain.Act != KeeperAct.Open && away > -5f; away -= 6.5f / 60f)
            {
                Stand(Off(away, 1.7f), Off(away, -1.7f));
                yield return Frame();
            }

            yield return Shot("36-tripped", KeeperAct.Open, 0.45f);
            yield return Shot("37-lies-open", KeeperAct.Open, 1.6f);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Crown()
        {
            yield return Begin();
            yield return Into(KeeperPart.Hooks, KeeperAct.Dance, fewer: 1);
            yield return Act(KeeperAct.Dance, 0.3f);
            Brain.Parried(KeeperBlow.LastCut, 0);
            yield return For(0.4f);
            FellAPiece();
            yield return Shot("41-rise", KeeperAct.Rise, 2.4f, () => Stand(new Vector2(-3f, -5f), new Vector2(3f, -5f)));
            yield return Into(KeeperPart.Crown, KeeperAct.BeamStart);
            Stand(new Vector2(-3f, -5f), new Vector2(3f, -5f));
            yield return Shot("42-lighthouse-starts", KeeperAct.BeamStart, 0.9f);
            Action inside = () =>
            {
                Vector2 side = Quaternion.Euler(0f, 0f, -Brain.BeamHeading - 90f) * Vector2.up;
                Stand(side * 3.4f, -side * 3.4f);
            };
            yield return Shot("43-lighthouse", KeeperAct.Beam, 1.2f, inside);
            yield return Shot("44-lighthouse-later", KeeperAct.Beam, 3.1f, inside);
            yield return Shot("45-lighthouse-turns", KeeperAct.Beam, 5.4f, inside);
            for (int i = 0; Brain.Flames > 0 && i < 20; i++)
            {
                Brain.Strike(i % 2, Brain.Forward, false, 1f, out _);
            }

            yield return Shot("46-lighthouse-out", KeeperAct.Open, 1.3f);
            yield return Into(KeeperPart.Crown, KeeperAct.LightLamp);
            Stand(new Vector2(-3f, -4f), new Vector2(4f, -1f));
            yield return Shot("47-bows", KeeperAct.LightLamp, 0.9f);
            yield return Shot("48-lamp-flies", KeeperAct.LightLamp, 1.45f);
            Brain.Wanted = KeeperAct.Bind; // he can't do that here
            yield return For(1.6f);
            Shoot("49-lamp-burns");
            yield return For(4.2f);
            Shoot("50-lamp-low");
            yield return Into(KeeperPart.Crown, KeeperAct.Grasp);
            Stand(new Vector2(-5f, -4f), new Vector2(5f, -4f));
            yield return Shot("51-hands-open", KeeperAct.Grasp, 0.85f, Heal);
            yield return Shot("52-pulls", KeeperAct.Grasp, 1.7f, Heal);
            yield return Shot("53-hands-close", KeeperAct.Grasp, 3.12f, Heal);
            yield return Into(KeeperPart.Crown, KeeperAct.Flail);
            Action near = () => Stand(Off(1.9f, 0.2f), Off(4f, 2.6f));
            yield return Shot("54-flail-windup", KeeperAct.Flail, KeeperMoves.Flail[0] - 0.4f, near);
            yield return Shot("55-flail", KeeperAct.Flail, KeeperMoves.Flail[0], near);
            yield return Shot("56-flail-third", KeeperAct.Flail, KeeperMoves.Flail[2], near);
            yield return Into(KeeperPart.Crown);
            Two.Drain(9999f);
            Put(One, On(new Vector2(-4f, -3f)));
            yield return Shot("57-one-is-down", KeeperAct.Stomp, KeeperMoves.StompAt + 0.2f);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheGreatEcho()
        {
            yield return Begin();
            Action apart = () => Stand(Off(6f, -3.4f), Off(6f, 3.4f));
            yield return Into(KeeperPart.Echo, KeeperAct.Stamp);
            yield return Shot("71-lantern-up", KeeperAct.Stamp, KeeperMoves.StampAt - 0.35f, apart);
            yield return Shot("72-ring", KeeperAct.Stamp, KeeperMoves.StampAt + 0.3f, apart);
            yield return Shot("73-sticks", KeeperAct.Stamp, KeeperMoves.StampAt + 1.2f, apart);
            for (int i = 0; Brain.IsStuck && i < 20; i++)
            {
                Brain.StrikeLantern(i % 2, 1f, false, out _);
            }

            yield return Shot("74-on-its-knee", KeeperAct.Open, 1.2f, () => Stand(Off(1.8f, -1.8f), Off(1.8f, 1.8f)));
            yield return Into(KeeperPart.Echo, KeeperAct.Palm);
            yield return Shot("75-hand-gathers", KeeperAct.Palm, KeeperMoves.PalmFrom - 0.2f, apart);
            yield return Shot("76-hand-sweeps", KeeperAct.Palm, KeeperMoves.PalmFrom + 0.5f, apart);
            yield return Into(KeeperPart.Echo, KeeperAct.Reap);
            yield return Shot("77-whirls", KeeperAct.Reap, 1.1f, apart);
            yield return Shot("78-goes-round", KeeperAct.Reap, KeeperMoves.ReapFrom + 0.6f, apart);
            yield return Into(KeeperPart.Echo, KeeperAct.Mirror);
            yield return Shot("79-their-own", KeeperAct.Mirror, KeeperMoves.MirrorStrikes - 0.7f, apart);
            yield return Shot("80-they-strike", KeeperAct.Mirror, KeeperMoves.MirrorStrikes - 0.05f);
            yield return Into(KeeperPart.Echo, KeeperAct.Leap);
            yield return While(() => Brain.ShadowDark > 0.7f, 30f, "It falls", Heal);
            Shoot("81-shadow");
            yield return While(() => Brain.Act == KeeperAct.Leap && Brain.Time > Brain.LeapLands(0) + 0.1f, 2f, "It lands", Heal);
            Shoot("82-lands");
            yield return Into(KeeperPart.Echo, KeeperAct.Call, fewer: 1);
            NearlyFells(0.2f);

            yield return While(() => Brain.Pasts.Where(past => !past.IsSpent).Count() == 2, 40f, "The next one comes", Heal);
            yield return For(0.4f);
            Shoot("86-one-after-another");
            foreach (KeeperPastKind kind in Enum.GetValues(typeof(KeeperPastKind)))
            {
                yield return Into(KeeperPart.Echo, KeeperAct.Call);
                Brain.WantedPast = kind;
                yield return While(() => Brain.Pasts.Any(past => past.Shown >= 1f), 25f, kind.ToString(), Heal);
                Shoot($"83-{kind}");
            }

            yield return Into(KeeperPart.Echo, KeeperAct.Away, fewer: 1);
            yield return Shot("84-outside", KeeperAct.Away, KeeperMoves.AwayGoes + Fight.Config.AwayStrikesFirst + 0.9f);
        }

        /// <summary>What flies out at whoever keeps away, the chain across the hall, all the way round, and the echo of himself.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator FarOut()
        {
            yield return Begin();
            yield return Into(KeeperPart.Pole, KeeperAct.Cast);
            yield return Shot("85-cast-winds", KeeperAct.Cast, KeeperMoves.CastLeaves - 0.15f);
            yield return Shot("85-cast-flies", KeeperAct.Cast, KeeperMoves.CastLands - 0.1f);
            yield return Shot("85-cast-lands", KeeperAct.Cast, KeeperMoves.CastLands + 0.05f);
            yield return Shot("85-cast-comes-home", KeeperAct.Cast, KeeperMoves.CastHauls + 0.35f);
            yield return Into(KeeperPart.Hooks, KeeperAct.Fetch);
            yield return Shot("87-hook-winds", KeeperAct.Fetch, KeeperMoves.FetchLands - KeeperMoves.FetchFlies - 0.1f);
            yield return Shot("87-hook-flies", KeeperAct.Fetch, KeeperMoves.FetchLands - 0.1f);
            yield return Shot("87-hook-hauls", KeeperAct.Fetch, KeeperMoves.FetchLands + KeeperMoves.HookHolds + 0.2f);
            yield return Into(KeeperPart.Hooks, KeeperAct.Rake);
            yield return Act(KeeperAct.Rake, 0f, Heal);
            Stand(Off(4.5f, 1.4f), Off(4f, -1.4f));
            yield return Shot("88-chain-lies", KeeperAct.Rake, KeeperMoves.RakeFrom - 0.1f);
            yield return Shot("88-chain-comes", KeeperAct.Rake, KeeperMoves.RakeFrom + 0.45f);
            yield return Into(KeeperPart.Hooks, KeeperAct.Spin);
            yield return Shot("89-spin-winds", KeeperAct.Spin, KeeperMoves.SpinFrom - 0.2f);
            yield return Shot("89-spin-round", KeeperAct.Spin, KeeperMoves.SpinFrom + 0.6f);

            // It only comes in a real fight: of each part the first one, as it forms and as it strikes.
            BossChain.Singly = false;
            foreach (KeeperPart part in new[] { KeeperPart.Hooks, KeeperPart.Crown })
            {
                yield return Into(part);
                yield return While(() => Brain.Self != null && Brain.Self.Time > 0.5f, 60f, "His own echo", Heal);
                Shoot($"90-his-echo-{part}-forms");
                int first = Brain.Self.Number;
                yield return While(() => Brain.Self == null || Brain.Self.Number != first || Brain.Self.Struck, 4f, "It strikes", Heal);
                Shoot($"90-his-echo-{part}-strikes");
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator End()
        {
            yield return Begin();
            Stand(new Vector2(-1.4f, -13f), new Vector2(1.4f, -13f));
            yield return While(() => Brain.Stage == KeeperStage.Fight, 30f, "He fights", Heal);
            KeeperBlow[] by = { KeeperBlow.Lantern, KeeperBlow.LastCut, KeeperBlow.Flail, KeeperBlow.Reap };
            KeeperAct[] acts = { KeeperAct.Swing, KeeperAct.Dance, KeeperAct.Flail, KeeperAct.Reap };
            for (int i = 0; i < KeeperBrain.AllPieces; i++)
            {
                Brain.Wanted = acts[i / 2];
                yield return While(() => Brain.Act == Brain.Wanted, 25f, "Next", () =>
                {
                    Heal();
                    Stand(new Vector2(-3f, -5f), new Vector2(3f, -5f));
                });
                yield return ParryTheGreatOne(by[i / 2], Heal);
                yield return For(0.3f);
                FellAPiece();
                yield return For(1.6f);
                if (i == 5)
                {
                    yield return Shot("60-he-falls", KeeperAct.FalseEnd, KeeperMoves.FallenAt - 0.4f);
                    yield return Shot("60-he-remembers", KeeperAct.FalseEnd, 4.6f);
                    yield return Shot("60-heart", KeeperAct.FalseEnd, KeeperMoves.HeartAt + 0.08f);
                    yield return Shot("60-pulled-up", KeeperAct.FalseEnd, KeeperMoves.FalseEnd - 0.5f);
                    yield return Shot("60-kicked", KeeperAct.Tear, KeeperMoves.KickAt + 0.1f);
                    yield return Shot("60-tears-out", KeeperAct.Tear, KeeperMoves.KickEnds + 0.4f);
                    yield return Shot("60-great", KeeperAct.Tear, KeeperMoves.Tear - 0.2f);
                }
            }

            yield return Shot("61-falls", KeeperAct.Fall, 1.2f);
            yield return Shot("61-bursts", KeeperAct.Fall, KeeperMoves.ShatterAt + 0.06f);
            yield return Shot("62-he-lies-there", KeeperAct.Fall, KeeperMoves.ShowsHim + 1.4f);
            yield return Shot("63-his-lantern-is-out", KeeperAct.Fall, KeeperMoves.LampDies + 1.4f);
        }
    }
}
