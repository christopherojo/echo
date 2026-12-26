using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// When one player's echo stirs the water of the Mirror Ray's pool: as it appears, as it lands from a jump, and again after
    /// some of its way or some time. Engine-free for tests.
    /// </summary>
    public sealed class EchoWade
    {
        // Feet above this are out of the water (m).
        const float Dry = 0.35f;

        readonly MirrorRayConfig _config;
        Vector2 _last;
        float _since;
        bool _wet;

        public EchoWade(MirrorRayConfig config)
        {
            _config = config;
        }

        /// <summary>True when a ring runs out from it now.</summary>
        /// <param name="there">It replays, over the pool.</param>
        /// <param name="feet">How high it is over the water (m).</param>
        public bool Tick(float deltaTime, bool there, Vector2 at, float feet)
        {
            bool before = _wet;
            _wet = there && feet < Dry;
            _since += deltaTime;
            if (!_wet || before && _since < _config.WadeEvery && (at - _last).magnitude < _config.WadeStride)
            {
                return false;
            }

            _last = at;
            _since = 0f;
            return true;
        }
    }
}
