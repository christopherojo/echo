using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A shell with a violet heart, and a plate some way off. The shell is open only while somebody stands on the plate, and the heart
    /// takes only an echo's blow: so one strikes where nothing is yet, goes to stand there, and lets the echo do it.
    /// </summary>
    public sealed class EchoStand : MonoBehaviour
    {
        const float PlateReach = 0.95f, Sinks = 0.09f, OpenTime = 0.16f, OpenAngle = 74f, FlareTime = 0.4f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Violet = new Color(0.66f, 0.38f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] StrikePlate _target;
        [SerializeField] Renderer _heart;

        [Tooltip("The two halves of the shell; they turn about their own origin, away from each other.")]
        [SerializeField] Transform[] _halves = new Transform[2];

        [Tooltip("Where one stands; it goes down a little.")]
        [SerializeField] Transform _plate;

        MendState _state;
        MaterialPropertyBlock _block;
        Vector3 _plateRest;
        float _open;
        float _sinceStood = float.PositiveInfinity;
        float _refused;

        /// <summary>Somebody stands on the plate, or did a moment ago.</summary>
        public bool IsOpen => _sinceStood <= _config.ShellGrace;

        public int TimesDone => _state.Times;
        public Vector3 PlateAt => _plate.position;
        public Vector3 TargetAt => _target.transform.position;

        void Awake()
        {
            _state = new MendState(_config.MendAfter);
            _block = new MaterialPropertyBlock();
            _plateRest = _plate.localPosition;
            _target.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_target != null)
            {
                _target.Struck -= OnStruck;
            }
        }

        void OnStruck(StrikePlate target, HitInfo hit)
        {
            if (!IsOpen || !hit.IsEcho || !_state.IsWhole)
            {
                // Open, but it was a living blade: the heart flares violet, for that is what it wants.
                _refused = IsOpen && !hit.IsEcho ? 1f : 0f;
                PracticeCheer.Refuse(_heart.bounds.center, hit, Violet);
                return;
            }

            _state.Break();
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.7f, worldPos: _heart.bounds.center);
            PracticeCheer.Show(_heart.bounds.center, hit.AttackerIndex, 2.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _state.Tick(dt);
            _sinceStood += dt;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (PracticeNear.Is(player, _plate.position, PlateReach) && player.IsGrounded)
                {
                    if (_sinceStood > 0.5f)
                    {
                        SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.35f, worldPos: _plate.position, pitch: 1.3f);
                    }

                    _sinceStood = 0f;
                }
            }

            _refused = Mathf.MoveTowards(_refused, 0f, dt / FlareTime);
            _open = Mathf.MoveTowards(_open, IsOpen ? 1f : 0f, dt / OpenTime);
            _plate.localPosition = _plateRest + Vector3.down * (Sinks * _open);
            for (int i = 0; i < _halves.Length; i++)
            {
                _halves[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? 1f : -1f) * OpenAngle * InkUi.InOut(_open));
            }

            float shine = _state.IsWhole ? Mathf.Max(_open, _refused) : 0.1f;
            _block.SetColor(ColorId, Violet * (1f + 0.7f * _refused));
            _block.SetFloat(AlphaId, Mathf.Lerp(0.25f, 1f, shine));
            _heart.SetPropertyBlock(_block);
        }
    }
}
