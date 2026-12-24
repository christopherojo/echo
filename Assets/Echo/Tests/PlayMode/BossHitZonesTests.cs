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
    /// <summary>Issue 6: every boss shows on its own body, and nowhere on the ground (D49), where a blow counts and where it only rings.</summary>
    public class BossHitZonesTests : InputTestFixture
    {
        static readonly int ShareId = Shader.PropertyToID("_OpenShare");

        public override void Setup()
        {
            base.Setup();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        static IEnumerator Load(string scene)
        {
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
        }

        static IEnumerator For(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
            }
        }

        /// <summary>How bright the brightest open part is on the body's own materials.</summary>
        static float LightOn(Component boss)
        {
            var block = new MaterialPropertyBlock();
            boss.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(block);
            return block.GetVector(ShareId).x;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CustomsMachine_IsShieldedInFrontAndOpenAtItsBell_AndLightsUpWhenTheBellIsRung()
        {
            yield return Load(SceneNames.WarFront);
            CustomsMachine machine = Object.FindAnyObjectByType<CustomsMachine>();
            machine.Begin();
            yield return For(0.3f);
            BossHitZones zones = machine.GetComponentInChildren<BossHitZones>();
            Assert.That(zones.CountOf(BodyZoneKind.Shielded), Is.EqualTo(1), "Its shield.");
            Assert.That(zones.Zones.Single(zone => zone.Kind == BodyZoneKind.Open).Id, Is.EqualTo("bell"));
            float guarded = LightOn(machine);
            Assert.That(guarded, Is.InRange(0.2f, 0.7f), "The bell shines a little: it is never covered.");

            float health = machine.Health.Current;
            machine.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, -machine.transform.forward, 0f));
            Assert.That(zones.Rings, Is.True, "A blow on the shield sends a ring along it,");
            Assert.That(machine.Health.Current, Is.EqualTo(health), "and does nothing else.");
            yield return null;
            Assert.That(LightOn(machine), Is.LessThan(0.8f), "It opens nothing.");

            machine.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, machine.transform.forward, 0f));
            yield return For(0.15f);
            Assert.That(zones.CountOf(BodyZoneKind.Shielded), Is.Zero, "Nothing is covered while it is open.");
            Assert.That(zones.Zones.Any(zone => zone.Kind == BodyZoneKind.Open && zone.Wide), Is.True);
            Assert.That(LightOn(machine), Is.GreaterThan(guarded + 0.4f), "The light gets out, also while the body is still white from the blow.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BelfryStag_IsShieldedInFront_AndItsStarsAreOpen()
        {
            yield return Load(SceneNames.Greenwood);
            BelfryStag stag = Object.FindAnyObjectByType<BelfryStag>();
            BossHitZones zones = stag.GetComponentInChildren<BossHitZones>();
            yield return null;
            Assert.That(zones.CountOf(BodyZoneKind.Open) + zones.CountOf(BodyZoneKind.Shielded), Is.Zero, "Asleep, it shows nothing.");
            stag.Begin();
            for (float t = 0f; t < 5f && !stag.Brain.IsThere; t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(stag.Brain.IsThere, Is.True, "It has risen.");
            yield return For(0.2f);
            Assert.That(zones.CountOf(BodyZoneKind.Shielded), Is.EqualTo(2), "Its rack and its bells.");
            Assert.That(zones.CountOf(BodyZoneKind.Open), Is.EqualTo(2), "The star in each flank.");
        }

        /// <summary>Every part sits on the body, wherever the boss waits.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator EveryPart_IsOnTheBody([Values(SceneNames.Awakening, SceneNames.WarFront, SceneNames.SaltPans, SceneNames.BuriedPass, SceneNames.Ashforge, SceneNames.Fenlight, SceneNames.Greenwood)] string scene)
        {
            yield return Load(scene);
            BossHitZones[] bosses = Object.FindObjectsByType<BossHitZones>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(bosses, Has.Length.EqualTo(scene == SceneNames.WarFront ? 2 : 1));
            foreach (BossHitZones boss in bosses)
            {
                Assert.That(boss.Zones, Is.Not.Empty);
                foreach (BossHitZones.Zone zone in boss.Zones)
                {
                    float off = float.PositiveInfinity;
                    foreach (SkinnedMeshRenderer body in boss.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        // The bones as they are now, not the bounds, which are made for every move at once.
                        var mesh = new Mesh();
                        body.BakeMesh(mesh, true);
                        foreach (Vector3 vertex in mesh.vertices)
                        {
                            off = Mathf.Min(off, (body.transform.TransformPoint(vertex) - zone.Position).magnitude);
                        }

                        Object.Destroy(mesh);
                    }

                    Assert.That(off, Is.LessThan(0.7f), $"{boss.name}: {zone.Id} is {off:F2} m from the nearest point of its body, at {zone.Position - boss.transform.position}");
                }
            }
        }
    }
}
