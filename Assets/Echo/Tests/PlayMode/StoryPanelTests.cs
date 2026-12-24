using System.Collections;
using System.Reflection;
using Echo.Bosses;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Verifies runtime graphic-novel StoryPanelOverlay lifecycle: sequential beats, Next/Ready & Skip buttons,
    /// GamePause pause/resume, once-per-stage history, and end-to-end StageTravel -> Ready -> StoryPanel -> WarFront flow.
    /// </summary>
    public class StoryPanelTests : InputTestFixture
    {
        static readonly Vector3 AwakeningWayOut = new Vector3(13f, 0f, 226.5f);

        public override void TearDown()
        {
            if (StoryPanelOverlay.IsShowing)
            {
                StoryPanelOverlay.Current.Dismiss();
            }

            StoryPanelOverlay.AllowAutoTriggerInBatchMode = false;
            StoryPanelOverlay.SuppressAutoTrigger = false;
            StoryPanelOverlay.ResetShownHistory();
            PartyHandoff.Clear();
            GamePause.Resume();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ShowForStage_PausesGameplay_AdvancesThroughAllThreeBeats_AndResumesCleanly()
        {
            StoryPanelOverlay.ResetShownHistory();
            bool closed = false;

            StoryPanelOverlay overlay = StoryPanelOverlay.ShowForStage(SceneNames.Awakening, () => closed = true);
            Assert.That(overlay, Is.Not.Null);
            Assert.That(StoryPanelOverlay.IsShowing, Is.True);
            Assert.That(GamePause.IsPaused, Is.True, "Story comic page pauses gameplay cleanly.");
            Assert.That(overlay.BeatIndex, Is.EqualTo(0));
            Assert.That(overlay.BeatCount, Is.EqualTo(3));
            Assert.That(overlay.NextButton, Is.Not.Null);
            Assert.That(overlay.SkipButton, Is.Not.Null);
            Assert.That(StoryPanelOverlay.HasShown(SceneNames.Awakening), Is.True);

            yield return null;
            overlay.NextButton.onClick.Invoke();
            Assert.That(overlay.BeatIndex, Is.EqualTo(1));
            Assert.That(StoryPanelOverlay.IsShowing, Is.True);

            yield return null;
            overlay.Advance();
            Assert.That(overlay.BeatIndex, Is.EqualTo(2));
            Assert.That(StoryPanelOverlay.IsShowing, Is.True);

            yield return null;
            overlay.NextButton.onClick.Invoke();
            yield return null;

            Assert.That(closed, Is.True);
            Assert.That(StoryPanelOverlay.IsShowing, Is.False);
            Assert.That(GamePause.IsPaused, Is.False, "Closing story panel resumes gameplay cleanly.");
        }

        [UnityTest]
        public IEnumerator SkipButton_DismissesImmediately_AndAutoTriggerShowsOnlyOncePerStage()
        {
            StoryPanelOverlay.ResetShownHistory();
            StoryPanelOverlay.AllowAutoTriggerInBatchMode = true;

            Assert.That(StoryPanelOverlay.TryAutoShowForStage(SceneNames.SaltPans), Is.True, "First auto-trigger shows chapter page.");
            Assert.That(StoryPanelOverlay.IsShowing, Is.True);
            Assert.That(GamePause.IsPaused, Is.True);

            yield return null;
            StoryPanelOverlay.Current.SkipButton.onClick.Invoke();
            yield return null;

            Assert.That(StoryPanelOverlay.IsShowing, Is.False);
            Assert.That(GamePause.IsPaused, Is.False);
            Assert.That(StoryPanelOverlay.TryAutoShowForStage(SceneNames.SaltPans), Is.False, "Must not auto-show the same stage twice in one journey.");

            StoryPanelOverlay.ResetShownHistory();
            Assert.That(StoryPanelOverlay.TryAutoShowForStage(SceneNames.SaltPans), Is.True, "ResetShownHistory allows showing again on a new journey.");
            StoryPanelOverlay.Current.Dismiss();
            yield return null;
        }

        [UnityTest]
        public IEnumerator StageTravel_AutoShowsChapterComicAfterReady_ThenRevealsNextStage()
        {
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            StoryPanelOverlay.ResetShownHistory();
            StoryPanelOverlay.AllowAutoTriggerInBatchMode = true;

            yield return SceneManager.LoadSceneAsync(SceneNames.Awakening, LoadSceneMode.Single);
            yield return null;
            typeof(MillHareArena).GetMethod("TakeShard", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Object.FindAnyObjectByType<MillHareArena>(), null);

            PlayerJoinManager manager = Object.FindAnyObjectByType<PlayerJoinManager>();
            PlayerController p1 = manager.Players[0];
            var body = p1.GetComponent<CharacterController>();
            body.enabled = false;
            p1.transform.SetPositionAndRotation(AwakeningWayOut + Vector3.up * 0.05f, Quaternion.identity);
            body.enabled = true;

            float end = Time.realtimeSinceStartup + 10f;
            while (!StageTravel.IsReadyToContinue && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(StageTravel.IsReadyToContinue, Is.True);
            Assert.That(StoryPanelOverlay.IsShowing, Is.False, "Story page appears after Ready is confirmed.");

            StageTravel.ConfirmReady();

            end = Time.realtimeSinceStartup + 5f;
            while (!StoryPanelOverlay.IsShowing && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(StoryPanelOverlay.IsShowing, Is.True, "WarFront chapter comic page opened automatically after Ready.");
            Assert.That(StoryPanelOverlay.Current.StageName, Is.EqualTo(SceneNames.WarFront));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Awakening), "Next stage waits cleanly until comic page finishes.");

            StoryPanelOverlay.Current.Dismiss();

            end = Time.realtimeSinceStartup + 15f;
            while ((SceneManager.GetActiveScene().name != SceneNames.WarFront || StageTravel.IsTravelling) && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.WarFront));
            Assert.That(StageTravel.IsTravelling, Is.False);
            Assert.That(GamePause.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator StoryPanel_NeverShiftsOrZoomsPage_AndSupportsADPlusJZeroMouseNavigation()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            StoryPanelOverlay.ResetShownHistory();

            StoryPanelOverlay overlay = StoryPanelOverlay.ShowForStage(SceneNames.Greenwood);
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.IsNextFocused, Is.True, "NEXT starts focused.");
            Assert.That(overlay.CurrentCaption, Does.Contain("6 of 8"));

            // Wait past input grace period and verify folio scale/position stay rock-steady (zero Ken Burns page jump).
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(overlay.CurrentPlateScale, Is.EqualTo(Vector3.one), "Comic folio never scales/zooms.");
            Assert.That(overlay.CurrentPlatePosition, Is.EqualTo(Vector2.zero), "Comic folio never pans/shifts.");

            // Press J to advance beat 0 -> 1.
            Press(keyboard.jKey);
            yield return null;
            Release(keyboard.jKey);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(overlay.BeatIndex, Is.EqualTo(1), "J advances comic beat.");
            Assert.That(overlay.CurrentPlateScale, Is.EqualTo(Vector3.one), "Folio remains rock-steady after beat advance.");
            Assert.That(overlay.CurrentPlatePosition, Is.EqualTo(Vector2.zero), "Folio position remains locked after beat advance.");

            // Press A to focus SKIP, then D back to NEXT, then A again to SKIP and J to dismiss!
            Press(keyboard.aKey);
            yield return null;
            Release(keyboard.aKey);
            yield return null;
            Assert.That(overlay.IsSkipFocused, Is.True, "A focuses SKIP.");

            Press(keyboard.dKey);
            yield return null;
            Release(keyboard.dKey);
            yield return null;
            Assert.That(overlay.IsNextFocused, Is.True, "D focuses NEXT.");

            Press(keyboard.aKey);
            yield return null;
            Release(keyboard.aKey);
            yield return null;
            Press(keyboard.jKey);
            yield return null;
            Release(keyboard.jKey);
            yield return null;

            Assert.That(StoryPanelOverlay.IsShowing, Is.False, "J while SKIP is focused dismisses cleanly.");
            Assert.That(GamePause.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator StoryPanel_LostValleyAndOldCapital_DisplayAllThreeBeatsCleanly()
        {
            StoryPanelOverlay.ResetShownHistory();

            foreach (string stage in new[] { SceneNames.LostValley, SceneNames.OldCapital })
            {
                bool closed = false;
                StoryPanelOverlay overlay = StoryPanelOverlay.ShowForStage(stage, () => closed = true);
                Assert.That(overlay, Is.Not.Null, $"{stage} opens StoryPanelOverlay.");
                Assert.That(overlay.BeatCount, Is.EqualTo(3));

                overlay.Advance();
                yield return null;
                Assert.That(overlay.BeatIndex, Is.EqualTo(1));
                overlay.Advance();
                yield return null;
                Assert.That(overlay.BeatIndex, Is.EqualTo(2));
                overlay.Advance();
                yield return null;

                Assert.That(closed, Is.True, $"{stage} story panel closed cleanly.");
                Assert.That(StoryPanelOverlay.IsShowing, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator CrownPiecePickup_SpawnsCollects_AndPlaysAutoFadingCrownProgressOverlay()
        {
            CrownProgressOverlay.ResetProgress();
            bool collected = false;
            CrownPiecePickup pickup = CrownPiecePickup.Spawn(Vector3.zero, 4, () => collected = true, "CLOCKHORN RAM");
            Assert.That(pickup, Is.Not.Null);
            Assert.That(CrownPiecePickup.ActivePickups.Count, Is.GreaterThanOrEqualTo(1));

            yield return null;
            Assert.That(pickup.Collect(), Is.True);
            Assert.That(collected, Is.True);
            Assert.That(CrownProgressOverlay.IsShowing, Is.True, "Collecting CrownPiecePickup shows CrownProgressOverlay.");
            Assert.That(CrownProgressOverlay.IsShardRecovered(4), Is.True);
            Assert.That(CrownProgressOverlay.Current.DisplayedHeadline, Does.Contain("OF 8"));

            // Wait for the CrownProgressOverlay to lock in and auto-fade cleanly (~2.4s default).
            float end = Time.realtimeSinceStartup + 3.5f;
            while (CrownProgressOverlay.IsShowing && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }

            Assert.That(CrownProgressOverlay.IsShowing, Is.False, "CrownProgressOverlay fades cleanly back to gameplay without getting stuck.");
            Assert.That(GamePause.IsPaused, Is.False, "CrownProgressOverlay is non-blocking.");
        }
    }
}
