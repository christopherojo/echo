using System;
using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Belfry Stag, the Lantern Heron and the two Hounds take a planted echo, made with the players' own buttons, for a player. And in
    /// the heron's dark court each player's cloak shines.
    /// </summary>
    public class EchoBaitPlayTests : HandsOnTests
    {
        EchoGhost Ghost => Echoes(One).Ghost;

        /// <summary>The one it fell for, of all that are out.</summary>
        EchoGhost Bait(Vector2 at) =>
            Echoes(One).Ghosts.Where(ghost => ghost.IsVisible).OrderBy(ghost => (PlantedEchoes.Flat(ghost) - at).sqrMagnitude).FirstOrDefault();

        void Heal()
        {
            foreach (PlayerController player in Party.Players)
            {
                player.Life.Health.Restore();
            }
        }

        /// <summary>Player 1 strikes there, and their echo does it again. If a blow comes between, perhaps not.</summary>
        IEnumerator Plant(Vector3 at)
        {
            EchoCaster caster = Echoes(One);
            Put(One, at);
            caster.Charges.Fill();
            float recorded = 0f;
            int frame = 0;
            for (float t = 0f; t < 4f && (!Ghost.IsReplaying || caster.Phase != EchoPhase.Idle); t += Time.deltaTime)
            {
                Heal();
                recorded = caster.Phase == EchoPhase.Recording ? recorded + Time.deltaTime : 0f;
                bool down = frame++ % 6 < 3;
                Keys.Held = !down ? Act.None : caster.Phase == EchoPhase.Idle || recorded > 0.6f ? Act.Echo : recorded < 0.2f ? Act.Light : Act.None;
                yield return Frame();
            }

            Keys.Held = Act.None;
            yield return Frame();
        }

        /// <summary>Plants one after the other until the boss falls for one.</summary>
        IEnumerator Lure(Func<bool> ready, Func<Vector3> place, Func<Vector3> away, Func<bool> fooled, float maxSeconds)
        {
            for (float t = 0f; t < maxSeconds && !fooled(); t += Time.deltaTime)
            {
                Heal();
                if (ready() && !One.IsStunned && !One.IsDead)
                {
                    float began = Time.time;
                    yield return Plant(place());
                    Put(One, away());
                    while (!fooled() && Ghost.IsVisible && Time.time - began < 10f)
                    {
                        Heal();
                        yield return Frame();
                    }

                    t += Time.time - began;
                }

                yield return Frame();
            }

            Assert.That(fooled(), Is.True, $"It falls for one (player 1: {State(One)})");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheStag_RunsAtAnEchosSword_AndStandsOpen()
        {
            yield return Load(SceneNames.Greenwood);
            yield return For(0.2f);
            SendGuardsAway();
            var arena = Object.FindAnyObjectByType<StagArena>();
            BelfryStag stag = arena.Stag;
            Vector3 At(Vector2 spot) => new Vector3(spot.x, stag.Floor + 0.05f, spot.y);
            Put(One, At(stag.Court.Middle));
            yield return Until(() => arena.State == CourtState.Fighting && stag.Brain.Phase == StagPhase.Stalk, 14f, "It gets up");

            Vector2 rang = default;
            stag.Happened += one => rang = one.Kind == StagEventKind.Lured ? one.At : rang;
            Vector2 Opposite() => (stag.Court.Middle - stag.Brain.Position).normalized;
            yield return Lure(() => stag.Brain.Phase == StagPhase.Stalk || stag.Brain.Phase == StagPhase.Brake,
                () => At(stag.Court.Middle + Opposite() * 8f),
                () => At(stag.Court.Middle + Vector2.Perpendicular(Opposite()) * 10f),
                () => stag.Brain.Lures > 0, 90f);
            EchoGhost bait = Bait(rang);
            Assert.That(bait, Is.Not.Null, "It stays until it is run through.");
            Assert.That((PlantedEchoes.Flat(bait) - rang).magnitude, Is.LessThan(2f), "Where its sword rang.");
            yield return Until(() => { Heal(); return stag.Brain.Phase == StagPhase.Run; }, 4f, "It scrapes and runs");
            Vector2 way = PlantedEchoes.Flat(bait) - stag.Brain.Position;
            Assert.That(Vector2.Angle(way, stag.Brain.Forward), Is.LessThan(25f), "At the echo.");
            yield return Until(() => { Heal(); return stag.Brain.IsOpen; }, 4f, "It stands there, or a post holds it");
            Assert.That(stag.Brain.OpenFor, Is.InRange(1.5f, 2.6f));
            float before = stag.Health.Current;
            Vector2 aside = Vector2.Perpendicular(stag.Brain.Forward);
            stag.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, new Vector3(-aside.x, 0f, -aside.y), 0f));
            Assert.That(stag.Health.Current, Is.LessThan(before));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheHeron_InTheDark_StrikesAtAnEchosLight_AndTheCloaksShine()
        {
            yield return Load(SceneNames.Fenlight);
            yield return For(0.2f);
            yield return Join();
            SendGuardsAway();
            var arena = Object.FindAnyObjectByType<HeronArena>();
            var heron = Object.FindAnyObjectByType<LanternHeron>();
            Vector3 On(Vector2 spot)
            {
                Assert.That(Physics.Raycast(new Vector3(spot.x, heron.Floor + 2f, spot.y), Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore), Is.True);
                return hit.point + Vector3.up * 0.05f;
            }

            Put(One, On(heron.Middle));
            Put(Two, On(heron.Middle + new Vector2(2f, 0f)));
            yield return Until(() => arena.State == CourtState.Fighting, 4f, "It wakes");
            Assert.That(arena.Cloaks.All(cloak => cloak.Glow < 0.05f), Is.True, "By lantern light nobody needs it.");
            yield return Until(() => { Heal(); return heron.Brain.Phase == HeronPhase.Stalk; }, 14f, "It walks");

            float Shine(PlayerController player) => arena.Cloaks.First(cloak => cloak.Player == player).Glow;
            bool Dark()
            {
                foreach (FireSpot lantern in heron.Lanterns.Where(lantern => lantern.Burns))
                {
                    lantern.PutOut();
                }

                return heron.Brain.Attack == HeronAttack.Dark && heron.Brain.Phase == HeronPhase.Stalk;
            }

            Put(Two, On(heron.Middle + new Vector2(-9f, 0f)));
            yield return Until(() => { Heal(); Dark(); return Shine(One) >= 1f && Shine(Two) >= 1f; }, 3f, "Each has a light of their own");
            Assert.That(arena.Cloaks.Count, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<SmallLight>(FindObjectsSortMode.None).Count(light => light.name == "Cloak Light" && light.Glow >= 1f), Is.EqualTo(2));

            HeronEvent fooled = default;
            heron.Happened += one => fooled = one.Kind == HeronEventKind.Fooled ? one : fooled;
            yield return Lure(Dark, () => On(heron.Middle + new Vector2(7f, -3f)), () => On(heron.Middle + new Vector2(-9f, 3f)),
                () => fooled.Kind == HeronEventKind.Fooled, 120f);
            EchoGhost bait = Bait(fooled.At);
            Assert.That((fooled.At - PlantedEchoes.Flat(bait)).magnitude, Is.LessThan(1f), "Its bill is where the echo stands.");
            yield return Until(() => heron.Brain.IsOpen, 1f, "And sticks");
            Assert.That(bait.IsHeld, Is.True);
            yield return For(0.3f);
            Assert.That(heron.Seen, Is.GreaterThan(0.5f), "Its body shows.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AHound_BitesIntoAnEcho_AndTheOtherStandsWithoutIt()
        {
            yield return Load("LostValley");
            var court = Object.FindAnyObjectByType<HoundsCourt>();
            ValleyHounds pair = court.Hounds;
            Put(One, pair.Middle + new Vector3(-1f, 0f, -12f));
            yield return Until(() => court.Closed, 2f, "The way back closes");
            Put(One, pair.Middle);
            pair.Begin(again: true);
            HoundsBrain brain = pair.Brain;
            yield return Until(() => brain.Dog(0).Act == HoundAct.Go && brain.Dog(1).Act == HoundAct.Go, 3f, "They stand");

            bool bitten = false;
            pair.Happened += one => bitten |= one.Kind == HoundEventKind.Fooled;
            yield return Lure(() => brain.Figure == HoundsFigure.Prowl || brain.Figure == HoundsFigure.Hunt, () => pair.Middle + new Vector3(0f, 0f, 2f),
                () => pair.Middle + new Vector3(0f, 0f, -13f), () => bitten, 90f);
            Hound held = brain.Fooled;
            Assert.That(held, Is.Not.Null);
            Assert.That(Ghost.IsHeld, Is.True);
            bool alone = false;
            yield return Until(() =>
            {
                Heal();
                alone |= brain.Other(held).Act == HoundAct.Guard;
                return held.IsOpen && alone;
            }, 1.5f, "It is held, and the other doesn't know why");
            yield return Until(() => { Heal(); return held.Act != HoundAct.Worry; }, 3f, "It gets free");
            yield return Frame();
            yield return Frame();
            Assert.That(Ghost.IsHeld, Is.False, "And of the echo nothing is left.");
        }
    }
}
