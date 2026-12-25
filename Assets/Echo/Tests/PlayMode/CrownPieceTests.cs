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
    /// <summary>A piece of the crown is picked up, and the crown shows it for a moment.</summary>
    public class CrownPieceTests : InputTestFixture
    {
        public override void TearDown()
        {
            PartyHandoff.Clear();
            GamePause.Resume();
            base.TearDown();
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
            Assert.That(CrownProgressOverlay.Current.DisplayedHeadline, Does.Contain("OF 9"));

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
