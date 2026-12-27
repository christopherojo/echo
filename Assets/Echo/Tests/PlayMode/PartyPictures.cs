using System;
using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Pictures of four players for docs/gameplay/four-players: the title page, the HUD, the pages of a stage, and how far the shared camera
    /// goes when they part. Only with -partyPictures file; the distances are written into that file.
    /// </summary>
    public sealed class PartyPictures : PartyHands
    {
        PairNotes _notes;
        PartyConfig _party;
        (float Start, float Further) _usual;
        bool _hadNoDisk;

        static string File
        {
            get
            {
                string[] all = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(all, "-partyPictures");
                return at >= 0 && at + 1 < all.Length ? all[at + 1] : null;
            }
        }

        public override void Setup()
        {
            base.Setup();
            _hadNoDisk = JourneySave.DisableDiskIO;
            JourneySave.DisableDiskIO = true;
            JourneySave.ResetCache();
            JourneyProgression.Reset();
        }

        public override void TearDown()
        {
            if (_party != null)
            {
                _party.CameraFurtherForMany = _usual.Further;
            }

            _notes?.Dispose();
            Time.captureFramerate = 0;
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.ResetCache();
            JourneySave.DisableDiskIO = _hadNoDisk;
            base.TearDown();
        }

        void Begin(string run)
        {
            if (File == null)
            {
                Assert.Ignore("Start Unity with -partyPictures to have pictures of four players taken.");
            }

            _notes = new PairNotes(File, run, true);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Title()
        {
            Begin("title");
            yield return Load(SceneNames.MainMenu);
            Camera.main.aspect = 16f / 9f;
            var title = Object.FindAnyObjectByType<TitleMenu>();
            Gamepad[] pads = { InputSystem.GetDevice<Gamepad>(), InputSystem.AddDevice<Gamepad>(), InputSystem.AddDevice<Gamepad>() };
            for (int i = 0; i < pads.Length; i++)
            {
                int before = title.Pair.Count;
                yield return Hold(pads[i], GamepadButton.Start, () => title.Pair.Count > before);
                yield return new WaitForSecondsRealtime(0.6f);
                _notes.Picture($"{title.Pair.Count} on the title");
            }

            Assert.That(title.Pair.Count, Is.EqualTo(4));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Pages()
        {
            Begin("pages");
            yield return LoadFor(SceneNames.Arena, 4);
            Camera.main.aspect = 16f / 9f;
            yield return AllFor(1.5f);
            _notes.Picture("hud");
            SharedProgression progress = JourneyProgression.Current;
            progress.AddMemory(progress.MemoryForNextLevel);
            for (int i = 0; i < 4; i++)
            {
                Object.FindAnyObjectByType<ProgressionHud>().SetDrawerOpen(i, true);
                Party.Stats.RecordDamageDone(i, 310f + i * 87f % 130f, defeated: i != 1);
                Party.Stats.RecordParry(3 - i);
            }

            Player(3).ReceiveHit(new IncomingHit(45f, Vector3.forward, 0f));
            Player(2).ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return AllFor(1.2f);
            _notes.Picture("hud with a choice and one down");
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            ((UnityEngine.UI.Button)pause.Stack.Current.Find(UpgradesPanel.Name)).onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
            _notes.Picture("upgrades");
            pause.Stack.Back();
            yield return null;
            pause.Stack.Back();
            GamePause.Resume();
            yield return null;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 500;
            // The picture is 960 wide.
            canvas.GetComponent<UnityEngine.UI.CanvasScaler>().scaleFactor = 0.5f;
            StageSummaryPanel panel = StageSummaryPanel.Build(canvas.transform, Party.Stats.Snapshot(Party.PartyConfig), null);
            for (int i = 0; i < 300 && !panel.Settled; i++)
            {
                panel.Tick(0.03f);
            }

            yield return new WaitForSecondsRealtime(0.3f);
            // It fits itself to the window, which isn't as wide as the picture.
            panel.transform.Find("Page").localScale = Vector3.one;
            _notes.Picture("numbers of the stage");
        }

        /// <summary>Two, three and four at given distances: how far away the camera is, how tall somebody is in a picture of 1080 lines, and whether all are in it.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator Apart([Values(2, 4)] int players)
        {
            Begin($"apart-{players}");
            Time.captureFramerate = 30;
            yield return LoadFor(SceneNames.Arena, players);
            Camera camera = Camera.main;
            camera.aspect = 16f / 9f;
            _party = Party.PartyConfig;
            _usual = (_party.SoftSeparationStartMany, _party.CameraFurtherForMany);
            foreach (bool further in players > 2 ? new[] { false, true } : new[] { false })
            {
                _party.CameraFurtherForMany = further ? _usual.Further : 0f;
                foreach (string how in players > 2 ? new[] { "all", "one", "deep" } : new[] { "all", "deep" })
                {
                    foreach (float apart in new[] { 3f, 8f, 14f, 20f, 26f })
                    {
                        // As many corners as there are players; or three together, and one who has gone off to the side or up the picture.
                        for (int i = 0; i < players; i++)
                        {
                            Vector3 at = players == 2
                                ? (how == "deep" ? Vector3.forward : Vector3.right) * ((i - 0.5f) * apart)
                                : how == "all" ? Quaternion.Euler(0f, 45f + 90f * i, 0f) * Vector3.forward * (apart * 0.5f)
                                : i == 3 ? (how == "one" ? Vector3.right : Vector3.forward) * (apart * 0.5f)
                                : (how == "one" ? Vector3.left : Vector3.back) * (apart * 0.5f) + Quaternion.Euler(0f, 120f * i, 0f) * Vector3.forward;
                            Put(Player(i), at);
                        }

                        yield return AllFor(3.5f);
                        Vector3 middle = Party.Players.Aggregate(Vector3.zero, (sum, player) => sum + player.transform.position) / players;
                        float far = Vector3.Dot(middle - camera.transform.position, camera.transform.forward);
                        float tall = 1.8f / (2f * far * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1080f;
                        int seen = Party.Players.Count(player =>
                        {
                            Vector3 at = camera.WorldToViewportPoint(player.transform.position + Vector3.up);
                            return at.x > 0f && at.x < 1f && at.y > 0f && at.y < 1f;
                        });
                        _notes.Line(("players", players), ("how", how), ("further", further), ("apart", apart), ("camera", far), ("tallPx", tall), ("seen", seen));
                        if (players > 2 && further)
                        {
                            _notes.Picture($"{how} {apart:0} m");
                        }
                    }
                }
            }
        }
    }
}
