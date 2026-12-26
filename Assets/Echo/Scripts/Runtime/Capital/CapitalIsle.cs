using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The crown's isle hangs in the sky on three roots. Each one that lets go comes down on the lake, the isle sinks a step, the way on is
    /// free, and the camera looks up once to see it. Whoever still fought at that root is gone with it: nobody is struck while they look.
    /// </summary>
    public sealed class CapitalIsle : MonoBehaviour, IStageWork
    {
        const int Roots = 3;

        /// <summary>Until the root has struck the lake along its whole length, and then long enough to see how huge it is (N252) (s).</summary>
        const float LooksFor = 5.3f;

        /// <summary>The last time the picture stays until the isle lies still: so long after it has locked (s).</summary>
        const float LooksAfterLock = 1.1f;

        /// <summary>The heavy sound of its landing groans for so long before the blow (s).</summary>
        const float Groans = 2.6f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] CapitalLook _look;
        [SerializeField] RootFall _fall;
        [SerializeField] Material _debrisMaterial;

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

        [Tooltip("With this, it waits until these are beaten: they stand still for it.")]
        [SerializeField] GuardPost _lookAfter;

        [Header("Where it meets the lake: the middle of its shore, and half of how wide and how long it is (m)")]
        [SerializeField] Vector3 _shore = new Vector3(0f, 0f, 212f);
        [SerializeField] Vector2 _shoreReach = new Vector2(28f, 37f);

        [Serializable]
        public sealed class HeldBy
        {
            public GameObject[] Models = Array.Empty<GameObject>();

            [Tooltip("Along the root that goes next, the lowest it hangs there.")]
            public Vector3[] Line = Array.Empty<Vector3>();

            [Tooltip("Who fights round it, and is gone with it.")]
            public GuardPost[] Guests = Array.Empty<GuardPost>();

            [Tooltip("Who stands on the way that it held shut: they are only there once the camera is back.")]
            public GuardPost[] Next = Array.Empty<GuardPost>();
        }

        Vector3 _place;
        float _height, _from, _sinking = 1f, _since;
        readonly List<GuardPost> _next = new List<GuardPost>();
        bool _seen, _groaned, _landed;
        GameObject _loose;

        /// <summary>How many roots have let go.</summary>
        public int Loose { get; private set; }

        /// <summary>It lies on the water, and one can walk over to it.</summary>
        public bool IsDown => Loose == Roots && _sinking >= 1f;

        public float Height => _height;

        /// <summary>The camera's own looks, one after the other.</summary>
        public CapitalLook Look => _look;

        /// <summary>It has struck the lake for good (N255), and sways there until it locks.</summary>
        public bool HasLanded => Loose == Roots && (_landed || _sinking >= 1f);

        /// <summary>A root has let go: how many it is now.</summary>
        public event Action<int> LetGo;

        /// <summary>The camera looks at it for the first time.</summary>
        public event Action FirstSeen;

        void Awake()
        {
            _place = _isle.position;
            _height = _config.Hangs[0];
            Present();
        }

        /// <summary>How many roots have let go; 4 more once the camera has looked at the isle.</summary>
        const int LookedAt = 4;

        public int Done => Loose + (_seen ? LookedAt : 0);

        /// <summary>It hangs where it came to rest, nobody is left at the roots that are gone, and the way on is free.</summary>
        public void SetDone(int done)
        {
            _seen = (done & LookedAt) != 0;
            Loose = Mathf.Clamp(done & ~LookedAt, 0, Roots);
            for (int i = 0; i < Loose; i++)
            {
                foreach (GuardPost post in _holds[i].Guests)
                {
                    post.SetDone(1);
                    post.enabled = false;
                }

                foreach (GuardPost post in _holds[i].Next)
                {
                    post.gameObject.SetActive(true);
                }
            }

            _sinking = 1f;
            _height = _config.Hangs[Loose];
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
            _sinking = _since = 0f;
            _groaned = _landed = false;
            HeldBy gone = _holds[Loose];
            Loose++;
            Leave(gone.Guests);
            _fall.Begin(gone.Line);
            _next.AddRange(gone.Next);
            CameraShake.Add(0.5f);
            SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.9f, pitchJitter: 0f, cooldown: 0.2f);
            LookOn(gone.Line);
            LetGo?.Invoke(Loose);
        }

        /// <summary>From above the players: the place on the lake where the root strikes, and the isle that comes down behind it.</summary>
        void LookOn(Vector3[] line)
        {
            Transform eye = Camera.main != null ? Camera.main.transform : transform;
            Vector3 from = eye.position + new Vector3(0f, 7f, 2f), isle = _place + Vector3.up * ((_from + _config.Hangs[Loose]) / 2f + 3f);
            Vector3 up = (isle - from).normalized, aim = up;
            float wide = 34f;
            if (line.Length > 0)
            {
                Vector3 strikes = line[line.Length / 2];
                strikes.y = 2f;
                Vector3 down = (strikes - from).normalized;
                aim = up + down;
                wide = Mathf.Clamp(Vector3.Angle(up, down) + 20f, 34f, 62f);
            }

            _look.Watch(from, from + aim.normalized * 60f, wide, Loose == Roots ? _config.SinkTime + _config.LockTime + LooksAfterLock : LooksFor);
        }

        void Leave(GuardPost[] guests)
        {
            foreach (GuardPost post in guests)
            {
                foreach (Enemy guest in post.Alive)
                {
                    if (guest != null && !guest.IsDead)
                    {
                        guest.Dissolve(_debrisMaterial);
                    }
                }

                post.enabled = false;
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!_seen && (_lookAfter == null || _lookAfter.Cleared || !_lookAfter.isActiveAndEnabled))
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (!player.IsDead && (player.transform.position - _lookWhere).sqrMagnitude < _lookNear * _lookNear)
                    {
                        _seen = true;
                        _look.Watch(_lookFrom, _lookAt, _lookWide, 4.5f);
                        FirstSeen?.Invoke();
                        break;
                    }
                }
            }

            if (_next.Count > 0 && !_look.Holds)
            {
                foreach (GuardPost post in _next)
                {
                    post.gameObject.SetActive(true);
                }

                _next.Clear();
            }

            if (_sinking < 1f)
            {
                _since += Time.deltaTime;
                if (Loose == Roots)
                {
                    Land();
                    return;
                }

                // It gives way, falls and is caught.
                _sinking = Mathf.Min(1f, _since / _config.SinkTime);
                _height = Mathf.Lerp(_from, _config.Hangs[Loose], Mathf.SmoothStep(0f, 1f, _sinking));
                Present();
                if (_sinking >= 1f)
                {
                    CameraShake.Add(0.35f);
                }
            }
        }

        /// <summary>Nothing holds it any more: it falls faster and faster, strikes the lake, goes under a little, comes up and locks (N255).</summary>
        void Land()
        {
            _sinking = Mathf.Min(1f, _since / (_config.SinkTime + _config.LockTime));
            _height = Falling(_config, _from, _since);
            if (!_groaned && _since > _config.SinkTime - Groans)
            {
                _groaned = true;
                SoundPlayer.PlayCue(lib => lib.IsleCrash, volume: 1f, pitchJitter: 0f, cooldown: 1f, duckAmbience: true, rank: SoundRank.BossWarning);
            }

            if (!_landed && _since >= _config.SinkTime)
            {
                _landed = true;
                CameraShake.Add(1f);
                CameraShake.AddImpulse(Vector3.down, 1.4f);
                _fall.Land(_shore, _shoreReach);
            }

            Present();
            if (_sinking >= 1f)
            {
                CameraShake.Add(0.45f);
                CameraShake.AddImpulse(Vector3.down, 0.9f);
                SoundPlayer.PlayCue(lib => lib.IsleLock, volume: 1f, pitchJitter: 0f, cooldown: 1f, rank: SoundRank.BossWarning);
                _fall.Settle(_shore, _shoreReach);
            }
        }

        /// <summary>How high the isle is, so long after the last root has let go (m).</summary>
        public static float Falling(CapitalConfig config, float from, float since)
        {
            float down = config.Hangs[Roots];
            if (since < config.SinkTime)
            {
                float t = Mathf.Max(0f, since) / config.SinkTime;
                return Mathf.Lerp(from, down, Mathf.Pow(t, 2.6f));
            }

            float sways = config.LockTime <= 0f ? 1f : Mathf.Clamp01((since - config.SinkTime) / config.LockTime);
            return down - config.LandsUnder * Mathf.Sin(sways * Mathf.PI) * (1f - 0.35f * sways);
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
                    model.transform.localPosition = !sinks ? Vector3.zero : model == _loose ? Vector3.down * RootFall.Drop(_config, _since) : Vector3.up * (_height - _from);
                }
            }

            for (int i = 0; i < _closed.Length; i++)
            {
                _closed[i].SetActive(i >= Loose);
            }
        }
    }
}
