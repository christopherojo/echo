using System.Collections;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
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
    /// <summary>Past the Fractured Bridge (CLAUDE_NEXT.md): the fork, the village road, the Forgotten Village and Orchard Crossing.</summary>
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

        [UnityTest]
        public IEnumerator Fork_TheLeftDeckStopsAtTheBrokenEdge_NobodyFalls()
        {
            yield return Load();
            Teleport(_player, new Vector3(-3f, 0f, 99f));
            yield return null;
            yield return Hold(3f, _keyboard.wKey, _keyboard.aKey);
            Assert.That(Position.z, Is.LessThan(104.6f), "The last intact stones, then a rail.");
            Assert.That(Position.y, Is.GreaterThan(-0.3f), "Still on the deck.");
            Assert.That(_player.IsGrounded, Is.True);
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
            // Steer the way the road runs (north, then north-east), as a player following it would.
            yield return Walk(Vector2.up, () => Position.z > 100.5f, 3f, "Into the road's mouth");
            yield return Walk(new Vector2(0.447f, 0.894f), () => Position.z > 122f, 12f, "Along the road into the village");
            Assert.That(Position.y, Is.GreaterThan(-0.3f));
            Assert.That(Position.x, Is.InRange(11f, 15f), "Through the village's south gap.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(5), "The village road checkpoint.");
        }

        [UnityTest]
        public IEnumerator Cottage_OptionalEntry_FadesSmoothSemiTransparent_AndMultipleHousesEnterable()
        {
            yield return Load();
            InteriorReveal[] reveals = Object.FindObjectsByType<InteriorReveal>(FindObjectsSortMode.None);
            Assert.That(reveals.Length, Is.GreaterThanOrEqualTo(5), "PT-16: All five open-door village houses have InteriorReveal.");
            InteriorReveal cottageReveal = reveals.First(r => r.name.Contains("Open Cottage"));
            Assert.That(cottageReveal.UsesSemiTransparentFade, Is.True, "PT-16: Village houses fade smoothly semi-transparent, never popping.");

            Teleport(_player, new Vector3(16f, 0f, 137f));
            yield return null;
            yield return Walk(Vector2.right, () => Position.x > 20f, 3f, "Through the blue arch into Open Cottage");
            Assert.That(cottageReveal.AnyoneInside, Is.True);
            yield return WaitUntil(() => cottageReveal.CurrentAlpha < 0.35f, 2f, "Roof/walls smoothly faded semi-transparent.");

            Renderer roof = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .First(r => r.name.StartsWith("FV_Roof") && r.bounds.center.x > 18f && Mathf.Abs(r.bounds.center.z - 137f) < 3f);
            Assert.That(roof.shadowCastingMode, Is.Not.EqualTo(ShadowCastingMode.ShadowsOnly), "Never abrupt ShadowsOnly vanishing.");

            yield return Walk(Vector2.left, () => Position.x < 17.5f, 3f, "And back out");
            Assert.That(cottageReveal.AnyoneInside, Is.False);
            yield return WaitUntil(() => cottageReveal.CurrentAlpha > 0.95f, 2f, "Roof/walls smoothly restored opaque.");

            // PT-16: Newly opened House East 145 is also enterable with smooth semi-transparent reveal!
            InteriorReveal east145 = reveals.First(r => r.name.Contains("House East 145"));
            Teleport(_player, new Vector3(16f, 0f, 145f));
            yield return null;
            yield return Walk(Vector2.right, () => Position.x > 20f, 3f, "Through the doorway into House East 145");
            Assert.That(east145.AnyoneInside, Is.True);
            yield return WaitUntil(() => east145.CurrentAlpha < 0.35f, 2f, "House East 145 smoothly faded semi-transparent.");

            // Never required: the street leads straight on to the pear gate.
            Teleport(_player, new Vector3(13f, 0f, 124f));
            yield return null;
            yield return Walk(Vector2.up, () => Position.z > 151f, 10f, "Up the street to the pear gate");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(6), "The pear gate checkpoint.");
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
            yield return Walk(Vector2.up, () => Position.z > 195f, 6f, "On up the corridor toward the mill");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(7), "Safe beyond the fight.");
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
        public IEnumerator Orchard_DyingInTheFight_RespawnsAtThePearGate()
        {
            yield return Load();
            Teleport(_player, new Vector3(13f, 0f, 146f));
            yield return null;
            yield return Walk(Vector2.up, () => _manager.CheckpointOrder == 6, 4f, "Pear gate reached");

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
            Teleport(_player, new Vector3(13f, 0f, 132f));
            yield return null;
            yield return HoldStartToJoin();
            Assert.That(_manager.Players.Count, Is.EqualTo(2));
            Vector3 partner = _manager.Players[1].transform.position;
            Assert.That(partner.y, Is.EqualTo(0f).Within(0.2f), "On the street.");
            Assert.That(Vector3.Distance(partner, Position), Is.LessThan(4f), "Next to player one.");
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(2));

            Press(_gamepad.selectButton);
            yield return null;
            Release(_gamepad.selectButton);
            yield return null;
            Assert.That(_manager.Players.Count, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<CinemachineTargetGroup>().Targets.Count, Is.EqualTo(1));
        }
    }
}
