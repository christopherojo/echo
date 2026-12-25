using System;
using Echo.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The rules of the Lost Valley's enemies: whose echo goes first, who holds whom, and what a closed egg does.</summary>
    public class LostValleyFoeBrainTests
    {
        const float Dt = 1f / 60f;

        // ---- the Gleaner's echo ------------------------------------------------------------------------------------------

        [Test]
        public void EchoLead_TheEchoCutsThatMuchBeforeTheRealBlade_AndIsGoneByThen()
        {
            const float windup = 1.35f, lead = 0.55f, strike = 0.133f;
            Assert.That(EchoLead.Body(windup, lead), Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(EchoLead.BodyWaits(0.5f, lead), Is.True);
            Assert.That(EchoLead.BodyWaits(0.6f, lead), Is.False);
            Assert.That(EchoLead.Progress(windup - lead, windup, lead), Is.EqualTo(1f).Within(0.001f));
            Assert.That(EchoLead.Cuts(0.79f, windup, lead, strike), Is.False);
            Assert.That(EchoLead.Cuts(0.85f, windup, lead, strike), Is.True);
            Assert.That(EchoLead.Strength(0.8f, windup, lead, strike), Is.EqualTo(1f));
            Assert.That(EchoLead.Strength(windup, windup, lead, strike), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void EchoFeint_AboutOneInThreeComesFromTheOtherEnd_NeverTwiceRunning_NeverTheFirst()
        {
            var feint = new EchoFeint();
            var chance = new System.Random(5);
            int others = 0;
            bool last = false;
            for (int i = 0; i < 3000; i++)
            {
                feint.Next(0.5f, (float)chance.NextDouble(), (float)chance.NextDouble());
                Assert.That(i == 0 && feint.Differs, Is.False, "The first is as it was shown.");
                Assert.That(last && feint.Differs, Is.False, "Never twice running.");
                last = feint.Differs;
                others += last ? 1 : 0;
            }

            Assert.That(others / 3000f, Is.EqualTo(1f / 3f).Within(0.04f));
        }

        [Test]
        public void LowSweep_HitsTheRightHandFirst_AndTheLeftHandFirstWhenItComesBack()
        {
            Assert.That(LowSweep.Passes(50f, 0.1f, 0.1f, back: false), Is.True);
            Assert.That(LowSweep.Passes(-50f, 0.1f, 0.1f, back: false), Is.False);
            Assert.That(LowSweep.Passes(-50f, 1f, 0.1f, back: false), Is.True);
            Assert.That(LowSweep.Passes(-50f, 0.1f, 0.1f, back: true), Is.True);
            Assert.That(LowSweep.Passes(50f, 0.1f, 0.1f, back: true), Is.False);
            Assert.That(LowSweep.Passes(120f, 0.5f, 1f, back: false), Is.False, "Not behind it.");
        }

        [Test]
        public void Gleaner_WhoeverItsHookPulledIn_GetsAQuickCut()
        {
            var config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            config.CutRange = 1f;
            config.AttackRange = 4f;
            config.FollowUpTime = 0.5f;
            var brain = new MeleeEnemyBrain(config, Vector2.up);
            var senses = new EnemySenses(true, new Vector2(0f, 3f));
            Run(() => brain.State == MeleeState.Strike, 5f, () => brain.Tick(Dt, senses));
            Assert.That(brain.Attack, Is.EqualTo(MeleeAttackKind.Lunge));
            brain.Hooked();
            Run(() => brain.State != MeleeState.Strike, 2f, () => brain.Tick(Dt, senses));
            Assert.That(brain.State, Is.EqualTo(MeleeState.Windup));
            Assert.That(brain.Attack, Is.EqualTo(MeleeAttackKind.Cut));
            Assert.That(brain.IsFollowingUp, Is.True);
            Assert.That(brain.CurrentWindup, Is.EqualTo(0.5f));
            Run(() => brain.State == MeleeState.Recover, 2f, () => brain.Tick(Dt, senses));
            Run(() => brain.State == MeleeState.Windup, 5f, () => brain.Tick(Dt, senses));
            Assert.That(brain.IsFollowingUp, Is.False, "Only once.");
        }

        [Test]
        public void Gleaner_TurnsSlowlyWhileItWindsUp()
        {
            float Turned(float share)
            {
                var config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
                config.WindupTurn = share;
                config.TurnSpeed = 100f;
                config.WindupTime = config.Cut.WindupTime = 1f;
                var brain = new MeleeEnemyBrain(config, Vector2.up);
                Run(() => brain.State == MeleeState.Windup, 3f, () => brain.Tick(Dt, new EnemySenses(true, new Vector2(0f, 2f))));
                Vector2 from = brain.Facing;
                for (float t = 0f; t < 0.5f; t += Dt)
                {
                    brain.Tick(Dt, new EnemySenses(true, new Vector2(2f, 0f)));
                }

                return Vector2.Angle(from, brain.Facing);
            }

            Assert.That(Turned(1f), Is.EqualTo(50f * MeleeEnemyBrain.WindupTurnMultiplier).Within(1f), "As slowly as every other enemy.");
            Assert.That(Turned(0.2f), Is.EqualTo(10f).Within(1f));
        }

        // ---- the Snarebloom ----------------------------------------------------------------------------------------------

        static (SnarebloomBrain brain, SnarebloomConfig config) Snare()
        {
            var config = ScriptableObject.CreateInstance<SnarebloomConfig>();
            return (new SnarebloomBrain(config), config);
        }

        static (SnarebloomBrain brain, SnarebloomConfig config) Holding()
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Snare();
            Run(() => brain.SnapsThisTick, 3f, () => brain.Tick(Dt, true, true));
            brain.Catch();
            return (brain, config);
        }

        [Test]
        public void Snare_TremblesFirst_ThenSnaps_AndLiesTiredIfItCaughtNothing()
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Snare();
            Assert.That(brain.CanBeHurt, Is.False);
            float t = 0f;
            Run(() => brain.SnapsThisTick, 3f, () => { brain.Tick(Dt, t < 0.05f, true); t += Dt; });
            Assert.That(t, Is.EqualTo(config.TrembleTime + config.SnapTime * 0.417f).Within(0.06f), "Leaving it doesn't stop it, but there is time.");
            Run(() => brain.State == SnareState.Open, 2f, () => brain.Tick(Dt, false, true));
            Assert.That(brain.CanBeHurt, Is.True);
            Assert.That(Lasts(() => brain.State == SnareState.Open, () => brain.Tick(Dt, false, true)), Is.EqualTo(config.TiredTime).Within(0.05f));
            Run(() => brain.State == SnareState.Closed, 2f, () => brain.Tick(Dt, true, true));
            Assert.That(brain.CanBeHurt, Is.False);
            Assert.That(Lasts(() => brain.State == SnareState.Closed, () => brain.Tick(Dt, true, true)), Is.EqualTo(config.RestTime).Within(0.05f), "It rests before it stirs again.");
        }

        [Test]
        public void Snare_DoesNotStir_WhileAnotherHasSomebody()
        {
            (SnarebloomBrain brain, SnarebloomConfig _) = Snare();
            for (float t = 0f; t < 2f; t += Dt)
            {
                brain.Tick(Dt, true, false);
            }

            Assert.That(brain.State, Is.EqualTo(SnareState.Closed));
            brain.Tick(Dt, true, true);
            Assert.That(brain.State, Is.EqualTo(SnareState.Tremble));
            brain.Tick(Dt, true, false);
            Assert.That(brain.State, Is.EqualTo(SnareState.Closed), "Nor does it go on.");
        }

        [Test]
        public void Snare_TwoBlowsOrOneHeavyOneCutItsPrisonerFree()
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Holding();
            Assert.That(brain.Cut(heavy: false), Is.False);
            Assert.That(brain.IsHolding, Is.True);
            Assert.That(brain.Cut(heavy: false), Is.True);
            Assert.That(brain.State, Is.EqualTo(SnareState.Open));
            Assert.That(brain.OpenFor, Is.EqualTo(config.FreedOpenTime));

            (brain, config) = Holding();
            Assert.That(brain.Cut(heavy: true), Is.True);
        }

        [Test]
        public void Snare_LetsGoByItself_HavingTakenWhatItsConfigSays()
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Holding();
            int bites = 0;
            float held = Lasts(() => brain.IsHolding, () => { brain.Tick(Dt, true, true); bites += brain.BitesThisTick; });
            Assert.That(held, Is.EqualTo(config.HoldTime).Within(0.05f));
            Assert.That(bites * config.DrainInterval, Is.EqualTo(config.HoldTime).Within(config.DrainInterval + 0.01f));
        }

        [TestCase(false, 0.35f)]
        [TestCase(true, 0.175f)]
        public void Snare_PullingInTheFlareTearsLoose_AndTheFlareIsShorterWithAPartner(bool together, float window)
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Holding();
            brain.Together = together;
            float waited = Lasts(() => !brain.Flares, () => brain.Tick(Dt, true, true));
            Assert.That(waited, Is.EqualTo(config.FlareEvery).Within(0.03f));
            Assert.That(Lasts(() => brain.Flares, () => brain.Tick(Dt, true, true)), Is.EqualTo(window).Within(0.03f));
            Run(() => brain.Flares, 2f, () => brain.Tick(Dt, true, true));
            Assert.That(brain.Struggle(), Is.True);
            Assert.That(brain.IsHolding, Is.False);
        }

        [Test]
        public void Snare_PullingAtTheWrongTime_CostsTheNextFlareOnly()
        {
            (SnarebloomBrain brain, SnarebloomConfig _) = Holding();
            Assert.That(brain.Struggle(), Is.False);
            Assert.That(brain.FlareLost, Is.True);
            Run(() => brain.Flares, 2f, () => brain.Tick(Dt, true, true));
            Assert.That(brain.Struggle(), Is.False, "That one is lost.");
            Run(() => !brain.Flares, 2f, () => brain.Tick(Dt, true, true));
            Run(() => brain.Flares, 2f, () => brain.Tick(Dt, true, true));
            Assert.That(brain.FlareLost, Is.False);
            Assert.That(brain.Struggle(), Is.True);
        }

        [Test]
        public void Snare_HammeringTheButton_NeverTearsLoose()
        {
            (SnarebloomBrain brain, SnarebloomConfig config) = Holding();
            int tick = 0;
            bool loose = false;
            float held = Lasts(() => brain.IsHolding, () =>
            {
                brain.Tick(Dt, true, true);
                loose |= tick++ % 6 == 0 && brain.Struggle();
            });
            Assert.That(loose, Is.False);
            Assert.That(held, Is.EqualTo(config.HoldTime).Within(0.05f), "But it doesn't keep them for ever.");
        }

        // ---- the Pipback -------------------------------------------------------------------------------------------------

        static (PipbackBrain brain, PipbackConfig config) Pip()
        {
            var config = ScriptableObject.CreateInstance<PipbackConfig>();
            return (new PipbackBrain(config, Vector2.up), config);
        }

        static readonly EnemySenses Near = new EnemySenses(true, new Vector2(0f, 3f)), Waiting = new EnemySenses(true, new Vector2(0f, 3f), mayAttack: false);

        [Test]
        public void Pip_CurlsUpWhenSomebodySwings_AndThenOnlyAHeavyBlowDoesAnything()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            brain.Tick(Dt, Waiting, false);
            Assert.That(brain.State, Is.EqualTo(PipState.Trot));
            brain.Tick(Dt, Waiting, true);
            Assert.That(brain.IsShut, Is.True);
            Assert.That(brain.Take(Vector2.up, heavy: false, plunging: false), Is.EqualTo(PipBlow.Rings));
            Assert.That(brain.Take(Vector2.up, heavy: true, plunging: true), Is.EqualTo(PipBlow.Rings), "From above it goes nowhere.");
            Assert.That(brain.IsShut, Is.True);
            Assert.That(brain.Take(Vector2.right, heavy: true, plunging: false), Is.EqualTo(PipBlow.KnocksAway));
            Assert.That(brain.State, Is.EqualTo(PipState.Rolling));
            brain.Tick(Dt, Waiting, false);
            Assert.That(brain.Velocity.x, Is.EqualTo(config.RollSpeed).Within(0.2f));
        }

        [Test]
        public void Pip_ShutsInTimeForABlowFromAbove_ButLyingOpenItCannot()
        {
            (PipbackBrain brain, PipbackConfig _) = Pip();
            brain.Tick(Dt, Waiting, false);
            Assert.That(brain.State, Is.EqualTo(PipState.Trot));
            Assert.That(brain.Take(Vector2.up, heavy: true, plunging: true), Is.EqualTo(PipBlow.Rings));
            Assert.That(brain.IsShut, Is.True);
            brain.Reel(1f, false);
            Assert.That(brain.Take(Vector2.up, heavy: true, plunging: true), Is.EqualTo(PipBlow.Hurts));
        }

        [Test]
        public void Pip_UnfoldsAgain_AndIsNotFrightenedAtOnce()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            brain.Tick(Dt, Waiting, false);
            brain.Tick(Dt, Waiting, true);
            float shut = Lasts(() => brain.State != PipState.Trot, () => brain.Tick(Dt, Waiting, true));
            Assert.That(shut, Is.EqualTo(config.CurlTime + config.EggTime + config.UncurlTime).Within(0.06f));
            Assert.That(Lasts(() => brain.State == PipState.Trot, () => brain.Tick(Dt, Waiting, true)), Is.EqualTo(config.BoldTime).Within(0.05f));
        }

        [Test]
        public void Pip_RollsSquareToItsLength_SlowsDown_AndIsDizzyAndOpen()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            brain.KnockAway(Vector2.up, config.RollSpeed);
            float way = 0f;
            Lasts(() => brain.State == PipState.Rolling, () => { brain.Tick(Dt, Waiting, false); way += brain.Velocity.magnitude * Dt; });
            Assert.That(way, Is.InRange(6f, 12f));
            Assert.That(Mathf.Abs(Vector2.Dot(brain.Facing, Vector2.up)), Is.LessThan(0.01f));
            Assert.That(brain.State, Is.EqualTo(PipState.Dizzy));
            Assert.That(brain.IsOpen, Is.True);
            Assert.That(brain.Take(Vector2.up, false, false), Is.EqualTo(PipBlow.Hurts));
            Assert.That(Lasts(() => brain.State == PipState.Dizzy, () => brain.Tick(Dt, Waiting, false)), Is.EqualTo(config.DizzyTime).Within(0.05f));
        }

        [Test]
        public void Pip_AnotherBlowSendsItOnFaster_AndAWallSendsItBack()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            brain.KnockAway(Vector2.up, config.RollSpeed);
            Assert.That(brain.Take(Vector2.right, heavy: false, plunging: false), Is.EqualTo(PipBlow.KnocksAway), "Any blow will do.");
            Assert.That(brain.Roll.x, Is.EqualTo(config.RollSpeed + config.RollSpeedUp).Within(0.01f));
            brain.Bounce(Vector2.left, 0.5f);
            Assert.That(brain.Roll.x, Is.EqualTo(-(config.RollSpeed + config.RollSpeedUp) * 0.5f).Within(0.01f));
            brain.Bounce(Vector2.left, 0.5f);
            Assert.That(brain.Roll.x, Is.LessThan(-6f), "It is on its way off that wall already.");
            for (int i = 0; i < 6; i++)
            {
                brain.Take(Vector2.up, true, false);
            }

            Assert.That(brain.Roll.magnitude, Is.EqualTo(config.TopRollSpeed).Within(0.01f));
        }

        [Test]
        public void Pip_GetsReadyThenLeapsThatFar_AndSticks()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            Run(() => brain.State == PipState.Ready, 5f, () => brain.Tick(Dt, Near, false));
            Assert.That(brain.IsOpen, Is.True, "Its works are bare.");
            Assert.That(Lasts(() => brain.State == PipState.Ready, () => brain.Tick(Dt, Near, false)), Is.EqualTo(config.ReadyTime).Within(0.05f));
            float way = 0f;
            Lasts(() => brain.State == PipState.Leap, () => { brain.Tick(Dt, Near, false); way += Vector2.Dot(brain.Velocity, brain.Facing) * Dt; });
            Assert.That(way, Is.EqualTo(3.4f).Within(0.25f), "A little beyond whoever it was after.");
            Assert.That(brain.State, Is.EqualTo(PipState.Stuck));
            Assert.That(brain.IsOpen, Is.True);
            Assert.That(Lasts(() => brain.State == PipState.Stuck, () => brain.Tick(Dt, Near, false)), Is.EqualTo(config.StuckTime).Within(0.05f));
        }

        [Test]
        public void Pip_StruckOnItsSpring_FallsOver_AndParriedLiesOnItsBackLonger()
        {
            (PipbackBrain brain, PipbackConfig config) = Pip();
            Run(() => brain.State == PipState.Ready, 5f, () => brain.Tick(Dt, Near, false));
            Assert.That(brain.Take(Vector2.up, false, false), Is.EqualTo(PipBlow.Hurts));
            Assert.That(brain.State, Is.EqualTo(PipState.Dizzy));
            float over = brain.DizzyFor;
            brain.Parried();
            Assert.That(brain.IsOnItsBack, Is.True);
            Assert.That(brain.DizzyFor, Is.GreaterThan(over));
            Assert.That(over, Is.EqualTo(config.FallenOverTime));
        }

        /// <summary>Ticks until something is so.</summary>
        static void Run(Func<bool> until, float most, Action tick)
        {
            for (float t = 0f; t < most && !until(); t += Dt)
            {
                tick();
            }

            Assert.That(until(), Is.True);
        }

        /// <summary>Ticks as long as something is so; how long that was (s).</summary>
        static float Lasts(Func<bool> so, Action tick)
        {
            float t = 0f;
            for (; so() && t < 30f; t += Dt)
            {
                tick();
            }

            return t;
        }
    }
}
