using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>Three and four through their own devices: they join, go, come back, help each other up, and go to the next stage together.</summary>
    public class FourPlayersPlayTests : PartyHands
    {
        GameSettings _before;
        string _save;
        bool _hadNoDisk;

        public override void Setup()
        {
            base.Setup();
            _before = SettingsService.Current.Clone();
            _hadNoDisk = JourneySave.DisableDiskIO;
            _save = Path.Combine(Path.GetTempPath(), $"echo-four-players-{System.Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
        }

        public override void TearDown()
        {
            PadLostPage.Enabled = false;
            GamePause.Resume();
            SettingsService.Set(_before);
            PartyHandoff.Clear();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneySave.DisableDiskIO = _hadNoDisk;
            JourneyTally.Current = new JourneyTally();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        [UnityTest, Timeout(120000)]
        public IEnumerator FourJoin_EachMovesOnlyTheirOwn_AndHasAColourABarAndAPlaceInThePicture()
        {
            yield return LoadFor(SceneNames.Arena, 4);
            yield return AllFor(0.5f);
            Assert.That(Party.Players.Select(player => player.PlayerIndex), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(Party.Players.Select(player => player.Color).Distinct().Count(), Is.EqualTo(4));
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(4));
            var bars = Object.FindAnyObjectByType<PlayerHealthBars>();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(bars.ShownFraction(i), Is.EqualTo(1f).Within(0.01f), $"Player {i + 1}'s bar");
            }

            // Nobody came out of the ground, or inside somebody else.
            foreach (PlayerController one in Party.Players)
            {
                Assert.That(one.IsGrounded, Is.True, State(one));
                Assert.That(Party.Players.Where(other => other != one).Min(other => (Flat(other.transform.position) - Flat(one.transform.position)).magnitude), Is.GreaterThan(0.7f));
            }

            for (int i = 0; i < 4; i++)
            {
                Vector3[] was = Party.Players.Select(player => player.transform.position).ToArray();
                Hands[i].Stick = i % 2 == 0 ? Vector2.left : Vector2.right;
                yield return AllFor(0.4f);
                Hands[i].Stick = Vector2.zero;
                yield return AllFor(0.3f);
                for (int other = 0; other < 4; other++)
                {
                    float gone = (Player(other).transform.position - was[other]).magnitude;
                    Assert.That(gone, other == i ? Is.GreaterThan(0.5f) : (NUnit.Framework.Constraints.IResolveConstraint)Is.LessThan(0.2f), $"Player {i + 1} walks, player {other + 1} went {gone:F2} m");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverJoinedLast_Goes_AndComesBackWithTheirPad()
        {
            JourneyProgression.Reset();
            yield return LoadFor(SceneNames.Arena, 4);
            Color worn = Player(3).Color;
            var second = (Gamepad)Devices[1];
            var fourth = (Gamepad)Devices[3];
            for (float t = 0f; t < PlayerJoinManager.LeaveHold + 0.4f; t += Time.unscaledDeltaTime)
            {
                InputSystem.QueueStateEvent(second, new GamepadState().WithButton(GamepadButton.Select));
                yield return null;
            }

            InputSystem.QueueStateEvent(second, new GamepadState());
            Assert.That(Party.Players.Count, Is.EqualTo(4), "Places have numbers: only the last one goes.");
            yield return Hold(fourth, GamepadButton.Select, () => Party.Players.Count < 4);
            Assert.That(Party.Players.Count, Is.EqualTo(3));
            yield return AllFor(0.3f);
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(3));
            Assert.That(Object.FindAnyObjectByType<PlayerHealthBars>().ShownFraction(3), Is.EqualTo(-1f), "Their bar went with them.");
            Assert.That(Player(1).InputSource.Devices, Is.EqualTo(new[] { Devices[1] }));
            Assert.That(Player(2).InputSource.Devices, Is.EqualTo(new[] { Devices[2] }));

            yield return Hold(fourth, GamepadButton.Start, () => Party.Players.Count > 3);
            Assert.That(Party.Players.Count, Is.EqualTo(4));
            Assert.That(Player(3).InputSource.Devices, Is.EqualTo(new[] { fourth }));
            Assert.That(Player(3).Color, Is.EqualTo(worn));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverHasNoPadLeft_IsWaitedFor_AndTheOthersMoveUpWhenTheyGoOn()
        {
            yield return LoadFor(SceneNames.Arena, 4);
            PadLostPage.Enabled = true;
            var page = Party.GetComponent<PadLostPage>();
            InputDevice third = Devices[2], fourth = Devices[3];
            InputSystem.RemoveDevice(Devices[1]);
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.True);
            Assert.That(Party.PadLostBy, Is.EqualTo(1));
            var button = (Button)page.Stack.Current.Find(PadLostPage.GoOnLabel);
            button.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(page.IsOpen, Is.False);
            Assert.That(Party.Players.Count, Is.EqualTo(3));
            Assert.That(Player(1).InputSource.Devices, Is.EqualTo(new[] { third }));
            Assert.That(Player(2).InputSource.Devices, Is.EqualTo(new[] { fourth }));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AnyOfThem_HelpsAnyoneUp([Values(3, 4)] int players)
        {
            yield return LoadFor(SceneNames.Arena, players);
            PlayerController fallen = Player(players - 1), helper = Player(1);
            Put(Player(0), new Vector3(-6f, 0f, -3f));
            Put(helper, new Vector3(-6f, 0f, 3f));
            Put(Player(players - 2), players == 3 ? new Vector3(-6f, 0f, 3f) : new Vector3(6f, 0f, -3f));
            var there = new Vector3(4f, 0f, 2f);
            Put(fallen, there);
            yield return AllFor(0.2f);
            fallen.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Player(0).ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return AllFor(0.6f);
            Assert.That(fallen.IsDowned && Player(0).IsDowned, Is.True, "Two lie there, and the fight isn't lost.");
            Assert.That(PartyFight.EveryoneDown(Party.Players), Is.False);

            Put(helper, there + Vector3.right * 1.1f);
            yield return AllFor(2.5f);
            Assert.That(fallen.IsDead, Is.False, "Helped up.");
            Assert.That(Player(0).IsDowned, Is.True, "They are not: nobody is with them.");

            Put(fallen, Player(0).transform.position + Vector3.right * 1.1f);
            yield return AllFor(2.5f);
            Assert.That(Player(0).IsDead, Is.False, "Whoever was helped helps the next.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator IntoTheNextStage_AllFourGoTogether_AndContinueBringsBackAllFour()
        {
            JourneySave.StartNewJourney();
            JourneyProgression.Reset();
            yield return LoadFor(SceneNames.Arena, 4);
            SharedProgression progress = JourneyProgression.Current;
            progress.AddMemory(progress.MemoryForNextLevel);
            yield return AllFor(0.5f);
            var hud = Object.FindAnyObjectByType<ProgressionHud>();
            var chosen = new List<UpgradeKind>();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(hud.IsShowingOfferFor(i), Is.True, $"Player {i + 1} may choose.");
                chosen.Add(progress.CurrentOfferFor(i)[i % 3]);
                Assert.That(hud.PickForPlayer(i, i % 3), Is.True);
            }

            PartyHandoff.Set(PartyHandoff.Capture(SceneNames.Greenwood, Party.Players, 0));
            yield return SceneManager.LoadSceneAsync(SceneNames.Greenwood, LoadSceneMode.Single);
            yield return null;
            Party = Object.FindAnyObjectByType<PlayerJoinManager>();
            yield return AllFor(0.5f);
            Assert.That(Party.Players.Count, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Player(i).InputSource.Devices, Is.EqualTo(new[] { Devices[i] }), $"Player {i + 1}'s device");
                Assert.That(JourneyProgression.Current.UpgradesFor(i).CountOf(chosen[i]), Is.EqualTo(1), $"Player {i + 1}'s upgrade");
                Assert.That(Player(i).IsGrounded, Is.True, State(Player(i)));
            }

            // A checkpoint, quit, and Continue on the title.
            for (int i = 0; i < 4; i++)
            {
                Player(i).Life.Health.Set(20f + 15f * i);
            }

            Party.SetCheckpoint(Player(0).transform.position, 2);
            yield return null;
            yield return null;
            Assert.That(JourneySave.Current.Checkpoint.IsWhole, Is.True, "It is saved.");
            JourneySave.ResetCache();
            JourneyProgression.Clear();
            PartyHandoff.Clear();
            Assert.That(JourneySave.Current.Progress().Picks.Length, Is.EqualTo(4), "All four are in the file.");
            JourneySave.ContinueJourney(JourneyProgression.Current);
            PartyHandoff.SetOut(SceneNames.Greenwood, Devices.Select(device => (IReadOnlyList<InputDevice>)new[] { device }).ToArray());
            yield return SceneManager.LoadSceneAsync(SceneNames.Greenwood, LoadSceneMode.Single);
            yield return null;
            Party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(Party.CameBackTo, Is.Not.Null);
            Assert.That(Party.Players.Count, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(JourneyProgression.Current.UpgradesFor(i).CountOf(chosen[i]), Is.EqualTo(1), $"Player {i + 1}'s upgrade, from the file");
                Assert.That(Player(i).Life.Health.Current, Is.EqualTo(20f + 15f * i).Within(1f), $"Player {i + 1}'s health, from the file");
            }
        }
    }
}
