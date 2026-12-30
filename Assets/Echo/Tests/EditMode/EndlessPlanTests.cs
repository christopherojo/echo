using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the waves of the endless arena bring, and how the next step out.</summary>
    public class EndlessPlanTests
    {
        const int Bosses = 13;

        EndlessConfig _config;
        FoeList.Foe[] _foes;

        [SetUp]
        public void SetUp()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            Difficulty.MostBodies = Difficulty.UsualBodies;
            _config = ScriptableObject.CreateInstance<EndlessConfig>();
            _foes = new[]
            {
                Foe("Lunger", 1, 1), Foe("Spitter", 1, 1, shoots: true), Foe("Crab", 1, 2), Foe("Ramkin", 2, 3), Foe("Bell", 2, 4, most: 1), Foe("Archer", 2, 4, shoots: true),
                Foe("Raker", 2, 6), Foe("Toad", 3, 7), Foe("Blade", 3, 9), Foe("Cutter", 4, 11), Foe("Snuffer", 1, 13, shoots: true),
            };
        }

        [TearDown]
        public void TearDown()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            Object.DestroyImmediate(_config);
        }

        static FoeList.Foe Foe(string name, int weight, int from, bool shoots = false, int most = 0) =>
            new FoeList.Foe { Name = name, Weight = weight, FromWave = from, Shoots = shoots, Most = most };

        EndlessPlan Plan(int seed, int first = 1) => new EndlessPlan(_config, _foes, Bosses, seed, first);

        List<EndlessWave> Waves(int seed, int count, int players = 2)
        {
            EndlessPlan plan = Plan(seed);
            return Enumerable.Range(1, count).Select(number => plan.Next(number, players)).ToList();
        }

        [Test]
        public void EveryFifthWave_IsABoss_AndNoneComesTwiceBeforeAllHaveCome()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                EndlessPlan plan = Plan(seed);
                var order = new List<int>();
                for (int wave = 1; wave <= 5 * Bosses * 3; wave++)
                {
                    Assert.That(plan.IsBossWave(wave), Is.EqualTo(wave % 5 == 0));
                    int boss = plan.BossOf(wave);
                    Assert.That(boss >= 0, Is.EqualTo(wave % 5 == 0));
                    if (boss >= 0)
                    {
                        order.Add(boss);
                    }
                }

                for (int round = 0; round < 3; round++)
                {
                    Assert.That(order.Skip(round * Bosses).Take(Bosses), Is.EquivalentTo(Enumerable.Range(0, Bosses)), $"Seed {seed}, time {round + 1}");
                }

                Assert.That(order.Zip(order.Skip(1), (a, b) => a == b), Has.None.True, "Nor twice running where one time round meets the next");
            }
        }

        [Test]
        public void SmallFoesStandBesideABoss_OnlyFromTheSecondTimeRound()
        {
            List<EndlessWave> waves = Waves(3, 5 * Bosses * 3);
            Assert.That(waves.Take(5 * Bosses).Where(wave => wave.HasBoss).All(wave => wave.Foes.Count == 0), Is.True);
            Assert.That(waves.Skip(5 * Bosses).Take(5 * Bosses).Where(wave => wave.HasBoss).All(wave => wave.Foes.Count == 1), Is.True);
            Assert.That(waves.Skip(10 * Bosses).Where(wave => wave.HasBoss).All(wave => wave.Foes.Count == 2), Is.True);
            Assert.That(waves.Where(wave => wave.HasBoss).SelectMany(wave => wave.Foes).All(foe => !foe.Shoots && foe.Weight < 3), Is.True);
        }

        [Test]
        public void TheSameMix_NeverComesTwiceRunning_AndIsTwoOrThreeKinds()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                HashSet<FoeList.Foe> last = null;
                foreach (EndlessWave wave in Waves(seed, 40).Where(wave => !wave.HasBoss))
                {
                    var mix = new HashSet<FoeList.Foe>(wave.Foes);
                    Assert.That(mix.Count, Is.InRange(1, 3), $"Seed {seed}, wave {wave.Number}");
                    Assert.That(last != null && last.SetEquals(mix), Is.False, $"Seed {seed}, wave {wave.Number}");
                    Assert.That(mix.Any(foe => !foe.Shoots), Is.True, "Somebody always fights near");
                    Assert.That(mix.All(foe => foe.FromWave <= wave.Number), Is.True);
                    last = mix;
                }
            }
        }

        [Test]
        public void EveryKindOfAMix_ReallyComes_AndNoneIsNearlyAllOfThem()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                foreach (EndlessWave wave in Waves(seed, 60).Where(wave => !wave.HasBoss && wave.Number > 1))
                {
                    int most = wave.Foes.GroupBy(foe => foe).Max(kind => kind.Count());
                    Assert.That(wave.Foes.Distinct().Count(), Is.InRange(2, 3), $"Seed {seed}, wave {wave.Number}");
                    Assert.That(most, Is.LessThanOrEqualTo(2 * (wave.Foes.Count - most) + 2), $"Seed {seed}, wave {wave.Number}");
                }
            }
        }

        [Test]
        public void WithKindsThatOnlyFewOfMayStand_TheGroundIsStillFull_AndNoneComesOneByOneForLong()
        {
            FoeList.Foe[] few = _foes.Select((foe, i) => Foe(foe.Name, foe.Weight, foe.FromWave, foe.Shoots, most: i == 0 ? 0 : 1 + i % 3)).ToArray();
            int full = 0, all = 0;
            for (int seed = 1; seed < 60; seed++)
            {
                var plan = new EndlessPlan(_config, few, Bosses, seed);
                for (int number = 1; number <= 40; number++)
                {
                    EndlessWave wave = plan.Next(number, 2);
                    if (wave.HasBoss)
                    {
                        continue;
                    }

                    Assert.That(wave.Foes.Where(foe => foe.Most > 0).GroupBy(foe => foe).All(kind => kind.Count() <= 4 * kind.Key.Most), Is.True, $"Seed {seed}, wave {number}");
                    all++;
                    full += wave.Foes.Distinct().Sum(foe => foe.Most > 0 ? foe.Most : 5) >= wave.AtOnce ? 1 : 0;
                }
            }

            Assert.That(full / (float)all, Is.GreaterThan(0.85f));
        }

        [Test]
        public void NewKinds_ComeStepByStep()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                var met = new HashSet<FoeList.Foe>();
                foreach (EndlessWave wave in Waves(seed, 30).Where(wave => !wave.HasBoss))
                {
                    int news = wave.Foes.Distinct().Count(foe => !met.Contains(foe));
                    Assert.That(news, Is.LessThanOrEqualTo(wave.Number == 1 ? 2 : 1), $"Seed {seed}, wave {wave.Number}");
                    met.UnionWith(wave.Foes);
                }

                Assert.That(met, Is.EquivalentTo(_foes), "By wave 30 all have come");
            }
        }

        [Test]
        public void Waves_GrowInWorth_UntilThereAreEnough()
        {
            List<EndlessWave> waves = Waves(5, 60).Where(wave => !wave.HasBoss).ToList();
            int Worth(EndlessWave wave) => wave.Foes.Sum(foe => foe.Weight);
            Assert.That(Worth(waves[0]), Is.EqualTo(3));
            Assert.That(waves.Take(3).Average(Worth), Is.LessThan(waves.Skip(8).Take(3).Average(Worth)));
            Assert.That(waves.All(wave => Worth(wave) <= _config.MostBudget && wave.Foes.Count <= _config.MostFoes), Is.True);
        }

        [Test]
        public void NeverMoreThanFiveAtOnce_ForAnyPartyAndDifficulty()
        {
            foreach (DifficultyLevel level in Difficulty.Order)
            {
                Difficulty.Level = level;
                for (int players = 1; players <= 4; players++)
                {
                    Assert.That(Waves(7, 50, players).Max(wave => wave.AtOnce), Is.LessThanOrEqualTo(5), $"{level}, {players}");
                }
            }
        }

        [Test]
        public void MoreCome_ForThreeAndFour_AndFewerForOne_ByTheUsualRules()
        {
            int number = 8;
            int[] counts = Enumerable.Range(1, 4).Select(players => Waves(11, number, players).Last().Foes.Count).ToArray();
            Assert.That(counts[0], Is.LessThan(counts[1]));
            Assert.That(counts[2], Is.EqualTo(counts[1] + Difficulty.More(counts[1], 3)));
            Assert.That(counts[3], Is.EqualTo(counts[1] + Difficulty.More(counts[1], 4)));
            Assert.That(Waves(11, number, 4).Last().MemoryShare, Is.EqualTo((float)counts[1] / counts[3]).Within(0.001f));
            Assert.That(Waves(11, 40, 1).Max(wave => wave.AtOnce), Is.EqualTo(_config.AloneAtOnce));

            Difficulty.Level = DifficultyLevel.ForTwo;
            Assert.That(Waves(11, number, 1).Last().Foes.Count, Is.EqualTo(counts[1]), "One who wants a fight for two gets one");
        }

        [Test]
        public void LaterWaves_FollowFaster_AndAreDenser()
        {
            List<EndlessWave> waves = Waves(13, 40);
            for (int i = 1; i < waves.Count; i++)
            {
                Assert.That(waves[i].Follow, Is.LessThanOrEqualTo(waves[i - 1].Follow));
                Assert.That(waves[i].Pressure, Is.GreaterThanOrEqualTo(waves[i - 1].Pressure));
            }

            Assert.That(waves[0].Pressure, Is.EqualTo(0));
            Assert.That(waves[0].FallenFirst, Is.EqualTo(2));
            Assert.That(waves.Last().Pressure, Is.EqualTo(2));
            Assert.That(waves.Last().FallenFirst, Is.EqualTo(1));
            Assert.That(waves.Last().Follow, Is.EqualTo(_config.FollowLeast));
        }

        [Test]
        public void ItCanBeginAnywhere_AndTheSameSeedBringsTheSame()
        {
            EndlessWave one = Plan(17, 20).Next(21, 2), same = Plan(17, 20).Next(21, 2);
            Assert.That(one.Foes, Is.EqualTo(same.Foes));
            Assert.That(one.Foes.Count, Is.GreaterThan(4));
            Assert.That(Plan(17, 20).BossOf(20), Is.EqualTo(Plan(17).BossOf(20)));
        }

        [Test]
        public void WithoutBossesOrWithOneKindOnly_ItGoesOn()
        {
            var plan = new EndlessPlan(_config, _foes.Take(1), 0, 1);
            for (int wave = 1; wave <= 30; wave++)
            {
                EndlessWave next = plan.Next(wave, 2);
                Assert.That(next.HasBoss, Is.False);
                Assert.That(next.Foes, Is.Not.Empty);
            }
        }

        // ---- Who steps out when ------------------------------------------------------------------------------------------

        [Test]
        public void TheReserve_NeverSendsTooMany_NorTooManyWhoShoot_AndAlwaysComesToItsEnd()
        {
            const float dt = 1f / 30f;
            foreach (EndlessWave wave in Waves(19, 60, 4).Concat(Waves(23, 60, 1)).Where(wave => !wave.HasBoss))
            {
                var reserve = new EndlessReserve(_config.StepOutGap);
                var here = new List<FoeList.Foe>();
                reserve.Begin(wave);
                int come = 0;
                float falls = 1.5f;
                for (float t = 0f; t < 400f && (reserve.Count > 0 || here.Count > 0); t += dt)
                {
                    FoeList.Foe next = reserve.Tick(dt, here);
                    if (next != null)
                    {
                        here.Add(next);
                        come++;
                    }

                    Assert.That(here.Count, Is.LessThanOrEqualTo(wave.AtOnce));
                    Assert.That(here.Count(foe => foe.Shoots), Is.LessThanOrEqualTo(_config.MostShooters));
                    Assert.That(here.Where(foe => foe.Most > 0).GroupBy(foe => foe).All(kind => kind.Count() <= kind.Key.Most), Is.True);
                    falls -= dt;
                    if (falls <= 0f && here.Count > 0)
                    {
                        here.RemoveAt(0);
                        falls = 1.5f;
                    }
                }

                Assert.That(come, Is.EqualTo(wave.Foes.Count), $"Wave {wave.Number}: all of them came");
            }
        }

        [Test]
        public void TheNext_WaitUntilEnoughHaveFallen_AndThenAMoment()
        {
            FoeList.Foe foe = _foes[0];
            var wave = new EndlessWave { Foes = Enumerable.Repeat(foe, 8).ToArray(), AtOnce = 4, FallenFirst = 2, Follow = 1f, Shooters = 2 };
            var reserve = new EndlessReserve(0f);
            var here = new List<FoeList.Foe>();
            reserve.Begin(wave);
            for (int i = 0; i < 4; i++)
            {
                here.Add(reserve.Tick(0.1f, here));
            }

            Assert.That(reserve.Tick(0.1f, here), Is.Null);
            here.RemoveAt(0);
            Assert.That(Ticks(reserve, here, 50), Is.EqualTo(0), "One has fallen: two have to");
            here.RemoveAt(0);
            Assert.That(Ticks(reserve, here, 9), Is.EqualTo(0));
            Assert.That(Ticks(reserve, here, 4), Is.EqualTo(2));
            Assert.That(here.Count, Is.EqualTo(4));
            here.Clear();
            Assert.That(reserve.Tick(0.01f, here), Is.Not.Null, "Nobody is left: they come at once");
        }

        static int Ticks(EndlessReserve reserve, List<FoeList.Foe> here, int count)
        {
            int come = 0;
            for (int i = 0; i < count; i++)
            {
                if (reserve.Tick(0.1f, here) is { } next)
                {
                    here.Add(next);
                    come++;
                }
            }

            return come;
        }

        [Test]
        public void ItIsKnown_WhenOnlyTrapsStillWait()
        {
            FoeList.Foe trap = Foe("Snarebloom", 2, 1, most: 1);
            var reserve = new EndlessReserve(0f);
            reserve.Begin(new EndlessWave { Foes = new[] { _foes[0], trap, trap }, AtOnce = 3, Shooters = 2 });
            var here = new List<FoeList.Foe>();
            Assert.That(reserve.HasOnly(foe => foe == trap), Is.False);
            here.Add(reserve.Tick(0.1f, here));
            Assert.That(here[0], Is.SameAs(_foes[0]));
            Assert.That(reserve.HasOnly(foe => foe == trap), Is.True);
            reserve.Clear();
            Assert.That(reserve.HasOnly(foe => foe == trap), Is.True, "Nobody waits");
        }

        [Test]
        public void WhoeverLostTheWay_ComesOnceMore()
        {
            var reserve = new EndlessReserve(0f);
            reserve.Begin(new EndlessWave { Foes = new[] { _foes[0] }, AtOnce = 3, Shooters = 2 });
            Assert.That(reserve.Tick(0.1f, new List<FoeList.Foe>()), Is.SameAs(_foes[0]));
            Assert.That(reserve.Count, Is.EqualTo(0));
            reserve.Again(_foes[0]);
            Assert.That(reserve.Tick(0.1f, new List<FoeList.Foe>()), Is.SameAs(_foes[0]));
        }
    }
}
