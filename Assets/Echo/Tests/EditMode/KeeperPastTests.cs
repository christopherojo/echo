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

        /// <summary>Straight runners go where they pointed last; the Hare leaps where they were going, so it asks for a change of direction once it is up.</summary>
        static float GetsGoing(KeeperPastKind kind) => kind == KeeperPastKind.Hare ? 0.08f : kind == KeeperPastKind.Heron ? 0.3f : 0.42f;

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
                if (does == Does.StepsAside && left < GetsGoing(kind))
                {
                    if (way == Vector2.zero || kind == KeeperPastKind.Pangolin)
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
            Does does = KeeperPast.IsParryable(kind) ? Does.Parries : Does.StepsAside;
            Assert.That(Run(kind, does, turn).Caught, Is.Zero, does.ToString());
            if (kind == KeeperPastKind.Ray)
            {
                Assert.That(Run(kind, Does.Jumps, turn).Caught, Is.Zero, "Over it as well");
            }
            else if (kind == KeeperPastKind.Heron)
            {
                Assert.That(Run(kind, Does.StepsAside, turn).Caught, Is.Zero, "Out from under its bill as well");
            }
        }

        /// <summary>N306: what comes with its whole body can't be parried, and says so; hook, bill and teeth can.</summary>
        [Test]
        public void ABodyShowsTheOtherSign_AndItCounts([Values] KeeperPastKind kind, [Values(0.1f, 0.6f)] float turn)
        {
            var at = new Vector2(2f, -5f);
            var past = new KeeperPast(1, kind, 0, at, turn, Radius);
            float time = 0f, due = -1f, came = -1f, longest = 0f;
            while (!past.IsOver)
            {
                float left = past.TimeToMeet(0, at);
                Assert.That(left <= 0f || past.TimeToBlow(at) <= 0f, "Never both");
                due = came < 0f && left > 0f ? time + left : due;
                longest = came < 0f ? Mathf.Max(longest, left) : longest;
                time += Step;
                past.Tick(Step, new[] { new BossTarget(0, new Vector3(at.x, 0f, at.y), true) }, (_, __) => came = time);
                Assert.That(came < 0f || past.TimeToMeet(0, at) < 0f, "It is over");
            }

            Assert.That(due > 0f, Is.EqualTo(!past.CanBeParried));
            if (due > 0f)
            {
                Assert.That(came, Is.EqualTo(due).Within(0.05f));
                Assert.That(longest, Is.GreaterThan(0.5f), "All of the sign");
            }
        }

        /// <summary>N303: each of them moves as it does in its own fight.</summary>
        [Test]
        public void TheyMoveAsInTheirOwnFights()
        {
            var ray = ScriptableObject.CreateInstance<MirrorRayConfig>();
            var stag = ScriptableObject.CreateInstance<StagConfig>();
            var ram = ScriptableObject.CreateInstance<RamConfig>();
            var pangolin = ScriptableObject.CreateInstance<PangolinConfig>();
            var heron = ScriptableObject.CreateInstance<HeronConfig>();
            foreach ((KeeperPastKind kind, float winds, float speed) in new[]
                     {
                         (KeeperPastKind.Ray, ray.SkipTell, ray.SkipSpeed), (KeeperPastKind.Stag, stag.ScrapeTime, stag.RunSpeed), (KeeperPastKind.Ram, ram.FirstClick, ram.RunSpeed),
                         (KeeperPastKind.Pangolin, 0.7f + pangolin.DigTime, pangolin.RollSpeed), (KeeperPastKind.Heron, heron.SpearWindup, 0f),
                     })
            {
                Assert.That(KeeperPast.Winds(kind), Is.EqualTo(winds).Within(0.25f), $"{kind} winds up");
                Assert.That(KeeperPast.Speed(kind), Is.EqualTo(speed).Within(3f), $"{kind} runs");
            }

            foreach (ScriptableObject one in new ScriptableObject[] { ray, stag, ram, pangolin, heron })
            {
                Object.DestroyImmediate(one);
            }
        }

        /// <summary>Another one comes: it says goodbye soon after it has met them, wherever its way would still have gone.</summary>
        [Test]
        public void OneThatIsFollowed_DoesNotStay([Values] KeeperPastKind kind)
        {
            var past = new KeeperPast(1, kind, 0, Vector2.zero, 0.3f, Radius) { Stays = 0.5f };
            while (!past.IsSpent)
            {
                past.Tick(Step, new[] { new BossTarget(0, Vector3.zero, true) }, (_, __) => { });
            }

            Assert.That(past.Time - past.MeetsAt, Is.LessThan(0.56f));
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

        /// <summary>Its sign is for whoever walks as well: the blow comes to everybody who saw it just before, and to nobody else.</summary>
        [Test]
        public void TheSign_TellsTheTruth_ToWhoeverWalks([Values(KeeperPastKind.GuardLord, KeeperPastKind.Heron, KeeperPastKind.Hound)] KeeperPastKind kind, [Values(1.5f, 3f)] float speed)
        {
            int caught = 0;
            for (int i = 0; i < 160; i++)
            {
                float goes = i / 10 * 22.5f * Mathf.Deg2Rad;
                var past = new KeeperPast(1, kind, 0, Vector2.zero, i % 10 * 0.1f, Radius);
                Vector2 at = Vector2.zero;
                bool told = false, came = false;
                while (!past.IsOver)
                {
                    at += new Vector2(Mathf.Sin(goes), Mathf.Cos(goes)) * (speed * Step);
                    float left = past.TimeToBlow(at, 0);
                    told |= left > 0.02f && left < 0.2f;
                    past.Tick(Step, new[] { new BossTarget(0, new Vector3(at.x, 0f, at.y), true) }, (_, __) => came = true);
                }

                Assert.That(came, Is.EqualTo(told), $"They go {i / 10 * 22.5f:F0} degrees, it comes from {i % 10 * 0.1f:F1}");
                caught += came ? 1 : 0;
            }

            Assert.That(caught, Is.GreaterThan(40), "Only walking on gets nobody out of its way for good");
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
