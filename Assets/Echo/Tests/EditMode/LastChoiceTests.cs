using Echo.Bosses;
using Echo.Capital;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The plain rules of the end: the choice, what one sees of it beforehand, the time nobody decides in, the fight between the two, and how the friend comes in.</summary>
    public class LastChoiceTests
    {
        const float Step = 0.02f;

        CapitalConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<CapitalConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // ---- The choice -----------------------------------------------------------------------------------------------------

        /// <summary>A fresh press in a place, held for so long.</summary>
        SignChange Press(LastChoice choice, int who, Side at, float seconds)
        {
            SignChange came = choice.Tick(who, at, true, true, Step);
            for (float t = Step; t < seconds && came == SignChange.None; t += Step)
            {
                came = choice.Tick(who, at, false, true, Step);
            }

            return came;
        }

        SignChange Sign(LastChoice choice, int who, Side at) => Press(choice, who, at, _config.SignTime + 0.1f);

        [Test]
        public void StandingThere_DecidesNothing()
        {
            var choice = new LastChoice(_config, 1);
            for (float t = 0f; t < 30f; t += Step)
            {
                choice.Tick(0, Side.HoldOn, false, false, Step);
            }

            Assert.That(choice.At(0), Is.EqualTo(Side.HoldOn));
            Assert.That(choice.Sign(0), Is.EqualTo(Side.None));
            Assert.That(choice.IsMade, Is.False);
        }

        [Test]
        public void AButtonHeldFromOutside_CountsOnlyWithAFreshPress()
        {
            var choice = new LastChoice(_config, 1);
            choice.Tick(0, Side.None, true, true, Step);
            for (float t = 0f; t < 5f; t += Step)
            {
                choice.Tick(0, Side.LetGo, false, true, Step);
            }

            Assert.That(choice.Sign(0), Is.EqualTo(Side.None));
        }

        [Test]
        public void LettingGoTooSoon_SetsNoSign()
        {
            var choice = new LastChoice(_config, 1);
            Assert.That(Press(choice, 0, Side.LetGo, _config.SignTime * 0.6f), Is.EqualTo(SignChange.None));
            Assert.That(choice.Share(0), Is.EqualTo(0.6f).Within(0.05f));
            for (float t = 0f; t < 1f; t += Step)
            {
                choice.Tick(0, Side.LetGo, false, false, Step);
            }

            Assert.That(choice.Share(0), Is.Zero);
            Assert.That(choice.Sign(0), Is.EqualTo(Side.None));
        }

        [Test]
        public void TheSameSide_IsTheEnding_OnceBothHaveSetTheirSign()
        {
            var choice = new LastChoice(_config, 2);
            Assert.That(Sign(choice, 0, Side.LetGo), Is.EqualTo(SignChange.Set));
            Assert.That(choice.IsMade, Is.False, "It takes both");
            Assert.That(Sign(choice, 1, Side.LetGo), Is.EqualTo(SignChange.Set));
            Assert.That(choice.IsMade, Is.True);
            Assert.That(choice.Divides, Is.False);
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void TheSign_StaysWhenOneWalksAway()
        {
            var choice = new LastChoice(_config, 2);
            Sign(choice, 0, Side.HoldOn);
            choice.Tick(0, Side.None, false, false, Step);
            Assert.That(choice.Sign(0), Is.EqualTo(Side.HoldOn));
        }

        [Test]
        public void ASecondPress_TakesItBack_UntilTheOtherOneHasChosen()
        {
            var choice = new LastChoice(_config, 2);
            Sign(choice, 0, Side.HoldOn);
            choice.Tick(0, Side.HoldOn, false, false, Step);
            Assert.That(choice.Tick(0, Side.HoldOn, true, true, Step), Is.EqualTo(SignChange.TakenBack));
            Assert.That(choice.Sign(0), Is.EqualTo(Side.None));
            for (float t = 0f; t < 3f; t += Step)
            {
                choice.Tick(0, Side.HoldOn, false, true, Step);
            }

            Assert.That(choice.Sign(0), Is.EqualTo(Side.None), "The press that took it back doesn't set it again");
            Sign(choice, 1, Side.LetGo);
            Assert.That(choice.IsMade, Is.False);

            choice.Tick(0, Side.HoldOn, false, false, Step);
            Sign(choice, 0, Side.HoldOn);
            Assert.That(choice.IsMade, Is.True);
            choice.Tick(0, Side.HoldOn, false, false, Step);
            Assert.That(choice.Tick(0, Side.HoldOn, true, true, Step), Is.EqualTo(SignChange.None), "Now it stands");
            Assert.That(choice.Sign(0), Is.EqualTo(Side.HoldOn));
        }

        [Test]
        public void OnTheOtherSide_TheSignMovesOver()
        {
            var choice = new LastChoice(_config, 2);
            Sign(choice, 0, Side.HoldOn);
            Sign(choice, 0, Side.LetGo);
            Assert.That(choice.Sign(0), Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void DifferentSides_AreSettledByTheWinner_Once()
        {
            var choice = new LastChoice(_config, 2);
            Sign(choice, 0, Side.HoldOn);
            Sign(choice, 1, Side.LetGo);
            Assert.That(choice.Divides, Is.True);
            Assert.That(choice.Ending, Is.EqualTo(Side.None));
            choice.Win(Side.LetGo);
            choice.Win(Side.HoldOn);
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void Alone_OnesOwnSignIsEnough_AndIsSeenBeforeAnythingComesOfIt()
        {
            var choice = new LastChoice(_config, 1);
            Sign(choice, 0, Side.HoldOn);
            Assert.That(choice.Ending, Is.EqualTo(Side.HoldOn));
            Assert.That(choice.IsSeen, Is.False);
            choice.See(_config.ChoiceSeen * 0.9f);
            Assert.That(choice.IsSeen, Is.False);
            choice.See(_config.ChoiceSeen * 0.2f);
            Assert.That(choice.IsSeen, Is.True);
        }

        // ---- What one sees beforehand ---------------------------------------------------------------------------------------

        [Test]
        public void AtTheThrone_TheRingHoldsTheVioletOff_AndTheFriendTurnsRound_AndStays()
        {
            float length = _config.VisionTime;
            VisionBeats early = VisionBeats.Of(Side.HoldOn, 0.2f * length, length), late = VisionBeats.Of(Side.HoldOn, 0.75f * length, length), last = VisionBeats.Of(Side.HoldOn, 60f, length);
            Assert.That(early.Ring, Is.GreaterThan(0f));
            Assert.That(early.Friend, Is.Zero, "First the land");
            Assert.That(late.Ring, Is.EqualTo(1f));
            Assert.That(late.Turned, Is.EqualTo(1f), "He sees them");
            Assert.That(late.Offers, Is.LessThan(0.2f), "Before he holds out the kite");
            Assert.That(new[] { last.There, last.Ring, last.Friend, last.Turned, last.Offers }, Is.All.EqualTo(1f), "And all of it stays, and waits");
        }

        [Test]
        public void AtTheTree_TheCrownSinks_TheLightGoesOut_AndNothingComesAfterIt()
        {
            float length = _config.VisionTime;
            VisionBeats early = VisionBeats.Of(Side.LetGo, 0.2f * length, length), last = VisionBeats.Of(Side.LetGo, 60f, length);
            Assert.That(early.Light, Is.EqualTo(1f));
            Assert.That(early.Sunk, Is.Zero);
            Assert.That(last.There, Is.EqualTo(1f), "Dark earth");
            Assert.That(last.Sunk, Is.EqualTo(1f));
            Assert.That(last.Light, Is.Zero);
            Assert.That(new[] { last.Ring, last.Friend, last.Offers }, Is.All.Zero, "Nobody, and nothing green");
        }

        // ---- Nobody decides -------------------------------------------------------------------------------------------------

        /// <summary>Tells how it changes from frame to frame until so long has gone by.</summary>
        void Wait(LongWait wait, float until, System.Action each = null)
        {
            while (wait.Time < until)
            {
                wait.Tick(Step);
                each?.Invoke();
            }
        }

        [Test]
        public void TheMinute_IsAMinute_AndNothingIsSeenInItsFirstMoments()
        {
            var wait = new LongWait(_config);
            Assert.That(_config.Undecided, Is.EqualTo(60f));
            Wait(wait, _config.Undecided * _config.UndecidedQuiet, () =>
            {
                wait.Stand(0, Vector2.zero, true, Step);
                Assert.That(wait.Night + wait.Dull + wait.Moss(0) + Mathf.Abs(wait.Sun), Is.LessThan(0.01f));
            });
            Wait(wait, _config.Undecided - 0.1f);
            Assert.That(wait.IsOver, Is.False);
            Wait(wait, _config.Undecided);
            Assert.That(wait.IsOver, Is.True);
        }

        [Test]
        public void TheDays_GoByFasterAndFaster_AndItIsDayWhenTheTimeIsOver()
        {
            var wait = new LongWait(_config);
            var nights = new System.Collections.Generic.List<float>();
            float before = 0f, darkest = 0f;
            bool falls = true;
            Wait(wait, _config.Undecided, () =>
            {
                if (falls && wait.Night < before && before > 0.9f)
                {
                    nights.Add(wait.Time);
                }

                falls = wait.Night >= before;
                Assert.That(Mathf.Abs(wait.Night - before), Is.LessThan(0.05f), "It never flickers");
                before = wait.Night;
                darkest = Mathf.Max(darkest, wait.Night);
            });
            Assert.That(nights.Count, Is.EqualTo(_config.UndecidedDays));
            for (int i = 2; i < nights.Count; i++)
            {
                Assert.That(nights[i] - nights[i - 1], Is.LessThan(nights[i - 1] - nights[i - 2]), $"Day {i + 1} is shorter than the one before");
            }

            Assert.That(nights[nights.Count - 1] - nights[nights.Count - 2], Is.GreaterThan(1.5f), "But nobody gets sick of it");
            Assert.That(wait.Night, Is.LessThan(0.1f));
            Assert.That(wait.Dull, Is.EqualTo(1f).Within(0.001f));
            float days = wait.Days;
            Wait(wait, _config.Undecided + 2f);
            Assert.That(wait.Days, Is.GreaterThan(days + 0.5f), "And they go on");
        }

        [Test]
        public void TheSun_IsOnTheOtherSideOnlyInTheMiddleOfTheNight()
        {
            var wait = new LongWait(_config);
            float before = 0f;
            Wait(wait, _config.Undecided, () =>
            {
                if (Mathf.Abs(wait.Sun - before) > 1f)
                {
                    Assert.That(wait.Night, Is.GreaterThan(0.95f));
                }

                before = wait.Sun;
            });
        }

        [Test]
        public void WhoeverStandsStill_HasMossRoundTheirFeet_AndItGoesWhenTheyWalk()
        {
            var wait = new LongWait(_config);
            var walks = Vector2.zero;
            Wait(wait, _config.Undecided * _config.UndecidedQuiet + _config.MossGrows, () =>
            {
                walks += Vector2.right * (3f * Step);
                wait.Stand(0, new Vector2(4f + 0.1f * Mathf.Sin(wait.Time), 2f), true, Step);
                wait.Stand(1, walks, true, Step);
            });
            Assert.That(wait.Moss(0), Is.GreaterThan(0.95f), "They only shift their weight");
            Assert.That(wait.Moss(1), Is.LessThan(0.02f));
            Vector2 place = wait.MossAt(0);
            for (float t = 0f; t < _config.MossGoes * 0.5f; t += Step)
            {
                wait.Stand(0, new Vector2(8f, 2f), true, Step);
            }

            Assert.That(wait.MossAt(0), Is.EqualTo(place), "It stays where it has grown");
            for (float t = 0f; t < _config.MossGoes; t += Step)
            {
                wait.Stand(0, new Vector2(8f, 2f), true, Step);
            }

            Assert.That(wait.Moss(0), Is.LessThan(0.02f));
        }

        [Test]
        public void SomebodyWhoIsJustSigning_IsNotCutOff()
        {
            var wait = new LongWait(_config);
            var choice = new LastChoice(_config, 1);
            Wait(wait, _config.Undecided - 0.5f);
            choice.Tick(0, Side.LetGo, true, true, Step);
            Assert.That(choice.IsBeingSigned, Is.True);
            for (float t = 0f; t < _config.SignTime * 0.9f; t += Step)
            {
                choice.Tick(0, Side.LetGo, false, true, Step);
                wait.Tick(Step, choice.IsBeingSigned);
                Assert.That(wait.IsOver, Is.False);
            }

            choice.Tick(0, Side.LetGo, false, false, Step);
            Assert.That(choice.IsBeingSigned, Is.False, "They let go");
            wait.Tick(Step, choice.IsBeingSigned);
            Assert.That(wait.IsOver, Is.True);
        }

        [Test]
        public void WhenTheTimeIsOver_NobodyHasLost_AndNoSignCountsAnyMore()
        {
            var choice = new LastChoice(_config, 2);
            Sign(choice, 0, Side.HoldOn);
            choice.Miss();
            Assert.That(choice.IsMade && choice.IsMissed, Is.True);
            Assert.That(choice.Divides, Is.False);
            Assert.That(choice.Ending, Is.EqualTo(Side.Neither));
            Assert.That(new[] { choice.Sign(0), choice.Sign(1) }, Is.All.EqualTo(Side.None));
            Assert.That(Sign(choice, 1, Side.LetGo), Is.EqualTo(SignChange.None), "Too late");
            Assert.That(choice.Ending, Is.EqualTo(Side.Neither));
            Assert.That(CapitalChoice.PageOf(choice.Ending), Is.EqualTo(Echo.Story.Endings.Stone));
        }

        [Test]
        public void OnceItIsMade_NothingIsMissedAnyMore()
        {
            var choice = new LastChoice(_config, 1);
            Sign(choice, 0, Side.LetGo);
            choice.Miss();
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
            Assert.That(CapitalChoice.PageOf(Side.LetGo), Is.EqualTo(Echo.Story.Endings.LetGo));
            Assert.That(CapitalChoice.PageOf(Side.HoldOn), Is.EqualTo(Echo.Story.Endings.HoldOn));
        }

        // ---- The fight between the two --------------------------------------------------------------------------------------

        /// <summary>Player 1 for the throne, player 2 for the tree.</summary>
        DuelBout Two() => new DuelBout(_config, new[] { Side.HoldOn, Side.LetGo });

        [Test]
        public void OneBlow_NeverTakesMoreThanItsMost()
        {
            Assert.That(DuelBout.ShareOf(_config, 9999f, 100f, 1f), Is.EqualTo(_config.DuelMost));
            Assert.That(DuelBout.ShareOf(_config, 10f, 100f, 1f), Is.EqualTo(0.1f * _config.DuelShare).Within(0.0001f));
        }

        [Test]
        public void TheHandicap_HelpsButNeverMakesAnybodyUnbeatable([Values(0f, 0.5f, 1f, 3f)] float handicap)
        {
            float share = DuelBout.ShareOf(_config, 20f, 100f, handicap), usual = DuelBout.ShareOf(_config, 20f, 100f, 1f);
            Assert.That(share, Is.EqualTo(usual * Mathf.Clamp(handicap, _config.DuelHandicap.x, _config.DuelHandicap.y)).Within(0.0001f));
            var bout = Two();
            int blows = 0;
            for (; !bout.IsOver && blows < 1000; blows++)
            {
                bout.Hit(0, share);
                bout.Settle(Step);
            }

            Assert.That(bout.Winner, Is.EqualTo(Side.LetGo));
            Assert.That(blows, Is.InRange(2, 60));
        }

        [Test]
        public void BlowsInTheSameMoment_NeverTakeBoth()
        {
            var bout = Two();
            bout.Hit(0, 5f);
            bout.Hit(1, 5f);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(bout.Left(0), Is.EqualTo(DuelBout.Sliver));
            Assert.That(bout.Left(1), Is.EqualTo(DuelBout.Sliver));
            bout.Hit(1, 0.1f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(Side.HoldOn), "The next one decides");
        }

        [Test]
        public void BothFallenAtOnce_GetUpAgain()
        {
            var bout = Two();
            bout.Down(0);
            bout.Down(1);
            Assert.That(bout.Settle(Step), Is.True);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(new[] { bout.Left(0), bout.Left(1) }, Is.All.EqualTo(1f), "All of it anew, with a whole life");
            Assert.That(bout.Time, Is.Zero);
        }

        [Test]
        public void WhoeverIsGone_HasLost_AndItStaysSo([Values(0, 1)] int who)
        {
            var bout = Two();
            bout.Down(who);
            bout.Settle(0f);
            Assert.That(bout.Winner, Is.EqualTo(bout.SideOf(1 - who)));
            bout.Hit(1 - who, 5f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(bout.SideOf(1 - who)));
        }

        [Test]
        public void ItEndsEvenIfNobodyWantsToHit_AfterAWhileOneBlowIsEnough()
        {
            var bout = Two();
            for (float t = 0f; t < _config.DuelTires + 1f / _config.DuelTiring; t += 0.1f)
            {
                bout.Settle(0.1f);
            }

            Assert.That(bout.IsOver, Is.False, "Growing tired kills nobody");
            Assert.That(bout.Left(0), Is.EqualTo(DuelBout.Sliver).Within(0.001f));
            bout.Hit(0, DuelBout.ShareOf(_config, 15f, 100f, 0f) + DuelBout.Sliver);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void ADrink_FillsNobodyBeyondAWholeLife()
        {
            var bout = Two();
            bout.Hit(0, 0.2f);
            bout.Settle(Step);
            bout.Heal(0, 0.9f);
            Assert.That(bout.Left(0), Is.EqualTo(1f));
        }

        // ---- How he comes ---------------------------------------------------------------------------------------------------

        [Test]
        public void HeComes_Greets_Sees_Draws_AndChanges_InThatOrder()
        {
            Assert.That(RevealBeats.StepAt(0f), Is.EqualTo(RevealStep.Comes));
            Assert.That(RevealBeats.StepAt(RevealBeats.Greets + 0.01f), Is.EqualTo(RevealStep.Greets));
            Assert.That(RevealBeats.StepAt(RevealBeats.Greets + LampGreeting.Length), Is.EqualTo(RevealStep.Greets), "The whole greeting");
            Assert.That(RevealBeats.StepAt(RevealBeats.Sees + 0.01f), Is.EqualTo(RevealStep.Sees));
            Assert.That(RevealBeats.StepAt(RevealBeats.Draws + 0.01f), Is.EqualTo(RevealStep.Draws));
            Assert.That(RevealBeats.StepAt(RevealBeats.Changes + 0.01f), Is.EqualTo(RevealStep.Changes));
            Assert.That(RevealBeats.StepAt(RevealBeats.Over), Is.EqualTo(RevealStep.Over));
            Assert.That(RevealBeats.Over, Is.InRange(12f, 18f), "Not a film, and in the middle of it there is a page");
        }

        [Test]
        public void TheHoodedOne_IsGone_BeforeTheFriendGreets_AndThePageComesBeforeTheCrown()
        {
            Assert.That(RevealBeats.Dark(RevealBeats.Turns), Is.EqualTo(1f));
            Assert.That(RevealBeats.Dark(RevealBeats.Turned), Is.Zero);
            Assert.That(RevealBeats.Turned, Is.LessThan(RevealBeats.Greets));
            Assert.That(RevealBeats.Page, Is.GreaterThanOrEqualTo(RevealBeats.Greets + LampGreeting.Length));
            Assert.That(RevealBeats.Page, Is.LessThan(RevealBeats.CrownRises));
        }

        [Test]
        public void TheSword_StandsInTheFloor_BeforeHeChanges()
        {
            Assert.That(RevealBeats.SwordWay(RevealBeats.SwordFalls), Is.Zero);
            Assert.That(RevealBeats.SwordWay(RevealBeats.SwordStands), Is.EqualTo(1f));
            Assert.That(RevealBeats.SwordTilt(RevealBeats.SwordFalls), Is.Zero.Within(0.001f), "Point down before he lets go");
            Assert.That(RevealBeats.SwordStands, Is.LessThan(RevealBeats.Changes));
        }

        [Test]
        public void TheCrown_IsOverHim_BeforeHeWearsIt()
        {
            Assert.That(RevealBeats.CrownWay(RevealBeats.CrownGoes), Is.Zero);
            Assert.That(RevealBeats.CrownWay(RevealBeats.CrownThere), Is.EqualTo(1f));
            Assert.That(RevealBeats.CrownThere, Is.LessThan(RevealBeats.CrownWorn));
        }

        [Test]
        public void TheKeeper_CanBeginWithHisChange_AndTheRestCanBeLeftOut()
        {
            var config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
            var brain = new KeeperBrain(config, 18f);
            brain.Unveil(new Vector2(0f, 3.6f), 180f);
            Assert.That(brain.Act, Is.EqualTo(KeeperAct.Unveil));
            Assert.That(brain.Unveiled, Is.False);
            Assert.That(brain.Position, Is.EqualTo(new Vector2(0f, 3.6f)));
            brain.Tick(Step, new BossTarget[0]);
            brain.SkipArrival();
            brain.Tick(Step, new BossTarget[0]);
            Assert.That(brain.Stage, Is.EqualTo(KeeperStage.Fight));
            Assert.That(brain.Unveiled, Is.True);
            Assert.That(brain.LampsTurned, Is.EqualTo(1f));
            Assert.That(System.Linq.Enumerable.Any(brain.Events, one => one.Kind == KeeperEventKind.FightBegan), Is.True, "Everybody hears of it");
            Object.DestroyImmediate(config);
        }
    }
}
