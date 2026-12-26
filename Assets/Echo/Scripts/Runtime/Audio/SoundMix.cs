using UnityEngine;

namespace Echo.Audio
{
    /// <summary>How the sounds make room for each other. The asset is <c>Assets/Echo/Config/SoundMix.asset</c>; mix.py in Art/Audio/Claude knows the same numbers.</summary>
    [CreateAssetMenu(menuName = "Echo/Sound Mix", fileName = "SoundMix")]
    public sealed class SoundMix : ScriptableObject
    {
        [Header("Voices")]
        [Tooltip("So often may one sound play at the same time. One more, and the oldest of them makes room.")]
        [Min(1)] public int VoicesPerSound = 3;

        [Tooltip("A sound that makes room is gone within this time (s).")]
        [Min(0f)] public float GiveWay = 0.03f;

        [Tooltip("A sound with several takes is played up to this much quieter, differently each time.")]
        [Range(0f, 0.5f)] public float VolumeSpread = 0.14f;

        [Tooltip("A sound with several takes is played this much higher or lower at least.")]
        [Range(0f, 0.2f)] public float PitchSpread = 0.035f;

        [Header("Loudness")]
        [Tooltip("The players' volume setting is multiplied by this: room for the loud moments.")]
        [Range(0f, 1f)] public float SoundLevel = 0.8f;

        [Tooltip("Nothing gets louder than this (dB below full).")]
        [Range(-12f, 0f)] public float Ceiling = -1.5f;

        [Tooltip("After a peak the mix comes back within this time (s).")]
        [Min(0.01f)] public float CeilingRelease = 0.16f;

        [Header("The music steps back")]
        public DuckShape MusicAtParry = new DuckShape(0.45f, 0.05f, 0.45f, 0.9f);
        public DuckShape MusicAtBossWarning = new DuckShape(0.3f, 0.04f, 0.35f, 0.5f);
        public DuckShape MusicAtHurt = new DuckShape(0.25f, 0.03f, 0.2f, 0.5f);
        public DuckShape MusicAtHeavyHurt = new DuckShape(0.55f, 0.03f, 0.35f, 0.9f);

        [Tooltip("The boss has fallen: almost silence, then the stage's own music rises out of it.")]
        public DuckShape MusicAtBossFall = new DuckShape(0.92f, 0.08f, 2.2f, 3f);

        [Header("The lesser sounds step back")]
        public DuckShape SoundsAtBossWarning = new DuckShape(0.3f, 0.03f, 0.35f, 0.25f);
        public DuckShape SoundsAtParry = new DuckShape(0.35f, 0.02f, 0.12f, 0.3f);
        public DuckShape SoundsAtHeavyHurt = new DuckShape(0.4f, 0.02f, 0.18f, 0.5f);

        public DuckShape Music(SoundMoment moment) => moment switch
        {
            SoundMoment.Parry => MusicAtParry,
            SoundMoment.BossWarning => MusicAtBossWarning,
            SoundMoment.HurtLight => MusicAtHurt,
            SoundMoment.HurtHeavy => MusicAtHeavyHurt,
            _ => MusicAtBossFall,
        };

        public DuckShape Sounds(SoundMoment moment) => moment switch
        {
            SoundMoment.Parry => SoundsAtParry,
            SoundMoment.BossWarning => SoundsAtBossWarning,
            SoundMoment.HurtHeavy => SoundsAtHeavyHurt,
            _ => default,
        };
    }
}
