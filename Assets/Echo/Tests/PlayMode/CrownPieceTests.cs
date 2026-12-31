using System.Collections;
using System.Linq;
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
    /// <summary>A piece of the crown or one of its clasps is picked up, and the crown shows it for a moment.</summary>
    public class CrownPieceTests : SteadyInput
    {
        public override void TearDown()
        {
            PartyHandoff.Clear();
            GamePause.Resume();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ThePart_Rises_IsTaken_AndTheCrownShowsItForAMoment([Values(4, 10, 11, 12)] int part)
        {
            CrownProgressOverlay.ResetProgress();
            bool collected = false;
            BossCrownDrop drop = BossCrownDrop.Spawn(Vector3.zero, new PlayerController[0], "Its keeper", part, delay: 0f);
            drop.Collected += () => collected = true;
            for (float end = Time.realtimeSinceStartup + 6f; !drop.IsShown && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(drop.IsShown, Is.True, "It comes out of its light.");
            Assert.That(drop.GetComponentsInChildren<MeshFilter>(true).Any(one => one.sharedMesh != null && one.sharedMesh == CrownArt.Of(CrownArt.Load().Models, part)), Is.True, "Its own model.");
            Assert.That(CrownProgressOverlay.IsShowing, Is.False, "Not before somebody has it.");
            drop.Collect();
            Assert.That(collected, Is.True);
            Assert.That(drop.IsCollected, Is.True);
            Assert.That(CrownProgressOverlay.IsShowing, Is.True, "The crown shows it.");
            Assert.That(CrownProgressOverlay.IsShardRecovered(part), Is.True);
            Assert.That(CrownProgressOverlay.Current.DisplayedShardNumber, Is.EqualTo(part));
            Assert.That(CrownProgressOverlay.Current.GetComponentsInChildren<UnityEngine.UI.Text>(true), Is.Empty, "Without a word.");

            float over = Time.realtimeSinceStartup + 6f;
            while (CrownProgressOverlay.IsShowing && Time.realtimeSinceStartup < over)
            {
                yield return null;
            }

            Assert.That(CrownProgressOverlay.IsShowing, Is.False, "And goes by itself.");
            Assert.That(GamePause.IsPaused, Is.False, "The game went on.");
        }
    }
}
