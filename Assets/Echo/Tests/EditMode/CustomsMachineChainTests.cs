using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The customs machine with several attacks in a row (N351): no rest in between, a longer one after, and every blow told as ever.</summary>
    public class CustomsMachineChainTests
    {
        const float Step = 1f / 60f;
        const float Beat = 0.2f;
        const float More = 0.2f;

        static readonly HashSet<MachinePhase> Beginnings = new HashSet<MachinePhase>
        {
            MachinePhase.Bashing, MachinePhase.Slamming, MachinePhase.Jabbing, MachinePhase.ChargeWindup, MachinePhase.ThrowWindup,
            MachinePhase.Furrow, MachinePhase.SideBlow, MachinePhase.SpinWindup,
        };

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _config.RoamHalfExtents = new Vector2(8.6f, 5f);
            _config.MaxRoamRadius = 10f;
            _config.TurnSpeedMultiplier = 1.85f;
            _config.NoticeStill = 99f; // so that it only does what its rows want
            _brain = new CustomsMachineBrain(_config, 115f, Vector3.zero, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector3[] positions)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < positions.Length; i++)
            {
                players.Add(new BossTarget(i, positions[i], true));
            }

            return players;
        }

        /// <summary>Always so many in a row.</summary>
        void InRowsOf(int length)
        {
            var chances = new float[BossChain.Longest];
            chances[length - 1] = 1f;
            _brain.Chain.Set(chances, Beat, More);
        }

        void WakeUp(List<BossTarget> players)
        {
            _brain.Wake();
            Assert.That(Until(() => _brain.Phase == MachinePhase.Guarding, players, 3f), Is.True);
        }

        bool Until(System.Func<bool> done, List<BossTarget> players, float most)
        {
            for (float t = 0f; t < most && !done(); t += Step)
            {
                _brain.Tick(Step, players);
            }

            return done();
        }

        /// <summary>How long it stays in the phase it is in now (s), from its beginning.</summary>
        float Lasts(List<BossTarget> players)
        {
            MachinePhase phase = _brain.Phase;
            float last = _brain.PhaseTime;
            for (int i = 0; i < 1000 && _brain.Phase == phase; i++)
            {
                last = _brain.PhaseTime + Step;
                _brain.Tick(Step, players);
            }

            return last;
        }

        /// <summary>Its next attacks: what it begins with, how long it was behind its shield before, how long that is told, and at whom it goes.</summary>
        List<(MachinePhase Phase, float Waited, float Tell, int At)> Next(int count, System.Func<List<BossTarget>> players, float most)
        {
            var all = new List<(MachinePhase, float, float, int)>();
            for (float t = 0f; t < most && all.Count < count; t += Step)
            {
                MachinePhase was = _brain.Phase;
                float waited = _brain.PhaseTime + Step;
                _brain.Tick(Step, players());
                if (was == MachinePhase.Guarding && Beginnings.Contains(_brain.Phase))
                {
                    all.Add((_brain.Phase, waited, _brain.Tell, _brain.TargetId));
                }
            }

            Assert.That(all.Count, Is.EqualTo(count), string.Join(", ", all));
            return all;
        }

        [Test]
        public void ThreeInARow_NoRestInBetween_AndEachToldAsLongAsEver()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(3);
            WakeUp(close);
            var attacks = Next(4, () => close, 12f);
            Assert.That(attacks.ConvertAll(one => one.Phase), Is.EqualTo(new[] { MachinePhase.Bashing, MachinePhase.Slamming, MachinePhase.Jabbing, MachinePhase.Slamming }));
            Assert.That(attacks.ConvertAll(one => one.Tell), Is.EqualTo(new[] { _config.BashHitTime, _config.SlamWindupTime, _config.LeadHitTime, _config.SlamWindupTime }));
            Assert.That(attacks[1].Waited, Is.EqualTo(Beat).Within(2f * Step));
            Assert.That(attacks[2].Waited, Is.EqualTo(Beat).Within(2f * Step));
            Assert.That(attacks[3].Waited, Is.GreaterThan(BossNumbers.Rest(_config.BashPause) * (1f + 2f * More) - Step), "The row is over: now it rests.");
        }

        [Test]
        public void TheLastOfARow_LeavesItsBackOpenForLonger_TheOthersNotAtAll()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(3);
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing, close, 3f), Is.True);
            Assert.That(Lasts(close), Is.EqualTo(_config.BashHitTime + _config.RowAfter).Within(2f * Step));
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing, close, 6f), Is.True, "Behind the quick shove, as the third.");
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(close), Is.EqualTo(_config.BashTime + (_config.BashTime - _config.BashHitTime) * 2f * More).Within(2f * Step));
        }

        [Test]
        public void WithoutADifficulty_ItRestsAfterEveryAttack_AsLongAsEver()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing, close, 3f), Is.True);
            Assert.That(Lasts(close), Is.EqualTo(_config.BashTime).Within(2f * Step));
            foreach ((MachinePhase phase, float waited, float tell, int at) in Next(3, () => close, 12f))
            {
                Assert.That(waited, Is.EqualTo(BossNumbers.Rest(_config.BashPause)).Within(2f * Step), $"{phase}");
            }
        }

        [Test]
        public void AParryThatOpensIt_EndsTheRow_WithTheWholeOpeningAndARestAfterIt()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(5);
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing && _brain.TimeToBash <= 0f, close, 3f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.True);
            _brain.Open(MachineOpening.Parry, _config.ParryOpenTime);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(close), Is.EqualTo(_config.ParryOpenTime).Within(2f * Step));
            Assert.That(Next(1, () => close, 3f)[0].Waited, Is.GreaterThan(BossNumbers.Rest(_config.BashPause) - Step));
        }

        [Test]
        public void TheBell_EndsTheRow()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(5);
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Slamming, close, 5f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.True);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.BellOpenTime));
        }

        [Test]
        public void ItsSpringBreakingLoose_EndsTheRowWithTheAttackThatRuns()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(5);
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing, close, 3f), Is.True);
            _brain.HealthLeft = _config.WildFrom - 0.01f;
            _brain.Tick(Step, close);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(close), Is.EqualTo(_config.BashTime).Within(2f * Step), "With its whole recovery.");
        }

        [Test]
        public void AfterARushInTheMiddleOfARow_ItSwingsRoundOnItsHeel_AndGoesOn()
        {
            _config.MoveSpeed = 0f;
            _config.ThrowEveryNthRush = 0;
            List<BossTarget> lane = Players(new Vector3(0f, 0f, -4.4f)); // it runs past them, to the edge of its ground
            InRowsOf(2);
            WakeUp(lane);
            Assert.That(Until(() => _brain.Phase == MachinePhase.ChargeRecover, lane, 6f), Is.True);
            float took = 0f;
            for (; took < 3f && _brain.Phase != MachinePhase.Bashing; took += Step)
            {
                _brain.Tick(Step, lane);
            }

            Assert.That(took, Is.LessThan(1f).And.LessThan(_config.ChargeRecoverTime));
            Assert.That(_brain.InBash(lane[0].Position), Is.True, "It faces them again.");
            Assert.That(_brain.Chain.GoesOn, Is.False, "That was the second.");
        }

        [Test]
        public void AtSomebodyOutOfItsReach_ARowIsSomethingElseEachTime()
        {
            _config.MoveSpeed = 0f;
            _config.ThrowEveryNthRush = 0;
            InRowsOf(5);

            // Always six metres off, on the side where there is room.
            List<BossTarget> Far() => Players(new Vector3(_brain.Position.x + (_brain.Position.x > 0f ? -6f : 6f), 0f, 0f));
            WakeUp(Far());
            var attacks = Next(5, Far, 20f);
            Assert.That(attacks.ConvertAll(one => one.Phase), Is.EqualTo(new[]
            {
                MachinePhase.ChargeWindup, MachinePhase.ThrowWindup, MachinePhase.Furrow, MachinePhase.ChargeWindup, MachinePhase.ThrowWindup,
            }));
            for (int i = 1; i < attacks.Count; i++)
            {
                Assert.That(attacks[i].Waited, Is.LessThan(1f), $"{i}");
            }

            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void AgainstTwo_ARowGoesFromOneToTheOther()
        {
            _config.SideNotice = _config.SpinFlankTriggerTime = _config.RelayFirst = 99f;
            List<BossTarget> both = Players(new Vector3(0f, 0f, -2.2f), new Vector3(2.2f, 0f, 0f));
            InRowsOf(3);
            WakeUp(both);
            var attacks = Next(3, () => both, 10f);
            Assert.That(attacks[1].At, Is.Not.EqualTo(attacks[0].At));
            Assert.That(attacks[2].At, Is.EqualTo(attacks[0].At));
        }

        [TestCase(3)]
        [TestCase(4)]
        public void AgainstThreeAndFour_ARowGoesRoundAllOfThem(int count)
        {
            _config.SideNotice = _config.SpinFlankTriggerTime = _config.RelayFirst = 99f;
            Vector3[] round = { new Vector3(0f, 0f, -2.2f), new Vector3(2.2f, 0f, 0f), new Vector3(0f, 0f, 2.2f), new Vector3(-2.2f, 0f, 0f) };
            List<BossTarget> all = Players(new List<Vector3>(round).GetRange(0, count).ToArray());
            InRowsOf(count + 1);
            WakeUp(all);
            List<int> at = Next(count + 1, () => all, 16f).ConvertAll(one => one.At);
            Assert.That(new HashSet<int>(at.GetRange(0, count)).Count, Is.EqualTo(count), string.Join(" ", at));
            Assert.That(at[count], Is.EqualTo(at[0]), "And then from the beginning.");
        }

        [Test]
        public void AnEchoBeforeIt_DrawsItsShieldOutOfARow_AndThatEndsIt()
        {
            _config.MoveSpeed = 0f;
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(5);
            WakeUp(close);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Bashing, close, 3f), Is.True);
            List<BossTarget> baited = Players(new Vector3(4f, 0f, 2f));
            baited.Add(new BossTarget(CustomsMachineBrain.EchoIdOffset, new Vector3(0f, 0f, -4.4f), true));
            Assert.That(Until(() => _brain.Phase == MachinePhase.Thrown, baited, 3f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.True);
            Assert.That(Until(() => _brain.Shield == ShieldPlace.Stuck, baited, 2f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void ABlowItSawComing_IsPaidBackAlsoWhileItRests_ButThatBeginsNoRow()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -2.1f));
            InRowsOf(3);
            WakeUp(close);
            _brain.Riposte(close[0].Position);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Jabbing));
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Until(() => _brain.Phase == MachinePhase.Guarding, close, 2f), Is.True);
            Assert.That(Next(1, () => close, 3f)[0].Waited, Is.GreaterThan(BossNumbers.Rest(_config.BashPause) - Step));
        }

        [TestCase(1, 1, false)]
        [TestCase(2, 2, false)]
        [TestCase(3, 1, true)]
        [TestCase(4, 2, true)]
        public void WhateverTheyDo_NeverMoreThanFiveWithoutARest_AndEveryBlowIsTold(int seed, int count, bool wild)
        {
            var chains = ScriptableObject.CreateInstance<BossChainConfig>();
            _brain.Chain.Set(chains.Impossible, Beat, More);
            Object.DestroyImmediate(chains);
            var random = new System.Random(seed);
            float Any(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            var at = new Vector3[count];
            var goal = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                at[i] = goal[i] = new Vector3(i * 2f, 0f, -4f);
            }

            WakeUp(Players(at));
            _brain.HealthLeft = wild ? 0.3f : 1f;
            int row = 0, rows = 0, longest = 0, same = 0;
            float since = 0f, tell = 0f;
            MachinePhase last = MachinePhase.Guarding;
            for (float t = 0f; t < 180f; t += Step)
            {
                for (int i = 0; i < count; i++)
                {
                    goal[i] = random.Next(80) == 0 ? new Vector3(Any(-8f, 8f), 0f, Any(-4.5f, 4.5f)) : goal[i];
                    at[i] = Vector3.MoveTowards(at[i], goal[i], 6f * Step);
                }

                MachinePhase was = _brain.Phase;
                bool goesOn = _brain.Chain.IsRunning || was == MachinePhase.ChargeRecover;
                float stood = _brain.PhaseTime + Step;
                var struck = new List<int>(_brain.Tick(Step, Players(at)));
                since += Step;
                if (_brain.Phase != was && Beginnings.Contains(_brain.Phase) && (was == MachinePhase.Guarding || was == MachinePhase.ChargeRecover))
                {
                    row = goesOn ? row + 1 : 1;
                    rows += goesOn ? 0 : 1;
                    longest = Mathf.Max(longest, row);
                    same = goesOn && _brain.Phase == last ? same + 1 : 1;
                    last = _brain.Phase;
                    since = 0f;
                    tell = _brain.Tell;
                    Assert.That(row, Is.LessThanOrEqualTo(BossChain.Longest));
                    Assert.That(tell, Is.EqualTo(Usual(last, was == MachinePhase.ChargeRecover)), $"{last}");
                    Assert.That(wild || same <= 2, Is.True, $"{last} three times running");
                    Assert.That(goesOn || stood > BossNumbers.Rest(_config.PairPause) - Step, Is.True, $"{last} after a rest of {stood:0.00}");
                }

                if (struck.Count > 0)
                {
                    Assert.That(since, Is.GreaterThan(tell - 2f * Step), $"{last}");
                    if (random.Next(5) == 0 && _brain.LastHitKind == MachineAttackKind.Bash)
                    {
                        _brain.Open(MachineOpening.Parry, _config.ParryOpenTime);
                    }
                }

                Assert.That(Mathf.Abs(_brain.Position.x), Is.LessThanOrEqualTo(8.61f));
                Assert.That(Mathf.Abs(_brain.Position.y), Is.LessThanOrEqualTo(5.01f));
            }

            Assert.That(longest, Is.GreaterThan(2));
            Assert.That(rows, Is.GreaterThan(8), "It rests again and again.");
        }

        float Usual(MachinePhase attack, bool rushesOn)
        {
            switch (attack)
            {
                case MachinePhase.Bashing:
                    return _config.BashHitTime;
                case MachinePhase.Slamming:
                    return _config.SlamWindupTime;
                case MachinePhase.Jabbing:
                    return _config.LeadHitTime;
                case MachinePhase.ChargeWindup:
                    return rushesOn ? _config.ChainWindup : _config.ChargeWindupTime;
                case MachinePhase.ThrowWindup:
                    return _config.ThrowWindup;
                case MachinePhase.Furrow:
                    return _config.FurrowWindup;
                case MachinePhase.SideBlow:
                    return _config.SideHitTime;
                default:
                    return _config.SpinWindupTime;
            }
        }
    }
}
