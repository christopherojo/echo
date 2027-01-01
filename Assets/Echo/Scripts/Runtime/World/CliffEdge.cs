using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The open edges of a mountain stage: nothing holds anybody there. A player who goes over is set down, hurt, where they last
    /// stood well inside; a guard who is knocked over does not come back.
    /// </summary>
    public sealed class CliffEdge : MonoBehaviour
    {
        /// <summary>One is over an edge only this near to it, sideways (m): as far as a jump goes with an echo's push, and more.</summary>
        const float Reach = 12f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;
        [SerializeField] GuardPost[] _guards = new GuardPost[0];

        [Tooltip("Pieces of the open edge: their middle, and the way inward (x, z).")]
        [SerializeField] Vector3[] _middles = new Vector3[0];
        [SerializeField] Vector2[] _inward = new Vector2[0];

        readonly Dictionary<Component, EdgeFall> _falls = new Dictionary<Component, EdgeFall>();
        readonly Dictionary<PlayerController, int> _teleports = new Dictionary<PlayerController, int>();
        readonly List<Enemy> _over = new List<Enemy>();
        float _guardsIn;

        /// <summary>How many players it has set down again, and how many guards went over, for tests.</summary>
        public int Falls { get; private set; }
        public int GuardsLost { get; private set; }

        public int Pieces => _middles.Length;
        public Vector3 Middle(int piece) => _middles[piece];
        public Vector2 Inward(int piece) => _inward[piece];

        void LateUpdate()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                EdgeFall fall = Of(player);
                _teleports.TryGetValue(player, out int moved);
                if (player.IsDead || moved != player.TeleportCount)
                {
                    _teleports[player] = player.TeleportCount;
                    fall.Forget();
                }

                if (!player.IsDead && fall.Tick(player.transform.position, player.IsGrounded && !player.IsRidingPlatform, Inside(player.transform.position), dt))
                {
                    Falls++;
                    CameraShake.Add(0.25f);
                    player.FallOff(fall.Stand);
                }
            }

            // There are many guards and many pieces: they are looked at ten times a second.
            _guardsIn += dt;
            if (_guardsIn < 0.1f)
            {
                return;
            }

            foreach (GuardPost post in _guards)
            {
                foreach (Enemy guard in post.Alive)
                {
                    // They stand wherever they are put; only a deep fall counts for them.
                    if (guard != null && !guard.IsDead && Of(guard).Tick(guard.transform.position, true, Inside(guard.transform.position), _guardsIn))
                    {
                        _over.Add(guard);
                    }
                }
            }

            _guardsIn = 0f;
            foreach (Enemy guard in _over)
            {
                GuardsLost++;
                _falls.Remove(guard);
                guard.Drown();
            }

            _over.Clear();
        }

        EdgeFall Of(Component body)
        {
            if (!_falls.TryGetValue(body, out EdgeFall fall))
            {
                _falls[body] = fall = new EdgeFall(_config.EdgeSafe, _config.EdgeFallDepth);
            }

            return fall;
        }

        /// <summary>How far inside the nearest open edge a place is; negative outside of it, huge where none is near.</summary>
        public float Inside(Vector3 at)
        {
            float best = Reach * Reach;
            float inside = float.MaxValue;
            for (int i = 0; i < _middles.Length; i++)
            {
                float x = at.x - _middles[i].x, z = at.z - _middles[i].z;
                float away = x * x + z * z;
                // An edge of another road, high above or far below, says nothing.
                if (away < best && at.y < _middles[i].y + 5f && at.y > _middles[i].y - 14f)
                {
                    best = away;
                    inside = Mathf.Sqrt(away) * (x * _inward[i].x + z * _inward[i].y >= 0f ? 1f : -1f);
                }
            }

            return inside;
        }
    }
}
