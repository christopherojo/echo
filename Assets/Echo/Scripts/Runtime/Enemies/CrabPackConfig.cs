using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>How quay crabs fight together against two players. Against one they don't.</summary>
    [CreateAssetMenu(menuName = "Echo/Crab Pack Config", fileName = "CrabPack")]
    public sealed class CrabPackConfig : ScriptableObject
    {
        [Header("Now each has a player of its own, now both go for one")]
        [Tooltip("Each keeps to its own player for so long (s).")]
        [Min(0.1f)] public float ApartTime = 3f;

        [Tooltip("Then both go for one of them, taking turns whom (s).")]
        [Min(0.1f)] public float PincerTime = 4.5f;

        [Tooltip("One comes from the front. The other scuttles round to their back at this distance (m) ...")]
        [Min(1f)] public float FlankRadius = 3.1f;

        [Tooltip("... this many times faster than a crab walks ...")]
        [Min(1f)] public float FlankHaste = 1.6f;

        [Tooltip("... until it stands this near to straight behind them (degrees) ...")]
        [Range(5f, 90f)] public float FlankWithin = 45f;

        [Tooltip("... or for so long, if they don't let it (s).")]
        [Min(0f)] public float FlankMost = 2.2f;

        [Tooltip("The two blows of a pincer never start closer together than this (s): each can be answered.")]
        [Min(0f)] public float PincerSpacing = 0.5f;

        [Header("One on its back is helped up by the other")]
        [Tooltip("The other notices after this long (s) ...")]
        [Min(0f)] public float HelpAfter = 0.4f;

        [Tooltip("... and runs over, this many times faster than a crab walks ...")]
        [Min(1f)] public float HelpHaste = 1.8f;

        [Tooltip("... and heaves it over from this near (m). Whoever stops it on its way stops the help.")]
        [Min(0.1f)] public float HelpReach = 1.7f;

        [Tooltip("With less than this left on its back it is left to get up by itself (s).")]
        [Min(0f)] public float HelpLeast = 0.8f;

        [Tooltip("After helping they don't do it again for so long (s): the next one that goes over stays there.")]
        [Min(0f)] public float HelpRest = 7f;
    }
}
