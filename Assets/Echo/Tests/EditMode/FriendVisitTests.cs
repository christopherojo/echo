using System.Collections.Generic;
using System.Linq;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The friend on the way: when he greets, that he helps once, and the four notes.</summary>
    public class FriendVisitTests
    {
        const float Step = 1f / 60f, Near = 9f, VeryNear = 3f;

        static bool Tick(FriendVisit visit, float nearest, bool isFight = false, bool isDone = false) =>
            visit.Tick(Step, nearest, Near, VeryNear, isFight, isDone);

        [Test]
        public void HeWaits_UntilSomebodyIsNear()
        {
            var visit = new FriendVisit();
            Assert.That(Tick(visit, 9.5f, isDone: true), Is.False);
            Assert.That(visit.Phase, Is.EqualTo(VisitPhase.Waits));
            Assert.That(Tick(visit, 8.5f), Is.True);
            Assert.That(visit.Phase, Is.EqualTo(VisitPhase.Rises));
        }

        [Test]
        public void AFight_KeepsHimWaiting_UnlessSomebodyIsVeryNear()
        {
            var visit = new FriendVisit();
            Assert.That(Tick(visit, 5f, isFight: true), Is.False);
            Assert.That(Tick(visit, 2.5f, isFight: true), Is.True);
        }

        [Test]
        public void NobodyAlive_IsNobodyNear()
        {
            Assert.That(Tick(new FriendVisit(), float.MaxValue), Is.False);
        }

        [TestCase(false, new[] { VisitPhase.Rises, VisitPhase.Greets, VisitPhase.Helps, VisitPhase.Stays })]
        [TestCase(true, new[] { VisitPhase.Rises, VisitPhase.Helps, VisitPhase.Greets, VisitPhase.Stays })]
        public void AllOfIt_GoesInOrder_Once(bool helpsFirst, VisitPhase[] order)
        {
            var visit = new FriendVisit(helpsFirst);
            var seen = new List<VisitPhase>();
            for (int i = 0; i < 40; i++)
            {
                // Whoever leaves in the middle of it and comes back changes nothing.
                if (Tick(visit, i % 3 == 0 ? 2f : 50f, isDone: i % 4 == 0))
                {
                    seen.Add(visit.Phase);
                    Assert.That(visit.Time, Is.Zero);
                }
            }

            Assert.That(seen, Is.EqualTo(order));
            Assert.That(visit.HasHelped, Is.True);
        }

        [Test]
        public void HeHasHelped_OnlyWhenTheHelpIsDone()
        {
            var visit = new FriendVisit();
            Tick(visit, 1f);
            Tick(visit, 1f, isDone: true);
            Tick(visit, 1f, isDone: true);
            Assert.That(visit.Phase, Is.EqualTo(VisitPhase.Helps));
            Assert.That(visit.HasHelped, Is.False);
            Tick(visit, 1f, isDone: true);
            Assert.That(visit.HasHelped, Is.True);
        }

        [TestCase(new[] { -3f }, 3f, TestName = "InTheSnow_OneIsTheLast")]
        [TestCase(new[] { -3f, -12f, -7f }, 12f, TestName = "InTheSnow_HeLooksAtTheLastOfThem")]
        [TestCase(new[] { -3f, -30f }, 3f, TestName = "InTheSnow_NotAtOneWhoHasGoneTheirOwnWay")]
        [TestCase(new[] { -3f, 11f }, 3f, TestName = "InTheSnow_NotAtOneWhoRunsAhead")]
        [TestCase(new float[0], 0f, TestName = "InTheSnow_AtNobody")]
        public void InTheSnow_HeWaitsForTheLast(float[] party, float expected)
        {
            // He is at 0 and has 15 m to go; one of them stands a little higher, which counts for nothing.
            Vector3[] at = party.Select((along, i) => new Vector3(along, i, 0f)).ToArray();
            Assert.That(LeadHelp.LastBehind(Vector3.zero, new Vector3(15f, 2f, 0f), at, 22f), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void TheGreeting_SoundsItsFourNotes_InOrder_AndEndsWithTheLampDown()
        {
            var greeting = new LampGreeting();
            Assert.That(greeting.Sounds(out _), Is.False, "Nothing before it begins.");
            greeting.Begin();
            var notes = new List<int>();
            for (float t = 0f; t < 4f; t += Step)
            {
                greeting.Tick(Step);
                while (greeting.Sounds(out int note))
                {
                    notes.Add(note);
                }
            }

            Assert.That(notes, Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(LampGreeting.NotePitches, Has.Length.EqualTo(LampGreeting.NoteTimes.Length));
            Assert.That(LampGreeting.NoteTimes.All(time => time < LampGreeting.Down), Is.True);
            Assert.That(greeting.IsDone, Is.True);
            Assert.That(LampGreeting.Shine(greeting.Time), Is.Zero);
            Assert.That(LampGreeting.Shine(LampGreeting.Nod), Is.EqualTo(1f));
        }
    }
}
