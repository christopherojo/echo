using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>Whoever plays on a PlayStation pad steps in with it, sees its buttons, and chooses among them, whatever the others hold.</summary>
    public class PlayStationPadTests : PartyHands
    {
        string _save;
        GameSettings _before;

        static TitleMenu Title => Object.FindAnyObjectByType<TitleMenu>();
        static StartPage Page => Object.FindAnyObjectByType<StartPage>();
        static readonly PadInHand Own = new PadInHand(true, PadMake.PlayStation), Usual = new PadInHand(true, PadMake.Usual);

        static Sprite Picture(string button) => EchoGlyphs.Load().PictureOf($"<Gamepad>/{button}", PadMake.PlayStation);

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-playstation-test-{Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.ResetCache();
            _before = SettingsService.Current.Clone();
            SettingsService.Set(new GameSettings());
        }

        public override void TearDown()
        {
            PadLostPage.Enabled = false;
            GamePause.Resume();
            JourneyProgression.Clear();
            SettingsService.Set(_before);
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        /// <summary>One button, on one pad or on two at the very same moment.</summary>
        IEnumerator Tap(Func<Gamepad, ButtonControl> which, params Gamepad[] pads)
        {
            foreach (Gamepad pad in pads)
            {
                Press(which(pad));
            }

            yield return null;
            yield return null;
            foreach (Gamepad pad in pads.Where(pad => pad.added))
            {
                Release(which(pad));
            }

            yield return null;
            yield return null;
        }

        /// <summary>The name has gone up to its place, and the title listens.</summary>
        static IEnumerator OnTheTitle()
        {
            for (float end = Time.realtimeSinceStartup + 5f; Page != null && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Assert.That(Page, Is.Null);
        }

        /// <summary>Which of the drawings in the sentence beside the masks come up in the next few seconds.</summary>
        static IEnumerator Drawings(Action<string> seen)
        {
            Transform sentence = GameObject.Find("Sentence").transform;
            for (float end = Time.realtimeSinceStartup + 3f * TitlePair.TurnTime + 0.5f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                foreach (string name in new[] { "Start", "Options", "Key" })
                {
                    Transform drawing = sentence.Find(name);
                    float alpha = drawing.TryGetComponent(out CanvasGroup group) ? group.alpha : drawing.GetComponent<Image>().color.a;
                    if (alpha > 0.5f)
                    {
                        seen(name);
                    }
                }
            }
        }

        // ---- The title ---------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator OnTheFirstPage_TheCrossBegins_AndTheOptionsButtonStepsIn()
        {
            StartPage.IsOver = false;
            yield return Load(SceneNames.MainMenu);
            var usual = InputSystem.GetDevice<Gamepad>();
            var own = InputSystem.AddDevice<DualShockGamepad>();
            Image Yes() => Page.GetComponentsInChildren<Image>(true).First(image => image.name == "A");
            yield return Tap(pad => pad.dpad.down, usual);
            Assert.That(Yes().sprite, Is.SameAs(EchoGlyphs.Load().PadSouth));
            yield return Tap(pad => pad.dpad.down, own);
            Assert.That(Yes().sprite, Is.SameAs(Picture("buttonSouth")), "The page is for everybody: the pad that was used last.");

            yield return Tap(pad => pad.buttonSouth, own);
            yield return OnTheTitle();
            Assert.That(PartyHandoff.Began, Is.SameAs(own));
            var seen = new HashSet<string>();
            yield return Drawings(name => seen.Add(name));
            Assert.That(seen, Is.EquivalentTo(new[] { "Start", "Key" }), "Who may still step in has the other pad or the keyboard.");

            var second = InputSystem.AddDevice<DualShockGamepad>();
            seen.Clear();
            yield return Drawings(name => seen.Add(name));
            Assert.That(seen, Is.EquivalentTo(new[] { "Start", "Options", "Key" }), "All three take turns.");

            yield return Hold(second, GamepadButton.Start, () => Title.Pair.Count == 2);
            Assert.That(Title.Pair.Count, Is.EqualTo(2));
            Assert.That(Title.Pair.Seats[0], Has.Member(own));
            Assert.That(Title.Pair.Seats[1], Is.EquivalentTo(new InputDevice[] { second }));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OnePadThatIsThereTwice_BeginsAsItself_AndTheOtherOneIsSentAway()
        {
            StartPage.IsOver = false;
            yield return Load(SceneNames.MainMenu);
            // The one that a program has made of it is found first.
            var made = InputSystem.AddDevice<XInputController>();
            var own = InputSystem.AddDevice<DualShockGamepad>();
            yield return Tap(pad => pad.buttonSouth, made, own);
            Assert.That(PartyHandoff.Began, Is.SameAs(own));
            yield return OnTheTitle();
            for (int i = 0; i < 10 && made.added; i++)
            {
                yield return Tap(pad => i % 2 == 0 ? pad.dpad.down : pad.dpad.up, made, own);
            }

            Assert.That(made.added, Is.False);
            Assert.That(own.added, Is.True);
            Assert.That(Title.Pair.Count, Is.EqualTo(1));
            Assert.That(Title.Pair.Seats[0], Has.Member(own).And.No.Member(made));
        }

        // ---- In a stage --------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator SideBySide_EachSeesTheButtonsOfTheirOwnPad()
        {
            yield return LoadFor(SceneNames.Arena, 2);
            var own = InputSystem.AddDevice<DualShockGamepad>();
            yield return Hold(own, GamepadButton.Start, () => Party.Players.Count == 3);
            Assert.That(Party.Players.Count, Is.EqualTo(3), "Joined with Options held.");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That((bool)HudCorner.InHand(One.InputSource), Is.False);
            Assert.That(HudCorner.InHand(Two.InputSource), Is.EqualTo(Usual));
            Assert.That(HudCorner.InHand(Player(2).InputSource), Is.EqualTo(Own));

            EchoGlyphs glyphs = EchoGlyphs.Load();
            Sprite Drink(int player) => GameObject.Find($"Health Bar P{player + 1}").transform.Find("Drink").GetComponent<Image>().sprite;
            Assert.That(Drink(0), Is.SameAs(glyphs.ButtonOf(GameButton.Heal, default)));
            Assert.That(Drink(1), Is.SameAs(glyphs.ButtonOf(GameButton.Heal, Usual, 1)));
            Assert.That(Drink(2), Is.SameAs(glyphs.ButtonOf(GameButton.Heal, Own, 2)).And.Not.SameAs(Drink(1)));

            PlaceSign sign = PlaceSign.Create(Party.transform, "Sign For The Test");
            foreach ((int player, Sprite jump) in new[] { (1, glyphs.PadSouth), (2, Picture("buttonSouth")), (1, glyphs.PadSouth) })
            {
                sign.PadOf = player;
                sign.Show(SignAct.Jump, Player(player).transform.position, false, HudCorner.InHand(Player(player).InputSource));
                yield return null;
                Assert.That(sign.GetComponentsInChildren<Image>(true).First(image => image.name == "Button" && image.enabled).sprite, Is.SameAs(jump), $"Player {player + 1}");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheButtonsPage_NamesAndDrawsTheirs_AndTheyChooseAmongThem()
        {
            yield return Load(SceneNames.Arena);
            var own = InputSystem.AddDevice<DualShockGamepad>();
            yield return Hold(own, GamepadButton.Start, () => Party.Players.Count == 2);
            Assert.That(Two.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { own }));
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Open();
            ((Button)pause.Stack.Current.Find(ControlsPanel.Name)).onClick.Invoke();
            yield return new WaitForSecondsRealtime(MenuPair.Settle + 0.1f);
            var page = pause.Stack.Current.Root.GetComponent<ButtonsPage>();
            int side = page.SideOf(1);
            Assert.That(page.MakeAt(side), Is.EqualTo(PadMake.PlayStation));
            Assert.That(page.GetComponentsInChildren<Text>().Select(text => text.text), Has.Member("Hold Options").And.No.Member("Hold Start"));

            for (int i = 0; i < 4; i++)
            {
                yield return Tap(pad => pad.dpad.down, own);
            }

            var row = (ButtonRow)pause.Stack.At(1);
            Assert.That(row.Button, Is.EqualTo(GameButton.Jump));
            Transform cell = row.transform.Find(side == ButtonSides.Left ? "Left" : "Right");
            Assert.That(cell.Find("Name").GetComponent<Text>().text, Is.EqualTo("Cross"));
            Assert.That(cell.Find("Picture").GetComponent<Image>().sprite, Is.SameAs(Picture("buttonSouth")));

            yield return Tap(pad => pad.buttonSouth, own);
            Assert.That(page.IsListeningTo(1), Is.True);
            yield return Tap(pad => pad.rightStickButton, own);
            Assert.That(page.IsListening, Is.False);
            Assert.That(page.Draft.At(ButtonPlan.SecondPad, GameButton.Jump), Is.EqualTo("<Gamepad>/rightStickPress"), "It is kept as for every other pad.");
            Assert.That(cell.Find("Name").GetComponent<Text>().text, Is.EqualTo("R3"));
            Assert.That(cell.Find("Picture").GetComponent<Image>().sprite, Is.SameAs(Picture("rightStickPress")));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator APlayStationPadPulledOut_IsAskedForWithItsOwnButton()
        {
            yield return Load(SceneNames.Arena);
            var own = InputSystem.AddDevice<DualShockGamepad>();
            yield return Hold(own, GamepadButton.Start, () => Party.Players.Count == 2);
            yield return null;
            PadLostPage.Enabled = true;
            InputSystem.RemoveDevice(own);
            yield return null;
            yield return null;
            Assert.That(Party.PadLostBy, Is.EqualTo(1));
            Assert.That(Party.GetComponent<PadLostPage>().IsOpen, Is.True);
            Assert.That(GameObject.Find("Pad Lost").GetComponentsInChildren<Image>().Where(image => image.name == "Button").Select(image => image.sprite), Has.Member(Picture("buttonSouth")));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator InAStage_TheSecondOfTwoThatAreOneGoes_AndNobodyHasLostAPad()
        {
            yield return Load(SceneNames.Arena);
            PadLostPage.Enabled = true;
            var own = InputSystem.AddDevice<DualShockGamepad>();
            var made = InputSystem.AddDevice<XInputController>();
            var ways = new Func<Gamepad, ButtonControl>[] { pad => pad.dpad.left, pad => pad.dpad.right, pad => pad.dpad.up };
            for (int i = 0; i < 12 && made.added; i++)
            {
                yield return Tap(ways[i % ways.Length], own, made);
            }

            Assert.That(made.added, Is.False);
            yield return null;
            Assert.That(Party.PadLostBy, Is.EqualTo(-1));
            Assert.That(Party.GetComponent<PadLostPage>().IsOpen, Is.False);
            Assert.That(One.InputSource.Devices, Has.Member(own).And.No.Member(made));

            yield return Hold(own, GamepadButton.Start, () => Party.Players.Count == 2);
            Assert.That(Two.InputSource.Devices, Is.EquivalentTo(new InputDevice[] { own }), "Whoever steps in with it now moves only themself.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AnXboxAndAPlayStationPad_InTwoPeoplesHands_BothStay()
        {
            yield return Load(SceneNames.Arena);
            var own = InputSystem.AddDevice<DualShockGamepad>();
            var other = InputSystem.AddDevice<XInputController>();
            var ways = new Func<Gamepad, ButtonControl>[] { pad => pad.dpad.left, pad => pad.dpad.right, pad => pad.dpad.up };
            for (int i = 0; i < 12; i++)
            {
                yield return Tap(ways[i % ways.Length], own);
                yield return Tap(ways[i % ways.Length], other);
            }

            Assert.That(own.added && other.added, Is.True);
        }
    }
}
