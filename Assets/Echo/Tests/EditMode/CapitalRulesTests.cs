using System.Collections.Generic;
using Echo.Capital;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Old Capital's plain rules: the scales, the runner on the ring, the hand, and the last choice.</summary>
    public class CapitalRulesTests
    {
        const float Step = 0.02f;
        const float Radius = 12.2f;

        CapitalConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<CapitalConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // ---- the scales ----------------------------------------------------------------------------------------------------

        static void Weigh(Scales scales, float first, float second, float seconds = 6f)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                scales.Tick(Step, first, second);
            }
        }

        [Test]
        public void TheLighterPan_Rises_AMetreForEachPoint_AndNeverMoreThanItCan()
        {
            var scales = new Scales(_config);
            Weigh(scales, 1f, 2f);
            Assert.That(scales.Rise(0), Is.EqualTo(1f).Within(0.01f));
            Assert.That(scales.Rise(1), Is.EqualTo(-1f).Within(0.01f));
            Weigh(scales, 9f, 1f);
            Assert.That(scales.Rise(0), Is.EqualTo(-_config.MostRise).Within(0.01f));
        }

        [Test]
        public void OnePlayerEach_StaysLevel_AndTheKnotsAreOutOfReach()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, _config.PlayerWeight);
            Assert.That(scales.Rise(0), Is.Zero);
            Assert.That(scales.Reaches(0, false) || scales.Reaches(1, false) || scales.Reaches(0, true), Is.False);
            Assert.That(scales.Cut(0, false), Is.False);
        }

        [Test]
        public void AHeavyGuestBesideYourPartner_LiftsYouToTheKnot()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, _config.PlayerWeight + _config.HeavyWeight);
            Assert.That(scales.Reaches(0, false), Is.True);
            Assert.That(scales.Reaches(1, false), Is.False);
        }

        [Test]
        public void Alone_OneOrdinaryGuestMore_IsEnough()
        {
            var scales = new Scales(_config);
            Weigh(scales, _config.PlayerWeight, 2f * _config.GuestWeight);
            Assert.That(scales.Reaches(0, true), Is.True);
            Assert.That(scales.Reaches(0, false), Is.False);
        }

        [Test]
        public void BothKnotsCut_LetsTheRootGo_AndThePansSettle()
        {
            var scales = new Scales(_config);
            for (int pan = 0; pan < Scales.Pans; pan++)
            {
                Weigh(scales, pan == 0 ? 0f : 3f, pan == 0 ? 3f : 0f, 12f);
                for (int i = 0; i < _config.Strands; i++)
                {
                    Assert.That(scales.IsFree, Is.False);
                    Assert.That(scales.Cut(pan, false), Is.True);
                }

                Assert.That(scales.Cut(pan, false), Is.False, "Nothing is left of it");
            }

            Assert.That(scales.IsFree, Is.True);
            Weigh(scales, 0f, 5f);
            Assert.That(scales.Rise(0), Is.Zero);
        }

        // ---- the runner ----------------------------------------------------------------------------------------------------

        /// <summary>Runs it against hunters who move toward it at a player's pace, or stand.</summary>
        sealed class Chase
        {
            public readonly RunnerChase Runner;
            public readonly float[] At;
            public readonly bool[] Moves;
            public bool Alone;
            public bool Bell;
            readonly float[] _still;

            public Chase(CapitalConfig config, params float[] at)
            {
                Runner = new RunnerChase(config, Radius, 0f);
                At = at;
                Moves = new bool[at.Length];
                _still = new float[at.Length];
                for (int i = 0; i < at.Length; i++)
                {
                    Moves[i] = true;
                }
            }

            public bool Until(System.Func<bool> done, float seconds)
            {
                for (float t = 0f; t < seconds; t += Step)
                {
                    if (done())
                    {
                        return true;
                    }

                    var hunters = new List<RunnerChase.Hunter>();
                    for (int i = 0; i < At.Length; i++)
                    {
                        _still[i] = Moves[i] ? 0f : _still[i] + Step;
                        if (Moves[i])
                        {
                            // One comes from each side.
                            float along = Mathf.DeltaAngle(At[i], Runner.Angle) * Mathf.Deg2Rad * Radius;
                            At[i] += (i % 2 == 0 ? Mathf.Abs(along) > 1.5f ? 1f : 0f : Mathf.Abs(along) > 1.5f ? -1f : 0f) * 7f * Step / Radius * Mathf.Rad2Deg;
                        }

                        hunters.Add(new RunnerChase.Hunter(At[i], _still[i]));
                    }

                    Runner.Tick(Step, hunters, Alone, Bell);
                }

                return done();
            }
        }

        [Test]
        public void OneWhoOnlyRunsAfterIt_NeverCatchesIt()
        {
            var chase = new Chase(_config, -60f);
            Assert.That(chase.Until(() => chase.Runner.State != RunnerState.Runs, 40f), Is.False);
        }

        [Test]
        public void FromBothSides_ItStandsAtBay_AndStrikes_AndIsOpen()
        {
            var chase = new Chase(_config, -80f, 80f);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.AtBay, 15f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Strikes, _config.BayTime + 0.1f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Open, 0.5f), Is.True);
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Leaps, _config.OpenTime + 0.1f), Is.True);
            Assert.That(chase.Runner.Coils, Is.EqualTo(_config.Coils), "Nobody has touched it");
        }

        [Test]
        public void ThreeTimesCaught_ItIsHeld()
        {
            var chase = new Chase(_config, -80f, 80f);
            int crossings = 0;
            for (int coil = _config.Coils; coil > 0; coil--)
            {
                bool crossed = false;
                Assert.That(chase.Until(() =>
                {
                    crossed |= chase.Runner.State == RunnerState.Leaps && chase.Runner.Crosses;
                    return chase.Runner.CanBeCaught;
                }, 30f), Is.True, $"With {coil} coils");
                crossings += crossed ? 1 : 0;
                Assert.That(chase.Runner.Catch(), Is.True);
                Assert.That(chase.Runner.Catch(), Is.False, "Once each time");
                Assert.That(chase.Runner.Coils, Is.EqualTo(coil - 1));
            }

            Assert.That(chase.Runner.State, Is.EqualTo(RunnerState.Held));
            Assert.That(crossings, Is.EqualTo(1), "Once over the middle, the last time");
        }

        [Test]
        public void TheSecondTime_ItLeapsOverWhoeverOnlyStandsThere()
        {
            var chase = new Chase(_config, -80f, 80f);
            Assert.That(chase.Until(() => chase.Runner.CanBeCaught, 30f), Is.True);
            chase.Runner.Catch();
            Assert.That(chase.Until(() => chase.Runner.State == RunnerState.Runs, 6f), Is.True);
            chase.Moves[1] = false;
            bool leapt = false;
            chase.Until(() =>
            {
                leapt |= chase.Runner.State == RunnerState.Leaps;
                return chase.Runner.State == RunnerState.AtBay;
            }, 12f);
            Assert.That(leapt, Is.True);
        }

        [Test]
        public void Alone_YouGetItWhileItIsOutOfBreath()
        {
            var chase = new Chase(_config, -60f) { Alone = true };
            Assert.That(chase.Until(() => chase.Runner.CanBeCaught, 40f), Is.True);
        }

        [Test]
        public void EveryLeap_StaysOnTheRing()
        {
            var chase = new Chase(_config, -80f, 80f);
            chase.Until(() =>
            {
                Assert.That(chase.Runner.Angle, Is.InRange(0f, 360f));
                Assert.That(chase.Runner.Share, Is.InRange(0f, 1f));
                return false;
            }, 40f);
        }

        // ---- the hand ------------------------------------------------------------------------------------------------------

        void Wait(ClutchedHand hand, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                hand.Tick(Step);
            }
        }

        [Test]
        public void TheHand_OpensFingerByFinger_FromBothSidesOfTheWater()
        {
            var hand = new ClutchedHand(_config);
            for (int finger = 0; finger < ClutchedHand.Fingers; finger++)
            {
                Assert.That(hand.Turn, Is.EqualTo(finger));
                Assert.That(hand.GateIsOpen(finger), Is.True);
                Assert.That(hand.GateIsOpen(finger + 1), Is.False);
                Assert.That(hand.StrikeRing(finger), Is.False, "Not before the finger has let go");
                for (int blow = 0; blow < _config.PillarBlows; blow++)
                {
                    Assert.That(hand.Stands(finger), Is.True);
                    Assert.That(hand.StrikePillar(finger), Is.True);
                }

                Assert.That(hand.Stands(finger), Is.False);
                Assert.That(hand.StrikePillar(finger), Is.False);
                Assert.That(hand.StrikeRing(finger), Is.False, "It is still curling up");
                Wait(hand, _config.FingerTime + 0.1f);
                for (int blow = 0; blow < _config.RingBlows; blow++)
                {
                    Assert.That(hand.StrikeRing(finger), Is.True);
                }

                Assert.That(hand.Curl(finger), Is.EqualTo(1f));
            }

            Assert.That(hand.IsOpen, Is.True);
            Assert.That(hand.StrikePillar(ClutchedHand.Fingers) || hand.StrikeRing(ClutchedHand.Fingers), Is.False);
        }

        [Test]
        public void APillarOutOfTurn_Holds()
        {
            var hand = new ClutchedHand(_config);
            Assert.That(hand.StrikePillar(2), Is.False);
            Assert.That(hand.Stands(2), Is.True);
            Assert.That(hand.Curl(2), Is.Zero);
        }

        // ---- the well ------------------------------------------------------------------------------------------------------

        static bool StandInWell(MirrorWell well, int player, float seconds)
        {
            bool turned = false;
            for (float t = 0f; t < seconds; t += Step)
            {
                turned |= well.Step(player, true, Step);
            }

            return turned;
        }

        [Test]
        public void TheWell_TurnsWhoeverStepsIn_AndNotAgainWhileTheyStandThere()
        {
            var well = new MirrorWell(1f);
            Assert.That(well.Step(0, true, Step), Is.True);
            Assert.That(well.Below, Is.EqualTo(0));
            Assert.That(StandInWell(well, 0, 5f), Is.False, "They haven't left it yet");
            Assert.That(well.Below, Is.EqualTo(0));
        }

        [Test]
        public void TheWell_LetsWhoeverIsBelowPassThrough_AndBringsThemUpWhenTheyStay()
        {
            var well = new MirrorWell(1f);
            well.Step(0, true, Step);
            well.Step(0, false, Step);
            StandInWell(well, 0, 0.6f);
            well.Step(0, false, Step);
            Assert.That(well.Below, Is.EqualTo(0), "Only passing through");
            Assert.That(StandInWell(well, 0, 1.1f), Is.True);
            Assert.That(well.Below, Is.EqualTo(-1));
            Assert.That(StandInWell(well, 0, 3f), Is.False, "And stays above");
            Assert.That(well.Below, Is.EqualTo(-1));
        }

        [Test]
        public void TheWell_HasRoomForOne()
        {
            var well = new MirrorWell(1f);
            well.Step(0, true, Step);
            well.Step(0, false, Step);
            Assert.That(well.Step(1, true, Step), Is.True);
            Assert.That(well.Below, Is.EqualTo(1));
        }

        // ---- the last choice -----------------------------------------------------------------------------------------------

        void Stand(LastChoice choice, Side one, Side two, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                choice.Stand(0, one, Step);
                choice.Stand(1, two, Step);
            }
        }

        [Test]
        public void TheSameSide_IsTheEnding()
        {
            var choice = new LastChoice(_config, 2);
            Stand(choice, Side.LetGo, Side.None, 5f);
            Assert.That(choice.IsMade, Is.False, "It takes both");
            Stand(choice, Side.LetGo, Side.LetGo, _config.ChoiceTime + 0.1f);
            Assert.That(choice.IsMade, Is.True);
            Assert.That(choice.Divides, Is.False);
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void WhoeverWalksOver_StartsAgain()
        {
            var choice = new LastChoice(_config, 2);
            Stand(choice, Side.HoldOn, Side.None, _config.ChoiceTime * 0.9f);
            Stand(choice, Side.LetGo, Side.None, _config.ChoiceTime * 0.5f);
            Assert.That(choice.Share(0), Is.EqualTo(0.5f).Within(0.05f));
        }

        [Test]
        public void DifferentSides_AreSettledByTheWinner_Once()
        {
            var choice = new LastChoice(_config, 2);
            Stand(choice, Side.HoldOn, Side.LetGo, _config.ChoiceTime + 0.1f);
            Assert.That(choice.Divides, Is.True);
            Assert.That(choice.Ending, Is.EqualTo(Side.None));
            choice.Win(1);
            choice.Win(0);
            Assert.That(choice.Ending, Is.EqualTo(Side.LetGo));
        }

        [Test]
        public void Alone_YouSimplyChoose()
        {
            var choice = new LastChoice(_config, 1);
            for (float t = 0f; t < _config.ChoiceTime + 0.1f; t += Step)
            {
                choice.Stand(0, Side.HoldOn, Step);
            }

            Assert.That(choice.Ending, Is.EqualTo(Side.HoldOn));
        }
    }
}
