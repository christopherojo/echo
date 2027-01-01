using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// The slide of roots from the bell down to the start. Once the gate to Ashforge is open the same roots also carry up whoever stands still
    /// at its foot: so nobody stays behind who can't manage the course.
    /// </summary>
    public sealed class RootSlide : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;
        [SerializeField] MileCourse _course;
        [SerializeField] SealGate _gate;

        [Tooltip("From the top to the foot.")]
        [SerializeField] Vector3[] _path = Array.Empty<Vector3>();
        [SerializeField] float _topReach = 1.5f;
        [SerializeField] float _footReach = 0.9f;

        [Tooltip("They have to stand at the foot for so long (s).")]
        [SerializeField] float _footWaits = 0.7f;

        [Tooltip("Glows at the foot as soon as it carries up.")]
        [SerializeField] GameObject _footLight;

        sealed class Rider
        {
            public bool Rides;
            public bool Up;
            public bool MayBoard = true;
            public float Time;
            public float Waited;
        }

        readonly Dictionary<int, Rider> _riders = new Dictionary<int, Rider>();

        public Vector3 Top => _path[0];
        public Vector3 Foot => _path[_path.Length - 1];
        public bool CarriesUp => _gate.IsOpen;
        public bool IsRiding(int player) => _riders.TryGetValue(player, out Rider rider) && rider.Rides;

        void Update()
        {
            if (_footLight.activeSelf != CarriesUp)
            {
                _footLight.SetActive(CarriesUp);
            }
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

                if (!_riders.TryGetValue(player.PlayerIndex, out Rider rider))
                {
                    _riders[player.PlayerIndex] = rider = new Rider();
                }

                if (player.IsDead)
                {
                    rider.Rides = false;
                }
                else if (rider.Rides)
                {
                    Carry(player, rider, dt);
                }
                else
                {
                    Board(player, rider, dt);
                }
            }
        }

        void Board(PlayerController player, Rider rider, float dt)
        {
            Vector3 at = player.transform.position;
            bool top = PracticeNear.Is(player, Top, _topReach) && !_course.IsRunning(player.PlayerIndex);
            bool foot = CarriesUp && PracticeNear.Is(player, Foot, _footReach);
            if (!top && !foot)
            {
                // Whoever has just arrived has to step off before it takes them again.
                rider.MayBoard |= (at - Top).magnitude > _topReach + 0.3f && (at - Foot).magnitude > _footReach + 0.3f;
                rider.Waited = 0f;
                return;
            }

            rider.Waited += dt;
            if (!rider.MayBoard || foot && rider.Waited < _footWaits)
            {
                return;
            }

            rider.Rides = true;
            rider.MayBoard = false;
            rider.Up = !top;
            rider.Time = 0f;
            SoundPlayer.PlayCue(lib => lib.WoodLash, volume: 0.5f, worldPos: at);
            SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.4f, worldPos: at);
        }

        void Carry(PlayerController player, Rider rider, float dt)
        {
            rider.Time += dt;
            float share = InkUi.InOut(Mathf.Clamp01(rider.Time / _config.SlideTime));
            // Each of them beside the others, never one in the other.
            Vector3 aside = Vector3.right * ((player.PlayerIndex - 1.5f) * 0.3f);
            player.PlaceAt(Along(_path, rider.Up ? 1f - share : share) + aside);
            if (rider.Time >= _config.SlideTime)
            {
                rider.Rides = false;
                rider.Waited = 0f;
                SoundPlayer.PlayCue(lib => lib.Touchdown, volume: 0.6f, worldPos: player.transform.position);
            }
        }

        /// <summary>A place on the way, by its share of the whole length.</summary>
        public static Vector3 Along(IReadOnlyList<Vector3> path, float share)
        {
            float whole = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                whole += Vector3.Distance(path[i - 1], path[i]);
            }

            float left = Mathf.Clamp01(share) * whole;
            for (int i = 1; i < path.Count; i++)
            {
                float piece = Vector3.Distance(path[i - 1], path[i]);
                if (left <= piece)
                {
                    return Vector3.Lerp(path[i - 1], path[i], piece > 0f ? left / piece : 1f);
                }

                left -= piece;
            }

            return path[path.Count - 1];
        }
    }
}
