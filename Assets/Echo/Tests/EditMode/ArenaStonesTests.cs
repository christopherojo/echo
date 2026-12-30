using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How the stones in the arena's floor stand and move.</summary>
    public class ArenaStonesTests
    {
        const float Dt = 1f / 60f, Speed = 1.7f, Tremble = 0.8f;

        [Test]
        public void EveryArrangement_HasEightStones_NoneTooHigh_AndIsAnotherOne()
        {
            foreach (IReadOnlyList<float> one in EndlessStonePlan.Arrangements)
            {
                Assert.That(one.Count, Is.EqualTo(EndlessStonePlan.Stones));
                Assert.That(one, Is.All.InRange(0f, EndlessStonePlan.Highest));
                Assert.That(one.Any(height => height > 0f && height <= EndlessStonePlan.OneJump), Is.True, "One can get up somewhere");
            }

            Assert.That(EndlessStonePlan.Arrangements.Select(one => string.Join(" ", one)).Distinct().Count(), Is.EqualTo(EndlessStonePlan.Arrangements.Count));
        }

        [Test]
        public void TheFirstWaveAndEveryBoss_HaveAFlatFloor()
        {
            Assert.That(EndlessStonePlan.For(1, false, 4), Is.All.EqualTo(0f));
            Assert.That(EndlessStonePlan.For(10, true, 4), Is.All.EqualTo(0f));
        }

        [Test]
        public void EveryWave_HasAnotherGround()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                IReadOnlyList<float> last = EndlessStonePlan.For(1, false, seed);
                for (int wave = 2; wave < 40; wave++)
                {
                    IReadOnlyList<float> now = EndlessStonePlan.For(wave, false, seed);
                    Assert.That(now, Is.Not.SameAs(last), $"Seed {seed}, wave {wave}");
                    Assert.That(now.Max(), Is.GreaterThan(0f));
                    last = now;
                }
            }
        }

        [Test]
        public void AStone_TremblesFirst_ThenRisesSlowly_AndStopsWhereItShould()
        {
            var stone = new EndlessStoneMove();
            Assert.That(stone.IsStill, Is.True);
            stone.GoTo(3f, Tremble);
            float time = 0f, way = 0f;
            for (; !stone.IsStill && time < 20f; time += Dt)
            {
                float moved = stone.Tick(Dt, Speed);
                Assert.That(moved, Is.InRange(0f, Speed * Dt + 1e-4f));
                Assert.That(time < Tremble - Dt && moved > 0f, Is.False, "It trembles still");
                way += moved;
            }

            Assert.That(stone.Height, Is.EqualTo(3f));
            Assert.That(way, Is.EqualTo(3f).Within(1e-3f));
            Assert.That(time, Is.InRange(Tremble + 3f / Speed, 4f), "Within the breath between two waves");
            stone.GoTo(0f, 0f);
            for (time = 0f; !stone.IsStill && time < 20f; time += Dt)
            {
                Assert.That(stone.Tick(Dt, Speed), Is.LessThanOrEqualTo(0f));
            }

            Assert.That(stone.Height, Is.EqualTo(0f));
        }

        [Test]
        public void WhereItStandsAlready_ItDoesNotTremble()
        {
            var stone = new EndlessStoneMove();
            stone.GoTo(0f, Tremble);
            Assert.That(stone.Trembles, Is.False);
            Assert.That(stone.IsStill, Is.True);
        }

        [Test]
        public void AHighStone_TiresUnderWhoeverRestsOnIt_ALowOneNever()
        {
            EndlessStoneMove Risen(float height)
            {
                var stone = new EndlessStoneMove();
                stone.GoTo(height, 0f);
                while (!stone.IsStill)
                {
                    stone.Tick(Dt, Speed);
                }

                return stone;
            }

            bool TiresIn(EndlessStoneMove stone, float seconds, System.Func<float, bool> somebody)
            {
                for (float t = 0f; t < seconds; t += Dt)
                {
                    if (stone.Rest(somebody(t), Dt, higherThan: 0.9f, after: 7f))
                    {
                        return true;
                    }
                }

                return false;
            }

            Assert.That(TiresIn(Risen(1.8f), 6.8f, _ => true), Is.False);
            Assert.That(TiresIn(Risen(1.8f), 7.2f, _ => true), Is.True);
            Assert.That(TiresIn(Risen(0.7f), 60f, _ => true), Is.False);
            Assert.That(TiresIn(Risen(1.8f), 60f, _ => false), Is.False);
            Assert.That(TiresIn(Risen(1.8f), 16f, t => t % 2f < 1.6f), Is.True, "Hopping off for a moment doesn't help");
        }

        [Test]
        public void WhoeverStandsAtItsEdge_IsMovedClearOfIt_AndNobodyElse()
        {
            var half = new Vector2(1.6f, 1.6f);
            const float room = 0.46f;
            Assert.That(EndlessStoneMove.Aside(new Vector2(2.2f, 0f), half, room), Is.EqualTo(Vector2.zero));
            for (float x = -2.4f; x <= 2.4f; x += 0.1f)
            {
                for (float y = -2.4f; y <= 2.4f; y += 0.1f)
                {
                    var at = new Vector2(x, y);
                    Vector2 clear = at + EndlessStoneMove.Aside(at, half, room);
                    Assert.That(EndlessStoneMove.Aside(clear, half, room - 0.01f), Is.EqualTo(Vector2.zero), $"From {at} to {clear}");
                }
            }
        }

        [Test]
        public void NobodyIsShutIn_BetweenAnyTwoStonesThereIsRoomToWalk()
        {
            // The places the land was made for (playgrounds): they never change.
            Vector2[] places =
            {
                new Vector2(0f, 0f), new Vector2(-7f, 5f), new Vector2(7f, 5f), new Vector2(-8f, -4f), new Vector2(8f, -4f), new Vector2(0f, 9.5f), new Vector2(-4.4f, -9.4f), new Vector2(4.4f, -9.4f),
            };
            for (int a = 0; a < places.Length; a++)
            {
                for (int b = a + 1; b < places.Length; b++)
                {
                    Assert.That((places[a] - places[b]).magnitude - 3.6f, Is.GreaterThan(1.6f), $"{a} and {b}");
                }
            }
        }
    }
}
