using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>Three and four against the Stag, the Ram, the Pangolin, the Hare, the Woodcutter, the Bulwark and the crabs; and that two find them as they were.</summary>
    public class ManyAgainstBossesTests
    {
        const float Step = 1f / 60f;

        readonly List<Object> _made = new List<Object>();
        DifficultyLevel _before;

        [SetUp]
        public void SetUp()
        {
            _before = Difficulty.Level;
            Difficulty.Level = DifficultyLevel.AsMany;
        }

        [TearDown]
        public void TearDown()
        {
            Difficulty.Level = _before;
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        T Config<T>() where T : ScriptableObject
        {
            T config = ScriptableObject.CreateInstance<T>();
            _made.Add(config);
            return config;
        }

        static readonly Vector2[] Corners = { new Vector2(6f, 6f), new Vector2(-6f, -6f), new Vector2(-6f, 6f), new Vector2(6f, -6f) };

        static BossTarget At(int id, Vector2 at, bool alive = true) => new BossTarget(id, new Vector3(at.x, 0f, at.y), alive);

        /// <summary>One in each corner; the last so many of them are down.</summary>
        static List<BossTarget> Spread(int players, int down = 0) => Enumerable.Range(0, players).Select(i => At(i, Corners[i], i < players - down)).ToList();

        static void Until(Func<bool> so, Action tick, float longest, string what)
        {
            for (float t = 0f; t < longest && !so(); t += Step)
            {
                tick();
            }

            Assert.That(so(), Is.True, $"{what}, within {longest} s");
        }

        RamBrain Ram(out RamConfig config)
        {
            config = Config<RamConfig>();
            var court = new RamCourt(Vector2.zero, 16.7f, new[] { new Vector2(-9f, -4.6f), new Vector2(9.6f, -5.8f), new Vector2(0.6f, 8f) }, new[] { 2.7f, 2.7f, 2.7f }, new[] { 12f, -14f, 3f });
            var brain = new RamBrain(config, court, new Vector2(0f, 22.4f), 9f) { Together = true, HealthLeft = 1f };
            brain.Begin();
            return brain;
        }

        StagBrain Stag(out StagConfig config)
        {
            config = Config<StagConfig>();
            var brain = new StagBrain(config, new StagCourt(Vector2.zero, 13.5f, new Vector2[0], 0.56f)) { Together = true, HealthLeft = 1f };
            brain.Begin();
            return brain;
        }

        PangolinBrain Pangolin(out PangolinConfig config)
        {
            config = Config<PangolinConfig>();
            var brain = new PangolinBrain(config, new RamCourt(Vector2.zero, 16.7f, new Vector2[0], new float[0], new float[0])) { Together = true, HealthLeft = 1f };
            brain.Begin();
            return brain;
        }

        MillHareBrain Hare(out MillHareConfig config)
        {
            config = Config<MillHareConfig>();
            var brain = new MillHareBrain(config, Vector3.zero, new Vector3(0f, 0f, 2f), Vector3.back);
            brain.Begin();
            return brain;
        }

        // ---- What a boss puts up with -----------------------------------------------------------------------------------------

        [Test]
        public void Patience_OfTwo_IsOneSum()
        {
            var patience = new BossPatience { Standing = 2 };
            patience.Add(0, 30f);
            patience.Add(1, 27f);
            Assert.That(patience.IsOver(58f), Is.False);
            patience.Add(1, 1f);
            Assert.That(patience.IsOver(58f), Is.True);
            Assert.That(patience.Who, Is.EqualTo(-1), "Nobody in particular.");
            patience.Clear();
            Assert.That(patience.IsOver(1f), Is.False);
        }

        [Test]
        public void Patience_OfFour_IsForEach_AndTogetherNoMoreThanForTwoEach()
        {
            var patience = new BossPatience { Standing = 4 };
            for (int i = 0; i < 4; i++)
            {
                patience.Add(i, 28f);
            }

            Assert.That(patience.IsOver(58f), Is.False, "Two would have used it up by now.");
            patience.Add(2, 4f);
            Assert.That(patience.IsOver(58f), Is.True, "Each did as much as each of two.");

            patience.Clear();
            patience.Add(3, 40f);
            patience.Add(1, 10f);
            patience.Add(3, 18f);
            Assert.That(patience.IsOver(58f), Is.True, "One alone is enough, as ever.");
            Assert.That(patience.Who, Is.EqualTo(3));
        }

        [Test]
        public void Patience_WithTime_GoesByWhoeverStaysTooLong()
        {
            var taking = new BossPatience { Standing = 4 };
            for (float t = 0f; t < 2f; t += Step)
            {
                for (int i = 0; i < 4; i++)
                {
                    taking.See(i, i == (int)(t / 0.5f)); // each comes for half a second
                }

                taking.Tick(Step, minds: true);
            }

            Assert.That(taking.IsOver(1.4f), Is.False, "In turns.");

            var staying = new BossPatience { Standing = 4 };
            float took = 0f;
            for (; took < 5f && !staying.IsOver(1.4f); took += Step)
            {
                staying.See(2, true);
                staying.Tick(Step, minds: true);
            }

            Assert.That(took, Is.EqualTo(1.4f).Within(0.05f));
            Assert.That(staying.Who, Is.EqualTo(2));
            for (float t = 0f; t < 1.5f; t += Step)
            {
                staying.Tick(Step, minds: true);
            }

            Assert.That(staying.IsOver(0.05f), Is.False, "Gone away again, it forgets.");
        }

        // ---- Whom ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverWasLeftAloneLongest_IsNext_HoweverFarAway()
        {
            var prey = new BossPrey();
            List<BossTarget> four = Spread(4);
            var order = new List<int>();
            for (int i = 0; i < 8; i++)
            {
                Assert.That(prey.LeftAlone(four, new Vector2(5f, 5f), out BossTarget next), Is.True);
                prey.Had(next.Id);
                order.Add(next.Id);
            }

            Assert.That(order[0], Is.Zero, "The nearest first.");
            Assert.That(order.Take(4).Distinct().Count(), Is.EqualTo(4));
            Assert.That(order.Skip(4), Is.EqualTo(order.Take(4)));
            Assert.That(prey.LeftAlone(Spread(4, down: 4), Vector2.zero, out _), Is.False);
        }

        [Test]
        public void WhoeverHelpsSomebodyUp_IsSeen_ButOnlyFromThreeOn()
        {
            Assert.That(BossPrey.Helps(new[] { At(0, Vector2.zero, false), At(1, Vector2.right) }, out _), Is.False, "Whoever is left of two is its target anyway.");
            Assert.That(BossPrey.Helps(new[] { At(0, Vector2.zero, false), At(1, Vector2.right * 8f), At(2, Vector2.up * 1.5f) }, out int helper), Is.True);
            Assert.That(helper, Is.EqualTo(2));
            Assert.That(BossPrey.Helps(new[] { At(0, Vector2.zero, false), At(1, Vector2.right * 8f), At(2, Vector2.up * 5f) }, out _), Is.False);
            Assert.That(BossPrey.Helps(Spread(3), out _), Is.False, "Nobody is down.");

            var vitals = AssetDatabase.LoadAssetAtPath<PlayerVitalsConfig>("Assets/Echo/Config/PlayerVitals.asset");
            Assert.That(BossPrey.HelpReach, Is.GreaterThanOrEqualTo(vitals.ReviveRadius), "It sees everybody who helps.");
        }

        [Test]
        public void EachOfThreeAndFour_IsHunted([Values("Stag", "Ram", "Pangolin", "Hare")] string boss, [Values(3, 4)] int players)
        {
            List<BossTarget> party = Spread(players);
            (Action tick, Func<int> target) = Hunt(boss, () => party);
            var times = new int[players];
            int last = -1;
            for (float t = 0f; t < 120f; t += Step)
            {
                tick();
                int now = target();
                if (now >= 0 && now != last)
                {
                    times[now]++;
                }

                last = now;
            }

            Assert.That(times.Min(), Is.GreaterThanOrEqualTo(3), $"How often it turned to each: {string.Join(", ", times)}");
        }

        [Test]
        public void WhoeverHelpsAThirdUp_HasItAfterThem([Values("Stag", "Ram", "Pangolin", "Hare")] string boss)
        {
            var party = new List<BossTarget> { At(0, new Vector2(-6f, -6f), false), At(1, new Vector2(7f, 6f)), At(2, new Vector2(-6f, -7.5f)) };
            (Action tick, Func<int> target) = Hunt(boss, () => party);
            Until(() => target() >= 0, tick, 20f, "It goes for somebody");
            Assert.That(target(), Is.EqualTo(2));
        }

        /// <summary>With rows of attacks, as in the game.</summary>
        (Action, Func<int>) Hunt(string boss, Func<List<BossTarget>> party)
        {
            switch (boss)
            {
                case "Stag":
                    StagBrain stag = Stag(out _);
                    stag.Chain.Set();
                    return (() => { stag.Tick(Step, party()); stag.TickWood(Step, party()); }, () => stag.TargetId);
                case "Ram":
                    RamBrain ram = Ram(out _);
                    ram.Chain.Set();
                    return (() => { ram.Tick(Step, party()); ram.TickSlides(Step, party()); }, () => ram.TargetId);
                case "Pangolin":
                    PangolinBrain pangolin = Pangolin(out _);
                    pangolin.Chain.Set();
                    return (() => pangolin.Tick(Step, party()), () => pangolin.TargetId);
                default:
                    MillHareBrain hare = Hare(out _);
                    hare.Chain.Set();
                    return (() => hare.Tick(Step, party()), () => hare.TargetId);
            }
        }

        // ---- Openings -------------------------------------------------------------------------------------------------------------

        [TestCase(1, 0, false)]
        [TestCase(2, 0, false)]
        [TestCase(3, 0, true)]
        [TestCase(4, 0, true)]
        [TestCase(4, 1, true)]
        [TestCase(4, 2, false)]
        [TestCase(3, 1, false)]
        public void OnlyWithThreeOrMoreOnTheirFeet_ItStandsOpenLonger(int players, int down, bool longer)
        {
            RamBrain ram = Ram(out RamConfig ramConfig);
            ram.Tick(Step, Spread(players, down));
            Assert.That(ram.SkidFor, Is.EqualTo(ramConfig.SkidOpen * (longer ? ramConfig.ManyOpen : 1f)).Within(0.001f));

            StagBrain stag = Stag(out StagConfig stagConfig);
            stag.Tick(Step, Spread(players, down));
            Assert.That(stag.LandFor, Is.EqualTo(stagConfig.LandOpen * (longer ? stagConfig.ManyOpen : 1f)).Within(0.001f));
        }

        [Test]
        public void TheBulwark_RecoversLonger_AndItsGuardHoldsMore_AgainstMany([Values(2, 3, 4)] int players)
        {
            var config = Config<BossConfig>();
            var brain = new BossBrain(config, Vector2.up);
            brain.Begin(1, players);
            brain.Standing = players;
            float holds = config.Poise * players / 2f;
            Assert.That(brain.Poise, Is.EqualTo(holds).Within(0.001f), "As much for each as for each of two.");
            Assert.That(brain.TakePoiseDamage(holds - 1f), Is.False);
            Assert.That(brain.TakePoiseDamage(2f), Is.True);

            brain = new BossBrain(config, Vector2.up) { Standing = players };
            var near = new EnemySenses(true, new Vector2(0f, 2f));
            Until(() => brain.State == BossState.Recover && !brain.Chain.IsRunning, () => brain.Tick(Step, near, 1f), 10f, "Its row is over");
            Assert.That(brain.RecoverTime, Is.EqualTo(config.SweepRecover * brain.Chain.OpenShare * (players > 2 ? config.ManyOpen : 1f)).Within(0.001f));
        }

        [Test]
        public void HealthThatDidNotGrow_GrowsLikeTheOthers()
        {
            float[] woodcutter = Enumerable.Range(1, 4).Select(players => BossNumbers.Health(110f, 0f, players)).ToArray();
            Assert.That(woodcutter, Is.EqualTo(new[] { 110f, 110f, 137.5f, 165f }).Within(0.01f));
        }

        // ---- The Clockhorn Ram -------------------------------------------------------------------------------------------------

        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 4)]
        public void ItsStamp_ShakesRocksLoose_NearEachOfThoseItIsNotAfter(int players, int rocks)
        {
            RamBrain ram = Ram(out RamConfig config);
            Until(() => ram.Phase == RamPhase.Stalk, () => ram.Tick(Step, Spread(players)), 20f, "It stalks");

            // All of them before it, out of reach of its hooves.
            List<BossTarget> Before() => Enumerable.Range(0, players).Select(i =>
            {
                float turn = (ram.Heading + new[] { -25f, 25f, -65f, 65f }[i]) * Mathf.Deg2Rad;
                return At(i, Vector2.ClampMagnitude(ram.Position + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * 6f, 14f));
            }).ToList();

            ram.Hurt(config.Temper, 0);
            ram.Tick(Step, Before());
            Assert.That(ram.Phase, Is.EqualTo(RamPhase.Stamp), "It has had enough.");
            List<BossTarget> party = Before();
            Until(() => ram.Events.Any(one => one.Kind == RamEventKind.Hooves), () => ram.Tick(Step, party = Before()), 4f, "Its hooves come down");
            RamEvent[] loose = ram.Events.Where(one => one.Kind == RamEventKind.RockLoose && one.Index < 0).ToArray();
            Assert.That(loose.Length, Is.EqualTo(rocks));
            if (players > 2)
            {
                foreach (BossTarget player in party.Where(player => player.Id != ram.TargetId))
                {
                    var at = new Vector2(player.Position.x, player.Position.z);
                    Assert.That(loose.Min(rock => (rock.At - at).magnitude), Is.LessThan(4f), $"Player {player.Id} has one to look out for.");
                }
            }
        }

        [TestCase(2, 2, 0)]
        [TestCase(4, 0, 0)]
        [TestCase(4, 2, 2)]
        public void ItsRuns_ShakeRocksLooseToo_OnlyInADenserFightAgainstMany(int players, int pressure, int rocks)
        {
            RamBrain ram = Ram(out _);
            ram.Pressure = pressure;
            Until(() => ram.Events.Any(one => one.Kind == RamEventKind.Launch), () => ram.Tick(Step, Spread(players)), 60f, "It runs");
            Assert.That(ram.Events.Count(one => one.Kind == RamEventKind.RockLoose), Is.EqualTo(rocks));
        }

        // ---- The Kiln Pangolin -------------------------------------------------------------------------------------------------

        [TestCase(2, 8, 10)]
        [TestCase(3, 9, 11)]
        [TestCase(4, 12, 15)]
        public void ItThrowsBladesForEveryone_AndIsBareOnlyWithAsManyMoreGone(int players, int blades, int bare)
        {
            PangolinBrain pangolin = Pangolin(out _);
            List<BossTarget> party = Spread(players);
            Until(() => pangolin.Blades.Out > 0, () => pangolin.Tick(Step, party), 60f, "It throws");
            Assert.That(pangolin.Blades.Out, Is.EqualTo(blades));
            Assert.That(pangolin.ToBare, Is.EqualTo(bare));
        }

        [Test]
        public void AmongThreeAndFour_ABladeGoesStraightAtEach([Values(3, 4)] int players)
        {
            var config = Config<PangolinConfig>();
            var blades = new PangolinBlades(config, new RamCourt(Vector2.zero, 16.7f, new Vector2[0], new float[0], new float[0]));
            var from = new Vector2(1f, 0f);
            blades.Throw(from, Corners.Take(players).ToList(), Mathf.Max(config.Blades, config.BladesEach * players));
            foreach (Vector2 aim in Corners.Take(players))
            {
                Assert.That(Enumerable.Range(0, blades.Count).Any(i => Vector2.Angle(blades.Way(i), aim - from) < 0.5f), Is.True, $"At {aim}");
            }
        }

        [TestCase(2, 1f)]
        [TestCase(4, 2f)]
        public void WhileItsBladesGrow_AsMuchOfEachIsNeededToFellIt(int players, float times)
        {
            PangolinBrain pangolin = Pangolin(out PangolinConfig config);
            List<BossTarget> party = Enumerable.Range(0, players).Select(i => At(i, Corners[i] * 1.5f)).ToList();
            Until(() =>
            {
                for (int i = 0; i < pangolin.Blades.Count && pangolin.Blades.Broken < 6; i++)
                {
                    if (pangolin.Blades.State(i) == BladeState.Stands)
                    {
                        pangolin.BreakBlade(i);
                    }
                }

                return pangolin.Phase == PangolinPhase.Regrow && pangolin.PhaseTime > 0.2f;
            }, () => pangolin.Tick(Step, party), 120f, "It grows them again");
            pangolin.Hurt(config.RegrowStop * times - 1f, 0);
            Assert.That(pangolin.Phase, Is.EqualTo(PangolinPhase.Regrow));
            pangolin.Hurt(2f, 1);
            Assert.That(pangolin.Phase, Is.EqualTo(PangolinPhase.Reel));
        }

        // ---- The Mill Hare -----------------------------------------------------------------------------------------------------

        [TestCase(2, 0)]
        [TestCase(3, 2)]
        [TestCase(4, 4)]
        public void ItsStones_FlyInAWiderFan(int players, int more)
        {
            MillHareBrain hare = Hare(out MillHareConfig config);
            List<BossTarget> far = Enumerable.Range(0, players).Select(i => At(i, Corners[i] * 4f)).ToList();
            Until(() => hare.Flying.Count > 0, () => hare.Tick(Step, far), 90f, "It kicks stones");
            Assert.That(hare.Flying.Count, Is.EqualTo(config.Stones + more));
        }

        [Test]
        public void SomebodyElsesBlows_DoNotDriveItOn_WithFour_AsAnyDoWithTwo()
        {
            float pause = 0f;
            float LongestStand(int players)
            {
                MillHareBrain hare = Hare(out MillHareConfig config);
                pause = config.IdlePause;
                List<BossTarget> party = Spread(players);
                float longest = 0f;
                for (float t = 0f; t < 60f; t += Step)
                {
                    hare.Tick(Step, party);
                    hare.Hurt(1f, (Mathf.Max(0, hare.TargetId) + 1) % players);
                    longest = hare.Phase == HarePhase.Idle && hare.Leaps > 0 ? Mathf.Max(longest, hare.PhaseTime) : longest;
                }

                return longest;
            }

            Assert.That(LongestStand(2), Is.LessThan(pause * 0.6f), "It never stands still.");
            Assert.That(LongestStand(4), Is.GreaterThan(pause * 0.9f), "It takes its time.");
        }

        // ---- The Woodcutter ----------------------------------------------------------------------------------------------------

        [Test]
        public void HeTakesLessTimeBetweenTwoStrokes_WithThreeOnTheirFeet()
        {
            int Strokes(bool third)
            {
                var brain = new WoodcutterBrain(Config<WoodcutterConfig>(), Vector3.zero, Vector3.back, new[] { new Vector3(0f, 0f, 4f) });

                // The third only looks on from where he can't get at them: everything else stays the same.
                var party = new List<BossTarget> { At(0, new Vector2(0f, -1.6f)), At(1, new Vector2(1.8f, -0.4f)), At(2, new Vector2(0f, -14f), third) };
                for (float t = 0f; t < 60f; t += Step)
                {
                    brain.Tick(Step, party);
                }

                return brain.Strokes;
            }

            Assert.That(Strokes(third: true), Is.GreaterThan(Strokes(third: false)));
        }

        // ---- The crabs ---------------------------------------------------------------------------------------------------------

        [Test]
        public void AgainstFour_APairGoesForOne_TheThirdForAnother_AndEveryoneHasTheirTurn()
        {
            var plan = new CrabPackPlan(Config<CrabPackConfig>());
            var at = new[] { new Vector2(-3f, 1f), new Vector2(3f, 1f), new Vector2(0f, -2f) };
            List<BossTarget> party = Spread(4);
            var victims = new List<int>();
            bool was = false;
            for (float t = 0f; t < 31f; t += Step)
            {
                List<PackOrder> orders = plan.Tick(Step, at.Select((place, i) => new PackCrab(i, place)).ToList(), party).ToList();
                foreach (PackOrder order in orders.Where(order => order.Place.HasValue))
                {
                    at[order.Crab] = Vector2.MoveTowards(at[order.Crab], order.Place.Value, 3.7f * order.Haste * Step);
                }

                Assert.That(orders.Count, Is.EqualTo(3));
                Assert.That(orders.Select(order => order.Player).Distinct().Count(), Is.EqualTo(plan.Pincer ? 2 : 3));
                if (plan.Pincer)
                {
                    Assert.That(orders.Count(order => order.Player == plan.Victim), Is.EqualTo(2));
                    int?[] aims = { plan.AimOf(0, party), plan.AimOf(1, party) };
                    Assert.That(aims.Distinct().Count(), Is.EqualTo(2), "Two that shoot take two different ones.");
                    Assert.That(aims, Has.None.EqualTo(plan.Victim));
                    Assert.That(orders.Any(order => order.Player == aims[0]), Is.False, "First somebody no crab has.");
                }

                if (plan.Pincer && !was)
                {
                    victims.Add(plan.Victim);
                }

                was = plan.Pincer;
            }

            Assert.That(victims.Count, Is.EqualTo(4));
            Assert.That(victims.Distinct().Count(), Is.EqualTo(4), string.Join(", ", victims));
        }

        [Test]
        public void AgainstTwo_WhoeverShoots_StillAimsAtTheOther()
        {
            var plan = new CrabPackPlan(Config<CrabPackConfig>());
            var crabs = new[] { new PackCrab(0, new Vector2(-3f, 3f)), new PackCrab(1, new Vector2(3f, 3f)) };
            List<BossTarget> party = Spread(2);
            Until(() => plan.Pincer, () => plan.Tick(Step, crabs, party), 5f, "Both go for one");
            Assert.That(plan.AimOf(0, party), Is.EqualTo(1 - plan.Victim));
            Assert.That(plan.AimOf(1, party), Is.EqualTo(1 - plan.Victim));
        }
    }
}
