using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Menus;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>Issue 6: Every boss shows shielded and open places directly on its body with one language and no ground marks (D49).</summary>
    public class BossHitZonesTests : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CustomsMachine_ShowsShieldedFrontAndOpenRearBell_ThenWholeBodyOpenWhenBroken()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.WarFront, LoadSceneMode.Single);
            yield return null;

            CustomsMachine machine = Object.FindAnyObjectByType<CustomsMachine>();
            Assert.That(machine, Is.Not.Null);
            machine.Begin();
            yield return null;
            yield return null;

            BossBodyMarks marks = machine.GetComponentInChildren<BossBodyMarks>();
            Assert.That(marks, Is.Not.Null, "CustomsMachine should create BossBodyMarks.");
            Assert.That(marks.ActiveShieldedCount, Is.EqualTo(1), "Front shield should show Shielded mark.");
            Assert.That(marks.ActiveOpenCount, Is.EqualTo(1), "Rear bell should show Open mark.");

            foreach (BossBodyMarks.Mark mark in marks.Marks.Where(m => m.Active))
            {
                Assert.That(mark.WorldPosition.y, Is.GreaterThan(machine.transform.position.y + 0.4f), "Marks stay on the body, never on the ground (D49).");
            }

            // Ring its back bell to open it up.
            machine.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, machine.transform.forward, 0f));
            yield return null;
            yield return null;

            Assert.That(marks.ActiveShieldedCount, Is.EqualTo(0), "Shield mark hides while open.");
            Assert.That(marks.ActiveOpenCount, Is.GreaterThanOrEqualTo(1), "Body shows Open mark while staggered.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BelfryStag_ShowsShieldedRackAndOpenFlanks_AboveGround()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(SceneNames.Greenwood, LoadSceneMode.Single);
            yield return null;

            BelfryStag stag = Object.FindAnyObjectByType<BelfryStag>();
            Assert.That(stag, Is.Not.Null);
            stag.Begin();
            float end = Time.time + 5f;
            while (!stag.Brain.IsThere && Time.time < end)
            {
                yield return null;
            }

            Assert.That(stag.Brain.IsThere, Is.True, "Stag should finish rising.");
            yield return null;
            yield return null;

            BossBodyMarks marks = stag.GetComponentInChildren<BossBodyMarks>();
            Assert.That(marks, Is.Not.Null);
            Assert.That(marks.ActiveShieldedCount, Is.GreaterThanOrEqualTo(1), "Rack/bells should show Shielded marks while guarded.");
            Assert.That(marks.ActiveOpenCount, Is.GreaterThanOrEqualTo(1), "Flank stars should show Open marks.");
            foreach (BossBodyMarks.Mark mark in marks.Marks.Where(m => m.Active))
            {
                Assert.That(mark.WorldPosition.y, Is.GreaterThan(stag.transform.position.y + 0.8f), "No ground marks (D49).");
            }
        }
    }
}
