using System.Collections;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// What stands in the way of the opening and teaches by it: each thing stops the players until the blow it is for, the
    /// remembered guard shows it, a small sign gives the button, and life and echoes come back where they are needed.
    /// </summary>
    public class ExpandedTutorialPlayTests : HandsOnTests
    {
        ExpandedMechanicsTrials _lessons;

        IEnumerator LoadLessons()
        {
            yield return Load("Awakening");
            _lessons = Object.FindAnyObjectByType<ExpandedMechanicsTrials>();
            Assert.That(_lessons, Is.Not.Null, "Built into the scene.");
            // They wake hurt and without a drink; by the time they are here they have had both.
            yield return Frame();
            One.Life.Health.Restore();
            One.Flask.SetCharges(1);
        }

        WayBarrier Barrier(BlowNeeded needs) => _lessons.Barriers.Single(one => one.Needs == needs);

        /// <summary>In reach of it, a little to the side of the remembered guard, and looking at it.</summary>
        IEnumerator StandBefore(WayBarrier barrier)
        {
            Put(One, barrier.transform.TransformPoint(new Vector3(0.7f, 0f, -2.2f)));
            Vector3 way = barrier.transform.forward;
            Keys.Stick = new Vector2(way.x, way.z);
            yield return For(0.7f);
            Assert.That(barrier.transform.InverseTransformPoint(One.transform.position).z, Is.LessThan(0f), "It stops them.");
            Keys.Stick = Vector2.zero;
            yield return Frame();
        }

        IEnumerator Blow(Act act)
        {
            yield return Do(Keys, act, () => One.IsAttacking, "A blow starts");
            yield return Until(() => !One.IsAttacking, 2f, "It ends");
        }

        [UnityTest]
        public IEnumerator Thorns_ShowTheLightBlow_AndGiveWayToOne()
        {
            yield return LoadLessons();
            WayBarrier thorns = Barrier(BlowNeeded.Any);
            yield return StandBefore(thorns);
            Assert.That(_lessons.Sign.Shown, Is.EqualTo(SignAct.Light));
            Assert.That(Vector3.Distance(_lessons.Sign.At, thorns.transform.position), Is.LessThan(2.5f), "The sign stands at the thing itself.");

            yield return Until(() => _lessons.Guard.Place == thorns.Lesson && _lessons.Guard.GuardBlow == 0, 6f, "Somebody shows it.");
            yield return For(0.3f);
            Assert.That(thorns.IsBroken, Is.False, "His blow only shows it.");

            yield return Blow(Act.Light);
            Assert.That(thorns.IsBroken, Is.True);
            yield return WalkTo(Keys, One, thorns.transform.position + Vector3.forward * 1.6f);
        }

        [UnityTest]
        public IEnumerator Barricade_RingsUnderALightBlow_AndBreaksUnderHeavyOnes()
        {
            yield return LoadLessons();
            WayBarrier barricade = Barrier(BlowNeeded.Heavy);
            yield return StandBefore(barricade);
            Assert.That(_lessons.Sign.Shown, Is.EqualTo(SignAct.Heavy));
            yield return Blow(Act.Light);
            Assert.That(barricade.LastStruck, Is.GreaterThan(0f), "It was hit.");
            Assert.That(barricade.State.Taken, Is.EqualTo(0), "Too weak.");

            for (int blow = 1; blow <= barricade.State.Blows; blow++)
            {
                yield return Blow(Act.Heavy);
                Assert.That(barricade.State.Taken, Is.EqualTo(blow));
            }

            Assert.That(barricade.IsBroken, Is.True);
            yield return WalkTo(Keys, One, barricade.transform.position + barricade.transform.forward * 1.6f);
        }

        [UnityTest]
        public IEnumerator Barricade_WithTwo_HasABoltForEach_AndOnlyTheirOwnBlowDropsIt()
        {
            yield return LoadLessons();
            yield return Join();
            WayBarrier barricade = Barrier(BlowNeeded.Heavy);
            Put(Two, barricade.transform.TransformPoint(new Vector3(-0.9f, 0f, -3.4f)));
            yield return StandBefore(barricade);
            Assert.That(barricade.State.Blows, Is.EqualTo(2));
            Assert.That(barricade.Bolts.Holds(0) && barricade.Bolts.Holds(1), Is.True);
            yield return Blow(Act.Heavy);
            yield return Frame();
            Assert.That(barricade.Bolts.Holds(0), Is.False, "Their own is down.");
            Assert.That(barricade.Bolts.Holds(1), Is.True);
            yield return Blow(Act.Heavy);
            Assert.That(barricade.IsBroken, Is.False, "Nobody does it for the other.");
            var director = Object.FindAnyObjectByType<TutorialDirector>();
            yield return Until(() => director.IsCalled(Two), 5f, "It shows who is still to strike.");
            Assert.That(director.IsCalled(One), Is.False);

            Put(One, barricade.transform.TransformPoint(new Vector3(0f, 0f, -5f)));
            Put(Two, barricade.transform.TransformPoint(new Vector3(0.7f, 0f, -2.2f)));
            Vector3 way = barricade.transform.forward;
            Pad.Stick = new Vector2(way.x, way.z);
            yield return For(0.7f);
            Pad.Stick = Vector2.zero;
            yield return Do(Pad, Act.Heavy, () => Two.IsAttacking, "The partner's blow");
            yield return Until(() => barricade.IsBroken, 2f, "Both have.");
        }

        [UnityTest]
        public IEnumerator Barricade_AndEchoGate_NobodyWalksRoundThem()
        {
            yield return LoadLessons();
            foreach (Transform shut in new[] { Barrier(BlowNeeded.Heavy).transform, _lessons.Gate.transform })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Put(One, shut.TransformPoint(new Vector3(side * 1.2f, 0f, -1.3f)));
                    foreach (Vector2 push in new[] { new Vector2(side, 0f), new Vector2(side, 1f), Vector2.up, new Vector2(-side, 1f) })
                    {
                        Keys.Stick = push.normalized;
                        yield return For(0.8f);
                        Assert.That(shut.InverseTransformPoint(One.transform.position).z, Is.LessThan(0f), $"{shut.name}: round it on side {side}, at {One.transform.position}.");
                    }

                    Keys.Stick = Vector2.zero;
                    yield return Frame();
                }
            }
        }

        [UnityTest]
        public IEnumerator WalledGate_NeedsTheChargedBlow()
        {
            yield return LoadLessons();
            WayBarrier wall = Barrier(BlowNeeded.ChargedHeavy);
            yield return StandBefore(wall);
            Assert.That(_lessons.Sign.Shown, Is.EqualTo(SignAct.ChargedHeavy));
            yield return Blow(Act.Heavy);
            Assert.That(wall.IsBroken, Is.False, "A quick one isn't enough.");

            Keys.Held = Act.Heavy;
            yield return Until(() => One.ChargeLevel >= 1, 2f, "Drawn back until it flashes.");
            Keys.Held = Act.None;
            yield return Until(() => wall.IsBroken, 1.5f, "It bursts.");
            yield return Until(() => !One.IsAttacking, 2f, "The blow ends.");
            yield return WalkTo(Keys, One, wall.transform.position + Vector3.forward * 1.6f);
        }

        [UnityTest]
        public IEnumerator EchoGate_OpensForAnEchoAndALivingBlade_OnTheirOwn()
        {
            yield return LoadLessons();
            EchoGate gate = _lessons.Gate;
            Vector3 violet = gate.DiscAt(EchoGateState.Echoed);
            Vector3 golden = gate.DiscAt(EchoGateState.Living);
            violet.y = golden.y = 0f;
            GiveEcho(One);
            Put(One, violet + Vector3.back * 2f);
            Keys.Stick = Vector2.up;
            yield return For(0.5f);
            Keys.Stick = Vector2.zero;
            Assert.That(_lessons.Sign.Shown, Is.EqualTo(SignAct.EchoThenLight));

            // The living blade gets nothing out of the violet one.
            yield return Blow(Act.Light);
            Assert.That(gate.State.Ringing(EchoGateState.Echoed), Is.EqualTo(0f));

            yield return Do(Keys, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Planted");
            yield return Blow(Act.Light);
            Assert.That(_lessons.Sign.Shown, Is.EqualTo(SignAct.Light), "Now the other one.");
            yield return WalkTo(Keys, One, golden + Vector3.back * 1.3f);
            Keys.Stick = Vector2.up;
            yield return Until(() => Vector3.Angle(One.transform.forward, Vector3.forward) < 10f, 1f, "Turned to it");
            Keys.Stick = Vector2.zero;
            yield return Until(() => gate.State.Ringing(EchoGateState.Echoed) > 0f, 4f, "The echo rings it.");
            Assert.That(gate.IsOpen, Is.False);
            yield return Blow(Act.Light);
            Assert.That(gate.IsOpen, Is.True, "Both ring.");
            yield return WalkTo(Keys, One, new Vector3(13f, 0f, 145f));
            yield return WalkTo(Keys, One, new Vector3(13f, 0f, 150f));
        }

        [UnityTest]
        public IEnumerator SomebodyWithoutAnEcho_IsShownTheSpring_AndGetsOneThere()
        {
            yield return LoadLessons();
            Assert.That(Echoes(One).Charges.Ready, Is.Zero, "The first echo of all comes from the fountain (N223).");
            GiveEcho(One);
            Put(One, new Vector3(13f, 0f, 143f));
            yield return For(0.3f);
            Assert.That(_lessons.EchoSign.Shown, Is.Null, "Not while they have one.");
            while (Echoes(One).Charges.Ready > 0)
            {
                Echoes(One).Charges.TrySpend();
            }

            yield return For(0.2f);
            Assert.That(_lessons.EchoSign.Shown, Is.EqualTo(SignAct.EchoBack));
            EchoSpring spring = Object.FindObjectsByType<EchoSpring>(FindObjectsSortMode.None).OrderBy(one => Vector3.Distance(one.transform.position, _lessons.EchoSign.At)).First();
            yield return Until(() => spring.IsCalling(One), 6f, "And called, if they stay without.");
            Put(One, spring.transform.position + Vector3.right * 1.6f);
            yield return Until(() => Echoes(One).Charges.Ready > 0, 3f, "It gives one back.");
            yield return For(0.2f);
            Assert.That(_lessons.EchoSign.Shown, Is.Null);
        }

        [UnityTest]
        public IEnumerator SomebodyWounded_GetsLifeFromTheBasin_OnceUntilItIsFullAgain()
        {
            yield return LoadLessons();
            Vector3 beside = _lessons.Basin.transform.position + Vector3.left * 1.5f;
            Put(One, beside);
            yield return For(0.5f);
            Assert.That(_lessons.Basin.IsFull, Is.True, "The unhurt get nothing.");
            Assert.That(_lessons.LifeSign.Shown, Is.Null);

            Put(One, _lessons.Basin.transform.position + new Vector3(-1.5f, 0f, -4f));
            One.Life.Health.Set(One.Life.Health.Max * 0.5f);
            yield return For(0.2f);
            Assert.That(_lessons.LifeSign.Shown, Is.EqualTo(SignAct.Life), "Seen from afar, when it is needed.");
            float before = One.Life.Health.Current;
            Put(One, beside);
            yield return Until(() => One.Life.Health.Current > before + 1f, 4f, "Its motes heal.");
            Assert.That(_lessons.Basin.IsFull, Is.False);
        }

        [UnityTest]
        public IEnumerator SomebodyBadlyHurt_SeesTheFlaskOverTheirHead()
        {
            yield return LoadLessons();
            Put(One, new Vector3(0f, 0f, 96f));
            yield return For(0.3f);
            Assert.That(_lessons.DrinkSign(0).Shown, Is.Null);
            Assert.That(One.Flask.Charges, Is.GreaterThan(0));
            One.Life.Health.Set(One.Life.Health.Max * 0.4f);
            yield return For(0.2f);
            Assert.That(_lessons.DrinkSign(0).Shown, Is.EqualTo(SignAct.Drink));
            Assert.That(Vector3.Distance(_lessons.DrinkSign(0).At, One.transform.position), Is.LessThan(3f));
        }
    }
}
