using System.Linq;
using Echo.Capital;
using Echo.Valley;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The riddles from the Buried Pass on with three and four: how many hands they want, whose, and that one and two find them as they were.</summary>
    public class RiddleHandsTests
    {
        const float Step = 1f / 60f;

        T Config<T>() where T : ScriptableObject
        {
            var config = ScriptableObject.CreateInstance<T>();
            _made.Add(config);
            return config;
        }

        readonly System.Collections.Generic.List<Object> _made = new System.Collections.Generic.List<Object>();

        [TearDown]
        public void TearDown()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        // ---- places for hands ------------------------------------------------------------------------------------------------

        [Test]
        public void EachPlace_HasOneOfThem_AndNobodyHasTwo()
        {
            var places = new HandPlaces(4);
            places.Tick(2, 3, (one, place) => one == 1);
            Assert.That(places.Held, Is.EqualTo(1), "They are near both, but have only two hands.");
            Assert.That(places.AreAllHeld, Is.False);
            places.Tick(2, 3, (one, place) => one >= 1);
            Assert.That(places.AreAllHeld, Is.True);
            Assert.That(new[] { places.HolderOf(0), places.HolderOf(1) }, Is.EqualTo(new[] { 1, 2 }));

            places.Tick(2, 3, (one, place) => true);
            Assert.That(places.HolderOf(0), Is.EqualTo(1), "Whoever has it keeps it when somebody else comes.");
            places.Tick(2, 3, (one, place) => one != 1);
            Assert.That(places.HolderOf(0), Is.Zero, "They have gone, and the next takes it.");
        }

        [Test]
        public void WhereNobodyIsWanted_ItIsNeverHeldUp()
        {
            var places = new HandPlaces(4);
            places.Tick(0, 4, (one, place) => true);
            Assert.That(places.AreAllHeld, Is.True);
            Assert.That(places.HolderOf(0), Is.EqualTo(HandPlaces.Nobody));
            places.Tick(2, 4, (one, place) => one == place);
            places.Tick(1, 4, (one, place) => one == place);
            Assert.That(places.Held, Is.EqualTo(1), "Somebody fell: fewer are wanted now.");
            Assert.That(places.HolderOf(1), Is.EqualTo(HandPlaces.Nobody));
            places.Tick(2, 1, (one, place) => one == place);
            Assert.That(places.HolderOf(1), Is.EqualTo(HandPlaces.Nobody), "Nor by somebody who doesn't play any more.");
        }

        [Test]
        public void OneAndTwo_AreNeverAskedForMoreHands([Values(0, 1, 2, 3, 4)] int standing)
        {
            Assert.That(HandPlaces.LeftOver(standing, 2), Is.EqualTo(standing > 2 ? standing - 2 : 0));
        }

        // ---- the Buried Pass -------------------------------------------------------------------------------------------------

        GaleRoad Road(GaleConfig config) => new GaleRoad(config, new[] { Vector3.zero, new Vector3(0f, 2f, 60f) });

        [Test]
        public void TheWagon_WithTooFewAtIt_StandsButDoesntSlip()
        {
            var config = Config<GaleConfig>();
            GaleRoad road = Road(config);
            for (float t = 0f; t < 4f; t += Step)
            {
                road.Tick(Step, true, slips: true, pushed: true);
            }

            float got = road.Wagon;
            Assert.That(got, Is.GreaterThan(config.HalfLength + 4f));
            for (float t = 0f; t < 5f; t += Step)
            {
                road.Tick(Step, true, slips: true, pushed: false);
            }

            Assert.That(road.Wagon, Is.EqualTo(got), "One keeps it where it is.");
            for (float t = 0f; t < 5f; t += Step)
            {
                road.Tick(Step, false, slips: true, pushed: false);
            }

            Assert.That(road.Wagon, Is.LessThan(got), "With nobody there it slips.");
        }

        [Test]
        public void Snowballs_ComeThickerTheMoreCanBreakThem()
        {
            var config = Config<GaleConfig>();
            GaleRoad road = Road(config);
            var run = new SnowballRun(config, road, 3);
            Assert.That(new[] { 2, 3, 4 }.Select(run.Together), Is.EqualTo(new[] { 1, 2, 2 }));
            road.Finish();
            Assert.That(new[] { 2, 3, 4 }.Select(run.Together), Is.EqualTo(new[] { 2, 2, 3 }));

            road = Road(config);
            for (float t = 0f; t < 20f; t += Step)
            {
                road.Tick(Step, true);
            }

            run = new SnowballRun(config, road, 3);
            for (float t = 0f; t < 20f && run.Balls.Count == 0; t += Step)
            {
                run.Tick(Step, true, 4);
            }

            Assert.That(run.Balls.Count, Is.EqualTo(3));
            Assert.That(run.Balls.Select(ball => ball.Along).Distinct().Count(), Is.EqualTo(3), "Side by side");
            Assert.That(run.Balls.Select(ball => ball.Wait).Distinct().Count(), Is.EqualTo(3), "and one after the other: no wall of them.");
        }

        // ---- Ashforge --------------------------------------------------------------------------------------------------------

        /// <summary>The field's own channels: 1 and 2 both lead on to 3.</summary>
        static SlagWork Slag(bool joined) => new SlagWork(new[] { new Vector2Int(0, 1), new Vector2Int(0, 2), new Vector2Int(1, 3), new Vector2Int(2, 3), new Vector2Int(3, 4) }, 0.5f)
        {
            Hold = 1f, Spit = 0.4f, SpitRest = 1.3f, AreArmsJoined = joined,
        };

        static bool[] At(params int[] held) => Enumerable.Range(0, 5).Select(held.Contains).ToArray();

        [Test]
        public void TwoChannelsThatMeet_WantBothTheirValves_FromThreePlayersOn()
        {
            SlagWork slag = Slag(joined: true);
            Assert.That(Enumerable.Range(0, slag.Channels).Where(slag.IsArm), Is.EqualTo(new[] { 2, 3 }));
            int solid = 0;
            for (float t = 0f; t < 6f; t += Step)
            {
                slag.Tick(Step, At(1));
                Assert.That(slag.IsSolid(0), Is.True, "Back to where they came from it is as ever.");
                Assert.That(slag.IsSolid(3), Is.False);
                solid += slag.IsSolid(2) ? 1 : 0;
            }

            Assert.That(solid * Step, Is.InRange(0.5f, 2.5f), "One valve alone only spits: too short to cross, but one sees that something is missing.");
            slag.Tick(Step, At(1, 2));
            Assert.That(slag.IsSolid(2) && slag.IsSolid(3), Is.True);
            for (float t = 0f; t < 3f; t += Step)
            {
                slag.Tick(Step, At(1, 2));
                Assert.That(slag.IsSolid(2) && slag.IsSolid(3), Is.True);
            }

            for (float t = 0f; t < 3f; t += Step)
            {
                slag.Tick(Step, At(3));
                Assert.That(slag.IsSolid(2) && slag.IsSolid(3) && slag.IsSolid(4), Is.True, "Whoever is over there lets the others come.");
            }
        }

        [Test]
        public void ForTwo_OneValveIsEnough_AsEver()
        {
            SlagWork slag = Slag(joined: false);
            for (float t = 0f; t < 3f; t += Step)
            {
                slag.Tick(Step, At(1));
                Assert.That(slag.IsSolid(2), Is.True);
                Assert.That(slag.IsSolid(3), Is.False);
            }
        }

        [Test]
        public void NoMetalRuns_WhileTheTapOrTheRightMouldIsntHeld()
        {
            var config = Config<AshforgeConfig>();
            var ring = new LadleRing(config, 90f, new[] { 20f, 170f }, 0) { Together = true, IsHeld = false };
            for (float t = 0f; t < 40f; t += Step)
            {
                Drive(ring, 90f, config.SettleAngle);
                ring.Tick(Step);
            }

            Assert.That(ring.Metal, Is.Zero, "It hangs under the tap, and nobody opens it.");
            Assert.That(ring.IsFilling, Is.False);
            ring.IsHeld = true;
            for (float t = 0f; t < config.FillTime + 1f && ring.Metal < 1f; t += Step)
            {
                ring.Tick(Step);
            }

            Assert.That(ring.Metal, Is.EqualTo(1f));
            ring.IsHeld = false;
            LadleEvent tips = LadleEvent.None;
            for (float t = 0f; t < 30f; t += Step)
            {
                Drive(ring, 20f, config.SettleAngle);
                tips = ring.Tick(Step);
                Assert.That(tips, Is.EqualTo(LadleEvent.None));
            }

            ring.IsHeld = true;
            for (float t = 0f; t < 5f && ring.PouringInto < 0; t += Step)
            {
                ring.Tick(Step);
            }

            Assert.That(ring.PouringInto, Is.Zero);
            for (float t = 0f; t < config.PourTime * 0.5f; t += Step)
            {
                ring.Tick(Step);
            }

            float left = ring.Metal;
            ring.IsHeld = false;
            ring.Tick(1f);
            Assert.That(ring.Metal, Is.EqualTo(left), "It waits for them, and nothing is lost.");
            ring.IsHeld = true;
            LadleEvent last = LadleEvent.None;
            for (float t = 0f; t < config.PourTime && last == LadleEvent.None; t += Step)
            {
                last = ring.Tick(Step);
            }

            Assert.That(last, Is.EqualTo(LadleEvent.Poured));
        }

        [Test]
        public void TheWrongMould_TakesItWithoutAnybody()
        {
            var config = Config<AshforgeConfig>();
            var ring = new LadleRing(config, 90f, new[] { 20f, 170f }, 0) { Together = true };
            for (float t = 0f; t < 60f && ring.Metal < 1f; t += Step)
            {
                Drive(ring, 90f, config.SettleAngle);
                ring.Tick(Step);
            }

            ring.IsHeld = false;
            LadleEvent last = LadleEvent.None;
            for (float t = 0f; t < 60f && last != LadleEvent.Spoiled; t += Step)
            {
                Drive(ring, 170f, config.WrongAngle);
                last = ring.Tick(Step);
            }

            Assert.That(last, Is.EqualTo(LadleEvent.Spoiled));
        }

        static void Drive(LadleRing ring, float place, float near)
        {
            float left = Mathf.DeltaAngle(ring.Bearing, place), off = Mathf.Abs(left);
            if (off > near && Mathf.Abs(ring.Spin) < 4f && ring.PouringInto < 0)
            {
                ring.Strike(Mathf.Sign(left) * (off < near + 11f ? 0.02f : 1f), off > 95f);
            }
        }

        // ---- Fenlight --------------------------------------------------------------------------------------------------------

        static void Take(FlameWork flame, int who)
        {
            for (float t = 0f; t < 3f && !flame.Offer(who, Step); t += Step)
            {
                flame.Tick(Step);
            }

            Assert.That(flame.Bearer, Is.EqualTo(who));
        }

        static void Pass(FlameWork flame, int to)
        {
            flame.Throw();
            Assert.That(flame.Catch(to), Is.True);
        }

        static void Carry(FlameWork flame, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                flame.Tick(Step);
            }
        }

        [Test]
        public void WithTwo_TheLightBurnsAsLongAsSomebodyCarriesIt([Values(1, 2)] int players)
        {
            var flame = new FlameWork(Config<FenlightConfig>()) { Alone = players < 2 };
            flame.Among(Enumerable.Range(0, players).ToArray());
            Take(flame, 0);
            Carry(flame, 60f);
            Assert.That(flame.Phase, Is.EqualTo(FlamePhase.Carried));
            Assert.That(flame.Life, Is.EqualTo(1f));
        }

        [Test]
        public void WithThree_ItGoesRound_AndOnlyFreshHandsMakeItBurnWell()
        {
            var config = Config<FenlightConfig>();
            var flame = new FlameWork(config);
            flame.Among(new[] { 0, 1, 2 });
            Take(flame, 0);
            Carry(flame, config.HandTime * 0.6f);
            Assert.That(flame.Life, Is.EqualTo(0.4f).Within(0.02f), "It burns down in the same hands.");
            Pass(flame, 1);
            Assert.That(flame.Life, Is.EqualTo(1f).Within(0.001f));
            Assert.That(flame.HasHadIt(0) && flame.HasHadIt(1) && !flame.HasHadIt(2), Is.True);

            Carry(flame, config.HandTime * 0.5f);
            Pass(flame, 0);
            Assert.That(flame.Life, Is.EqualTo(0.5f).Within(0.02f), "They have had it: they carry on what is left.");
            Pass(flame, 2);
            Assert.That(flame.Life, Is.EqualTo(1f).Within(0.001f));
            Assert.That(flame.HasHadIt(0) || flame.HasHadIt(1), Is.False, "Once round: now it is anybody's turn again but theirs.");
            Assert.That(flame.HasHadIt(2), Is.True);

            Carry(flame, config.HandTime + 0.1f);
            Assert.That(flame.Phase, Is.EqualTo(FlamePhase.Out));
            Assert.That(flame.Bearer, Is.EqualTo(-1));
            Assert.That(flame.Losses, Is.EqualTo(1));
        }

        [Test]
        public void AtAFire_AndInAFight_NobodyHasToHandItOn()
        {
            var config = Config<FenlightConfig>();
            var flame = new FlameWork(config);
            flame.Among(new[] { 0, 1, 2, 3 });
            Take(flame, 3);
            Carry(flame, config.HandTime * 0.9f);
            flame.Kindle();
            Assert.That(flame.Life, Is.EqualTo(1f));
            Carry(flame, config.HandTime * 0.9f);
            flame.Quick = true;
            Carry(flame, 60f);
            Assert.That(flame.Phase, Is.EqualTo(FlamePhase.Carried), "The Heron's court has rules of its own.");
            flame.Quick = false;
            flame.Among(new[] { 3, 1 });
            Carry(flame, 60f);
            Assert.That(flame.Phase, Is.EqualTo(FlamePhase.Carried), "Two of them lie on the ground: it isn't harder for the two who are left.");
        }

        [Test]
        public void AWheel_TakesTwoToTurn_AndOneToKeep()
        {
            var work = new LagoonWork(2, 1f, 1f) { Hold = 2f };
            var none = new[] { false, false };
            var one = new[] { true, false };
            for (float t = 0f; t < 1.1f; t += Step)
            {
                work.Tick(Step, one, one);
            }

            Assert.That(work.Turned(0), Is.EqualTo(1f));
            for (float t = 0f; t < 20f; t += Step)
            {
                work.Tick(Step, none, one);
            }

            Assert.That(work.Turned(0), Is.EqualTo(1f), "One stays, and the others go ahead.");
            for (float t = 0f; t < 1.9f; t += Step)
            {
                work.Tick(Step, none, none);
            }

            Assert.That(work.Turned(0), Is.EqualTo(1f), "Then it holds as long as ever.");
            for (float t = 0f; t < 1f; t += Step)
            {
                work.Tick(Step, none, none);
            }

            Assert.That(work.Turned(0), Is.LessThan(0.7f));
        }

        // ---- the Lost Valley -------------------------------------------------------------------------------------------------

        [Test]
        public void EachOfThem_StandsForOneGuest([Values(3, 4)] int players)
        {
            var config = Config<ValleyConfig>();
            var queue = new GuestQueue(config, 4);
            queue.Tick(Step, players, _ => GuestQueue.Nobody);
            Assert.That(Enumerable.Range(0, 4).Count(queue.IsOpen), Is.EqualTo(players));

            for (float t = 0f; t < config.GuestTimeEach + 0.1f; t += Step)
            {
                queue.Tick(Step, players, place => place == 1 ? 0 : GuestQueue.Nobody);
            }

            Assert.That(queue.Served, Is.EqualTo(1));
            Assert.That(queue.ServedBy(1), Is.Zero);
            Assert.That(queue.Whole, Is.EqualTo(1f / players).Within(0.001f));
            for (float t = 0f; t < config.GuestTimeEach + 0.1f; t += Step)
            {
                queue.Tick(Step, players, place => place == 0 ? 0 : GuestQueue.Nobody);
            }

            Assert.That(queue.Served, Is.EqualTo(1), "They have had their turn.");
            for (float t = 0f; t < config.GuestTimeEach + 0.1f; t += Step)
            {
                queue.Tick(Step, players, place => place == 0 ? 1 : place < players ? place : GuestQueue.Nobody);
            }

            Assert.That(queue.Served, Is.EqualTo(players), "The others all at once.");
            Assert.That(queue.IsDone, Is.True);
            Assert.That(Enumerable.Range(0, 4).Any(queue.IsOpen), Is.False);
        }

        [Test]
        public void WhenSomebodyLeaves_TheirGuestGoesToo()
        {
            var config = Config<ValleyConfig>();
            var queue = new GuestQueue(config, 4);
            for (float t = 0f; t < config.GuestTimeEach + 0.1f; t += Step)
            {
                queue.Tick(Step, 4, place => place < 3 ? place : GuestQueue.Nobody);
            }

            Assert.That(queue.IsDone, Is.False);
            queue.Tick(Step, 3, _ => GuestQueue.Nobody);
            Assert.That(queue.IsDone, Is.True);
        }

        // ---- the Old Capital -------------------------------------------------------------------------------------------------

        [Test]
        public void TheKnot_TakesTurns_FromThreePlayersOn()
        {
            var config = Config<CapitalConfig>();
            var scales = new Scales(config);
            for (float t = 0f; t < 10f; t += Step)
            {
                scales.Tick(Step, 1f, 4f);
            }

            Assert.That(scales.Cut(0, false, 2, inTurns: true), Is.True);
            Assert.That(scales.LastHand(0), Is.EqualTo(2));
            Assert.That(scales.Cut(0, false, 2, inTurns: true), Is.False, "It has drawn tight against them.");
            Assert.That(scales.Cut(0, false, 0, inTurns: true), Is.True);
            Assert.That(scales.Cut(0, false, 2, inTurns: true), Is.True);
            Assert.That(scales.Cut(0, false, 2), Is.True, "For two, one hand is enough.");
            Assert.That(scales.Strands(0), Is.EqualTo(config.Strands - 4));
        }

        [Test]
        public void ForThree_OneAndAHeavyGuest_LiftTwo_AndForFour_TwoAndAHeavyGuest()
        {
            var config = Config<CapitalConfig>();
            foreach (int players in new[] { 3, 4 })
            {
                var scales = new Scales(config);
                for (float t = 0f; t < 10f; t += Step)
                {
                    scales.Tick(Step, 2f * config.PlayerWeight, (players - 2) * config.PlayerWeight + config.HeavyWeight);
                }

                Assert.That(scales.Reaches(0, players == 3), Is.True, $"{players} players");
            }
        }

        [Test]
        public void TheFinger_PressesDownAgain_WhenNobodyKeepsItUp()
        {
            var config = Config<CapitalConfig>();
            var hand = new ClutchedHand(config);
            for (int i = 0; i < config.PillarBlows; i++)
            {
                Assert.That(hand.StrikePillar(0), Is.True);
            }

            Wait(hand, 5f, false);
            Assert.That(hand.IsBare(0), Is.False);
            Wait(hand, config.FingerTime + 0.1f, true);
            Assert.That(hand.StrikeRing(0), Is.True);
            Wait(hand, config.FingerTime * 0.5f, false);
            Assert.That(hand.StrikeRing(0), Is.False);
            Wait(hand, config.FingerTime + 0.1f, true);
            for (int i = 1; i < config.RingBlows; i++)
            {
                Assert.That(hand.StrikeRing(0), Is.True, "What was struck before still counts.");
            }

            Assert.That(hand.Turn, Is.EqualTo(1));
            Assert.That(hand.Curl(0), Is.EqualTo(1f), "Once its ring is broken it stays up.");
        }

        static void Wait(ClutchedHand hand, float seconds, bool isHeld)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                hand.Tick(Step, isHeld);
            }
        }

        // ---- things to find --------------------------------------------------------------------------------------------------

        [Test]
        public void TheSave_KnowsWhichOfFourFoundWhat()
        {
            var finders = new[] { 3, -1, 2, 0, 1, 3, 2, -1, 0, 3 };
            Assert.That(finders.Length, Is.EqualTo(FindMarks.Most));
            int done = 0;
            for (int i = 0; i < finders.Length; i++)
            {
                done |= FindMarks.Of(i, finders[i], isOut: i == 7);
            }

            Assert.That(done, Is.GreaterThan(0));
            Assert.That(Enumerable.Range(0, finders.Length).Select(i => FindMarks.Finder(done, i)), Is.EqualTo(finders));
            Assert.That(Enumerable.Range(0, finders.Length).Where(i => FindMarks.IsOut(done, i)), Is.EqualTo(new[] { 7 }));
        }

        [Test]
        public void WhatOneAndTwoHaveSaved_StillMeansTheSame()
        {
            const int saved = 1 | 2 << 2 | 3 << 6;
            Assert.That(Enumerable.Range(0, 5).Select(i => FindMarks.Finder(saved, i)), Is.EqualTo(new[] { 0, 1, -1, -1, -1 }));
            Assert.That(FindMarks.IsOut(saved, 3), Is.True);
            Assert.That(FindMarks.Of(0, 0, false) | FindMarks.Of(1, 1, true) | FindMarks.Of(3, -1, true), Is.EqualTo(saved));
        }

        [Test]
        public void NoStage_HasMoreToFindThanTheSaveHolds()
        {
            foreach (StageCollectibleInfo stage in StageCollectiblesCatalog.CampaignStages)
            {
                Assert.That(stage.ExpectedCount, Is.LessThanOrEqualTo(FindMarks.Most), stage.StageTitle);
            }
        }
    }
}
