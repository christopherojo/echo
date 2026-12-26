using Echo.CameraRig;
using Echo.Level;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>A gate barred with <see cref="Timber"/>: each stroke jolts the bar and lets the half it went into sag; once it is through, both drop and the leaves swing open.</summary>
    public sealed class TimberGate : MonoBehaviour, IStageWork
    {
        [SerializeField] GreenwoodConfig _config;
        [SerializeField] Timber _timber;

        [Tooltip("The bar's halves, each with its origin at its bracket.")]
        [SerializeField] Transform[] _bars = new Transform[0];

        [Tooltip("The leaves, each with its origin at its hinge, and how far each swings (degrees).")]
        [SerializeField] Transform[] _leaves = new Transform[0];
        [SerializeField] float[] _swings = new float[0];
        [SerializeField] Collider _block;

        Quaternion[] _shut;
        Quaternion[] _lies;
        Vector3[] _places;
        float _jolt;
        float _open;

        public bool IsOpen => !_block.enabled;

        public int Done => IsOpen || _timber.IsFelled ? 1 : 0;

        public void SetDone(int done)
        {
            _jolt = 0f;
            _open = 1f;
            _block.enabled = false;
            Pose();
        }

        void Awake()
        {
            _shut = System.Array.ConvertAll(_leaves, leaf => leaf.localRotation);
            _lies = System.Array.ConvertAll(_bars, bar => bar.localRotation);
            _places = System.Array.ConvertAll(_bars, bar => bar.position);
            _timber.Cut += Jolt;
            _timber.Felled += Jolt;
        }

        void OnDestroy()
        {
            _timber.Cut -= Jolt;
            _timber.Felled -= Jolt;
        }

        void Jolt() => _jolt = 1f;

        void Update()
        {
            if (Session.GamePause.IsPaused || _open >= 1f)
            {
                return;
            }

            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.deltaTime / 0.35f);
            if (_timber.IsFelled)
            {
                float before = _open;
                _open = Mathf.Min(1f, _open + Time.deltaTime / _config.SwingTime);
                _block.enabled = _open < 0.45f;
                if (before < 0.3f && _open >= 0.3f)
                {
                    CameraShake.Add(0.3f);
                }
            }

            Pose();
        }

        void Pose()
        {
            // The halves are on the ground before the leaves have moved far.
            float fall = Mathf.Clamp01(_open / 0.3f);
            for (int i = 0; i < _bars.Length; i++)
            {
                float sag = i < 2 && _timber.CutsOn(i) > 0 ? 9f : 0f;
                _bars[i].localRotation = _lies[i] * Quaternion.Euler(0f, 0f, -sag - 24f * fall + 5f * _jolt * Mathf.Sin(_jolt * 30f));
                _bars[i].position = _places[i] + Vector3.down * (1.15f * fall * fall) + Vector3.back * (0.3f * fall);
            }

            for (int i = 0; i < _leaves.Length; i++)
            {
                float away = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, _open));
                _leaves[i].localRotation = _shut[i] * Quaternion.Euler(0f, _swings[i] * away + (i % 2 == 0 ? 1.5f : -1.5f) * _jolt * Mathf.Sin(_jolt * 24f), 0f);
            }
        }
    }
}
