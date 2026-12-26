using System;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;

namespace Echo.Tests.EditMode
{
    /// <summary>The players' own keys and buttons: what may stand where, and what is listened to instead.</summary>
    public class ButtonPlanTests
    {
        [Test]
        public void AsMade_EverythingIsTheUsualOne_AndNothingStandsTwice()
        {
            var plan = new ButtonPlan();
            Assert.That(plan.FirstClash(), Is.Null);
            Assert.That(plan.CanSave, Is.True);
            Assert.That(plan.Instead("<Keyboard>/k"), Is.EqualTo("<Keyboard>/k"));
            Assert.That(plan.Instead("<Mouse>/leftButton"), Is.Null, "The mouse always strikes.");
            Assert.That(plan.Instead("<Keyboard>/upArrow"), Is.Null, "The arrows always walk.");
            Assert.That(plan.Instead(string.Empty), Is.Null);
            Assert.That(ButtonPlan.CanChoose(ButtonPlan.Pad, GameButton.Up), Is.False, "Walking on a pad is the stick's.");
        }

        [Test]
        public void TheSameTwiceInAColumn_ClashesInBothRows_UntilOneIsChanged()
        {
            var plan = new ButtonPlan();
            plan.Set(ButtonPlan.Keys, GameButton.Jump, "<Keyboard>/k");
            Assert.That(plan.Clashes(ButtonPlan.Keys, GameButton.Jump), Is.True);
            Assert.That(plan.Clashes(ButtonPlan.Keys, GameButton.HeavyAttack), Is.True);
            Assert.That(plan.Clashes(ButtonPlan.Keys, GameButton.Attack), Is.False);
            Assert.That(plan.Clashes(ButtonPlan.Pad, GameButton.Jump), Is.False, "The other column is another device.");
            Assert.That(plan.FirstClash(), Is.EqualTo("<Keyboard>/k"));
            Assert.That(plan.CanSave, Is.False);

            plan.Set(ButtonPlan.Keys, GameButton.HeavyAttack, "<Keyboard>/space");
            Assert.That(plan.CanSave, Is.True, "They have changed places.");
            Assert.That(plan.Instead("<Keyboard>/space"), Is.EqualTo("<Keyboard>/k"));
            Assert.That(plan.Instead("<Keyboard>/k"), Is.EqualTo("<Keyboard>/space"));
        }

        [Test]
        public void WhatIsFixed_CanNotBeTaken()
        {
            foreach (FixedButton one in FixedButton.All)
            {
                for (int column = 0; column < ButtonPlan.Columns; column++)
                {
                    var plan = new ButtonPlan();
                    plan.Set(column, GameButton.Echo, one.Paths(column)[0]);
                    Assert.That(plan.CanSave, Is.False, one.Name);
                    Assert.That(plan.Clashes(column, one), Is.True, one.Name);
                }
            }
        }

        [Test]
        public void SavedAndLoaded_ItIsTheSame_AndWhatIsNoPathIsTheUsualOne()
        {
            var plan = new ButtonPlan();
            plan.Set(ButtonPlan.Keys, GameButton.Up, "<Keyboard>/z");
            plan.Set(ButtonPlan.Pad, GameButton.Parry, "<Gamepad>/rightTrigger");
            var back = new ButtonPlan(plan.ToSave(ButtonPlan.Keys), plan.ToSave(ButtonPlan.Pad));
            Assert.That(back.SameAs(plan), Is.True);

            var broken = new ButtonPlan(new[] { null, "", "nonsense", "<Gamepad>/start" }, new[] { "<Gamepad>/start" });
            Assert.That(broken.SameAs(new ButtonPlan()), Is.True);
        }

        [Test]
        public void EveryUsualButton_HasItsPicture()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Assert.That(glyphs.KeysArrows, Is.Not.Null, "Run the interface kit builder.");
            foreach (GameButton button in Enum.GetValues(typeof(GameButton)))
            {
                Assert.That(glyphs.PictureOf(ButtonPlan.UsualAt(ButtonPlan.Keys, button)), Is.Not.Null, $"{button}, key");
                if (ButtonPlan.CanChoose(ButtonPlan.Pad, button))
                {
                    Assert.That(glyphs.PictureOf(ButtonPlan.UsualAt(ButtonPlan.Pad, button)), Is.Not.Null, $"{button}, pad");
                }
            }

            foreach (string path in new[] { "<Keyboard>/f", "<Keyboard>/leftCtrl", "<Keyboard>/f5", "<Gamepad>/buttonEast", "<Gamepad>/rightTrigger", "<Gamepad>/rightStickPress" })
            {
                Assert.That(glyphs.PictureOf(path), Is.Not.Null, path);
            }
        }
    }
}
