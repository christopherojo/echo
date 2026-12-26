using System;
using System.Collections.Generic;
using System.Linq;

namespace Echo.Session
{
    /// <summary>What the players can put on a key or a button of their own.</summary>
    public enum GameButton
    {
        Up,
        Left,
        Down,
        Right,
        Jump,
        Dodge,
        Parry,
        Attack,
        HeavyAttack,
        Echo,
        Heal,
    }

    /// <summary>
    /// Which key and which button of a pad does what, as input paths, in three columns: the keyboard, of which there is one, and a
    /// set for each player's pad. Whose devices are whose never stands here; a player's pad column is theirs whatever pad they
    /// hold (<see cref="ColumnOf"/>). Nothing may stand twice in a column, not even beside something fixed
    /// (<see cref="FixedButton"/>); until that is put right it can't be saved. The mouse and the arrow keys always do the same.
    /// </summary>
    public sealed class ButtonPlan
    {
        public const int Keys = 0;

        /// <summary>The first player's pad, and that of whoever plays alone.</summary>
        public const int Pad = 1;

        /// <summary>The second player's pad.</summary>
        public const int SecondPad = 2;
        public const int Columns = 3;

        /// <summary>For the keys and for the pads, in the order of <see cref="GameButton"/>; walking on a pad is the stick's and the cross's.</summary>
        static readonly string[][] Usual =
        {
            new[] { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d", "<Keyboard>/space", "<Keyboard>/leftShift", "<Keyboard>/l", "<Keyboard>/j", "<Keyboard>/k", "<Keyboard>/e", "<Keyboard>/q" },
            new[] { "", "", "", "", "<Gamepad>/buttonSouth", "<Gamepad>/leftTrigger", "<Gamepad>/buttonEast", "<Gamepad>/buttonWest", "<Gamepad>/buttonNorth", "<Gamepad>/rightShoulder", "<Gamepad>/leftShoulder" },
        };

        readonly string[][] _chosen = new string[Columns][];

        /// <param name="keys">As saved; what is missing or no path is the usual one.</param>
        /// <param name="pad">The same for the first pad.</param>
        /// <param name="secondPad">The same for the second one. Nothing at all: as the first, for both once shared one set.</param>
        public ButtonPlan(IReadOnlyList<string> keys = null, IReadOnlyList<string> pad = null, IReadOnlyList<string> secondPad = null)
        {
            _chosen[Keys] = Filled(Keys, keys, "<Keyboard>/");
            _chosen[Pad] = Filled(Pad, pad, "<Gamepad>/");
            _chosen[SecondPad] = secondPad == null || secondPad.Count == 0 ? (string[])_chosen[Pad].Clone() : Filled(SecondPad, secondPad, "<Gamepad>/");
        }

        public static bool IsPad(int column) => column != Keys;

        /// <summary>Where that player's own buttons stand, on a pad or on the keys.</summary>
        public static int ColumnOf(int player, bool pad) => !pad ? Keys : player % 2 == 0 ? Pad : SecondPad;

        static string[] UsualOf(int column) => Usual[IsPad(column) ? Pad : Keys];

        static string[] Filled(int column, IReadOnlyList<string> saved, string device)
        {
            var filled = (string[])UsualOf(column).Clone();
            for (int i = 0; saved != null && i < filled.Length && i < saved.Count; i++)
            {
                bool good = filled[i].Length > 0 && saved[i] != null && saved[i].Length > device.Length && saved[i].StartsWith(device, StringComparison.Ordinal);
                filled[i] = good ? saved[i] : filled[i];
            }

            return filled;
        }

        /// <summary>The path that does this; empty where nothing can be chosen.</summary>
        public string At(int column, GameButton button) => _chosen[column][(int)button];

        public static string UsualAt(int column, GameButton button) => UsualOf(column)[(int)button];

        public static bool CanChoose(int column, GameButton button) => UsualAt(column, button).Length > 0;

        public void Set(int column, GameButton button, string path)
        {
            if (CanChoose(column, button) && !string.IsNullOrEmpty(path))
            {
                _chosen[column][(int)button] = path;
            }
        }

        /// <summary>This one column becomes as it is there; the others stay.</summary>
        public void Take(ButtonPlan from, int column) => _chosen[column] = from.ToSave(column);

        /// <summary>The path to listen to for that player instead of <paramref name="usual"/>, or null if that is nobody's to choose.</summary>
        public string Instead(string usual, int player = 0)
        {
            foreach (int column in new[] { Keys, ColumnOf(player, pad: true) })
            {
                int at = Array.IndexOf(UsualOf(column), usual);
                if (at >= 0 && usual.Length > 0)
                {
                    return _chosen[column][at];
                }
            }

            return null;
        }

        /// <summary>Something else in this column has the same.</summary>
        public bool Clashes(int column, GameButton button)
        {
            string path = At(column, button);
            return path.Length > 0 && (_chosen[column].Count(one => one == path) > 1 || FixedButton.All.Any(one => one.Has(column, path)));
        }

        /// <summary>Somebody has put something of theirs on what is always this.</summary>
        public bool Clashes(int column, FixedButton button) => _chosen[column].Any(path => path.Length > 0 && button.Has(column, path));

        /// <summary>The first path that stands twice in this column, or null.</summary>
        public string FirstClash(int column)
        {
            foreach (GameButton button in Enum.GetValues(typeof(GameButton)))
            {
                if (Clashes(column, button))
                {
                    return At(column, button);
                }
            }

            return null;
        }

        /// <summary>The first path that stands twice in any of them, or null.</summary>
        public string FirstClash() => Enumerable.Range(0, Columns).Select(FirstClash).FirstOrDefault(path => path != null);

        public bool CanSave => FirstClash() == null;

        /// <summary>A column in which something stands twice becomes the usual one; the others stay.</summary>
        public ButtonPlan PutRight()
        {
            var usual = new ButtonPlan();
            for (int column = 0; column < Columns; column++)
            {
                if (FirstClash(column) != null)
                {
                    Take(usual, column);
                }
            }

            return this;
        }

        public bool SameAs(ButtonPlan other, int column) => _chosen[column].SequenceEqual(other._chosen[column]);

        public bool SameAs(ButtonPlan other) => Enumerable.Range(0, Columns).All(column => SameAs(other, column));

        public string[] ToSave(int column) => (string[])_chosen[column].Clone();

        public ButtonPlan Clone() => new ButtonPlan(_chosen[Keys], _chosen[Pad], _chosen[SecondPad]);
    }

