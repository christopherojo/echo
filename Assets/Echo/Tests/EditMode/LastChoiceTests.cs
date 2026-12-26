using Echo.Bosses;
using Echo.Capital;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The plain rules of the end: the choice, the two visions, the fight between the two, and how the friend comes in.</summary>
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
            choice.Win(1);
            choice.Win(0);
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

        // ---- What would come of it ------------------------------------------------------------------------------------------

        [Test]
        public void AtTheThrone_EverybodyStays_AndStandsStill()
        {
            VisionBeats first = VisionBeats.Of(Side.HoldOn, 0.5f, 2.5f), last = VisionBeats.Of(Side.HoldOn, 60f, 2.5f);
            Assert.That(first.Walks, Is.EqualTo(1f));
            Assert.That(last.Walks, Is.Zero);
            Assert.That(last.People, Is.EqualTo(1f));
            Assert.That(last.Grown, Is.EqualTo(1f));
            Assert.That(last.Petals, Is.Zero);
        }

        [Test]
        public void AtTheTree_TheyGoAsPetals_AndItIsGreen()
        {
            VisionBeats middle = VisionBeats.Of(Side.LetGo, 2.5f * 0.55f, 2.5f), last = VisionBeats.Of(Side.LetGo, 60f, 2.5f);
            Assert.That(middle.Petals, Is.GreaterThan(0.9f));
            Assert.That(last.People, Is.Zero);
            Assert.That(last.Grown, Is.EqualTo(1f));
            Assert.That(last.Petals, Is.Zero.Within(0.001f));
        }

        // ---- The fight between the two --------------------------------------------------------------------------------------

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
            var bout = new DuelBout(_config);
            int blows = 0;
            for (; !bout.IsOver && blows < 1000; blows++)
            {
                bout.Hit(0, share);
                bout.Settle(Step);
            }

            Assert.That(bout.Winner, Is.EqualTo(1));
            Assert.That(blows, Is.InRange(2, 60));
        }

        [Test]
        public void BlowsInTheSameMoment_NeverTakeBoth()
        {
            var bout = new DuelBout(_config);
            bout.Hit(0, 5f);
            bout.Hit(1, 5f);
            bout.Settle(Step);
            Assert.That(bout.IsOver, Is.False);
            Assert.That(bout.Left(0), Is.EqualTo(DuelBout.Sliver));
            Assert.That(bout.Left(1), Is.EqualTo(DuelBout.Sliver));
            bout.Hit(1, 0.1f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(0), "The next one decides");
        }

        [Test]
        public void BothFallenAtOnce_GetUpAgain()
        {
            var bout = new DuelBout(_config);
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
            var bout = new DuelBout(_config);
            bout.Down(who);
            bout.Settle(0f);
            Assert.That(bout.Winner, Is.EqualTo(1 - who));
            bout.Hit(1 - who, 5f);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(1 - who));
        }

        [Test]
        public void ItEndsEvenIfNobodyWantsToHit_AfterAWhileOneBlowIsEnough()
        {
            var bout = new DuelBout(_config);
            for (float t = 0f; t < _config.DuelTires + 1f / _config.DuelTiring; t += 0.1f)
            {
                bout.Settle(0.1f);
            }

            Assert.That(bout.IsOver, Is.False, "Growing tired kills nobody");
            Assert.That(bout.Left(0), Is.EqualTo(DuelBout.Sliver).Within(0.001f));
            bout.Hit(0, DuelBout.ShareOf(_config, 15f, 100f, 0f) + DuelBout.Sliver);
            bout.Settle(Step);
            Assert.That(bout.Winner, Is.EqualTo(1));
        }

        [Test]
        public void ADrink_FillsNobodyBeyondAWholeLife()
        {
            var bout = new DuelBout(_config);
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
