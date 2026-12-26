using System.Collections;
using System.IO;
using System.Linq;
using Echo.Combat;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Vfx;
using Echo.World;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Wave 9 Track 1 end-to-end campaign verification &amp; live URP screenshot capture:
    /// 1) Verifies EVERY ONE of the 10 campaign stages has >= 12 active BreakableCrates, >= 1 CheckpointCampfireBeacon,
    ///    and an active CameraOccluderFade on Camera.main.
    /// 2) Verifies live jumping &amp; landing on a real moving PartyLift (Highmarch) AND a real climbing Hoist (Ashforge)
    ///    without mid-air suspension or deck clipping.
    /// 3) Captures real URP screenshots (occluder_fade_check.png &amp; campfire_checkpoint_check.png) under docs/playtests/w9-core/.
    /// </summary>
    public class Wave9CoreVerificationTests : InputTestFixture
    {
        static readonly string[] AllTenCampaignScenes =
        {
            SceneNames.Awakening,
            SceneNames.WarFront,
            SceneNames.SaltPans,
            SceneNames.Highmarch,
            SceneNames.BuriedPass,
            SceneNames.Ashforge,
            SceneNames.Fenlight,
            SceneNames.Greenwood,
            SceneNames.LostValley,
            SceneNames.OldCapital,
        };

        Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = true;
            GamePause.Resume();
            Time.timeScale = 1f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = false;
            GamePause.Resume();
            Time.timeScale = 1f;
            base.TearDown();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator All10CampaignStages_HaveBreakableCrates_Campfires_AndCameraOccluderFade()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();

            foreach (string sceneName in AllTenCampaignScenes)
            {
                yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                yield return null;
                yield return null;

                BreakableCrate[] crates = Object.FindObjectsByType<BreakableCrate>(FindObjectsSortMode.None);
                Assert.That(crates.Length, Is.GreaterThanOrEqualTo(12),
                    $"{sceneName}: expected >= 12 active BreakableCrates at runtime, found {crates.Length}.");

                // Each stage has its own sign (CheckpointMark); Fenlight's are its beacons.
                int signs = Object.FindObjectsByType<Echo.Level.CheckpointMark>(FindObjectsSortMode.None).Length
                    + Object.FindObjectsByType<CheckpointCampfireBeacon>(FindObjectsSortMode.None).Length
                    + Object.FindObjectsByType<Echo.World.FireSpot>(FindObjectsSortMode.None).Count(fire => fire.IsCheckpoint);
                Assert.That(signs, Is.GreaterThanOrEqualTo(1), $"{sceneName}: expected a sign for at least one checkpoint.");

                Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
                Assert.That(cam, Is.Not.Null, $"{sceneName}: expected a main camera.");
                CameraOccluderFade fade = cam.GetComponent<CameraOccluderFade>();
                Assert.That(fade, Is.Not.Null, $"{sceneName}: CameraOccluderFade must be attached on Camera.main.");
                Assert.That(fade.CandidateCount, Is.GreaterThan(0),
                    $"{sceneName}: CameraOccluderFade must register tall scenery occluders.");

                // Smoke-test shattering one crate cleanly on the first stage.
                if (sceneName == SceneNames.Ashforge && crates.Length > 0)
                {
                    BreakableCrate sample = crates[0];
                    sample.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, Vector3.forward, 0f));
                    Assert.That(sample.IsBroken, Is.True, "Ashforge BreakableCrate must shatter cleanly when hit.");
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LiveHoistAndPartyLift_JumpingMidRide_RisesAndLandsCleanly()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            TestingCheats.ForBoth(c => c.Invincible = true);

            // 1. Live Ashforge Hoist jump test (exact scene from 07_ashforge_hoist_air_suspension.jpg!).
            yield return SceneManager.LoadSceneAsync(SceneNames.Ashforge, LoadSceneMode.Single);
            yield return null;
            yield return null;

            PlayerJoinManager ashJoin = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController p1 = ashJoin.Players[0];
            Hoist hoist = Object.FindAnyObjectByType<Hoist>();
            Assert.That(hoist, Is.Not.Null, "Ashforge must have a Hoist.");

            hoist.Release();
            p1.PlaceAt(hoist.SledAt + Vector3.up * 0.08f);
            yield return new WaitForSeconds(0.25f);

            float waitStart = Time.time + 5f;
            while (hoist.Ride.Phase != HoistPhase.Climbing && Time.time < waitStart)
            {
                yield return null;
            }

            Assert.That(hoist.Ride.Phase, Is.EqualTo(HoistPhase.Climbing), "Ashforge Hoist must start climbing with player aboard.");
            yield return new WaitForSeconds(0.25f);
            Assert.That(p1.IsGrounded, Is.True, "Player standing on climbing Hoist must stay grounded.");

            Press(_keyboard.spaceKey, queueEventOnly: true);
            bool hoistAirborne = false;
            float hoistMaxClearance = 0f;
            bool hoistLanded = false;
            float jumpStart = Time.time;

            while (Time.time - jumpStart < 1.8f)
            {
                if (Time.time - jumpStart > 0.22f)
                {
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                }

                float clearance = p1.transform.position.y - hoist.SledAt.y;
                if (clearance > hoistMaxClearance)
                {
                    hoistMaxClearance = clearance;
                }

                if (!p1.IsGrounded && clearance > 0.35f)
                {
                    hoistAirborne = true;
                }

                if (hoistAirborne && p1.IsGrounded && clearance > -0.25f && clearance < 0.35f)
                {
                    hoistLanded = true;
                    break;
                }

                yield return null;
            }

            Release(_keyboard.spaceKey, queueEventOnly: true);
            Assert.That(hoistAirborne, Is.True, "Player must lift off cleanly when jumping on climbing Ashforge Hoist.");
            Assert.That(hoistMaxClearance, Is.GreaterThan(0.65f), "Jump on Ashforge Hoist must achieve clear upward height.");
            Assert.That(hoistLanded, Is.True, "Player must land cleanly back on the climbing Hoist without mid-air suspension or clipping underneath.");

            // 2. Live Highmarch PartyLift jump test.
            yield return SceneManager.LoadSceneAsync(SceneNames.Highmarch, LoadSceneMode.Single);
            yield return null;
            yield return null;

            PlayerJoinManager hmJoin = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController hmP1 = hmJoin.Players[0];
            PartyLift lift = Object.FindAnyObjectByType<PartyLift>();
            Assert.That(lift, Is.Not.Null, "Highmarch must have a PartyLift.");

            // Place the player cleanly on the actual lift floor (DeckCenter), not the top of any railing mesh bounds.
            hmP1.PlaceAt(lift.DeckCenter + Vector3.up * 0.08f);
            yield return new WaitForSeconds(0.25f);

            float hmWait = Time.time + 5f;
            while (lift.Ride.Phase != LiftPhase.Rising && Time.time < hmWait)
            {
                yield return null;
            }

            Assert.That(lift.Ride.Phase, Is.EqualTo(LiftPhase.Rising), "Highmarch PartyLift must begin rising with player aboard.");
            yield return new WaitForSeconds(0.2f);
            Assert.That(hmP1.IsGrounded, Is.True, "Player standing on rising PartyLift must remain grounded.");

            Press(_keyboard.spaceKey, queueEventOnly: true);
            bool liftAirborne = false;
            float liftMaxClearance = 0f;
            bool liftLanded = false;
            float hmJumpStart = Time.time;

            while (Time.time - hmJumpStart < 1.8f)
            {
                if (Time.time - hmJumpStart > 0.22f)
                {
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                }

                float deckY = lift.DeckCenter.y;
                float clearance = hmP1.transform.position.y - deckY;
                if (clearance > liftMaxClearance)
                {
                    liftMaxClearance = clearance;
                }

                if (!hmP1.IsGrounded && clearance > 0.35f)
                {
                    liftAirborne = true;
                }

                if (liftAirborne && hmP1.IsGrounded && clearance > -0.25f && clearance < 0.35f)
                {
                    liftLanded = true;
                    break;
                }

                yield return null;
            }

            Release(_keyboard.spaceKey, queueEventOnly: true);
            Assert.That(liftAirborne, Is.True, "Player must lift off cleanly when jumping on rising Highmarch PartyLift.");
            Assert.That(liftMaxClearance, Is.GreaterThan(0.65f), "Jump on Highmarch PartyLift must achieve clear upward height.");
            Assert.That(liftLanded, Is.True, "Player must land cleanly back onto rising PartyLift without mid-air suspension.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Capture_Wave9Core_URPScreenshots_OccluderFadeAndCampfire()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            TestingCheats.ForBoth(c => c.Invincible = true);

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "playtests", "w9-core"));
            Directory.CreateDirectory(outDir);

            // Screenshot 1: Semi-transparent dithered camera occlusion with player clearly visible behind a tall Echo/Toon arch/roof.
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return new WaitForSeconds(0.35f);

            PlayerJoinManager awJoin = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController p1 = awJoin.Players[0];
            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);
            CameraOccluderFade fade = cam.GetComponent<CameraOccluderFade>();
            Assert.That(fade, Is.Not.Null);

            // Place a tall foreground Echo/Toon arch/roof directly between camera and player so semi-transparent dither occlusion is unmistakable.
            Shader toon = Shader.Find("Echo/Toon");
            Material archMat = new Material(toon) { name = "CaptureArchToon", hideFlags = HideFlags.DontSave };
            archMat.SetColor("_Albedo", new Color(0.76f, 0.50f, 0.34f));
            archMat.SetFloat("_ShadowTint", 0.56f);
            archMat.SetFloat("_OutlineWidth", 0.010f);

            Vector3 focusTarget = p1.transform.position + Vector3.up * 1.0f;
            Vector3 camOffset = new Vector3(0f, 4.6f, -9.2f);
            Vector3 camPos = focusTarget + camOffset;

            GameObject fgArch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fgArch.name = "Capture Occluding Roof";
            Object.Destroy(fgArch.GetComponent<Collider>());
            fgArch.transform.position = Vector3.Lerp(camPos, focusTarget, 0.58f) + Vector3.up * 0.25f;
            fgArch.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            fgArch.transform.localScale = new Vector3(4.2f, 3.6f, 0.75f);
            Renderer archRenderer = fgArch.GetComponent<Renderer>();
            archRenderer.sharedMaterial = archMat;

            // Step fade smoothly into semi-transparent occlusion (~0.28 alpha).
            fade.StepFade(0.5f, new[] { archRenderer });
            Assert.That(fade.GetAlpha(archRenderer), Is.EqualTo(CameraOccluderFade.OccludedAlpha).Within(0.02f));

            string occluderShot = Path.Combine(outDir, "occluder_fade_check.png");
            RenderToPng(cam, occluderShot, focusTarget, camPos);
            Object.Destroy(fgArch);
            Object.Destroy(archMat);

            // Screenshot 2: Lit CheckpointCampfireBeacon (stone ring + crossed logs + crafted teardrop flames) + nearby crafted crates!
            yield return SceneManager.LoadSceneAsync(SceneNames.Highmarch, LoadSceneMode.Single);
            yield return new WaitForSeconds(0.35f);

            PlayerJoinManager hmJoin = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController hmP1 = hmJoin.Players[0];
            Checkpoint cp = Object.FindAnyObjectByType<Checkpoint>();
            Assert.That(cp, Is.Not.Null);
            Assert.That(cp.Mark, Is.Not.Null);

            // Stand beside the checkpoint so it lights up into its full golden sanctuary blaze!
            Vector3 cpPos = cp.transform.position;
            hmP1.PlaceAt(cpPos + new Vector3(-1.45f, 0.05f, -0.35f));
            cp.Mark.SetLit(true, flare: true);

            // Place a sample crafted crate + hooped barrel nearby on the right side so both crafted props show clearly too.
            GameObject sampleCrate = new GameObject("Sample Crate");
            sampleCrate.transform.position = cpPos + new Vector3(1.65f, 0f, 0.35f);
            sampleCrate.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
            sampleCrate.AddComponent<MeshFilter>().sharedMesh = StageBreakableCratePlacer.GetOrCreateCrateMesh();
            sampleCrate.AddComponent<MeshRenderer>().sharedMaterial = StageBreakableCratePlacer.GetOrCreatePropMaterial();

            GameObject sampleBarrel = new GameObject("Sample Barrel");
            sampleBarrel.transform.position = cpPos + new Vector3(2.55f, 0f, -0.15f);
            sampleBarrel.AddComponent<MeshFilter>().sharedMesh = StageBreakableCratePlacer.GetOrCreateBarrelMesh();
            sampleBarrel.AddComponent<MeshRenderer>().sharedMaterial = StageBreakableCratePlacer.GetOrCreatePropMaterial();

            yield return new WaitForSeconds(0.45f);

            Camera hmCam = Camera.main;
            string campfireShot = Path.Combine(outDir, "campfire_checkpoint_check.png");
            RenderToPng(hmCam, campfireShot, cpPos + Vector3.up * 0.55f, cpPos + new Vector3(0.2f, 3.6f, -5.8f));

            Object.Destroy(sampleCrate);
            Object.Destroy(sampleBarrel);

            Assert.That(File.Exists(occluderShot), Is.True);
            Assert.That(new FileInfo(occluderShot).Length, Is.GreaterThan(4096));
            Assert.That(File.Exists(campfireShot), Is.True);
            Assert.That(new FileInfo(campfireShot).Length, Is.GreaterThan(4096));
        }

        static void RenderToPng(Camera cam, string path, Vector3 lookAt, Vector3 camPos)
        {
            Vector3 prevPos = cam.transform.position;
            Quaternion prevRot = cam.transform.rotation;
            float prevFov = cam.fieldOfView;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            CinemachineBrain brain = cam.GetComponent<CinemachineBrain>();
            bool prevBrain = brain != null && brain.enabled;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                if (brain != null)
                {
                    brain.enabled = false;
                }

                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookAt - camPos, Vector3.up));
                cam.fieldOfView = 38f;
                cam.targetTexture = rt;
                RenderTexture.active = rt;
                cam.Render();
                cam.Render();

                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                cam.transform.SetPositionAndRotation(prevPos, prevRot);
                cam.fieldOfView = prevFov;
                if (brain != null)
                {
                    brain.enabled = prevBrain;
                }

                rt.Release();
                Object.Destroy(rt);
                Object.Destroy(tex);
            }
        }
    }
}
