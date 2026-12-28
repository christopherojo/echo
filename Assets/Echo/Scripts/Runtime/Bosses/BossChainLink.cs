using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Points from Resources to <c>Assets/Echo/Config/BossChains.asset</c>, so every boss reads the one config without a scene being rebuilt.</summary>
    public sealed class BossChainLink : ScriptableObject
    {
        public BossChainConfig Config;

        static BossChainConfig _fallback;

        public static BossChainConfig Load()
        {
            var link = Resources.Load<BossChainLink>("BossChainLink");
            if (link != null && link.Config != null)
            {
                return link.Config;
            }

            return _fallback != null ? _fallback : _fallback = CreateInstance<BossChainConfig>();
        }
    }
}
