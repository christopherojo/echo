using UnityEngine;

namespace Echo.Awakening
{
    /// <summary>
    /// What the Awakening guide looks like: its model, animator and material. Swap these to change the guide's rig or
    /// look (for example the revised guard) without touching the player or the combat echo.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Awakening Guide Look", fileName = "AwakeningGuideLook")]
    public sealed class AwakeningGuideLook : ScriptableObject
    {
        [Tooltip("The guard model. Any colliders on it are removed; it never collides.")]
        public GameObject Model;

        [Tooltip("Plays states named below. Must match the model's skeleton.")]
        public RuntimeAnimatorController Controller;

        [Tooltip("Used on every slot of every renderer. The Echo/Glow shader fades through _Alpha.")]
        public Material Material;

        [Tooltip("Turns the model to face +Z (exported models face -Z, so 180).")]
        public float ModelYaw = 180f;

        [Min(0.01f)] public float Scale = 1f;

        [Header("Animator states")]
        public string IdleState = "Idle";
        public string JogState = "Jog";

        [Tooltip("The defensive stance held at the arch.")]
        public string HoldState = "Hold";

        [Tooltip("Played once when the party goes through: the memory of a second blade.")]
        public string StrikeState = "Strike";

        [Tooltip("Shader property the guide fades through.")]
        public string AlphaProperty = "_Alpha";

        [Tooltip("Alpha when fully shown (the material's own alpha is replaced by this times the fade).")]
        [Range(0f, 1f)] public float Alpha = 0.6f;
    }
}
