using Echo.Editor;
using Echo.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Checks the level's traversal against the movement tuning, so a tuning change can't make it impossible.</summary>
    public class LevelGeometryTests
    {
        const float Dt = 1f / 240f;

        MovementConfig _movement;

        [SetUp]
        public void SetUp()
        {
            _movement = AssetDatabase.LoadAssetAtPath<MovementConfig>(ArenaSceneBuilder.MovementConfigPath);
            Assume.That(_movement, Is.Not.Null);
        }

        /// <summary>Horizontal distance covered by a running, fully held jump until it falls back to take-off height.</summary>
        float RunningJumpDistance()
        {
            var motor = new CharacterMotor(_movement);
            for (int i = 0; i < 240; i++)
            {
                motor.Tick(new MotorInput(Vector2.up, false, false, true, facing: Vector2.up), Dt);
            }

            float height = 0f;
            float distance = 0f;
            Vector3 delta = motor.Tick(new MotorInput(Vector2.up, true, true, true, facing: Vector2.up), Dt);
            height += delta.y;
            distance += delta.z;
            for (int i = 0; i < 2400 && height > 0f; i++)
            {
                delta = motor.Tick(new MotorInput(Vector2.up, false, true, false, facing: Vector2.up), Dt);
                height += delta.y;
                distance += delta.z;
            }

            return distance;
        }

        [Test]
        public void PitGaps_AreClearedByARunningJump_WithMargin()
        {
            float distance = RunningJumpDistance();

            Assert.That(distance, Is.GreaterThanOrEqualTo(LevelSceneBuilder.JumpGap + 0.5f),
                $"A running jump covers {distance:F2} m; gaps are {LevelSceneBuilder.JumpGap} m.");
        }

        [Test]
        public void Ledges_AreLowerThanAFullJump()
        {
            Assert.That(LevelSceneBuilder.StepHeight, Is.LessThanOrEqualTo(_movement.JumpHeight - 0.2f));
        }
    }
}
