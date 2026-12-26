using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The double door in the north arch of the Guard-lord's court: she goes in and out through it, bursts it open for the
    /// duel, and once she is beaten it stands open with light round it. Its two leaves swing toward the court.
    /// </summary>
    public sealed class GuardLordDoor : MonoBehaviour
    {
        [Tooltip("Turn about their own Y at the hinge: left, right as seen from the court.")]
        [SerializeField] Transform[] _leaves;
        [SerializeField] Collider _block;

        [Tooltip("The lit edge of the opening: on once the way is free.")]
        [SerializeField] GameObject _light;

        [Tooltip("Open this far (degrees).")]
        [SerializeField] float _angle = 104f;

        [Tooltip("Swinging open or shut by hand (degrees per second), and burst open.")]
        [SerializeField] float _swing = 150f;
        [SerializeField] float _burst = 900f;
        [SerializeField] Material _splinters;

        static readonly Color Wood = new Color(0.62f, 0.42f, 0.28f);

        float _open;
        float _speed;
        float _shaking;

        /// <summary>Which way it is going, or has gone.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How far open it is (0 to 1).</summary>
        public float Share => _open / _angle;

        void Awake() => Light(false);

        /// <summary>Swings open or shut, as somebody goes through.</summary>
        public void Swing(bool open)
        {
            if (IsOpen == open)
            {
                return;
            }

            IsOpen = open;
            _speed = _swing;
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.1f, worldPos: transform.position);
        }

        /// <summary>It has stood open for a long time.</summary>
        public void StandOpen()
        {
            IsOpen = true;
            _open = _angle;
        }

        /// <summary>Something stirs behind it: the shut leaves jump in their hinges for this long (s).</summary>
        public void Rattle(float seconds) => _shaking = seconds;

        /// <summary>Thrown open from behind.</summary>
        public void Burst()
        {
            IsOpen = true;
            _speed = _burst;
            _shaking = 0f;
            SoundPlayer.PlayCue(lib => lib.Breach, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position, duckAmbience: true);
            CameraShake.Add(0.7f);
            ShardBurst.Spawn(_splinters, transform.position + Vector3.up * 1.4f, new Vector3(0f, 0.4f, -1f).normalized, Wood, Color.white, 26, 8f, 0.22f);
        }

        public void Light(bool on) => _light.SetActive(on);

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _open = Mathf.MoveTowards(_open, IsOpen ? _angle : 0f, _speed * Time.deltaTime);
            _shaking = Mathf.Max(0f, _shaking - Time.deltaTime);
            float jump = _shaking > 0f && !IsOpen ? 2.6f * Mathf.Max(0f, Mathf.Sin(Time.time * 38f)) * Mathf.Max(0f, Mathf.Sin(Time.time * 9f)) : 0f;
            for (int i = 0; i < _leaves.Length; i++)
            {
                // The left leaf hangs at its left end and swings clockwise as seen from above, the right one the other way.
                _leaves[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * (_open + jump), 0f);
            }

            _block.enabled = _open < _angle * 0.5f;
        }
    }
}
