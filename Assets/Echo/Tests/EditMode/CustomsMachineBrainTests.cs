using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The customs machine stands at the origin and faces south (-Z), as in its yard.</summary>
    public class CustomsMachineBrainTests
    {
        const float Step = 1f / 60f;
        const float TurnSpeed = 95f;

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _brain = new CustomsMachineBrain(_config, TurnSpeed, Vector3.zero, Vector3.back);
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

        void WakeUp(List<BossTarget> players)
        {
            _brain.Wake();
            Run(_config.WakeTime + Step, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
        }

        bool StartBash(List<BossTarget> players)
        {
            for (float t = 0f; t < 4f && _brain.Phase != MachinePhase.Bashing; t += Step)
            {
                _brain.Tick(Step, players);
            }

            return _brain.Phase == MachinePhase.Bashing;
        }

        [Test]
        public void SleepsUntilWokenAndHurtsNobodyWhileItGetsUp()
        {
            List<BossTarget> close = Players(new Vector3(0f, 0f, -1.5f));
            Assert.That(Run(5f, close), Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            _brain.Wake();
            Assert.That(Run(_config.WakeTime, close), Is.Empty);
        }

        [Test]
        public void TurnsToTheNearestPlayerNoFasterThanItsShieldTurns()
        {
            List<BossTarget> players = Players(new Vector3(4f, 0f, 0f), new Vector3(0f, 0f, 8f));
            WakeUp(players);
            Run(0.4f, players);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThanOrEqualTo(TurnSpeed * 0.45f));
            Run(2f, players);
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.right), Is.LessThan(1f));
        }

        [Test]
        public void StaysOnOnePlayerWhileAPartnerGoesRound_AndPicksAgainAfterAnOpening()
        {
            WakeUp(Players(new Vector3(0f, 0f, -2.6f), new Vector3(1.4f, 0f, -4f)));

            // The one holding it is shoved back, and their partner is nearer now, behind it.
            List<BossTarget> round = Players(new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, 2f));
            Run(2f, round);
            Assert.That(_brain.TargetId, Is.EqualTo(0));
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.down), Is.LessThan(1f));

            Assert.That(_brain.RingBell(), Is.True);
            Run(_config.BellOpenTime + 2f, round);
            Assert.That(_brain.TargetId, Is.EqualTo(1), "Whoever opened it is likely the nearest.");
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.up), Is.LessThanOrEqualTo(_config.BashAim), "Facing them, or already shoving.");
        }

        [Test]
        public void LetsGoOfAPlayerWhoFallsOrLeaves()
        {
            WakeUp(Players(new Vector3(0f, 0f, -3.5f), new Vector3(5f, 0f, 0f)));
            Run(0.5f, Players(new Vector3(0f, 0f, -_config.KeepRange - 1f), new Vector3(5f, 0f, 0f)));
            Assert.That(_brain.TargetId, Is.EqualTo(1));
            Run(0.5f, new List<BossTarget> { new BossTarget(0, new Vector3(0f, 0f, -5f), true), new BossTarget(1, new Vector3(5f, 0f, 0f), false) });
            Assert.That(_brain.TargetId, Is.EqualTo(0));
        }

        [Test]
        public void ShovesSomeoneCloseInFrontOnceAndOnlyWhenTheShieldLands()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f));
            WakeUp(players);
            Assert.That(StartBash(players), Is.True);
            Assert.That(Run(_config.BashHitTime - 3f * Step, players), Is.Empty);
            Assert.That(Run(_config.BashTime - _config.BashHitTime, players), Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void KeepsItsFacingWhileItShoves()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f));
            WakeUp(players);
            Assert.That(StartBash(players), Is.True);
            Vector2 facing = _brain.Facing;
            List<BossTarget> aside = Players(new Vector3(2.4f, 0f, -0.4f));
            Assert.That(Run(_config.BashTime - 2f * Step, aside), Is.Empty, "Stepping aside is enough.");
            Assert.That(_brain.Facing, Is.EqualTo(facing));
        }

        [Test]
        public void LeavesPlayersOutOfReachAlone()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -4.5f));
            WakeUp(players);
            Assert.That(Run(6f, players), Is.Empty);
            Assert.That(_brain.Bashes, Is.Zero);
        }

        [Test]
        public void ARungBellStopsTheShoveAndOpensIt()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            Assert.That(StartBash(players), Is.True);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_brain.TimeToBash, Is.Zero);
            Assert.That(Run(_config.BellOpenTime - 2f * Step, players), Is.Empty);
            Run(3f * Step, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Guarding));
        }

        [Test]
        public void TheBellCannotKeepItOpenForever()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            Assert.That(_brain.RingBell(), Is.True);
            Assert.That(_brain.RingBell(), Is.False, "Already open.");
            Run(_config.BellOpenTime + 2f * Step, players);
            Assert.That(_brain.RingBell(), Is.False, "Resting.");
            Run(_config.BellRest, Players(new Vector3(0f, 0f, 6f)));
            Assert.That(_brain.RingBell(), Is.True);
        }

        [Test]
        public void ABrokenShieldOpensItWhateverTheBellDoes()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, 1.8f));
            WakeUp(players);
            _brain.RingBell();
            Run(_config.BellOpenTime + 2f * Step, players);
            _brain.Expose(4f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
            Run(3.9f, players);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [Test]
        public void StaysDownAndResetsWhole()
        {
            List<BossTarget> players = Players(new Vector3(0f, 0f, -2f));
            WakeUp(players);
            _brain.Defeat();
            Assert.That(Run(5f, players), Is.Empty);
            _brain.Expose(4f);
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Down));

            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            Assert.That(_brain.Facing, Is.EqualTo(Vector2.down));
        }
    }
}
