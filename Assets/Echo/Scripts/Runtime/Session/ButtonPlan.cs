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
    /// Which key and which button of a pad does what, as input paths, in two columns. Nothing may stand twice in a column, not even
    /// beside something fixed (<see cref="FixedButton"/>); until that is put right it can't be saved. The mouse and the arrow keys
    /// always do the same.
    /// </summary>
    public sealed class ButtonPlan
    {
        public const int Keys = 0;
        public const int Pad = 1;
        public const int Columns = 2;

        /// <summary>In the order of <see cref="GameButton"/>; walking on a pad is the stick's and the cross's.</summary>
        static readonly string[][] Usual =
        {
            new[] { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d", "<Keyboard>/space", "<Keyboard>/leftShift", "<Keyboard>/l", "<Keyboard>/j", "<Keyboard>/k", "<Keyboard>/e", "<Keyboard>/q" },
            new[] { "", "", "", "", "<Gamepad>/buttonSouth", "<Gamepad>/leftTrigger", "<Gamepad>/buttonEast", "<Gamepad>/buttonWest", "<Gamepad>/buttonNorth", "<Gamepad>/rightShoulder", "<Gamepad>/leftShoulder" },
        };

        readonly string[][] _chosen = new string[Columns][];

        /// <param name="keys">As saved; what is missing or no path is the usual one.</param>
        /// <param name="pad">The same for the pads.</param>
        public ButtonPlan(IReadOnlyList<string> keys = null, IReadOnlyList<string> pad = null)
        {
            _chosen[Keys] = Filled(Keys, keys, "<Keyboard>/");
            _chosen[Pad] = Filled(Pad, pad, "<Gamepad>/");
        }

        static string[] Filled(int column, IReadOnlyList<string> saved, string device)
        {
            var filled = (string[])Usual[column].Clone();
            for (int i = 0; saved != null && i < filled.Length && i < saved.Count; i++)
            {
                bool good = filled[i].Length > 0 && saved[i] != null && saved[i].Length > device.Length && saved[i].StartsWith(device, StringComparison.Ordinal);
                filled[i] = good ? saved[i] : filled[i];
            }

            return filled;
        }

        /// <summary>The path that does this; empty where nothing can be chosen.</summary>
        public string At(int column, GameButton button) => _chosen[column][(int)button];

        public static string UsualAt(int column, GameButton button) => Usual[column][(int)button];

        public static bool CanChoose(int column, GameButton button) => Usual[column][(int)button].Length > 0;

        public void Set(int column, GameButton button, string path)
        {
            if (CanChoose(column, button) && !string.IsNullOrEmpty(path))
            {
                _chosen[column][(int)button] = path;
            }
        }

        /// <summary>The path to listen to instead of <paramref name="usual"/>, or null if that is nobody's to choose.</summary>
        public string Instead(string usual)
        {
            for (int column = 0; column < Columns; column++)
            {
                int at = Array.IndexOf(Usual[column], usual);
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

        /// <summary>The first path that stands twice, or null.</summary>
        public string FirstClash()
        {
            for (int column = 0; column < Columns; column++)
            {
                foreach (GameButton button in Enum.GetValues(typeof(GameButton)))
                {
                    if (Clashes(column, button))
                    {
                        return At(column, button);
                    }
                }
            }

            return null;
        }

        public bool CanSave => FirstClash() == null;

        public bool SameAs(ButtonPlan other) => Enumerable.Range(0, Columns).All(column => _chosen[column].SequenceEqual(other._chosen[column]));

        public string[] ToSave(int column) => (string[])_chosen[column].Clone();

        public ButtonPlan Clone() => new ButtonPlan(_chosen[Keys], _chosen[Pad]);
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

        public IReadOnlyList<string> Paths(int column) => _paths[column];

        public bool Has(int column, string path) => Array.IndexOf(_paths[column], path) >= 0;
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
