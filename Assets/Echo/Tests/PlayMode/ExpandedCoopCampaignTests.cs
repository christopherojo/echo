using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Echo.Audio;
using Echo.Combat;
using Echo.Echoes;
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
    /// Wave 5 Track 4: Expanded 2P co-op campaign verification (MainMenu music, all 8 campaign stages + TideLock,
    /// EchoVignette activation, Echo Flask drink + checkpoint refill without losing banked charges, cheats, zero
    /// unhandled exceptions/asserts) and batchmode-safe live gameplay screenshot capture with P1 + P2 + HUD.
    /// </summary>
    public class ExpandedCoopCampaignTests : InputTestFixture
    {
        const int CaptureWidth = 1280;
        const int CaptureHeight = 720;
        const float CaptureFov = 40f;
        const string TideLockCoveName = "TideLock Sculpted Cove";

        Keyboard _keyboard;
        Gamepad _gamepad;
        readonly List<string> _capturedErrors = new List<string>();
        bool _listeningToLogs;

        public override void Setup()
        {
            base.Setup();
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = true;
            JourneyFlasks.Clear();
            JourneyProgression.Clear();
            PartyHandoff.Clear();
            _capturedErrors.Clear();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public override void TearDown()
        {
            StopLogCapture();
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = false;
            JourneyFlasks.Clear();
            JourneyProgression.Clear();
            PartyHandoff.Clear();
            GamePause.Resume();
            base.TearDown();
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Coop2P_FullCampaign_WithCheats_Flasks_AndVignettes_ZeroErrors()
        {
            EnsureDevices();
            StartLogCapture();

            try
            {
                // 1. MainMenu music check.
                yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
                yield return WaitFrames(4);

                MusicRig musicRig = Object.FindAnyObjectByType<MusicRig>();
                Assert.That(musicRig, Is.Not.Null, "MainMenu: MusicRig must be present.");
                Assert.That(musicRig.enabled && musicRig.gameObject.activeInHierarchy, Is.True, "MainMenu: MusicRig must be active.");
                Assert.That(musicRig.State.ToTrack, Is.EqualTo(MusicTrack.Menu), "MainMenu: MusicRig must target MusicTrack.Menu.");

                bool hasTitleClip = false;
                foreach (AudioSource source in musicRig.GetComponents<AudioSource>())
                {
                    if (source != null && source.clip != null && source.clip.name == "Music_Title")
                    {
                        hasTitleClip = true;
                        break;
                    }
                }
                Assert.That(hasTitleClip, Is.True, "MainMenu: MusicRig should hold the Music_Title AudioClip.");

                // 2. Enable cheats (leave AutoFullHeal false so Echo Flask healing is directly verifiable).
                TestingCheats.Invincible = true;
                TestingCheats.AutoFullHeal = false;
                TestingCheats.NoCooldown = true;
                TestingCheats.DamageDealtMultiplier = 10f;

                // All 10 campaign stages + TideLock (11 gameplay scenes total).
                Assert.That(LevelsPanel.Stages.Count, Is.EqualTo(10), "Expected all 10 campaign stages in LevelsPanel.Stages.");
                var scenesToVerify = new List<(string Title, string Scene)>(LevelsPanel.Stages.Count + 1);
                foreach (LevelEntry stage in LevelsPanel.Stages)
                {
                    scenesToVerify.Add((stage.Title, stage.Scene));
                }
                scenesToVerify.Add(("TideLock", SceneNames.TideLock));

                bool verifiedVignetteAndFlask = false;
                bool verifiedTideLockCove = false;

                foreach ((string title, string sceneName) in scenesToVerify)
                {
                    yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                    yield return WaitFrames(3);

                    PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                    Assert.That(manager, Is.Not.Null, $"{title}: PlayerJoinManager must be present.");
                    Assert.That(manager.GetComponent<CoopTetherVfx>(), Is.Not.Null, $"{title}: CoopTetherVfx must be attached.");
                    Assert.That(manager.GetComponent<EchoSynergyVfx>(), Is.Not.Null, $"{title}: EchoSynergyVfx must be attached.");
                    Assert.That(manager.Players.Count, Is.EqualTo(1), $"{title}: Player 1 should spawn on load.");

                    PlayerController p1 = manager.Players[0];
                    yield return WaitForGrounded(p1, 2.0f);
                    Assert.That(p1.IsDead, Is.False, $"{title}: Player 1 must be alive.");
                    Assert.That(p1.IsGrounded, Is.True, $"{title}: Player 1 must be grounded.");

                    // Join Player 2 using real Gamepad Start hold (matching CoopSessionTests / ProgressionPlayTests).
                    yield return HoldStartToJoin();
                    Assert.That(manager.Players.Count, Is.EqualTo(2), $"{title}: Player 2 must join via Gamepad Start hold.");

                    PlayerController p2 = manager.Players[1];
                    yield return WaitForGrounded(p2, 2.0f);
                    Assert.That(p1.IsDead, Is.False, $"{title}: Player 1 must stay alive after P2 join.");
                    Assert.That(p2.IsDead, Is.False, $"{title}: Player 2 must be alive.");
                    Assert.That(p2.IsGrounded, Is.True, $"{title}: Player 2 must be grounded.");

                    // Re-check VFX presence after P2 joins.
                    Assert.That(Object.FindAnyObjectByType<CoopTetherVfx>(), Is.Not.Null, $"{title}: CoopTetherVfx active in 2P.");
                    Assert.That(Object.FindAnyObjectByType<EchoSynergyVfx>(), Is.Not.Null, $"{title}: EchoSynergyVfx active in 2P.");

                    // Invincibility & NoCooldown sanity check on every scene.
                    float hpBefore = p1.Life.Health.Current;
                    p1.ReceiveHit(new IncomingHit(999f, Vector3.back, 5f));
                    yield return null;
                    Assert.That(p1.Life.Health.Current, Is.EqualTo(hpBefore), $"{title}: Invincible must block lethal damage.");

                    if (p1.TryGetComponent(out EchoCaster caster))
                    {
                        Assert.That(caster.Charges.Ready, Is.EqualTo(caster.Charges.Max), $"{title}: NoCooldown keeps echo charges full.");
                    }

                    Assert.That(TestingCheats.DamageDealtMultiplier, Is.EqualTo(10f), $"{title}: 10x damage multiplier remains set.");

                    if (sceneName == SceneNames.Awakening)
                    {
                        // 3. EchoVignette activation (Plaza Crown Vignette at (0, 0.1, 0), radius 7.5 m covers spawn).
                        EchoVignette[] vignettes = Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None);
                        Assert.That(vignettes.Length, Is.GreaterThan(0), "Awakening must contain at least one EchoVignette.");

                        EchoVignette activatedVignette = null;
                        float vignetteDeadline = Time.realtimeSinceStartup + 2.0f;
                        while (activatedVignette == null && Time.realtimeSinceStartup < vignetteDeadline)
                        {
                            foreach (EchoVignette v in vignettes)
                            {
                                if (v != null && v.IsActivated)
                                {
                                    activatedVignette = v;
                                    break;
                                }
                            }
                            if (activatedVignette == null)
                            {
                                yield return null;
                            }
                        }

                        Assert.That(activatedVignette, Is.Not.Null, "Awakening EchoVignette should activate when P1/P2 stand near it.");
                        Assert.That(activatedVignette.IsActivated, Is.True, "EchoVignette.IsActivated must be true.");

                        // 4. End-to-end Echo Flask drink + checkpoint refill without dropping banked charges.
                        yield return VerifyEchoFlaskEndToEnd(p1);
                        verifiedVignetteAndFlask = true;
                    }
                    else if (sceneName == SceneNames.TideLock)
                    {
                        GameObject cove = GameObject.Find(TideLockCoveName);
                        Assert.That(cove, Is.Not.Null, $"TideLock must contain '{TideLockCoveName}'.");
                        Assert.That(cove.activeInHierarchy, Is.True, $"'{TideLockCoveName}' must be active in hierarchy.");
                        verifiedTideLockCove = true;
                    }
                }

                Assert.That(verifiedVignetteAndFlask, Is.True, "Awakening EchoVignette & Echo Flask checks must have run.");
                Assert.That(verifiedTideLockCove, Is.True, "TideLock sculpted cove check must have run.");
                Assert.That(_capturedErrors, Is.Empty,
                    $"Unexpected exceptions/asserts across MainMenu + 9 scenes:\n{string.Join("\n---\n", _capturedErrors)}");
            }
            finally
            {
                StopLogCapture();
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Capture_LiveGameplayScreenshots_WithCharactersAndHud()
        {
            EnsureDevices();
            TestingCheats.Invincible = true;
            TestingCheats.AutoFullHeal = false;
            TestingCheats.NoCooldown = true;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "playtests", "gameplay-live"));
            Directory.CreateDirectory(outDir);

            // 1. Awakening Plaza (P1 + P2 + active EchoVignette silhouette).
            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return WaitFrames(3);
            PlayerJoinManager awakeningManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(awakeningManager, Is.Not.Null);
            yield return HoldStartToJoin();
            Assert.That(awakeningManager.Players.Count, Is.EqualTo(2));

            TeleportOnGround(awakeningManager.Players[0], -1.9f, -1.6f, expectedY: 0f, yaw: 28f);
            TeleportOnGround(awakeningManager.Players[1], 2.0f, -1.3f, expectedY: 0f, yaw: -28f);
            yield return WaitForAwakeningPlazaVignette(0.22f, 4.5f);
            string shot1 = Path.Combine(outDir, "01_awakening_plaza_live.png");
            RenderLiveShotToPng(shot1, new Vector3(0f, 1.0f, 0.3f), new Vector3(0f, 9.2f, -14.8f));

            // 2. Awakening Mill Court (P1 + P2 facing Mill Hare + Boss Bar).
            TeleportOnGround(awakeningManager.Players[0], 11.2f, 202.0f, expectedY: 0f, yaw: 12f);
            TeleportOnGround(awakeningManager.Players[1], 14.8f, 202.0f, expectedY: 0f, yaw: -12f);
            yield return new WaitForSeconds(1.1f);
            string shot2 = Path.Combine(outDir, "02_awakening_mill_live.png");
            RenderLiveShotToPng(shot2, new Vector3(13f, 1.2f, 206.8f), new Vector3(0f, 9.6f, -16.8f));

            // 3. War Front sculpted battlefield (P1 + P2).
            yield return SceneManager.LoadSceneAsync(SceneNames.WarFront, LoadSceneMode.Single);
            yield return WaitFrames(3);
            PlayerJoinManager warFrontManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(warFrontManager, Is.Not.Null);
            yield return HoldStartToJoin();
            Assert.That(warFrontManager.Players.Count, Is.EqualTo(2));

            Vector3 wf1 = GroundPoint(11.2f, 238.4f, expectedY: 0f);
            Vector3 wf2 = GroundPoint(14.8f, 239.0f, expectedY: 0f);
            TeleportExact(warFrontManager.Players[0], wf1, yaw: 10f);
            TeleportExact(warFrontManager.Players[1], wf2, yaw: -10f);
            yield return new WaitForSeconds(0.45f);
            float wfY = (wf1.y + wf2.y) * 0.5f;
            string shot3 = Path.Combine(outDir, "03_warfront_battlefield_live.png");
            RenderLiveShotToPng(shot3, new Vector3(13f, wfY + 1.0f, 240.0f), new Vector3(0f, 10.6f, -17.5f));

            // 4. TideLock sculpted coastal cove (P1 + P2 by Echo Spring & Twin Bells).
            yield return SceneManager.LoadSceneAsync(SceneNames.TideLock, LoadSceneMode.Single);
            yield return WaitFrames(3);
            Assert.That(GameObject.Find(TideLockCoveName), Is.Not.Null, $"Expected '{TideLockCoveName}' in TideLock scene.");
            PlayerJoinManager tideManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(tideManager, Is.Not.Null);
            yield return HoldStartToJoin();
            Assert.That(tideManager.Players.Count, Is.EqualTo(2));

            TeleportOnGround(tideManager.Players[0], 9.5f, 345.4f, expectedY: 0f, yaw: 18f);
            TeleportOnGround(tideManager.Players[1], 14.5f, 345.4f, expectedY: 0f, yaw: -18f);
            yield return new WaitForSeconds(0.45f);
            string shot4 = Path.Combine(outDir, "04_tidelock_cove_live.png");
            RenderLiveShotToPng(shot4, new Vector3(12f, 1.1f, 347.8f), new Vector3(0f, 10.2f, -17.8f));

            // 5. Ashforge customs terrace (P1 + P2 at safe spawn landing).
            yield return SceneManager.LoadSceneAsync(SceneNames.Ashforge, LoadSceneMode.Single);
            yield return WaitFrames(3);
            PlayerJoinManager ashManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(ashManager, Is.Not.Null);
            yield return HoldStartToJoin();
            Assert.That(ashManager.Players.Count, Is.EqualTo(2));
            yield return new WaitForSeconds(0.55f);

            Vector3 ashMid = (ashManager.Players[0].transform.position + ashManager.Players[1].transform.position) * 0.5f;
            string shot5 = Path.Combine(outDir, "05_ashforge_live.png");
            RenderLiveShotToPng(shot5, ashMid + new Vector3(0f, 1.0f, 1.5f), new Vector3(0f, 10.6f, -17.6f));

            // 6. Greenwood log court (P1 + P2 using GreenwoodCapture's verified coordinates).
            yield return SceneManager.LoadSceneAsync(SceneNames.Greenwood, LoadSceneMode.Single);
            yield return WaitFrames(3);
            PlayerJoinManager greenManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(greenManager, Is.Not.Null);
            yield return HoldStartToJoin();
            Assert.That(greenManager.Players.Count, Is.EqualTo(2));

            Vector3 gw1 = GroundPoint(-2f, 21f, expectedY: null);
            Vector3 gw2 = GroundPoint(3f, 22.5f, expectedY: null);
            TeleportExact(greenManager.Players[0], gw1, yaw: 14f);
            TeleportExact(greenManager.Players[1], gw2, yaw: -14f);
            yield return new WaitForSeconds(0.55f);
            float gwY = (gw1.y + gw2.y) * 0.5f;
            string shot6 = Path.Combine(outDir, "06_greenwood_live.png");
            RenderLiveShotToPng(shot6, new Vector3(0.5f, gwY + 1.0f, 22.0f), new Vector3(0f, 10.5f, -17.5f));

            foreach (string path in new[] { shot1, shot2, shot3, shot4, shot5, shot6 })
            {
                Assert.That(File.Exists(path), Is.True, $"Missing captured screenshot: {path}");
                Assert.That(new FileInfo(path).Length, Is.GreaterThan(4096), $"Screenshot looks empty/corrupt: {path}");
            }
        }

        IEnumerator VerifyEchoFlaskEndToEnd(PlayerController p1)
        {
            Assert.That(p1.Flask, Is.Not.Null, "Player 1 must have an EchoFlaskState.");
            Assert.That(p1.Flask.Charges, Is.GreaterThanOrEqualTo(1), "Player 1 must start with at least 1 Echo Flask charge.");
            yield return WaitForGrounded(p1, 1.5f);

            int chargesBefore = p1.Flask.Charges;
            bool prevInvincible = TestingCheats.Invincible;
            bool prevAutoHeal = TestingCheats.AutoFullHeal;
            TestingCheats.Invincible = false;
            TestingCheats.AutoFullHeal = false;

            try
            {
                float hpBeforeHit = p1.Life.Health.Current;
                p1.ReceiveHit(new IncomingHit(40f, Vector3.back, 0f));
                yield return WaitFrames(2);
                yield return new WaitForSeconds(0.15f);

                float hpAfterHit = p1.Life.Health.Current;
                Assert.That(hpAfterHit, Is.LessThan(hpBeforeHit), "Disabling Invincible must let 40 damage hurt P1.");
                Assert.That(p1.IsGrounded, Is.True, "P1 must be grounded before sipping Echo Flask.");
                Assert.That(p1.IsStunned, Is.False, "P1 must not be stunned when sipping Echo Flask.");

                Press(_keyboard.qKey, queueEventOnly: true);
                yield return WaitFrames(2);
                Release(_keyboard.qKey, queueEventOnly: true);

                // Wait past HealAtTime (0.42 s), with a small grace window if a single batchmode frame ran slow.
                yield return new WaitForSeconds(0.55f);
                float healDeadline = Time.realtimeSinceStartup + 0.6f;
                while (p1.IsDrinkingFlask && p1.Flask.Charges == chargesBefore && Time.realtimeSinceStartup < healDeadline)
                {
                    yield return null;
                }

                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore - 1), "Drinking Echo Flask via Q must decrement Charges by 1.");
                Assert.That(p1.Life.Health.Current, Is.GreaterThan(hpAfterHit), "Drinking Echo Flask via Q must heal P1.");

                // Let the sip animation finish cleanly.
                float finishDeadline = Time.realtimeSinceStartup + 1.0f;
                while (p1.IsDrinkingFlask && Time.realtimeSinceStartup < finishDeadline)
                {
                    yield return null;
                }

                // Checkpoint refill brings depleted charges back to CheckpointRefillTo.
                if (p1.Flask.Charges < p1.Flask.CheckpointRefillTo)
                {
                    bool refilled = p1.TryRefillFlaskAtCheckpoint();
                    Assert.That(refilled, Is.True, "TryRefillFlaskAtCheckpoint must restore depleted flask charges.");
                    Assert.That(p1.Flask.Charges, Is.EqualTo(p1.Flask.CheckpointRefillTo),
                        "TryRefillFlaskAtCheckpoint must restore charges to CheckpointRefillTo.");
                }

                // Banked charges above CheckpointRefillTo must never be dropped by a checkpoint refill.
                bool added = p1.AddFlaskCharge(2);
                Assert.That(added, Is.True, "AddFlaskCharge(2) should bank charges above CheckpointRefillTo.");
                int bankedCharges = p1.Flask.Charges;
                Assert.That(bankedCharges, Is.GreaterThan(p1.Flask.CheckpointRefillTo),
                    "Banked charge count should exceed CheckpointRefillTo before verifying non-destructive refill.");

                bool refilledOverBanked = p1.TryRefillFlaskAtCheckpoint();
                Assert.That(refilledOverBanked, Is.False, "TryRefillFlaskAtCheckpoint must return false when already at/above refill target.");
                Assert.That(p1.Flask.Charges, Is.EqualTo(bankedCharges),
                    "TryRefillFlaskAtCheckpoint must never drop banked charges above CheckpointRefillTo.");
            }
            finally
            {
                TestingCheats.Invincible = prevInvincible;
                TestingCheats.AutoFullHeal = prevAutoHeal;
            }
        }

        void EnsureDevices()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        void StartLogCapture()
        {
            if (_listeningToLogs)
            {
                return;
            }

            _listeningToLogs = true;
            Application.logMessageReceived += OnLogMessage;
        }

        void StopLogCapture()
        {
            if (!_listeningToLogs)
            {
                return;
            }

            Application.logMessageReceived -= OnLogMessage;
            _listeningToLogs = false;
        }

        void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert)
            {
                _capturedErrors.Add($"[{SceneManager.GetActiveScene().name}] {type}: {condition}\n{stackTrace}");
            }
        }

        IEnumerator HoldStartToJoin()
        {
            PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            for (int attempt = 0; attempt < 3 && (manager == null || manager.Players.Count < 2); attempt++)
            {
                GamePause.Resume();
                Release(_gamepad.startButton);
                yield return WaitFrames(2);

                Press(_gamepad.startButton);
                float deadline = Time.realtimeSinceStartup + 1.4f;
                while ((manager == null || manager.Players.Count < 2) && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Release(_gamepad.startButton);
                yield return WaitFrames(2);
                if (manager == null)
                {
                    manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                }
            }
        }

        static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        static IEnumerator WaitForGrounded(PlayerController player, float maxSeconds)
        {
            yield return new WaitForSeconds(0.25f);
            float deadline = Time.realtimeSinceStartup + maxSeconds;
            while (player != null && !player.IsGrounded && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        static IEnumerator WaitForAwakeningPlazaVignette(float minProgress, float maxSeconds)
        {
            EchoVignette plazaVignette = null;
            foreach (EchoVignette v in Object.FindObjectsByType<EchoVignette>(FindObjectsSortMode.None))
            {
                if (v != null && v.Kind == EchoVignette.VignetteKind.ShatteredCrown)
                {
                    plazaVignette = v;
                    break;
                }
            }

            if (plazaVignette == null)
            {
                yield return new WaitForSeconds(1.2f);
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + maxSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (plazaVignette.IsActivated && plazaVignette.Progress >= minProgress)
                {
                    break;
                }

                yield return null;
            }
        }

        static Vector3 GroundPoint(float x, float z, float? expectedY)
        {
            float castTop = expectedY.HasValue ? expectedY.Value + 18f : 45f;
            float castDistance = expectedY.HasValue ? 36f : 90f;
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, castTop, z), Vector3.down, castDistance, ~0, QueryTriggerInteraction.Ignore);

            bool found = false;
            Vector3 best = new Vector3(x, expectedY ?? 0f, z);
            float bestScore = float.MaxValue;

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.normal.y < 0.65f)
                {
                    continue;
                }

                if (hit.collider.GetComponentInParent<PlayerController>() != null)
                {
                    continue;
                }

                float score = expectedY.HasValue ? Mathf.Abs(hit.point.y - expectedY.Value) : -hit.point.y;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = hit.point;
                    found = true;
                }
            }

            return found ? best : new Vector3(x, expectedY ?? 0f, z);
        }

        static void TeleportOnGround(PlayerController player, float x, float z, float? expectedY, float yaw)
        {
            TeleportExact(player, GroundPoint(x, z, expectedY), yaw);
        }

        static void TeleportExact(PlayerController player, Vector3 position, float yaw)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }

            player.transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            if (cc != null)
            {
                cc.enabled = true;
            }

            Physics.SyncTransforms();
        }

        static void RenderLiveShotToPng(string path, Vector3 target, Vector3 cameraOffset)
        {
            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null, $"Camera.main missing when capturing {path}.");

            Vector3 prevPos = cam.transform.position;
            Quaternion prevRot = cam.transform.rotation;
            float prevFov = cam.fieldOfView;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            CinemachineBrain brain = cam.GetComponent<CinemachineBrain>();
            bool prevBrainEnabled = brain != null && brain.enabled;

            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var canvasBackups = new List<(Canvas Canvas, RenderMode Mode, Camera WorldCam, float PlaneDistance)>(canvases.Length);
            foreach (Canvas canvas in canvases)
            {
                if (canvas != null && canvas.isActiveAndEnabled && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvasBackups.Add((canvas, canvas.renderMode, canvas.worldCamera, canvas.planeDistance));
                }
            }

            var rt = new RenderTexture(CaptureWidth, CaptureHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);

            try
            {
                if (brain != null)
                {
                    brain.enabled = false;
                }

                Vector3 camPos = target + cameraOffset;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(target - camPos, Vector3.up));
                cam.fieldOfView = CaptureFov;

                float planeDist = Mathf.Max(cam.nearClipPlane + 0.5f, 1.0f);
                foreach ((Canvas canvas, RenderMode _, Camera _, float _) in canvasBackups)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = planeDist;
                }
                Canvas.ForceUpdateCanvases();

                cam.targetTexture = rt;
                RenderTexture.active = rt;
                // Warm up one render pass so batchmode URP outputs initialized framebuffers with full shadows/lighting.
                cam.Render();
                cam.Render();

                tex.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                cam.transform.SetPositionAndRotation(prevPos, prevRot);
                cam.fieldOfView = prevFov;

                foreach ((Canvas canvas, RenderMode mode, Camera worldCam, float planeDistance) in canvasBackups)
                {
                    if (canvas != null)
                    {
                        canvas.renderMode = mode;
                        canvas.worldCamera = worldCam;
                        canvas.planeDistance = planeDistance;
                    }
                }

                if (brain != null)
                {
                    brain.enabled = prevBrainEnabled;
                }

                rt.Release();
                Object.Destroy(rt);
                Object.Destroy(tex);
            }
        }
    }
}
