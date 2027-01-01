using System;
using Echo.Audio;
using Echo.Combat;
using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// What the hollow remembers: a courier runs past, leaps where the road is gone, and their own echo pushes them over. It plays when
    /// somebody comes, and again every while as long as the party still stands before the gap.
    /// </summary>
    public sealed class CourierScene : MonoBehaviour
    {
        const float FadeTime = 0.5f;

        static readonly Color Violet = new Color(0.68f, 0.38f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;
        [SerializeField] Courier _courier;
        [SerializeField] CourierKey[] _keys = Array.Empty<CourierKey>();

        [Tooltip("Somebody comes so near to here (m).")]
        [SerializeField] Vector3 _watchedFrom;
        [SerializeField] float _watchReach = 7f;

        [Tooltip("It runs no more once this is open.")]
        [SerializeField] LessonWay _until;

        CourierPath _path;
        float _time = -1f;
        float _pause;
        bool _pushed;

        /// <summary>How often it has run.</summary>
        public int Runs { get; private set; }
        public bool IsRunning => _time >= 0f;

        void Awake() => _path = new CourierPath(_keys);

        void Start() => _courier.Hide();

        void Update()
        {
            float dt = Time.deltaTime;
            if (!IsRunning)
            {
                _pause -= dt;
                if (_pause <= 0f && !_until.IsOpen && PracticeNear.Anybody(_joinManager, _watchedFrom, Runs == 0 ? _watchReach : _watchReach * 2f))
                {
                    Runs++;
                    _time = 0f;
                    _pushed = false;
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.5f, worldPos: _keys[0].At);
                }

                return;
            }

            _time += dt;
            CourierPose pose = _path.At(_time);
            float fade = Mathf.Min(_time, _path.Whole - _time) / FadeTime;
            _courier.Show(pose, 1f, Mathf.Clamp01(fade) * _config.CourierShows, dt);
            if (!_pushed && pose.Move == CourierMove.Pushed && pose.Share > 0.4f)
            {
                _pushed = true;
                SoundPlayer.PlayCue(lib => lib.MilePush, volume: 0.8f, worldPos: pose.At);
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, pose.At + Vector3.up * 0.7f, pose.Way, Violet, Color.white, 14, 4.6f, 0.1f);
            }

            if (_time >= _path.Whole)
            {
                _time = -1f;
                _pause = _config.CourierAgainAfter;
                _courier.Hide();
            }
        }
    }
}
