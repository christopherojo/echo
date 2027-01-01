using System;
using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// Under the road there is nothing to stand on: whoever is so far down has fallen (<see cref="RoadFall"/>). On the course their run puts
    /// them back at once; everybody else falls as anywhere (<see cref="PlayerController.FallOff()"/>): near the edge they went over. A foe who
    /// goes over is gone. It looks before the mountain's edges do (<see cref="Echo.World.CliffEdge"/>): those would hurt a runner, and lay them
    /// down while a partner runs.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class MileFalls : MonoBehaviour
    {
        [Serializable]
        public struct Depth
        {
            [Tooltip("Two corners on the map (x, z).")]
            public Vector2 Min;
            public Vector2 Max;

            [Tooltip("Whoever is under it there has fallen (m).")]
            public float Under;

            [Tooltip("Under the course: whoever isn't running any more stands at its start again.")]
            public bool IsCourse;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The first that holds a place counts.")]
        [SerializeField] Depth[] _depths = Array.Empty<Depth>();
        [SerializeField] MileCourse _course;
        [SerializeField] GuardPost[] _guards = Array.Empty<GuardPost>();

        sealed class Faller
        {
            public RoadFall Fall;
            public int Teleports;
        }

        readonly Dictionary<PlayerController, Faller> _fallers = new Dictionary<PlayerController, Faller>();
        readonly List<Enemy> _over = new List<Enemy>();

        /// <summary>How many players fell, those on the course among them.</summary>
        public int Falls { get; private set; }

        /// <summary>Which of the depths holds this place; -1 for none.</summary>
        public static int Over(IReadOnlyList<Depth> depths, Vector3 at)
        {
            for (int i = 0; i < depths.Count; i++)
            {
                Depth depth = depths[i];
                if (at.x >= depth.Min.x && at.x <= depth.Max.x && at.z >= depth.Min.y && at.z <= depth.Max.y)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Which of the depths somebody there has fallen into; -1 for none.</summary>
        public static int Under(IReadOnlyList<Depth> depths, Vector3 at)
        {
            int over = Over(depths, at);
            return over >= 0 && at.y < depths[over].Under ? over : -1;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                Faller faller = Of(player);
                if (player.IsDead || faller.Teleports != player.TeleportCount)
                {
                    faller.Teleports = player.TeleportCount;
                    faller.Fall.Forget();
                }

                Vector3 at = player.transform.position;
                int over = Over(_depths, at);
                bool overCourse = over >= 0 && _depths[over].IsCourse;
                if (player.IsDead || !faller.Fall.Tick(dt, at.y, player.IsGrounded, overCourse, over >= 0 && at.y < _depths[over].Under))
                {
                    continue;
                }

                faller.Fall.Forget();
                Falls++;
                if (!_course.PutBack(player, overCourse))
                {
                    player.FallOff();
                }
            }

            foreach (GuardPost post in _guards)
            {
                foreach (Enemy guard in post.Alive)
                {
                    if (guard != null && !guard.IsDead && Under(_depths, guard.transform.position) >= 0)
                    {
                        _over.Add(guard);
                    }
                }
            }

            foreach (Enemy guard in _over)
            {
                guard.Drown();
            }

            _over.Clear();
        }

        Faller Of(PlayerController player)
        {
            if (!_fallers.TryGetValue(player, out Faller faller))
            {
                _fallers[player] = faller = new Faller { Fall = new RoadFall(_config.FallsBelow, _config.BackAfter), Teleports = player.TeleportCount };
            }

            return faller;
        }
    }
}
