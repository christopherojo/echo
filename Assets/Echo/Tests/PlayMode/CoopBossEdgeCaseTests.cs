using System.Collections;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using Echo.Vfx;
using Echo.World;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Wave 6 Track 4: Deep 2P co-op boss fight and edge-case QA PlayMode suite.
    /// Covers downed partner revive ring/indicator + recovery, Echo Flask stagger interruption preserving charges
    /// followed by clean healing, GamePause/PauseMenu + BossVictoryOverlay slow-mo timeScale restoration across
    /// pause/resume/scene reload, and TideLock mid-stage P2 leave/rejoin keeping camera target group and input valid.
    /// </summary>
    public class CoopBossEdgeCaseTests : InputTestFixture
    {
        Keyboard _keyboard;
        Gamepad _gamepad;
        GameSettings _savedSettings;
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

            _savedSettings = SettingsService.Current.Clone();
            GameSettings fresh = _savedSettings.Clone();
            fresh.AutoReturnOnDown = false;
            SettingsService.Set(fresh);

            _capturedErrors.Clear();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            GamePause.Resume();
            Time.timeScale = 1f;
        }

        public override void TearDown()
        {
            StopLogCapture();
            TestingCheats.Reset();
            JourneySave.DisableDiskIO = false;
            JourneyFlasks.Clear();
            JourneyProgression.Clear();
            PartyHandoff.Clear();
            SettingsService.Set(_savedSettings);
            GamePause.Resume();
            Time.timeScale = 1f;
            base.TearDown();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Coop2P_DownedPlayer_TriggersReviveRing_AndCanBeRevivedSafely()
        {
            EnsureDevices();
            StartLogCapture();

            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
                yield return WaitFrames(4);

                PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                Assert.That(manager, Is.Not.Null, "Awakening must contain a PlayerJoinManager.");

                yield return HoldStartToJoin();
                Assert.That(manager.Players.Count, Is.EqualTo(2), "Player 2 must join via Gamepad Start hold.");

                TestingCheats.ForBoth(c => c.Invincible = false);
                TestingCheats.ForBoth(c => c.AutoFullHeal = false);

                PlayerController p1 = manager.Players[0];
                PlayerController p2 = manager.Players[1];

                // Open safe Awakening plaza ground, initially spaced well beyond ReviveRadius (2.4 m).
                Vector3 p2Spot = GroundPoint(4.0f, -2.0f, expectedY: 0f);
                Vector3 p1FarSpot = GroundPoint(-2.5f, -2.0f, expectedY: 0f);
                TeleportExact(p1, p1FarSpot);
                TeleportExact(p2, p2Spot);
                yield return WaitForGrounded(p1, 2.0f);
                yield return WaitForGrounded(p2, 2.0f);

                Assert.That(p1.IsDead, Is.False);
                Assert.That(p2.IsDead, Is.False);

                // Down P2 with lethal damage while P1 stays alive far away.
                p2.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
                yield return WaitFrames(3);

                Assert.That(p2.IsDead, Is.True, "P2 must be dead after lethal hit.");
                Assert.That(p2.IsDowned, Is.True, "P2 must enter co-op downed state waiting for P1.");
                Assert.That(p2.Life.WaitingForPartner, Is.True, "P2 must wait for partner with AutoReturnOnDown disabled.");

                ReviveRingVfx ring = p2.GetComponent<ReviveRingVfx>();
                Assert.That(ring, Is.Not.Null, "Downed P2 must have ReviveRingVfx attached.");
                LineRenderer outerGuide = FindChildLineRenderer(p2.transform, "Revive Ring VFX/Outer Guide");
                Assert.That(outerGuide, Is.Not.Null, "ReviveRingVfx must create 'Outer Guide' LineRenderer.");
                Assert.That(outerGuide.enabled, Is.True, "Outer guide revive ring must be visible while P2 is downed.");

                ReviveIndicator indicator = p2.GetComponent<ReviveIndicator>();
                Assert.That(indicator, Is.Not.Null, "Downed P2 must have ReviveIndicator attached.");
                Transform indicatorRoot = p2.transform.Find("Revive Indicator");
                Assert.That(indicatorRoot, Is.Not.Null, "ReviveIndicator must create 'Revive Indicator' root.");
                Assert.That(indicatorRoot.gameObject.activeSelf, Is.True, "Revive prompt indicator must be active while downed.");

                // While far away, revive progress stays at zero.
                yield return new WaitForSeconds(0.3f);
                Assert.That(p2.IsDead, Is.True);
                Assert.That(p2.Life.ReviveProgress, Is.EqualTo(0f), "Revive progress must not advance while P1 is out of range.");

                // Move P1 beside downed P2 (within 1.1 m < 2.4 m ReviveRadius) to trigger proximity revive.
                Vector3 besideP2 = GroundPoint(p2Spot.x - 1.1f, p2Spot.z, expectedY: p2Spot.y);
                TeleportExact(p1, besideP2);
                yield return WaitFrames(2);

                float midDeadline = Time.realtimeSinceStartup + 2.0f;
                while (p2.IsDead && (!p2.Life.IsBeingRevived || p2.Life.ReviveProgress < 0.25f) && Time.realtimeSinceStartup < midDeadline)
                {
                    yield return null;
                }

                Assert.That(p2.IsDead, Is.True, "P2 should still be reviving mid-way through the 2 s window.");
                Assert.That(p2.Life.IsBeingRevived, Is.True, "P2 must report IsBeingRevived when P1 stands inside ReviveRadius.");
                Assert.That(p2.Life.ReviveProgress, Is.GreaterThanOrEqualTo(0.25f));

                LineRenderer progressArc = FindChildLineRenderer(p2.transform, "Revive Ring VFX/Progress Arc");
                Assert.That(progressArc, Is.Not.Null, "ReviveRingVfx must create 'Progress Arc' LineRenderer.");
                Assert.That(progressArc.enabled, Is.True, "Progress arc must be enabled while revive progresses.");

                PlayerHealthBars bars = Object.FindAnyObjectByType<PlayerHealthBars>();
                Assert.That(bars, Is.Not.Null);
                Assert.That(bars.ShownFraction(1), Is.GreaterThan(0.2f), "HUD health bar must reflect active revive progress.");

                // Hold beside P2 until revival completes cleanly.
                float reviveDeadline = Time.realtimeSinceStartup + 3.5f;
                while (p2.IsDead && Time.realtimeSinceStartup < reviveDeadline)
                {
                    yield return null;
                }

                Assert.That(p2.IsDead, Is.False, "P2 must revive cleanly after P1 stays inside ReviveRadius.");
                Assert.That(p2.IsDowned, Is.False, "Revived P2 must clear downed state.");
                Assert.That(p2.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.02f), "The first help gives a half (N219).");
                Assert.That(p2.GetComponent<CharacterController>().enabled, Is.True, "Revived P2 must re-enable CharacterController.");

                yield return WaitFrames(2);
                Assert.That(outerGuide.enabled, Is.False, "Outer guide revive ring must hide after revival.");
                Assert.That(indicatorRoot.gameObject.activeSelf, Is.False, "Revive indicator must hide after revival.");

                yield return WaitForGrounded(p2, 2.0f);
                Assert.That(p2.IsGrounded, Is.True, "Revived P2 must stand grounded on open plaza.");

                Assert.That(manager.Stats.For(0).PartnersHelpedUp, Is.GreaterThanOrEqualTo(1), "P1 revive tally must increment.");
                Assert.That(_capturedErrors, Is.Empty,
                    $"Unexpected exceptions/asserts in downed/revive test:\n{string.Join("\n---\n", _capturedErrors)}");
            }
            finally
            {
                StopLogCapture();
            }
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Coop2P_EchoFlask_InterruptedByStagger_PreservesCharge_AndUninterruptedHeals()
        {
            EnsureDevices();
            StartLogCapture();

            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
                yield return WaitFrames(4);

                PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                Assert.That(manager, Is.Not.Null, "Awakening must contain a PlayerJoinManager.");

                yield return HoldStartToJoin();
                Assert.That(manager.Players.Count, Is.EqualTo(2), "Player 2 must join via Gamepad Start hold.");

                TestingCheats.ForBoth(c => c.Invincible = false);
                TestingCheats.ForBoth(c => c.AutoFullHeal = false);

                PlayerController p1 = manager.Players[0];
                PlayerController p2 = manager.Players[1];

                TeleportExact(p1, GroundPoint(-1.8f, -1.6f, expectedY: 0f));
                TeleportExact(p2, GroundPoint(2.2f, -1.6f, expectedY: 0f));
                yield return WaitForGrounded(p1, 2.0f);
                yield return WaitForGrounded(p2, 2.0f);

                Assert.That(p1.Flask, Is.Not.Null, "P1 must have an EchoFlaskState.");
                Assert.That(p1.Flask.Charges, Is.GreaterThanOrEqualTo(1), "P1 must start with at least 1 Echo Flask charge.");

                int chargesBefore = p1.Flask.Charges;
                float hpStart = p1.Life.Health.Current;

                // Hurt P1 by 45 HP without staggering.
                p1.ReceiveHit(new IncomingHit(45f, Vector3.back, 0f));
                yield return WaitFrames(2);
                yield return WaitForGrounded(p1, 1.5f);

                float hpAfterInitialHit = p1.Life.Health.Current;
                Assert.That(hpAfterInitialHit, Is.EqualTo(hpStart - 45f).Within(0.1f), "45 HP hit must reduce P1 health cleanly.");
                Assert.That(p1.IsStunned, Is.False);

                // 1. Releasing Q early before 1.5 s cancels cleanly without losing a charge.
                Press(_keyboard.qKey, queueEventOnly: true);
                yield return WaitFrames(2);

                float earlyDeadline = Time.realtimeSinceStartup + 0.35f;
                while (!p1.IsDrinkingFlask && Time.realtimeSinceStartup < earlyDeadline)
                {
                    yield return null;
                }

                Assert.That(p1.IsDrinkingFlask, Is.True, "Holding Q while hurt and grounded must start channeling Echo Flask.");
                LineRenderer flaskRingGuide = FindChildLineRenderer(p1.transform, "Flask Channel Ring VFX/Outer Guide");
                Assert.That(flaskRingGuide, Is.Not.Null, "Player must have FlaskChannelRingVfx attached.");
                Assert.That(flaskRingGuide.enabled, Is.True, "World-space channel ring must be visible while holding Q.");

                yield return new WaitForSeconds(0.35f);
                Release(_keyboard.qKey, queueEventOnly: true);
                yield return WaitFrames(2);

                Assert.That(p1.IsDrinkingFlask, Is.False, "Releasing Q early must cancel the 1.5 s flask channel.");
                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore), "Releasing Q early must preserve the flask charge.");
                Assert.That(flaskRingGuide.enabled, Is.False, "Channel ring must hide when hold is cancelled.");

                // 2. Start holding Q again, then stagger mid-channel -> interrupts cleanly without consuming a charge.
                Press(_keyboard.qKey, queueEventOnly: true);
                yield return WaitFrames(2);

                float drinkStartDeadline = Time.realtimeSinceStartup + 0.35f;
                while (!p1.IsDrinkingFlask && Time.realtimeSinceStartup < drinkStartDeadline)
                {
                    yield return null;
                }

                Assert.That(p1.IsDrinkingFlask, Is.True, "Holding Q while hurt and grounded must start drinking Echo Flask.");
                Assert.That(p1.Flask.DrinkElapsed, Is.LessThan(p1.Flask.HealAtTime), "Interrupt must land before HealAtTime (1.5 s).");
                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore), "Starting a sip must not consume a charge yet.");

                // Apply a staggering hit (drags: true guarantees HitResult.Staggered even outside attack frames).
                p1.ReceiveHit(new IncomingHit(5f, Vector3.back, 2f, drags: true));
                yield return WaitFrames(1);
                Release(_keyboard.qKey, queueEventOnly: true);

                Assert.That(p1.IsDrinkingFlask, Is.False, "Staggering hit must interrupt active Echo Flask sip cleanly.");
                Assert.That(p1.IsStunned, Is.True, "Staggering hit must stun P1.");
                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore), "Interrupted sip before HealAtTime must preserve flask charge.");

                // Wait past stagger duration to confirm charge stays preserved and control returns.
                yield return new WaitForSeconds(0.55f);
                float recoverDeadline = Time.realtimeSinceStartup + 1.0f;
                while (p1.IsStunned && Time.realtimeSinceStartup < recoverDeadline)
                {
                    yield return null;
                }

                Assert.That(p1.IsStunned, Is.False, "P1 must recover from stagger cleanly.");
                Assert.That(p1.IsDrinkingFlask, Is.False, "Interrupted flask sip must stay cancelled.");
                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore), "Flask charge must remain untouched after stagger cancel.");

                // Confirm player regained movement control.
                float xBeforeMove = p1.transform.position.x;
                yield return HoldKey(_keyboard.dKey, 0.3f);
                Assert.That(Mathf.Abs(p1.transform.position.x - xBeforeMove), Is.GreaterThan(0.25f),
                    "P1 must regain responsive movement control after interrupted flask stagger.");

                yield return WaitForGrounded(p1, 1.5f);
                float hpBeforeCleanSip = p1.Life.Health.Current;
                Assert.That(hpBeforeCleanSip, Is.LessThan(p1.Life.Health.Max - 1f), "P1 must still be wounded before clean sip.");

                // 3. Hold Q continuously for the full 1.5 s channel (while able to walk slowly) -> consumes 1 charge and heals!
                Press(_keyboard.qKey, queueEventOnly: true);
                float healDeadline = Time.realtimeSinceStartup + 2.4f;
                while (p1.Flask.Charges == chargesBefore && Time.realtimeSinceStartup < healDeadline)
                {
                    yield return null;
                }

                Release(_keyboard.qKey, queueEventOnly: true);
                yield return WaitFrames(2);

                Assert.That(p1.Flask.Charges, Is.EqualTo(chargesBefore - 1), "Uninterrupted 1.5 s Echo Flask hold must decrement Charges by 1.");
                Assert.That(p1.Life.Health.Current, Is.GreaterThan(hpBeforeCleanSip), "Uninterrupted 1.5 s Echo Flask hold must increase P1 HP.");

                float finishDeadline = Time.realtimeSinceStartup + 0.5f;
                while (p1.IsDrinkingFlask && Time.realtimeSinceStartup < finishDeadline)
                {
                    yield return null;
                }

                Assert.That(p1.IsDrinkingFlask, Is.False, "Echo Flask sip must finish cleanly.");
                Assert.That(_capturedErrors, Is.Empty,
                    $"Unexpected exceptions/asserts in Echo Flask test:\n{string.Join("\n---\n", _capturedErrors)}");
            }
            finally
            {
                StopLogCapture();
            }
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator PauseAndUnpause_DuringCombat_AndTimeScaleSlowMo_RestoresTimeScaleToOne()
        {
            EnsureDevices();
            StartLogCapture();

            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
                yield return WaitFrames(4);

                PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                Assert.That(manager, Is.Not.Null, "Awakening must contain a PlayerJoinManager.");

                yield return HoldStartToJoin();
                Assert.That(manager.Players.Count, Is.EqualTo(2), "Player 2 must join via Gamepad Start hold.");
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f));

                // 1. Direct GamePause pause/resume cycle.
                GamePause.Pause();
                yield return WaitFrames(2);
                Assert.That(GamePause.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f), "GamePause.Pause() must set Time.timeScale to 0.");

                GamePause.Resume();
                yield return WaitFrames(2);
                Assert.That(GamePause.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f), "GamePause.Resume() must restore Time.timeScale to 1.");

                PauseMenu pauseMenu = Object.FindAnyObjectByType<PauseMenu>();
                Assert.That(pauseMenu, Is.Not.Null, "Awakening must contain a PauseMenu.");
                pauseMenu.Open();
                yield return WaitFrames(2);
                Assert.That(pauseMenu.IsOpen, Is.True);
                Assert.That(GamePause.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f), "PauseMenu.Open() must pause time to 0.");

                pauseMenu.Close();
                yield return WaitFrames(2);
                Assert.That(pauseMenu.IsOpen, Is.False);
                Assert.That(GamePause.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f), "PauseMenu.Close() must restore Time.timeScale to 1.");

                // 2. BossVictoryOverlay slow-mo interrupted by GamePause, then resumed until completion.
                bool triggered = BossVictoryOverlay.Trigger("MILL HARE");
                Assert.That(triggered, Is.True, "BossVictoryOverlay.Trigger must play on first trigger.");
                Assert.That(BossVictoryOverlay.Current, Is.Not.Null);
                Assert.That(BossVictoryOverlay.Current.IsPlaying, Is.True);
                Assert.That(Time.timeScale, Is.LessThan(1f), "BossVictoryOverlay slow-mo must lower Time.timeScale below 1.");

                GamePause.Pause();
                yield return WaitFrames(2);
                Assert.That(GamePause.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f), "Pausing during victory slow-mo must hold Time.timeScale at 0.");

                GamePause.Resume();
                float slowMoDeadline = Time.realtimeSinceStartup + 2.0f;
                while (BossVictoryOverlay.Current != null && BossVictoryOverlay.Current.State.IsSlowMoActive
                    && Time.realtimeSinceStartup < slowMoDeadline)
                {
                    yield return null;
                }

                yield return WaitFrames(2);
                Assert.That(GamePause.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f),
                    "Resuming from pause during victory slow-mo must finish restoring Time.timeScale to 1.");

                // 3. Reload scene while BossVictoryOverlay slow-mo is active AND paused.
                bool triggeredSecond = BossVictoryOverlay.Trigger("WARDEN OF ASH");
                Assert.That(triggeredSecond, Is.True, "Distinct boss key must trigger a fresh victory slow-mo beat.");
                Assert.That(Time.timeScale, Is.LessThan(1f), "Second slow-mo must dip Time.timeScale below 1.");

                GamePause.Pause();
                yield return WaitFrames(1);
                Assert.That(Time.timeScale, Is.EqualTo(0f));

                yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
                yield return WaitFrames(4);
                Assert.That(GamePause.IsPaused, Is.False, "Scene reload must clear paused state.");
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f),
                    "Scene reload from paused victory slow-mo must restore Time.timeScale to 1.");

                // 4. Reload scene while BossVictoryOverlay slow-mo is actively running unpaused.
                bool triggeredThird = BossVictoryOverlay.Trigger("ASH TITAN");
                Assert.That(triggeredThird, Is.True);
                Assert.That(Time.timeScale, Is.LessThan(1f));

                yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
                yield return WaitFrames(4);
                Assert.That(Time.timeScale, Is.EqualTo(1f).Within(0.001f),
                    "Scene reload from active unpaused victory slow-mo must restore Time.timeScale to 1.");

                Assert.That(_capturedErrors, Is.Empty,
                    $"Unexpected exceptions/asserts in pause/slow-mo test:\n{string.Join("\n---\n", _capturedErrors)}");
            }
            finally
            {
                StopLogCapture();
            }
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Coop2P_LeaveAndRejoinMidStage_KeepsCameraTargetGroupAndInputValid()
        {
            EnsureDevices();
            StartLogCapture();

            try
            {
                yield return SceneManager.LoadSceneAsync(SceneNames.TideLock, LoadSceneMode.Single);
                yield return WaitFrames(4);

                PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
                Assert.That(manager, Is.Not.Null, "TideLock must contain a PlayerJoinManager.");

                CinemachineTargetGroup targetGroup = Object.FindAnyObjectByType<CinemachineTargetGroup>();
                Assert.That(targetGroup, Is.Not.Null, "TideLock must contain a CinemachineTargetGroup.");
                Assert.That(manager.Players.Count, Is.EqualTo(1));
                Assert.That(targetGroup.Targets.Count, Is.EqualTo(1));

                // Join P2 via Gamepad Start hold.
                yield return HoldStartToJoin();
                Assert.That(manager.Players.Count, Is.EqualTo(2), "P2 must join in TideLock.");
                Assert.That(targetGroup.Targets.Count, Is.EqualTo(2), "TargetGroup must track both P1 and P2 after join.");
                AssertTargetGroupMatchesPlayers(targetGroup, manager.Players);

                yield return WaitForGrounded(manager.Players[0], 2.0f);
                yield return WaitForGrounded(manager.Players[1], 2.0f);

                // Verify Gamepad Select leaves cleanly even with a pending level-up offer (no drawer toggle conflict).
                ProgressionHud hud = Object.FindAnyObjectByType<ProgressionHud>();
                SharedProgression prog = JourneyProgression.Current;
                if (hud != null && prog != null && prog.MemoryForNextLevel > 0)
                {
                    prog.AddMemory(prog.MemoryForNextLevel);
                    yield return WaitFrames(2);
                    Assert.That(prog.PendingCountFor(1), Is.GreaterThanOrEqualTo(1));
                    Assert.That(hud.IsDrawerOpenFor(1), Is.False);
                }

                // Leave P2 via Session/Leave binding (<Gamepad>/select).
                Press(_gamepad.selectButton);
                yield return new WaitForSecondsRealtime(PlayerJoinManager.LeaveHold + 0.3f);
                Release(_gamepad.selectButton);
                yield return WaitFrames(3);

                Assert.That(manager.Players.Count, Is.EqualTo(1), "P2 leave must reduce Players.Count to 1.");
                Assert.That(targetGroup.Targets.Count, Is.EqualTo(1), "P2 leave must reduce TargetGroup.Targets.Count to 1.");
                AssertTargetGroupMatchesPlayers(targetGroup, manager.Players);
                if (hud != null)
                {
                    Assert.That(hud.IsDrawerOpenFor(0), Is.False, "P2 leaving via Select must not open P1's upgrade drawer.");
                    Assert.That(hud.IsDrawerOpenFor(1), Is.False, "P2 leaving via Select must not leave P2's upgrade drawer stuck open.");
                }

                // Confirm gamepad controls P1 again in solo mode.
                Vector3 soloStart = manager.Players[0].transform.position;
                Vector2 soloStick = ChooseClearInputDirection(soloStart, avoidPos: null, out _);
                yield return HoldStick(soloStick, 0.35f);
                Assert.That(HorizontalDistance(manager.Players[0].transform.position, soloStart), Is.GreaterThan(0.35f),
                    $"After P2 leaves, gamepad ({soloStick}) must control P1 again. At {soloStart}, dead {manager.Players[0].IsDead}, stunned {manager.Players[0].IsStunned}, grounded {manager.Players[0].IsGrounded}, paused {GamePause.IsPaused}, time x{Time.timeScale}, devices {string.Join(", ", manager.Players[0].InputSource.Devices)}, stick {_gamepad.leftStick.ReadValue()}, current pad {Gamepad.current == _gamepad}");

                // Rejoin P2 via Gamepad Start hold.
                yield return HoldStartToJoin();
                Assert.That(manager.Players.Count, Is.EqualTo(2), "P2 must rejoin cleanly mid-stage.");
                Assert.That(targetGroup.Targets.Count, Is.EqualTo(2), "TargetGroup must track both players after P2 rejoin.");
                AssertTargetGroupMatchesPlayers(targetGroup, manager.Players);

                PlayerController p1 = manager.Players[0];
                PlayerController p2 = manager.Players[1];
                Assert.That(p1, Is.Not.Null);
                Assert.That(p2, Is.Not.Null);
                Assert.That(p1, Is.Not.EqualTo(p2));

                yield return WaitForGrounded(p1, 2.0f);
                yield return WaitForGrounded(p2, 2.0f);

                // Confirm P1 (keyboard) and P2 (gamepad) respond cleanly and independently after rejoin.
                Vector3 p1Start = p1.transform.position;
                Vector3 p2Start = p2.transform.position;
                ChooseClearInputDirection(p1Start, p2Start, out KeyControl p1Key);
                yield return HoldKey(p1Key, 0.35f);
                Assert.That(HorizontalDistance(p1.transform.position, p1Start), Is.GreaterThan(0.3f),
                    () => $"Keyboard ({p1Key.name}) must move P1 after P2 rejoins. " +
                          $"P1={FormatPlayerState(p1)}, start={p1Start}, P2={FormatPlayerState(p2)}, " +
                          $"paused={GamePause.IsPaused}, ts={Time.timeScale}, " +
                          $"rightHit={DescribeHit(p1Start, Vector3.right)}, leftHit={DescribeHit(p1Start, Vector3.left)}");
                Assert.That(HorizontalDistance(p2.transform.position, p2Start), Is.LessThan(0.15f),
                    "Keyboard must not move P2 after rejoin.");

                p1Start = p1.transform.position;
                p2Start = p2.transform.position;
                Vector2 p2Stick = ChooseClearInputDirection(p2Start, p1Start, out _);
                yield return HoldStick(p2Stick, 0.35f);
                Assert.That(HorizontalDistance(p2.transform.position, p2Start), Is.GreaterThan(0.3f),
                    () => $"Gamepad ({p2Stick}) must move P2 after rejoin. " +
                          $"P2={FormatPlayerState(p2)}, start={p2Start}, P1={FormatPlayerState(p1)}, " +
                          $"paused={GamePause.IsPaused}, ts={Time.timeScale}");
                Assert.That(HorizontalDistance(p1.transform.position, p1Start), Is.LessThan(0.15f),
                    "Gamepad must not move P1 after rejoin.");

                Assert.That(_capturedErrors, Is.Empty,
                    $"Unexpected exceptions/asserts in TideLock leave/rejoin test:\n{string.Join("\n---\n", _capturedErrors)}");
            }
            finally
            {
                StopLogCapture();
            }
        }

        static void AssertTargetGroupMatchesPlayers(CinemachineTargetGroup targetGroup, IReadOnlyList<PlayerController> players)
        {
            Assert.That(targetGroup.Targets.Count, Is.EqualTo(players.Count));
            for (int i = 0; i < players.Count; i++)
            {
                Assert.That(players[i], Is.Not.Null, $"Players[{i}] must not be null.");
                Assert.That(targetGroup.Targets[i].Object, Is.Not.Null, $"TargetGroup.Targets[{i}].Object must not be null.");
                Assert.That(targetGroup.Targets[i].Object, Is.EqualTo(players[i].transform),
                    $"TargetGroup.Targets[{i}] should point to Players[{i}].transform.");
            }
        }

        static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }

        Vector2 ChooseClearInputDirection(Vector3 from, Vector3? avoidPos, out KeyControl key)
        {
            Camera cam = Camera.main;
            Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            if (right.sqrMagnitude < 0.01f) right = Vector3.right;

            var candidates = new[]
            {
                (Stick: Vector2.up, Key: _keyboard.wKey, World: forward),
                (Stick: Vector2.down, Key: _keyboard.sKey, World: -forward),
                (Stick: Vector2.right, Key: _keyboard.dKey, World: right),
                (Stick: Vector2.left, Key: _keyboard.aKey, World: -right),
            };

            Vector2 bestStick = Vector2.up;
            KeyControl bestKey = _keyboard.wKey;
            float bestScore = float.MinValue;

            foreach (var c in candidates)
            {
                float clear = MeasureWorldClearance(from, c.World, 6f);
                float score = clear;
                if (avoidPos.HasValue)
                {
                    Vector3 toOther = avoidPos.Value - from;
                    toOther.y = 0f;
                    if (toOther.sqrMagnitude > 0.01f && Vector3.Dot(c.World, toOther.normalized) > 0.5f && toOther.magnitude < 3.0f)
                    {
                        score -= 4f;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestStick = c.Stick;
                    bestKey = c.Key;
                }
            }

            key = bestKey;
            return bestStick;
        }

        static float MeasureWorldClearance(Vector3 from, Vector3 direction, float maxDist)
        {
            Vector3 chest = from + Vector3.up * 0.9f;
            RaycastHit[] hits = Physics.RaycastAll(chest, direction, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = maxDist;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.collider.GetComponentInParent<PlayerController>() != null)
                {
                    continue;
                }

                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                }
            }

            return nearest;
        }

        static string FormatPlayerState(PlayerController p)
        {
            if (p == null) return "null";
            var devNames = new List<string>();
            if (p.InputSource != null)
            {
                foreach (InputDevice d in p.InputSource.Devices)
                {
                    devNames.Add(d != null ? $"{d.name}({d.deviceId})" : "null");
                }
            }

            return $"pos={p.transform.position},dead={p.IsDead},stun={p.IsStunned},gnd={p.IsGrounded}," +
                   $"cc={p.GetComponent<CharacterController>().enabled},vel={p.Velocity}," +
                   $"scripted={p.InputSource?.Scripted},move={p.InputSource?.Move},devs=[{string.Join(",", devNames)}]";
        }

        static string DescribeHit(Vector3 from, Vector3 direction)
        {
            Vector3 chest = from + Vector3.up * 0.9f;
            return Physics.Raycast(chest, direction, out RaycastHit hit, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? $"{hit.collider.name}@{hit.distance:F2}"
                : "clear";
        }

        static LineRenderer FindChildLineRenderer(Transform root, string path)
        {
            Transform child = root.Find(path);
            return child != null ? child.GetComponent<LineRenderer>() : null;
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

        IEnumerator HoldKey(KeyControl key, float seconds)
        {
            Press(key);
            yield return new WaitForSeconds(seconds);
            Release(key);
            yield return new WaitForSeconds(0.15f);
        }

        IEnumerator HoldStick(Vector2 value, float seconds)
        {
            // At least some frames: one long hitch would be the whole time, and nobody has moved.
            Set(_gamepad.leftStick, value);
            int until = Time.frameCount + 12;
            yield return new WaitForSeconds(seconds);
            while (Time.frameCount < until)
            {
                yield return null;
            }

            Set(_gamepad.leftStick, Vector2.zero);
            yield return new WaitForSeconds(0.15f);
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return WaitFrames(2);
            Release(button);
            yield return null;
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

        static Vector3 GroundPoint(float x, float z, float expectedY)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, expectedY + 18f, z), Vector3.down, 36f, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            Vector3 best = new Vector3(x, expectedY, z);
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

                float score = Mathf.Abs(hit.point.y - expectedY);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = hit.point;
                    found = true;
                }
            }

            return found ? best : new Vector3(x, expectedY, z);
        }

        static void TeleportExact(PlayerController player, Vector3 position)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }

            player.transform.position = position + Vector3.up * 0.05f;
            if (cc != null)
            {
                cc.enabled = true;
            }

            Physics.SyncTransforms();
        }
    }
}
