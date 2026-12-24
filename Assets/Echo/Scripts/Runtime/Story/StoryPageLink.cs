using UnityEngine;

namespace Echo.Story
{
    /// <summary>One per stage in <c>Resources/Story</c>, named like its scene, so that only that stage's pictures are ever loaded.</summary>
    public sealed class StoryPageLink : ScriptableObject
    {
        public StoryPageConfig Config;

        public static ResourceRequest LoadAsync(string scene) => Resources.LoadAsync<StoryPageLink>($"Story/{scene}");
    }
}
