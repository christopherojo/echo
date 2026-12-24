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

        ClipPoser _poser;
        float _watched;
        float _elapsed;
        Quaternion _from;
        Quaternion _to;

        public bool Fired { get; private set; }
        public int TimesSpoken { get; private set; }
        public bool Speaking => _subtitle != null && _subtitle.Shown == _line;

        void Start()
        {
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
                _sentry.rotation = Quaternion.Slerp(_from, _to, Mathf.SmoothStep(0f, 1f, _elapsed / _turnTime));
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
    }
}
