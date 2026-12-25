using System.Collections;
using System.IO;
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
            // Crates stand along the road; a player strikes them or goes round.
            Object.Destroy(GameObject.Find("Stage Breakable Crates"));
            yield return null;
            // Steer the way the road runs (north, then north-east), as a player following it would.
            yield return Walk(Vector2.up, () => Position.z > 100.5f, 3f, "Into the road's mouth");
            yield return Walk(new Vector2(0.447f, 0.894f), () => Position.z > 122f, 12f, "Along the road into the village");
            Assert.That(Position.y, Is.GreaterThan(-0.3f));
            Assert.That(Position.x, Is.InRange(11f, 15f), "Through the village's south gap.");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(5), "The village road checkpoint.");
        }

        [UnityTest]
        public IEnumerator Cottage_OptionalEntry_FadesSmoothSemiTransparent_AndAllFiveHousesEnterable()
        {
            yield return Load();
            InteriorReveal[] reveals = Object.FindObjectsByType<InteriorReveal>(FindObjectsSortMode.None);
            Assert.That(reveals.Length, Is.GreaterThanOrEqualTo(5), "PT-16: All five open-door village houses have InteriorReveal.");

            (string Name, Vector3 Approach, Vector2 EnterStick, System.Func<Vector3, bool> Inside, Vector2 ExitStick, System.Func<Vector3, bool> Outside, bool ExpectFurniture)[] houses =
            {
                ("House West 125", new Vector3(10.0f, 0f, 125.0f), Vector2.left, p => p.x < 6.0f, Vector2.right, p => p.x > 8.6f, true),
                ("House West 133", new Vector3(10.0f, 0f, 133.0f), Vector2.left, p => p.x < 6.0f, Vector2.right, p => p.x > 8.6f, true),
                ("House East 125", new Vector3(16.5f, 0f, 125.0f), Vector2.right, p => p.x > 20.0f, Vector2.left, p => p.x < 17.5f, true),
                ("Open Cottage", new Vector3(16.5f, 0f, 137.0f), Vector2.right, p => p.x > 20.0f, Vector2.left, p => p.x < 17.5f, false),
                ("House East 145", new Vector3(16.5f, 0f, 145.0f), Vector2.right, p => p.x > 20.0f, Vector2.left, p => p.x < 17.5f, true),
            };

            foreach (var h in houses)
            {
                InteriorReveal reveal = reveals.First(r => r.name.Contains(h.Name));
                Assert.That(reveal.UsesSemiTransparentFade, Is.True, $"PT-16: {h.Name} fades smoothly semi-transparent, never popping.");

                // Verify opaque sculpted oak floor exists and is NEVER hidden/faded by InteriorReveal.
                GameObject opaqueFloor = GameObject.Find($"{h.Name} Opaque Floor");
                Assert.That(opaqueFloor, Is.Not.Null, $"PT-16: {h.Name} must have an opaque sculpted wooden floor deck.");
                Renderer floorRenderer = opaqueFloor.GetComponentInChildren<Renderer>(true);
                Assert.That(floorRenderer, Is.Not.Null);

                if (h.ExpectFurniture)
                {
                    Assert.That(GameObject.Find($"{h.Name} Furniture"), Is.Not.Null, $"PT-16: {h.Name} must be furnished with Blender cottage furniture.");
                    Assert.That(GameObject.Find($"{h.Name} Harvest Basket"), Is.Not.Null, $"PT-16: {h.Name} must include a Blender harvest basket.");
                }

                Teleport(_player, h.Approach);
                yield return null;
                yield return Walk(h.EnterStick, () => h.Inside(Position), 3.5f, $"Walk through doorway into {h.Name}");
                Assert.That(reveal.AnyoneInside, Is.True, $"Player must register inside {h.Name}.");
                yield return WaitUntil(() => reveal.CurrentAlpha < 0.35f, 2.5f, $"{h.Name} roof/walls smoothly faded semi-transparent.");

                // Floor beneath the player's feet MUST stay 100% opaque while walls/roof fade!
                Assert.That(floorRenderer.enabled, Is.True, $"{h.Name} floor must remain visible.");
                Assert.That(floorRenderer.shadowCastingMode, Is.Not.EqualTo(ShadowCastingMode.ShadowsOnly), $"{h.Name} floor must never vanish.");
                Material floorMat = floorRenderer.sharedMaterial;
                if (floorMat != null && floorMat.HasProperty("_Surface"))
                {
                    Assert.That(floorMat.GetFloat("_Surface"), Is.LessThan(0.5f), $"{h.Name} floor must stay opaque (not transparent).");
                }

                // Capture live URP verification screenshot of the player standing inside a smoothly faded furnished house!
                if (h.Name == "House East 145" && !Application.isBatchMode || (h.Name == "House East 145" && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null))
                {
                    yield return WaitUntil(() => reveal.CurrentAlpha < 0.25f, 2f, "House East 145 fully faded for screenshot.");
                    CaptureLiveHouseScreenshot("09_inside_faded_house.png", new Vector3(21.4f, 0.7f, 145.0f), new Vector3(-5.8f, 6.2f, -6.2f));
                }

                yield return Walk(h.ExitStick, () => h.Outside(Position), 3.5f, $"Walk back out of {h.Name}");
                Assert.That(reveal.AnyoneInside, Is.False, $"Player exited {h.Name}.");
                yield return WaitUntil(() => reveal.CurrentAlpha > 0.92f, 2.5f, $"{h.Name} roof/walls smoothly restored opaque.");
            }

            Renderer cottageRoof = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .First(r => r.name.StartsWith("FV_Roof") && r.bounds.center.x > 18f && Mathf.Abs(r.bounds.center.z - 137f) < 3f);
            Assert.That(cottageRoof.shadowCastingMode, Is.Not.EqualTo(ShadowCastingMode.ShadowsOnly), "Never abrupt ShadowsOnly vanishing.");

            // Never required: the street leads straight on to the pear gate.
            Teleport(_player, new Vector3(13f, 0f, 124f));
            yield return null;
            yield return Walk(Vector2.up, () => Position.z > 151f, 10f, "Up the street to the pear gate");
            Assert.That(_manager.CheckpointOrder, Is.EqualTo(6), "The pear gate checkpoint.");
        }

        [UnityTest]
        public IEnumerator BridgeLookout_HasInteractiveRelic_AwardsExpOnPickup()
        {
            JourneyProgression.Reset();
            yield return Load();
            BridgeRelicPickup relic = Object.FindAnyObjectByType<BridgeRelicPickup>();
            Assert.That(relic, Is.Not.Null, "PT-16: Fractured Bridge east lookout terrace must hold an interactive Echo Relic.");
            Assert.That(relic.IsCollected, Is.False);

            int expBefore = JourneyProgression.Current.TotalMemoryEarned;
            Teleport(_player, new Vector3(9.2f, 0f, 105.7f));
            yield return null;
            yield return Walk(Vector2.right, () => relic.IsCollected, 4f, "Walk onto Fractured Bridge east lookout to collect Echo Relic");
            Assert.That(JourneyProgression.Current.TotalMemoryEarned - expBefore, Is.EqualTo(BridgeRelicPickup.ExpReward),
                "PT-16: Bridge lookout relic must award real EXP on pickup.");
            JourneyProgression.Clear();
        }

        static void CaptureLiveHouseScreenshot(string fileName, Vector3 target, Vector3 offset)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(root, "docs", "playtests", "w9-awakening");
            Directory.CreateDirectory(outDir);

            const int width = 1280;
            const int height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            Vector3 prevPos = cam.transform.position;
            Quaternion prevRot = cam.transform.rotation;
            float prevFov = cam.fieldOfView;
            try
            {
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.fieldOfView = 40f;
                Vector3 pos = target + offset;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
                cam.Render();
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                string outPath = Path.Combine(outDir, fileName);
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Debug.Log($"[Echo] W9 live PlayMode saved {outPath}");
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                cam.transform.SetPositionAndRotation(prevPos, prevRot);
                cam.fieldOfView = prevFov;
                Object.Destroy(rt);
                Object.Destroy(tex);
            }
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
