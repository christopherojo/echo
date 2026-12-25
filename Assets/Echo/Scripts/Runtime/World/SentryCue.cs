using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Saltcoast Overlook: the first living witness. When a player comes near, the sentry starts, turns toward the party
    /// once, points and speaks one line. Movement is never taken away. Fires once per scene.
    /// </summary>
    public sealed class SentryCue : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Transform _sentry;
        [SerializeField] Caption _subtitle;
        [SerializeField] string _line = "That's him. That's the one who killed the king.";

        [Tooltip("The cue fires when a living player crosses this Z.")]
        [SerializeField] float _triggerZ = 297f;

        [SerializeField] float _turnTime = 0.8f;
        [SerializeField] float _showTime = 4.5f;

        [Tooltip("Posed at his post, then noticing once and holding the last pose.")]
        [SerializeField] Animator _animator;

        [SerializeField] AnimationClip _watch;
        [SerializeField] AnimationClip _notice;

        const float AlertTrackSpeed = 38f;
        const float AlertMaxAngle = 45f;

        ClipPoser _poser;
        float _watched;
        float _elapsed;
        float _noticeLength;
        Quaternion _from;
        Quaternion _to;
        Quaternion _anchor;
        Quaternion _currentTrack;

        public bool Fired { get; private set; }
        public int TimesSpoken { get; private set; }
        public bool Speaking => _subtitle != null && _subtitle.Shown == _line;

        void Start()
        {
            _noticeLength = _notice != null ? _notice.length : 0f;
            if (_animator != null)
            {
                _poser = new ClipPoser(_animator, "Sentry");
                Pose();
            }
        }

        void OnDestroy()
        {
            _poser?.Destroy();
        }

        void Pose()
        {
            if (Fired)
            {
                _poser?.Pose(_notice, _elapsed);
            }
            else if (_watch != null)
            {
                _poser?.Pose(_watch, Mathf.Repeat(_watched, _watch.length));
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _watched += Time.deltaTime;
            Pose();
            if (!Fired)
            {
                PlayerController first = Foremost(_joinManager);
                if (first != null && first.transform.position.z >= _triggerZ)
                {
                    Fire(first);
                }

                return;
            }

            _elapsed += Time.deltaTime;
            if (_sentry != null)
            {
                if (_elapsed < _turnTime || _elapsed < _noticeLength)
                {
                    _currentTrack = Quaternion.Slerp(_from, _to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _turnTime))));
                    _sentry.rotation = _currentTrack;
                }
                else
                {
                    // Breathing alert stance that slowly tracks the nearest living player within ±45°.
                    PlayerController nearest = NearestLiving(_joinManager, _sentry.position);
                    Quaternion desired = _anchor;
                    if (nearest != null)
                    {
                        Vector3 toward = nearest.transform.position - _sentry.position;
                        toward.y = 0f;
                        if (toward.sqrMagnitude > 0.01f)
                        {
                            Quaternion look = Quaternion.LookRotation(toward);
                            float offsetYaw = Mathf.Clamp(Mathf.DeltaAngle(_anchor.eulerAngles.y, look.eulerAngles.y), -AlertMaxAngle, AlertMaxAngle);
                            desired = Quaternion.Euler(0f, _anchor.eulerAngles.y + offsetYaw, 0f);
                        }
                    }

                    _currentTrack = Quaternion.RotateTowards(_currentTrack, desired, AlertTrackSpeed * Time.deltaTime);
                    float breath = _elapsed - Mathf.Max(_turnTime, _noticeLength);
                    Quaternion sway = Quaternion.Euler(Mathf.Sin(breath * 2.1f) * 1.4f, Mathf.Sin(breath * 0.9f) * 1.6f, Mathf.Sin(breath * 1.5f) * 0.9f);
                    _sentry.rotation = _currentTrack * sway;
                }
            }

            if (Speaking && _elapsed >= _showTime)
            {
                _subtitle.Show("");
            }
        }

        void Fire(PlayerController target)
        {
            Fired = true;
            TimesSpoken++;
            _elapsed = 0f;
            Vector3 soundPos = _sentry != null ? _sentry.position : transform.position;
            SoundPlayer.PlayCue(lib => lib.Alarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: soundPos, duckAmbience: true);
            SoundPlayer.InterruptGulls(20f);
            if (_sentry != null)
            {
                _from = _sentry.rotation;
                Vector3 toward = target.transform.position - _sentry.position;
                toward.y = 0f;
                _to = toward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toward) : _from;
                _anchor = _to;
                _currentTrack = _from;
            }

            if (_subtitle != null)
            {
                _subtitle.Show(_line);
            }
        }

        /// <summary>The living player furthest along, or none.</summary>
        internal static PlayerController Foremost(PlayerJoinManager joinManager)
        {
            PlayerController best = null;
            float bestZ = float.MinValue;
            foreach (PlayerController player in joinManager.Players)
            {
                if (player != null && !player.IsDead && player.transform.position.z > bestZ)
                {
                    best = player;
                    bestZ = player.transform.position.z;
                }
            }

            return best;
        }

        static PlayerController NearestLiving(PlayerJoinManager joinManager, Vector3 position)
        {
            if (joinManager == null)
            {
                return null;
            }

            PlayerController best = null;
            float bestSq = float.MaxValue;
            foreach (PlayerController player in joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                float sq = (player.transform.position - position).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = player;
                }
            }

            return best;
        }
    }
}
