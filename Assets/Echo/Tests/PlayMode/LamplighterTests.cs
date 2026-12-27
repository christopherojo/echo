using System.Collections;
using System.Linq;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The friend in every kingdom: he stands on the ground, in sight of the way, in nobody's way, and helps once. The guards are sent away.
    /// </summary>
    public class LamplighterTests : HandsOnTests
    {
        public sealed class Place
        {
            public string Scene;
            public Vector3 From;
            public override string ToString() => Scene;
        }

        /// <summary>A place on the way from which the party meets him.</summary>
        static readonly Place[] Places =
        {
            new Place { Scene = SceneNames.Awakening, From = new Vector3(3f, 0f, 90f) },
            new Place { Scene = SceneNames.WarFront, From = new Vector3(11.5f, 0f, 276f) },
            new Place { Scene = SceneNames.SaltPans, From = new Vector3(12f, 3.94f, 8f) },
            new Place { Scene = SceneNames.Greenwood, From = new Vector3(-17f, 6.94f, 97f) },
            new Place { Scene = SceneNames.Highmarch, From = new Vector3(27f, 11.82f, 50f) },
            new Place { Scene = SceneNames.BuriedPass, From = new Vector3(27f, -1.2f, 37.5f) },
            new Place { Scene = SceneNames.Ashforge, From = new Vector3(43f, 9f, 99.8f) },
            new Place { Scene = SceneNames.Fenlight, From = new Vector3(11f, 1f, 23f) },
        };

        static Vector3 Ground(Vector3 about)
        {
            RaycastHit[] hits = Physics.RaycastAll(about + Vector3.up * 1.5f, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(hit => !(hit.collider is CharacterController)).ToArray();
            Assert.That(hits, Is.Not.Empty, $"Ground at {about}");
            return hits.OrderByDescending(hit => hit.point.y).First().point;
        }

        /// <summary>Rails that only keep people off an edge are not seen, and hide nobody.</summary>
        static bool Sees(Vector3 from, Vector3 to) => Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .All(hit => hit.collider is CharacterController || !(hit.collider.TryGetComponent(out Renderer shown) && shown.enabled));

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator HeStandsBesideTheWay_AndHelpsOnce([ValueSource(nameof(Places))] Place place)
        {
            yield return Load(place.Scene);
            SendGuardsAway();
            yield return For(0.2f);
            var he = Object.FindAnyObjectByType<Lamplighter>();
            Assert.That(he, Is.Not.Null, "The friend is in the stage.");
            Vector3 feet = he.Friend.transform.position;
            Assert.That(Ground(feet).y, Is.EqualTo(feet.y).Within(0.12f), "He stands on the ground.");
            Assert.That(he.Friend.GetComponentsInChildren<Collider>(true), Is.Empty, "Nobody can bump into him.");
            Assert.That(he.Phase, Is.EqualTo(VisitPhase.Waits));

            One.Life.Health.Set(One.Life.Health.Max * 0.4f);
            float hurt = One.Life.Health.Current;
            Put(One, Ground(place.From));
            Assert.That(Sees(One.transform.position + Vector3.up * 1.6f, he.Friend.Head), Is.True, "Seen from the way.");
            yield return Until(() => he.Phase != VisitPhase.Waits, 3f, "He notices them");
            for (float t = 0f; t < 40f && !(he.HasHelped && he.Phase == VisitPhase.Stays); t += Time.deltaTime)
            {
                // In the snow one has to go with him.
                Vector3 here = he.Friend.transform.position;
                if (he.Aid is LeadHelp && Vector3.Distance(One.transform.position, here) > 6f)
                {
                    Put(One, Ground(here - he.Friend.transform.forward * 3f));
                }

                yield return Frame();
            }

            // What he throws or lights for them may heal as well.
            bool heals = he.GiftHere > 0f, holdsHealth = he.Aid is ShrineHelp || he.Aid is FireHelp || he.Aid is LeadHelp;
            Assert.That(heals && holdsHealth, Is.False, "Not from both hands (N293).");
            if (heals)
            {
                yield return Until(() => One.Life.Health.Current >= hurt + he.GiftHere - 0.1f, 2f, "His lamp heals them (N281)");
            }
            else if (!holdsHealth)
            {
                Assert.That(One.Life.Health.Current, Is.EqualTo(hurt).Within(0.1f), "No health here (N293).");
            }

            Assert.That(he.HasHelped && he.Aid.IsGiven, Is.True, () => $"He has helped ({he.Phase}, {he.Friend.Now}).");
            Assert.That(he.Friend.Greeting.IsDone, Is.True, "And greeted.");
            Vector3 stays = he.Friend.transform.position;
            Assert.That(Ground(stays).y, Is.EqualTo(stays.y).Within(0.2f), "He is still on the ground.");

            // Away and back again: he is there, and that is all.
            Put(One, Ground(place.From));
            One.Life.Health.Set(hurt);
            yield return For(2.5f);
            if (!holdsHealth)
            {
                // Elsewhere something he threw may still lie about.
                Assert.That(One.Life.Health.Current, Is.EqualTo(hurt).Within(0.1f), "His lamp heals once.");
            }

            Assert.That(he.Phase, Is.EqualTo(VisitPhase.Stays));
            Assert.That(he.Friend.Now, Is.EqualTo(he.Aid.Rest));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheWarsGate_BarsNobody_OnceItIsUp()
        {
            yield return Load(SceneNames.WarFront);
            SendGuardsAway();
            var gate = Object.FindAnyObjectByType<GateHelp>();
            Put(One, Ground(new Vector3(11.5f, 0f, 274f)));
            yield return Until(() => gate.Open >= 1f, 6f, "It goes up");
            yield return WalkTo(Pad, One, new Vector3(11.5f, 0f, 289f), 6f);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheFirstPress_StaysUp_WhileHeHolds()
        {
            yield return Load(SceneNames.Ashforge);
            SendGuardsAway();
            var hold = Object.FindAnyObjectByType<PressHelp>();
            var presses = Object.FindAnyObjectByType<PressWalk>();
            Put(One, Ground(new Vector3(43f, 9f, 99.8f)));
            yield return Until(() => hold.IsHolding, 20f, "He holds it");
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                Assert.That(presses.Cycle(0).Phase, Is.EqualTo(PressPhase.Up));
                yield return Frame();
            }

            // Alone and standing there: he can't hold it for ever.
            yield return Until(() => !hold.IsHolding, 14f, "He lets go");
            yield return Until(() => presses.Cycle(0).Phase == PressPhase.Down, 10f, "It falls again");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator InTheValley_OnlyHisLampIsThere_AndTheMemoryOfAnother()
        {
            yield return Load(SceneNames.LostValley);
            SendGuardsAway();
            Assert.That(Object.FindAnyObjectByType<LanternFriend>(), Is.Null);
            var left = Object.FindAnyObjectByType<LampLeft>();
            Assert.That(left.Lamp.Burns, Is.True);
            Assert.That(left.HasBegun, Is.False);
            Put(One, Ground(new Vector3(-13f, 15.8f, 0f)));
            yield return Until(() => left.HasBegun, 2f, "The lake remembers");
            yield return Until(() => left.IsOver, 20f, "And it passes");
            Assert.That(left.Lamp.Burns, Is.True, "The lamp stays.");
        }
    }
}
