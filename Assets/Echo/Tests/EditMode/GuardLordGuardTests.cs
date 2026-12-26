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
        public void WhoeverStrikesOnAtHerGuardGetsTheButt_AndAParryOfItOpensHer()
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
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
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
    }
}
