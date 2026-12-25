using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The second root's job (<see cref="RunnerChase"/>): an echo in the players' own cloak runs round the bridge with the root's loose
    /// end at its wrist. Each time they have it between them, a coil comes off the bollard.
    /// </summary>
    public sealed class BridgeRunner : MonoBehaviour, IHittable
    {
        const float LeapHigh = 3.4f, BlowReach = 2.3f;
        static readonly Color Pale = new Color(0.86f, 0.74f, 1f), Gold = new Color(1f, 0.82f, 0.45f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] CapitalConfig _config;
        [SerializeField] CapitalIsle _isle;

        [Tooltip("The ring's middle at the height of its floor, the radius of its middle line and half its width (m).")]
        [SerializeField] Vector3 _middle;
        [SerializeField] float _radius = 12.2f;
        [SerializeField] float _half = 2.9f;

        [Tooltip("The bollard's top: how high above the floor a leap over the middle has to go (m).")]
        [SerializeField] float _over = 3.4f;

        [Tooltip("The coils round the bollard; the last goes first.")]
        [SerializeField] GameObject[] _coils = Array.Empty<GameObject>();

        [Tooltip("The runner itself, and the wrist that the root holds.")]
        [SerializeField] Transform _body;
        [SerializeField] Animator _animator;
        [SerializeField] Transform _wrist;
        [SerializeField] LineRenderer _tether;

        [SerializeField] AnimationClip _run;
        [SerializeField] AnimationClip _jog;
        [SerializeField] AnimationClip _breath;
        [SerializeField] AnimationClip _strike;
        [SerializeField] AnimationClip _hit;
        [SerializeField] AnimationClip _air;
        [SerializeField] AnimationClip _held;

        [Tooltip("Where in the strike it draws back, hits and stands open (0 to 1).")]
        [SerializeField] float _drawn = 0.3f;
        [SerializeField] float _struck = 0.52f;

        [Tooltip("While the bell among these rings, it runs faster.")]
        [SerializeField] GuardPost[] _guests = Array.Empty<GuardPost>();

        [Tooltip("Who comes once it has been caught once.")]
        [SerializeField] GuardPost _later;

        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        readonly List<RunnerChase.Hunter> _hunters = new List<RunnerChase.Hunter>();
        readonly Dictionary<PlayerController, (Vector3 at, float still)> _seen = new Dictionary<PlayerController, (Vector3, float)>();
        readonly HashSet<PlayerController> _struckNow = new HashSet<PlayerController>();
        RunnerChase _chase;
        ClipPoser _poser;
        RunnerState _was;
        float _time, _angleWas, _jerk, _gone;
        bool _blowDone;

        public RunnerChase Chase => _chase ??= new RunnerChase(_config, _radius, 0f);
        public bool IsFoe => true;
        public Vector3 At => _body.position;

        void Awake()
        {
            _poser = new ClipPoser(_animator, "Bridge Runner");
        }

        void Start()
        {
            Present(0f);
        }

        void OnDestroy() => _poser?.Destroy();

        /// <summary>Degrees round the ring; 0 is east, growing towards the north.</summary>
        float AngleOf(Vector3 at) => Mathf.Repeat(Mathf.Atan2(at.z - _middle.z, at.x - _middle.x) * Mathf.Rad2Deg, 360f);

        Vector3 Place(float angle, float out_ = 0f)
        {
            float turn = angle * Mathf.Deg2Rad;
            return _middle + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (_radius + out_);
        }

        bool OnRing(Vector3 at)
        {
            Vector3 off = at - _middle;
            float out_ = new Vector2(off.x, off.z).magnitude - _radius;
            return Mathf.Abs(out_) < _half + 1.2f && Mathf.Abs(off.y) < 3f;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            Look(dt);
            if (Chase.State != RunnerState.Held)
            {
                Chase.Tick(dt, _hunters, _joinManager.Players.Count < 2, BellRings());
            }

            if (Chase.State != _was)
            {
                Changed();
            }

            if (Chase.State == RunnerState.Strikes && !_blowDone && Chase.Share > 0.3f)
            {
                _blowDone = true;
                Strike();
            }

            Present(dt);
        }

        void Look(float dt)
        {
            _hunters.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                if (player.IsDead || !OnRing(at))
                {
                    _seen.Remove(player);
                    continue;
                }

                float still = _seen.TryGetValue(player, out (Vector3 at, float still) last) && (at - last.at).sqrMagnitude < 0.04f ? last.still + dt : 0f;
                _seen[player] = (still > 0f ? last.at : at, still);
                _hunters.Add(new RunnerChase.Hunter(AngleOf(at), still));
            }

            // Alone, one's echo is the other side.
            if (_joinManager.Players.Count < 2)
            {
                foreach (EchoGhost echo in FindObjectsByType<EchoGhost>(FindObjectsSortMode.None))
                {
                    if (OnRing(echo.transform.position))
                    {
                        _hunters.Add(new RunnerChase.Hunter(AngleOf(echo.transform.position), 0f));
                    }
                }
            }
        }

        bool BellRings()
        {
            foreach (GuardPost post in _guests)
            {
                foreach (Enemy guest in post.Alive)
                {
                    if (guest != null && !guest.IsDead && guest.IsSwinging && guest.name == "Tollbell")
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        void Changed()
        {
            _was = Chase.State;
            _time = 0f;
            _blowDone = false;
            switch (_was)
            {
                case RunnerState.AtBay:
                    SoundPlayer.PlayCue(lib => lib.Windup, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: At);
                    StarFlash.Spawn(_glintMaterial, At + Vector3.up * 1.9f, 0.9f, _config.BayTime * 0.8f, StarHue.Gold);
                    break;
                case RunnerState.Strikes:
                    SoundPlayer.PlayCue(lib => lib.Heavy, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: At);
                    break;
                case RunnerState.Leaps:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.6f, pitchJitter: 0.08f, cooldown: 0.05f, worldPos: At);
                    break;
            }
        }

        void Strike()
        {
            _struckNow.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 way = player.transform.position - At;
                way.y = 0f;
                if (!player.IsDead && way.magnitude < BlowReach && _struckNow.Add(player))
                {
                    player.ReceiveHit(new IncomingHit(_config.RunnerDamage, way.sqrMagnitude < 0.01f ? _body.forward : way.normalized, 7f, true, Parried));
                }
            }
        }

        void Parried() => Caught(-_body.forward);

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!Chase.CanBeCaught)
            {
                // Only an echo: from behind, the blade goes through.
                return false;
            }

            Caught(hit.Direction);
            return true;
        }

        void Caught(Vector3 direction)
        {
            if (!Chase.Catch())
            {
                return;
            }

            _jerk = 1f;
            CameraShake.Add(0.45f);
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            ShardBurst.Spawn(_debrisMaterial, At + Vector3.up, direction + Vector3.up, Pale, Gold, 22, 6f, 0.2f);
            if (Chase.Coils < _coils.Length)
            {
                Vector3 coil = _coils[Chase.Coils].transform.position;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 round = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                    ShardBurst.Spawn(_debrisMaterial, coil + round * 5.4f, round + Vector3.up, Pale, Gold, 8, 5f, 0.26f);
                }
            }

            if (Chase.State == RunnerState.Held)
            {
                _isle.LoosenNext();
            }
            else if (_later != null)
            {
                _later.Call();
            }
        }

        void Present(float dt)
        {
            RunnerState state = Chase.State;
            _time += dt;
            _jerk = Mathf.MoveTowards(_jerk, 0f, dt * 1.6f);

            // Where it is, and the way it looks.
            Vector3 at = Place(Chase.Angle), ahead = Place(Chase.Angle + Chase.Way * 6f) - at;
            if (state == RunnerState.Leaps)
            {
                float t = Chase.Share, high = 4f * t * (1f - t);
                if (Chase.Crosses)
                {
                    // Along a chord over the bollard: half way it is right above the middle.
                    float through = Mathf.Cos(t * Mathf.PI);
                    Vector3 start = Place(Chase.Angle - Chase.Way * 180f * t);
                    at = _middle + (start - _middle) * through;
                    ahead = _middle - start;
                    at.y += high * (_over + 2.2f);
                }
                else
                {
                    at.y += high * LeapHigh;
                }
            }
            else if ((state == RunnerState.AtBay || state == RunnerState.Strikes || state == RunnerState.Open) && Nearest(out Vector3 whom))
            {
                ahead = whom - at;
            }

            ahead.y = 0f;
            _body.position = at;
            if (ahead.sqrMagnitude > 0.001f)
            {
                Quaternion turned = Quaternion.LookRotation(ahead);
                _body.rotation = dt <= 0f ? turned : Quaternion.Slerp(_body.rotation, turned, 1f - Mathf.Exp(-14f * dt));
            }

            float along = Mathf.Abs(Mathf.DeltaAngle(_angleWas, Chase.Angle)) * Mathf.Deg2Rad * _radius;
            _angleWas = Chase.Angle;
            float speed = dt > 0f ? along / dt : 0f;
            switch (state)
            {
                case RunnerState.Runs when Chase.Breathes || speed < 0.3f:
                    _poser.Pose(_breath, Mathf.Repeat(_time, _breath.length), 0.2f, dt);
                    break;
                case RunnerState.Runs:
                    AnimationClip gait = speed > 4f ? _run : _jog;
                    _poser.Pose(gait, Mathf.Repeat(_time, gait.length), 0.15f, dt);
                    break;
                case RunnerState.AtBay:
                    _poser.Pose(_strike, _strike.length * _drawn * Mathf.SmoothStep(0f, 1f, Chase.Share * 1.6f), 0.12f, dt);
                    break;
                case RunnerState.Strikes:
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(_drawn, _struck, Chase.Share), 0f, dt);
                    break;
                case RunnerState.Open:
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(_struck, 0.86f, Chase.Share), 0f, dt);
                    break;
                case RunnerState.Reels:
                    _poser.Pose(_hit, _hit.length * Mathf.Min(1f, Chase.Share * 1.2f), 0.05f, dt);
                    break;
                case RunnerState.Leaps:
                    _poser.Pose(_air, Mathf.Repeat(_time, _air.length), 0.1f, dt);
                    break;
                case RunnerState.Held:
                    _poser.Pose(_held, Mathf.Min(_time, _held.length), 0.1f, dt);
                    Fade(dt);
                    break;
            }

            for (int i = 0; i < _coils.Length; i++)
            {
                bool there = i < Chase.Coils;
                if (_coils[i].activeSelf != there)
                {
                    _coils[i].SetActive(there);
                }

                _coils[i].transform.localScale = new Vector3(1f, 1f, 1f) * (1f + 0.03f * _jerk * Mathf.Sin(Time.time * 40f));
            }

            Tie();
        }

        void Fade(float dt)
        {
            // There is no face under the hood, and then there is nobody.
            _gone += dt;
            float left = Mathf.Clamp01(1f - (_gone - 2.2f) / 1.2f);
            _body.localScale = Vector3.one * Mathf.Max(0.001f, Mathf.SmoothStep(0f, 1f, left));
            if (left <= 0f && _body.gameObject.activeSelf)
            {
                ShardBurst.Spawn(_debrisMaterial, At + Vector3.up, Vector3.up, Pale, Gold, 30, 5f, 0.2f);
                _body.gameObject.SetActive(false);
                _tether.enabled = false;
                enabled = false;
            }
        }

        bool Nearest(out Vector3 whom)
        {
            whom = default;
            float best = float.MaxValue;
            foreach (PlayerController player in _joinManager.Players)
            {
                float far = (player.transform.position - At).sqrMagnitude;
                if (!player.IsDead && far < best)
                {
                    best = far;
                    whom = player.transform.position;
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>The root's loose end runs from the bollard to its wrist, slack along the ring's inner edge.</summary>
        void Tie()
        {
            int count = _tether.positionCount;
            Vector3 hand = _wrist.position;
            float angle = AngleOf(At);
            Vector3 from = Place(angle - Chase.Way * 55f, -_radius + 5.2f) + Vector3.up * (0.4f - 0.9f * (Chase.Coils > 0 ? 0f : 1f));
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                Vector3 point = Vector3.Lerp(from, hand, t);
                point.y -= Mathf.Sin(t * Mathf.PI) * (0.9f - 0.7f * _jerk);
                point.y = Mathf.Max(point.y, _middle.y + 0.1f);
                point += Vector3.up * (Mathf.Sin(t * 14f - Time.time * 9f) * 0.06f * Mathf.Sin(t * Mathf.PI));
                _tether.SetPosition(i, point);
            }
        }
    }
}
