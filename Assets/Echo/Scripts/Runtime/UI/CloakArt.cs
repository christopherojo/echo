using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The guard's body with its cloth (hood, cowl, cape, cloak) as a part of its own, so that it can wear a player's colour.
    /// Made from the model by CrownAndCloakBuilder; the model itself stays as it is.
    /// </summary>
    public sealed class CloakArt : ScriptableObject
    {
        [Tooltip("The body as the model has it: whoever wears this one can be dyed.")]
        public Mesh Undyed;
        [Tooltip("The same body; its last part is the cloth.")]
        public Mesh Body;
        [Tooltip("What the cloth is painted with before it is dyed.")]
        public Material Cloth;
        [Tooltip("How much of the player's colour the cloth takes: 0 none, 1 all of it.")]
        [Range(0f, 1f)] public float Strength = 0.72f;

        static CloakArt _loaded;

        /// <summary>Null as long as it has not been made.</summary>
        public static CloakArt Load() => _loaded != null ? _loaded : _loaded = Resources.Load<CloakArt>("CloakArt");
    }
}
