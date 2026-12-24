using UnityEngine;

namespace Echo.Progression
{
    /// <summary>
    /// Tiny Resources bridge pointing to <c>Assets/Echo/Config/Progression.asset</c> so every stage reads the single
    /// config asset without needing scene rebuilds.
    /// </summary>
    public sealed class ProgressionLink : ScriptableObject
    {
        public ProgressionConfig Config;

        static ProgressionConfig _fallback;

        public static ProgressionConfig Load()
        {
            var link = Resources.Load<ProgressionLink>("ProgressionLink");
            if (link != null && link.Config != null)
            {
                return link.Config;
            }

            if (_fallback == null)
            {
                _fallback = CreateInstance<ProgressionConfig>();
            }

            return _fallback;
        }
    }
}
