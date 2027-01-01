using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Points from Resources to <c>Assets/Echo/Config/BossNotices.asset</c>, so that no stage has to be rebuilt for it.</summary>
    public sealed class BossNoticeLink : ScriptableObject
    {
        public BossNoticeConfig Config;

        static BossNoticeConfig _fallback;

        public static BossNoticeConfig Load()
        {
            var link = Resources.Load<BossNoticeLink>("BossNoticeLink");
            if (link != null && link.Config != null)
            {
                return link.Config;
            }

            return _fallback != null ? _fallback : _fallback = CreateInstance<BossNoticeConfig>();
        }
    }
}
