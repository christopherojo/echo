using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Story
{
    /// <summary>One per stage in <c>Resources/Story</c>, named like its scene, and one for each page of the end (<see cref="Endings"/>), so that only the pictures that are shown are ever loaded.</summary>
    public sealed class StoryPageLink : ScriptableObject
    {
        /// <summary>Stages whose page isn't drawn yet, and pages of the end that aren't. Nothing is told there, rather than another land's page.</summary>
        static readonly string[] Untold = { };

        public StoryPageConfig Config;

        public static IReadOnlyList<string> NotDrawnYet => Untold;

        /// <summary>Whether something is told before that stage, or on that page of the end, or is still to be drawn.</summary>
        public static bool IsTold(string page) => Array.IndexOf(Untold, page) < 0;

        public static ResourceRequest LoadAsync(string page) => Resources.LoadAsync<StoryPageLink>($"Story/{page}");
    }
}
