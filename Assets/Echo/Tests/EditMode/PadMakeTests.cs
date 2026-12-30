using System.Collections.Generic;
using System.Linq;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace Echo.Tests.EditMode
{
    /// <summary>What stands on whose buttons: each sees those of their own pad.</summary>
    public class PadMakeTests : InputTestFixture
    {
        static readonly string[] OnAPad =
        {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger",
            "leftStickPress", "rightStickPress", "dpad/up", "dpad/down", "dpad/left", "dpad/right", "start", "select",
        };

        /// <summary>A pad whose lamp can be looked at.</summary>
        class LampPad : DualShockGamepad
        {
            public readonly List<Color> Said = new List<Color>();

            public override void SetLightBarColor(Color color) => Said.Add(color);
        }

        [Test]
        public void EveryPlayStationPad_IsOne_AndEverythingElseLooksAsBefore()
        {
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<DualShockGamepad>()), Is.EqualTo(PadMake.PlayStation));
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<DualShock4GamepadHID>()), Is.EqualTo(PadMake.PlayStation));
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<DualSenseGamepadHID>()), Is.EqualTo(PadMake.PlayStation));
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<XInputController>()), Is.EqualTo(PadMake.Usual));
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<Gamepad>()), Is.EqualTo(PadMake.Usual), "One it doesn't know.");
            Assert.That(PadInHand.MakeOf(InputSystem.AddDevice<Keyboard>()), Is.EqualTo(PadMake.Usual));
            Assert.That(PadInHand.MakeOf(null), Is.EqualTo(PadMake.Usual));
        }

        [Test]
        public void EachSeesTheirOwnPad_AndWhoeverHasTwo_TheOneTheyUsedLast()
        {
            var keys = InputSystem.AddDevice<Keyboard>();
            var usual = InputSystem.AddDevice<Gamepad>();
            var own = InputSystem.AddDevice<DualShockGamepad>();
            Assert.That(LastInput.InHand(new InputDevice[] { own }), Is.EqualTo(new PadInHand(true, PadMake.PlayStation)));
            Assert.That(LastInput.InHand(new InputDevice[] { usual }), Is.EqualTo(new PadInHand(true, PadMake.Usual)));
            Assert.That(LastInput.InHand(new InputDevice[] { keys, own }).IsUsed, Is.False, "Nothing used yet: the keys.");
            Assert.That(LastInput.InHand(null).IsUsed, Is.False);

            var all = new InputDevice[] { keys, usual, own };
            LastInput.Note(own, 5d);
            Assert.That(LastInput.InHand(all).Make, Is.EqualTo(PadMake.PlayStation));
            Assert.That(LastInput.LastMake, Is.EqualTo(PadMake.PlayStation));
            LastInput.Note(usual, 6d);
            Assert.That(LastInput.InHand(all).Make, Is.EqualTo(PadMake.Usual));
            Assert.That(LastInput.InHand(new InputDevice[] { own }).Make, Is.EqualTo(PadMake.PlayStation), "Whatever the others do.");
            LastInput.Note(keys, 7d);
            Assert.That((bool)LastInput.InHand(all), Is.False);
            try
            {
                LastInput.Hints = ButtonHints.Controller;
                LastInput.Note(own, 8d);
                LastInput.Note(keys, 9d);
                Assert.That(LastInput.InHand(all), Is.EqualTo(new PadInHand(true, PadMake.PlayStation)), "Always a pad: the last one.");
            }
            finally
            {
                LastInput.Hints = ButtonHints.AsUsed;
            }
        }

        [Test]
        public void AHintForEverybody_FollowsThePadThatWasUsedLast()
        {
            LastInput.Note(InputSystem.AddDevice<DualShockGamepad>(), 5d);
            PadInHand anybody = true;
            Assert.That(anybody.Make, Is.EqualTo(PadMake.PlayStation));
            LastInput.Note(InputSystem.AddDevice<Gamepad>(), 6d);
            anybody = true;
            Assert.That(anybody.Make, Is.EqualTo(PadMake.Usual));
            anybody = false;
            Assert.That(anybody == default, Is.True);
        }

        [Test]
        public void TheNames_AreThoseOnThePad()
        {
            string[] names = OnAPad.Select(name => ButtonNames.Of($"<Gamepad>/{name}", PadMake.PlayStation)).ToArray();
            Assert.That(names, Is.EqualTo(new[]
            {
                "Cross", "Circle", "Square", "Triangle", "L1", "R1", "L2", "R2", "L3", "R3",
                "D-pad up", "D-pad down", "D-pad left", "D-pad right", "Options", "Create / Share",
            }));
            Assert.That(ButtonNames.Of("<Gamepad>/buttonSouth"), Is.EqualTo("A"));
            Assert.That(ButtonNames.Of("<Gamepad>/rightShoulder", PadMake.Usual), Is.EqualTo("RB"));
            Assert.That(ButtonNames.Of("<Keyboard>/tab", PadMake.PlayStation), Is.EqualTo(ButtonNames.Of("<Keyboard>/tab")), "Keys are keys.");
        }

        [Test]
        public void EveryButtonOfAPlayStationPad_HasAPictureOfItsOwn()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Assert.That(glyphs.PlayStation, Is.Not.Empty, "Run InterfaceKitBuilder.Build.");
            var seen = new HashSet<Sprite>();
            foreach (string name in OnAPad)
            {
                Sprite own = glyphs.PictureOf($"<Gamepad>/{name}", PadMake.PlayStation);
                Assert.That(own, Is.Not.Null, name);
                Assert.That(own, Is.Not.SameAs(glyphs.PictureOf($"<Gamepad>/{name}")), name);
                Assert.That(glyphs.PictureOf($"<Gamepad>/{name}", PadMake.Usual), Is.SameAs(glyphs.PictureOf($"<Gamepad>/{name}")), name);
                Assert.That(seen.Add(own), Is.True, name);
            }

            var pad = new PadInHand(true, PadMake.PlayStation);
            Assert.That(glyphs.ButtonOf(GameButton.Jump, pad, 1), Is.SameAs(glyphs.PictureOf("<Gamepad>/buttonSouth", PadMake.PlayStation)));
            Assert.That(glyphs.ButtonOf(GameButton.Jump, new PadInHand(false, PadMake.PlayStation)), Is.SameAs(glyphs.KeySpace));
            Assert.That(glyphs.YesOf(pad), Is.SameAs(glyphs.PictureOf("<Gamepad>/buttonSouth", PadMake.PlayStation)));
            Assert.That(glyphs.YesOf(new PadInHand(true, PadMake.Usual)), Is.SameAs(glyphs.PadSouth));
            Assert.That(glyphs.PictureOf("<Keyboard>/f", PadMake.PlayStation), Is.SameAs(glyphs.PictureOf("<Keyboard>/f")));
        }

        [Test]
        public void WithoutAPictureOfItsOwn_AButtonLooksAsOnEveryPad()
        {
            var glyphs = ScriptableObject.CreateInstance<EchoGlyphs>();
            var usual = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
            glyphs.PadSouth = usual;
            glyphs.PlayStation = new[] { new EchoGlyphs.ButtonPicture { Name = "buttonSouth" } };
            Assert.That(glyphs.PictureOf("<Gamepad>/buttonSouth", PadMake.PlayStation), Is.SameAs(usual));
            Object.DestroyImmediate(usual);
            Object.DestroyImmediate(glyphs);
        }

        [Test]
        public void TheDrawingsInOnePlace_TakeTurns_HoweverManyThereAre()
        {
            for (int turns = 2; turns <= 3; turns++)
            {
                var most = new float[turns];
                for (float time = 0f; time < 40f; time += 0.05f)
                {
                    float all = 0f;
                    for (int turn = 0; turn < turns; turn++)
                    {
                        float share = TitlePair.ShareOf(turn, turns, time);
                        most[turn] = Mathf.Max(most[turn], share);
                        all += share;
                    }

                    Assert.That(all, Is.EqualTo(1f).Within(0.001f), $"{turns} at {time}");
                }

                Assert.That(most, Has.All.EqualTo(1f).Within(0.001f));
            }
        }

        // ---- One pad that is there twice --------------------------------------------------------------------------------------

        const float Frame = 1f / 60f;

        [Test]
        public void TwoThatAlwaysAgree_AreOne_AfterAFewPresses()
        {
            var twins = new PadTwins();
            uint[] pressed = { 1, 512, 512, 4, 2 };
            for (int i = 0; i < pressed.Length; i++)
            {
                Assert.That(twins.AreOne, Is.EqualTo(i > 3), $"Before press {i + 1}");
                // The second one hears of it a frame later.
                twins.Look(pressed[i], 0, 0f, Frame);
                twins.Look(pressed[i], pressed[i], 0.1f, Frame);
                twins.Look(0, pressed[i], 0.1f, Frame);
                twins.Look(0, 0, 0f, Frame);
            }
        }

        [Test]
        public void TwoPeople_AreNeverOne()
        {
            var together = new PadTwins();
            var apart = new PadTwins();
            var walking = new PadTwins();
            for (int i = 0; i < 40; i++)
            {
                uint button = 1u << i % 4;
                // Always the same button at the same moment, as at the bells.
                together.Look(1, 1, 0f, Frame);
                together.Look(0, 0, 0f, Frame);
                // The second a tenth of a second later.
                for (int frame = 0; frame < 6; frame++)
                {
                    apart.Look(button, 0, 0f, Frame);
                }

                apart.Look(button, button, 0f, Frame);
                apart.Look(0, 0, 0f, Frame);
                // Pressing alike, but going another way.
                for (int frame = 0; frame < 3; frame++)
                {
                    walking.Look(button, button, 1.4f, Frame);
                }

                walking.Look(0, 0, 0f, Frame);
                Assert.That(together.AreOne || apart.AreOne || walking.AreOne, Is.False, $"{i}");
            }
        }

        [Test]
        public void OnlyWhatCouldBeAPlayStationPadOnceMore_IsLookedAt()
        {
            var own = InputSystem.AddDevice<DualShockGamepad>();
            var same = InputSystem.AddDevice<DualShockGamepad>();
            var made = InputSystem.AddDevice<XInputController>();
            var other = InputSystem.AddDevice<XInputController>();
            var unknown = InputSystem.AddDevice<Gamepad>();
            Assert.That(PadTwins.CouldBe(own, made), Is.True);
            Assert.That(PadTwins.CouldBe(made, own), Is.False, "The one that shows its own buttons stays.");
            Assert.That(PadTwins.CouldBe(own, same) && !PadTwins.CouldBe(same, own), Is.True, "By cable and through the air: the one that came first stays.");
            Assert.That(PadTwins.CouldBe(made, other), Is.False, "Two Xbox pads are two.");
            Assert.That(PadTwins.CouldBe(own, unknown) || PadTwins.CouldBe(own, own), Is.False);
            Assert.That(PadTwins.CouldBe(own, null), Is.False);
            Assert.That(PadTwins.Really(made), Is.SameAs(made), "Nothing is held on either: that says nothing.");
        }

        [Test]
        public void OfOneThatIsThereTwice_TheRealOneIsShown()
        {
            var made = InputSystem.AddDevice<XInputController>();
            var own = InputSystem.AddDevice<DualShockGamepad>();
            LastInput.Note(made, 5d);
            LastInput.Note(own, 5d);
            Assert.That(LastInput.InHand(new InputDevice[] { made, own }).Make, Is.EqualTo(PadMake.PlayStation));
            Assert.That(LastInput.LastMake, Is.EqualTo(PadMake.PlayStation));
            LastInput.Note(own, 6d);
            LastInput.Note(made, 6d);
            Assert.That(LastInput.LastMake, Is.EqualTo(PadMake.PlayStation), "In whichever order.");
            LastInput.Forget(own);
            Assert.That(LastInput.Latest(new InputDevice[] { made, own }), Is.SameAs(made));
        }

        // ---- The light on it ---------------------------------------------------------------------------------------------------

        [Test]
        public void TheLight_IsOfTheCloakOfWhoeverPlaysWithIt_AndNobodysWhenTheyHaveGone()
        {
            InputSystem.RegisterLayout<LampPad>();
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<LampPad>();
            var lights = new PadLights();
            var alone = new[] { new InputDevice[] { keys, pad } };
            var two = new[] { new InputDevice[] { keys }, new InputDevice[] { pad } };
            Color second = PadLights.OnALamp(CloakColours.For(1));

            LastInput.Note(keys, 5d);
            Run(lights, alone, null, 1f);
            Assert.That(pad.Said, Has.All.EqualTo(PadLights.Nobodys), "It lies on the table.");
            Assert.That(pad.Said.Count, Is.InRange(2, 4), "More than once, for a pad may miss it, and not for ever.");

            pad.Said.Clear();
            Run(lights, two, null, 1f);
            Assert.That(pad.Said, Is.Not.Empty.And.All.EqualTo(second), "Theirs from the start, for they have nothing else.");

            pad.Said.Clear();
            LastInput.Note(keys, 6d);
            Run(lights, alone, null, 1f);
            Assert.That(pad.Said, Is.Not.Empty.And.All.EqualTo(PadLights.Nobodys));

            pad.Said.Clear();
            LastInput.Note(pad, 7d);
            Run(lights, alone, null, 1f);
            Assert.That(pad.Said, Is.Not.Empty.And.All.EqualTo(PadLights.OnALamp(CloakColours.For(0))), "Player 1 has taken it up.");
            pad.Said.Clear();
            lights.Rest();
            Assert.That(pad.Said, Is.EqualTo(new[] { PadLights.Nobodys }), "The game has ended.");
        }

        [Test]
        public void WhileItShakes_NothingIsSaidToIt_AndAfterThatTheLightOnceMore()
        {
            InputSystem.RegisterLayout<LampPad>();
            var pad = InputSystem.AddDevice<LampPad>();
            var lights = new PadLights();
            var seats = new[] { new InputDevice[] { pad } };
            Run(lights, seats, null, 1f);
            pad.Said.Clear();
            Run(lights, seats, player => player == 0, 0.5f);
            Assert.That(pad.Said, Is.Empty, "Two orders at once: one of them would be lost.");
            Run(lights, seats, player => false, 1f);
            Assert.That(pad.Said, Is.Not.Empty.And.All.EqualTo(PadLights.OnALamp(CloakColours.For(0))));
            Assert.That(pad.Said.Count, Is.LessThan(5));
        }

        static void Run(PadLights lights, IReadOnlyList<IReadOnlyList<InputDevice>> seats, System.Func<int, bool> shakes, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                lights.Tick(seats, shakes, Frame);
            }
        }

        [Test]
        public void OnALamp_TheCloaksCanBeToldApart()
        {
            for (int i = 0; i < CloakColours.Count; i++)
            {
                Color lamp = PadLights.OnALamp(CloakColours.At(i));
                Assert.That(Mathf.Max(lamp.r, lamp.g, lamp.b), Is.EqualTo(CloakColours.At(i).maxColorComponent).Within(0.001f), CloakColours.NameOf(i));
                Assert.That(Mathf.Min(lamp.r, lamp.g, lamp.b), Is.GreaterThanOrEqualTo(0f), CloakColours.NameOf(i));
                for (int k = 0; k < i; k++)
                {
                    Color other = PadLights.OnALamp(CloakColours.At(k));
                    float far = Mathf.Abs(lamp.r - other.r) + Mathf.Abs(lamp.g - other.g) + Mathf.Abs(lamp.b - other.b);
                    Assert.That(far, Is.GreaterThan(0.12f), $"{CloakColours.NameOf(i)} and {CloakColours.NameOf(k)}");
                }
            }
        }
    }
}
