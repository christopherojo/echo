using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// What the whole valley shows of <see cref="Morning"/>: arches rise out of the deep, the violet haze draws back from a slope, the
    /// kite climbs with one ribbon more, and the camera leans over to look. There are no words for it.
    /// </summary>
    public sealed class ValleyMorning : MonoBehaviour, IStageWork
    {
        const int MostClear = 6;
        static readonly int Tangle = Shader.PropertyToID("_EchoTangle"), Clear = Shader.PropertyToID("_EchoClear"), ClearCount = Shader.PropertyToID("_EchoClearCount");
        const float KiteAside = 1.7f;
        static readonly Color Pale = new Color(0.95f, 0.88f, 1f), Gold = new Color(1f, 0.86f, 0.6f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;

        [Tooltip("Where each home's haze draws back from.")]
        [SerializeField] Vector3[] _homes = Array.Empty<Vector3>();

        [Tooltip("The bridge's arches from the near bank on, standing where they belong; what the valley remembers of them; and their floors.")]
        [SerializeField] Transform[] _arches = Array.Empty<Transform>();
        [SerializeField] GameObject[] _ghosts = Array.Empty<GameObject>();
        [SerializeField] Collider[] _decks = Array.Empty<Collider>();

        [Tooltip("The kite at its lowest, and its ribbons, one for each home.")]
        [SerializeField] Transform _kite;
        [SerializeField] Transform[] _ribbons = Array.Empty<Transform>();

        [Tooltip("The haze: its colour, and how much of the land's own it takes (alpha).")]
        [SerializeField] Color _tangle = new Color(0.92f, 0.82f, 1f, 0.76f);
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _moteMaterial;

        readonly Vector4[] _clear = new Vector4[MostClear];
        Morning _morning;
        LightStream _stream;
        Vector3[] _stand;
        Vector3 _kiteLow;
        float[] _risen;
        float _lean;
        float _light;
        Vector3 _lightFrom;

        public Morning Morning => _morning ??= new Morning(_config, _homes.Length, _arches.Length);
        public ValleyConfig Config => _config;

        /// <summary>Whether the kite hangs at the bell; at the very beginning it is still in its maker's hands.</summary>
        public bool KiteHangs
        {
            set => _kite.gameObject.SetActive(value);
        }

        public Vector3 KitePlace => _kiteLow;

        /// <summary>The last haze is gone as well: the morning has come to its end.</summary>
        public bool IsDay { get; private set; }

        const int HomeBits = 4, HomeMask = (1 << HomeBits) - 1, DayBit = 1 << 28;

        /// <summary>The homes at rest in their order, four bits for each (0: none), and whether it is day.</summary>
        public int Done
        {
            get
            {
                int done = IsDay ? DayBit : 0;
                for (int home = 0; home < _homes.Length; home++)
                {
                    int stretch = Morning.Stretch(home);
                    done |= stretch < 0 ? 0 : home + 1 << stretch * HomeBits;
                }

                return done;
            }
        }

        public void SetDone(int done)
        {
            for (int stretch = 0; stretch < _homes.Length; stretch++)
            {
                int home = (done >> stretch * HomeBits & HomeMask) - 1;
                if (home < 0 || home >= _homes.Length)
                {
                    break;
                }

                Morning.Settle(home);
            }

            for (int i = 0; i < _arches.Length; i++)
            {
                if (Morning.Arch(i) >= 1f)
                {
                    _risen[i] = 1f;
                    _arches[i].gameObject.SetActive(true);
                    _ghosts[i].SetActive(false);
                    Stand(i, true);
                }
            }

            if ((done & DayBit) != 0)
            {
                Dawn(_homes.Length > 0 ? _homes[0] : transform.position);
                _light = 1000f;
            }

            Show(0f);
        }

        void Awake()
        {
            _stream = new LightStream(transform, _moteMaterial, 220);
            _stand = Array.ConvertAll(_arches, arch => arch.position);
            _risen = new float[_arches.Length];
            _kiteLow = _kite.position;
            Show(0f);
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(Tangle, Vector4.zero);
            Shader.SetGlobalFloat(ClearCount, 0f);
        }

        /// <summary>This home has what it was missing. What is left of its people goes to the bridge.</summary>
        public void Rest(int home, ValleyPerson person)
        {
            if (!Morning.Rest(home))
            {
                return;
            }

            _lean = Morning.ArchesFrom - 0.6f;
            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.7f, pitchJitter: 0f, cooldown: 0.2f, worldPos: _homes[home]);
            if (person != null)
            {
                person.Finish();
                person.LetGo(_config.FinishTime);
            }

            StartCoroutine(Flow(home, person));
        }

        System.Collections.IEnumerator Flow(int home, ValleyPerson person)
        {
            yield return new WaitForSeconds(_config.FinishTime - 0.25f);
            Vector3 from = person != null ? person.Heart : _homes[home] + Vector3.up;
            int each = _arches.Length / _homes.Length, first = Morning.Stretch(home) * each;
            for (int i = 0; i < each; i++)
            {
                _stream.Flow(from, 0.5f, Deck(first + i), 2.4f, _config.StreamTime + 0.25f + i * _config.ArchGap, 44, Pale, Gold);
            }
        }

        /// <summary>The haze goes from everywhere, starting here: at the very end.</summary>
        public void Dawn(Vector3 from)
        {
            IsDay = true;
            _lightFrom = from;
        }

        Vector3 Deck(int arch) => _decks[arch].bounds.center;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Morning.Tick(Time.deltaTime);
            _stream.Tick(Time.deltaTime);
            Show(Time.deltaTime);
            Lean(Time.deltaTime);
        }

        /// <summary>One can walk on it, and its sides hold whoever does.</summary>
        void Stand(int arch, bool stands)
        {
            _decks[arch].enabled = stands;
            foreach (Transform side in _decks[arch].transform)
            {
                side.gameObject.SetActive(stands);
            }
        }

        void Show(float dt)
        {
            for (int i = 0; i < _arches.Length; i++)
            {
                float share = Morning.Arch(i);
                if (share <= 0f && _risen[i] <= 0f)
                {
                    // Only the stretch that the next home gives is remembered.
                    _ghosts[i].SetActive(i / (_arches.Length / _homes.Length) == Morning.AtRest);
                    _arches[i].gameObject.SetActive(false);
                    Stand(i, false);
                    continue;
                }

                if (_risen[i] <= 0f)
                {
                    _ghosts[i].SetActive(true);
                    _arches[i].gameObject.SetActive(true);
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.7f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: Deck(i));
                }

                // Up a little too far, and it settles.
                float t = share - 1f, up = 1f + 2.2f * t * t * t + 1.2f * t * t;
                _arches[i].position = _stand[i] + Vector3.down * (15f * (1f - up));
                if (share >= 1f && _risen[i] < 1f)
                {
                    Stand(i, true);
                    _ghosts[i].SetActive(false);
                    CameraShake.Add(0.16f);
                    ShardBurst.Spawn(_debrisMaterial, Deck(i), Vector3.up, Pale, Gold, 18, 5f, 0.22f);
                }

                _risen[i] = share;
            }

            float kite = Morning.Kite, now = Time.time;
            // Out of the camera's way, too: it looks over the bell at whoever is on the bridge.
            _kite.position = _kiteLow + new Vector3(KiteAside * kite + Mathf.Sin(now * 0.7f) * (0.25f + 0.3f * kite), _config.KiteRise * kite + Mathf.Sin(now * 1.1f) * 0.25f, 0f);
            _kite.rotation = Quaternion.Euler(8f, 0f, Mathf.Lerp(34f, -6f, kite / _homes.Length) + Mathf.Sin(now * 0.9f) * (3f + 2f * kite));
            for (int i = 0; i < _ribbons.Length; i++)
            {
                _ribbons[i].localScale = new Vector3(1f, Mathf.Clamp01(kite - i), 1f);
                _ribbons[i].gameObject.SetActive(kite - i > 0.01f);
                _ribbons[i].rotation = Quaternion.Euler(0f, 0f, 10f * (i - 1) + Mathf.Sin(now * 1.6f + i * 1.3f) * 9f);
            }

            int count = 0;
            for (int i = 0; i < _homes.Length; i++)
            {
                float share = Morning.Clear(i);
                if (share > 0f)
                {
                    float reach = _config.ClearReach * (1f - (1f - share) * (1f - share));
                    _clear[count++] = new Vector4(_homes[i].x, _homes[i].y, _homes[i].z, reach);
                }
            }

            if (IsDay)
            {
                _light += dt * 26f;
                _clear[count++] = new Vector4(_lightFrom.x, _lightFrom.y, _lightFrom.z, _light);
            }

            Shader.SetGlobalVector(Tangle, new Vector4(_tangle.r, _tangle.g, _tangle.b, _tangle.a));
            Shader.SetGlobalVectorArray(Clear, _clear);
            Shader.SetGlobalFloat(ClearCount, count);
        }

        /// <summary>The camera looks over to the arches while they rise.</summary>
        void Lean(float dt)
        {
            if (_lean <= 0f)
            {
                return;
            }

            _lean -= dt;
            if (_lean <= 0f)
            {
                int each = _arches.Length / _homes.Length, first = (Morning.AtRest - 1) * each;
                MechanismCameraFocus.Play(this, (Deck(first) + Deck(first + each - 1)) / 2f, _config.LeanTime, _config.LeanWeight);
            }
        }
    }
}
