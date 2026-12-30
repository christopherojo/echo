using System;
using System.Collections.Generic;
using System.Linq;

namespace Echo.Story
{
    /// <summary>What grows at the names in the second half of the credits.</summary>
    public enum Growth
    {
        None,
        Plants,
        Houses,
    }

    /// <summary>What comes after the last choice, in its order.</summary>
    public enum EndPart
    {
        /// <summary>The ending's own pages.</summary>
        Pages,

        /// <summary>The credits. After an ending that seems to be a bad one they stop where the shoot breaks through them, and what is told then is told in their middle.</summary>
        Credits,

        /// <summary>What each did in the last stage.</summary>
        Comparison,

        /// <summary>And on the whole journey.</summary>
        Journey,

        /// <summary>In the dark two eyes light up: it begins again.</summary>
        Eyes,
    }

    /// <summary>One way the journey ends.</summary>
    public sealed class Ending
    {
        static readonly EndPart[] AtOnce = { EndPart.Pages, EndPart.Credits, EndPart.Comparison, EndPart.Journey };
        static readonly EndPart[] AtLast = { EndPart.Pages, EndPart.Comparison, EndPart.Journey, EndPart.Credits };

        /// <param name="then">Told in the middle of the credits, once the shoot has broken through; null: the credits are what they always are, after the numbers.</param>
        public Ending(string page, string title, string then = null, string thenTitle = null, Growth grows = Growth.None, bool eyes = false)
        {
            Page = page;
            Title = title;
            Then = then;
            ThenTitle = thenTitle;
            Grows = grows;
            Order = (then != null ? AtOnce : AtLast).Concat(eyes ? new[] { EndPart.Eyes } : Array.Empty<EndPart>()).ToArray();
        }

        /// <summary>The story page that tells it, as in <c>Resources/Story</c>.</summary>
        public string Page { get; }

        /// <summary>As it is called in the list of the comics.</summary>
        public string Title { get; }

        /// <summary>The page in the middle of the credits, or null. If it isn't drawn yet it is left out, and the shoot is not.</summary>
        public string Then { get; }

        public string ThenTitle { get; }
        public Growth Grows { get; }
        public IReadOnlyList<EndPart> Order { get; }

        /// <summary>The page ends in black, and in this black the credits begin.</summary>
        public bool EndsInBlack => Then != null;
    }

    /// <summary>
    /// The endings, one line for each: its page, what is told in the middle of the credits, and what grows there. Whoever adds one writes it here
    /// and nowhere else.
    /// </summary>
    public static class Endings
    {
        public const string HoldOn = "EndHoldOn", LetGo = "EndLetGo", Forest = "EndForest", Stone = "EndStone", Town = "EndTown";

        /// <summary>In the order of the list of the comics.</summary>
        public static readonly IReadOnlyList<Ending> All = new[]
        {
            new Ending(HoldOn, "Holding On", eyes: true),
            new Ending(LetGo, "Letting Go", Forest, "Under the Roots", Growth.Plants),
            new Ending(Stone, "A Hundred Years", Town, "The Town", Growth.Houses),
        };

        /// <summary>What comes after the last stage if nobody says how it ended.</summary>
        static readonly Ending Unknown = new Ending(null, null);

        /// <summary>Never null.</summary>
        public static Ending Of(string page) => All.FirstOrDefault(ending => ending.Page == page) ?? Unknown;
    }
}
