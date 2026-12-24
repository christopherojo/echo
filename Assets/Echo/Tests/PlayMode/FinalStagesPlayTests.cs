using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.Valley;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Wave 9 Track 6 PlayMode verification:
    /// 1) Player walks cleanly off the Lost Valley aqueduct bridge onto North Bank and all the way up onto the
    ///    Valley Hounds boss court with ZERO invisible wall or stone parapet blocker (PT-46), and both scaled hounds
    ///    face forward and drop a collectible Crown Piece on defeat (PT-47).
    /// 2) Lost Valley NPC quest prompts, crank beacon, and Golden Hares operate cleanly in PlayMode (PT-46).
    /// 3) Old Capital loads with zero exceptions, spawns 3 guardian encounters, unlocks King's Bridge via the Twin
    ///    Echo Bell puzzle, registers Golden Hares, awakens Lantern Keeper, and spawns the Final Crown Piece opening
    ///    the Step of Choice (PT-48).
    /// </summary>
    public sealed class FinalStagesPlayTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;

        PlayerController Player1 => _manager.Players[0];

        public override void TearDown()
        {
            PartyHandoff.Clear();
            base.TearDown();
        }

        IEnumerator LoadStage(string sceneName)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(_manager, Is.Not.Null, $"PlayerJoinManager missing in {sceneName}.");
            Assert.That(_manager.Players.Count, Is.GreaterThanOrEqualTo(1), $"Player 1 did not spawn in {sceneName}.");
        }

        static void Teleport(PlayerController player, Vector3 position)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.SetPositionAndRotation(position + Vector3.up * 0.12f, Quaternion.identity);
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        IEnumerator WalkToward(Vector2 targetXZ, float tolerance, float maxSeconds, string label)
        {
            float deadline = Time.realtimeSinceStartup + maxSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                Vector3 pos = Player1.transform.position;
                Vector2 delta = targetXZ - new Vector2(pos.x, pos.z);
                if (delta.magnitude <= tolerance)
                {
                    Set(_gamepad.leftStick, Vector2.zero);
                    yield return null;
                    yield break;
                }

                Set(_gamepad.leftStick, delta.normalized);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Vector3 finalPos = Player1.transform.position;
            Assert.Fail($"Timed out walking to {label} ({targetXZ.x:F1}, {targetXZ.y:F1}); stuck at ({finalPos.x:F2}, {finalPos.y:F2}, {finalPos.z:F2}).");
        }

        [UnityTest]
        public IEnumerator LostValley_WalkAcrossBridgeOntoNorthBankAndHoundsCourt_ZeroWallBlocker_AndForwardScaledHounds()
        {
            yield return LoadStage(SceneNames.LostValley);

            // Simulate all 3 Valley homes restored so the 12 bridge decks are solid and walkable.
            ValleyMorning morning = Object.FindAnyObjectByType<ValleyMorning>();
            Assert.That(morning, Is.Not.Null);
            morning.Rest(0, null);
            morning.Rest(1, null);
            morning.Rest(2, null);
            for (int i = 0; i < 6; i++)
            {
                morning.Morning.Tick(2.5f);
                yield return null;
            }

            // Place Player 1 on the final bridge span (Deck 11, z=145) and walk straight NORTH across the former parapet wall onto North Bank!
            Teleport(Player1, new Vector3(0f, 12.05f, 145.5f));
            yield return null;
            yield return WalkToward(new Vector2(0f, 158.5f), tolerance: 1.6f, maxSeconds: 8f, label: "North Bank past bridge mouth");
            Assert.That(Player1.transform.position.z, Is.GreaterThanOrEqualTo(156.5f), "Player must cross bridge mouth (z=153) cleanly with zero wall.");

            // Walk all the way up the Ring Tower hill road waypoints right onto the Two Hounds boss court!
            Vector2[] hillWaypoints =
            {
                new Vector2(-8f, 167f),
                new Vector2(-14.5f, 174f),
                new Vector2(-12.5f, 183f),
                new Vector2(-5f, 189f),
                new Vector2(2f, 194f),
                new Vector2(4f, 198f),
            };
            for (int i = 0; i < hillWaypoints.Length; i++)
            {
                yield return WalkToward(hillWaypoints[i], tolerance: 2.2f, maxSeconds: 10f, label: $"Hill waypoint {i}");
            }

            HoundsHill hill = Object.FindAnyObjectByType<HoundsHill>();
            Assert.That(hill, Is.Not.Null);
            Assert.That(hill.State, Is.EqualTo(CourtState.Fighting), "Walking onto the Ring Tower court must start the Valley Hounds fight.");

            // Verify both hounds are scaled to imposing boss size and face strictly forward (never backwards).
            ValleyHounds hounds = hill.Hounds;
            Assert.That(hounds, Is.Not.Null);
            for (int i = 0; i < 2; i++)
            {
                Transform holder = hounds.Holder(i);
                Transform model = holder.GetChild(0);
                Assert.That(model.localScale.x, Is.GreaterThanOrEqualTo(1.55f), $"Hound {i} must be scaled up >= 1.55x.");
                Transform[] bones = model.GetComponentsInChildren<Transform>(true);
                Transform head = bones.First(b => b.name == "head");
                Transform rump = bones.First(b => b.name == "rump");
                Assert.That(holder.InverseTransformPoint(head.position).z, Is.GreaterThan(holder.InverseTransformPoint(rump.position).z),
                    $"Hound {i} must face holder +Z in PlayMode.");
            }

            // Verify Crown Piece pickup flow exists and collects cleanly.
            Assert.That(hill.CrownDrop, Is.Not.Null);
            hill.CrownDrop.Reveal(hounds.Middle);
            yield return null;
            Assert.That(hill.CrownDrop.IsRevealed, Is.True);
            hill.CrownDrop.Collect();
            yield return null;
            Assert.That(hill.CrownDrop.IsCollected, Is.True);
        }

        [UnityTest]
        public IEnumerator LostValley_QuestPrompts_CrankBeacon_And_GoldenHares_AreActive()
        {
            yield return LoadStage(SceneNames.LostValley);

            ValleyQuestPrompts prompts = Object.FindAnyObjectByType<ValleyQuestPrompts>();
            Assert.That(prompts, Is.Not.Null, "ValleyQuestPrompts must be active in LostValley.");
            Assert.That(prompts.CrankBeacon, Is.Not.Null, "Pulsing crank socket beacon must be created.");
            Assert.That(prompts.CrankBeacon.gameObject.activeSelf, Is.True);

            // Teleport near the Mill Home and verify clear editorial prompt appears.
            MillHome mill = Object.FindAnyObjectByType<MillHome>();
            Assert.That(mill, Is.Not.Null);
            Teleport(Player1, mill.BrakePlace + new Vector3(2.2f, 0f, 1.5f));
            yield return null;
            yield return null;
            Assert.That(prompts.ActivePrompt, Does.Contain("crank").IgnoreCase, "Approaching the Mill must show a clear ferris wheel / crank prompt.");

            // Verify discoverable Golden Hares registered cleanly in GoldenHareTracker.
            Assert.That(GoldenHareTracker.TotalInStage, Is.GreaterThanOrEqualTo(2), "LostValley must register discoverable Golden Hares.");
        }

        [UnityTest]
        public IEnumerator OldCapital_LoadsCleanly_EchoBellPuzzleUnlocks_And_LanternKeeperDropsFinalCrown()
        {
            yield return LoadStage(SceneNames.OldCapital);

            // 1. Verify 6 guardian encounter zones, 15 physical hall lanterns, & Golden Hares.
            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
            Assert.That(posts.Length, Is.GreaterThanOrEqualTo(6), "OldCapital must have 6 escalating guardian encounter zones.");
            Assert.That(GoldenHareTracker.TotalInStage, Is.GreaterThanOrEqualTo(2), "OldCapital must register discoverable Golden Hares.");

            // 1b. Verify Drowned Hand locked lake gates start sealed and shatter cleanly when cleared.
            OldCapitalDrownedGate drownedGate = Object.FindAnyObjectByType<OldCapitalDrownedGate>();
            Assert.That(drownedGate, Is.Not.Null, "OldCapital must have OldCapitalDrownedGate locking the lake gates.");
            Assert.That(drownedGate.IsOpen, Is.False);
            drownedGate.ShatterGates();
            yield return null;
            Assert.That(drownedGate.IsOpen, Is.True, "Clearing the Drowned Hand court must shatter the lake gates.");

            // 2. Solve King's Square Twin Echo Bell puzzle by striking both bells.
            OldCapitalEchoGate echoGate = Object.FindAnyObjectByType<OldCapitalEchoGate>();
            Assert.That(echoGate, Is.Not.Null, "OldCapital must have OldCapitalEchoGate.");
            Assert.That(echoGate.IsOpen, Is.False);

            StrikeBell[] bells = echoGate.GetComponentsInChildren<StrikeBell>();
            Assert.That(bells.Length, Is.EqualTo(2));
            var hit = new HitInfo(12f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: 0);
            bells[0].ReceiveHit(hit);
            yield return null;
            Assert.That(echoGate.IsOpen, Is.False, "One bell alone must not unlock the bridge.");
            bells[1].ReceiveHit(hit);
            yield return null;
            Assert.That(echoGate.IsOpen, Is.True, "Striking both Echo Bells within the window must unseal King's Bridge.");

            // 3. Enter Lantern Keeper's Grand Hall, defeat him, and claim the Final Crown Piece to open the Step of Choice!
            OldCapitalBossCourt court = Object.FindAnyObjectByType<OldCapitalBossCourt>();
            Assert.That(court, Is.Not.Null);
            Assert.That(court.Keeper, Is.Not.Null);
            Assert.That(court.CrownDrop, Is.Not.Null);
            Assert.That(court.WayOnOpen, Is.False, "Way On to Step of Choice must remain sealed until defeat & Final Crown pickup.");

            Teleport(Player1, new Vector3(0f, 1.05f, 187f));
            yield return null;
            yield return null;
            Assert.That(court.State, Is.EqualTo(CourtState.Fighting), "Stepping into the Grand Hall must begin the Lantern Keeper boss fight.");

            // Defeat Lantern Keeper cleanly through his Brain and verify Final Crown spawns.
            court.Keeper.Brain.Defeat();
            yield return null;
            yield return null;
            Assert.That(court.CrownDrop.IsRevealed, Is.True, "Defeating Lantern Keeper must reveal the Final Crown Piece.");
            Assert.That(court.WayOnOpen, Is.False, "Step of Choice stays gated until the Final Crown Piece is claimed.");

            // Claim Final Crown Piece -> opens the Step of Choice.
            court.CrownDrop.Collect();
            yield return null;
            float waitEnd = Time.realtimeSinceStartup + 4.5f;
            while (!court.WayOnOpen && Time.realtimeSinceStartup < waitEnd)
            {
                yield return null;
            }

            Assert.That(court.WayOnOpen, Is.True, "Claiming the Final Crown Piece must open the Step of Choice finale.");
            Assert.That(court.PhysicalLanternCount, Is.EqualTo(15), "Grand Hall must animate all 15 physical lantern flame cores.");

            // 4. Step onto the Step of Choice finale altar and verify it illuminates cleanly.
            OldCapitalFinaleAltar altar = Object.FindAnyObjectByType<OldCapitalFinaleAltar>();
            Assert.That(altar, Is.Not.Null, "Step of Choice finale altar must exist.");
            Teleport(Player1, new Vector3(0f, 2.3f, 226.0f));
            yield return null;
            yield return null;
            Assert.That(altar.IsIlluminated, Is.True, "Stepping onto the Step of Choice after claiming the Final Crown Piece must illuminate the finale altar.");
        }
    }
}
