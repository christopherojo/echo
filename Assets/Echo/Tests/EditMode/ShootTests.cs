using System.Linq;
using Echo.Story;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The shoot in the credits, the letters it breaks and what grows at the names after it.</summary>
    public class ShootTests
    {
        const float From = -730f, Name = 57f, To = 270f;

        static ShootDrawing Shoot() => new ShootDrawing(From, Name, To);

        static float Highest(InkMesh mesh) => mesh.At.Max(at => at.y);

        [Test]
        public void ItComesUp_PressesAgainstTheName_AndOnlyThenBreaksThrough()
        {
            ShootDrawing shoot = Shoot();
            float before = From;
            for (float time = 0f; time < ShootDrawing.Breaks; time += 0.05f)
            {
                float tip = shoot.TipAt(time);
                Assert.That(tip, Is.GreaterThanOrEqualTo(before - 0.01f).And.LessThan(Name - 20f), $"at {time}");
                Assert.That(shoot.Push(Name, time), Is.LessThan(0.1f), "The name still holds.");
                before = tip;
            }

            Assert.That(shoot.TipAt(ShootDrawing.Stands), Is.EqualTo(To).Within(0.5f));
            Assert.That(shoot.Push(Name, ShootDrawing.Stands), Is.EqualTo(1f).Within(0.01f));
            Assert.That(ShootDrawing.Press(ShootDrawing.Breaks - 0.01f), Is.GreaterThan(0.9f), "It trembles.");
            Assert.That(ShootDrawing.Press(ShootDrawing.Stands), Is.Zero);
        }

        [Test]
        public void TheLinesBelow_BreakAsItPasses_TheOnesAboveItNever()
        {
            ShootDrawing shoot = Shoot();
            Assert.That(shoot.Push(-300f, 0f), Is.Zero);
            Assert.That(shoot.Push(-300f, ShootDrawing.Reaches), Is.EqualTo(1f));
            Assert.That(shoot.Push(To + 60f, ShootDrawing.Grown), Is.Zero);
            for (float line = From; line < To; line += 40f)
            {
                float before = 0f;
                for (float time = 0f; time < ShootDrawing.Grown; time += 0.05f)
                {
                    float push = shoot.Push(line, time);
                    Assert.That(push, Is.InRange(0f, 1.2f));
                    Assert.That(push, Is.GreaterThanOrEqualTo(before - 0.2f), $"{line} at {time}: it doesn't close again.");
                    before = push;
                }
            }
        }

        [Test]
        public void ItIsDrawn_AsHighAsItIs_WithoutAHole_AndFitsOneDrawing()
        {
            ShootDrawing shoot = Shoot();
            var mesh = new InkMesh();
            shoot.Draw(mesh, 0f, 0f);
            Assert.That(mesh.Corners, Is.Empty);
            foreach (float time in new[] { 0.5f, 1.5f, 3f, 3.4f, 4.2f, 5f, 6f, 9f, 60f })
            {
                shoot.Draw(mesh, time, time);
                AssertSound(mesh);
                Assert.That(Highest(mesh), Is.InRange(shoot.TipAt(time) - 12f, shoot.TipAt(time) + 150f), $"at {time}");
                Assert.That(mesh.At.All(at => Mathf.Abs(at.x) < 260f), Is.True, "It stays between the pictures.");
            }
        }

        static void AssertSound(InkMesh mesh)
        {
            Assert.That(mesh.At.Count, Is.EqualTo(mesh.Tint.Count).And.LessThan(65000));
            Assert.That(mesh.Corners.Count % 3, Is.Zero);
            Assert.That(mesh.Corners.All(corner => corner >= 0 && corner < mesh.At.Count), Is.True);
            Assert.That(mesh.At.Any(at => float.IsNaN(at.x) || float.IsNaN(at.y) || float.IsInfinity(at.x) || float.IsInfinity(at.y)), Is.False);
        }

        [Test]
        public void ALineThatIsWhole_IsWrittenAsEver_AndABrokenOneLeavesRoomForTheStem()
        {
            Handwriting hand = EchoGlyphs.Load().Letters;
            Assume.That(hand.IsReady, Is.True);
            var letters = new CrackedLetters();
            letters.Write(hand, "ChatGPT", 44f, InkUi.Cream, 0f, 0f);
            Assert.That(letters.At.Count, Is.EqualTo(7 * 2 * 4), "Four corners a letter, and its shadow.");
            float half = letters.At.Max(at => at.x);
            Assert.That(-letters.At.Min(at => at.x), Is.EqualTo(half).Within(6f), "In the middle.");

            letters.Write(hand, "ChatGPT", 44f, InkUi.Cream, 0f, 1f);
            Assert.That(letters.At.Count, Is.GreaterThan(7 * 2 * 4), "Some are in pieces.");
            Assert.That(letters.At.Count, Is.EqualTo(letters.Uv.Count).And.EqualTo(letters.Tint.Count));
            Assert.That(letters.Corners.All(corner => corner < letters.At.Count), Is.True);
            Assert.That(letters.At.Max(at => at.x), Is.GreaterThan(half + 15f));
            Vector2[] once = letters.At.ToArray();
            letters.Write(hand, "ChatGPT", 44f, InkUi.Cream, 0f, 1f);
            Assert.That(letters.At, Is.EqualTo(once), "A crack stays where it is.");
        }

        [Test]
        public void AtEveryName_SomethingGrows_ToOneSide_AndNotTooBig([Values(Growth.Plants, Growth.Houses)] Growth what, [Values(-1f, 1f)] float hand)
        {
            var mesh = new InkMesh();
            for (int number = 0; number < NameGrowth.Kinds * 2; number++)
            {
                mesh.Clear();
                NameGrowth.Draw(mesh, what, number, hand, 0f, 0f);
                Assert.That(mesh.Corners, Is.Empty, "Nothing yet.");
                foreach (float time in new[] { 0.1f, 0.5f, 0.9f, 1.5f, NameGrowth.Grown, 20f })
                {
                    mesh.Clear();
                    NameGrowth.Draw(mesh, what, number, hand, time, time);
                    AssertSound(mesh);
                }

                Assert.That(Highest(mesh), Is.InRange(40f, 135f), $"{what} {number}");
                Assert.That(mesh.At.Min(at => at.x * hand), Is.GreaterThan(-12f), $"{what} {number} leaves the name alone.");
                Assert.That(mesh.At.Max(at => at.x * hand), Is.LessThan(135f), $"{what} {number}");
            }
        }

        [Test]
        public void WhereNothingGrows_NothingIsDrawn()
        {
            var mesh = new InkMesh();
            NameGrowth.Draw(mesh, Growth.None, 3, 1f, 5f, 5f);
            Assert.That(mesh.Corners, Is.Empty);
        }
    }
}
