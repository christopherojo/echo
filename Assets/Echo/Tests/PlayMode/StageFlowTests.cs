using System.Collections;
using System.Linq;
using System.Reflection;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The First War Front as its own stage (docs/production/tasks/003-stage-flow.md): the way there from the mill's landing,
    /// alone and together, what the party keeps, and the front, the Silent Road, Saltcoast Overlook and its market themselves.
    /// </summary>
    public class StageFlowTests : InputTestFixture
    {
        static readonly Vector3 Landing = new Vector3(13f, 0f, 221f);
        static readonly Vector3 WayOut = new Vector3(13f, 0f, 226.5f);

        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        PlayerController One => _manager.Players[0];
        PlayerController Two => _manager.Players[1];
        static string Scene => SceneManager.GetActiveScene().name;

        public override void TearDown()
        {
            PartyHandoff.Clear();
            base.TearDown();
        }

        IEnumerator Load(string scene, bool withShard = true)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            if (withShard && scene == SceneNames.Awakening)
            {
                // The fight itself is MillRunTests' business: here the party starts with it won and the shard taken.
                typeof(MillHareArena).GetMethod("TakeShard", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Object.FindAnyObjectByType<MillHareArena>(), null);
            }
        }

        static void Teleport(PlayerController player, Vector3 position)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            body.enabled = true;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, () => $"{what} [scene {Scene}, travelling {StageTravel.IsTravelling}]");
        }

        /// <summary>Holds the stick (re-applied every frame) until <paramref name="until"/>, then lets go.</summary>
        IEnumerator Walk(Vector2 stick, System.Func<bool> until, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!until() && Time.realtimeSinceStartup < end)
            {
                Set(_gamepad.leftStick, stick);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(until(), Is.True, () => $"{what} (at {_manager.Players[_manager.Players.Count - 1].transform.position})");
        }

        IEnumerator Join()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
        }

        IEnumerator ConfirmWhenReady(float maxSeconds = 10f)
        {
            yield return WaitUntil(() => StageTravel.IsReadyToContinue, maxSeconds, "Ready button enabled");
            Assert.That(StageTravel.ReadyButton, Is.Not.Null, "Transition card exposes tactile READY button.");
            Assert.That(StageTravel.ReadyButton.interactable, Is.True, "READY button is interactable.");
            Assert.That(StageTravel.ConfirmReady(), Is.True, "ConfirmReady accepted.");
        }

        IEnumerator Arrive(bool autoConfirm = true)
        {
            if (autoConfirm && Scene != SceneNames.WarFront)
            {
                yield return ConfirmWhenReady();
            }

            yield return WaitUntil(() => Scene == SceneNames.WarFront && !StageTravel.IsTravelling, 20f, "Arrived at the War Front");
            Assert.That(Object.FindObjectsByType<PlayerJoinManager>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length, Is.EqualTo(_manager.Players.Count), "Nobody twice.");
            foreach (PlayerController player in _manager.Players)
            {
                Assert.That(player.InputSource.Scripted, Is.Null, "In control.");
                Assert.That(player.transform.position.z, Is.InRange(226f, 232f), "Safe ground before the first strip.");
            }
        }

        // ---- The way there ----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Alone_WalkingOutLeadsToTheWarFront_WithHealthAndEchoesKept_TheCameraSettled_AndTheFrontWaiting()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            One.Life.Health.Set(35f);
            var echoes = One.GetComponent<EchoCaster>();
            echoes.Charges.Restore(1);
            int parts = echoes.Charges.Parts;
            float view = Camera.main.transform.eulerAngles.x;
            yield return Walk(Vector2.up, () => StageTravel.IsTravelling, 4f, "Walking out leaves");
            Assert.That(Scene, Is.EqualTo(SceneNames.Awakening), "Fades first.");
            yield return WaitUntil(() => StageTravel.ShowingCard, 4f, "The picture");
            yield return ConfirmWhenReady();

            yield return WaitUntil(() => Scene == SceneNames.WarFront, 15f, "The next stage");
            var front = Object.FindAnyObjectByType<WarFront>();
            Assert.That(front.Time, Is.EqualTo(0f), "Nothing charges before they have control.");
            yield return null;
            yield return null;
            Transform eye = Camera.main.transform;
            Vector3 centre = eye.position + eye.forward * (eye.position.y / -eye.forward.y);
            Vector3 party = Object.FindAnyObjectByType<PlayerJoinManager>().Players[0].transform.position;
            Assert.That(Vector3.Distance(centre, party), Is.LessThan(3f), $"The camera is on them from the start ({centre}, party {party}).");
            Assert.That(eye.eulerAngles.x, Is.EqualTo(view).Within(0.5f), "The same view as the stage they left.");
            yield return WaitUntil(() => !StageTravel.IsTravelling || front.Time > 0f, 5f, "Control");
            Assert.That(StageTravel.IsTravelling, Is.False);

            yield return Arrive();
            Assert.That(One.Life.Health.Current, Is.EqualTo(35f));
            Assert.That(One.GetComponent<EchoCaster>().Charges.Parts, Is.EqualTo(parts));
            Assert.That(One.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _keyboard, _gamepad }));
            float z = One.transform.position.z;
            yield return Walk(Vector2.up, () => One.transform.position.z > z + 1f, 3f, "They walk on");
            Assert.That(front.Time, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator WithoutTheShard_TheWayOutStaysShut_AndSaysWhy_UntilTheyHaveIt()
        {
            yield return Load(SceneNames.Awakening, withShard: false);
            var arena = Object.FindAnyObjectByType<MillHareArena>();
            var exit = Object.FindAnyObjectByType<StageExit>();
            Teleport(One, WayOut);
            yield return new WaitForSeconds(1.2f);
            Assert.That(StageTravel.IsTravelling, Is.False, "However they got here.");
            Assert.That(exit.Message, Does.Contain("shard"));
            yield return Walk(Vector2.down, () => One.transform.position.z < 223f, 4f, "Free to turn back");
            Assert.That(exit.Message, Is.Empty);

            // From the court, the gate itself holds: walked into, and thrown at.
            Teleport(One, new Vector3(13f, 0f, 216.1f)); // close to the gate, too far from the centre to wake the Hare
            yield return null;
            Assert.That(arena.NorthOpen, Is.False);
            yield return Push(Vector2.up, 1f);
            Assert.That(One.transform.position.z, Is.LessThan(218f), "Walking into it.");
            for (int i = 0; i < 3; i++)
            {
                One.Life.Health.Set(100f);
                One.ReceiveHit(new IncomingHit(1f, Vector3.forward, 15f, throws: true));
                yield return new WaitForSeconds(1.6f);
                Assert.That(One.transform.position.z, Is.LessThan(218f), $"Throw {i + 1}, as hard as the Hare's kick");
            }
        }

        [UnityTest]
        public IEnumerator StageTravel_WaitsPastCardTimeWithoutAutoAdvancing_AndAdvancesWhenReadyClicked()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, WayOut);
            yield return WaitUntil(() => StageTravel.ShowingCard, 5f, "The picture");
            yield return WaitUntil(() => StageTravel.HasReachedDestination && StageTravel.IsWaitingForReady, 10f, "Runners reach destination and wait");

            // Wait well past CardTime without clicking or pressing Confirm: must NEVER auto-advance!
            yield return new WaitForSecondsRealtime(0.85f);
            Assert.That(Scene, Is.EqualTo(SceneNames.Awakening), "StageTravel must NOT auto-advance past CardTime.");
            Assert.That(StageTravel.IsTravelling, Is.True);
            Assert.That(StageTravel.IsWaitingForReady, Is.True);
            Assert.That(StageTravel.ReadyButton, Is.Not.Null);
            Assert.That(StageTravel.ReadyButton.interactable, Is.True);

            // Clicking the tactile READY button advances cleanly to WarFront.
            StageTravel.ReadyButton.onClick.Invoke();
            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator StageTravel_ZeroMouseNavigation_SwitchesBetweenChapterPageAndReadyWithAD_AndConfirmsWithJ()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, WayOut);
            yield return WaitUntil(() => StageTravel.IsReadyToContinue, 10f, "Ready controls active");
            Assert.That(StageTravel.StoryButton, Is.Not.Null, "WarFront transition exposes CHAPTER PAGE button.");
            Assert.That(StageTravel.IsReadyButtonFocused, Is.True, "READY starts focused by default.");

            // Press A to move focus left to CHAPTER PAGE.
            Press(_keyboard.aKey);
            yield return null;
            Release(_keyboard.aKey);
            yield return null;
            Assert.That(StageTravel.IsChapterPageFocused, Is.True, "A focuses CHAPTER PAGE.");

            // Press J (Attack) to confirm CHAPTER PAGE and open the comic story overlay.
            Press(_keyboard.jKey);
            yield return null;
            Release(_keyboard.jKey);
            yield return null;
            Assert.That(Echo.UI.StoryPanelOverlay.IsShowing, Is.True, "J opens CHAPTER PAGE with zero mouse.");

            // Close StoryPanelOverlay using J (advancing through all 3 beats via live J key presses!) and verify
            // StageTravel does NOT immediately re-open StoryPanelOverlay on the same frame!
            yield return new WaitForSecondsRealtime(0.2f); // past input grace period
            for (int beat = 0; beat < 3; beat++)
            {
                Press(_keyboard.jKey);
                yield return null;
                Release(_keyboard.jKey);
                yield return null;
            }

            Assert.That(Echo.UI.StoryPanelOverlay.IsShowing, Is.False, "Closing StoryPanelOverlay via J must stay closed (no same-frame re-open loop).");
            yield return null;
            Assert.That(Echo.UI.StoryPanelOverlay.IsShowing, Is.False, "Still closed on the following frame.");

            // Press D to return focus right to READY, then J to confirm and advance!
            Press(_keyboard.dKey);
            yield return null;
            Release(_keyboard.dKey);
            yield return null;
            Assert.That(StageTravel.IsReadyButtonFocused, Is.True, "D moves focus back to READY.");

            Press(_keyboard.jKey);
            yield return null;
            Release(_keyboard.jKey);
            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator StageTravel_TwoPlayerCoop_RequiresBothPlayersReady_MouseDoesNotBypassP2_AndP2IndependentConfirmWorks()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            yield return Join();

            Teleport(One, WayOut);
            Teleport(Two, WayOut + Vector3.right * 1.4f);
            yield return WaitUntil(() => StageTravel.IsReadyToContinue, 10f, "2P Ready screen active");
            Assert.That(StageTravel.IsTwoPlayerReadyMode, Is.True, "2P Ready mode is enabled for 2-player party.");
            Assert.That(StageTravel.IsPlayerReady(0), Is.False);
            Assert.That(StageTravel.IsPlayerReady(1), Is.False);
            Assert.That(StageTravel.PlayerReadyPipText(0), Does.Contain("P1 READY"));
            Assert.That(StageTravel.PlayerReadyPipText(1), Does.Contain("P2 READY"));

            // Clicking Ready button with mouse in 2P mode only readies P1 — NEVER bypasses P2!
            StageTravel.ReadyButton.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(StageTravel.IsPlayerReady(0), Is.True, "Mouse click readies P1.");
            Assert.That(StageTravel.IsPlayerReady(1), Is.False, "Mouse click must NOT bypass P2.");
            Assert.That(StageTravel.PlayerReadyPipText(0), Does.Contain("✓"));
            Assert.That(Scene, Is.EqualTo(SceneNames.Awakening), "Must NOT advance while P2 is not ready.");

            // Even if P1 moves P1's focus to CHAPTER PAGE, P2 pressing Gamepad A still readies P2 independently!
            Press(_keyboard.aKey);
            yield return null;
            Release(_keyboard.aKey);
            yield return null;
            Assert.That(StageTravel.IsChapterPageFocused, Is.True);

            Press(_gamepad.buttonSouth);
            yield return null;
            Release(_gamepad.buttonSouth);
            yield return null;
            Assert.That(StageTravel.IsPlayerReady(1), Is.True, "P2 confirms Ready independently even while P1 focuses CHAPTER PAGE.");

            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator StageTravel_TwoPlayerCoop_UnpluggingP2AfterP1Ready_AdvancesCleanlyWithoutSoftlock()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            yield return Join();

            Teleport(One, WayOut);
            Teleport(Two, WayOut + Vector3.right * 1.4f);
            yield return WaitUntil(() => StageTravel.IsReadyToContinue, 10f, "2P Ready screen active");

            // P1 confirms Ready, then P2's gamepad disconnects mid-screen: must advance cleanly with zero softlock!
            Press(_keyboard.jKey);
            yield return null;
            Release(_keyboard.jKey);
            yield return null;
            Assert.That(StageTravel.IsPlayerReady(0), Is.True);
            Assert.That(StageTravel.IsPlayerReady(1), Is.False);

            InputSystem.RemoveDevice(_gamepad);
            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator ASlowFirstFrame_DoesNotUseUpTheRunIn()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, WayOut);
            yield return ConfirmWhenReady();
            yield return WaitUntil(() => Scene == SceneNames.WarFront, 15f, "The next stage");
            System.Threading.Thread.Sleep(700);
            yield return null;
            System.Threading.Thread.Sleep(700);
            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator Together_OneWaitsForTheOther_MayStepBack_AndBothArriveOnTheirOwnDevices()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            yield return Join();
            var exit = Object.FindAnyObjectByType<StageExit>();
            Teleport(One, WayOut);
            Teleport(Two, Landing);
            yield return new WaitForSeconds(1.5f);
            Assert.That(StageTravel.IsTravelling, Is.False);
            Assert.That(exit.Message, Is.EqualTo("Waiting for Player 2"));
            Assert.That(Two.transform.position.z, Is.LessThan(223f), "Nobody is pulled along.");

            Teleport(One, Landing + Vector3.left);
            yield return null;
            yield return null;
            Assert.That(exit.Message, Is.Empty, "Stepping back is fine.");

            Teleport(One, WayOut);
            Teleport(Two, WayOut + Vector3.right * 1.5f);
            yield return Arrive();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Assert.That(One.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _keyboard }));
            Assert.That(Two.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _gamepad }));
            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.InRange(0.8f, 4f), "Side by side.");
            yield return new WaitForSeconds(0.6f); // out of the run in
            float still = One.transform.position.z;
            float z = Two.transform.position.z;
            yield return Walk(Vector2.up, () => Two.transform.position.z > z + 1f, 3f, "The pad moves player 2");
            Assert.That(One.transform.position.z, Is.EqualTo(still).Within(0.1f), "And only them.");
        }

        [UnityTest]
        public IEnumerator Together_APartnerWhoLeavesOrLosesTheirPad_HoldsNobodyUp()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            yield return Join();
            Teleport(One, WayOut);
            Teleport(Two, Landing);
            yield return new WaitForSeconds(0.8f);
            Assert.That(StageTravel.IsTravelling, Is.False);
            InputSystem.RemoveDevice(_gamepad);
            yield return Arrive();
            Assert.That(_manager.Players.Count, Is.EqualTo(2), "They come along; the pad may come back.");
            Assert.That(Two.InputSource.Devices.Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Skipping_NeedsAFreshPress_AndArrivesTheSame_AndNobodyJoinsOnTheWay()
        {
            yield return Load(SceneNames.Awakening);
            Press(_gamepad.buttonSouth);
            yield return null;
            Teleport(One, WayOut);
            yield return WaitUntil(() => StageTravel.IsReadyToContinue, 5f, "Ready button enabled");
            float shown = Time.realtimeSinceStartup;
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            Release(_gamepad.buttonSouth);
            yield return Arrive(autoConfirm: false);
            Assert.That(_manager.Players.Count, Is.EqualTo(1), "Enter confirmed Ready; it did not add a player.");
            Assert.That(Time.realtimeSinceStartup - shown, Is.LessThan(2.6f), "Confirmed before full card wait.");
            Assert.That(One.transform.position.y, Is.LessThan(0.3f), "No jump out of the held button.");
        }

        [UnityTest]
        public IEnumerator AHeldButton_DoesNotSkipThePicture()
        {
            yield return Load(SceneNames.Awakening);
            Press(_gamepad.buttonWest);
            yield return null;
            Teleport(One, WayOut);
            yield return WaitUntil(() => StageTravel.ShowingCard, 5f, "The picture");
            float shown = Time.realtimeSinceStartup;
            yield return WaitUntil(() => StageTravel.IsWaitingForReady, 10f, "Held button never skips before arrival");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(Scene, Is.EqualTo(SceneNames.Awakening), "Held button never advances even after arrival.");
            Assert.That(Time.realtimeSinceStartup - shown, Is.GreaterThan(2f), "The whole picture.");
            Release(_gamepad.buttonWest);
            yield return null;
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            yield return Arrive(autoConfirm: false);
        }

        [UnityTest]
        public IEnumerator WhenTheNextStageCannotLoad_TheOldOneComesBack()
        {
            yield return Load(SceneNames.Awakening);
            var exit = Object.FindAnyObjectByType<StageExit>();
            exit.NextScene = "NoSuchStage";
            LogAssert.Expect(LogType.Error, "[Echo] NoSuchStage could not be loaded; staying here.");
            Teleport(One, WayOut);
            yield return WaitUntil(() => StageTravel.IsTravelling, 3f, "Leaving");
            yield return WaitUntil(() => !StageTravel.IsTravelling, 5f, "Back again");
            Assert.That(Scene, Is.EqualTo(SceneNames.Awakening));
            Assert.That(PartyHandoff.Current, Is.Null, "Nothing recorded for a stage they never reached.");
            yield return new WaitForSeconds(0.8f);
            Assert.That(StageTravel.IsTravelling, Is.False, "No retrying under their feet.");
            yield return Walk(Vector2.down, () => One.transform.position.z < 223f, 4f, "In control, and free to turn back");
            exit.NextScene = SceneNames.WarFront;
            yield return Walk(Vector2.up, () => StageTravel.IsTravelling, 4f, "A second try works");
            yield return Arrive();
        }

        [UnityTest]
        public IEnumerator Restarting_BringsTheSamePartyBack_WithoutTravellingAgain()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, Landing);
            yield return null;
            yield return Join();
            One.Life.Health.Set(60f);
            Teleport(One, WayOut);
            Teleport(Two, WayOut + Vector3.right * 1.5f);
            yield return Arrive();
            One.ReceiveHit(new IncomingHit(20f, Vector3.forward, 0f));
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single); // what the pause menu's Restart does
            yield return null;
            Assert.That(StageTravel.IsTravelling, Is.False);
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Assert.That(One.Life.Health.Current, Is.EqualTo(60f), "As they came in.");
            Assert.That(Two.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { _gamepad }));
        }

        // ---- The front --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Front_TheGroundBetweenTheStripsIsSafe_OnlyACrossingFormationHits()
        {
            yield return Load(SceneNames.WarFront);
            // Isolate charging strips from active Wayguard skirmishers during this strip-safety check.
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Echo.Enemies.Enemy soldier in post.Alive.ToArray())
                {
                    Object.Destroy(soldier.gameObject);
                }

                post.gameObject.SetActive(false);
            }

            var front = Object.FindAnyObjectByType<WarFront>();
            Teleport(One, new Vector3(13f, 0f, 244f));
            float health = One.Life.Health.Current;
            yield return new WaitForSeconds(5.5f);
            Assert.That(front.HitsDealt, Is.EqualTo(0), "A full cycle between the strips, never touched.");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));

            // In the first strip: only once its formation is moving, and only once per charge.
            Teleport(One, new Vector3(13f, 0f, 238f));
            yield return WaitUntil(() => front.HitsDealt > 0, 6f, "The charge hits a player in its strip");
            Assert.That(front.Bands[0].PhaseAt(front.Time), Is.EqualTo(ChargePhase.Crossing));
            Assert.That(front.HitsDealt, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Front_HasActiveAttackingSoldiers_ExpandedStrips_AndCleanOpening()
        {
            yield return Load(SceneNames.WarFront);
            var front = Object.FindAnyObjectByType<WarFront>();
            Assert.That(front.Bands.Count, Is.EqualTo(4), "Expanded War Front has 4 staggered spear-charge strips.");
            Assert.That(Object.FindAnyObjectByType<SentryCue>(), Is.Null, "Confusing SentryCue removed (PT-23).");
            Assert.That(Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None), Is.Empty, "Confusing placeholder vignettes removed (PT-23).");
            Assert.That(GameObject.Find("Overlook Checkpoint"), Is.Null, "Zero-threat first checkpoint removed (PT-23).");

            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
            Assert.That(posts.Length, Is.GreaterThanOrEqualTo(3), "Active Wayguard soldier posts guard the War Front.");
            yield return new WaitForSeconds(0.2f);
            int totalSoldiers = posts.Sum(p => p.Alive.Count);
            Assert.That(totalSoldiers, Is.GreaterThanOrEqualTo(5), "At least 5 active attacking soldiers contest the War Front.");
        }

        [UnityTest]
        public IEnumerator Front_TheRanksStandWhereTheyHit_LeadWithTheirSpears_AndTheArrowsPointTheirWay()
        {
            yield return Load(SceneNames.WarFront);
            var front = Object.FindAnyObjectByType<WarFront>();
            foreach ((int band, string rank, string army) in new[] { (0, "Gold Rank", "Gold"), (1, "Tide Rank", "Tide") })
            {
                ChargeBand charge = front.Bands[band];
                float way = Mathf.Sign(charge.ToX - charge.FromX);
                yield return WaitUntil(() => charge.PhaseAt(front.Time) == ChargePhase.Warning && charge.CycleTime(front.Time) > 0.9f, 9f, "The warning");
                Assert.That(GameObject.Find($"{army} Arrow 1").GetComponent<Renderer>().enabled, Is.True, "Lit before anything moves.");
                Assert.That(GameObject.Find($"{army} Arrow 1").transform.forward.x * way, Is.GreaterThan(0.9f));

                yield return WaitUntil(() => charge.PhaseAt(front.Time) == ChargePhase.Crossing && charge.CycleTime(front.Time) > 1.9f, 3f, "The charge");
                yield return null;
                Transform formation = GameObject.Find(rank).transform;
                Assert.That(formation.position.x, Is.EqualTo(charge.FormationX(front.Time)).Within(0.4f));
                SkinnedMeshRenderer[] soldiers = formation.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.That(soldiers.Length, Is.EqualTo(7));
                foreach (SkinnedMeshRenderer soldier in soldiers)
                {
                    Transform hips = soldier.bones.First(bone => bone.name.ToLowerInvariant().Contains("pelvis") || bone.name.ToLowerInvariant().Contains("hips"));
                    Assert.That(Mathf.Abs(hips.position.x - formation.position.x), Is.LessThan(charge.Width * 0.5f + 0.4f), "Inside the hit box, along the charge.");
                    Assert.That(Mathf.Abs(hips.position.z - charge.Z), Is.LessThan(charge.Depth * 0.5f), "And across it.");
                    Bounds spear = soldier.transform.root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Spear"))
                        .OrderBy(r => Vector3.Distance(r.bounds.center, hips.position)).First().bounds;
                    float tip = way > 0f ? spear.max.x : -spear.min.x;
                    Assert.That(tip - hips.position.x * way, Is.GreaterThan(0.7f), "Spear first, not tail first.");
                }
            }
        }

        [UnityTest]
        public IEnumerator Front_AWipe_ComesBackBeforeIt_AndDoesNotEndIt()
        {
            yield return Load(SceneNames.WarFront);
            var front = Object.FindAnyObjectByType<WarFront>();
            Teleport(One, new Vector3(13f, 0f, 244f));
            yield return null;
            One.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Assert.That(One.IsDead, Is.True);
            yield return new WaitForSeconds(0.5f);
            Assert.That(front.Ended, Is.False, "The whole party is dead, not past the front.");
            yield return WaitUntil(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(StageTravel.IsTravelling, Is.False, "Without the way there again.");
            Assert.That(One.transform.position.z, Is.InRange(223f, 230f));
            float before = front.Time;
            yield return new WaitForSeconds(0.5f);
            Assert.That(front.Time, Is.GreaterThan(before), "The charges keep going.");
        }

        [UnityTest]
        public IEnumerator SilentRoad_ToTheOverlook_EndsTheFrontAndLeadsCleanlyToMarket()
        {
            yield return Load(SceneNames.WarFront);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Echo.Enemies.Enemy soldier in post.Alive.ToArray())
                {
                    Object.Destroy(soldier.gameObject);
                }

                post.gameObject.SetActive(false);
            }

            var front = Object.FindAnyObjectByType<WarFront>();
            Teleport(One, new Vector3(12f, 0f, 262f));
            yield return null;
            yield return Walk(Vector2.up, () => One.transform.position.z > 296f, 10f, "Up the Silent Road to Saltcoast Overlook");
            Assert.That(front.Ended, Is.True, "The memory ends on the Silent Road.");
            Assert.That(Object.FindAnyObjectByType<SentryCue>(), Is.Null, "Confusing SentryCue removed.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(-1), "Zero-threat Overlook checkpoint removed.");

            // Movement is free all the way into the market street.
            yield return Walk(new Vector2(-0.15f, 1f).normalized, () => One.transform.position.z > 304f, 5f, "Into Saltcoast Overlook");
        }

        [UnityTest]
        public IEnumerator TheGate_IsOpenInTheMiddle_AndSolidBesideIt()
        {
            yield return Load(SceneNames.WarFront);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Echo.Enemies.Enemy soldier in post.Alive.ToArray())
                {
                    Object.Destroy(soldier.gameObject);
                }

                post.gameObject.SetActive(false);
            }

            foreach (float x in new[] { 7.5f, 18.5f })
            {
                Teleport(One, new Vector3(x, 0f, 254f));
                yield return null;
                for (float t = 0f; t < 1.4f; t += Time.deltaTime)
                {
                    Set(_gamepad.leftStick, Vector2.up);
                    yield return null;
                }

                Set(_gamepad.leftStick, Vector2.zero);
                Assert.That(One.transform.position.z, Is.LessThan(257.2f), $"The wall at X {x} stops them.");
            }

            Teleport(One, new Vector3(13f, 0f, 254f));
            yield return null;
            yield return Walk(Vector2.up, () => One.transform.position.z > 262f, 4f, "Through the gate");
        }

        // ---- Saltcoast's market -------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Market_FromTheOverlookToTheSaltGate_IsOneWalk_PeopleLookUpOnce_AndTheSaltGateLifts()
        {
            yield return Load(SceneNames.WarFront);
            Bystander[] people = Object.FindObjectsByType<Bystander>(FindObjectsSortMode.None);
            Assert.That(people.Length, Is.EqualTo(4));
            Teleport(One, new Vector3(10f, 0f, 300f));
            yield return null;
            yield return Walk(Vector2.up, () => One.transform.position.z > 310f, 5f, "Through the open gate");
            Assert.That(people.Count(person => person.Noticed), Is.EqualTo(0), "Nobody has seen them yet.");
            yield return Walk(Vector2.up, () => One.transform.position.z > 316f, 4f, "Past the stall");
            Assert.That(people.Count(person => person.Noticed), Is.EqualTo(3), "The fishmonger, his customer and the porter. The salt worker keeps working.");
            Assert.That(_manager.CheckpointOrder, Is.LessThan(1));

            yield return Walk(new Vector2(0.16f, 1f).normalized, () => One.transform.position.z > 331f, 7f, "Up the street");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(1), "The market checkpoint.");
            yield return Walk(Vector2.up, () => One.transform.position.z > 337f, 5f, "Up the steps");
            Assert.That(One.transform.position.y, Is.EqualTo(0.75f).Within(0.15f), "On the landing.");
            var gate = GameObject.Find("Salt Gate").GetComponent<LiftGate>();
            yield return WaitUntil(() => gate.WayClear, 2f, "The salt gate lifts for them");
            Assert.That(Object.FindAnyObjectByType<StageExit>(), Is.Null, "Nothing says the build ends here.");

            yield return Walk(new Vector2(-0.08f, -1f).normalized, () => One.transform.position.z < 306f, 12f, "All the way back");
            yield return Walk(Vector2.up, () => One.transform.position.z > 317f, 5f, "And in again");
            Assert.That(people.Max(person => person.Reactions), Is.EqualTo(1), "They only look up once.");

            One.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return WaitUntil(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(330f).Within(1.5f), "At the foot of the steps.");
            Assert.That(One.transform.position.y, Is.InRange(-0.1f, 0.4f));
        }

        [UnityTest]
        public IEnumerator Market_TwoPlayersApart_BothGetThroughTheGate_AndUpTheSteps()
        {
            yield return Load(SceneNames.WarFront);
            Teleport(One, new Vector3(13f, 0f, 296f));
            yield return Join();
            Teleport(One, new Vector3(3f, 0f, 301f));
            Teleport(Two, new Vector3(17f, 0f, 299f));
            yield return null;
            yield return March(new Vector3(9f, 0f, 306f), new Vector3(11f, 0f, 304.5f), 8f, "To the gate from both sides");
            yield return March(new Vector3(8.6f, 0f, 311f), new Vector3(11.4f, 0f, 311f), 5f, "Through it side by side");
            yield return March(new Vector3(8.2f, 0f, 326f), new Vector3(16.2f, 0f, 326f), 9f, "Along the stalls, along the quay");
            yield return March(new Vector3(9.6f, 0f, 338f), new Vector3(14.4f, 0f, 338f), 8f, "Up either side of the steps");
            foreach (PlayerController player in _manager.Players)
            {
                Assert.That(player.transform.position.y, Is.EqualTo(0.75f).Within(0.15f));
                Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
                Assert.That(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {view}");
            }

            Assert.That(_manager.CheckpointOrder, Is.EqualTo(1));
            yield return March(new Vector3(11f, 0f, 345f), new Vector3(13f, 0f, 345f), 8f, "Through the salt gate side by side");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(2), "The lock.");
        }

        [UnityTest]
        public IEnumerator Market_LeavingRejoiningAndAWipeBeforeTheSteps_LoseNobody()
        {
            yield return Load(SceneNames.WarFront);
            Teleport(One, new Vector3(9f, 0f, 318f));
            yield return Join();
            Teleport(Two, new Vector3(13f, 0f, 316f));
            yield return null;
            Press(_gamepad.selectButton);
            yield return null;
            Release(_gamepad.selectButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(1), "Player 2 left.");

            yield return Join();
            Assert.That(Flat(Two.transform.position - One.transform.position).magnitude, Is.LessThan(4f), "Back beside player 1.");
            Assert.That(Two.transform.position.y, Is.InRange(-0.1f, 0.4f), "On the street.");
            yield return March(new Vector3(11f, 0f, 331f), new Vector3(13f, 0f, 331f), 8f, "On to the steps together");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(1));

            One.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            Two.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return WaitUntil(() => !One.IsDead && !Two.IsDead, 10f, "Both back on their feet");
            foreach (PlayerController player in _manager.Players)
            {
                Assert.That(player.transform.position.z, Is.EqualTo(330f).Within(2f), "At the market checkpoint.");
                Assert.That(player.transform.position.x, Is.InRange(4f, 18f));
            }

            yield return March(new Vector3(11f, 0f, 338f), new Vector3(13f, 0f, 338f), 6f, "And up to the salt gate");
        }

        [UnityTest]
        public IEnumerator Market_StallsWaterAndTheSidesOfTheSteps_StopThem()
        {
            yield return Load(SceneNames.WarFront);
            foreach ((Vector3 from, Vector2 way, string what, System.Func<Vector3, bool> held) in new (Vector3, Vector2, string, System.Func<Vector3, bool>)[]
            {
                (new Vector3(8f, 0f, 315.6f), Vector2.left, "the fish stall", at => at.x > 6.3f),
                (new Vector3(8f, 0f, 321.4f), Vector2.left, "the salt stall", at => at.x > 6.3f),
                (new Vector3(6f, 0f, 327f), Vector2.left, "the shops", at => at.x > 3.9f),
                (new Vector3(16f, 0f, 325f), Vector2.right, "the quay", at => at.x < 18.1f),
                (new Vector3(6.6f, 0f, 331f), Vector2.up, "the wall left of the steps", at => at.z < 333.1f),
                (new Vector3(15.7f, 0f, 326.5f), Vector2.up, "the wall right of the steps", at => at.z < 333.1f),
                (new Vector3(10f, 0.75f, 336f), Vector2.left, "the left cheek of the steps", at => at.x > 8.9f),
                (new Vector3(14f, 0.75f, 336f), Vector2.right, "the right cheek of the steps", at => at.x < 15.1f),
                (new Vector3(6f, 0f, 305f), Vector2.up, "the wall left of the gate", at => at.z < 307.3f),
            })
            {
                Teleport(One, from);
                yield return null;
                yield return Push(way, 1.5f);
                Assert.That(held(One.transform.position), Is.True, $"{what} stops them (at {One.transform.position})");
                Assert.That(One.transform.position.y, Is.InRange(-0.2f, 0.95f), what);
            }
        }

        IEnumerator Push(Vector2 stick, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Set(_gamepad.leftStick, stick);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
        }

        /// <summary>Both walk at once, player one on the keys and player two on the stick, each until close to their place.</summary>
        IEnumerator March(Vector3 one, Vector3 two, float maxSeconds, string what)
        {
            bool There(PlayerController player, Vector3 place) => Flat(place - player.transform.position).magnitude < 0.6f;
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!(There(One, one) && There(Two, two)) && Time.realtimeSinceStartup < end)
            {
                Vector2 keys = There(One, one) ? Vector2.zero : Flat(one - One.transform.position);
                Hold(_keyboard.wKey, keys.y > 0.25f);
                Hold(_keyboard.sKey, keys.y < -0.25f);
                Hold(_keyboard.dKey, keys.x > 0.25f);
                Hold(_keyboard.aKey, keys.x < -0.25f);
                Set(_gamepad.leftStick, There(Two, two) ? Vector2.zero : Flat(two - Two.transform.position).normalized);
                yield return null;
            }

            foreach (UnityEngine.InputSystem.Controls.KeyControl key in new[] { _keyboard.wKey, _keyboard.sKey, _keyboard.dKey, _keyboard.aKey })
            {
                Hold(key, false);
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(There(One, one) && There(Two, two), Is.True, () => $"{what} (at {One.transform.position} and {Two.transform.position})");
        }

        void Hold(UnityEngine.InputSystem.Controls.KeyControl key, bool down)
        {
            if (down != key.isPressed)
            {
                if (down)
                {
                    Press(key);
                }
                else
                {
                    Release(key);
                }
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
