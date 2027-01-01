using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// What the splinters of echoes do to the Guard-lord, how much one opening may cost her, and what she does about somebody who drinks.
    /// She starts at the origin and faces south (-Z).
    /// </summary>
    public class GuardLordEchoTests
    {
        const float Step = 1f / 60f;

        static readonly Rect Ground = Rect.MinMaxRect(-9.1f, -6f, 9.1f, 4.5f);
        static readonly Vector2 Before = new Vector2(0f, -4.4f), Far = new Vector2(0f, -9f);

        GuardLordConfig _config;
        GuardLordBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            Anew();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Anew(int seed = 5)
        {
            _brain = new GuardLordBrain(_config, Ground, Vector3.zero, Vector3.back, seed: seed);
            _brain.Begin();
        }

        /// <param name="drinks">Which one of them has a flask at the lips; -1: nobody.</param>
        void Tick(int drinks, params Vector2[] at)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < at.Length; i++)
            {
                players.Add(new BossTarget(i, new Vector3(at[i].x, 0f, at[i].y), true, drinking: i == drinks));
            }

            _brain.Tick(Step, players);
        }

        void RunTo(LordPhase phase, Vector2 at, float limit = 12f)
        {
            for (float t = 0f; t < limit && _brain.Phase != phase; t += Step)
            {
                Tick(-1, at);
            }

            Assert.That(_brain.Phase, Is.EqualTo(phase));
        }

        void AssertHolds(string when)
        {
            LordPhase phase = _brain.Phase;
            Assert.That(_brain.StrainOpens(), Is.False, when);
            Assert.That(_brain.Phase, Is.EqualTo(phase), when);
        }

        // ---- Splinters ------------------------------------------------------------------------------------------------------

        [Test]
        public void EnoughSplinters_OpenHerAsAParryDoes_OnGuard_WhileSheWindsUp_AndAfterABlow()
        {
            Tick(-1, Before);
            Assert.That(_brain.OnGuard, Is.True);
            AssertOpens("On guard");

            Anew();
            RunTo(LordPhase.Lunge, Before);
            AssertOpens("While she winds up");

            Anew();
            RunTo(LordPhase.Lunge, Before);
            while (_brain.Phase == LordPhase.Lunge && !_brain.Recovering)
            {
                Tick(-1, Before);
            }

            Assert.That(_brain.Recovering, Is.True);
            AssertOpens("After her blow");
        }

        void AssertOpens(string when)
        {
            Assert.That(_brain.StrainOpens(), Is.True, when);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open), when);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.ParryOpenTime), when);
            Assert.That(_brain.Chain.GoesOn, Is.False, when);
        }

        [Test]
        public void Splinters_WaitWhileABlowLands_WhileSheIsInTheAir_AndWhileSheHops()
        {
            RunTo(LordPhase.Lunge, Before);
            while (_brain.PhaseTime < _config.Lunge.HitFrom)
            {
                Tick(-1, Before);
            }

            AssertHolds("The hook is there");

            Anew();
            RunTo(LordPhase.Leap, Far);
            while (_brain.Phase == LordPhase.Leap && _brain.PhaseTime < _config.Leap.HitTo)
            {
                AssertHolds($"{_brain.PhaseTime:F2} s into her leap");
                Tick(-1, Far);
            }

            Anew();
            Tick(-1, Before);
            _brain.Hurt(_config.Patience + 1f);
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop));
            AssertHolds("She hops");
        }

        [Test]
        public void Splinters_DoNothing_BeforeTheDuel_OrOnceSheIsDisarmed()
        {
            _brain = new GuardLordBrain(_config, Ground, Vector3.zero, Vector3.back, door: new Vector2(0f, 8.6f));
            AssertHolds("On her rounds");
            _brain.Reset(within: true);
            AssertHolds("Behind her door");
            _brain.Begin();
            for (float t = 0f; t < 9f && _brain.Phase == LordPhase.Entrance; t += Step)
            {
                AssertHolds("As she bursts out");
                Tick(-1, Before);
            }

            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk));
            _brain.Disarm();
            AssertHolds("Disarmed");
        }

        [Test]
        public void HerWardIsTheBells_SplintersWaitUntilItIsGone()
        {
            _brain.ResolveLeft = _config.Stages[0];
            for (float t = 0f; t < 12f && _brain.Phase != LordPhase.Ward; t += Step)
            {
                AssertHolds("On her way to raise it");
                Tick(-1, Far);
            }

            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Ward));
            for (float t = 0f; t < _config.WardTime - 0.1f; t += Step)
            {
                AssertHolds($"{t:F1} s into her ward");
                Tick(-1, Far);
            }

            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Ward), "As long as ever.");
            RunTo(LordPhase.Stalk, Far, 1f);
            AssertOpens("On her feet again");
            Assert.That(_brain.Wards, Is.EqualTo(1));
        }

        [Test]
        public void AfterAnyOpening_SheStrikesBackOnce_BeforeSplintersOpenHerAgain()
        {
            _brain.ResolveLeft = _config.Stages[0];
            RunTo(LordPhase.Ward, Far);
            Assert.That(_brain.SilenceBells(), Is.True);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.BellOpenTime));
            AssertHolds("She is open already");
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.BellOpenTime));

            RunTo(LordPhase.Stalk, Before);
            while (!_brain.Attacking)
            {
                AssertHolds("She has only just got up");
                Tick(-1, Before);
            }

            AssertOpens("She strikes again");
        }

        // ---- What an opening costs her --------------------------------------------------------------------------------------

        [TestCase(320f)]
        [TestCase(840f)]
        [TestCase(1157.3f)]
        public void NoBlowIsSoHeavyThatAWardIsLeftOut(float most)
        {
            var resolve = new Health(most);
            for (int stage = 0; stage < _config.Stages.Length; stage++)
            {
                Assert.That(_brain.LeastLeft, Is.EqualTo(_config.Stages[stage]));
                resolve.Damage(resolve.Current - resolve.Max * _brain.LeastLeft);
                _brain.ResolveLeft = resolve.Fraction;
                Assert.That(_brain.Stage, Is.EqualTo(stage + 1), "So far down and no farther: that is enough for it.");
                RunTo(LordPhase.Ward, Far);
                Assert.That(_brain.Wards, Is.EqualTo(stage + 1));
                _brain.SilenceBells();
            }

            Assert.That(_brain.LeastLeft, Is.Zero, "Now she can be disarmed.");
        }

        [Test]
        public void WithoutBells_ThereIsNoWardToWaitFor()
        {
            _brain.HasBells = false;
            Assert.That(_brain.LeastLeft, Is.Zero);
        }

        [Test]
        public void AtTheMarkOfTheNextStage_AnOpeningIsOver_AndSheRaisesHerWard()
        {
            RunTo(LordPhase.Lunge, Before);
            _brain.Parried();
            Tick(-1, Before);
            _brain.ResolveLeft = _brain.LeastLeft;
            Tick(-1, Before);
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Leap), "She tears herself loose.");
            RunTo(LordPhase.Ward, Before, 3f);
        }

        [Test]
        public void AgainstOneToo_AnOpeningCostsHerSoMuch_AndNoMore()
        {
            RunTo(LordPhase.Lunge, Before);
            _brain.Parried();
            _brain.ResolveLeft = 1f - _config.OpenMost + 0.01f;
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            _brain.ResolveLeft = 1f - _config.OpenMost - 0.001f;
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop));
        }

        [Test]
        public void AgainstTwo_AnOpeningFromEchoesMayCostHerMore()
        {
            Assert.That(_config.OpenMostTogether * _config.EchoRoom, Is.LessThan(_config.OpenMost));
            _brain.Together = true;
            Tick(-1, Before);
            Assert.That(_brain.StrainOpens(), Is.True);
            _brain.ResolveLeft = 1f - _config.OpenMostTogether * (1f + _config.EchoRoom) * 0.5f;
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open), "A parry's would be over by now.");
            _brain.ResolveLeft = 1f - _config.OpenMostTogether * _config.EchoRoom - 0.001f;
            Tick(-1, Before);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Hop));
        }

        // ---- Whoever drinks -------------------------------------------------------------------------------------------------

        /// <summary>Somebody begins to drink as soon as she is on guard. True if she goes for them at once.</summary>
        bool Answers(Vector2 at, int seed)
        {
            Anew(seed);
            Tick(-1, at);
            for (float t = 0f; t < _config.HopPause + 0.1f && _brain.OnGuard; t += Step)
            {
                Tick(0, at);
            }

            if (!_brain.OnGuard)
            {
                Assert.That(_brain.Attacking, Is.True);
                Assert.That(_brain.Move.HitFrom - _brain.PhaseTime, Is.GreaterThan(BossNumbers.ShortestTell), "With her whole warning.");
            }

            return !_brain.OnGuard;
        }

        [Test]
        public void AboutEveryOtherTime_SheGoesForWhoeverDrinksBeforeHer_ButNotFarOff()
        {
            int near = 0, far = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                near += Answers(new Vector2(0f, -5f), seed) ? 1 : 0;
                far += Answers(new Vector2(0f, -_config.DrinkReach - 1.5f), seed) ? 1 : 0;
            }

            Assert.That(near, Is.InRange(35, 65), "Of a hundred.");
            Assert.That(far, Is.Zero);
        }

        [Test]
        public void SheTurnsToWhoeverDrinks_AwayFromTheOtherOne()
        {
            _config.DrinkAnswer = 1f;
            _brain.Together = true;
            Vector2 one = new Vector2(3f, -4f), two = new Vector2(-3f, -4f);
            Tick(-1, one, two);
            Assert.That(_brain.TargetId, Is.EqualTo(0));
            for (float t = 0f; t < 1.5f && !_brain.Attacking; t += Step)
            {
                Tick(1, one, two);
            }

            Assert.That(_brain.Attacking, Is.True);
            Assert.That(_brain.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void WhoeverDrinksBehindHerWard_OrIsDoneInTime_GetsAwayWithIt()
        {
            _config.DrinkAnswer = 1f;
            _config.StillPause = 1f; // they stand there all the time
            _brain.ResolveLeft = _config.Stages[0];
            RunTo(LordPhase.Ward, Before);
            for (float t = 0f; t < 1.5f; t += Step)
            {
                Tick(0, Before);
                Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Ward));
            }

            _brain.SilenceBells();
            for (float t = 0f; t < 1.5f; t += Step)
            {
                Tick(0, Before);
                Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            }

            RunTo(LordPhase.Stalk, Before);
            for (float t = 0f; t < _config.HopPause + 0.1f; t += Step)
            {
                Tick(-1, Before);
                Assert.That(_brain.OnGuard, Is.True, "That is long over: she takes her usual time.");
            }
        }
    }
}
