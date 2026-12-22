using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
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
    /// <summary>Stage 03 (CLAUDE_NEXT.md): the mill court and the Mill Hare, the crown shard, the First War Front, the Silent Road and Saltcoast Overlook.</summary>
    public class MillRunTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        PlayerController _player;
        MillHareArena _arena;
        MillHare _hare;

        IEnumerator Load()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _player = _manager.Players[0];
            _arena = Object.FindAnyObjectByType<MillHareArena>();
            _hare = Object.FindAnyObjectByType<MillHare>();
            Assert.That(_arena, Is.Not.Null);
            Assert.That(_hare, Is.Not.Null);
        }

        Vector3 Position => _player.transform.position;

        static void Teleport(Component target, Vector3 position)
        {
            var characterController = target.GetComponent<CharacterController>();
            characterController.enabled = false;
            target.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.identity);
            characterController.enabled = true;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (!condition() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, () => $"{what} [frame {Time.frameCount}, timeScale {Time.timeScale}, paused {GamePause.IsPaused}]");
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
            Assert.That(until(), Is.True, () => $"{what} (at {Position}, frame {Time.frameCount})");
        }

        /// <summary>Walks toward a point on the ground (steering every frame) until within <paramref name="near"/> metres.</summary>
        IEnumerator WalkTo(Vector3 target, float near, float maxSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + maxSeconds;
            while (Flat(Position, target) > near && Time.realtimeSinceStartup < end)
            {
                Vector3 to = target - Position;
                Set(_gamepad.leftStick, new Vector2(to.x, to.z).normalized);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(Flat(Position, target), Is.LessThanOrEqualTo(near + 0.3f), () => $"{what} (at {Position})");
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        IEnumerator HoldStartToJoin()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator WalkIntoTheFight()
        {
            Teleport(_player, new Vector3(13f, 0f, 192f));
            yield return null;
            yield return Walk(Vector2.up, () => _arena.State != MillFightState.Waiting, 6f, "Walking onto the court starts the fight");
        }

        IEnumerator Defeat()
        {
            for (float t = 0f; t < 5f && !_hare.IsDefeated; t += Time.deltaTime)
            {
                _hare.ReceiveHit(new HitInfo(40f, AttackKind.Heavy, 0, Vector3.forward, 0f));
                yield return null;
            }

            Assert.That(_hare.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator Mill_TheCorridorRunsIntoTheCourt_SavesBeforeIt_AndTheWayBackShuts()
        {
            yield return Load();
            Assert.That(_arena.SouthClosed, Is.False, "Open from the orchard.");
            Assert.That(_arena.NorthOpen, Is.False, "The way on waits for the shard.");
            yield return WalkIntoTheFight();
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(8), "The checkpoint before the court.");
            Assert.That(Position.y, Is.EqualTo(0f).Within(0.2f), "No step or snag at the seam.");
            Assert.That(_arena.SouthClosed, Is.True);
            GameObject gate = GameObject.Find("Mill Gate Behind");
            Assert.That(gate.GetComponent<BoxCollider>().enabled && !gate.GetComponent<BoxCollider>().isTrigger, Is.True, "Still solid.");
            Assert.That(gate.GetComponentsInChildren<Renderer>().Count(r => r.name == "Edge Post"), Is.EqualTo(2), "Posts show it is shut.");
            Assert.That(gate.transform.Find("Panel").GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor").a, Is.LessThan(0.3f),
                "The near panel is faint, so it never hides the fight.");
            Assert.That(_hare.IsActive, Is.True);
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Mill Gate (end of build)"), Is.False,
                "The Stage 02 end block is gone.");
        }

        [UnityTest]
        public IEnumerator Mill_APartnerBehindIsBroughtIn_AndOneWhoJoinsMidFightLandsOnTheCourt()
        {
            yield return Load();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));
            PlayerController partner = _manager.Players[1];
            Teleport(partner, new Vector3(13.5f, 0f, 186f));
            Teleport(_player, new Vector3(13f, 0f, 194f));
            yield return null;

            // Player one is on the keyboard (the gamepad joined player two).
            for (float t = 0f; t < 6f && _arena.State == MillFightState.Waiting; t += Time.deltaTime)
            {
                Press(_keyboard.wKey);
                yield return null;
            }

            Release(_keyboard.wKey);
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Fighting));
            yield return new WaitForSeconds(0.2f);
            Assert.That(_arena.IsOnCourt(partner.transform.position), Is.True, $"The partner was brought in (at {partner.transform.position}).");
            Assert.That(partner.transform.position.y, Is.EqualTo(0f).Within(0.2f));

            // Drop out and back in mid-fight: back beside player one, on the court, never behind the gate.
            Press(_gamepad.selectButton);
            yield return null;
            Release(_gamepad.selectButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Fighting), "The fight carries on solo.");
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            yield return new WaitForSeconds(0.2f);
            Assert.That(_arena.IsOnCourt(_manager.Players[1].transform.position), Is.True, "Joined on the court.");
        }

        [UnityTest]
        public IEnumerator Hare_TheCircleTracksThenLocks_TheLandingHitsOnce_AndMovingClearDodgesIt()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            MillHareBrain brain = _hare.Brain;
            yield return WaitUntil(() => brain.Phase == HarePhase.Tell, 3f, "The Hare tells its leap");
            Assert.That(brain.MarkerVisible, Is.True, "The circle shows as the ears fold.");
            yield return null;
            Renderer ring = GameObject.Find("Landing Ring").GetComponent<Renderer>();
            Assert.That(ring.bounds.size.y, Is.LessThan(0.4f), $"The ring lies on the floor ({ring.bounds.size}).");
            Assert.That(ring.bounds.size.x, Is.EqualTo(_hare.Config.LandingRadius * 2f).Within(0.4f), "As wide as the hit.");
            Assert.That(brain.TargetLocked, Is.False);

            // Facing: the nose (head bone) points at the party, not away.
            Transform head = _hare.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
            Assert.That(head, Is.Not.Null, "The Hare's head bone.");
            Vector3 toHead = head.position - _hare.transform.position;
            Vector3 toPlayer = Position - _hare.transform.position;
            Assert.That(Vector3.Dot(new Vector3(toHead.x, 0f, toHead.z), new Vector3(toPlayer.x, 0f, toPlayer.z)), Is.GreaterThan(0f), "Nose toward the target.");

            yield return WaitUntil(() => brain.TargetLocked, 1.5f, "The target locks");
            Vector3 locked = brain.MarkerCentre;
            Assert.That(Flat(locked, Position), Is.LessThan(_hare.Config.LandingRadius), "Locked where the player stood.");
            float before = _player.Life.Health.Current;
            yield return WaitUntil(() => brain.Phase == HarePhase.Recover, 2f, "It lands");
            Assert.That(_hare.HitsDealt, Is.EqualTo(1), "One landing hit.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - _hare.Config.LandingDamage).Within(0.01f));
            yield return new WaitForSeconds(0.3f);
            Assert.That(_hare.HitsDealt, Is.EqualTo(1), "Never a second landing hit.");

            // Next leap: after the lock, step well clear; nothing lands.
            yield return WaitUntil(() => brain.Phase == HarePhase.Tell, 6f, "The next tell");
            int hits = _hare.HitsDealt;
            yield return WaitUntil(() => brain.TargetLocked, 1.5f, "The target locks again");
            locked = brain.MarkerCentre;
            Vector3 away = locked + (locked.x < 13f ? Vector3.right : Vector3.left) * 5.5f;
            Teleport(_player, away);
            yield return WaitUntil(() => brain.Phase == HarePhase.Recover, 2f, "It lands");
            Assert.That(Flat(brain.MarkerCentre, locked), Is.LessThan(0.01f), "The circle never followed after the lock.");
            Assert.That(_hare.HitsDealt, Is.EqualTo(hits), "Out of the circle, out of harm.");
        }

        [UnityTest]
        public IEnumerator Hare_AWipeResetsTheFight_AndRetryStartsBeforeTheCourt_WithNoHitAfterDeath()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            yield return new WaitForSeconds(0.5f);
            _hare.ReceiveHit(new HitInfo(30f, AttackKind.Heavy, 0, Vector3.forward, 0f));
            _player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            Assert.That(_player.IsDead, Is.True);
            int hits = _hare.HitsDealt;
            yield return null;
            yield return null;
            Assert.That(_arena.Wipes, Is.EqualTo(1));
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Waiting));
            Assert.That(_hare.Brain.Phase, Is.EqualTo(HarePhase.Dormant), "Nothing pending: no telegraph, no leap.");
            Assert.That(_hare.Brain.EchoPending, Is.False);
            Assert.That(_hare.Health.Fraction, Is.EqualTo(1f), "Full health for the retry.");
            Assert.That(_arena.SouthClosed, Is.False);

            yield return WaitUntil(() => !_player.IsDead, 8f, "Back on their feet");
            Assert.That(_hare.HitsDealt, Is.EqualTo(hits), "No hit after death.");
            Assert.That(Flat(Position, new Vector3(13f, 0f, 197.5f)), Is.LessThan(1.5f), $"At the checkpoint before the court (at {Position}).");
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Waiting), "Waits for them to walk in again.");
            yield return Walk(Vector2.up, () => _arena.State == MillFightState.Fighting, 5f, "The retry starts");
        }

        [UnityTest]
        public IEnumerator Hare_DefeatLeavesOneShard_TakingItOpensTheWayOn_AndARetryKeepsIt()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            yield return Defeat();
            yield return null;
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Won));
            Assert.That(_arena.SouthClosed, Is.False, "The way back opens.");
            Assert.That(_arena.NorthOpen, Is.False, "Not before the shard.");
            Assert.That(_hare.Brain.MarkerVisible || _hare.Brain.EchoPending || _hare.Brain.KickWarningVisible, Is.False, "Every warning cleared.");
            yield return WaitUntil(() => _arena.Shard.activeSelf, 3f, "The shard appears");

            yield return WalkTo(_arena.Shard.transform.position, 0.6f, 6f, "Walk to the shard");
            yield return WaitUntil(() => _arena.State == MillFightState.Done, 1f, "Taken");
            Assert.That(_arena.ShardsTaken, Is.EqualTo(1));
            Assert.That(_arena.Shard.activeSelf, Is.False);
            Assert.That(_arena.NorthOpen, Is.True);
            yield return WaitUntil(() => _arena.WheelSettled, 3f, "The wheel's afterimage settles");

            yield return WalkTo(new Vector3(13f, 0f, 220f), 0.6f, 6f, "Through the north opening");
            yield return Walk(Vector2.up, () => _manager.CheckpointOrder == 9, 4f, "The mill exit checkpoint");

            _player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            yield return WaitUntil(() => !_player.IsDead, 8f, "Back on their feet");
            Assert.That(Flat(Position, new Vector3(13f, 0f, 224f)), Is.LessThan(1.5f), $"At the mill exit (at {Position}).");
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Done), "The fight never comes back.");
            Assert.That(_arena.ShardsTaken, Is.EqualTo(1), "One reward, kept.");
            Assert.That(_arena.NorthOpen, Is.True);
            Assert.That(_hare.IsActive, Is.False);
        }

        [UnityTest]
        public IEnumerator WarFront_TheGroundBetweenTheStripsIsSafe_OnlyACrossingFormationHits()
        {
            yield return Load();
            var front = Object.FindAnyObjectByType<WarFront>();
            Assert.That(front, Is.Not.Null);
            Teleport(_player, new Vector3(13f, 0f, 244f));
            float health = _player.Life.Health.Current;
            yield return new WaitForSeconds(5.5f);
            Assert.That(front.HitsDealt, Is.EqualTo(0), "A full cycle between the strips, never touched.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(health));

            // In the first strip: only once its formation is moving, and only once per charge.
            Teleport(_player, new Vector3(13f, 0f, 238f));
            yield return WaitUntil(() => front.HitsDealt > 0, 6f, "The charge hits a player in its strip");
            Assert.That(front.Bands[0].PhaseAt(front.Time), Is.EqualTo(ChargePhase.Crossing));
            Assert.That(front.HitsDealt, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SilentRoad_ToTheOverlook_TheSentrySpeaksOnce_TheCheckpointSaves_AndItStopsSafely()
        {
            yield return Load();
            var front = Object.FindAnyObjectByType<WarFront>();
            var sentry = Object.FindAnyObjectByType<SentryCue>();
            Assert.That(sentry, Is.Not.Null);
            Teleport(_player, new Vector3(12f, 0f, 262f));
            yield return null;
            yield return Walk(Vector2.up, () => sentry.Fired, 10f, "Up the Silent Road to the sentry");
            Assert.That(front.Ended, Is.True, "The memory ends on the Silent Road.");
            Assert.That(sentry.Speaking, Is.True, "That's him.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(10), "The Overlook checkpoint.");

            // Movement is never taken away; the end of the build is a safe stop.
            yield return Walk(new Vector2(0.3f, 1f).normalized, () => false || Position.z > 306f, 4f, "Still free to walk");
            yield return new WaitForSeconds(0.1f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Set(_gamepad.leftStick, Vector2.up);
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            Assert.That(Position.z, Is.LessThan(308f), "Stops at the end of this build.");
            Assert.That(Position.y, Is.GreaterThan(-0.3f), "Still on the ground.");

            yield return Walk(Vector2.down, () => Position.z < 292f, 5f, "Back down");
            yield return Walk(Vector2.up, () => Position.z > 300f, 5f, "Up again");
            Assert.That(sentry.TimesSpoken, Is.EqualTo(1), "A one-shot cue.");
        }

        [UnityTest]
        public IEnumerator Route_FromTheOrchardPastTheHareToSaltcoast_IsOneWalk()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            yield return Defeat();
            yield return WaitUntil(() => _arena.Shard.activeSelf, 3f, "The shard appears");
            yield return WalkTo(_arena.Shard.transform.position, 0.6f, 6f, "Walk to the shard");
            yield return WaitUntil(() => _arena.NorthOpen, 1f, "The way on opens");

            // Straight up X 13: the mill exit, across the War Front (its hits can't stop a walk), the Silent Road and the bend.
            yield return Walk(Vector2.up, () => Position.z > 298f, 20f, "One walk to Saltcoast Overlook");
            Assert.That(_player.IsDead, Is.False);
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(10));
        }
    }
}
