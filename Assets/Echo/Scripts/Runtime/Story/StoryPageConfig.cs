using System;
using Echo.Session;
using UnityEngine;

namespace Echo.Story
{
    /// <summary>
    /// The story told before a stage, as comic pages without a word: panels that come one after another, each of layers that
    /// move against each other. Written by StoryPageBuilder from <c>Art/Blender/Claude/StoryPages/&lt;Stage&gt;/page.json</c>.
    /// </summary>
    public sealed class StoryPageConfig : ScriptableObject
    {
        /// <summary>How a panel comes: from a side, softly, at once with a flash, or wiped open with the brush.</summary>
        public enum Enter
        {
            Left,
            Right,
            Up,
            Down,
            Fade,
            Cut,
            Ink,
        }

        [Serializable]
        public sealed class Page
        {
            public Panel[] Panels = Array.Empty<Panel>();
        }

        [Serializable]
        public sealed class Panel
        {
            public string Name;

            [Tooltip("Its corners on the page (0-1 from the bottom left), counter-clockwise, convex.")]
            public Vector2[] Shape = Array.Empty<Vector2>();

            public Enter Enter;

            [Tooltip("The layers move for so long (s), then the next panel comes.")]
            [Min(0.1f)] public float Seconds = 3f;

            [Tooltip("Thickness of the drawn border, share of the page's height. 0: the picture bleeds off.")]
            [Min(0f)] public float Ink = 0.007f;

            [Range(0f, 1f)] public float Shake;

            [Tooltip("It asks: once it has played the page waits until somebody presses, however fast it is read.")]
            public bool Asks;

            [Tooltip("Played as it comes (optional).")]
            public AudioClip Sound;

            public Layer[] Layers = Array.Empty<Layer>();

            /// <summary>How many players it is drawn for: as many as its layers speak of. One who is there whoever is left stands for any of them.</summary>
            public int Figures
            {
                get
                {
                    int most = 1;
                    foreach (Layer layer in Layers)
                    {
                        most = Math.Max(most, layer.Only != 0 ? Math.Max(StoryCast.Usual, layer.Dye) : layer.Dye);
                        for (int asks = layer.Needs | layer.Lacks, figure = 1; asks != 0; asks >>= 1, figure++)
                        {
                            most = Math.Max(most, figure);
                        }
                    }

                    return most;
                }
            }
        }

        [Serializable]
        public sealed class Layer
        {
            public Texture2D Picture;

            [Tooltip("Shift (shares of the panel's box) and size (1 just covers the box), at the start.")]
            public Vector3 From = new Vector3(0f, 0f, 1f);

            public Vector3 To = new Vector3(0f, 0f, 1f);

            [Tooltip("Light on top of what is behind it, not paint.")]
            public bool Adds;

            [Tooltip("How visible it is at the start and at the end.")]
            public Vector2 Alpha = Vector2.one;

            [Tooltip("When it comes: from the first to the second share of the panel's seconds. Both 0: it is there from the start.")]
            public Vector2 When;

            [Tooltip("It is drawn along the panel's longer side as it comes, as with a brush, instead of fading in.")]
            public bool Drawn;

            [Tooltip("A cloak or a light in a player's own colour: 1 the first player's, 2 the second's, and so on. 0: painted as it is.")]
            [Range(0, PlayerDeviceRoster.MaxPlayers)] public int Dye;

            [Tooltip("In a picture of two, who has to be left for it. 0 nobody, 1 the first player, 2 the second, 3 both, 4 the first alone, 5 the second alone.")]
            [Range(0, 5)] public int Only;

            [Tooltip("In a picture of more than two, who has to be left for it, and who has to be gone. The sum of them: 1 the first player, 2 the second, 4 the third, 8 the fourth. 0: whoever.")]
            [Range(0, 15)] public int Needs, Lacks;

            /// <summary>Whether it belongs in the picture, by who of the two is left.</summary>
            public bool IsFor(bool first, bool second) => IsFor((first ? 1 : 0) + (second ? 2 : 0));

            /// <summary>Whether it belongs in the picture.</summary>
            /// <param name="there">The figures that are there, as a sum like <see cref="Needs"/>.</param>
            public bool IsFor(int there) => (there & Needs) == Needs && (there & Lacks) == 0 && IsForTwo((there & 1) != 0, (there & 2) != 0);

            bool IsForTwo(bool first, bool second)
            {
                switch (Only)
                {
                    case 1: return first;
                    case 2: return second;
                    case 3: return first && second;
                    case 4: return first && !second;
                    case 5: return second && !first;
                    default: return true;
                }
            }

            /// <summary>How far it has come, 0-1.</summary>
            /// <param name="share">Part of the panel's seconds that has passed.</param>
            public float Come(float share)
            {
                if (When.y <= 0f || share >= When.y)
                {
                    return 1f;
                }

                return share <= When.x ? 0f : (share - When.x) / (When.y - When.x);
            }
        }

        public Color Paper = new Color(0.078f, 0.063f, 0.133f);

        public Page[] Pages = Array.Empty<Page>();

        [Tooltip("Draws layers and ink (Echo/UI/Story).")]
        public Material Material;

        [Header("Pace")]
        [Tooltip("A full page stands so long before it is turned (s). The last one stays.")]
        [Min(0f)] public float Stand = 0.9f;

        [Tooltip("Turning a page (s).")]
        [Min(0f)] public float Turn = 0.4f;

        [Tooltip("A button held so long leaves the story for good (s).")]
        [Min(0.1f)] public float SkipHold = 0.6f;

        [Tooltip("A panel that asks goes on by itself after so long without a press (s), so that nobody is stuck.")]
        [Min(1f)] public float Patience = 15f;
    }
}
