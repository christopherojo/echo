using System.Collections.Generic;
using System.Text;

namespace Echo.UI
{
    /// <summary>
    /// Sets words in lines for the handwriting: small letters are written as small capitals, and a line that is too long
    /// breaks at a space.
    /// </summary>
    public static class PenLines
    {
        /// <summary>A small letter against a capital.</summary>
        public const float Small = 0.8f;

        public static float SizeOf(char letter) => char.IsLower(letter) ? Small : 1f;

        /// <summary>Width of a line in cells of a capital.</summary>
        public static float Width(Handwriting hand, string line)
        {
            float width = 0f;
            foreach (char letter in line)
            {
                width += hand.Step(letter) * SizeOf(letter);
            }

            return width;
        }

        /// <param name="most">The widest a line may be, in cells of a capital; 0: as wide as it wants.</param>
        public static void Break(Handwriting hand, string text, float most, List<string> lines)
        {
            lines.Clear();
            foreach (string whole in Plain(text).Split('\n'))
            {
                if (most <= 0f || Width(hand, whole) <= most)
                {
                    lines.Add(whole);
                    continue;
                }

                string line = "";
                foreach (string word in whole.Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(hand, longer) > most)
                    {
                        lines.Add(line);
                        line = word;
                    }
                    else
                    {
                        line = longer;
                    }
                }

                lines.Add(line);
            }
        }

        /// <summary>Without its marks such as bold.</summary>
        static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            if (text.IndexOf('<') < 0 || text.IndexOf('>') < 0)
            {
                return text;
            }

            var plain = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                int end = text[i] == '<' ? text.IndexOf('>', i) : -1;
                if (end > i)
                {
                    i = end;
                }
                else
                {
                    plain.Append(text[i]);
                }
            }

            return plain.ToString();
        }
    }
}
