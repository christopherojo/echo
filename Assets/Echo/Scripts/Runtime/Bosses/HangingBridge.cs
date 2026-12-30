using System.Collections.Generic;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A rope bridge on the way to the Cablewright. It has come down and hangs from the far side of a cleft; its cable still runs to
    /// a loose pin. Every blow that drives the pin in hauls the bridge up a step, and nailed fast it holds: what a pin is for is
    /// seen here before it is needed. A second one hangs on a <see cref="RunawayWinch"/> instead of a pin, which winds it up.
    /// </summary>
    public sealed class HangingBridge : MonoBehaviour, IStageWork, IRiddle
    {
        [SerializeField] CablewrightConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] WrightPinBody _pin;

        [Tooltip("Winds it up instead of a pin.")]
        [SerializeField] RunawayWinch _winch;

        [Tooltip("Where the pin stands, on the floor.")]
        [SerializeField] Vector3 _pinAt;

        [Tooltip("Where its two ends lie once it is up.")]
        [SerializeField] Vector3 _near, _far;

        [Tooltip("Tops of the posts at either end: near west, near east, far west, far east.")]
        [SerializeField] Vector3[] _posts = new Vector3[0];

        [Tooltip("From the near end to the far one.")]
        [SerializeField] Transform[] _planks = new Transform[0];
        [SerializeField] Material _cableMaterial;
        [SerializeField] Material _debrisMaterial;

        // Half a plank's rope span across, and a hand rope's height over the planks (m).
        const float Aside = 1.05f, Hand = 1.15f;
        static readonly Color Gold = new Color(1f, 0.84f, 0.45f);

        readonly WrightPin _state = new WrightPin();
        readonly List<Vector3> _line = new List<Vector3>();
        WrightCable[] _ropes;
        Collider[] _floor;
        float _up, _speed;

        /// <summary>It can be walked on.</summary>
        public bool IsUp { get; private set; }

        /// <summary>0: it hangs. 1: it is up.</summary>
        public float Raised => _up;
        public WrightPin Pin => _state;
        public WrightPinBody PinBody => _pin;
        public RunawayWinch Winch => _winch;

        public int Done => IsUp ? 1 : 0;

        public void SetDone(int done)
        {
            if (done > 0)
            {
                Finish();
                IsUp = true;
                Walkable(true);
            }
        }

        /// <summary>One that hangs on a winch is that one's work.</summary>
        public bool IsSolved => _winch != null || IsUp || _state.State == PinState.Nailed;
        public Vector3 Place => _pinAt;

        /// <summary>Its pin goes in all the way at one blow, and hauls it up.</summary>
        public void Solve()
        {
            if (!IsSolved)
            {
                Drive(_state.Needed, Vector3.forward);
            }
        }

        void Awake()
        {
            _ropes = new[] { Rope("Haul", 0.075f), Rope("Fall West", 0.05f), Rope("Fall East", 0.05f), Rope("Hand West", 0.045f), Rope("Hand East", 0.045f) };
            _floor = System.Array.ConvertAll(_planks, plank => plank.GetComponentInChildren<Collider>());
            _state.Throw(new Vector2(_pinAt.x, _pinAt.z), Vector2.up, 0f, _config.BridgeNotches);
            _state.Fly(0f);
        }

        void Start()
        {
            if (_pin != null)
            {
                _pin.Own(Hammered);
            }

            Walkable(IsUp);
            Lay();
        }

        WrightCable Rope(string name, float radius) => new WrightCable(transform, name, _cableMaterial, radius);

        void OnDestroy()
        {
            foreach (WrightCable rope in _ropes)
            {
                rope.Destroy();
            }
        }

        bool Hammered(HitInfo hit)
        {
            if (_state.State != PinState.Stuck)
            {
                return false;
            }

            Drive(hit.IsHeavy ? 2 : 1, hit.Direction);
            return true;
        }

        void Drive(int notches, Vector3 along)
        {
            bool nailed = _state.Hammer(notches);
            Vector3 at = _pin.Eye;
            BossSounds.Do(lib => nailed ? lib.WrightPinFast : lib.WrightPinBlow, at, 0.9f, nailed ? 1f : 0.85f + 0.4f * _state.Depth);
            BossSounds.Do(lib => lib.WrightStrain, _posts[0], 0.8f);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - along * 0.4f, Gold, Color.white, nailed ? 26 : 9, nailed ? 7f : 4.5f, nailed ? 0.2f : 0.12f);
            Echo.CameraRig.CameraShake.Add(nailed ? 0.4f : 0.12f);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (!IsUp && SomebodyIsAcross())
            {
                // They came to themselves again over there.
                Finish();
            }

            Rise(dt);
            if (_pin != null)
            {
                Vector3 pull = _posts[0] - _pinAt;
                pull.y = 0f;
                _pin.Stand(_pinAt, pull.normalized, _state.Depth, _state.State == PinState.Stuck, dt);
                _pin.Tick(dt);
            }

            Lay();
        }

        void Finish()
        {
            _state.Hammer(_state.Needed);
            _up = 1f;
            if (_winch != null)
            {
                _winch.Finish();
            }
        }

        /// <summary>How far whatever hauls it has come (0 to 1).</summary>
        float Goal => _winch != null ? _winch.Hauled : _state.Depth;

        void Rise(float dt)
        {
            if (IsUp)
            {
                return;
            }

            // Hauled up with a jerk, and it swings a little past where it will hang.
            _speed += ((Goal - _up) * _config.BridgePull - _speed * _config.BridgeDrag) * dt;
            _up = Mathf.Clamp01(_up + _speed * dt);
            if (Goal < 1f || _up < 0.995f)
            {
                return;
            }

            _up = 1f;
            IsUp = true;
            Walkable(true);
            BossSounds.Do(lib => lib.BridgeUp, _near, 1f);
            Echo.CameraRig.CameraShake.Add(0.35f);
            foreach (float side in new[] { -1f, 0f, 1f })
            {
                ShardBurst.Spawn(_debrisMaterial, _near + Vector3.right * side, Vector3.up, new Color(0.62f, 0.45f, 0.33f), new Color(0.86f, 0.8f, 0.74f), 5, 3f, 0.12f);
            }
        }

        bool SomebodyIsAcross()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && player.IsGrounded && player.transform.position.z > _far.z + 1f && player.transform.position.y > _far.y - 1f)
                {
                    return true;
                }
            }

            return false;
        }

        void Walkable(bool on)
        {
            foreach (Collider plank in _floor)
            {
                plank.enabled = on;
            }
        }

        /// <summary>A place on it, from its near end (0) to its far one (1).</summary>
        Vector3 On(float t)
        {
            Vector3 whole = _near - _far;
            var level = new Vector3(whole.x, 0f, whole.z);
            float angle = 74f * (1f - Mathf.SmoothStep(0f, 1f, _up));
            Vector3 way = Quaternion.AngleAxis(angle, Vector3.Cross(level, Vector3.down)) * level;
            way.y += whole.y * _up;
            float from = 1f - t, sag = Mathf.Lerp(0.3f, 0.95f, Mathf.Sin(_up * Mathf.PI));
            // Hanging, it leans against the rock and bellies a little.
            return _far + way * from + Vector3.down * (sag * 4f * t * from * Mathf.Cos(angle * Mathf.Deg2Rad)) + Vector3.back * (0.35f * Mathf.Sin(from * Mathf.PI) * (1f - _up));
        }

        void Lay()
        {
            int count = _planks.Length;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 along = On(t + 0.02f) - On(t - 0.02f);
                _planks[i].SetPositionAndRotation(On(t), Quaternion.LookRotation(along, Vector3.Cross(along, Vector3.right)));
            }

            Quaternion end = _planks[0].rotation;
            Vector3 foot = On(0f), hand = end * Vector3.up * Hand;
            Draw(0, _winch != null ? _winch.Head : _pin.Eye, _posts[0], 0.12f);
            Draw(1, _posts[0], foot + Vector3.left * Aside, 0.25f * (1f - _up));
            Draw(2, _posts[1], foot + Vector3.right * Aside, 0.25f * (1f - _up));
            for (int side = 0; side < 2; side++)
            {
                // The hand ropes run from the far posts along it, to the near posts once it is up.
                _line.Clear();
                Vector3 aside = (side == 0 ? Vector3.left : Vector3.right) * Aside;
                for (int i = 0; i <= 14; i++)
                {
                    float t = 1f - i / 14f;
                    Vector3 over = Quaternion.Lerp(Quaternion.identity, end, 1f - _up) * Vector3.up * (Hand - 0.35f * Mathf.Sin(t * Mathf.PI));
                    _line.Add(Vector3.Lerp(On(t) + aside + over, _posts[2 + side], Mathf.Pow(t, 6f)));
                }

                _line[14] = Vector3.Lerp(foot + aside + hand, _posts[side], Mathf.SmoothStep(0.6f, 1f, _up) * _up);
                _ropes[3 + side].Show(_line);
            }
        }

        void Draw(int rope, Vector3 a, Vector3 b, float sag)
        {
            _line.Clear();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                _line.Add(Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t)));
            }

            _ropes[rope].Show(_line);
        }
    }
}
