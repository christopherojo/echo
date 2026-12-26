using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Ice that holds a <see cref="Winch"/> fast. A sword only chips it; once whoever guards the hall is beaten it cracks,
    /// sinks into itself and leaves puddles, and the levers are free.
    /// </summary>
    public sealed class WinchIce : MonoBehaviour
    {
        [Tooltip("The ice round each lever, and round the wheel.")]
        [SerializeField] Transform[] _ice = new Transform[0];

        [Tooltip("In the same order: what is left on the ground.")]
        [SerializeField] Transform[] _puddles = new Transform[0];
        [SerializeField] Material _debrisMaterial;

        static readonly Color Bright = new Color(0.86f, 0.97f, 1f);
        static readonly Color Deep = new Color(0.45f, 0.72f, 0.9f);

        Vector3[] _whole;
        Vector3[] _pool;
        Vector3[] _rest;
        float _time;
        float _length = 1f;
        float _drip;
        float _shake;
        bool _melting;

        public bool IsMelting => _melting && !IsGone;
        public bool IsGone { get; private set; }

        /// <summary>The levers come free a little before the last of it has run off.</summary>
        public bool IsLoose => IsGone || _melting && _time > _length * 0.7f;

        void Awake()
        {
            _whole = System.Array.ConvertAll(_ice, ice => ice.localScale);
            _rest = System.Array.ConvertAll(_ice, ice => ice.localPosition);
            _pool = System.Array.ConvertAll(_puddles, puddle => puddle.localScale);
            foreach (Transform puddle in _puddles)
            {
                puddle.gameObject.SetActive(false);
            }
        }

        /// <summary>It melted long ago: only the puddles are left.</summary>
        public void BeGone()
        {
            _melting = true;
            IsGone = true;
            foreach (Transform ice in _ice)
            {
                ice.gameObject.SetActive(false);
            }

            foreach (Transform puddle in _puddles)
            {
                puddle.gameObject.SetActive(true);
            }
        }

        /// <summary>It is as whole as it was: whoever guards the hall is back.</summary>
        public void Freeze()
        {
            _melting = IsGone = false;
            _time = _drip = _shake = 0f;
            for (int i = 0; i < _ice.Length; i++)
            {
                _ice[i].gameObject.SetActive(true);
                _ice[i].localPosition = _rest[i];
                _ice[i].localScale = _whole[i];
            }

            for (int i = 0; i < _puddles.Length; i++)
            {
                _puddles[i].gameObject.SetActive(false);
                _puddles[i].localScale = _pool[i];
            }
        }

        /// <summary>A blow on it: splinters, and it holds.</summary>
        public void Chip(Vector3 at)
        {
            _shake = 0.18f;
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.55f, pitchJitter: 0.08f, cooldown: 0.08f, worldPos: at);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, Bright, Deep, 9, 4.5f, 0.12f);
            CameraShake.Add(0.08f);
        }

        /// <param name="length">How long it takes to melt (s).</param>
        public void Melt(float length)
        {
            if (_melting)
            {
                return;
            }

            _melting = true;
            _length = Mathf.Max(0.1f, length);
            SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 1f, pitchJitter: 0f, cooldown: 0.05f, worldPos: transform.position);
            CameraShake.Add(0.35f);
            foreach (Transform ice in _ice)
            {
                ShardBurst.Spawn(_debrisMaterial, ice.position + Vector3.up * 0.4f, Vector3.up, Bright, Deep, 20, 5.5f, 0.2f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused || IsGone)
            {
                return;
            }

            float dt = Time.deltaTime;
            _shake = Mathf.Max(0f, _shake - dt);
            if (!_melting)
            {
                for (int i = 0; i < _ice.Length; i++)
                {
                    _ice[i].localPosition = _rest[i] + Vector3.right * (0.025f * Mathf.Sin(_shake * 90f) * Mathf.Clamp01(_shake * 8f));
                }

                return;
            }

            _time += dt;
            float u = Mathf.Clamp01(_time / _length);
            _drip += dt;
            bool drips = _drip > 0.05f;
            _drip = drips ? 0f : _drip;
            for (int i = 0; i < _ice.Length; i++)
            {
                // It thins first, then goes down fast.
                float left = 1f - u * u * (3f - 2f * u);
                Vector3 whole = _whole[i];
                _ice[i].localScale = new Vector3(whole.x * Mathf.Lerp(0.55f, 1f, left), whole.y * Mathf.Max(0.02f, left), whole.z * Mathf.Lerp(0.55f, 1f, left));
                if (i < _puddles.Length)
                {
                    _puddles[i].gameObject.SetActive(true);
                    _ice[i].position = Vector3.Lerp(_puddles[i].position, transform.TransformPoint(_rest[i]), left);
                    _puddles[i].localScale = _pool[i] * Mathf.SmoothStep(0.05f, 1f, u);
                }

                if (drips && left > 0.1f)
                {
                    Vector3 from = _ice[i].position + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.8f) * left, Random.Range(-0.7f, 0f));
                    ShardBurst.Spawn(_debrisMaterial, from, Vector3.down, Bright, Deep, 2, 1.6f, 0.07f);
                }
            }

            if (u >= 1f)
            {
                IsGone = true;
                foreach (Transform ice in _ice)
                {
                    ice.gameObject.SetActive(false);
                }
            }
        }
    }
}
