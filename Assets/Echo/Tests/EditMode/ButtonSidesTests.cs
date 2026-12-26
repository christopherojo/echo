using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Echo.Tests.EditMode
{
    /// <summary>The page of the buttons: what stands on which side, and who may touch it.</summary>
    public class ButtonSidesTests : InputTestFixture
    {
        static IReadOnlyList<IReadOnlyList<InputDevice>> Seats(params InputDevice[][] seats) => seats;

        [Test]
        public void OneAlone_HasTheKeysOnTheLeftAndAPadOnTheRight_AndMayChangeBoth()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var sides = new ButtonSides();
            sides.Begin(ButtonSides.Right);
            Assert.That(sides.Sit(null), Is.False);
            Assert.That(sides.Sit(Seats(new InputDevice[] { keys, pad })), Is.False);
            Assert.That(sides.AreTwo, Is.False);
            Assert.That(sides.ColumnAt(ButtonSides.Left), Is.EqualTo(ButtonPlan.Keys));
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.Pad));
            Assert.That(sides.SideOf(0), Is.EqualTo(ButtonSides.Right), "Where the page began.");
            Assert.That(sides.Go(ButtonSides.Right), Is.False, "Already there.");
            Assert.That(sides.Go(ButtonSides.Left), Is.True);
            Assert.That(sides.SideOf(0), Is.EqualTo(ButtonSides.Left));
            Assert.That(sides.May(0, ButtonSides.Left) && sides.May(0, ButtonSides.Right), Is.True);
            Assert.That(sides.Owns(0, ButtonPlan.Keys) && sides.Owns(0, ButtonPlan.Pad), Is.True);
            Assert.That(sides.Owns(0, ButtonPlan.SecondPad), Is.False, "Nobody is there for it.");
        }

        [Test]
        public void OfTwo_EachHasTheirOwnSide_AndNeverTheOthers()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var sides = new ButtonSides();
            sides.Begin(ButtonSides.Right);
            Assert.That(sides.Sit(Seats(new InputDevice[] { keys, mouse }, new InputDevice[] { pad })), Is.True, "Somebody has come.");
            Assert.That(sides.Sit(Seats(new InputDevice[] { keys, mouse }, new InputDevice[] { pad })), Is.False);
            for (int player = 0; player < 2; player++)
            {
                Assert.That(sides.SideOf(player), Is.EqualTo(player));
                Assert.That(sides.Go(1 - player), Is.False);
                Assert.That(sides.SideOf(player), Is.EqualTo(player), "Left and right lead nowhere.");
                Assert.That(sides.May(player, player), Is.True);
                Assert.That(sides.May(player, 1 - player), Is.False);
            }

            Assert.That(sides.ColumnAt(ButtonSides.Left), Is.EqualTo(ButtonPlan.Keys));
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.SecondPad), "Their own set, not the first player's.");
            Assert.That(sides.Sit(Seats(new InputDevice[] { keys, mouse, pad })), Is.True, "And has gone again.");
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.Pad));
        }

        [Test]
        public void ASide_ShowsWhatItsPlayerPlaysWith()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            var sides = new ButtonSides();
            IReadOnlyList<IReadOnlyList<InputDevice>> seats = Seats(new InputDevice[] { keys, first }, new InputDevice[] { second });
            LastInput.Note(first, 5d);
            LastInput.Note(second, 6d);
            sides.Sit(seats);
            Assert.That(sides.ColumnAt(ButtonSides.Left), Is.EqualTo(ButtonPlan.Pad), "Two pads: each their own.");
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.SecondPad));
            LastInput.Note(keys, 7d);
            sides.Sit(seats);
            Assert.That(sides.ColumnAt(ButtonSides.Left), Is.EqualTo(ButtonPlan.Keys), "They have taken the keys.");
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.SecondPad));

            // The other way round, and a pad pulled out: the keys stay with whoever has them.
            sides.Sit(Seats(new InputDevice[] { first }, new InputDevice[] { keys }));
            Assert.That(sides.ColumnAt(ButtonSides.Left), Is.EqualTo(ButtonPlan.Pad));
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.Keys));
            sides.Sit(Seats(new InputDevice[] { keys }, new InputDevice[0]));
            Assert.That(sides.ColumnAt(ButtonSides.Right), Is.EqualTo(ButtonPlan.SecondPad));
        }

        [Test]
        public void OfTwo_NoColumnBelongsToBoth()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            var sides = new ButtonSides();
            foreach (InputDevice[][] seats in new[]
            {
                new[] { new InputDevice[] { keys }, new InputDevice[] { second } },
                new[] { new InputDevice[] { keys, first }, new InputDevice[] { second } },
                new[] { new InputDevice[] { first }, new InputDevice[] { keys } },
                new[] { new InputDevice[] { keys }, new InputDevice[0] },
            })
            {
                sides.Sit(seats);
                for (int column = 0; column < ButtonPlan.Columns; column++)
                {
                    Assert.That(sides.Owns(0, column) && sides.Owns(1, column), Is.False, $"Column {column}");
                }

                Assert.That(sides.Owns(0, sides.ColumnAt(ButtonSides.Left)), Is.True, "What one sees is one's own.");
                Assert.That(sides.Owns(1, sides.ColumnAt(ButtonSides.Right)), Is.True);
            }
        }
    }
}
