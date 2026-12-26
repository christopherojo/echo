using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// A slab that stands at the edge of the one pan and falls across to the other once both hang still for good, so that whoever was over
    /// there doesn't have to walk back round the whole square.
    /// </summary>
    public sealed class PanBridge : MonoBehaviour
    {
        const float FallTime = 0.75f;
        static readonly Color Pale = new Color(0.9f, 0.86f, 0.98f), Dusty = new Color(0.66f, 0.58f, 0.78f);

        [Tooltip("Turns about its foot: upright as it stands in the scene, and lying after a quarter turn about its own z.")]
        [SerializeField] Transform _slab;

        [Tooltip("What one walks on, once it lies.")]
        [SerializeField] Collider _floor;

        [Tooltip("What shuts the edges of both pans there until then.")]
        [SerializeField] GameObject[] _shut = System.Array.Empty<GameObject>();
        [SerializeField] Material _debrisMaterial;

        Quaternion _upright;
        float _time = -1f;

        public bool Lies => _time >= FallTime;

        void Awake()
        {
            _upright = _slab.localRotation;
            _floor.enabled = false;
        }

        public void Fall()
        {
            if (_time < 0f)
            {
                _time = 0f;
                SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.6f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _slab.position, pitch: 1.3f);
            }
        }

        /// <summary>It fell long ago.</summary>
        public void Lie()
        {
            _time = FallTime;
            _slab.localRotation = _upright * Quaternion.Euler(0f, 0f, -90f);
            Open();
        }

        void Open()
        {
            _floor.enabled = true;
            foreach (GameObject wall in _shut)
            {
                wall.SetActive(false);
            }
        }

        void Update()
        {
            if (_time < 0f || Lies || GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            float t = Mathf.Clamp01(_time / FallTime);
            _slab.localRotation = _upright * Quaternion.Euler(0f, 0f, -90f * t * t);
            if (!Lies)
            {
                return;
            }

            Open();
            CameraShake.Add(0.35f);
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.8f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _slab.position);
            ShardBurst.Spawn(_debrisMaterial, _floor.bounds.center + Vector3.up * 0.6f, Vector3.up, Pale, Dusty, 24, 5f, 0.2f);
        }
    }
}
