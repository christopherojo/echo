using UnityEngine;

namespace Echo.Session
{
    /// <summary>How co-op players are kept together on the shared camera. Under evaluation in playtests.</summary>
    public enum SeparationLimit
    {
        /// <summary>No limit. Players can leave the camera view; an edge bubble shows where they are.</summary>
        Free,

        /// <summary>Moving apart gets progressively harder past <see cref="PartyConfig.SoftSeparationStart"/>.</summary>
        Soft,

        /// <summary>Moving apart stops dead at <see cref="PartyConfig.SoftSeparationStart"/>.</summary>
        Hard,
    }

    /// <summary>Tuning for local co-op: separation, join placement, camera framing and player colours.</summary>
    [CreateAssetMenu(menuName = "Echo/Party Config", fileName = "PartyConfig")]
    public sealed class PartyConfig : ScriptableObject
    {
        [Header("Separation")]
        [Tooltip("Free: players move anywhere (off-screen bubble). Soft: increasing drag past the start distance. Hard: wall at the start distance.")]
        public SeparationLimit SeparationLimit = SeparationLimit.Soft;

        [Tooltip("Soft: distance (m) where moving apart starts to slow. Hard: the maximum distance.")]
        [Min(1f)] public float SoftSeparationStart = 18f;

        [Tooltip("Soft only: distance (m) where moving apart stops completely.")]
        [Min(1f)] public float SoftSeparationStop = 28f;

        [Tooltip("With three or four players it starts here already (m): of four somebody is far away much more often than of two. How far apart they can get stays the same, some levers need it.")]
        [Min(1f)] public float SoftSeparationStartMany = 14f;

        [Header("Joining")]
        [Tooltip("How far to the side of player 1 a joining player appears (m).")]
        [Min(0f)] public float JoinSpawnOffset = 2f;

        [Header("Camera")]
        [Tooltip("Closest the shared camera gets to the players, e.g. when solo (m along the view direction).")]
        [Min(1f)] public float CameraClosestDistance = 16f;

        [Tooltip("Farthest the shared camera pulls back to keep every player in frame (m).")]
        [Min(1f)] public float CameraFarthestDistance = 38f;

        [Tooltip("With three or four players the closest distance is this much further, so that a knot of them leaves room to see what comes at it (m).")]
        [Min(0f)] public float CameraFurtherForMany = 3f;

        [Tooltip("How much of the screen the players' bounding box should fill (1 = whole screen).")]
        [Range(0.1f, 1.5f)] public float CameraFramingSize = 0.75f;

        [Tooltip("Radius each player contributes to camera framing (m).")]
        [Min(0f)] public float CameraFramingRadius = 1.5f;

        [Tooltip("Somebody who is down this far from everyone who still stands is left out of the picture (m).")]
        [Min(1f)] public float FallenOutOfFrameFrom = 24f;

        [Tooltip("How far the hardest impact shakes the camera (m). 0 turns shaking off.")]
        [Min(0f)] public float CameraShakeDistance = 0.35f;

        [Tooltip("How long the hardest shake takes to die away (s).")]
        [Min(0.01f)] public float CameraShakeTime = 0.45f;

        [Header("Off-screen bubble")]
        [Tooltip("Gap between an off-screen bubble and the screen edge (pixels at 1080p).")]
        [Min(0f)] public float OffscreenBubbleMargin = 48f;

        [Tooltip("Bubble diameter (pixels at 1080p).")]
        [Min(1f)] public float OffscreenBubbleSize = 56f;

        /// <summary>Where moving apart starts to slow with so many players (m).</summary>
        public float SlowsFrom(int players) => players > 2 ? Mathf.Min(SoftSeparationStart, SoftSeparationStartMany) : SoftSeparationStart;

        /// <summary>The colour that player chose in the settings.</summary>
        public Color ColorFor(int playerIndex) => CloakColours.For(playerIndex);
    }
}
