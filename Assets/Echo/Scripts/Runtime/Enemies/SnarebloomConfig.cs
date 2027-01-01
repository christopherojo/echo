using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The Snarebloom: a stone flower among the paving that shuts round a leg and holds on, and digs itself in to lie in wait elsewhere.</summary>
    [CreateAssetMenu(menuName = "Echo/Snarebloom Config", fileName = "Snarebloom")]
    public sealed class SnarebloomConfig : EnemyConfig
    {
        [Header("Waking")]
        [Tooltip("Somebody on their feet this near its middle wakes it (m).")]
        [Min(0f)] public float WakeRadius = 0.9f;

        [Tooltip("From this far it feels whoever is about to run over it, and begins so that they are there when it snaps (m).")]
        [Min(0f)] public float SenseRadius = 3.6f;

        [Tooltip("Whoever has just landed is left alone for this long (s), and whoever has just been freed from one for the second.")]
        [Min(0f)] public float LandingGrace = 0.35f;
        [Min(0f)] public float FreedGrace = 2f;

        [Tooltip("It lifts and trembles this long before it snaps (s), against two and against one: that is the moment to jump, roll, parry or stop.")]
        [Min(0f)] public float TrembleTime = 0.26f;
        [Min(0f)] public float TrembleTimeAlone = 0.32f;

        [Tooltip("The snap from first to last (s). The petals meet a little before its half.")]
        [Min(0.05f)] public float SnapTime = 0.5f;

        [Tooltip("Whoever stands this near its middle when they meet is caught (m), if their feet aren't higher than GrabHeight.")]
        [Min(0f)] public float GrabRadius = 0.8f;
        [Min(0f)] public float GrabHeight = 0.5f;

        [Tooltip("What the bite itself does. It can be parried, and then it has caught nothing.")]
        [Min(0f)] public float SnapDamage = 5f;

        [Tooltip("Shut again, it doesn't stir for this long (s).")]
        [Min(0f)] public float RestTime = 0.6f;

        [Header("Holding")]
        [Tooltip("At most so long (s).")]
        [Min(0.1f)] public float HoldTime = 5f;

        [Tooltip("What it takes from whoever it holds, each second, and how often (s).")]
        [Min(0f)] public float DrainPerSecond = 5f;
        [Min(0.05f)] public float DrainInterval = 0.4f;

        [Tooltip("So many blows from somebody else cut its prisoner free. One heavy is enough.")]
        [Min(1)] public int BlowsToFree = 2;

        [Tooltip("Its light flares yellow this often (s). A roll or a heavy pressed while it does tears its prisoner loose; at any other time it costs them the next flare.")]
        [Min(0.1f)] public float FlareEvery = 1.2f;

        [Tooltip("How long that lasts (s), and the share of it that is left while a partner is on their feet.")]
        [Min(0f)] public float FlareTime = 0.35f;
        [Range(0f, 1f)] public float FlareShareTogether = 0.5f;

        [Header("Open")]
        [Tooltip("It lies open this long after it was made to let go (s), and this long when it has caught nothing.")]
        [Min(0f)] public float FreedOpenTime = 2.2f;
        [Min(0f)] public float TiredTime = 1.2f;

        [Tooltip("And this long when a plunging smash has burst it open (s).")]
        [Min(0f)] public float BurstOpenTime = 2.4f;

        [Tooltip("Lying down again takes this long (s).")]
        [Min(0.05f)] public float CloseTime = 0.45f;

        [Header("Digging: it doesn't stay in one place")]
        [Tooltip("With the party near it lies in one place for about this long (s), then tries another. It also moves on each time it has been open.")]
        [Min(0.5f)] public float Patience = 8f;

        [Tooltip("It sinks into the ground for so long, goes this fast below it (m/s), and takes so long to come up (s).")]
        [Min(0.05f)] public float DigTime = 0.45f;
        [Min(0.5f)] public float UnderSpeed = 6f;
        [Min(0.05f)] public float RiseTime = 0.5f;

        [Tooltip("One way is between this long and this long (m), and it never gets further than the third from where it was planted.")]
        [Min(0f)] public float RoamLeast = 2.6f;
        [Min(0f)] public float RoamMost = 7f;
        [Min(0f)] public float RoamHome = 8f;

        [Tooltip("It never comes up nearer than this to anybody (m).")]
        [Min(0f)] public float ClearOf = 2.6f;

        [Header("How it lies in the ground")]
        [Tooltip("Shut, so much of it is below the ground (m), and so much when it has dug itself in.")]
        [Min(0f)] public float SunkShut = 0.13f;
        [Min(0f)] public float SunkUnder = 0.45f;

        [Tooltip("Shut it has the colours of the paving: this over its own.")]
        public Color StoneHue = new Color(0.66f, 0.6f, 0.66f);
    }
}
