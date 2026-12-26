using System.IO;
using System.Linq;
using Echo.Combat;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What opens to one combined move, and to no other blow (N012).</summary>
    public sealed class MoveDoorTests
    {
        static readonly AttackKind[] Kinds = { AttackKind.Light, AttackKind.Heavy, AttackKind.Aerial, AttackKind.AerialHeavy, AttackKind.Dash, AttackKind.DashHeavy };

        static MoveDoorState Door(GuardMove needs) => new MoveDoorState(needs, clearAfter: 0.5f, nudgeTime: 1f, swings: 2f);

        static HitInfo Blow(AttackKind kind, int charge = 0) => new HitInfo(10f, kind, 0, Vector3.forward, 0f, chargeLevel: charge);

        [TestCase(GuardMove.Aerial, AttackKind.Aerial)]
        [TestCase(GuardMove.JumpingHeavy, AttackKind.AerialHeavy)]
        [TestCase(GuardMove.DashSlash, AttackKind.Dash)]
        [TestCase(GuardMove.RollingLunge, AttackKind.DashHeavy)]
        public void ItOpensToItsMove_AndToNoOther(GuardMove needs, AttackKind right)
        {
            foreach (AttackKind kind in Kinds.Where(kind => kind != right))
            {
                MoveDoorState door = Door(needs);
                Assert.That(door.Strike(Blow(kind)), Is.EqualTo(DoorAnswer.Wrong), $"{kind}");
                Assert.That(door.Strike(Blow(AttackKind.Heavy, charge: 2)), Is.EqualTo(DoorAnswer.Wrong), "Not by force either.");
                Assert.That(door.IsOpen, Is.False);
                Assert.That(door.Strike(Blow(right)), Is.EqualTo(DoorAnswer.Opens), "At once after a wrong one.");
                Assert.That(door.IsOpen, Is.True);
            }
        }

        [Test]
        public void OnceOpen_ItStaysOpen_AndAnswersNothingMore()
        {
            MoveDoorState door = Door(GuardMove.Aerial);
            door.Strike(Blow(AttackKind.Aerial));
            Assert.That(door.WayClear, Is.False, "It has to get out of the way first.");
            door.Tick(0.3f);
            Assert.That(door.WayClear, Is.False);
            door.Tick(0.3f);
            Assert.That(door.WayClear, Is.True);
            Assert.That(door.Strike(Blow(AttackKind.Aerial)), Is.EqualTo(DoorAnswer.Nothing));
            Assert.That(door.Strike(Blow(AttackKind.Light)), Is.EqualTo(DoorAnswer.Nothing));
            Assert.That(door.Nudge, Is.Zero);
            Assert.That(door.WayClear, Is.True);
        }

        [Test]
        public void AWrongBlow_SwingsItThereAndBack_AndItComesToRest()
        {
            MoveDoorState door = Door(GuardMove.DashSlash);
            Assert.That(door.Nudge, Is.Zero, "Still, until it is struck.");
            door.Strike(Blow(AttackKind.Light));
            float most = 0f, least = 0f;
            for (int i = 0; i < 60; i++)
            {
                door.Tick(1f / 60f);
                most = Mathf.Max(most, door.Nudge);
                least = Mathf.Min(least, door.Nudge);
            }

            Assert.That(most, Is.InRange(0.4f, 1f), "Away from the blow first, and farthest there.");
            Assert.That(least, Is.InRange(-most, -0.1f));
            door.Tick(0.1f);
            Assert.That(door.Nudge, Is.Zero);
        }

        [Test]
        public void APiece_WaitsItsTurn_ThenGoesAllTheWay([Values(false, true)] bool falls)
        {
            Assert.That(MoveDoorState.Part(0.1f, 0.2f, 0.5f, falls), Is.Zero);
            Assert.That(MoveDoorState.Part(0.7f, 0.2f, 0.5f, falls), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(MoveDoorState.Part(9f, 0.2f, 0.5f, falls), Is.EqualTo(1f));
            float half = MoveDoorState.Part(0.45f, 0.2f, 0.5f, falls);
            Assert.That(half, falls ? Is.EqualTo(0.25f).Within(1e-3f) : Is.EqualTo(0.5f).Within(1e-3f), "What falls is slow at first.");
        }

        [TestCase(GuardMove.Aerial, PlayerAbility.AerialSlash)]
        [TestCase(GuardMove.JumpingHeavy, PlayerAbility.PlungingSmash)]
        [TestCase(GuardMove.DashSlash, PlayerAbility.DashSlash)]
        [TestCase(GuardMove.RollingLunge, PlayerAbility.RollingLunge)]
        public void ItShowsThePictureOfTheMoveItWants(GuardMove needs, PlayerAbility picture)
        {
            Assert.That(MoveDoor.Picture(needs), Is.EqualTo(picture));
        }

        [Test]
        public void TheModelsOfAllFour_AreThere()
        {
            const string folder = "Art/Blender/Claude/MoveDoors/FBX";
            string doors = File.ReadAllText($"{folder}/doors.json");
            foreach (string name in new[] { "Board", "Wedge", "Withies", "Log" })
            {
                StringAssert.Contains($"\"name\": \"{name}\"", doors);
                Assert.That(File.Exists($"{folder}/MD_{name}Side.fbx") && File.Exists($"{folder}/MD_{name}Rest.fbx"), Is.True, name);
            }
        }
    }
}
