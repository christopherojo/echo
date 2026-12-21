using UnityEngine;

namespace Echo.Echoes
{
    /// <summary>Tuning for the planted echo (D34, test version).</summary>
    [CreateAssetMenu(menuName = "Echo/Echo Config", fileName = "EchoConfig")]
    public sealed class EchoConfig : ScriptableObject
    {
        [Header("Charges")]
        [Tooltip("Most charges a player can hold.")]
        [Min(1)] public int MaxCharges = 2;

        [Tooltip("Charges a player starts with.")]
        [Min(0)] public int StartCharges = 1;

        [Tooltip("Parts that make one charge.")]
        [Min(1)] public int PartsPerCharge = 3;

        [Tooltip("Parts earned by a parry. Plain light hits, and hits by the echo itself, earn nothing.")]
        [Min(0)] public int ParryParts = 3;

        [Tooltip("Parts earned by landing the light combo's finisher (once per swing).")]
        [Min(0)] public int FinisherParts = 1;

        [Tooltip("Parts earned by a heavy that stops an enemy's attack or breaks the Bulwark (once per swing).")]
        [Min(0)] public int StopAttackParts = 1;

        [Header("Recording")]
        [Tooltip("How long your moves are recorded, from your first move after pressing the button (s).")]
        [Min(0.2f)] public float RecordTime = 2f;

        [Tooltip("An attack still going when time runs out may finish, for at most this much longer (s).")]
        [Min(0f)] public float FinishAttackTime = 0.8f;

        [Tooltip("Moving faster than this counts as your first move (m/s).")]
        [Min(0f)] public float MoveStartSpeed = 0.5f;

        [Header("Replay")]
        [Tooltip("Pause between the end of the recording and the echo starting to move (s).")]
        [Min(0f)] public float ReplayDelay = 0.3f;

        [Tooltip("Echo damage compared with yours.")]
        [Range(0f, 2f)] public float DamageScale = 0.5f;

        [Header("Aim help")]
        [Tooltip("On: the echo slides toward a nearby enemy as it swings, since your own hits may have pushed the enemy away. Off: it repeats your exact path.")]
        public bool AimHelp = true;

        [Tooltip("Farthest the echo may slide from your recorded path (m).")]
        [Min(0f)] public float AimHelpDistance = 1.5f;

        [Tooltip("How long before a swing connects the echo starts sliding (s).")]
        [Min(0f)] public float AimHelpLead = 0.25f;

        [Tooltip("How fast it slides (m/s).")]
        [Min(0.1f)] public float AimHelpSpeed = 8f;

        [Header("Look")]
        [Tooltip("How solid the echo is while it replays (0 to 1).")]
        [Range(0f, 1f)] public float ReplayAlpha = 0.5f;

        [Tooltip("How solid the marker at your starting point is as recording begins; it grows clearer until the echo starts.")]
        [Range(0f, 1f)] public float MarkerAlpha = 0.12f;

        [Tooltip("How long the echo takes to fade away (s).")]
        [Min(0.01f)] public float FadeTime = 0.4f;
    }
}
