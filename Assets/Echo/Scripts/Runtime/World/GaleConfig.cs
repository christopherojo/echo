using UnityEngine;

namespace Echo.World
{
    /// <summary>The gale road in the Buried Pass: when the wind blows, and how the wagon rolls. Lengths in metres, times in seconds.</summary>
    [CreateAssetMenu(menuName = "Echo/Gale Config", fileName = "Gale")]
    public sealed class GaleConfig : ScriptableObject
    {
        [Header("The wind, over and over")]
        [Tooltip("Quiet for this long; then it rises for so long, and then it blows.")]
        [Min(0f)] public float LullTime = 4.6f;
        [Min(0.1f)] public float RiseTime = 1.4f;
        [Min(0f)] public float BlowTime = 4f;

        [Tooltip("How fast it pushes whoever stands in it down the road, at its strongest (m/s). They run at 7.")]
        [Min(0f)] public float Push = 6f;

        [Tooltip("Every so often its ice bites whoever stands in it.")]
        [Min(0.1f)] public float BiteEvery = 0.8f;
        [Min(0f)] public float BiteDamage = 5f;

        [Tooltip("At its strongest one sees only this far up the road (m).")]
        [Min(1f)] public float Sight = 15f;

        [Header("The wagon")]
        [Tooltip("How fast it rolls uphill in the quiet, and in the wind (m/s).")]
        [Min(0f)] public float RollSpeed = 1.9f;
        [Min(0f)] public float RollSpeedInWind = 1.15f;

        [Tooltip("It only rolls while a living player is this near.")]
        [Min(0f)] public float Company = 6.5f;

        [Tooltip("The lee behind it: this long, and this far to either side of its middle.")]
        [Min(0f)] public float LeeLength = 5.4f;
        [Min(0f)] public float LeeHalfWidth = 1.7f;

        [Tooltip("Half the wagon's length.")]
        [Min(0f)] public float HalfLength = 1.9f;

        [Tooltip("At each of these shares of its way more guards come.")]
        public float[] CallAt = { 0.16f, 0.46f, 0.74f, 1f };
    }
}
