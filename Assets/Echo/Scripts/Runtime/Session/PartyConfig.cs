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
        public SeparationLimit SeparationLimit = SeparationLimit.Free;

        [Tooltip("Soft: distance (m) where moving apart starts to slow. Hard: the maximum distance.")]
        [Min(1f)] public float SoftSeparationStart = 18f;

        [Tooltip("Soft only: distance (m) where moving apart stops completely.")]
        [Min(1f)] public float SoftSeparationStop = 30f;

        [Header("Joining")]
        [Tooltip("How far to the side of player 1 a joining player appears (m).")]
        [Min(0f)] public float JoinSpawnOffset = 2f;

        [Header("Camera")]
        [Tooltip("Radius each player contributes to camera framing (m).")]
        [Min(0f)] public float CameraFramingRadius = 1.5f;

        [Header("Off-screen bubble")]
        [Tooltip("Gap between an off-screen bubble and the screen edge (pixels at 1080p).")]
        [Min(0f)] public float OffscreenBubbleMargin = 48f;

        [Tooltip("Bubble diameter (pixels at 1080p).")]
        [Min(1f)] public float OffscreenBubbleSize = 56f;

        [Tooltip("Placeholder colour per player, by player index.")]
        public Color[] PlayerColors =
        {
            new Color(0.95f, 0.55f, 0.2f),
            new Color(0.2f, 0.7f, 0.85f),
        };

        public Color ColorFor(int playerIndex)
        {
            return PlayerColors != null && PlayerColors.Length > 0
                ? PlayerColors[playerIndex % PlayerColors.Length]
                : Color.white;
        }
    }
}
