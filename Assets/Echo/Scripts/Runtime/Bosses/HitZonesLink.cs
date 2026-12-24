using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Points from Resources to <c>Assets/Echo/Config/HitZones.asset</c>, so every boss reads the one config without a scene being rebuilt.</summary>
    public sealed class HitZonesLink : ScriptableObject
    {
        public HitZonesConfig Config;

        static HitZonesConfig _fallback;

        public static HitZonesConfig Load()
        {
            var link = Resources.Load<HitZonesLink>("HitZonesLink");
            if (link != null && link.Config != null)
            {
                return link.Config;
            }

            return _fallback != null ? _fallback : _fallback = CreateInstance<HitZonesConfig>();
        }
    }
}
