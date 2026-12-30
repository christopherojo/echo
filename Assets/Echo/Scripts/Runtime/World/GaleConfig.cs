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

        [Tooltip("With two players: left alone for this long it starts to roll back down, this fast (s, m/s).")]
        [Min(0f)] public float SlipAfter = 1.4f;
        [Min(0f)] public float SlipSpeed = 0.55f;

        [Tooltip("With three or four players: so many of them have to push, in its lee, or it only stands. The others go out and keep the snowballs off it.")]
        [Min(1)] public int Pushers = 2;

        [Tooltip("The lee behind it: this long, and this far to either side of its middle.")]
        [Min(0f)] public float LeeLength = 5.4f;
        [Min(0f)] public float LeeHalfWidth = 1.7f;

        [Tooltip("Half the wagon's length.")]
        [Min(0f)] public float HalfLength = 1.9f;

        [Tooltip("At each of these shares of its way more guards come.")]
        public float[] CallAt = { 0.16f, 0.46f, 0.74f, 1f };

        [Header("Snowballs, only with two players: they come down the slope on the left, across the road and over the edge")]
        [Tooltip("The first comes at this share of the way, then one every so often; from the second share on they come in pairs.")]
        [Range(0f, 1f)] public float SnowballsFrom = 0.08f;
        [Range(0f, 1f)] public float SnowballPairsFrom = 0.5f;
        [Min(0.2f)] public float SnowballEvery = 3.8f;

        [Tooltip("With three or four players they come in pairs from the first on, and with four in threes from this share on.")]
        [Range(0f, 1f)] public float SnowballThreesFrom = 0.5f;

        [Tooltip("It is heard, and its snow seen to trickle, this long before it rolls (s).")]
        [Min(0f)] public float SnowballWarn = 1.2f;
        [Min(0.1f)] public float SnowballSpeed = 8.5f;
        [Min(0.1f)] public float SnowballRadius = 0.85f;
        [Min(0f)] public float SnowballDamage = 14f;
        [Min(0f)] public float SnowballKnockback = 11f;

        [Tooltip("One that breaks on the wagon throws it back this far (m).")]
        [Min(0f)] public float SnowballSetback = 0.7f;
    }
}
