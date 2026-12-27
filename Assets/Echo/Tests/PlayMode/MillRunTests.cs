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
    /// <summary>Stage 03 (CLAUDE_NEXT.md): the mill court and the Mill Hare, the crown shard and the landing that leads on to the War Front (see StageFlowTests).</summary>
    public class MillRunTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        PlayerController _player;
        MillHareArena _arena;
        MillHare _hare;

        public override void TearDown()
        {
            StageTravel.Abandon();
            PartyHandoff.Clear();
            base.TearDown();
        }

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
            Teleport(_player, new Vector3(13f, 0f, 196.8f)); // past the knoll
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
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(4), "The checkpoint before the court.");
            Assert.That(Position.y, Is.EqualTo(0f).Within(0.2f), "No step or snag at the seam.");
            Assert.That(_arena.SouthClosed, Is.True);
            GameObject gate = GameObject.Find("Mill Gate Behind");
            Assert.That(gate.GetComponent<BoxCollider>().enabled && !gate.GetComponent<BoxCollider>().isTrigger, Is.True, "Still solid.");
            Assert.That(gate.GetComponentsInChildren<Renderer>().Count(r => r.name == "Edge Post"), Is.EqualTo(2), "Posts show it is shut.");
            Assert.That(gate.transform.Find("Mist").GetComponentsInChildren<MeshRenderer>().Max(sheet => sheet.transform.localScale.y), Is.LessThan(1.2f),
                "The near mist is low, so it never hides the fight.");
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
            Teleport(_player, new Vector3(13f, 0f, 196.8f));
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

            // Nobody walks out of a boss fight.
            Press(_gamepad.selectButton);
            yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold + 0.3f);
            Release(_gamepad.selectButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(2), "They stay.");

            // Only a lost pad ends it for them; back in mid-fight: beside player one, on the court, never behind the gate.
            InputSystem.RemoveDevice(_gamepad);
            yield return null;
            _manager.GoOnWithoutPad();
            yield return null;
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Fighting), "The fight carries on solo.");
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            yield return new WaitForSeconds(0.2f);
            Assert.That(_arena.IsOnCourt(_manager.Players[1].transform.position), Is.True, "Joined on the court.");
        }

        [UnityTest]
        public IEnumerator Mill_TheRoadClimbsOverTheKnoll_AndNothingStopsAWalkOverIt()
        {
            yield return Load();
            Teleport(_player, new Vector3(12.75f, 0.3f, 184f));
            yield return null;
            float highest = 0f, lowest = 0f;
            foreach (Vector3 place in new[] { new Vector3(9f, 0f, 187f), new Vector3(8.4f, 0f, 192f), new Vector3(12.5f, 0f, 196.8f) })
            {
                for (float t = 0f; t < 5f && Flat(Position, place) > 0.5f; t += Time.deltaTime)
                {
                    Set(_gamepad.leftStick, new Vector2(place.x - Position.x, place.z - Position.z).normalized);
                    yield return null;
                    highest = Mathf.Max(highest, Position.y);
                    lowest = Mathf.Min(lowest, Position.y);
                }

                Assert.That(Flat(Position, place), Is.LessThan(0.9f), $"Blocked at {Position} on the way to {place}.");
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return null;
            Assert.That(highest, Is.GreaterThan(1.2f), "Over it, not through it.");
            Assert.That(lowest, Is.GreaterThan(-0.3f));
        }

        [UnityTest]
        public IEnumerator Hare_DrumsAtWhoeverComesOverTheHill_AndLeavesThemAlone()
        {
            yield return Load();
            Assert.That(_hare.IsDrumming, Is.False);
            Teleport(_player, new Vector3(8.4f, 1.5f, 192f));
            yield return WaitUntil(() => _hare.IsDrumming, 1f, "It has seen them");
            yield return WaitUntil(() => !_hare.IsDrumming, 3f, "And is done");
            Assert.That(_hare.IsActive, Is.False);
            Assert.That(_hare.HitsDealt, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Hare_LooksWhereItWillLand_ItsShadeGrowsUnderIt_AndMovingClearDodgesIt()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            MillHareBrain brain = _hare.Brain;
            yield return WaitUntil(() => brain.Phase == HarePhase.Tell, 4f, "The Hare tells its leap");
            yield return null;
            Assert.That(brain.TargetLocked, Is.False);

            // Facing: the nose (head bone) points at the party, not away.
            Transform head = _hare.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head");
            Assert.That(head, Is.Not.Null, "The Hare's head bone.");
            Vector3 toHead = head.position - _hare.transform.position;
            Vector3 toPlayer = Position - _hare.transform.position;
            Assert.That(Vector3.Dot(new Vector3(toHead.x, 0f, toHead.z), new Vector3(toPlayer.x, 0f, toPlayer.z)), Is.GreaterThan(0f), "Nose toward the target.");

            // Whoever stands still is struck, once.
            float before = _player.Life.Health.Current;
            yield return WaitUntil(() => brain.Phase == HarePhase.Leap && brain.Share > 0.85f, 3f, "It comes down");
            Assert.That(Flat(brain.LandsAt, Position), Is.LessThan(_hare.Config.LandingRadius));
            GameObject shade = GameObject.Find("Hare's Shade");
            Assert.That(shade, Is.Not.Null, "Its shade is under it.");
            Assert.That(Flat(shade.transform.position, _hare.transform.position), Is.LessThan(0.5f));
            Assert.That(shade.transform.localScale.x, Is.GreaterThan(_hare.Config.LandingRadius * 0.6f), "As wide as the blow, nearly.");
            Assert.That(_hare.LandingDust.Count, Is.GreaterThan(5), "The air it pushes ahead of it moves the dust.");
            yield return WaitUntil(() => brain.Phase == HarePhase.Recover, 2f, "It lands");
            Assert.That(_hare.HitsDealt, Is.EqualTo(1), "One landing hit.");
            Assert.That(_player.Life.Health.Current, Is.EqualTo(before - _hare.Config.LandingDamage).Within(0.01f));
            Assert.That(brain.IsOpen, Is.True, "Winded.");
            yield return new WaitForSeconds(0.3f);
            Assert.That(_hare.HitsDealt, Is.EqualTo(1), "Never a second landing hit.");

            // The next leap: once it is in the air, get well clear.
            yield return WaitUntil(() =>
            {
                _player.Life.Health.Set(_player.Life.Health.Max); // Its other blows may come first.
                return brain.Phase == HarePhase.Leap;
            }, 45f, "The next leap");
            int hits = _hare.HitsDealt;
            int leaps = brain.Leaps;
            Vector3 lands = brain.LandsAt;
            Teleport(_player, lands + (lands.x < 13f ? Vector3.right : Vector3.left) * 5.5f);
            yield return WaitUntil(() => brain.Phase != HarePhase.Leap, 2f, "It lands");
            Assert.That(brain.Leaps, Is.EqualTo(leaps));
            Assert.That(Flat(brain.Position, lands), Is.LessThan(0.1f), "It never followed in the air.");
            Assert.That(_hare.HitsDealt, Is.EqualTo(hits), "Out of its way, out of harm.");
        }

        [UnityTest]
        public IEnumerator Hare_NobodyWalksThroughItsLegs()
        {
            yield return Load();
            // These places are on its court: the fight would begin, and it would leap at them.
            _arena.enabled = false;
            foreach (Vector3 start in new[] { new Vector3(-3f, 0f, 0.9f), new Vector3(-3f, 0f, 0f), new Vector3(-3f, 0f, -0.9f) })
            {
                // Asleep before the fight, so it stays put.
                Teleport(_player, _hare.transform.TransformPoint(start));
                yield return null;
                Vector3 across = _hare.transform.right;
                // Once, here: between physics steps the pad has no state to set.
                Set(_gamepad.leftStick, new Vector2(across.x, across.z));
                float closest = float.MaxValue;
                float end = Time.time + 1.2f;
                while (Time.time < end)
                {
                    // Before the next step: it has pushed them out of itself by then (LateUpdate).
                    yield return new WaitForFixedUpdate();
                    Vector3 local = _hare.transform.InverseTransformPoint(Position);
                    float spine = Mathf.Clamp(local.z, -_hare.Config.BodyBack, _hare.Config.BodyFront);
                    closest = Mathf.Min(closest, new Vector2(local.x, local.z - spine).magnitude);
                }

                yield return null;
                Set(_gamepad.leftStick, Vector2.zero);
                Assert.That(closest, Is.GreaterThan(_hare.Config.BodyRadius), $"Walked into the body from {start}.");
                Assert.That(closest, Is.LessThan(_hare.Config.BodyRadius + 1.5f), "And did reach it.");
            }
        }

        [UnityTest]
        public IEnumerator Hare_TheKickThrowsAnIdlePlayer_IntoTheWall()
        {
            yield return Load();
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Position + new Vector3(0f, 1.5f, 3f);
            wall.transform.localScale = new Vector3(6f, 3f, 0.5f);
            yield return null;
            float health = _player.Life.Health.Current;
            Vector3 start = Position;
            var kick = new IncomingHit(20f, Vector3.forward, _hare.Config.KickKnockback, parryable: true, throws: true);
            _player.ReceiveHit(kick);
            Assert.That(_player.IsThrown, Is.True, "Even standing still.");
            float highest = 0f;
            for (float t = 0f; t < 1f && _player.WallSlams == 0; t += Time.deltaTime)
            {
                highest = Mathf.Max(highest, Position.y - start.y);
                yield return null;
            }

            Assert.That(_player.WallSlams, Is.EqualTo(1));
            Assert.That(highest, Is.GreaterThan(0.3f), "Off its feet.");
            Assert.That(_player.Life.IsStunned, Is.True, "Down after the wall.");
            Assert.That(health - _player.Life.Health.Current, Is.EqualTo(20f), "The wall itself adds no damage.");
            yield return WaitUntil(() => !_player.Life.IsStunned, 3f, "Gets up again");
            Assert.That(_player.WallSlams, Is.EqualTo(1), "Once per throw.");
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
            Assert.That(_hare.Brain.Flying, Is.Empty);
            Assert.That(_hare.Health.Fraction, Is.EqualTo(1f), "Full health for the retry.");
            Assert.That(_arena.SouthClosed, Is.False);

            yield return WaitUntil(() => !_player.IsDead, 8f, "Back on their feet");
            Assert.That(_hare.HitsDealt, Is.EqualTo(hits), "No hit after death.");
            Assert.That(Flat(Position, new Vector3(13f, 0f, 197.5f)), Is.LessThan(1.5f), $"At the checkpoint before the court (at {Position}).");
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Waiting), "Waits for them to walk in again.");
            yield return Walk(Vector2.up, () => _arena.State == MillFightState.Fighting, 5f, "The retry starts");
        }

        [UnityTest]
        public IEnumerator Hare_AtHalfItsHealth_BurstsOutOfItsArmour_AndAWipePutsItBackOn()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            Assert.That(_hare.HasArmour, Is.True);
            yield return WaitUntil(() => _hare.Brain.Phase == HarePhase.Recover, 6f, "Its first leap");
            _hare.ReceiveHit(new HitInfo(_hare.Config.MaxHealth * 0.55f, AttackKind.Heavy, 0, Vector3.forward, 0f));
            Assert.That(_hare.Health.Fraction, Is.EqualTo(0.45f).Within(0.01f), "Winded: the blow counts in full.");
            yield return WaitUntil(() => _hare.Brain.IsBare, 4f, "It bursts out of its armour");
            yield return null;
            Assert.That(_hare.HasArmour, Is.False);
            Assert.That(GameObject.Find("Mill Hare Echo"), Is.Null, "No picture of a blow before it comes.");
            yield return WaitUntil(() => _hare.Brain.Phase == HarePhase.Dive, 6f, "And comes off the wall");

            _player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            yield return null;
            yield return null;
            Assert.That(_hare.HasArmour, Is.True, "The retry starts from the beginning.");
            Assert.That(_hare.Brain.IsBare, Is.False);
            Assert.That(_hare.Brain.Phase, Is.EqualTo(HarePhase.Dormant));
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
            Assert.That(_hare.Brain.Flying, Is.Empty, "Nothing is still on its way.");
            yield return WaitUntil(() => _arena.Shard.activeSelf, 3f, "The shard appears");
            Assert.That(_hare.HasBurst, Is.True, "Nothing of the body hides it.");

            yield return WalkTo(_arena.Shard.transform.position, 0.6f, 6f, "Walk to the shard");
            yield return WaitUntil(() => _arena.State == MillFightState.Done, 1f, "Taken");
            Assert.That(_arena.ShardsTaken, Is.EqualTo(1));
            Assert.That(_arena.Shard.activeSelf, Is.False);
            Assert.That(_arena.NorthOpen, Is.True);
            yield return WaitUntil(() => _arena.WheelSettled, 3f, "The wheel's afterimage settles");

            yield return WalkTo(new Vector3(13f, 0f, 220f), 0.6f, 6f, "Through the north opening");
            yield return Walk(Vector2.up, () => _manager.CheckpointOrder == 5, 4f, "The landing checkpoint");

            _player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            yield return WaitUntil(() => !_player.IsDead, 8f, "Back on their feet");
            Assert.That(Flat(Position, new Vector3(13f, 0f, 219f)), Is.LessThan(1.5f), $"On the landing (at {Position}).");
            Assert.That(_arena.State, Is.EqualTo(MillFightState.Done), "The fight never comes back.");
            Assert.That(_arena.ShardsTaken, Is.EqualTo(1), "One reward, kept.");
            Assert.That(_arena.NorthOpen, Is.True);
            Assert.That(_hare.IsActive, Is.False);
        }

        [UnityTest]
        public IEnumerator Route_FromTheOrchardPastTheHareToSaltcoast_IsOneWalk_CarryingTheShard()
        {
            yield return Load();
            yield return WalkIntoTheFight();
            yield return Defeat();
            yield return WaitUntil(() => _arena.Shard.activeSelf, 3f, "The shard appears");
            Assert.That(Object.FindAnyObjectByType<StageExit>().Gate.Phase, Is.EqualTo(GatePhase.Empty), "The kill does not end the stage.");
            yield return WalkTo(_arena.Shard.transform.position, 0.6f, 6f, "Walk to the shard");
            yield return WaitUntil(() => _arena.NorthOpen, 1f, "The way on opens");
            yield return new WaitForSeconds(0.6f);
            Assert.That(StageTravel.IsTravelling, Is.False, "Nor does the pickup.");

            // Out through the north opening, up the climb and round to the pass.
            foreach (Vector3 place in new[] { new Vector3(13f, 0f, 221f), new Vector3(18f, 0f, 230f), new Vector3(25.4f, 0f, 233.6f), new Vector3(31.4f, 0f, 239f), new Vector3(31.6f, 0f, 246f) })
            {
                yield return WalkTo(place, 0.8f, 8f, $"Up to the pass, to {place}");
            }

            yield return Walk(new Vector2(-0.31f, 0.95f), () => StageTravel.IsTravelling, 8f, "On to the coast");
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == SceneNames.WarFront && !StageTravel.IsTravelling, 40f, "Arrived", UnityEngine.InputSystem.Keyboard.current);
            Assert.That(PartyHandoff.Current.Shards, Is.EqualTo(1), "One shard, carried on.");
            Assert.That(Object.FindAnyObjectByType<MillHare>(), Is.Null, "The Hare stays behind.");
        }
    }
}
