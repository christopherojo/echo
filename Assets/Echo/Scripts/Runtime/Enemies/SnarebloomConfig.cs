using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Snarebloom: a stone flower among the paving that shuts round a leg and holds on.</summary>
    [CreateAssetMenu(menuName = "Echo/Snarebloom Config", fileName = "Snarebloom")]
    public sealed class SnarebloomConfig : EnemyConfig
    {
        [Header("Waking")]
        [Tooltip("Somebody on their feet this near its middle wakes it (m).")]
        [Min(0f)] public float WakeRadius = 0.9f;

        [Tooltip("It trembles this long before it snaps (s): time enough to walk over it.")]
        [Min(0f)] public float TrembleTime = 0.6f;

        [Tooltip("The snap from first to last (s). The petals meet a little before its half.")]
        [Min(0.05f)] public float SnapTime = 0.8f;

        [Tooltip("Whoever stands this near its middle when they meet is caught (m), if their feet aren't higher than GrabHeight.")]
        [Min(0f)] public float GrabRadius = 0.72f;
        [Min(0f)] public float GrabHeight = 0.5f;

        [Tooltip("What the bite itself does. It can be parried, and then it has caught nothing.")]
        [Min(0f)] public float SnapDamage = 5f;

        [Tooltip("Shut again, it doesn't stir for this long (s).")]
        [Min(0f)] public float RestTime = 1f;

        [Header("Holding")]
        [Tooltip("At most so long (s).")]
        [Min(0.1f)] public float HoldTime = 5f;

        [Tooltip("What it takes from whoever it holds, each second, and how often (s).")]
        [Min(0f)] public float DrainPerSecond = 5f;
        [Min(0.05f)] public float DrainInterval = 0.4f;

        [Tooltip("So many blows from somebody else cut its prisoner free. One heavy is enough.")]
        [Min(1)] public int BlowsToFree = 2;

        [Tooltip("Its light flares this often (s). A roll or a heavy pressed while it does tears its prisoner loose; at any other time it costs them the next flare.")]
        [Min(0.1f)] public float FlareEvery = 1.2f;

        [Tooltip("How long that lasts (s), and the share of it that is left while a partner is on their feet.")]
        [Min(0f)] public float FlareTime = 0.35f;
        [Range(0f, 1f)] public float FlareShareTogether = 0.5f;

        [Header("Open")]
        [Tooltip("It lies open this long after it was made to let go (s), and this long when it has caught nothing.")]
        [Min(0f)] public float FreedOpenTime = 2.2f;
        [Min(0f)] public float TiredTime = 2f;

        [Tooltip("Lying down again takes this long (s).")]
        [Min(0.05f)] public float CloseTime = 0.7f;
    }
}
