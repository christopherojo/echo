using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The rules of the players' own double (docs/design/enemies/old-capital.md).</summary>
    public class DoubleBrainTests
    {
        const float Tick = 1f / 60f;

        DoubleConfig _config;
        DoubleBrain _brain;
        readonly List<DoubleFoe> _foes = new List<DoubleFoe>();
        readonly List<DoubleEvent> _told = new List<DoubleEvent>();
        readonly List<DoubleHit> _hits = new List<DoubleHit>();
        float _now;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DoubleConfig>();
            _config.FirstOpen = 0f; // the long first openings have a test of their own
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        static float[] Shares(params (GuardMove move, float share)[] of)
        {
            var shares = new float[MoveLedger.Moves];
            foreach ((GuardMove move, float share) in of)
            {
                shares[(int)move] = share;
            }

            return shares;
        }

        static readonly float[] ComboLover = Shares((GuardMove.LightCombo, 0.45f), (GuardMove.Heavy, 0.2f), (GuardMove.Aerial, 0.1f), (GuardMove.DashSlash, 0.05f), (GuardMove.Echo, 0.2f));
        static readonly float[] Jumper = Shares((GuardMove.JumpingHeavy, 0.4f), (GuardMove.Aerial, 0.25f), (GuardMove.RollingLunge, 0.15f), (GuardMove.Roll, 0.2f));
        static readonly float[] Parrier = Shares((GuardMove.ChargedHeavy, 0.3f), (GuardMove.DashSlash, 0.15f), (GuardMove.LightCombo, 0.15f), (GuardMove.Parry, 0.3f), (GuardMove.Roll, 0.1f));

        void Fight(float[] one, float[] two = null, int seed = 5)
        {
            _brain = new DoubleBrain(_config, new DoubleGround(Vector2.zero, 17.4f), new[] { one, two ?? one }, seed) { Together = two != null };
            _foes.Clear();
            _foes.Add(new DoubleFoe(0, new Vector2(-3f, -6f)));
            if (two != null)
            {
                _foes.Add(new DoubleFoe(1, new Vector2(3f, -6f)));
            }

            _told.Clear();
            _hits.Clear();
            _now = 0f;
            _brain.Stand(Vector2.zero, 180f);
            _brain.Begin();
        }

        void Step()
        {
            _now += Tick;
            _hits.AddRange(_brain.Tick(Tick, _foes));
            _told.AddRange(_brain.Events);
        }

        void Until(Func<bool> done, float most, string what)
        {
            for (float t = 0f; t < most && !done(); t += Tick)
            {
                Step();
            }

            Assert.That(done(), Is.True, what);
        }

        void Move(int id, Vector2 at, bool alive = true) => _foes[id] = new DoubleFoe(id, at, alive);

        DoubleWound Hit(int player, GuardMove move, float damage, Vector2 from, int step = 0) =>
            _brain.Strike(player, move, step, damage, from, move != GuardMove.LightCombo, 0f, _now);

        void UntilOpen() => Until(() => _brain.IsOpen, 20f, "It opens");

        void HurtTo(float share)
        {
            for (int i = 0; i < 400 && _brain.Health > _brain.MaxHealth * share; i++)
            {
                UntilOpen();
                _brain.Strike(0, (GuardMove)(1 + i % 6), 0, 6f, _brain.Body.At, false, 0f, _now, echo: true);
            }

            Assert.That(_brain.Health, Is.LessThanOrEqualTo(_brain.MaxHealth * share));
        }

        // ---- Its hand -------------------------------------------------------------------------------------------------------

        [Test]
        public void TheHandIsWhatYouUseMost_AndTheHabitToo()
        {
            var hand = new DoubleHand(_config, Jumper, new System.Random(1));
            Assert.That(hand.Attacks, Is.EqualTo(new[] { GuardMove.JumpingHeavy, GuardMove.Aerial, GuardMove.RollingLunge }));
            Assert.That(hand.Habit, Is.EqualTo(GuardMove.Roll));
            Assert.That(hand.Attacks, Has.No.Member(hand.Least));
            Assert.That(new DoubleHand(_config, ComboLover, new System.Random(1)).Habit, Is.EqualTo(GuardMove.Echo));
        }

        [Test]
        public void TooFewMoves_AreFilledUpFromTheGuardsSchool()
        {
            var hand = new DoubleHand(_config, Shares((GuardMove.Aerial, 0.5f), (GuardMove.Heavy, 0.5f)), new System.Random(1));
            Assert.That(hand.Attacks, Is.EquivalentTo(new[] { GuardMove.Aerial, GuardMove.Heavy, GuardMove.LightCombo }));
            Assert.That(hand.Habit, Is.EqualTo(GuardMove.Parry));
        }

        [Test]
        public void NoAttackComesMoreThanTheMostOfOne_AndNoneThreeTimesRunning([Values(1, 2, 3)] int seed)
        {
            foreach (float[] shares in new[] { ComboLover, Jumper, Parrier, Shares((GuardMove.JumpingHeavy, 1f)) })
            {
                var hand = new DoubleHand(_config, shares, new System.Random(seed));
                Assert.That(hand.Shares.Sum(), Is.EqualTo(1f).Within(0.001f));
                Assert.That(hand.Shares.Max(), Is.LessThanOrEqualTo(_config.MostOfOne + 0.001f));
                GuardMove[] picks = Enumerable.Range(0, 600).Select(_ => hand.Pick(false, out DoubleRhythm _)).ToArray();
                Assert.That(picks.GroupBy(move => move).Max(group => group.Count()) / 600f, Is.LessThan(_config.MostOfOne + 0.05f));
                for (int i = 2; i < picks.Length; i++)
                {
                    Assert.That(picks[i] == picks[i - 1] && picks[i] == picks[i - 2], Is.False, "Three times running.");
                }
            }
        }

        [Test]
        public void WhoKnowsOnlyOneMove_GetsItInThreeRhythms_AndTheRestFromTheSchool()
        {
            var hand = new DoubleHand(_config, Shares((GuardMove.JumpingHeavy, 0.8f), (GuardMove.Aerial, 0.2f)), new System.Random(3));
            Assert.That(hand.IsOneTrick, Is.True);
            Assert.That(hand.Attacks, Is.EqualTo(new[] { GuardMove.JumpingHeavy, GuardMove.LightCombo, GuardMove.Heavy }));
            var seen = new List<DoubleRhythm>();
            for (int i = 0; i < 60; i++)
            {
                GuardMove move = hand.Pick(false, out DoubleRhythm rhythm);
                Assert.That(move == GuardMove.JumpingHeavy || rhythm == DoubleRhythm.Plain, Is.True);
                if (move == GuardMove.JumpingHeavy)
                {
                    Assert.That(seen.Count == 0 || seen[seen.Count - 1] != rhythm, Is.True, "The same way twice running.");
                    seen.Add(rhythm);
                }
            }

            Assert.That(seen.Distinct().Count(), Is.EqualTo(3));
            Assert.That(new DoubleHand(_config, ComboLover, new System.Random(3)).IsOneTrick, Is.False);
        }

        [Test]
        public void WhatYouDoLeast_ComesOnlyInTheLastPart()
        {
            var hand = new DoubleHand(_config, Jumper, new System.Random(3));
            Assert.That(Enumerable.Range(0, 200).Select(_ => hand.Pick(false, out DoubleRhythm _)).ToArray(), Has.No.Member(hand.Least));
            Assert.That(Enumerable.Range(0, 200).Select(_ => hand.Pick(true, out DoubleRhythm _)).ToArray(), Has.Member(hand.Least));
        }

        // ---- What it knows --------------------------------------------------------------------------------------------------

        [Test]
        public void AKnownBlowGoesThroughWeakly_AnOrdinaryOneInFull_AnUnknownOneDeep()
        {
            var memory = new DoubleMemory(_config, new[] { Shares((GuardMove.LightCombo, 0.3f), (GuardMove.Heavy, 0.24f), (GuardMove.Aerial, 0.23f), (GuardMove.DashSlash, 0.2f), (GuardMove.JumpingHeavy, 0.03f)) });
            Assert.That(memory.Read(0, GuardMove.LightCombo), Is.EqualTo(BlowRead.Known));
            Assert.That(memory.Through(0, GuardMove.LightCombo), Is.EqualTo(_config.KnownThrough).Within(0.06f));
            Assert.That(memory.Read(0, GuardMove.Heavy), Is.EqualTo(BlowRead.Ordinary));
            Assert.That(memory.Through(0, GuardMove.Heavy), Is.EqualTo(1f));
            Assert.That(memory.Read(0, GuardMove.JumpingHeavy), Is.EqualTo(BlowRead.Unknown));
            Assert.That(memory.Through(0, GuardMove.JumpingHeavy), Is.EqualTo(_config.UnknownThrough));
        }

        [Test]
        public void ANewTrickIsAnOldOneAfterEightToTenBlows()
        {
            var memory = new DoubleMemory(_config, new[] { ComboLover });
            int blows = 0;
            while (memory.Share(0, GuardMove.RollingLunge) <= _config.KnownFrom && blows < 100)
            {
                memory.Learn(0, GuardMove.RollingLunge, 0, blows * 3f);
                blows++;
            }

            Assert.That(blows, Is.InRange(8, 10));
        }

        [Test]
        public void EveryMoveAloneGetsWorse_ButNeverWorthNothing([Values(0, 1, 2, 3, 4, 5, 6)] int which)
        {
            var move = (GuardMove)which;
            foreach (float[] shares in new[] { ComboLover, Jumper, Parrier, new MoveLedger().Shares(0) })
            {
                var memory = new DoubleMemory(_config, new[] { shares });
                float before = float.MaxValue, all = 0f;
                for (int i = 0; i < 30; i++)
                {
                    memory.Learn(0, move, 0, i * 3f);
                    float through = memory.Through(0, move);
                    Assert.That(through, Is.LessThanOrEqualTo(before + 0.0001f), $"Blow {i}");
                    before = through;
                    all += through;
                }

                Assert.That(before, Is.InRange(0.25f, 0.4f), "Much less than another blow, but one still sees it.");
                Assert.That(all, Is.LessThan(15f), "Thirty blows are worth less than half as many different ones.");
            }
        }

        [Test]
        public void ChangingAboutWorks()
        {
            foreach (float[] shares in new[] { ComboLover, Jumper, Parrier })
            {
                var memory = new DoubleMemory(_config, new[] { shares });
                float all = 0f;
                for (int i = 0; i < 35; i++)
                {
                    var move = (GuardMove)(i % MoveLedger.Attacks);
                    memory.Learn(0, move, 0, i * 3f);
                    all += memory.Through(0, move);
                }

                Assert.That(all / 35f, Is.GreaterThan(0.75f), "Whoever uses all they have gets nearly everything through.");
            }
        }

        [Test]
        public void EachPlayerHasTheirOwnList()
        {
            var memory = new DoubleMemory(_config, new[] { ComboLover, Jumper });
            Assert.That(memory.Read(0, GuardMove.LightCombo), Is.EqualTo(BlowRead.Known));
            Assert.That(memory.Read(1, GuardMove.LightCombo), Is.EqualTo(BlowRead.Unknown), "Fight like your partner.");
            for (int i = 0; i < 9; i++)
            {
                memory.Learn(0, GuardMove.Heavy, 0, i * 3f);
            }

            Assert.That(memory.Read(1, GuardMove.Heavy), Is.EqualTo(BlowRead.Unknown), "What one of you shows it says nothing of the other.");
        }

        [Test]
        public void TheCutsOfOneComboAreOneBlow()
        {
            var memory = new DoubleMemory(_config, new[] { Jumper });
            Assert.That(memory.Learn(0, GuardMove.LightCombo, 0, 1f), Is.True);
            Assert.That(memory.Learn(0, GuardMove.LightCombo, 1, 1.5f), Is.False);
            Assert.That(memory.Learn(0, GuardMove.LightCombo, 2, 2f), Is.False);
            Assert.That(memory.InARow(0, GuardMove.LightCombo), Is.EqualTo(1));
            Assert.That(memory.Learn(0, GuardMove.LightCombo, 0, 3f), Is.True);
        }

        // ---- Its attacks ----------------------------------------------------------------------------------------------------

        /// <summary>Plays one stroke against somebody who does as told, and says when it met them.</summary>
        List<float> Play(GuardMove move, Func<float, Vector2> player, out DoubleStroke stroke, DoubleRhythm rhythm = DoubleRhythm.Plain)
        {
            stroke = new DoubleStroke(_config, move, rhythm, 0, 0);
            var ground = new DoubleGround(Vector2.zero, 17.4f);
            Vector2 at = Vector2.zero, blowFrom = at;
            float heading = DoubleStroke.Heading(player(0f));
            stroke.Begin(at, heading, 1f);
            var met = new List<float>();
            int seen = -1;
            while (!stroke.IsOver)
            {
                float before = stroke.Time;
                stroke.Tick(Tick, player(before), ref at, ref heading, ground);
                for (int i = 0; i < stroke.AllBlows.Length; i++)
                {
                    DoubleBlow blow = stroke.AllBlows[i];
                    if (stroke.Time < blow.At || before > blow.At + _config.BlowTime)
                    {
                        continue;
                    }

                    if (seen < i)
                    {
                        seen = i;
                        blowFrom = at;
                    }

                    if (stroke.HitBy[i] == 0 && blow.Reaches(player(stroke.Time) - (blow.Straight ? blowFrom : at), DoubleStroke.Forward(heading)))
                    {
                        stroke.HitBy[i] = 1;
                        met.Add(stroke.Time);
                    }
                }
            }

            return met;
        }

        [Test]
        public void EveryAttackMeetsSomebodyWhoOnlyStandsThere([Values(0, 1, 2, 3, 4, 5, 6)] int which, [Values] DoubleRhythm rhythm)
        {
            var move = (GuardMove)which;
            foreach (float distance in new[] { 1.3f, _config.For(move).From })
            {
                List<float> met = Play(move, _ => new Vector2(0f, distance), out DoubleStroke stroke, rhythm);
                Assert.That(met.Count, Is.EqualTo(stroke.AllBlows.Length), $"{move} from {distance} m");
            }
        }

        [Test]
        public void TheWindUpsAndTheLateThirdCutAreAsWritten()
        {
            var combo = new DoubleStroke(_config, GuardMove.LightCombo, DoubleRhythm.Plain, 0, 0);
            Assert.That(combo.AllBlows.Select(blow => blow.At).ToArray(), Is.EqualTo(new[] { 0.5f, 0.92f, 1.52f }).Within(0.001f));
            Assert.That(combo.AllBlows.Select(blow => blow.Damage).ToArray(), Is.EqualTo(new[] { 10f, 10f, 16f }));
            Assert.That(new DoubleStroke(_config, GuardMove.Heavy, DoubleRhythm.Plain, 0, 0).Windup, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(new DoubleStroke(_config, GuardMove.Heavy, DoubleRhythm.Held, 0, 0).Windup, Is.EqualTo(0.975f).Within(0.001f));
        }

        static Func<float, Vector2> Runs(Vector2 from, float after, Vector2 way) => t => from + way.normalized * (7f * Mathf.Max(0f, t - after));

        [Test]
        public void TheHeavy_MissesWhoStepsAside() =>
            Assert.That(Play(GuardMove.Heavy, Runs(new Vector2(0f, 2f), 0.45f, Vector2.right), out _), Is.Empty);

        [Test]
        public void TheLunge_MissesWhoTakesHalfAStepAside() =>
            Assert.That(Play(GuardMove.RollingLunge, Runs(new Vector2(0f, 5f), 0.4f, Vector2.right), out _), Is.Empty);

        [Test]
        public void TheJump_MissesWhoWalksUnderItAndOutBehind() =>
            Assert.That(Play(GuardMove.JumpingHeavy, Runs(new Vector2(0f, 4f), 0.3f, Vector2.down), out _), Is.Empty);

        [Test]
        public void TheDashSlash_ReachesWhoBacksOff() =>
            Assert.That(Play(GuardMove.DashSlash, Runs(new Vector2(0f, 3f), 0.15f, Vector2.up), out _), Is.Not.Empty);

        [Test]
        public void TheCombo_LeavesWhoBacksOffAfterTheSecondCut() =>
            Assert.That(Play(GuardMove.LightCombo, Runs(new Vector2(0f, 2f), 0.98f, Vector2.up), out _).Count, Is.EqualTo(2));

        [Test]
        public void AnEchoRepeatsAStrokeFromTheSameSpotInTheSameWay([Values(0, 1, 2, 3, 4, 5, 6)] int which)
        {
            var ground = new DoubleGround(Vector2.zero, 17.4f);
            var stroke = new DoubleStroke(_config, (GuardMove)which, DoubleRhythm.Plain, 0, 0);
            Vector2 at = new Vector2(1f, 1f), target = new Vector2(2f, 4.5f);
            float heading = 0f;
            stroke.Begin(at, heading, -1f);
            while (!stroke.IsOver)
            {
                target += Vector2.right * (2f * Tick);
                stroke.Tick(Tick, target, ref at, ref heading, ground);
            }

            var echo = new DoubleStroke(stroke, 1, 0.5f);
            Vector2 again = echo.From;
            float turned = 0f;
            Assert.That(again, Is.EqualTo(new Vector2(1f, 1f)));
            while (!echo.IsOver)
            {
                echo.Tick(Tick, new Vector2(-9f, -9f), ref again, ref turned, ground);
            }

            Assert.That((again - at).magnitude, Is.LessThan(0.35f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(turned, heading)), Is.LessThan(8f));
            Assert.That(echo.Style, Is.EqualTo(1));
        }

        // ---- Blows it takes -------------------------------------------------------------------------------------------------

        [Test]
        public void EveryBlowCostsItSomething_LittleOnItsSword_MoreFromBehind_AndAllOfItOpen()
        {
            Fight(ComboLover, Jumper);
            Step();
            float health = _brain.Health;
            DoubleWound front = Hit(0, GuardMove.Heavy, 20f, _brain.Body.At + _brain.Body.Forward);
            Assert.That(front.Taken, Is.EqualTo(DoubleTaken.Guarded));
            Assert.That(front.Damage, Is.EqualTo(20f * _brain.Memory.Through(0, GuardMove.Heavy) * _config.GuardShare).Within(0.01f));
            Assert.That(health - _brain.Health, Is.EqualTo(front.Damage).Within(0.01f), "The bar goes down by what is told.");
            DoubleWound back = Hit(0, GuardMove.Heavy, 20f, _brain.Body.At - _brain.Body.Forward);
            Assert.That(back.Taken, Is.EqualTo(DoubleTaken.Cut));
            Assert.That(back.Damage, Is.EqualTo(20f * _brain.Memory.Through(0, GuardMove.Heavy) * _config.BackShare).Within(0.01f));
            UntilOpen();
            Assert.That(Hit(1, GuardMove.Heavy, 20f, _brain.Body.At + _brain.Body.Forward).Damage, Is.EqualTo(28f).Within(0.01f), "Player 2 never uses it.");
        }

        [Test]
        public void EnoughBlowsKnockItsSwordAside_AndThatOpensIt()
        {
            Fight(ComboLover, Jumper);
            Step();
            float before = 0f;
            for (int i = 0; i < 60 && !_brain.IsOpen; i++)
            {
                Assert.That(_brain.Strain, Is.GreaterThanOrEqualTo(before));
                before = _brain.Strain;
                Hit(i % 2, (GuardMove)(i % 7), 15f, _brain.Body.At + _brain.Body.Forward);
            }

            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.KnockedOpen));
            Assert.That(_brain.Strain, Is.Zero, "Then it begins again.");
        }

        [Test]
        public void ItsOpeningsAreLong_UntilSomebodyHasStruckItInOne()
        {
            _config.FirstOpen = 2.6f;
            Fight(ComboLover, Jumper);
            for (int i = 0; i < 2; i++)
            {
                Until(() => _brain.IsOpen && _brain.Body.Time < 0.02f, 20f, "It opens");
                Assert.That(_brain.Body.Lasts, Is.EqualTo(2.6f), "Nobody has struck it yet.");
                Until(() => !_brain.IsOpen, 3f, "It shuts");
            }

            UntilOpen();
            Hit(0, GuardMove.Heavy, 10f, _brain.Body.At);
            Until(() => !_brain.IsOpen, 3f, "It shuts");
            UntilOpen();
            Assert.That(_brain.Body.Lasts, Is.LessThan(2.6f));
        }

        [Test]
        public void ABlowItDoesntKnowBreaksAPieceOut_AndAKnownOneDoesnt()
        {
            Fight(ComboLover, Jumper);
            UntilOpen();
            Hit(0, GuardMove.LightCombo, 10f, _brain.Body.At);
            Assert.That(_brain.PiecesLost, Is.Zero);
            Hit(0, GuardMove.RollingLunge, 10f, _brain.Body.At);
            Assert.That(_brain.PiecesLost, Is.EqualTo(1));
            _brain.Reset();
            Assert.That(_brain.PiecesLost, Is.Zero, "Whole again when you come back.");
        }

        [Test]
        public void TheTestingSwitch_LetsItGoOnInTheSecondPart()
        {
            Fight(ComboLover, Jumper);
            _brain.Stand(Vector2.zero, 0f);
            _brain.Begin(_config.SecondPart);
            Assert.That(_brain.Part, Is.EqualTo(2));
            Assert.That(_brain.Health, Is.EqualTo(_brain.MaxHealth * _config.SecondPart).Within(0.01f));
            Assert.That(_brain.PiecesLost, Is.GreaterThan(0), "One sees what it has lost");
        }

        [Test]
        public void AHeavyBlowBreaksItsCharge_UntilTheSecondFlash()
        {
            Fight(Shares((GuardMove.ChargedHeavy, 1f)), Shares((GuardMove.ChargedHeavy, 1f)));
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.Body.Stroke.CanBeBroken && _brain.Body.Stroke.Time > 0.5f, 60f, "It charges");
            Assert.That(Hit(0, GuardMove.LightCombo, 10f, _brain.Body.At + _brain.Body.Forward).Taken, Is.EqualTo(DoubleTaken.Guarded), "A light one doesn't.");
            Assert.That(Hit(0, GuardMove.Heavy, 10f, _brain.Body.At + _brain.Body.Forward).Taken, Is.EqualTo(DoubleTaken.BrokeCharge));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.BrokenOpen));
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.Body.Stroke.Move == GuardMove.ChargedHeavy && !_brain.Body.Stroke.CanBeBroken, 60f, "It charges again");
            Assert.That(Hit(0, GuardMove.Heavy, 10f, _brain.Body.At + _brain.Body.Forward).Taken, Is.EqualTo(DoubleTaken.Guarded), "Too late.");
        }

        [Test]
        public void ItNeverTakesItsStanceTwice_WithoutAnAttackBetween()
        {
            Fight(Parrier, Parrier);
            for (float t = 0f; t < 90f; t += Tick)
            {
                Step();
            }

            DoubleEventKind[] order = _told.Where(one => one.Who.IsBody && (one.Kind == DoubleEventKind.TookStance || one.Kind == DoubleEventKind.Began)).Select(one => one.Kind).ToArray();
            Assert.That(order.Count(one => one == DoubleEventKind.TookStance), Is.GreaterThan(4));
            for (int i = 1; i < order.Length; i++)
            {
                Assert.That(order[i] == DoubleEventKind.TookStance && order[i - 1] == DoubleEventKind.TookStance, Is.False);
            }
        }

        [Test]
        public void ItsStanceAnswersFromTheFront_AndNotFromBehind()
        {
            Fight(Parrier, Parrier);
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It takes its stance");
            Vector2 front = _brain.Body.At + _brain.Body.Forward * 1.5f, behind = _brain.Body.At - _brain.Body.Forward * 1.5f;
            Assert.That(Hit(1, GuardMove.Heavy, 10f, behind).Taken, Is.EqualTo(DoubleTaken.Cut));
            Move(0, front);
            _hits.Clear();
            Assert.That(Hit(0, GuardMove.Heavy, 10f, front).Taken, Is.EqualTo(DoubleTaken.Answered));
            float asked = _now;
            Until(() => _hits.Any(hit => hit.Act == DoubleAct.Riposte), 1f, "The answer");
            Assert.That(_now - asked, Is.EqualTo(_config.RiposteTime).Within(0.04f));
            Assert.That(_hits.Last().Damage, Is.EqualTo(_config.RiposteDamage));
        }

        [Test]
        public void WhenTheStanceEndsItIsOpen()
        {
            Fight(Parrier, Parrier);
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It takes its stance");
            float since = _now;
            UntilOpen();
            Assert.That(_now - since, Is.EqualTo(_config.StanceTime).Within(0.05f));
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.StanceOpen));
        }

        [Test]
        public void WhoRollsALot_MeetsOneThatSlipsAwayFromTheLastBlow()
        {
            Fight(Jumper, Jumper);
            UntilOpen();
            Hit(0, GuardMove.LightCombo, 5f, _brain.Body.At, 0);
            Hit(0, GuardMove.LightCombo, 5f, _brain.Body.At, 1);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Open), "Open is open: it takes the whole combo.");
            Until(() => _brain.Body.Act == DoubleAct.Attack && _brain.CanBeReached, 20f, "It strikes");
            Vector2 at = _brain.Body.At, behind = at - _brain.Body.Forward;
            Hit(0, GuardMove.LightCombo, 5f, behind, 0);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Attack));
            Hit(0, GuardMove.LightCombo, 5f, behind, 1);
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Slip));
            Until(() => !_brain.CanBeReached, 0.3f, "It rolls before the third");
            Until(() => _brain.Body.Act == DoubleAct.Attack, 1f, "It comes back with its next attack");
            Assert.That((_brain.Body.At - at).magnitude, Is.GreaterThan(2.4f));
        }

        [Test]
        public void YourFavouriteFromTooFarAway_LuresItIntoTheAir()
        {
            Fight(ComboLover, ComboLover);
            Until(() => _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Time > 0.1f, 10f, "It is on its way");
            _foes[0] = new DoubleFoe(0, _brain.Body.At + Vector2.down * 4.5f, strikes: GuardMove.DashSlash);
            Step();
            Assert.That(_brain.Body.Act, Is.Not.EqualTo(DoubleAct.Snap), "It doesn't expect that one.");
            Until(() => _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Time > 0.1f, 10f, "On its way again");
            _foes[0] = new DoubleFoe(0, _brain.Body.At + Vector2.down * 4.5f, strikes: GuardMove.LightCombo);
            Step();
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Snap));
            Move(0, _foes[0].At);
            Move(1, _foes[0].At + Vector2.right);
            _hits.Clear();
            UntilOpen();
            Assert.That(_hits, Is.Empty, "It struck the air.");
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.BaitOpen));
        }

        [Test]
        public void AParriedThirdCutOpensItForLong()
        {
            Fight(Shares((GuardMove.LightCombo, 1f)), Shares((GuardMove.LightCombo, 1f)));
            foreach (int parry in new[] { 1, 2 })
            {
                _hits.Clear();
                Until(() => _hits.Any(hit => hit.Stroke != null && hit.Stroke.Move == GuardMove.LightCombo && hit.Blow == parry), 60f, "A cut lands");
                _brain.Parried(_hits.Last());
                if (parry == 1)
                {
                    Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Attack), "The second goes on into the third.");
                }
            }

            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.ThirdParriedOpen));
        }

        /// <summary>N305: its big blows open it, the quick ones are only stopped.</summary>
        [Test]
        public void OnlyItsBigBlows_OpenItWhenParried([Values(1, 4, 5, 6)] int which)
        {
            var move = (GuardMove)which;
            bool big = move == GuardMove.Heavy || move == GuardMove.RollingLunge;
            Fight(Shares((move, 1f)), Shares((move, 1f)));
            Until(() => _hits.Any(hit => hit.Stroke.Move == move && hit.Stroke.Rhythm == DoubleRhythm.Plain && hit.Stroke == _brain.Body.Stroke), 60f, "It lands");
            _brain.Parried(_hits.Last());
            Assert.That(_brain.Body.Act, Is.EqualTo(big ? DoubleAct.Open : DoubleAct.Attack));
            if (big)
            {
                Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.For(move).Open + _config.ParriedMore).Within(0.001f));
            }
        }

        /// <summary>Gold: parry. Red: dodge. Never both, and one of them before every blow that lands.</summary>
        [Test]
        public void BeforeEachBlow_OneSignShows_RedForWhatNoParryHolds([Values(0, 1, 2, 3, 4, 5, 6)] int which)
        {
            var move = (GuardMove)which;
            bool heavy = move == GuardMove.ChargedHeavy || move == GuardMove.JumpingHeavy;
            Fight(Shares((move, 1f)), Shares((move, 1f)));
            int blows = 0;
            for (float t = 0f; t < 60f; t += Tick)
            {
                DoubleFighter body = _brain.Body;
                float gold = 0f, red = 0f;
                foreach (DoubleFoe foe in _foes)
                {
                    gold = Mathf.Max(gold, _brain.TimeToBlow(body, foe.At));
                    red = Mathf.Max(red, _brain.TimeToHeavy(body, foe.At));
                }

                Assert.That(gold > 0f && red > 0f, Is.False, "Both at once");
                bool strikes = body.Act == DoubleAct.Attack && body.Stroke.Move == move;
                _hits.Clear();
                Step();
                if (strikes && _hits.Any(hit => hit.By == body) && gold + red > 0f)
                {
                    blows++;
                    Assert.That(red > 0f, Is.EqualTo(heavy));
                }
            }

            Assert.That(blows, Is.GreaterThan(2));
        }

        [Test]
        public void ItsAnswer_IsOnlyStopped()
        {
            Fight(Parrier, Parrier);
            Until(() => _brain.Body.Act == DoubleAct.Stance, 60f, "It takes its stance");
            Vector2 front = _brain.Body.At + _brain.Body.Forward * 1.5f;
            Move(0, front);
            _hits.Clear();
            Hit(0, GuardMove.Heavy, 10f, front);
            Until(() => _hits.Any(hit => hit.Act == DoubleAct.Riposte), 1f, "The answer");
            _brain.Parried(_hits.Last());
            Assert.That(_brain.Body.Act, Is.EqualTo(DoubleAct.Riposte));
        }

        // ---- From behind ----------------------------------------------------------------------------------------------------

        /// <summary>N316, N350: from the end of a roll past somebody to its blow one can turn round, and not much longer. Sometimes it holds back.</summary>
        [Test]
        public void ItsDashSlash_GivesThemTimeToTurnRound_AndNoMore([Values(0.8f, 1f)] float haste, [Values] bool late)
        {
            var stroke = new DoubleStroke(_config, GuardMove.DashSlash, DoubleRhythm.Plain, 0, 0, haste: haste, late: late);
            Vector2 at = Vector2.zero, target = new Vector2(0f, 3f);
            float heading = 0f;
            stroke.Begin(at, heading, 1f);
            float past = -1f;
            while (stroke.Time < stroke.Windup)
            {
                stroke.Tick(Tick, target, ref at, ref heading, new DoubleGround(Vector2.zero, 17.4f));
                past = past < 0f && at.y > target.y + 1f ? stroke.Time : past;
                if (stroke.Time > _config.DashRollTime + 0.15f)
                {
                    Assert.That(Vector2.Angle(DoubleStroke.Forward(heading), target - at), Is.LessThan(5f), "It has turned round, and one sees it");
                }
            }

            Assert.That(past, Is.GreaterThan(0f), "It rolls past them");
            Assert.That(stroke.Windup - _config.DashRollTime, Is.EqualTo(late ? _config.AfterRollLate : _config.AfterRoll).Within(0.001f));
            Assert.That(_config.AfterRoll, Is.InRange(0.3f, 0.4f), "The star shows 0.18 s before the blow, and they have to turn first.");
        }

        [Test]
        public void AfterEveryRollPastSomebody_ThereIsTimeToTurnRound([Values(0, 1, 4, 5, 6)] int which)
        {
            Fight(Shares(((GuardMove)which, 0.8f), (GuardMove.Roll, 0.2f)), Shares(((GuardMove)which, 0.8f), (GuardMove.Roll, 0.2f)));
            int rolls = 0;
            DoubleAct was = DoubleAct.Stalk;
            for (float t = 0f; t < 120f; t += Tick)
            {
                Step();
                if (was == DoubleAct.Slip && _brain.Body.Act == DoubleAct.Attack)
                {
                    rolls++;
                    Assert.That(_brain.Body.Stroke.Windup, Is.GreaterThanOrEqualTo(_config.AfterRoll - 0.001f));
                    Assert.That(_brain.WindUp, Is.LessThanOrEqualTo(BossNumbers.ShortestTell), "And no difficulty makes it quicker");
                }

                was = _brain.Body.Act;
            }

            Assert.That(rolls, Is.GreaterThan(2), "Round to their other side, and once more");
        }

        // ---- The three parts ------------------------------------------------------------------------------------------------

        [Test]
        public void FirstItGoesAtOneOfYouWithTheOthersStyle_ThenItTurnsItsSwordOver()
        {
            Fight(ComboLover, Jumper);
            var rounds = new List<int> { 0 };
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                foreach (DoubleEvent one in _brain.Events)
                {
                    if (one.Kind == DoubleEventKind.Began)
                    {
                        Assert.That(one.Who.Style, Is.EqualTo(1 - one.Who.Target), "Your partner's moves come at you.");
                        Assert.That(_brain.Hand(one.Who.Style).Attacks, Has.Member(one.Who.Stroke.Move));
                        rounds[rounds.Count - 1]++;
                    }
                    else if (one.Kind == DoubleEventKind.TurnedOver)
                    {
                        rounds.Add(0);
                    }
                }
            }

            Assert.That(rounds.Count, Is.GreaterThan(5));
            Assert.That(rounds.Max(), Is.LessThanOrEqualTo(_config.RoundMost));
            Assert.That(_told.Any(one => one.Kind == DoubleEventKind.Split), Is.False);
        }

        [Test]
        public void FromTwoThirdsOnEveryThirdAttackIsPlayedAgain_InTheOtherColour_FromWhereItStood()
        {
            Fight(Parrier, Parrier);
            HurtTo(0.6f);
            Assert.That(_brain.Part, Is.EqualTo(2));
            int echoes = 0, attacks = 0, style = 0;
            Vector2 from = default;
            float planted = 0f;
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                foreach (DoubleEvent one in _brain.Events)
                {
                    switch (one.Kind)
                    {
                        case DoubleEventKind.Began:
                            attacks++;
                            break;
                        case DoubleEventKind.EchoPlanted:
                            (from, planted, style) = (one.At, _now, one.Who.Style);
                            break;
                        case DoubleEventKind.EchoPlays:
                            echoes++;
                            Assert.That(_now - planted, Is.EqualTo(_config.EchoAfter).Within(0.05f));
                            Assert.That((one.At - from).magnitude, Is.LessThan(0.3f));
                            Assert.That(one.Who.Style, Is.EqualTo(1 - style));
                            break;
                    }
                }
            }

            Assert.That(echoes, Is.EqualTo(attacks / 3f).Within(1.5f));
        }

        // ---- Several attacks in a row (N351) ----------------------------------------------------------------------------------

        [Test]
        public void ItStringsAttacksTogether_ThenOpens_ForLongerTheMoreTheyWere([Values(1, 3, 5)] int many)
        {
            Fight(ComboLover, Jumper);
            var chances = new float[5];
            chances[many - 1] = 1f;
            _brain.Chain.Set(chances, 0.2f, 0.2f);
            int row = 0, rows = 0;
            GuardMove last = default;
            for (float t = 0f; t < 90f; t += Tick)
            {
                Step();
                foreach (DoubleEvent one in _brain.Events)
                {
                    if (one.Kind == DoubleEventKind.Began)
                    {
                        row++;
                        last = one.Who.Stroke.Move;
                    }
                    else if (one.Kind == DoubleEventKind.Opened)
                    {
                        Assert.That(row, Is.EqualTo(many), "So many attacks before it opens.");
                        Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.For(last).Open * (1f + 0.2f * (many - 1))).Within(0.001f));
                        row = 0;
                        rows++;
                    }
                }
            }

            Assert.That(rows, Is.GreaterThan(4));
        }

        [Test]
        public void TheParryThatOpensIt_EndsTheRow()
        {
            Fight(Shares((GuardMove.Heavy, 1f)), Shares((GuardMove.Heavy, 1f)));
            _brain.Chain.Set(new[] { 0f, 0f, 0f, 0f, 1f }, 0.2f, 0.2f);
            Until(() => _hits.Any(hit => hit.Stroke.Move == GuardMove.Heavy && hit.Stroke.Rhythm == DoubleRhythm.Plain && hit.Stroke == _brain.Body.Stroke), 60f, "It lands");
            _brain.Parried(_hits.Last());
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Chain.IsRunning, Is.False);
        }

        // ---- Its parry (N352) and its stance --------------------------------------------------------------------------------

        [Test]
        public void ItParriesAHeavyBlow_AndOnlyWhoeverParriesItsAnswerOpensIt()
        {
            Fight(ComboLover, Jumper);
            _brain.Tricks = 1f;
            _config.CounterChance = 1f;
            _config.StanceAnyway = 0f;
            Until(() => _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Time > 0.1f, 5f, "It is on its feet");
            Vector2 front = _brain.Body.At + _brain.Body.Forward * 1.5f;
            Move(0, front);
            Assert.That(Hit(0, GuardMove.LightCombo, 10f, front).Taken, Is.EqualTo(DoubleTaken.Guarded), "A quick one it only guards against");
            Assert.That(Hit(0, GuardMove.JumpingHeavy, 10f, front).Taken, Is.EqualTo(DoubleTaken.Guarded), "And one after which nobody could parry in time");
            Assert.That(Hit(0, GuardMove.Heavy, 10f, _brain.Body.At - _brain.Body.Forward).Taken, Is.EqualTo(DoubleTaken.Cut), "Nothing helps it from behind");
            Assert.That(Hit(0, GuardMove.Heavy, 10f, front).Taken, Is.EqualTo(DoubleTaken.Answered));
            float asked = _now;
            _hits.Clear();
            Step();
            Assert.That(_brain.TimeToBlow(_brain.Body, front), Is.GreaterThan(0.35f), "The gold sign shows");
            Until(() => _hits.Any(hit => hit.Act == DoubleAct.Riposte), 1f, "Its own blow");
            Assert.That(_now - asked, Is.EqualTo(_config.CounterTime).Within(0.04f));
            Assert.That(_hits.Last().Damage, Is.EqualTo(_config.CounterDamage));
            _brain.Parried(_hits.Last());
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.CounterOpen));
        }

        [Test]
        public void ItDoesntParryTwoHeavyBlowsRunning()
        {
            Fight(ComboLover, Jumper);
            _brain.Tricks = 1f;
            _config.CounterChance = 1f;
            _config.StanceAnyway = 0f;
            var parried = new List<float>();
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                if (_brain.Body.Act == DoubleAct.Stalk && Hit(0, GuardMove.Heavy, 0.1f, _brain.Body.At + _brain.Body.Forward).Taken == DoubleTaken.Answered)
                {
                    parried.Add(_now);
                }
            }

            Assert.That(parried.Count, Is.GreaterThan(3));
            for (int i = 1; i < parried.Count; i++)
            {
                Assert.That(parried[i] - parried[i - 1], Is.GreaterThanOrEqualTo(_config.CounterEvery - 0.05f));
            }
        }

        [Test]
        public void AnybodyMeetsItsStance_NotOnlyWhoeverParriesALot()
        {
            Fight(ComboLover, Jumper);
            _brain.Tricks = 1f;
            _config.HunterChance = 0f;
            for (float t = 0f; t < 90f; t += Tick)
            {
                Step();
            }

            Assert.That(_told.Count(one => one.Kind == DoubleEventKind.TookStance), Is.InRange(2, 14));
        }

        // ---- Its echoes (N349, N353) ----------------------------------------------------------------------------------------

        [Test]
        public void ItLeavesSeveralEchoes_AndNobodyKnowsHowLongEachStays()
        {
            Fight(ComboLover, Jumper);
            _brain.Tricks = 1f;
            _config.EchoMore = 1f;
            _config.HunterChance = 0f;
            HurtTo(0.6f);
            var waits = new List<float>();
            var from = new List<Vector2>();
            int most = 0, struck = 0;
            for (float t = 0f; t < 60f; t += Tick)
            {
                _hits.Clear();
                Step();
                if (_brain.Events.Any(one => one.Kind == DoubleEventKind.EchoPlanted))
                {
                    waits.AddRange(_brain.Planted.Select(one => one.Whole));
                    from.AddRange(_brain.Planted.Select(one => one.At));
                    for (int i = 1; i < _brain.Planted.Count; i++)
                    {
                        Assert.That(_brain.Planted[i].In - _brain.Planted[i - 1].In, Is.GreaterThanOrEqualTo(_config.EchoApart - 0.05f), "One after another.");
                    }
                }

                most = Mathf.Max(most, _brain.Planted.Count + _brain.Playing.Count);
                struck += _hits.Count(hit => !hit.By.IsBody);
            }

            Assert.That(most, Is.EqualTo(3), "That many there are figures for.");
            Assert.That(waits.Max() - waits.Min(), Is.GreaterThan(1f));
            Assert.That(from.Distinct().Count(), Is.GreaterThan(5), "From several sides.");
            Assert.That(struck, Is.GreaterThan(8), "They aim at whoever stands there.");
        }

        void UntilItHunts()
        {
            _brain.Tricks = 1f;
            _config.HunterChance = 1f;
            _config.CounterChance = _config.StanceAnyway = 0f;
            HurtTo(0.6f);
            _told.Clear();
            Until(() => _told.Any(one => one.Kind == DoubleEventKind.Hunts), 20f, "It sends one after somebody");
            Assert.That(_brain.Hunter.Target, Is.Not.EqualTo(_brain.Body.Target), "At the one it isn't busy with itself.");
        }

        [Test]
        public void TheEchoThatHunts_StrikesAgainAndAgain_AndGoesHomeWhenItsTimeIsOver()
        {
            Fight(ComboLover, Jumper);
            UntilItHunts();
            float since = _now;
            int blows = 0;
            while (_brain.Hunter.Act != DoubleAct.Home && _now - since < 20f)
            {
                _hits.Clear();
                Step();
                blows += _hits.Count(hit => hit.By == _brain.Hunter);
                Assert.That(_hits.Where(hit => hit.By == _brain.Hunter).All(hit => hit.Parryable), Is.True, "One can always get rid of it.");
            }

            Assert.That(blows, Is.GreaterThan(2));
            Assert.That(_now - since, Is.InRange(_config.HunterTime - _config.HunterSpread, _config.HunterTime + _config.HunterSpread + 2f));
            Until(() => !_brain.IsHunting, 3f, "It is home");
            Assert.That(_told.Any(one => one.Kind == DoubleEventKind.StruckByItsEcho), Is.False);
            float home = _now;
            Until(() => _brain.IsHunting, 60f, "And another one later");
            Assert.That(_now - home, Is.GreaterThanOrEqualTo(_config.HunterEvery));
        }

        [Test]
        public void WhoeverParriesIt_SendsItBack_AndThatOpensTheDouble()
        {
            Fight(ComboLover, Jumper);
            UntilItHunts();
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.By == _brain.Hunter), 6f, "It strikes");
            _brain.Parried(_hits.Last(hit => hit.By == _brain.Hunter));
            Assert.That(_brain.Hunter.Act, Is.EqualTo(DoubleAct.Home));
            Until(() => _told.Any(one => one.Kind == DoubleEventKind.StruckByItsEcho), 3f, "Back into it");
            Assert.That(_brain.IsHunting, Is.False);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Body.Lasts - _brain.Body.Time, Is.GreaterThanOrEqualTo(_config.HunterOpen - 0.05f));
        }

        [Test]
        public void ABladeOnlyPushesItAway()
        {
            Fight(ComboLover, Jumper);
            UntilItHunts();
            Step();
            float health = _brain.Health;
            Vector2 before = _brain.Hunter.At;
            Assert.That(_brain.StrikeEcho(_brain.Hunter, _brain.Hunter.Target, GuardMove.Heavy, 0, 30f, _now).Taken, Is.EqualTo(DoubleTaken.Guarded));
            Assert.That((_brain.Hunter.At - before).magnitude, Is.EqualTo(_config.HunterPushed * 1.6f).Within(0.05f));
            Assert.That(_brain.Health, Is.EqualTo(health));
            Assert.That(_brain.IsHunting, Is.True);
        }

        [Test]
        public void Alone_ItHoldsBackWhileItsEchoHunts_UnlessItIsRelentless([Values] bool relentless)
        {
            Fight(ComboLover);
            _brain.Tricks = 1f;
            _brain.Relentless = relentless;
            _config.HunterChance = 1f;
            HurtTo(0.6f);
            int together = 0;
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                together += _brain.Hunter.Act == DoubleAct.Attack && _brain.Body.Act == DoubleAct.Attack ? 1 : 0;
            }

            Assert.That(_told.Count(one => one.Kind == DoubleEventKind.Hunts), Is.GreaterThan(1));
            Assert.That(together > 0, Is.EqualTo(relentless));
        }

        /// <summary>With everything it can do there are never more echoes than one can see, and it is always busy.</summary>
        [Test]
        public void WithAllItsTricks_ItIsNeverIdle_AndNoEchoIsWithoutAFigure([Values(1f, 1.7f)] float tricks, [Values(1, 2, 3)] int seed)
        {
            Fight(ComboLover, Parrier, seed);
            _brain.Tricks = tricks;
            _brain.Chain.Set(new[] { 0.1f, 0.2f, 0.3f, 0.2f, 0.2f }, 0.2f, 0.2f);
            float idle = 0f, most = 0f;
            foreach (float share in new[] { 1f, 0.6f, 0.3f })
            {
                HurtTo(share);
                for (float t = 0f; t < 60f; t += Tick)
                {
                    Step();
                    idle = _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Velocity.magnitude < 1f ? idle + Tick : 0f;
                    most = Mathf.Max(most, idle);
                    Assert.That(_brain.Planted.Count + _brain.Playing.Count + (_brain.IsHunting ? 1 : 0), Is.LessThanOrEqualTo(3));
                    Assert.That(_brain.IsHunting && _brain.Twin.Act != DoubleAct.Away, Is.False, "Two of it are enough.");
                }
            }

            Assert.That(most, Is.LessThan(0.6f));
        }

        [Test]
        public void WhatItIsDoing_EndsWithIt()
        {
            Fight(ComboLover, Jumper);
            UntilItHunts();
            HurtTo(0.3f);
            Assert.That(_brain.IsHunting, Is.False, "The next part begins without it.");
            HurtTo(0f);
            Assert.That(_brain.IsHunting, Is.False);
            Assert.That(_brain.Planted, Is.Empty);
        }

        // ---- The three parts, once more -------------------------------------------------------------------------------------

        [Test]
        public void InTheLastPartItIsTheTwoOfYou_EachWithTheirOwnMoves_ThenItStandsStill()
        {
            Fight(ComboLover, Jumper);
            HurtTo(0.6f);
            HurtTo(0.3f);
            Assert.That(_brain.Part, Is.EqualTo(3));
            _told.Clear();
            int together = 0, still = 0;
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                foreach (DoubleEvent one in _brain.Events)
                {
                    if (one.Kind == DoubleEventKind.Began)
                    {
                        Assert.That(one.Who.Style, Is.EqualTo(one.Who.Target), "Now your own moves come at you.");
                    }

                    still += one.Kind == DoubleEventKind.Opened && _brain.Body.Lasts == _config.StillTime ? 1 : 0;
                }

                together += _brain.Body.Act == DoubleAct.Attack && _brain.Twin.Act == DoubleAct.Attack ? 1 : 0;
                Assert.That(_brain.Twin.Act == DoubleAct.Away || _brain.Twin.Style != _brain.Body.Style, Is.True);
            }

            Assert.That(_told.Count(one => one.Kind == DoubleEventKind.Split), Is.GreaterThan(4));
            Assert.That(still, Is.GreaterThan(4));
            Assert.That(together * Tick, Is.GreaterThan(4f), "They strike at the same time.");
            Assert.That(_told.Any(one => one.Kind == DoubleEventKind.EchoPlanted && !one.Who.IsBody), Is.False);
        }

        [Test]
        public void ItsEchoIsAPartOfIt_BlowsCountAndBreakIt_AndThenItLiesOpen()
        {
            Fight(ComboLover, Jumper);
            HurtTo(0.6f);
            HurtTo(0.3f);
            Until(() => _brain.Twin.Act != DoubleAct.Away, 20f, "Its echo steps out");
            float health = _brain.Health;
            for (int i = 0; i < 40 && _brain.Twin.Act != DoubleAct.Away; i++)
            {
                Assert.That(_brain.StrikeEcho(_brain.Twin, i % 2, (GuardMove)(i % 7), 0, 12f, _now).Damage, Is.GreaterThan(0f));
            }

            Assert.That(_brain.Twin.Act, Is.EqualTo(DoubleAct.Away));
            Assert.That(health - _brain.Health, Is.GreaterThan(_config.TwinHolds * _config.TwinShare * 0.9f));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Body.Lasts, Is.EqualTo(_config.TwinBurstOpen));
            Until(() => _brain.Twin.Act != DoubleAct.Away, 20f, "And comes again");
        }

        [Test]
        public void AnEchoThatRepeatsAStroke_BurstsUnderABlade()
        {
            Fight(Parrier, Parrier);
            HurtTo(0.6f);
            Until(() => _brain.Playing.Count > 0, 30f, "It plays");
            float health = _brain.Health;
            _brain.StrikeEcho(_brain.Playing[0], 0, GuardMove.LightCombo, 0, 10f, _now);
            Assert.That(_brain.Playing, Is.Empty);
            Assert.That(_brain.Health, Is.EqualTo(health), "It is only a picture.");
        }

        /// <summary>The difficulty "as for two" with one player: as strong as against two, and still to be beaten by one.</summary>
        [Test]
        public void AloneButAsForTwo_ItWaitsForNobodyWhoIsntThere()
        {
            Fight(Jumper);
            _brain.Together = true;
            _brain.Pair = false;
            _brain.Begin();
            Assert.That(_brain.MaxHealth, Is.EqualTo(_config.HealthTogether));
            foreach (float share in new[] { 0.6f, 0.3f, 0f })
            {
                HurtTo(share);
                _told.Clear();
                for (float t = 0f; t < 15f && !_brain.IsDown; t += Tick)
                {
                    Step();
                    Assert.That(_brain.Body.Style, Is.Zero, "There is only one style to have");
                }

                Assert.That(_told.Any(one => one.Kind == DoubleEventKind.Split), Is.False);
            }

            Assert.That(_brain.IsDown, Is.True);
        }

        [Test]
        public void Alone_ItHasYourStyle_AndNoEchoPlaysWhileItStrikes()
        {
            Fight(Jumper);
            Assert.That(_brain.MaxHealth, Is.EqualTo(_config.HealthAlone));
            foreach (float share in new[] { 0.6f, 0.3f })
            {
                HurtTo(share);
                _told.Clear();
                for (float t = 0f; t < 40f; t += Tick)
                {
                    Step();
                    Assert.That(_brain.Body.Style, Is.Zero);
                    Assert.That(_brain.Playing.Count > 0 && _brain.Body.Act == DoubleAct.Attack, Is.False, "At the same time.");
                }

                Assert.That(_told.Count(one => one.Kind == DoubleEventKind.EchoPlays), Is.GreaterThan(2));
                Assert.That(_told.Any(one => one.Kind == DoubleEventKind.Split), Is.False);
            }
        }

        [Test]
        public void ItFallsWhenItsHealthIsGone_AndHurtsNobodyAnyMore()
        {
            Fight(ComboLover, Jumper);
            HurtTo(0.6f);
            HurtTo(0.3f);
            HurtTo(0f);
            Assert.That(_brain.IsDown, Is.True);
            _hits.Clear();
            for (float t = 0f; t < 5f; t += Tick)
            {
                Step();
            }

            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.CanBeReached, Is.False);
        }

        // ---- Nobody is left alone -------------------------------------------------------------------------------------------

        [Test]
        public void ThereIsNoSafeSpot([Values(0, 1, 2)] int part)
        {
            foreach (float angle in new[] { 0f, 60f, 120f, 180f, 240f, 300f })
            {
                foreach (float radius in new[] { 0f, 9f, 18f })
                {
                    Fight(ComboLover, Parrier, seed: (int)angle + (int)radius);
                    Vector2 corner = DoubleStroke.Forward(angle) * radius;
                    Move(0, corner);
                    Move(1, Vector2.ClampMagnitude(-corner + Vector2.right * 2f, 18f));
                    for (int i = 0; i < part; i++)
                    {
                        HurtTo(i == 0 ? 0.6f : 0.3f);
                    }

                    var last = new[] { _now, _now };
                    int seen = _told.Count;
                    for (float t = 0f; t < 45f; t += Tick)
                    {
                        _hits.Clear();
                        Step();
                        foreach (DoubleHit hit in _hits)
                        {
                            last[hit.Id] = _now;
                        }

                        Assert.That(_now - Mathf.Min(last[0], last[1]), Is.LessThan(20f), () => $"Part {part + 1}, players at {corner} and opposite, hits at {last[0]:F1} and {last[1]:F1}: "
                            + string.Join(", ", _told.Skip(seen).Select(one => $"{one.Kind} {(one.Who.IsBody ? "" : "echo ")}{one.Who.Target}")));
                    }
                }
            }
        }

        [Test]
        public void ItNeverStandsAround()
        {
            Fight(ComboLover, Jumper);
            float idle = 0f, most = 0f;
            for (float t = 0f; t < 90f; t += Tick)
            {
                Step();
                bool waits = _brain.Body.Act == DoubleAct.Stalk && _brain.Body.Velocity.magnitude < 1f;
                idle = waits ? idle + Tick : 0f;
                most = Mathf.Max(most, idle);
            }

            Assert.That(most, Is.LessThan(0.6f));
        }

        [Test]
        public void WhoeverRunsAway_IsCaught()
        {
            Fight(ComboLover, Parrier);
            float angle = 0f;
            for (float t = 0f; t < 30f; t += Tick)
            {
                // Round and round along the edge, as fast as anybody can.
                angle += 7f / 16f * Mathf.Rad2Deg * Tick;
                Move(0, DoubleStroke.Forward(angle) * 16f);
                Move(1, DoubleStroke.Forward(angle + 170f) * 16f);
                Step();
            }

            Assert.That(_told.Count(one => one.Kind == DoubleEventKind.Began), Is.GreaterThanOrEqualTo(7));
        }

        [Test]
        public void WhileOneIsDownItStandsOverThem_AndStillGoesForTheOther()
        {
            Fight(ComboLover, Jumper);
            Step();
            Move(1, new Vector2(6f, 4f), alive: false);
            Until(() => _brain.StandsOver == 1, 15f, "It stands over them");
            Assert.That((_brain.Body.At - _foes[1].At).magnitude, Is.LessThan(1.2f));
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Id == 0), 15f, "It goes for the other one");
            Until(() => _brain.StandsOver == 1, 20f, "And comes back");
            Move(1, new Vector2(6f, 4f));
            Until(() => _brain.StandsOver < 0, 1f, "Up again");
        }

        // ---- Different pairs ------------------------------------------------------------------------------------------------

        // ---- Three and four of them -----------------------------------------------------------------------------------------

        void FightMany(int players)
        {
            float[][] shares = { ComboLover, Jumper, Parrier, ComboLover };
            _brain = new DoubleBrain(_config, new DoubleGround(Vector2.zero, 17.4f), shares, 5) { Together = true };
            _foes.Clear();
            for (int i = 0; i < players; i++)
            {
                _foes.Add(new DoubleFoe(i, new Vector2(i % 2 == 0 ? -5f : 5f, i < 2 ? -5f : 5f)));
            }

            _told.Clear();
            _hits.Clear();
            _now = 0f;
            _brain.Stand(Vector2.zero, 180f);
            _brain.Begin();
        }

        [Test]
        public void ItGoesForEachOfThem_InSomebodyElsesStyle_AndEachCanHurtIt([Values(3, 4)] int players)
        {
            FightMany(players);
            var styles = new HashSet<int>();
            for (float t = 0f; t < 90f; t += Tick)
            {
                Step();
                if (_brain.Body.Act == DoubleAct.Attack)
                {
                    styles.Add(_brain.Body.Style);
                    Assert.That(_brain.Body.Style, Is.Not.EqualTo(_brain.Body.Target), "Never somebody's own.");
                }
            }

            for (int i = 0; i < players; i++)
            {
                Assert.That(_hits.Exists(hit => hit.Id == i), Is.True, $"Player {i + 1} was never struck.");
                Assert.That(styles, Has.Member(i), $"It never had player {i + 1}'s style.");
                UntilOpen();
                float before = _brain.Health;
                Hit(i, GuardMove.Heavy, 10f, _brain.Body.At + _brain.Body.Forward);
                Assert.That(_brain.Health, Is.LessThan(before), $"Player {i + 1} can't hurt it.");
            }
        }

        [Test]
        public void WhenTheFirstTwoLieThere_ItFightsTheOthers()
        {
            FightMany(4);
            _foes[0] = new DoubleFoe(0, _foes[0].At, false);
            _foes[1] = new DoubleFoe(1, _foes[1].At, false);
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
            }

            Assert.That(_hits.TrueForAll(hit => hit.Id >= 2), Is.True, "Whoever lies there is left alone.");
            Assert.That(_hits.Exists(hit => hit.Id == 2) && _hits.Exists(hit => hit.Id == 3), Is.True, "Nobody who stands is forgotten.");
        }

        [Test]
        public void InTheLastPart_ItAndItsEchoTakeTurnsWithAllFour()
        {
            FightMany(4);
            HurtTo(0.3f);
            _hits.Clear();
            var faced = new HashSet<int>();
            for (float t = 0f; t < 60f; t += Tick)
            {
                Step();
                if (_brain.Twin.Act == DoubleAct.Attack)
                {
                    Assert.That(_brain.Twin.Target, Is.Not.EqualTo(_brain.Body.Target), "Each has one for themselves.");
                    faced.Add(_brain.Twin.Target);
                    faced.Add(_brain.Body.Target);
                }
            }

            Assert.That(faced.Count, Is.EqualTo(4));
        }

        [Test]
        public void DifferentHabitsMakeDifferentFights()
        {
            var fights = new List<float[]>();
            foreach (float[] one in new[] { ComboLover, Jumper, Parrier })
            {
                Fight(one, one);
                var shares = new float[MoveLedger.Attacks];
                int began = 0;
                for (float t = 0f; t < 120f; t += Tick)
                {
                    Step();
                    foreach (DoubleEvent told in _brain.Events)
                    {
                        if (told.Kind == DoubleEventKind.Began)
                        {
                            shares[(int)told.Who.Stroke.Move]++;
                            began++;
                        }
                    }
                }

                fights.Add(Array.ConvertAll(shares, count => count / began));
            }

            for (int i = 0; i < fights.Count; i++)
            {
                float[] a = fights[i], b = fights[(i + 1) % fights.Count];
                float alike = a.Select((share, n) => Mathf.Min(share, b[n])).Sum();
                Assert.That(alike, Is.LessThan(0.5f), "Two pairs with other habits have less than half of its attacks in common.");
            }
        }
    }
}
