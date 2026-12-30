using System.Linq;
using Echo.Capital;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The fight over the last choice with three and four: how one alone is as strong as three, whose turn it is, and who is left. And the fight for the crown.</summary>
    public class DuelSidesTests
    {
        const float Step = 0.02f;

        CapitalConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<CapitalConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>T for the throne and G for the tree, player 1 first.</summary>
        DuelBout Bout(string sides) => new DuelBout(_config, sides.Select(one => one == 'T' ? Side.HoldOn : Side.LetGo).ToArray());

        static float LifeOf(DuelBout bout, Side side) => Enumerable.Range(0, bout.Count).Where(who => bout.SideOf(who) == side).Sum(who => bout.Lives(who) * bout.Left(who));

        // ---- The choice -----------------------------------------------------------------------------------------------------

        [Test]
        public void ThreeAgree_AndTheFourthDoesnt_SoItDivides()
        {
            var choice = new LastChoice(_config, 4);
            for (int who = 0; who < 4; who++)
            {
                Assert.That(choice.IsMade, Is.False, "It takes all of them");
                Side side = who == 2 ? Side.LetGo : Side.HoldOn;
                choice.Tick(who, side, true, true, Step);
                for (float t = 0f; t < _config.SignTime + 0.1f; t += Step)
                {
                    choice.Tick(who, side, false, true, Step);
                }
            }

            Assert.That(choice.Divides, Is.True);
            Assert.That(choice.Ending, Is.EqualTo(Side.None));
            Assert.That(choice.SharedBy(4), Is.EqualTo(Side.None));
            Assert.That(choice.SharedBy(2), Is.EqualTo(Side.HoldOn), "If the last two leave, the others agree");
            choice.Win(Side.LetGo);
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
        }

        // ---- How strong they are ----------------------------------------------------------------------------------------------

        [Test]
        public void BothSides_HaveAsMuchLifeInAll([Values("TG", "TGG", "GTG", "TGGG", "TTGT", "TTGG", "GTTG")] string sides)
        {
            DuelBout bout = Bout(sides);
            Assert.That(LifeOf(bout, Side.HoldOn), Is.EqualTo(LifeOf(bout, Side.LetGo)).Within(0.001f));
            Assert.That(Enumerable.Range(0, bout.Count).Min(bout.Lives), Is.EqualTo(1f), "Nobody has less than a usual life");
        }

        [Test]
        public void OneAgainstThree_StandsAsManyBlowsAsTheyDoTogether()
        {
            float share = DuelBout.ShareOf(_config, 25f, 100f, 1f);
            int alone = 0, three = 0;
            for (DuelBout bout = Bout("TGGG"); !bout.IsOver; alone++)
            {
                bout.Hit(0, share);
                bout.Settle(Step);
            }

            for (DuelBout bout = Bout("TGGG"); !bout.IsOver; three++)
            {
                bout.Hit(Enumerable.Range(1, 3).First(bout.Stands), share);
                bout.Settle(Step);
            }

            Assert.That(alone, Is.EqualTo(three).Within(3), "Only what the last blow on each of them wasted");
        }

        [Test]
        public void OneFlask_GivesTheOneAsMuchAsThreeGiveTheOthers()
        {
            DuelBout bout = Bout("TGGG");
            for (int who = 0; who < 4; who++)
            {
                bout.Hit(who, 0.5f * bout.Lives(who));
            }

            bout.Settle(Step);
            for (int who = 0; who < 4; who++)
            {
                bout.Heal(who, 0.45f);
            }

            Assert.That(LifeOf(bout, Side.HoldOn), Is.EqualTo(LifeOf(bout, Side.LetGo)).Within(0.001f));
        }

        // ---- Whose blow reaches whom --------------------------------------------------------------------------------------------

        [Test]
        public void OnesOwnSide_IsNeverStruck()
        {
            DuelBout bout = Bout("TTGG");
            Assert.That(bout.Reaches(0, 1), Is.False);
            Assert.That(bout.Reaches(3, 2), Is.False);
            Assert.That(bout.Reaches(0, 0), Is.False);
            Assert.That(bout.Reaches(0, 2) && bout.Reaches(1, 2) && bout.Reaches(2, 0) && bout.Reaches(3, 1), Is.True);
            Assert.That(bout.Reaches(-1, 0) || bout.Reaches(4, 0), Is.False, "Nor by nobody");
        }

        [Test]
        public void AfterABlow_ItIsTheirTurnAlone_ForAMoment()
        {
            DuelBout bout = Bout("TGGG");
            Assert.That(bout.TurnOn(0), Is.EqualTo(-1));
            bout.TakeTurn(1, 0);
            Assert.That(bout.TurnOn(0), Is.EqualTo(1));
            Assert.That(bout.Reaches(1, 0), Is.True, "They may go on");
            Assert.That(bout.Reaches(2, 0) || bout.Reaches(3, 0), Is.False, "The others not yet");
            Assert.That(bout.Reaches(0, 1) && bout.Reaches(0, 2) && bout.Reaches(0, 3), Is.True, "It holds nobody back whom it protects");
            for (float t = 0f; t < _config.DuelTurn * 0.9f; t += Step)
            {
                bout.Settle(Step);
            }

            Assert.That(bout.Reaches(2, 0), Is.False);
            Assert.That(bout.TurnLeft(0), Is.InRange(0.01f, 0.2f));
            bout.Settle(_config.DuelTurn * 0.2f);
            Assert.That(bout.Reaches(2, 0) && bout.Reaches(3, 0), Is.True);
            Assert.That(bout.TurnOn(0), Is.EqualTo(-1));
        }

        [Test]
        public void OneAgainstOne_NobodyWaitsForAnything()
        {
            DuelBout bout = Bout("GT");
            bout.TakeTurn(0, 1);
            bout.TakeTurn(1, 0);
            Assert.That(bout.Reaches(0, 1) && bout.Reaches(1, 0), Is.True);
        }

        // ---- Who is left ----------------------------------------------------------------------------------------------------------

        [Test]
        public void ASide_HasLostOnlyWhenAllOfItAreDown_AndWhoeverIsDownStaysSo()
        {
            DuelBout bout = Bout("TTGG");
            bout.Hit(0, 5f);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(bout.Stands(0), Is.False);
            Assert.That(bout.Reaches(0, 2) || bout.Reaches(2, 0), Is.False, "Nor do they strike or get struck");
            Assert.That(bout.FoesOf(2), Is.EqualTo(1));
            bout.Heal(0, 1f);
            Assert.That(bout.Left(0), Is.Zero, "Nothing gets them up");
            bout.Hit(2, 5f);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            bout.Hit(1, 5f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void TheLastOfBothInOneMoment_KeepALastBit_ButNotThoseWhoLayThereBefore()
        {
            DuelBout bout = Bout("TTG");
            bout.Hit(0, 5f);
            bout.Settle(Step);
            bout.Hit(1, 5f);
            bout.Hit(2, 9f);
            Assert.That(bout.Settle(Step), Is.False);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(bout.Left(0), Is.Zero);
            Assert.That(new[] { bout.Left(1), bout.Left(2) }, Is.All.EqualTo(DuelBout.Sliver));
        }

        [Test]
        public void EverybodyReallyDown_BeginsAnew_ForAllOfThem()
        {
            DuelBout bout = Bout("TGGG");
            bout.Hit(2, 5f);
            bout.Settle(Step);
            bout.Down(0);
            bout.Down(1);
            bout.Down(3);
            Assert.That(bout.Settle(Step), Is.True);
            Assert.That(Enumerable.Range(0, 4).Select(bout.Left), Is.All.EqualTo(1f));
            Assert.That(bout.IsOver, Is.False);
        }

        [Test]
        public void OneLeavesTheGame_AndTheirSideGoesOn()
        {
            DuelBout bout = Bout("TGTG");
            bout.Down(3);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            bout.Down(3);
            bout.Down(1);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(Side.HoldOn));
        }

        // ---- Only one can be king ---------------------------------------------------------------------------------------------------

        /// <summary>1 for whoever still stands for the throne, player 1 first.</summary>
        DuelBout Crown(string stands) => DuelBout.ForTheCrown(_config, stands.Select(one => one == '1').ToArray());

        [Test]
        public void ForTheCrown_EverybodyIsAgainstEverybody_WithOneLifeEach()
        {
            DuelBout bout = Crown("1111");
            Assert.That(bout.EachForThemselves, Is.True);
            Assert.That(bout.King, Is.EqualTo(-1));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(bout.Lives(i), Is.EqualTo(1f));
                Assert.That(bout.Left(i), Is.EqualTo(1f));
                Assert.That(bout.FoesOf(i), Is.EqualTo(3));
                for (int k = 0; k < 4; k++)
                {
                    Assert.That(bout.Reaches(i, k), Is.EqualTo(i != k), $"Player {i + 1} at player {k + 1}");
                }
            }
        }

        [Test]
        public void WhoeverHadFallenBefore_HasNoPartInIt()
        {
            DuelBout bout = Crown("1010");
            Assert.That(bout.TakesPart(1) || bout.TakesPart(3) || bout.Stands(1) || bout.Stands(3), Is.False);
            Assert.That(bout.Reaches(0, 1) || bout.Reaches(1, 0), Is.False);
            Assert.That(bout.FoesOf(0), Is.EqualTo(1));
            bout.Hit(0, 5f);
            bout.Settle(Step);
            Assert.That(bout.King, Is.EqualTo(2));
            Assert.That(Enumerable.Range(0, 4).Where(bout.HasWon), Is.EqualTo(new[] { 2 }));
            Assert.That(bout.Winner, Is.EqualTo(Side.HoldOn));
        }

        [Test]
        public void AlsoForTheCrown_NobodyIsStruckByTwoAtOnce_ButWhoeverStrikesIsOpen()
        {
            DuelBout bout = Crown("111");
            bout.TakeTurn(0, 1);
            Assert.That(bout.Reaches(2, 1), Is.False, "Two don't go for the same one");
            Assert.That(bout.Reaches(0, 1), Is.True);
            Assert.That(bout.Reaches(2, 0), Is.True, "But the third can go for whoever strikes");
        }

        [Test]
        public void AllOfThemInOneMoment_KeepALastBit_AndThenThereIsExactlyOneKing()
        {
            DuelBout bout = Crown("1111");
            bout.Hit(3, 5f);
            bout.Settle(Step);
            for (int i = 0; i < 3; i++)
            {
                bout.Hit(i, 5f);
            }

            Assert.That(bout.Settle(Step), Is.False);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(Enumerable.Range(0, 4).Select(bout.Left), Is.EqualTo(new[] { DuelBout.Sliver, DuelBout.Sliver, DuelBout.Sliver, 0f }));
            bout.Hit(0, 1f);
            bout.Hit(1, 1f);
            bout.Settle(Step);
            Assert.That(bout.King, Is.EqualTo(2));
        }

        [Test]
        public void AllOfThemReallyDown_BeginsAnew_OnlyForThoseWhoTakePartAndAreStillThere()
        {
            DuelBout bout = Crown("0111");
            bout.Leave(3);
            bout.Down(1);
            bout.Down(2);
            Assert.That(bout.Settle(Step), Is.True);
            Assert.That(Enumerable.Range(0, 4).Select(bout.Left), Is.EqualTo(new[] { 0f, 1f, 1f, 0f }));
        }

        [Test]
        public void WhoeverLeaves_HasLost_AndIfNobodyOfThemIsThereAnyMore_SomebodyElseIsKing()
        {
            DuelBout bout = Crown("0111");
            bout.Leave(3);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            bout.Leave(2);
            bout.Settle(Step);
            Assert.That(bout.King, Is.EqualTo(1));

            bout = Crown("0011");
            bout.Leave(2);
            bout.Leave(3);
            bout.Settle(Step);
            Assert.That(bout.King, Is.EqualTo(0));
        }

        [Test]
        public void IfNobodyWinsIt_TheCrownComesDown_AndSomebodyTakesIt()
        {
            DuelBout bout = Crown("111");
            while (bout.CrownDown < 1f)
            {
                Assert.That(bout.Time, Is.LessThan(_config.CrownWaits + _config.CrownComes + 1f));
                Assert.That(bout.CrownDown > 0f, Is.EqualTo(bout.Time > _config.CrownWaits));
                bout.Settle(0.1f);
                Assert.That(bout.IsOver, Is.False, "Growing tired kills nobody");
            }

            bout.Take(1);
            bout.Take(2);
            Assert.That(bout.King, Is.EqualTo(1), "The first one has it");
            Assert.That(Bout("TGG").CrownDown, Is.Zero, "Side against side it hangs where it is");
        }

        [Test]
        public void HoweverItGoes_ThereIsExactlyOneKing([Values(2, 3, 4)] int players, [Values(1, 2, 3, 4, 5)] int seed)
        {
            var random = new System.Random(seed * 10 + players);
            DuelBout bout = Crown(new string('1', players));
            int blows = 0;
            for (; !bout.IsOver && blows < 5000; blows++)
            {
                for (int who = 0; who < players; who++)
                {
                    int whom = random.Next(players);
                    if (bout.Reaches(who, whom) && random.NextDouble() < 0.4)
                    {
                        bout.Hit(whom, (float)random.NextDouble() * 0.3f);
                        bout.TakeTurn(who, whom);
                    }
                }

                bout.Settle(0.1f);
            }

            Assert.That(bout.IsOver, Is.True);
            Assert.That(Enumerable.Range(0, players).Count(bout.HasWon), Is.EqualTo(1));
            Assert.That(Enumerable.Range(0, players).Count(bout.Stands), Is.EqualTo(1));
        }

        [Test]
        public void SideAgainstSide_NobodyIsKing()
        {
            DuelBout bout = Bout("TTG");
            bout.Hit(2, 9f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(Side.HoldOn));
            Assert.That(bout.King, Is.EqualTo(-1));
            Assert.That(bout.HasWon(0) && bout.HasWon(1) && !bout.HasWon(2), Is.True);
        }

        // ---- Where they stand -------------------------------------------------------------------------------------------------------

        [Test]
        public void ForTheCrown_TheyStandRoundIt_AsFarApartAsTwo_WhereTheirCornersAre([Values("11", "111", "1111", "0110", "1011")] string stands)
        {
            DuelBout bout = Crown(stands);
            Vector3[] places = Enumerable.Range(0, bout.Count).Where(bout.TakesPart).Select(who => LastDuel.PlaceOf(_config, bout, who)).ToArray();
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 next = places[(i + 1) % places.Length];
                Assert.That(places[i].magnitude, Is.LessThan(_config.DuelRadius - 1f));
                Assert.That(places[i].magnitude, Is.EqualTo(next.magnitude).Within(0.001f), "Nobody is nearer to the crown");
                Assert.That(places.Where((_, k) => k != i).Min(other => Vector3.Distance(other, places[i])), Is.EqualTo(_config.DuelApart).Within(0.001f));
            }

            Assert.That(places[0].x < 0f && places[1].x > 0f, Is.True, "The first one on the left, the second one on the right");
            Assert.That(places.Skip(2).All(place => place.z < -1f), Is.True, "And the others below them");
        }

        [Test]
        public void OneAgainstOne_TheyStandFaceToFace_InTheMiddle()
        {
            DuelBout bout = Bout("GT");
            Assert.That(LastDuel.PlaceOf(_config, bout, 0), Is.EqualTo(Vector3.right * _config.DuelApart * 0.5f));
            Assert.That(LastDuel.PlaceOf(_config, bout, 1), Is.EqualTo(Vector3.left * _config.DuelApart * 0.5f));
        }

        [Test]
        public void ARow_HasRoomForEach_InsideTheRing([Values("TGG", "TGGG", "TTTG", "TTGG", "TGTG")] string sides)
        {
            DuelBout bout = Bout(sides);
            Vector3[] places = Enumerable.Range(0, bout.Count).Select(who => LastDuel.PlaceOf(_config, bout, who)).ToArray();
            for (int i = 0; i < places.Length; i++)
            {
                Assert.That(places[i].x < 0f, Is.EqualTo(bout.SideOf(i) == Side.HoldOn), "On the side of what they fight for");
                Assert.That(Mathf.Abs(places[i].x), Is.GreaterThanOrEqualTo(_config.DuelApart * 0.5f - 0.001f));
                Assert.That(places[i].magnitude, Is.LessThan(_config.DuelRadius - 1f));
                for (int k = 0; k < i; k++)
                {
                    Assert.That(Vector3.Distance(places[i], places[k]), Is.GreaterThan(1.2f), $"Players {k + 1} and {i + 1}");
                }
            }
        }
    }
}
