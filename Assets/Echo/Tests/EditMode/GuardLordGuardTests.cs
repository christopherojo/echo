using System.Collections.Generic;
using Echo.Bosses;
using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What one blade alone can't do to the Guard-lord, and what two, a parry or an echo can (N231). She starts at the origin and faces south (-Z).</summary>
    public class GuardLordGuardTests
    {
        const float Step = 1f / 60f;

        static readonly Rect Ground = Rect.MinMaxRect(-9.1f, -6f, 9.1f, 4.5f);

        GuardLordConfig _config;
        GuardLordBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _brain = new GuardLordBrain(_config, Ground, Vector3.zero, Vector3.back);
            _brain.Begin();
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

        bool RunTo(LordPhase phase, List<BossTarget> players, float limit = 12f)
        {
            for (float t = 0f; t < limit && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            return _brain.Phase == phase;
        }

        GuardedBlow FromTheFront(int by, GuardMove move = GuardMove.LightCombo, bool echo = false) => _brain.Meet(by, move, true, -_brain.Facing, echo);
        GuardedBlow FromBehind(int by, GuardMove move = GuardMove.LightCombo, bool echo = false) => _brain.Meet(by, move, true, _brain.Facing, echo);

        [Test]
        public void OnGuardSheCatchesWhatComesFromTheFront_ButNotWhatComesFromBehind()
        {
            _brain.Tick(Step, Players(new Vector2(0f, -4f)));
            Assert.That(_brain.OnGuard, Is.True);
            Assert.That(FromTheFront(0), Is.EqualTo(GuardedBlow.Caught));
            Assert.That(FromBehind(1), Is.EqualTo(GuardedBlow.Through));
            Assert.That(FromTheFront(-1), Is.EqualTo(GuardedBlow.Through), "Nobody's blow is never caught.");
        }

        [Test]
        public void WhileSheStrikesABlowGoesThrough()
        {
            Assert.That(RunTo(LordPhase.Lunge, Players(new Vector2(0f, -4.4f))), Is.True);
            Assert.That(FromTheFront(0), Is.EqualTo(GuardedBlow.Through));
        }

        [Test]
        public void TheSameMoveAgainAndAgainIsReadFromBehindToo_AnotherIsNot()
        {
            _brain.Tick(Step, Players(new Vector2(0f, -4f)));
            for (int i = 1; i < _config.ReadAfter; i++)
            {
                Assert.That(FromBehind(0), Is.EqualTo(GuardedBlow.Through), $"{i}");
            }

            Assert.That(FromBehind(0), Is.EqualTo(GuardedBlow.Caught));
            Assert.That(FromBehind(0, GuardMove.Heavy), Is.EqualTo(GuardedBlow.Through), "Something else.");
            Assert.That(FromBehind(1), Is.EqualTo(GuardedBlow.Through), "Somebody else.");
        }

        [Test]
        public void TheCutsOfOneComboCountOnce()
        {
            _brain.Tick(Step, Players(new Vector2(0f, -4f)));
            for (int i = 0; i < _config.ReadAfter + 2; i++)
            {
                Assert.That(_brain.Meet(0, GuardMove.LightCombo, i == 0, _brain.Facing, false), Is.EqualTo(GuardedBlow.Through));
            }
        }

        [Test]
        public void WhoeverStrikesOnAtHerGuardGetsTheButt_AndAParryOnlyStopsIt()
        {
            List<BossTarget> players = Players(new Vector2(0f, -1.8f));
            _brain.Tick(Step, players);
            for (int i = 0; i < _config.AnswerAfter; i++)
            {
                FromTheFront(0);
            }

            _brain.Tick(Step, players);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Butt));
            Assert.That(_brain.TimeToParry, Is.GreaterThanOrEqualTo(0.45f), "What the parry sign needs.");
            var struck = new List<int>();
            for (float t = 0f; t < _config.Butt.HitTo; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            Assert.That(struck, Is.EqualTo(new[] { 0 }));
            Assert.That(_brain.Parried(), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Butt), "She goes on.");
        }

        [Test]
        public void EveryBlowIsOneOfThree_AndHalfOfWhatABladeHoldsIsOnlyStopped()
        {
            int opens = 0, stopped = 0;
            foreach (LordPhase kind in new[] { LordPhase.Lunge, LordPhase.Reap, LordPhase.ReapBack, LordPhase.Heel, LordPhase.Butt, LordPhase.Dash, LordPhase.DashBack, LordPhase.Leap })
            {
                bool heavy = GuardLordBrain.IsTooHeavy(kind);
                Assert.That(heavy && GuardLordBrain.ParryOpens(kind), Is.False, $"{kind}");
                opens += GuardLordBrain.ParryOpens(kind) ? 1 : 0;
                stopped += heavy || GuardLordBrain.ParryOpens(kind) ? 0 : 1;
            }

            Assert.That(opens, Is.GreaterThan(0));
            Assert.That(stopped, Is.GreaterThanOrEqualTo(opens));
        }

        [Test]
        public void TheFirstSwingParried_IsOnlyStopped_TheSecondOpensHer_AndBothAreToldInTime()
        {
            _brain.Together = true;
            Vector2 at = new Vector2(0f, -2.4f);
            List<BossTarget> players = Players(at);
            Assert.That(RunTo(LordPhase.Reap, players), Is.True);
            foreach (LordPhase swing in new[] { LordPhase.Reap, LordPhase.ReapBack })
            {
                // What the sign says, and when the hook is really there.
                var told = new List<float>();
                while (_brain.Tick(Step, players).Count == 0)
                {
                    told.Add(_brain.TimeToReap(players));
                    Assert.That(told.Count, Is.LessThan(200));
                }

                Assert.That(_brain.Phase, Is.EqualTo(swing));
                Assert.That(told.Count * Step, Is.GreaterThan(ParryCue.Lead), "Time for the whole sign.");
                for (int i = 0; i * Step < ParryCue.Lead; i++)
                {
                    Assert.That(told[told.Count - 1 - i], Is.EqualTo((i + 1) * Step).Within(0.06f), $"{swing}, {i} frames before");
                }

                Assert.That(_brain.Parried(), Is.EqualTo(swing == LordPhase.ReapBack));
                Assert.That(_brain.Phase, Is.EqualTo(swing == LordPhase.ReapBack ? LordPhase.Open : LordPhase.Reap));
            }
        }

        [Test]
        public void HerDashAndHerLeap_AreToldAsHeavyUntilSheIsThere_AndNoParryStopsThem()
        {
            foreach (LordPhase kind in new[] { LordPhase.Dash, LordPhase.Leap })
            {
                _brain.Reset();
                _brain.Begin();
                List<BossTarget> far = Players(new Vector2(6.5f, -5.5f));
                for (float t = 0f; t < 30f && _brain.Phase != kind; t += Step)
                {
                    // After every attack too far off for a lunge, but not for this.
                    far = _brain.Phase == LordPhase.Stalk && _brain.PhaseTime < Step * 0.5f
                        ? Players(_brain.Position + new Vector2(_brain.Position.x > 0f ? -8.2f : 8.2f, 0f)) : far;
                    _brain.Tick(Step, far);
                }

                Assert.That(_brain.Phase, Is.EqualTo(kind));
                var told = new List<float>();
                while (_brain.Tick(Step, far).Count == 0)
                {
                    told.Add(_brain.TimeToHeavy(far));
                    Assert.That(_brain.TimeToParry + _brain.TimeToReap(far), Is.Zero, "Never both signs.");
                    Assert.That(told.Count, Is.LessThan(200));
                }

                for (int i = 0; i * Step < ParryCue.Lead; i++)
                {
                    Assert.That(told[told.Count - 1 - i], Is.EqualTo((i + 1) * Step).Within(0.06f), $"{kind}, {i} frames before");
                }

                Assert.That(_brain.Parried(), Is.False);
                Assert.That(_brain.Phase, Is.EqualTo(kind));
            }
        }

        [Test]
        public void WhoeverLingersAtHerBackGetsTheHeel_WhoeverPassesDoesNot()
        {
            // One before her, one behind her.
            List<BossTarget> players = Players(new Vector2(0f, -4.4f), new Vector2(0f, 1.6f));
            for (float t = 0f; t < _config.HeelNotice - 3f * Step; t += Step)
            {
                _brain.Tick(Step, players);
            }

            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Stalk), "Not at once.");
            Assert.That(RunTo(LordPhase.Heel, players, 0.2f), Is.True);
            Assert.That(_brain.TargetId, Is.EqualTo(1));
            Assert.That(_brain.TimeToParry, Is.GreaterThanOrEqualTo(0.45f));
            var struck = new List<int>();
            for (float t = 0f; t < _config.Heel.HitTo; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            Assert.That(struck, Is.EqualTo(new[] { 1 }), "Backward, and nobody else.");
        }

        [Test]
        public void AnEchoThrowsHerOutOfHerGuardAndHerWindUp_FromAnySide_ButNotAgainAtOnce()
        {
            List<BossTarget> players = Players(new Vector2(0f, -4.4f));
            Assert.That(RunTo(LordPhase.Lunge, players), Is.True);
            Assert.That(FromBehind(0, echo: true), Is.EqualTo(GuardedBlow.Opened));
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.EchoOpenTime));
            Assert.That(RunTo(LordPhase.Stalk, players), Is.True);
            Assert.That(FromTheFront(0, echo: true), Is.EqualTo(GuardedBlow.Through), "It still isn't caught.");
        }

        [Test]
        public void AnEchoNeverStopsABlowThatIsLanding()
        {
            List<BossTarget> players = Players(new Vector2(0f, -4.4f));
            Assert.That(RunTo(LordPhase.Lunge, players), Is.True);
            while (_brain.PhaseTime < _config.Lunge.HitFrom)
            {
                _brain.Tick(Step, players);
            }

            Assert.That(FromTheFront(0, echo: true), Is.EqualTo(GuardedBlow.Through));
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Lunge));
        }

        [Test]
        public void OnceParriedSheHoldsSomeLungesBack_AndSaysSoInTime()
        {
            List<BossTarget> players = Players(new Vector2(0f, -4.4f));
            float longest = 0f, shortest = 9f;
            for (int i = 0; i < 8; i++)
            {
                List<BossTarget> apart = Players(_brain.Position + (_brain.Position.y > -1f ? Vector2.down : Vector2.up) * 4.2f);
                Assert.That(RunTo(LordPhase.Lunge, apart, 25f), Is.True, $"{i}");
                float lands = _brain.TimeToParry;
                longest = Mathf.Max(longest, lands);
                shortest = Mathf.Min(shortest, lands);
                Assert.That(_brain.Tell, Is.EqualTo(_config.Lunge.HitFrom + _brain.Hold).Within(0.001f));
                _brain.Parried();
            }

            Assert.That(shortest, Is.EqualTo(_config.Lunge.HitFrom).Within(0.03f));
            Assert.That(longest, Is.EqualTo(_config.Lunge.HitFrom + _config.LungeHold).Within(0.03f));
        }

        [Test]
        public void TheBellsGiveHerResolveBack_OnlySoFar_AndNoStageComesTwice()
        {
            _brain.ResolveLeft = 0.6f;
            List<BossTarget> players = Players(new Vector2(0f, -5f));
            Assert.That(RunTo(LordPhase.Ward, players), Is.True);
            Assert.That(_brain.Regain(0, 1f), Is.EqualTo(0.6f));
            Assert.That(_brain.Regain(1, 1f), Is.EqualTo(0.6f + _config.RegainRate).Within(0.0001f));
            Assert.That(_brain.Regain(2, 1f), Is.EqualTo(0.6f + 2f * _config.RegainRate).Within(0.0001f));
            _brain.ResolveLeft = _brain.Regain(2, 1000f);
            Assert.That(_brain.ResolveLeft, Is.EqualTo(_config.Stages[0] + _config.RegainMost).Within(0.0001f));
            Assert.That(_brain.Stage, Is.EqualTo(1));
            _brain.SilenceBells();
            _brain.ResolveLeft = 0.6f;
            Assert.That(RunTo(LordPhase.Ward, players, 20f), Is.False);
        }

        [Test]
        public void ForTwoAgainstOne_TheDashDoesNotLookForAPartner()
        {
            _brain.Together = true;
            float side = 9f;
            for (float t = 0f; t < 30f; t += Step)
            {
                side = Mathf.Abs(_brain.Position.x - side) < 4f && _brain.Phase == LordPhase.Stalk ? -side : side; // off to the other end whenever she is there
                _brain.Tick(Step, Players(new Vector2(side, -4f)));
            }

            Assert.That(_brain.Living, Is.EqualTo(1));
            Assert.That(_brain.Attacks(LordPhase.Dash), Is.GreaterThan(0));
            Assert.That(_brain.Attacks(LordPhase.DashBack), Is.Zero);
        }

        [Test]
        public void WhoeverLeavesItToTheOtherOneIsSeldomGoneFor()
        {
            _brain.Together = true;
            List<BossTarget> players = Players(new Vector2(4f, -4f), new Vector2(-4f, -4f));
            var targets = new int[2];
            LordPhase last = _brain.Phase;
            for (float t = 0f; t < 40f; t += Step)
            {
                _brain.Tick(Step, players);
                if (_brain.Phase != last && _brain.Attacking && _brain.Phase != LordPhase.Heel && _brain.Phase != LordPhase.DashBack)
                {
                    targets[_brain.TargetId]++;
                    _brain.Meet(1, GuardMove.Heavy, true, _brain.Facing, false);
                }

                last = _brain.Phase;
            }

            Assert.That(targets[1], Is.GreaterThan(targets[0] * 2), $"{targets[0]} and {targets[1]}");
            Assert.That(targets[0], Is.GreaterThan(0), "But nobody is quite safe.");
        }

        // ---- Three and four ------------------------------------------------------------------------------------------------

        static readonly Vector2[] Round = { new Vector2(4f, -4f), new Vector2(-4f, -4f), new Vector2(4f, 1f), new Vector2(-4f, 1f) };

        static List<BossTarget> OfFour(int count) => Players(new List<Vector2>(Round).GetRange(0, count).ToArray());

        /// <summary>Whom she goes for, one attack after the other. A second swing belongs to the first.</summary>
        List<int> Targets(float seconds, List<BossTarget> players, System.Action onEach = null)
        {
            var targets = new List<int>();
            LordPhase last = _brain.Phase;
            for (float t = 0f; t < seconds; t += Step)
            {
                _brain.Tick(Step, players);
                if (_brain.Phase != last && _brain.Attacking && _brain.Phase != LordPhase.ReapBack)
                {
                    targets.Add(_brain.TargetId);
                    onEach?.Invoke();
                }

                last = _brain.Phase;
            }

            return targets;
        }

        [TestCase(3)]
        [TestCase(4)]
        public void AgainstThreeAndFour_EverybodyGetsAsMuchOfHer(int count)
        {
            _config.HeelNotice = 99f;
            _brain.Together = true;
            List<int> targets = Targets(60f, OfFour(count));
            string all = string.Join("", targets);
            for (int i = count; i <= targets.Count; i++)
            {
                Assert.That(new HashSet<int>(targets.GetRange(i - count, count)).Count, Is.EqualTo(count), $"Of so many attacks one for each: {all}");
            }

            Assert.That(targets.Count, Is.GreaterThan(count * 3), all);
        }

        [Test]
        public void AgainstFour_TheWayBackOfADashIsForWhoeverSheHasLeftAloneLongest()
        {
            _config.HeelNotice = 99f;
            _brain.Together = true;
            List<BossTarget> players = Players(new Vector2(6f, -5.5f), new Vector2(-6f, -5.5f), new Vector2(7f, 3f), new Vector2(-7f, 3f));
            var since = new float[4];
            int checks = 0;
            LordPhase last = _brain.Phase;
            for (float t = 0f; t < 60f; t += Step)
            {
                _brain.Tick(Step, players);
                if (_brain.Phase == LordPhase.DashBack && last != LordPhase.DashBack)
                {
                    checks++;
                    for (int i = 0; i < since.Length; i++)
                    {
                        Assert.That(since[_brain.TargetId], Is.GreaterThanOrEqualTo(since[i] - 2f * Step), $"{i} has waited for longer than {_brain.TargetId}.");
                    }
                }

                for (int i = 0; i < since.Length; i++)
                {
                    since[i] = _brain.Attacking && _brain.TargetId == i ? 0f : since[i] + Step;
                }

                last = _brain.Phase;
            }

            Assert.That(checks, Is.GreaterThan(0));
        }

        [Test]
        public void AgainstFour_WhoeverCutsAtHerHasMoreOfHer_ButNobodyIsForgotten()
        {
            _config.HeelNotice = 99f;
            _brain.Together = true;
            List<int> targets = Targets(90f, OfFour(4), () => _brain.Hurt(_config.Grudge, 1));
            string all = string.Join("", targets);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(targets.FindAll(one => one == i).Count, Is.GreaterThanOrEqualTo(i == 1 ? targets.Count / 4 : 2), $"{i} in {all}");
            }

            int longest = 0, waited = 0;
            foreach (int one in targets)
            {
                waited = one == 1 ? waited + 1 : 0;
                longest = Mathf.Max(longest, waited);
            }

            Assert.That(longest, Is.LessThanOrEqualTo(2), all);
        }
    }
}
