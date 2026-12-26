using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The echoes of beaten bosses that the great echo calls: each does one thing, can be answered, and is gone.</summary>
    public class KeeperPastTests
    {
        const float Step = 1f / 60f, Radius = 18f;

        enum Does
        {
            Stands,
            StepsAside,
            Jumps,
            Parries,
        }

        /// <summary>How often they are caught, and how long it was there.</summary>
        static (int Caught, float Lasted) Run(KeeperPastKind kind, Does does, float turn)
        {
            var past = new KeeperPast(1, kind, 0, new Vector2(2f, -5f), turn, Radius);
            Vector2 at = new Vector2(2f, -5f), way = Vector2.zero;
            int caught = 0;
            float time = 0f;
            while (!past.IsOver && time < 12f)
            {
                float left = past.BlowAt - past.Time, high = 0f;
                if (does == Does.StepsAside && (kind == KeeperPastKind.Heron ? past.Strikes : left < 0.42f))
                {
                    if (way == Vector2.zero || kind == KeeperPastKind.Pangolin || kind == KeeperPastKind.Ram)
                    {
                        Vector2 off = at - past.At;
                        Vector2 beside = new Vector2(off.y, -off.x).normalized;
                        way = way == Vector2.zero ? beside * (Vector2.Dot(beside, at) > 0f ? -1f : 1f) : Vector2.Dot(way, beside) < 0f ? -beside : beside;
                    }

                    // The Guard-lord's hook goes all the way across: from him only away helps.
                    Vector2 goes = kind == KeeperPastKind.GuardLord || kind == KeeperPastKind.Hound ? (at - past.At).normalized : way;
                    at = Vector2.ClampMagnitude(at + goes * (10f * Step), Radius - 0.5f);
                }

                if (does == Does.Jumps)
                {
                    // Up as it comes near, and down again half a second later.
                    high = past.Strikes ? 1.8f : 0f;
                }

                time += Step;
                past.Tick(Step, new[] { new BossTarget(0, new Vector3(at.x, high, at.y), true) }, (_, __) =>
                {
                    if (does == Does.Parries && past.CanBeParried)
                    {
                        past.Break();
                        return;
                    }

                    caught++;
                });
            }

            return (caught, time);
        }

        [Test]
        public void ItComesFromWhereTheyCanSeeIt([Values] KeeperPastKind kind)
        {
            foreach (Vector2 at in new[] { Vector2.zero, new Vector2(2f, -5f), new Vector2(0f, -12f), new Vector2(11f, 0f), new Vector2(0f, 12f) })
            {
                for (float turn = 0f; turn < 1f; turn += 0.05f)
                {
                    Vector2 off = new KeeperPast(1, kind, 0, at, turn, Radius).At - at;
                    Assert.That(off.y, Is.GreaterThan(-4f), $"Not from below the picture: they at {at}");
                    Assert.That(off.magnitude, Is.GreaterThan(4f), $"And not on top of them: they at {at}");
                }
            }
        }

        [Test]
        public void EachCatchesWhoeverStands_Once_AndIsGone([Values] KeeperPastKind kind, [Values(0.1f, 0.6f)] float turn)
        {
            (int caught, float lasted) = Run(kind, Does.Stands, turn);
            Assert.That(caught, Is.EqualTo(1));
            Assert.That(lasted, Is.LessThan(5.5f), "One move, and it is over");
        }

        [Test]
        public void OneCanGetOutOfItsWay([Values] KeeperPastKind kind, [Values(0.1f, 0.6f)] float turn)
        {
            Does does = kind == KeeperPastKind.Ray ? Does.Jumps : kind == KeeperPastKind.Heron ? Does.StepsAside : KeeperPast.IsParryable(kind) ? Does.Parries : Does.StepsAside;
            Assert.That(Run(kind, does, turn).Caught, Is.Zero, does.ToString());
        }

        [Test]
        public void TheSign_OnlyWhereItCanBeParried_AndTheBlowComesThen([Values] KeeperPastKind kind)
        {
            var past = new KeeperPast(1, kind, 0, new Vector2(2f, -5f), 0.3f, Radius);
            var at = new Vector2(2f, -5f);
            float time = 0f, due = -1f, came = -1f;
            while (!past.IsOver)
            {
                float left = past.TimeToBlow(at);
                due = left > 0f ? time + left : due;
                time += Step;
                past.Tick(Step, new[] { new BossTarget(0, new Vector3(at.x, 0f, at.y), true) }, (_, __) => came = time);
            }

            Assert.That(due > 0f, Is.EqualTo(KeeperPast.IsParryable(kind)));
            if (due > 0f)
            {
                Assert.That(came, Is.EqualTo(due).Within(0.04f));
            }
        }

        [Test]
        public void EachShowsItselfLongEnough_BeforeItsBlow([Values] KeeperPastKind kind)
        {
            Assert.That(KeeperPast.Comes + KeeperPast.Winds(kind), Is.GreaterThanOrEqualTo(1.3f));
        }

        [Test]
        public void WhoeverIsDown_IsLeft_AndTheOtherIsMeant()
        {
            var past = new KeeperPast(1, KeeperPastKind.Stag, 0, new Vector2(2f, -5f), 0.3f, Radius);
            var hits = new List<int>();
            for (float t = 0f; !past.IsOver && t < 9f; t += Step)
            {
                past.Tick(Step, new[] { new BossTarget(0, new Vector3(2f, 0f, -5f), t < 0.7f), new BossTarget(1, new Vector3(-6f, 0f, 4f), true) }, (who, _) => hits.Add(who));
            }

            Assert.That(past.TargetId, Is.EqualTo(1));
            Assert.That(hits, Is.EqualTo(new[] { 1 }));
            past = new KeeperPast(2, KeeperPastKind.Stag, 0, new Vector2(2f, -5f), 0.3f, Radius);
            past.Tick(Step, new[] { new BossTarget(0, new Vector3(2f, 0f, -5f), false) }, (who, _) => hits.Add(who));
            Assert.That(past.Broken, "Nobody is left for it");
            Assert.That(hits.Count(), Is.EqualTo(1));
        }
    }
}