    /// <summary>What always stays where it is, so that nobody can lock themself out of a menu.</summary>
    public sealed class FixedButton
    {
        public static readonly IReadOnlyList<FixedButton> All = new[]
        {
            new FixedButton("Move", new[] { "upArrow", "leftArrow", "downArrow", "rightArrow" }, new[] { "dpad/up", "dpad/left", "dpad/down", "dpad/right" }),
            new FixedButton("Upgrades", new[] { "tab", "1", "2", "3" }, new[] { "dpad/down" }),
            new FixedButton("Stage stats", new[] { "i" }, new[] { "leftStickPress" }),
            new FixedButton("Pause", new[] { "escape" }, new[] { "start" }),
            new FixedButton("Second player joins", new[] { "enter" }, new[] { "start" }),
            new FixedButton("Second player leaves", new[] { "backspace" }, new[] { "select" }),
        };

        readonly string[][] _paths;

        FixedButton(string name, string[] keys, string[] pad)
        {
            Name = name;
            _paths = new[] { keys.Select(one => $"<Keyboard>/{one}").ToArray(), pad.Select(one => $"<Gamepad>/{one}").ToArray() };
        }

        public string Name { get; }

        public IReadOnlyList<string> Paths(int column) => _paths[ButtonPlan.IsPad(column) ? 1 : 0];

        public bool Has(int column, string path) => Paths(column).Contains(path);
    }

    /// <summary>The plan that counts now, as the settings say. Each player's own copy of the actions follows it (<see cref="PlayerInputSource"/>).</summary>
    public static class OwnButtons
    {
        public static ButtonPlan Current { get; private set; } = new ButtonPlan();

        public static event Action Changed;

        public static void Set(ButtonPlan plan)
        {
            if (!plan.SameAs(Current))
            {
                Current = plan.Clone();
                Changed?.Invoke();
            }
        }
    }
}
