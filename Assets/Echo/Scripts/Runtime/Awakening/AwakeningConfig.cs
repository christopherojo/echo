using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>
    /// Tuning for the Awakening opening (docs/gameplay/opening/AWAKENING.md): the past guard's run to the broken arch,
    /// when it repeats, the movement hint, the party crossing and the opening camera. Times are in scaled seconds, so
    /// pausing freezes the demonstration.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Awakening Config", fileName = "Awakening")]
    public sealed class AwakeningConfig : ScriptableObject
    {
        [Header("Waking")]
        [Tooltip("The fog gathers into the players' figures; the sound of it is whole after 4.2 s (s).")]
        [Min(0.1f)] public float WakingGather = 4.2f;

        [Tooltip("Then they get up from their knees (s).")]
        [Min(0.1f)] public float WakingRise = 1.4f;

        [Tooltip("Then the fog draws back, while they already walk (s).")]
        [Min(0.1f)] public float WakingClear = 5f;

        [Tooltip("The same, when somebody pressed a button (s).")]
        [Min(0.1f)] public float WakingHurry = 1.2f;

        [Tooltip("How far past them one sees anything while the fog lies thick (m).")]
        [Min(0.5f)] public float WakingSight = 3f;

        [Tooltip("Its colour.")]
        public Color WakingFog = new Color(0.44f, 0.33f, 0.66f);

        [Tooltip("The camera's distance while they gather (m); it backs away with the fog.")]
        [Min(3f)] public float WakingDistance = 11f;

        [Header("Past guard")]
        [Tooltip("The guide's route, from the seal to the arch (world, m). It should only head north (+Z).")]
        public Vector3[] GuidePath = { new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 6f), new Vector3(0f, 0f, 10f) };

        [Tooltip("Guide jog speed (m/s).")]
        [Min(0.1f)] public float GuideSpeed = 5f;

        [Tooltip("The guide sets off on the first deliberate movement, or after this long standing still (s).")]
        [Min(0f)] public float IdleStartDelay = 1.5f;

        [Tooltip("How far north of the guide a player must be to count as having run past it; it then dissolves into the arch pose (m).")]
        [Min(0f)] public float PassMargin = 1f;

        [Tooltip("How fast the guide fades in or out (alpha per second).")]
        [Min(0.1f)] public float FadeSpeed = 3f;

        [Tooltip("Guide alpha while it waits at the arch for a partner, or replays a faint approach (0 to 1).")]
        [Range(0f, 1f)] public float FaintAlpha = 0.45f;

        [Header("Repeats and hint")]
        [Tooltip("Once the guard holds at the arch, without forward progress for this long it reforms ahead of the trailing player and runs the rest of the way (s).")]
        [Min(0.5f)] public float RepeatDelay = 6f;

        [Tooltip("Moving the trailing player's furthest point north by at least this much counts as progress (m). Stick noise does not.")]
        [Min(0.05f)] public float ProgressStep = 1f;

        [Tooltip("A repeat starts this far north of the trailing player's furthest point (m).")]
        [Min(0f)] public float RepeatLead = 2f;

        [Tooltip("Show the movement hint once this many repeats have been missed.")]
        [Min(1)] public int HintAfterRepeats = 2;

        [Tooltip("Whoever hasn't left the spot they woke on after this long sees how to walk (s).")]
        [Min(0f)] public float KeysAfter = 2.5f;

        [Header("How they begin")]
        [Tooltip("Nobody is quite well when they wake: share of their health.")]
        [Range(0.05f, 1f)] public float WakingHealth = 0.5f;

        [Tooltip("Drinks in everybody's flask when they wake.")]
        [Min(0)] public int WakingFlasks;

        [Header("Crossing")]
        [Tooltip("Players who pass this Z have gone through the arch.")]
        public float CrossingZ = 10f;

        [Tooltip("Where the party respawns once everyone is through (on open paving past the arch).")]
        public Vector3 LandingCheckpoint = new Vector3(0f, 0.1f, 12f);

        [Header("Camera")]
        [Tooltip("Shared camera pitch for this scene (degrees down). The arena uses 50.")]
        [Range(10f, 80f)] public float CameraPitch = 29f;

        [Tooltip("Closest camera distance for this scene (m); the Party asset's distance is left alone.")]
        [Min(1f)] public float CameraDistance = 20.5f;

        [Tooltip("What the camera holds at the start: the tree on the left and the arch ahead.")]
        public Vector3 OpeningFocus = new Vector3(0f, 0f, 3.9f);

        [Tooltip("How far the view leans from the party toward the opening focus at the start (0 = centred on the party).")]
        [Range(0f, 1f)] public float OpeningFocusWeight = 1f;

        [Tooltip("The lean starts fading once the party's centre passes this Z...")]
        public float FocusFadeStartZ = -1f;

        [Tooltip("...and is gone by this Z, so the camera simply follows the party up the road.")]
        public float FocusFadeEndZ = 6f;
    }
}
