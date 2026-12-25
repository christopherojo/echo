using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Tiny Resources bridge pointing to <c>Assets/Echo/Config/EchoFlask.asset</c> so every scene reads the single
    /// flask tuning asset without needing scene rebuilds. Falls back safely to default values if the asset is absent.
    /// </summary>
    public sealed class EchoFlaskLink : ScriptableObject
    {
        public EchoFlaskConfig Config;

        static EchoFlaskConfig _fallback;

        public static EchoFlaskConfig Load()
        {
            var link = Resources.Load<EchoFlaskLink>("EchoFlaskLink");
            if (link != null && link.Config != null)
            {
                return link.Config;
            }

            if (_fallback == null)
            {
                _fallback = CreateInstance<EchoFlaskConfig>();
            }

            return _fallback;
        }
    }
}
