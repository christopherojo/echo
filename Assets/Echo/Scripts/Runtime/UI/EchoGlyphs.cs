using System;
using Echo.Session;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The small drawn pictures the game says things with instead of words, all white so that the one who uses them gives the
    /// colour. Drawn by <c>Art/Blender/Claude/InterfaceKit/glyphs.py</c>, filled in by InterfaceKitBuilder.
    /// </summary>
    public sealed class EchoGlyphs : ScriptableObject
    {
        [Serializable]
        public struct ButtonPicture
        {
            [Tooltip("What the input system calls it.")]
            public string Name;
            public Sprite Picture;
        }

        [Header("What each of them did")]
        public Sprite Deal;
        public Sprite Take;
        public Sprite Mask;
        public Sprite Fall;
        public Sprite Hand;
        public Sprite Hare;

        [Header("Signs")]
        public Sprite Guard;
        public Sprite Shard;
        public Sprite Arrow;
        public Sprite Seal;

        [Header("Buttons")]
        public Sprite PadSouth;
        public Sprite PadWest;
        public Sprite PadNorth;
        public Sprite PadTrigger;
        public Sprite PadShoulder;
        public Sprite KeySpace;
        public Sprite KeyShift;
        public Sprite KeyJ;
        public Sprite KeyK;
        public Sprite KeyE;

        public Sprite PadBumper;
        public Sprite CrossUp;
        public Sprite CrossDown;
        public Sprite CrossLeft;
        public Sprite CrossRight;
        public Sprite KeyQ;
        public Sprite KeyTab;
        [Tooltip("1, 2, 3.")]
        public Sprite[] KeyNumbers = Array.Empty<Sprite>();

        [Tooltip("The four arrow keys together: they always walk, whatever else does.")]
        public Sprite KeysArrows;

        [Tooltip("Every other key and button that can be chosen.")]
        public ButtonPicture[] Pressed = Array.Empty<ButtonPicture>();

        [Tooltip("The buttons of a PlayStation pad. What is missing here looks as on every other pad.")]
        public ButtonPicture[] PlayStation = Array.Empty<ButtonPicture>();

        [Header("What a player carries")]
        public Sprite Flask;
        [Tooltip("What is in the flask, alone, in the same frame.")]
        public Sprite FlaskFull;
        [Tooltip("One for each UpgradeKind, in its order.")]
        public Sprite[] Gains = Array.Empty<Sprite>();

        [Header("Moves, in the order of PlayerAbility")]
        public Sprite[] Moves = Array.Empty<Sprite>();

        [Header("Ornament")]
        public Sprite Petal;
        public Sprite Heart;
        public Sprite Twig;
        public Sprite Rule;
        public Sprite Stroke;
        [Tooltip("A broad dry pull of the brush, to stand several signs on.")]
        public Sprite Board;
        public Sprite Diamond;
        public Sprite Ring;
        [Tooltip("An hourglass: that press came before the sword could take it.")]
        public Sprite TooFast;
        public Sprite Glow;
        public Sprite Blot;
        public Sprite Air;

        public Sprite Blossom;

        [Tooltip("0 to 9 side by side, each in a cell of 64 by 100.")]
        public Texture2D Numerals;

        [Header("Handwriting")]
        public Sprite Title;
        [Tooltip("The same word as a thin line: its echo.")]
        public Sprite TitleEcho;
        public Handwriting Letters = new Handwriting();

        static EchoGlyphs _loaded;

        /// <summary>The key or button that does this now for that player, as they have chosen it (<see cref="OwnButtons"/>): each has their own on a pad, and it looks as on that pad.</summary>
        public Sprite ButtonOf(GameButton button, PadInHand pad, int player = 0) => PictureOf(OwnButtons.Current.At(ButtonPlan.ColumnOf(player, pad), button), pad.Make);

        /// <summary>What says yes on every page: the lowest button of their pad, or the space bar.</summary>
        public Sprite YesOf(PadInHand pad) => pad ? PictureOf("<Gamepad>/buttonSouth", pad.Make) : KeySpace;

        /// <summary>The picture of a key or a button of a pad, by its input path, as it looks on a pad of that make; null if there is none.</summary>
        public Sprite PictureOf(string path, PadMake make)
        {
            const string pad = "<Gamepad>/";
            for (int i = 0; make == PadMake.PlayStation && path.StartsWith(pad, StringComparison.Ordinal) && i < PlayStation.Length; i++)
            {
                string name = PlayStation[i].Name;
                if (PlayStation[i].Picture != null && path.Length == pad.Length + name.Length && path.EndsWith(name, StringComparison.Ordinal))
                {
                    return PlayStation[i].Picture;
                }
            }

            return PictureOf(path);
        }

        /// <summary>The same as it looks on most pads.</summary>
        public Sprite PictureOf(string path)
        {
            switch (path)
            {
                case "<Gamepad>/buttonSouth": return PadSouth;
                case "<Gamepad>/buttonWest": return PadWest;
                case "<Gamepad>/buttonNorth": return PadNorth;
                case "<Gamepad>/leftTrigger": return PadTrigger;
                case "<Gamepad>/rightShoulder": return PadShoulder;
                case "<Gamepad>/leftShoulder": return PadBumper;
                case "<Gamepad>/dpad/up": return CrossUp;
                case "<Gamepad>/dpad/down": return CrossDown;
                case "<Gamepad>/dpad/left": return CrossLeft;
                case "<Gamepad>/dpad/right": return CrossRight;
                case "<Keyboard>/space": return KeySpace;
                case "<Keyboard>/leftShift":
                case "<Keyboard>/rightShift": return KeyShift;
                case "<Keyboard>/tab": return KeyTab;
            }

            string name = ButtonNames.OnTheKey(path);
            switch (name)
            {
                case "j": return KeyJ;
                case "k": return KeyK;
                case "e": return KeyE;
                case "q": return KeyQ;
                case "1":
                case "2":
                case "3": return KeyNumbers.Length == 3 ? KeyNumbers[name[0] - '1'] : null;
            }

            return Array.Find(Pressed, one => one.Name == name).Picture;
        }

        /// <summary>The picture for an upgrade, or null.</summary>
        public Sprite GainOf(Echo.Progression.UpgradeKind kind) => (int)kind < Gains.Length ? Gains[(int)kind] : null;

        /// <summary>Never null: without the asset everything is simply not drawn.</summary>
        public static EchoGlyphs Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<EchoGlyphs>("EchoGlyphs");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<EchoGlyphs>();
                }
            }

            return _loaded;
        }
    }
}
