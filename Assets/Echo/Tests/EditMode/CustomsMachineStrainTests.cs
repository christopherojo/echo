using System.Collections.Generic;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The customs machine's spin strikes where its shield is (N407), echoes open it (N427), and it goes for whoever drinks (N416). It starts
    /// at the origin and faces south (-Z).
    /// </summary>
    public class CustomsMachineStrainTests
    {
        const float Step = 1f / 60f;

        CustomsMachineConfig _config;
        CustomsMachineBrain _brain;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CustomsMachineConfig>();
            _brain = new CustomsMachineBrain(_config, 95f, Vector3.zero, Vector3.back);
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

        void Until(MachinePhase phase, List<BossTarget> players, float limit = 15f)
        {
            for (float t = 0f; t < limit && _brain.Phase != phase; t += Step)
            {
                _brain.Tick(Step, players);
            }

            Assert.That(_brain.Phase, Is.EqualTo(phase));
        }

        /// <summary>So many degrees clockwise from its front, seen from above, and so far off.</summary>
        static Vector3 At(float clockwise, float away) => Quaternion.Euler(0f, 180f + clockwise, 0f) * Vector3.forward * away;

        // ---- Its spin -----------------------------------------------------------------------------------------------------------

        /// <summary>How far round it is as it strikes somebody who stands there (0 to 1); -1 if it never does.</summary>
        float Struck(float clockwise, float away)
        {
            Vector3 at = At(clockwise, away);
            const int steps = 100;
            for (int i = 1; i <= steps; i++)
            {
                if (_brain.SpinMeets(at, (i - 1f) / steps, (float)i / steps))
                {
                    return (float)i / steps;
                }
            }

            return -1f;
        }

        [Test]
        public void TheSpin_StrikesEachWhereTheShieldComesBy()
        {
            Assert.That(Struck(-90f, 2f), Is.LessThan(0.05f), "It starts behind its left hip,");
            Assert.That(Struck(0f, 2f), Is.InRange(0.05f, 0.15f), "comes past its front,");
            Assert.That(Struck(90f, 2f), Is.InRange(0.15f, 0.27f), "its right");
            Assert.That(Struck(180f, 2f), Is.InRange(0.38f, 0.5f), "and only then its back.");
        }

        [Test]
        public void TheSpin_GoesAllTheWayRound_ButNoFartherThanTheShield()
        {
            for (float angle = -180f; angle < 180f; angle += 15f)
            {
                Assert.That(Struck(angle, 2.6f), Is.GreaterThan(0f), $"At {angle}");
                Assert.That(Struck(angle, 3f), Is.EqualTo(-1f), $"Beyond it at {angle}");
            }
        }

        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void TheSpin_WheelsTowardWhoeverIsBehindIt(float step, bool reaches)
        {
            _config.SpinStep = step;
            List<BossTarget> both = Players(new Vector3(0f, 0f, -2.4f), new Vector3(0f, 0f, 3.4f));
            _brain.Wake();
            Until(MachinePhase.Spinning, both);
            Vector2 from = _brain.Position;
            var struck = new List<int>();
            while (_brain.Phase == MachinePhase.Spinning)
            {
                struck.AddRange(_brain.Tick(Step, both));
            }

            Assert.That((_brain.Position - from).y, Is.EqualTo(step).Within(0.05f));
            Assert.That(struck, Is.EqualTo(reaches ? new[] { 0, 1 } : new[] { 0 }), "Each once, the one in front first.");
        }

        // ---- Worn down by echoes ---------------------------------------------------------------------------------------------------

        /// <summary>People who stand so that it does this.</summary>
        List<BossTarget> For(MachinePhase phase)
        {
            _config.MoveSpeed = 0f;
            _config.RelayFirst = 60f;
            switch (phase)
            {
                case MachinePhase.ChargeWindup:
                case MachinePhase.Charging:
                    return Players(new Vector3(0f, 0f, -6f));
                case MachinePhase.ThrowWindup:
                    _brain.Watch(0, true);
                    return Players(new Vector3(0f, 0f, -5.5f));
                case MachinePhase.SpinWindup:
                case MachinePhase.Spinning:
                case MachinePhase.Toppled:
                    return Players(new Vector3(0f, 0f, -3.5f), new Vector3(0f, 0f, 3.8f));
                case MachinePhase.SideBlow:
                    return Players(new Vector3(0f, 0f, -2.6f), new Vector3(2.4f, 0f, -0.3f));
                default:
                    return Players(new Vector3(0f, 0f, -2.1f));
            }
        }

        [TestCase(MachinePhase.Asleep, false)]
        [TestCase(MachinePhase.Waking, false)]
        [TestCase(MachinePhase.Guarding, true)]
        [TestCase(MachinePhase.Bashing, true)]
        [TestCase(MachinePhase.Slamming, true)]
        [TestCase(MachinePhase.SideBlow, true)]
        [TestCase(MachinePhase.ThrowWindup, true)]
        [TestCase(MachinePhase.ChargeWindup, true)]
        [TestCase(MachinePhase.Charging, false)]
        [TestCase(MachinePhase.SpinWindup, true)]
        [TestCase(MachinePhase.Spinning, false)]
        [TestCase(MachinePhase.Toppled, false)]
        [TestCase(MachinePhase.Down, false)]
        public void EnoughEchoes_OpenIt_ExceptWhileItCannotStop(MachinePhase during, bool opens)
        {
            List<BossTarget> players = For(during);
            if (during != MachinePhase.Asleep)
            {
                _brain.Wake();
            }

            if (during == MachinePhase.Down)
            {
                _brain.Defeat();
            }

            Until(during, players);
            Assert.That(_brain.StrainOpens(), Is.EqualTo(opens));
            Assert.That(_brain.Phase, Is.EqualTo(opens ? MachinePhase.Open : during));
            if (opens)
            {
                Assert.That(_brain.LastOpening, Is.EqualTo(MachineOpening.Strain));
                Assert.That(_brain.OpenLength, Is.EqualTo(_config.StrainOpenTime).Within(0.001f));
                Assert.That(_brain.StrainOpens(), Is.False, "Once is enough.");
                Until(MachinePhase.Guarding, players);
                Assert.That(_brain.StrainOpens(), Is.False, "Nor straight after it.");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpenedByEchoes_ItHeavesItselfUpAfterAboutAThird(bool together)
        {
            _brain.Together = together;
            List<BossTarget> players = For(MachinePhase.Guarding);
            _brain.Wake();
            Until(MachinePhase.Guarding, players);
            Assert.That(_brain.StrainOpens(), Is.True);
            float lost = 0f;
            for (int i = 0; i < 600 && _brain.Phase == MachinePhase.Open; i++)
            {
                // A blow of ten every tenth of a second.
                if (i % 6 == 0)
                {
                    _brain.Hurt(10f);
                    lost += 10f;
                }

                _brain.Tick(Step, players);
            }

            Assert.That(_brain.Heaves, Is.EqualTo(1));
            Assert.That(lost / (_config.MaxHealth + (together ? _config.PartnerHealth : 0f)), Is.LessThan(0.36f));
        }

        // ---- Whoever drinks ----------------------------------------------------------------------------------------------------------

        [TestCase(1f, 1)]
        [TestCase(0f, -1)]
        public void WhoeverDrinks_MayHaveItsEye(float answers, int eye)
        {
            _config.DrinkAnswer = answers;
            var players = new List<BossTarget> { new BossTarget(0, new Vector3(0f, 0f, -2.4f), true), new BossTarget(1, new Vector3(5f, 0f, -3f), true) };
            _brain.Wake();
            Until(MachinePhase.Guarding, players);
            players[1] = new BossTarget(1, players[1].Position, true, drinking: true);
            _brain.Tick(Step, players);
            Assert.That(_brain.EyeId, Is.EqualTo(eye));
        }
    }
}
