using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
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
    /// alone and together, what the party keeps, and the front, the Silent Road and Saltcoast Overlook themselves.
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

        IEnumerator Load(string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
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

        IEnumerator Arrive()
        {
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
        public IEnumerator ASlowFirstFrame_DoesNotUseUpTheRunIn()
        {
            yield return Load(SceneNames.Awakening);
            Teleport(One, WayOut);
            yield return WaitUntil(() => Scene == SceneNames.WarFront, 15f, "The next stage");
            System.Threading.Thread.Sleep(700);
            yield return null;
            System.Threading.Thread.Sleep(700);
            yield return Arrive();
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
            yield return WaitUntil(() => StageTravel.ShowingCard, 5f, "The picture");
            float shown = Time.realtimeSinceStartup;
            Press(_keyboard.enterKey);
            yield return null;
            Release(_keyboard.enterKey);
            Release(_gamepad.buttonSouth);
            yield return Arrive();
            Assert.That(_manager.Players.Count, Is.EqualTo(1), "Enter skipped; it did not add a player.");
            Assert.That(Time.realtimeSinceStartup - shown, Is.LessThan(2.6f), "Skipped.");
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
            yield return WaitUntil(() => Scene == SceneNames.WarFront, 15f, "The next stage");
            Assert.That(Time.realtimeSinceStartup - shown, Is.GreaterThan(2f), "The whole picture.");
            Release(_gamepad.buttonWest);
            yield return Arrive();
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
                Assert.That(soldiers.Length, Is.EqualTo(5));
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
        public IEnumerator SilentRoad_ToTheOverlook_TheSentrySpeaksOnce_TheCheckpointSaves_AndItStopsSafely()
        {
            yield return Load(SceneNames.WarFront);
            var front = Object.FindAnyObjectByType<WarFront>();
            var sentry = Object.FindAnyObjectByType<SentryCue>();
            Teleport(One, new Vector3(12f, 0f, 262f));
            yield return null;
            yield return Walk(Vector2.up, () => sentry.Fired, 10f, "Up the Silent Road to the sentry");
            Assert.That(front.Ended, Is.True, "The memory ends on the Silent Road.");
            Assert.That(sentry.Speaking, Is.True, "That's him.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(0), "The Overlook checkpoint.");
            yield return new WaitForSeconds(1f);
            Vector3 toParty = One.transform.position - sentry.transform.position;
            toParty.y = 0f;
            Assert.That(Vector3.Dot(sentry.transform.forward, toParty.normalized), Is.GreaterThan(0.8f), "Turned to them.");

            // Movement is never taken away; the end of the build is a safe stop.
            yield return Walk(new Vector2(-0.35f, 1f).normalized, () => One.transform.position.z > 305.5f, 5f, "Still free to walk, past him");
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Set(_gamepad.leftStick, Vector2.up);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            Assert.That(One.transform.position.z, Is.LessThan(308f), "Stops at the gate.");
            Assert.That(One.transform.position.y, Is.GreaterThan(-0.3f), "Still on the ground.");
            Assert.That(Object.FindAnyObjectByType<StageExit>().Message, Does.Contain("end of the build"));
            Assert.That(StageTravel.IsTravelling, Is.False);

            yield return Walk(Vector2.down, () => One.transform.position.z < 292f, 6f, "Back down");
            yield return Walk(Vector2.up, () => One.transform.position.z > 300f, 5f, "Up again");
            Assert.That(sentry.TimesSpoken, Is.EqualTo(1), "A one-shot cue.");

            One.ReceiveHit(new IncomingHit(1000f, Vector3.forward, 0f));
            yield return WaitUntil(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(288f).Within(1.5f), "From the end of the Silent Road.");
        }

        [UnityTest]
        public IEnumerator TheGate_IsOpenInTheMiddle_AndSolidBesideIt()
        {
            yield return Load(SceneNames.WarFront);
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
    }
}
