using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The Guard-lord with several attacks in a row (N351): no rest in between, a longer one after, and every blow told as ever. She starts at
    /// the origin and faces south (-Z).
    /// </summary>
    public class GuardLordChainTests
    {
        const float Step = 1f / 60f;
        const float Beat = 0.2f;
        const float More = 0.2f;

        static readonly Rect Ground = Rect.MinMaxRect(-9.1f, -6f, 9.1f, 4.5f);

        static readonly HashSet<LordPhase> Beginnings = new HashSet<LordPhase>
        {
            LordPhase.Lunge, LordPhase.Reap, LordPhase.Dash, LordPhase.Leap, LordPhase.Heel, LordPhase.Butt,
        };

        GuardLordConfig _config;
        GuardLordBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _config.StillAfter = 99f; // or she would rest less for whoever stands there
            _brain = new GuardLordBrain(_config, Ground, Vector3.zero, Vector3.back);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector2[] at)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < at.Length; i++)
            {
                players.Add(new BossTarget(i, new Vector3(at[i].x, 0f, at[i].y), true));
            }

            return players;
        }

        /// <summary>The duel begins, always with so many in a row.</summary>
        void BeginInRowsOf(int length)
        {
            var chances = new float[BossChain.Longest];
            chances[length - 1] = 1f;
            _brain.Chain.Set(chances, Beat, More);
            _brain.Begin();
        }

        bool Until(System.Func<bool> done, List<BossTarget> players, float most = 12f)
        {
            for (float t = 0f; t < most && !done(); t += Step)
            {
                _brain.Tick(Step, players);
            }

            return done();
        }

        /// <summary>How long she stays in the phase she is in now (s), from its beginning.</summary>
        float Lasts(List<BossTarget> players)
        {
            LordPhase phase = _brain.Phase;
            float last = _brain.PhaseTime;
            for (int i = 0; i < 1000 && _brain.Phase == phase; i++)
            {
                last = _brain.PhaseTime + Step;
                _brain.Tick(Step, players);
            }

            return last;
        }

        /// <summary>Her next attacks: which, how long she was on guard before, how long it is told, and at whom it goes.</summary>
        List<(LordPhase Kind, float Waited, float Tell, int At)> Next(int count, List<BossTarget> players, float most)
        {
            var all = new List<(LordPhase, float, float, int)>();
            for (float t = 0f; t < most && all.Count < count; t += Step)
            {
                LordPhase was = _brain.Phase;
                float waited = _brain.PhaseTime + Step;
                _brain.Tick(Step, players);
                if (_brain.Phase != was && Beginnings.Contains(_brain.Phase))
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
            BeginInRowsOf(3);
            var attacks = Next(4, Players(new Vector2(0f, -2.4f)), 15f);
            Assert.That(attacks.GetRange(0, 3).ConvertAll(one => one.Kind), Is.EqualTo(new[] { LordPhase.Reap, LordPhase.Reap, LordPhase.Lunge }), "Never the same three times running.");
            Assert.That(attacks[0].Tell, Is.EqualTo(_config.Reap.HitFrom));
            Assert.That(attacks[1].Tell, Is.EqualTo(_config.Reap.HitFrom));
            Assert.That(attacks[2].Tell, Is.EqualTo(_config.Lunge.HitFrom));
            Assert.That(attacks[1].Waited, Is.EqualTo(Beat).Within(2f * Step));
            Assert.That(attacks[2].Waited, Is.EqualTo(Beat).Within(2f * Step));
            Assert.That(attacks[3].Waited, Is.GreaterThan(BossNumbers.Rest(_config.Pauses[0]) * (1f + 2f * More) - Step), "The row is over: now she rests.");
        }

        [Test]
        public void TheLastOfARow_LeavesHerOpenForLonger_AndOutOfBreathSheAnswersNobody()
        {
            List<BossTarget> near = Players(new Vector2(0f, -2.4f));
            BeginInRowsOf(3);
            Assert.That(Until(() => _brain.Phase == LordPhase.Reap, near), Is.True);
            Assert.That(Lasts(near), Is.EqualTo(_config.Reap.HitTo + _config.ChainAfter).Within(2f * Step), "The first: straight on.");
            Assert.That(Until(() => _brain.Phase == LordPhase.Lunge, near), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Until(() => _brain.PhaseTime > _config.Lunge.HitTo, near), Is.True);

            // Somebody goes round her: after a single attack she would have the butt of the shaft for them.
            Vector2 back = _brain.Position - _brain.Facing * 2f;
            float most = 0f, lasts = 0f;
            while (_brain.Phase == LordPhase.Lunge)
            {
                most = Mathf.Max(most, _brain.TakeTime);
                lasts = _brain.PhaseTime + Step;
                _brain.Tick(Step, Players(back));
            }

            Assert.That(lasts, Is.EqualTo(_config.Lunge.Length + (_config.Lunge.Length - _config.Lunge.HitTo) * 2f * More).Within(2f * Step));
            Assert.That(most, Is.InRange(_config.Lunge.Length - 3f * Step, _config.Lunge.Length + 0.001f), "Her take is stretched over it.");
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk));
        }

        [Test]
        public void TheButtOfTheShaft_BeginsNoRow()
        {
            _config.Pauses = new[] { 5f, 5f, 5f };
            BeginInRowsOf(5);
            List<BossTarget> behind = Players(new Vector2(0f, -4.4f), new Vector2(0f, 1.6f));
            Assert.That(Until(() => _brain.Phase == LordPhase.Heel, behind, 1f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(behind), Is.EqualTo(_config.Heel.Length).Within(2f * Step));
        }

        [Test]
        public void WithoutADifficulty_SheRestsAfterEveryAttack_AsLongAsEver()
        {
            List<BossTarget> near = Players(new Vector2(0f, -2.4f));
            _brain.Begin();
            Assert.That(Until(() => _brain.Phase == LordPhase.Reap, near), Is.True);
            Assert.That(Lasts(near), Is.EqualTo(_config.Reap.Length).Within(2f * Step));
            Assert.That(Next(1, near, 5f)[0].Waited, Is.EqualTo(BossNumbers.Rest(_config.Pauses[0])).Within(2f * Step));
        }

        [Test]
        public void AParriedLunge_EndsTheRow_WithTheWholeOpening_AStoppedSwingDoesNot()
        {
            List<BossTarget> near = Players(new Vector2(0f, -2.4f));
            BeginInRowsOf(5);
            Assert.That(Until(() => _brain.Phase == LordPhase.Reap && _brain.Striking, near), Is.True);
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Chain.GoesOn, Is.True, "Only stopped: she goes on.");

            Assert.That(Until(() => _brain.Phase == LordPhase.Lunge && _brain.Striking, near), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.True, "The third of five.");
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(near), Is.EqualTo(_config.ParryOpenTime).Within(2f * Step));
            Assert.That(Next(1, near, 5f)[0].Waited, Is.GreaterThan(BossNumbers.Rest(_config.Pauses[0]) - Step));
        }

        [Test]
        public void ANewStage_EndsTheRow_AndHerWardIsNoPartOfOne()
        {
            _config.WalkSpeed = 0f; // from nearer by she would begin with a reap
            List<BossTarget> off = Players(new Vector2(0f, -4.4f));
            BeginInRowsOf(5);
            Assert.That(Until(() => _brain.Phase == LordPhase.Lunge, off), Is.True);
            _brain.ResolveLeft = _config.Stages[0] - 0.01f;
            _brain.Tick(Step, off);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Assert.That(Lasts(off), Is.EqualTo(_config.Lunge.Length).Within(2f * Step), "With her whole recovery.");
            Assert.That(Next(1, off, 1f)[0].Kind, Is.EqualTo(LordPhase.Leap));
            Assert.That(Until(() => _brain.Phase == LordPhase.Ward, off, 3f), Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void AgainstTwo_ARowIsForBoth()
        {
            _config.HeelNotice = 99f;
            _brain.Together = true;
            BeginInRowsOf(5);
            var attacks = Next(5, Players(new Vector2(4f, -4f), new Vector2(-4f, -4f)), 25f);
            Assert.That(attacks.ConvertAll(one => one.At), Has.Member(0).And.Member(1));
            for (int i = 1; i < attacks.Count; i++)
            {
                Assert.That(attacks[i].Waited, Is.LessThan(1f + 2f * Step), $"{i}: {attacks[i].Kind}");
            }

            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        public void WhateverTheyDo_NeverMoreThanFiveWithoutARest_AndEveryBlowIsTold(int seed, bool together)
        {
            var chains = ScriptableObject.CreateInstance<BossChainConfig>();
            _brain.Chain.Set(chains.Impossible, Beat, More);
            Object.DestroyImmediate(chains);
            _brain.Together = together;
            _brain.Begin();
            var random = new System.Random(seed);
            Vector2 Anywhere() => new Vector2((float)random.NextDouble() * 13f - 6.5f, (float)random.NextDouble() * 10f - 6f);
            var at = new[] { new Vector2(3f, 3f), new Vector2(-3f, 3f) };
            var goal = new[] { at[0], at[1] };
            int row = 0, rows = 0, longest = 0, same = 0;
            float since = 0f, tell = 0f;
            LordPhase last = LordPhase.Waiting;
            for (int i = 0; i < 60 * 120; i++)
            {
                for (int who = 0; who < 2; who++)
                {
                    goal[who] = random.Next(60) == 0 ? Anywhere() : goal[who];
                    at[who] = Vector2.MoveTowards(at[who], goal[who], 7f * Step);
                }

                if (i % 60 == 0)
                {
                    _brain.Hurt(12f);
                    _brain.ResolveLeft = Mathf.Max(0.1f, _brain.ResolveLeft - 0.009f);
                }

                LordPhase was = _brain.Phase;
                LordMove move = _brain.Move;
                bool goesOn = _brain.Chain.IsRunning;
                float left = _brain.PhaseTime + Step;
                IReadOnlyList<int> struck = _brain.Tick(Step, together ? Players(at) : Players(at[0]));
                since += Step;
                if (_brain.Phase != was && Beginnings.Contains(_brain.Phase))
                {
                    row = goesOn ? row + 1 : 1;
                    rows += goesOn ? 0 : 1;
                    longest = Mathf.Max(longest, row);
                    bool swings = _brain.Phase != LordPhase.Heel && _brain.Phase != LordPhase.Butt;
                    same = swings && _brain.Phase == last ? same + 1 : swings ? 1 : same;
                    last = swings ? _brain.Phase : last;
                    since = 0f;
                    tell = _brain.Move.HitFrom;
                    Assert.That(row, Is.LessThanOrEqualTo(BossChain.Longest));
                    Assert.That(tell, Is.GreaterThanOrEqualTo(BossNumbers.ShortestTell), $"{_brain.Phase}");
                    Assert.That(same, Is.LessThanOrEqualTo(_config.SameInARow + 1), $"{last}"); // the leap home may come on top
                }
                else if (_brain.Phase == LordPhase.Stalk && move.Length > 0f && !_brain.Chain.IsRunning)
                {
                    Assert.That(left, Is.GreaterThan(move.Length - 2f * Step), $"{was}: nothing follows, so she takes her whole recovery.");
                }

                if (struck.Count > 0)
                {
                    Assert.That(since, Is.GreaterThan(tell - 2f * Step), $"{last}");
                }

                Assert.That(Ground.xMin - 0.001f <= _brain.Position.x && _brain.Position.x <= Ground.xMax + 0.001f
                    && Ground.yMin - 0.001f <= _brain.Position.y && _brain.Position.y <= Ground.yMax + 0.001f, Is.True, $"{_brain.Position} in {_brain.Phase}");
            }

            Assert.That(_brain.Wards, Is.EqualTo(2));
            Assert.That(longest, Is.GreaterThan(2));
            Assert.That(rows, Is.GreaterThan(5), "She rests again and again.");
        }
    }
}
