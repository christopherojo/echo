using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The crown's isle hangs in the sky on three roots. Each one that lets go slides into the lake, the isle comes down a step, the
    /// way on is free, and the camera looks up once to see it.
    /// </summary>
    public sealed class CapitalIsle : MonoBehaviour
    {
        const int Roots = 3;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] CapitalLook _look;

        [Tooltip("The isle, standing in the scene where it ends up.")]
        [SerializeField] Transform _isle;

        [Tooltip("What only hangs under it in the air, and the piece of lake that its place is until then.")]
        [SerializeField] GameObject[] _airborne = Array.Empty<GameObject>();

        [Tooltip("The roots that hold it: at first, after the first has let go, and after the second. The first model of each is the next to go.")]
        [SerializeField] HeldBy[] _holds = Array.Empty<HeldBy>();

        [Tooltip("What closes the way until each root has let go.")]
        [SerializeField] GameObject[] _closed = Array.Empty<GameObject>();

        [Header("The first look")]
        [SerializeField] Vector3 _lookFrom;
        [SerializeField] Vector3 _lookAt;
        [SerializeField] float _lookWide = 42f;
        [Tooltip("As soon as somebody is this near to here (m).")]
        [SerializeField] Vector3 _lookWhere;
        [SerializeField] float _lookNear = 7f;

        [Serializable]
        public sealed class HeldBy
        {
            public GameObject[] Models = Array.Empty<GameObject>();
        }

        Vector3 _place;
        float _height, _from, _sinking = 1f;
        bool _seen;
        GameObject _loose;

        /// <summary>How many roots have let go.</summary>
        public int Loose { get; private set; }

        /// <summary>It lies on the water, and one can walk over to it.</summary>
        public bool IsDown => Loose == Roots && _sinking >= 1f;

        public float Height => _height;

        /// <summary>A root has let go: how many it is now.</summary>
        public event Action<int> LetGo;

        void Awake()
        {
            _place = _isle.position;
            _height = _config.Hangs[0];
            Present();
        }

        /// <summary>The next root lets go.</summary>
        public void LoosenNext()
        {
            if (Loose >= Roots)
            {
                return;
            }

            _loose = _holds[Loose].Models.Length > 0 ? _holds[Loose].Models[0] : null;
            _from = _height;
            _sinking = 0f;
            Loose++;
            CameraShake.Add(0.5f);
            SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.9f, pitchJitter: 0f, cooldown: 0.2f);
            Transform eye = Camera.main != null ? Camera.main.transform : transform;
            // From above the players, half way down between where it was and where it goes.
            Vector3 from = eye.position + new Vector3(0f, 5f, 2f);
            _look.Show(from, _place + Vector3.up * ((_from + _config.Hangs[Loose]) / 2f + 3f), 34f, 3.4f);
            LetGo?.Invoke(Loose);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!_seen)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (!player.IsDead && (player.transform.position - _lookWhere).sqrMagnitude < _lookNear * _lookNear)
                    {
                        _seen = true;
                        _look.Show(_lookFrom, _lookAt, _lookWide, 4.5f);
                        break;
                    }
                }
            }

            if (_sinking < 1f)
            {
                _sinking = Mathf.Min(1f, _sinking + Time.deltaTime / _config.SinkTime);
                // It gives way, falls and is caught.
                _height = Mathf.Lerp(_from, _config.Hangs[Loose], Mathf.SmoothStep(0f, 1f, _sinking));
                Present();
                if (_sinking >= 1f)
                {
                    CameraShake.Add(Loose == Roots ? 0.7f : 0.35f);
                }
            }
        }

        void Present()
        {
            _isle.position = _place + Vector3.up * _height;
            bool sinks = _sinking < 1f, down = Loose == Roots && !sinks;
            foreach (GameObject part in _airborne)
            {
                part.SetActive(!down);
            }

            // While it sinks, what held it before gives with it; what holds it then is drawn for its new height.
            int holds = sinks ? Loose - 1 : Loose;
            for (int i = 0; i < _holds.Length; i++)
            {
                foreach (GameObject model in _holds[i].Models)
                {
                    model.SetActive(i == holds);
                    model.transform.localPosition = !sinks ? Vector3.zero : model == _loose ? Vector3.down * (70f * _sinking * _sinking) : Vector3.up * (_height - _from);
                }
            }

            for (int i = 0; i < _closed.Length; i++)
            {
                _closed[i].SetActive(i >= Loose);
            }
        }
    }
}
