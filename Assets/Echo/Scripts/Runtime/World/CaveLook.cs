using UnityEngine;

namespace Echo.World
{
    /// <summary>How it is inside a cave the party goes into through the dark: its light, its air and the time the way in takes.</summary>
    [CreateAssetMenu(menuName = "Echo/Cave Look", fileName = "CaveLook")]
    public sealed class CaveLook : ScriptableObject
    {
        [Header("Going in and out")]
        [Tooltip("Everyone must stand in the doorway together this long (s).")]
        [Min(0f)] public float GatherTime = 0.2f;

        [Tooltip("The screen goes dark in this long, and clears again in this long (s).")]
        [Min(0.01f)] public float FadeTime = 0.35f;

        [Tooltip("It stays dark this long in between, while the party and the camera are put in their places (s).")]
        [Min(0.05f)] public float DarkTime = 0.35f;

        [Tooltip("How long the place's name is shown on the way in (s).")]
        [Min(0f)] public float NameTime = 2.6f;

        [Header("Light")]
        [Tooltip("What is left of the light where no lamp reaches.")]
        public Color Gloom = new Color(0.2f, 0.29f, 0.52f);

        [ColorUsage(false, true)] public Color Fire = new Color(1.95f, 0.88f, 0.32f);
        [ColorUsage(false, true)] public Color Ice = new Color(0.16f, 0.72f, 1.05f);
        [ColorUsage(false, true)] public Color Day = new Color(0.62f, 0.8f, 1f);

        [Tooltip("A little light goes with every player, so that nobody is lost in the dark.")]
        [ColorUsage(false, true)] public Color Player = new Color(0.62f, 0.62f, 0.66f);
        [Min(0.1f)] public float PlayerReach = 4.6f;

        [Tooltip("Where the light that shapes things comes from (pitch, yaw).")]
        public Vector2 LightAngles = new Vector2(64f, 24f);

        [Header("Air")]
        public Color Haze = new Color(0.028f, 0.05f, 0.11f);

        [Tooltip("The dark begins this far past the ground in the middle of the view, and hides everything this much further on (m).")]
        public float HazeStart = 5f;
        [Min(1f)] public float HazeDepth = 20f;

        [Tooltip("Height of the cave's floor (m).")]
        public float Level = 11.5f;

        [Header("Camera")]
        [Tooltip("The shared camera's closest distance in here (m).")]
        [Min(5f)] public float Closest = 14.5f;
    }
}
