using Echo.Combat;
using Echo.Echoes;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>N418, N419: an echo that is called in the middle of a move lends a hand at once.</summary>
    public class EchoHelpTests
    {
        /// <summary>N431: closed up to the Tangled Mile, whose lessons open them; open after it and wherever one only practises.</summary>
        [Test]
        public void TheyAreLocked_UntilTheLessonsHalfwayThroughTheJourney()
        {
            string[] journey = JourneySaveData.CampaignStages;
            int lessons = System.Array.IndexOf(journey, SceneNames.TangledMile);
            Assert.That(lessons, Is.EqualTo(journey.Length / 2), "Halfway.");
            for (int i = 0; i < journey.Length; i++)
            {
                Assert.That(EchoHelpLock.IsOpenIn(journey[i]), Is.EqualTo(i > lessons), journey[i]);
            }

            Assert.That(EchoHelpLock.IsOpenIn(SceneNames.TrainingGround), Is.True);
            Assert.That(EchoHelpLock.IsOpenIn(SceneNames.CombatArena), Is.True);
        }

        const float Dt = 0.02f;

        EchoConfig _config;
        EchoHelp _help;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EchoConfig>();
            _help = new EchoHelp(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [TestCase(false, false, false, false, EchoHelpKind.None)]
        [TestCase(true, false, false, false, EchoHelpKind.Push)]
        [TestCase(false, true, false, false, EchoHelpKind.Dodge)]
        [TestCase(true, true, false, false, EchoHelpKind.Dodge)]
        [TestCase(false, false, true, false, EchoHelpKind.Strike)]
        [TestCase(false, false, false, true, EchoHelpKind.Guard)]
        public void WhatTheyAreDoing_SaysWhatItDoes(bool airborne, bool rolling, bool winding, bool parrying, EchoHelpKind kind)
        {
            Assert.That(_help.Which(airborne, rolling, winding, parrying), Is.EqualTo(kind));
        }

        [Test]
        public void OnlyOnePush_ForEachJump()
        {
            Assert.That(_help.CanDo(EchoHelpKind.Push), Is.True);
            _help.Begin(EchoHelpKind.Push);
            _help.Tick(Dt, grounded: false);
            Assert.That(_help.CanDo(EchoHelpKind.Push), Is.False);
            Assert.That(_help.CanDo(EchoHelpKind.Strike), Is.True);
            _help.Tick(Dt, grounded: true);
            Assert.That(_help.CanDo(EchoHelpKind.Push), Is.True);
        }

        [Test]
        public void Guard_HoldsOneBlowThatABladeCanHold_AndNoOther()
        {
            _help.Begin(EchoHelpKind.Guard);
            Assert.That(_help.Takes(parryable: false, out bool held), Is.False, "A red blow goes through it.");
            Assert.That(held, Is.False);
            Assert.That(_help.Takes(parryable: true, out held), Is.True);
            Assert.That(held, Is.True);
            Assert.That(_help.Takes(parryable: true, out held), Is.False, "It is gone.");
            Assert.That(held, Is.False);
        }

        [Test]
        public void Dodge_TakesAnyOneBlow_ButOnlyForAMoment()
        {
            _help.Begin(EchoHelpKind.Dodge);
            Assert.That(_help.Takes(parryable: false, out bool held), Is.True);
            Assert.That(held, Is.False, "Nobody is parried by it.");
            Assert.That(_help.Takes(parryable: false, out _), Is.False);

            _help.Begin(EchoHelpKind.Dodge);
            for (float t = 0f; t < _config.DodgeSafeTime + Dt; t += Dt)
            {
                _help.Tick(Dt, grounded: true);
            }

            Assert.That(_help.Takes(parryable: false, out _), Is.False);
        }

        [Test]
        public void ItCostsLessThanAWholeOne_AndNothingWithoutEnough()
        {
            foreach (EchoHelpKind kind in new[] { EchoHelpKind.Push, EchoHelpKind.Dodge, EchoHelpKind.Strike, EchoHelpKind.Guard })
            {
                Assert.That(_help.Cost(kind), Is.InRange(1, _config.PartsPerCharge - 1), $"{kind}");
            }

            _config.StartCharges = 0;
            var charges = new EchoCharges(_config);
            charges.Earn(1);
            Assert.That(charges.TrySpendParts(2), Is.False);
            Assert.That(charges.Parts, Is.EqualTo(1));
            Assert.That(charges.TrySpendParts(1), Is.True);
            Assert.That(charges.Parts, Is.Zero);
        }

        [Test]
        public void Push_SendsThemOn_AndSlowsNobodyWhoRisesFaster()
        {
            var movement = ScriptableObject.CreateInstance<MovementConfig>();
            try
            {
                var motor = new CharacterMotor(movement);
                float plain = Jump(motor, pushAt: -1f, out float plainHeight);
                motor = new CharacterMotor(movement);
                float pushed = Jump(motor, pushAt: 0.3f, out float height);
                Assert.That(pushed, Is.GreaterThan(plain + 2f), $"{plain} m without");
                Assert.That(pushed, Is.LessThan(9f), "Still a jump, not a flight.");
                Assert.That(height, Is.LessThan(2.8f));

                motor = new CharacterMotor(movement);
                motor.SetVerticalVelocity(10f);
                motor.Push(Vector2.up * 5f, 7f, 0.1f);
                Assert.That(motor.Velocity.y, Is.EqualTo(10f));
                motor.Push(Vector2.zero, 7f, 0.1f);
                Assert.That(new Vector2(motor.Velocity.x, motor.Velocity.z), Is.EqualTo(Vector2.up * 5f), "Without a way it only lifts.");
            }
            finally
            {
                Object.DestroyImmediate(movement);
            }
        }

        /// <summary>How far a running jump goes until it is back at the height it began at (m).</summary>
        float Jump(CharacterMotor motor, float pushAt, out float highest)
        {
            for (float t = 0f; t < 0.5f; t += Dt)
            {
                motor.Tick(new MotorInput(Vector2.up, false, false, true, false, Vector2.up), Dt);
            }

            Vector3 at = Vector3.zero;
            highest = 0f;
            bool pushed = false;
            at += motor.Tick(new MotorInput(Vector2.up, true, true, true, false, Vector2.up), Dt);
            for (float t = 0f; t < 3f && at.y > 0f; t += Dt)
            {
                if (!pushed && pushAt >= 0f && t >= pushAt)
                {
                    pushed = true;
                    motor.Push(Vector2.up * _config.PushSpeed, _config.PushUp, _config.PushTime);
                }

                at += motor.Tick(new MotorInput(Vector2.up, false, true, false, false, Vector2.up), Dt);
                highest = Mathf.Max(highest, at.y);
            }

            return at.z;
        }

        [Test]
        public void StruckBlade_IsFullAtOnce_SwingsWithoutBeingHeld_AndGoesFurther()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                float usual = Lunge(config, struck: false, out int usualLevel, out _);
                float further = Lunge(config, struck: true, out int level, out float time);
                Assert.That(usualLevel, Is.Zero);
                Assert.That(level, Is.EqualTo(config.ChargeLevelTimes.Length));
                Assert.That(further, Is.EqualTo(usual + _config.StrikeLunge).Within(0.35f));
                Assert.That(time, Is.LessThan(0.8f), "No charging.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        float Lunge(ComboConfig config, bool struck, out int level, out float untilHit)
        {
            var combo = new ComboState(config);
            level = 0;
            untilHit = -1f;
            float way = 0f, dt = 1f / 240f;
            combo.Tick(dt, new ComboInput(false, true, true, false, 0f, Vector2.zero, Vector2.up, heavyHeld: struck));
            Assert.That(combo.IsWindingHeavy, Is.True);
            if (struck)
            {
                combo.StrikeBlade(_config.StrikeLunge);
            }

            for (float t = 0f; t < 3f && combo.IsAttacking; t += dt)
            {
                combo.Tick(dt, new ComboInput(false, false, true, false, 0f, Vector2.zero, Vector2.up));
                way += combo.HorizontalVelocity.magnitude * dt;
                level = Mathf.Max(level, combo.ChargeLevel);
                if (combo.HitboxLiveThisTick && untilHit < 0f)
                {
                    untilHit = t;
                }
            }

            Assert.That(combo.IsWindingHeavy, Is.False);
            return way;
        }

        [Test]
        public void AMovedRecording_BeginsWhereItIsPut_FacesThatWay_AndIsFaster()
        {
            var first = new EchoRecording(2);
            for (int i = 0; i <= 10; i++)
            {
                first.AddFrame(i * 0.1f, new[] { new Vector3(5f, 0f, 5f + i * 0.1f), new Vector3(0f, i, 0f) },
                    new[] { Quaternion.identity, Quaternion.identity });
            }

            var moved = new EchoRecording(2);
            moved.Move(first, new Vector3(-3f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 2f);
            Assert.That(moved.Duration, Is.EqualTo(0.5f).Within(0.001f));
            var positions = new Vector3[2];
            var rotations = new Quaternion[2];
            moved.Sample(0.5f, positions, rotations);
            Assert.That(Vector3.Distance(positions[0], new Vector3(-2f, 0f, 0f)), Is.LessThan(0.01f));
            Assert.That(positions[1].y, Is.EqualTo(10f).Within(0.01f), "What is under it is told in its own space.");
            Assert.That(Quaternion.Angle(rotations[0], Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.1f));
            Assert.That(moved.FirstHit, Is.LessThan(0f), "It strikes nobody.");
        }
    }
}
