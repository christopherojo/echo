using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField] Text _subtitle;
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
        public bool Speaking => _subtitle != null && _subtitle.gameObject.activeSelf && _subtitle.text == _line;

        void Awake()
        {
            if (_subtitle != null)
            {
                _subtitle.gameObject.SetActive(false);
            }
        }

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
                PlayerController nearest = Nearest();
                if (nearest != null && nearest.transform.position.z >= _triggerZ)
                {
                    Fire(nearest);
                }

                return;
            }

            _elapsed += Time.deltaTime;
            if (_sentry != null)
            {
                _sentry.rotation = Quaternion.Slerp(_from, _to, Mathf.SmoothStep(0f, 1f, _elapsed / _turnTime));
            }

            if (_subtitle != null && _elapsed >= _showTime)
            {
                _subtitle.gameObject.SetActive(false);
            }
        }

        void Fire(PlayerController target)
        {
            Fired = true;
            TimesSpoken++;
            _elapsed = 0f;
            if (_sentry != null)
            {
                _from = _sentry.rotation;
                Vector3 toward = target.transform.position - _sentry.position;
                toward.y = 0f;
                _to = toward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toward) : _from;
            }

            if (_subtitle != null)
            {
                _subtitle.text = _line;
                _subtitle.gameObject.SetActive(true);
            }
        }

        PlayerController Nearest()
        {
            PlayerController best = null;
            float bestZ = float.MinValue;
            foreach (PlayerController player in _joinManager.Players)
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
