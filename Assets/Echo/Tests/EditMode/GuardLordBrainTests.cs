using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Guard-lord stands at the origin and faces south (-Z), as in her court. Her right is west (-X).</summary>
    public class GuardLordBrainTests
    {
        const float Step = 1f / 60f;

        GuardLordConfig _config;
        GuardLordBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _brain = new GuardLordBrain(_config, Vector3.zero, Vector3.back);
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

        List<int> Run(float seconds, List<BossTarget> players)
        {
            var struck = new List<int>();
            for (float t = 0f; t < seconds; t += Step)
            {
                struck.AddRange(_brain.Tick(Step, players));
            }

            return struck;
        }

        /// <summary>Runs until she starts this; false if she doesn't within ten seconds.</summary>
        bool RunTo(LordPhase phase, List<BossTarget> players)
        {
            for (float t = 0f; t < 10f && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            return _brain.Phase == phase;
        }

        static readonly Vector3 Far = new Vector3(0f, 0f, -2.7f);
        static readonly Vector3 Near = new Vector3(0f, 0f, -1.4f);

        [Test]
        public void WaitsUntilTheDuelBegins()
        {
            Assert.That(Run(5f, Players(Near)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Waiting));
            _brain.Begin();
            Assert.That(Run(_config.GuardPause - 2f * Step, Players(Near)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Guard), "Nobody is attacked before they can read her.");
        }

        [Test]
        public void ThrustsAtSomeoneAtTheEndOfHerReachAndSweepsSomeoneClose()
        {
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Thrust, Players(Far)), Is.True);
            _brain.Reset();
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Sweep, Players(Near)), Is.True);
        }

        [Test]
        public void SweepsWhenBothPlayersAreInReach()
        {
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Sweep, Players(Far, new Vector3(1.5f, 0f, -2f))), Is.True);
            Assert.That(_brain.Thrusts, Is.Zero);
        }

        [Test]
        public void TheThrustLandsOnceInItsOwnWindow()
        {
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Thrust, Players(Far)), Is.True);
            Assert.That(Run(_config.ThrustFrom - 3f * Step, Players(Far)), Is.Empty);
            Assert.That(Run(_config.ThrustTime - _config.ThrustFrom, Players(Far)), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AStepAsideAfterTheHookLocksIsEnough()
        {
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Thrust, Players(Far)), Is.True);
            Run(_config.ThrustLock + Step, Players(Far));
            Vector2 facing = _brain.Facing;
            Assert.That(Run(_config.ThrustTime - _config.ThrustLock - 4f * Step, Players(new Vector3(0.7f, 0f, -2.7f))), Is.Empty);
            Assert.That(_brain.Facing, Is.EqualTo(facing), "She no longer turns.");
        }

        [Test]
        public void AParriedThrustLeavesHerOpen()
        {
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Thrust, Players(Far)), Is.True);
            Run(_config.ThrustFrom, Players(Far));
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            Assert.That(Run(_config.ParryOpenTime - 2f * Step, Players(Near)), Is.Empty);
            Run(3f * Step, Players(Near));
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Guard));
        }

        [Test]
        public void TheSweepReachesHerRightFirstAndHerLeftLater()
        {
            // Both stand in reach, 40 degrees to either side of where she faces.
            var right = new Vector3(-1.45f, 0f, -1.7f);
            var left = new Vector3(1.45f, 0f, -1.7f);
            _brain.Begin();
            var both = Players(new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, -1.6f));
            Assert.That(RunTo(LordPhase.Sweep, both), Is.True);
            float rightAt = 0f, leftAt = 0f;
            List<BossTarget> spread = Players(right, left);
            for (float t = 0f; t < _config.SweepTime - 2f * Step; t += Step)
            {
                foreach (int id in _brain.Tick(Step, spread))
                {
                    if (id == 0)
                    {
                        rightAt = _brain.PhaseTime;
                    }
                    else
                    {
                        leftAt = _brain.PhaseTime;
                    }
                }
            }

            Assert.That(rightAt, Is.GreaterThanOrEqualTo(_config.SweepFrom));
            Assert.That(leftAt, Is.GreaterThan(rightAt + 0.1f));
            Assert.That(leftAt, Is.LessThanOrEqualTo(_config.SweepFrom + _config.SweepLength + 2f * Step));
        }

        [Test]
        public void TheSweepMissesAJumpAndAnyoneBehindOrOutOfReach()
        {
            foreach (Vector3 safe in new[] { new Vector3(0f, 1f, -1.5f), new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, -3.2f) })
            {
                _brain.Reset();
                _brain.Begin();
                Assert.That(RunTo(LordPhase.Sweep, Players(Near)), Is.True);
                Assert.That(Run(_config.SweepTime - 2f * Step, Players(safe)), Is.Empty, $"{safe}");
            }
        }

        [Test]
        public void NeverMakesTheSameAttackMoreThanTwiceInARow()
        {
            _brain.Begin();
            var order = new List<LordPhase>();
            LordPhase last = _brain.Phase;
            for (float t = 0f; t < 40f; t += Step)
            {
                _brain.Tick(Step, Players(Near));
                if (_brain.Phase != last && (_brain.Phase == LordPhase.Sweep || _brain.Phase == LordPhase.Thrust))
                {
                    order.Add(_brain.Phase);
                }

                last = _brain.Phase;
            }

            Assert.That(order.Count, Is.GreaterThan(8));
            for (int i = 2; i < order.Count; i++)
            {
                Assert.That(order[i] == order[i - 1] && order[i] == order[i - 2], Is.False, string.Join(" ", order));
            }
        }

        [Test]
        public void TurnsToThePlayersOneAfterTheOther()
        {
            List<BossTarget> players = Players(new Vector3(2.5f, 0f, -1.8f), new Vector3(-2.5f, 0f, -1.8f));
            _brain.Begin();
            var targets = new List<int>();
            LordPhase last = _brain.Phase;
            for (float t = 0f; t < 20f; t += Step)
            {
                _brain.Tick(Step, players);
                if (_brain.Phase != last && _brain.Warning)
                {
                    targets.Add(_brain.TargetId);
                }

                last = _brain.Phase;
            }

            Assert.That(targets.Count, Is.GreaterThan(4));
            for (int i = 1; i < targets.Count; i++)
            {
                Assert.That(targets[i], Is.Not.EqualTo(targets[i - 1]), string.Join(" ", targets));
            }
        }

        [Test]
        public void LeavesADownedPlayerForTheOneStillUp()
        {
            var players = new List<BossTarget> { new BossTarget(0, Near, false), new BossTarget(1, Far, true) };
            _brain.Begin();
            Assert.That(RunTo(LordPhase.Thrust, players), Is.True);
            Assert.That(_brain.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void RaisesTheWardAtHalfAndItEndsByItself()
        {
            _brain.Begin();
            Assert.That(Run(12f, Players(Far)), Is.Not.Empty);
            Assert.That(_brain.Wards, Is.Zero);
            _brain.ResolveLeft = 0.5f;
            Assert.That(RunTo(LordPhase.Ward, Players(Far)), Is.True);
            Assert.That(Run(_config.WardTime - 2f * Step, Players(Near)), Is.Empty, "She doesn't attack behind it.");
            Run(3f * Step, Players(Far));
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Guard));
            Assert.That(RunTo(LordPhase.Thrust, Players(Far)), Is.True, "Not at once again.");
        }

        [Test]
        public void ComesBackToTheWardAfterAFewAttacks()
        {
            _brain.Begin();
            _brain.ResolveLeft = 0.4f;
            Assert.That(RunTo(LordPhase.Ward, Players(Far)), Is.True);
            Run(_config.WardTime + 3f * Step, Players(Far));
            for (float t = 0f; t < 30f && _brain.Phase != LordPhase.Ward; t += Step)
            {
                _brain.Tick(Step, Players(Far));
            }

            Assert.That(_brain.Wards, Is.EqualTo(2));
            Assert.That(_brain.Thrusts + _brain.Sweeps, Is.EqualTo(_config.WardEvery));
        }

        [Test]
        public void OnlyTheWardIsBrokenByTheBells()
        {
            _brain.Begin();
            Assert.That(_brain.RingBells(), Is.False);
            _brain.ResolveLeft = 0.5f;
            Assert.That(RunTo(LordPhase.Ward, Players(Far)), Is.True);
            Assert.That(_brain.RingBells(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Open));
            Assert.That(_brain.RingBells(), Is.False);
            Assert.That(_brain.OpenLength, Is.EqualTo(_config.BellOpenTime));
        }

        [Test]
        public void OnceDisarmedSheNeverAttacksAgain()
        {
            _brain.Begin();
            Run(1f, Players(Far));
            _brain.Disarm();
            Assert.That(Run(20f, Players(Near)), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(LordPhase.Disarmed));
        }

        [Test]
        public void ASweepLeavesTimeToHitHer()
        {
            Assert.That(_config.SweepTime - _config.SweepFrom - _config.SweepLength + _config.GuardPause, Is.GreaterThan(1f));
            Assert.That(_config.ThrustTime - _config.ThrustTo, Is.GreaterThan(0.9f));
        }
    }
}
