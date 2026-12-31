using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using Echo.Tutorial;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The gate with two discs to practise with, as often as one likes: the one under a diamond rings only from an echo's blow, the
    /// one under a sword only from a living blade (<see cref="BlowMark"/>), and while both ring from the same player the grate sinks. A while later it shuts again.
    /// </summary>
    public sealed class PracticeGate : MonoBehaviour
    {
        const float SinkTime = 0.7f, RiseTime = 0.9f, SwayAngle = 24f, SwayTime = 0.9f;
        const float MarksHigh = 1.15f, MarkSize = 0.85f;

        /// <summary>More of it, and an orange cloak's light would be yellow.</summary>
        const float Glow = 0.15f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("The echo's, then the living one's.")]
        [SerializeField] StrikePlate[] _discs = new StrikePlate[2];
        [SerializeField] Renderer[] _faces = new Renderer[2];

        [Tooltip("The same two lights on the grate.")]
        [SerializeField] Renderer[] _eyes = new Renderer[2];
        [SerializeField] Transform _grate;
        [SerializeField] Collider _blocker;

        [Tooltip("How far the grate sinks (m).")]
        [SerializeField] float _sinks = 3f;

        readonly float[] _sinceStruck = { float.PositiveInfinity, float.PositiveInfinity };
        readonly int[] _struckBy = { -1, -1 };
        readonly BlowMark[] _marks = new BlowMark[2];
        MaterialPropertyBlock _block;
        EchoGateState _state;
        Vector3 _shut;
        float _open;
        float _down;

        public bool IsOpen => _state.IsOpen;

        /// <summary>How often it was opened.</summary>
        public int TimesOpened { get; private set; }

        public Vector3 DiscAt(int disc) => _discs[disc].transform.position;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _state = new EchoGateState(_config.DiscRings);
            _shut = _grate.localPosition;
            foreach (StrikePlate disc in _discs)
            {
                disc.Struck += OnStruck;
            }
        }

        void OnDestroy()
        {
            foreach (StrikePlate disc in _discs)
            {
                if (disc != null)
                {
                    disc.Struck -= OnStruck;
                }
            }
        }

        void OnStruck(StrikePlate disc, HitInfo hit)
        {
            int index = Array.IndexOf(_discs, disc);
            _sinceStruck[index] = 0f;
            if (_state.IsOpen)
            {
                return;
            }

            Vector3 at = _faces[index].bounds.center;
            if (!_state.Strike(index, hit.IsEcho, hit.AttackerIndex))
            {
                PracticeCheer.Refuse(at, hit, InkUi.Cream);
                return;
            }

            _struckBy[index] = hit.AttackerIndex;
            bool echoed = index == EchoGateState.Echoed;
            SoundPlayer.PlayCue(lib => echoed ? lib.BellWest : lib.BellEast, volume: 0.6f, pitchJitter: 0f, worldPos: at);
            if (_state.IsOpen)
            {
                TimesOpened++;
                _open = 0f;
                _blocker.enabled = false;
                CameraShake.Add(0.2f);
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.8f, worldPos: _grate.position);
                PracticeCheer.Show(_blocker.bounds.center, hit.AttackerIndex, 3f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _state.Tick(dt);
            if (_state.IsOpen)
            {
                _open += dt;
                if (_open >= _config.GateStaysOpen && !PracticeNear.Anybody(_joinManager, _blocker.transform.position, _config.MendRoom + 1f))
                {
                    _state = new EchoGateState(_config.DiscRings);
                    _blocker.enabled = true;
                    SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, worldPos: _grate.position);
                }
            }

            _down = Mathf.MoveTowards(_down, _state.IsOpen ? 1f : 0f, dt / (_state.IsOpen ? SinkTime : RiseTime));
            _grate.localPosition = _shut + Vector3.down * (_sinks * InkUi.InOut(_down));
            for (int i = 0; i < _discs.Length; i++)
            {
                _sinceStruck[i] += dt;
                float t = Mathf.Clamp01(_sinceStruck[i] / SwayTime);
                _faces[i].transform.parent.localRotation = Quaternion.Euler(SwayAngle * (1f - t) * (1f - t) * Mathf.Sin(t * Mathf.PI * 5f), 0f, 0f);
                float ringing = _state.Ringing(i);
                Color light = BlowMark.Of(_struckBy[i], ringing);
                Light(_faces[i], light, Mathf.Lerp(0.62f, 1f, ringing), 1f + Glow * ringing);
                Light(_eyes[i], light, Mathf.Lerp(0.3f, 1f, ringing), 1f + Glow * ringing);
                _marks[i] ??= new BlowMark(_discs[i].transform, MarkSize);
                _marks[i].Tick(dt, !_state.IsOpen, _faces[i].transform.parent.position + Vector3.up * MarksHigh, i == EchoGateState.Echoed, light, _state.IsOpen ? 0f : ringing);
            }
        }

        void Light(Renderer part, Color color, float alpha, float strength)
        {
            _block.SetColor(ColorId, color * strength);
            _block.SetFloat(AlphaId, alpha);
            part.SetPropertyBlock(_block);
        }
    }
}
