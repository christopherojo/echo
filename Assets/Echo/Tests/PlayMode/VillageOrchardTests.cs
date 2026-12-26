using System.Collections;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>From the fork on: the stairs to the brook, the bridge, the village and the walled orchard.</summary>
    public class VillageOrchardTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        PlayerJoinManager _manager;
        PlayerController _player;

        IEnumerator Load()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            _manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            _player = _manager.Players[0];
            LessonsInTheWay.Clear();
        }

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

            Assert.That(condition(), Is.True, () => $"{what} [timeScale {Time.timeScale}, paused {GamePause.IsPaused}, " +
                $"players {Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count}, frame {Time.frameCount}]");
        }

        IEnumerator Hold(float seconds, params UnityEngine.InputSystem.Controls.ButtonControl[] keys)
        {
            // Re-applied every frame, as a held key is: in very fast batch frames a single press is sometimes lost.
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var key in keys)
                {
                    Press(key);
                }

                yield return null;
            }

            foreach (var key in keys)
            {
                Release(key);
            }

            yield return null;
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

        IEnumerator HoldStartToJoin()
        {
            Press(_gamepad.startButton);
            yield return new WaitForSecondsRealtime(1f);
            Release(_gamepad.startButton);
            yield return new WaitForSeconds(0.3f);
        }

        Vector3 Position => _player.transform.position;

        /// <summary>Steers from place to place, as somebody would who sees the way.</summary>
        IEnumerator WalkAlong(string what, float secondsEach, params Vector3[] way)
        {
            foreach (Vector3 place in way)
            {
                Vector2 Away() => new Vector2(place.x - Position.x, place.z - Position.z);
                for (float t = 0f; t < secondsEach && Away().magnitude > 0.5f; t += Time.deltaTime)
                {
                    Set(_gamepad.leftStick, Away().normalized);
                    yield return null;
                }

                Set(_gamepad.leftStick, Vector2.zero);
                yield return null;
                Assert.That(Away().magnitude, Is.LessThan(0.9f), $"{what}: blocked at {Position} on the way to {place}.");
            }
        }

        [UnityTest]
        public IEnumerator Fork_TheStairsLeadDownToTheBrook_AndUpAgain()
        {
            yield return Load();
            Teleport(_player, new Vector3(0f, 0f, 96f));
            yield return null;
            Object.Destroy(GameObject.Find("Stage Breakable Crates"));
            yield return null;
            yield return WalkAlong("Down the stairs", 6f, new Vector3(-1.8f, 0f, 96.8f), new Vector3(-2.8f, 0f, 97.8f), new Vector3(-12.2f, 0f, 113f));
            Assert.That(Position.y, Is.EqualTo(-3.9f).Within(0.3f), "On the islet in the brook, where something is to be found.");
            Assert.That(_player.IsGrounded, Is.True);
            yield return WalkAlong("Up again", 6f, new Vector3(-2.8f, 0f, 97.8f), new Vector3(0f, 0f, 96f));
            Assert.That(Position.y, Is.EqualTo(0f).Within(0.2f));
        }

        [UnityTest]
        public IEnumerator Fork_TheRightRoadReachesTheVillage_AndSaves()
        {
            yield return Load();
            // Keyboard diagonals slide along the road's rails instead of catching on their ends.
            Teleport(_player, new Vector3(3f, 0f, 98f));
            yield return null;
            yield return Hold(2f, _keyboard.wKey, _keyboard.dKey);
            Assert.That(Position.z, Is.GreaterThan(101f), $"W+D carries on up the road (at {Position}).");

            Teleport(_player, new Vector3(3f, 0f, 98f));
            yield return null;
            // Crates stand along the road; a player strikes them or goes round.
            Object.Destroy(GameObject.Find("Stage Breakable Crates"));
            yield return null;
            // Steer the way the road runs (north, then north-east), as a player following it would.
            yield return Walk(Vector2.up, () => Position.z > 100.5f, 3f, "Into the road's mouth");
            yield return Walk(new Vector2(0.447f, 0.894f), () => Position.z > 122f, 12f, "Along the road into the village");
            Assert.That(Position.y, Is.GreaterThan(-0.3f));
            Assert.That(Position.x, Is.InRange(11f, 15f), "Through the village's south gap.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(2), "The fork's checkpoint; the next one is the pear gate's.");
        }

        [UnityTest]
        public IEnumerator Houses_BothCanBeEntered_TheirRoofsFade_AndTheStreetNeedsNeither()
        {
            yield return Load();
            InteriorReveal[] reveals = Object.FindObjectsByType<InteriorReveal>(FindObjectsSortMode.None);
            Assert.That(reveals.Length, Is.EqualTo(2), "Two houses stand open.");

            (string Name, string House, string Roof, Vector3 Approach, Vector2 Enter, System.Func<Vector3, bool> Inside, Vector2 Leave, System.Func<Vector3, bool> Outside)[] houses =
            {
                ("House West 125", "WK_WestHouse", "WK_WestRoof", new Vector3(10f, 0f, 125f), Vector2.left, p => p.x < 6f, Vector2.right, p => p.x > 8.6f),
                ("Open Cottage", "WK_Cottage", "WK_CottageRoof", new Vector3(16f, 0f, 137f), Vector2.right, p => p.x > 20f, Vector2.left, p => p.x < 17.5f),
            };

            Transform all = GameObject.Find("Awakening Houses").transform;
            foreach (var h in houses)
            {
                InteriorReveal reveal = reveals.First(r => r.name.Contains(h.Name));
                Renderer[] rooms = all.Find(h.House).GetComponentsInChildren<Renderer>();
                Assert.That(rooms, Is.Not.Empty);
                Assert.That(all.Find(h.Roof).GetComponentsInChildren<Renderer>(), Is.Not.Empty);

                Teleport(_player, h.Approach);
                yield return null;
                yield return Walk(h.Enter, () => h.Inside(Position), 3.5f, $"Through the door of {h.Name}");
                Assert.That(reveal.AnyoneInside, Is.True);
                yield return WaitUntil(() => reveal.CurrentAlpha < 0.35f, 2.5f, $"The roof of {h.Name} fades.");
                Assert.That(rooms.All(part => part.enabled && part.shadowCastingMode != ShadowCastingMode.ShadowsOnly), Is.True, "Floor, walls and furniture stay.");

                yield return Walk(h.Leave, () => h.Outside(Position), 3.5f, $"Out of {h.Name} again");
                Assert.That(reveal.AnyoneInside, Is.False);
                yield return WaitUntil(() => reveal.CurrentAlpha > 0.92f, 2.5f, $"The roof of {h.Name} is back.");
            }

            // Never required: the street leads on past the well to the pear gate.
            Object.Destroy(GameObject.Find("Stage Breakable Crates"));
            Teleport(_player, new Vector3(13f, 0f, 124f));
            yield return null;
            yield return WalkAlong("Up the street", 6f, new Vector3(13f, 0f, 128f), new Vector3(11.2f, 0f, 132.5f), new Vector3(13f, 0f, 146f), new Vector3(13f, 0f, 151f));
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(3), "The pear gate checkpoint.");
        }

        [UnityTest]
        public IEnumerator GhostHouse_IsOpenAtItsDoor_AndItsWallsAreSolid()
        {
            yield return Load();
            Teleport(_player, new Vector3(9.2f, 0f, 141f));
            yield return null;
            yield return Walk(Vector2.left, () => Position.x < 5f, 4f, "In through the door of the ghost house");
            yield return Walk(Vector2.right, () => Position.x > 8.6f, 4f, "And out again");

            Teleport(_player, new Vector3(5.5f, 0f, 145.2f));
            yield return null;
            yield return Hold(1f, _keyboard.sKey);
            Assert.That(Position.z, Is.GreaterThan(143.9f), "Not through its wall.");
        }

        [UnityTest]
        public IEnumerator BridgeLookout_ItsWallHolds()
        {
            yield return Load();
            Teleport(_player, new Vector3(10.5f, 0f, 104.6f));
            yield return null;
            yield return Hold(1.5f, _keyboard.dKey);
            Assert.That(Position.x, Is.LessThan(14.5f), "Nobody walks off over the brook.");
            Assert.That(Position.y, Is.GreaterThan(-0.3f));
        }

        [UnityTest]
        public IEnumerator BridgeLookout_HasInteractiveRelic_AwardsExpOnPickup()
        {
            JourneyProgression.Reset();
            yield return Load();
            BridgeRelicPickup relic = Object.FindAnyObjectByType<BridgeRelicPickup>();
            Assert.That(relic, Is.Not.Null, "Something waits on the bridge's east lookout (PT-16).");
            Assert.That(relic.IsCollected, Is.False);
            Assert.That(relic.transform.Find("Flask"), Is.Not.Null, "It is what it gives, not a piece of the crown (N226).");

            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            Teleport(_player, new Vector3(9.6f, 0f, 105.7f));
            yield return null;
            yield return Walk(Vector2.right, () => relic.IsCollected, 4f, "Walk up to the flask");
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(BridgeRelicPickup.ExpReward),
                "And a little memory with it.");
            JourneyProgression.Clear();
        }

        [UnityTest]
        public IEnumerator Villagers_LoopTheirChores_AndTheVisitorGoesToTheDoor()
        {
            yield return Load();
            LoopingActor[] actors = Object.FindObjectsByType<LoopingActor>(FindObjectsSortMode.None);
            Assert.That(actors.Length, Is.EqualTo(5));
            Assert.That(actors.SelectMany(a => a.GetComponentsInChildren<Collider>()), Is.Empty, "No interaction, nothing in the way.");

            var visitor = actors.First(a => a.name == "Visitor").GetComponentInChildren<SkinnedMeshRenderer>();
            float minX = float.MaxValue, maxX = float.MinValue;
            for (float t = 0f; t < 7f; t += Time.deltaTime)
            {
                minX = Mathf.Min(minX, visitor.bounds.center.x);
                maxX = Mathf.Max(maxX, visitor.bounds.center.x);
                yield return null;
            }

            Assert.That(maxX, Is.GreaterThan(18.3f), "Walks east into the open cottage's doorway.");
            Assert.That(maxX - minX, Is.GreaterThan(1.5f));
        }

        [UnityTest]
        public IEnumerator Orchard_FightGatesClose_WinningOpensTheWayToTheMill()
        {
            yield return Load();
            var fight = Object.FindAnyObjectByType<WaveArena>();
            Assert.That(fight, Is.Not.Null);
            Assert.That(fight.GatesClosed, Is.False, "Open until someone walks in.");

            Teleport(_player, new Vector3(13f, 0f, 158f));
            yield return null;
            yield return Walk(Vector2.up, () => fight.State.Phase != EncounterPhase.Waiting, 6f, "Walking in starts the fight");
            Assert.That(fight.GatesClosed, Is.True);

            for (float t = 0f; t < 30f && fight.State.Phase != EncounterPhase.Completed; t += Time.deltaTime)
            {
                foreach (Enemy enemy in fight.Alive.ToArray())
                {
                    if (enemy != null && !enemy.IsDead)
                    {
                        enemy.ReceiveHit(new HitInfo(100000f, AttackKind.Light, 0, Vector3.forward, 0f));
                    }
                }

                yield return null;
            }

            Assert.That(fight.State.Phase, Is.EqualTo(EncounterPhase.Completed), "Both waves won, for good.");
            yield return new WaitForSeconds(0.2f);
            Assert.That(fight.GatesClosed, Is.False);

            Teleport(_player, new Vector3(13f, 0f, 180f));
            yield return null;
            yield return WalkAlong("Over the knoll toward the mill", 5f, new Vector3(12.75f, 0f, 184f), new Vector3(9f, 0f, 187f), new Vector3(8.4f, 0f, 192f), new Vector3(12.9f, 0f, 198.6f));
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(4), "Safe beyond the fight.");
            Assert.That(fight.State.Phase, Is.EqualTo(EncounterPhase.Completed), "Never restarts.");
        }

        [UnityTest]
        public IEnumerator Orchard_APartnerBehindIsBroughtIn_NotShutOut()
        {
            yield return Load();
            yield return HoldStartToJoin();
            Assume.That(_manager.Players.Count, Is.EqualTo(2));
            PlayerController partner = _manager.Players[1];
            Teleport(partner, new Vector3(14f, 0f, 155f));
            Teleport(_player, new Vector3(13f, 0f, 160f));
            yield return null;

            // Player one is on the keyboard (the gamepad joined player two).
            var fight = Object.FindAnyObjectByType<WaveArena>();
            for (float t = 0f; t < 6f && fight.State.Phase == EncounterPhase.Waiting; t += Time.deltaTime)
            {
                Press(_keyboard.wKey);
                yield return null;
            }

            Release(_keyboard.wKey);
            Assert.That(fight.State.Phase, Is.Not.EqualTo(EncounterPhase.Waiting), "Walking in starts the fight.");
            yield return new WaitForSeconds(0.2f);
            Assert.That(fight.GatesClosed, Is.True);
            Assert.That(fight.IsInside(partner.transform.position), Is.True, $"The partner was brought in (at {partner.transform.position}).");
            Assert.That(partner.transform.position.y, Is.EqualTo(0f).Within(0.2f), "On the court floor.");
        }

        [UnityTest]
        public IEnumerator Orchard_ForTwo_MoreComeWhenTheFirstAreNearlyBeaten_NeverACrowd_ForOneOnlyAFew()
        {
            yield return Load();
            var fight = Object.FindAnyObjectByType<WaveArena>();
            int Fighting() => fight.Alive.Count(enemy => enemy != null && !enemy.IsDead && enemy.gameObject.activeSelf);
            foreach (int players in new[] { 1, 2 })
            {
                if (players == 2)
                {
                    yield return Load();
                    fight = Object.FindAnyObjectByType<WaveArena>();
                    yield return HoldStartToJoin();
                    Assume.That(_manager.Players.Count, Is.EqualTo(2));
                }

                for (int i = 0; i < players; i++)
                {
                    Teleport(_manager.Players[i], new Vector3(13f + 2f * i, 0f, 164f));
                }

                yield return WaitUntil(() => fight.State.Phase == EncounterPhase.Fighting, 5f, "It starts.");
                var met = new System.Collections.Generic.HashSet<Enemy>();
                int most = 0;
                for (float t = 0f; t < 30f && fight.State.Phase != EncounterPhase.Completed; t += 0.5f)
                {
                    most = Mathf.Max(most, Fighting());
                    foreach (Enemy enemy in fight.Alive)
                    {
                        if (enemy != null && enemy.gameObject.activeSelf)
                        {
                            met.Add(enemy);
                        }
                    }

                    Enemy next = fight.Alive.FirstOrDefault(enemy => enemy != null && !enemy.IsDead && enemy.gameObject.activeSelf && (enemy.HasArrived || enemy.IsWindingUp));
                    foreach (PlayerController player in _manager.Players)
                    {
                        player.Life.Health.Set(player.Life.Health.Max);
                    }

                    if (next != null)
                    {
                        next.ReceiveHit(new HitInfo(100000f, AttackKind.Heavy, 0, Vector3.forward, 0f));
                    }

                    yield return new WaitForSeconds(0.5f);
                }

                Assert.That(fight.State.Phase, Is.EqualTo(EncounterPhase.Completed), $"{players}: won.");
                Assert.That(met.Count, Is.EqualTo(players == 1 ? 4 : 10), $"{players}: how many came.");
                Assert.That(most, Is.LessThanOrEqualTo(players == 1 ? 2 : 4), $"{players}: how many at once.");
            }
        }

        [UnityTest]
        public IEnumerator Orchard_DyingInTheFight_RespawnsAtThePearGate()
        {
            yield return Load();
            Teleport(_player, new Vector3(13f, 0f, 146f));
            yield return null;
            yield return Walk(Vector2.up, () => _manager.CheckpointOrder == 3, 4f, "Pear gate reached");

            Teleport(_player, new Vector3(13f, 0f, 167f));
            yield return new WaitForSeconds(0.5f);
            _player.ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f));
            Assert.That(_player.IsDead, Is.True);
            yield return WaitUntil(() => !_player.IsDead, 8f, "Back on their feet.");
            Assert.That(Vector3.Distance(Position, new Vector3(13f, 0f, 150f)), Is.LessThan(1.5f), $"At the pear gate (at {Position}).");
        }

        [UnityTest]
        public IEnumerator DropInAndOut_InTheVillage_KeepsBothFramed()
        {
            yield return Load();
            Teleport(_player, new Vector3(13f, 0f, 128f));
            yield return null;
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Vector3 partner = _manager.Players[1].transform.position;
            Assert.That(partner.y, Is.EqualTo(0f).Within(0.2f), "On the street.");
            Assert.That(Vector3.Distance(partner, Position), Is.LessThan(4f), "Next to player one.");
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(2));

            Press(_gamepad.selectButton);
            yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold + 0.3f);
            Release(_gamepad.selectButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(1));
        }
    }
}
