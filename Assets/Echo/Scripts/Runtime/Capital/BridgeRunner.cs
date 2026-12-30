using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The second root's job (<see cref="RunnerChase"/>): an echo in the players' own cloak runs round the bridge with the root's loose
    /// end at its wrist. It never runs for long: it turns on one of them with a row of blows. Every blow of theirs that reaches it loosens a
    /// coil on the bollard, and most of them land after a parry, after a miss of its own, or when they have it between them (N253). Lights run
    /// from its wrist to the root, so that one sees what hangs on what; and if nobody finds out how to catch it, two of light do it first.
    /// </summary>
    public sealed class BridgeRunner : MonoBehaviour, IHittable, IStageWork, IRiddle
    {
        const float LeapHigh = 3.4f, BlowReach = 2.3f;

        /// <summary>What the clips were made for (m/s): they are played as fast as it really runs, or its feet would slide.</summary>
        const float RunClipSpeed = 7f, JogClipSpeed = 4.5f;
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
        [SerializeField] AnimationClip _roll;

        [Tooltip("Where in the strike it draws back, hits and stands open (0 to 1).")]
        [SerializeField] float _drawn = 0.3f;
        [SerializeField] float _struck = 0.52f;

        [Tooltip("While the bell among these rings, it runs faster.")]
        [SerializeField] GuardPost[] _guests = Array.Empty<GuardPost>();

        [Tooltip("Who comes once it has been caught once.")]
        [SerializeField] GuardPost _later;

        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        readonly List<RunnerChase.Hunter> _hunters = new List<RunnerChase.Hunter>();
        readonly Dictionary<PlayerController, (Vector3 at, float still)> _seen = new Dictionary<PlayerController, (Vector3, float)>();
        readonly HashSet<PlayerController> _struckNow = new HashSet<PlayerController>();
        RunnerChase _chase;
        ClipPoser _poser;
        RunnerState _was;
        readonly MeshRenderer[] _guides = new MeshRenderer[2];
        readonly float[] _guideAt = new float[2];
        MaterialPropertyBlock _block;
        Material _outline, _round;
        MeshRenderer _halo;
        LightWay _bound;
        Vector3[] _slack;
        HitReel[] _reels;
        float _time, _stride, _jerk, _gone, _hunted, _guided, _shines, _flinch, _jolt, _side = 1f;
        int _rolled;
        StarFlash _glint;
        Transform _sword;
        Vector3 _tip, _grip;
        bool _blowDone, _showing, _hasShown, _sprints;

        public RunnerChase Chase => _chase ??= new RunnerChase(_config, _radius, 0f, Environment.TickCount);
        public bool IsFoe => true;
        public Vector3 At => _body.position;

        /// <summary>Two of light show how it is caught.</summary>
        public bool IsShowing => _showing;

        void Awake()
        {
            _poser = new ClipPoser(_animator, "Bridge Runner");
            _block = new MaterialPropertyBlock();
            _outline = KeeperLight.Made(_light, 3, 0.3f, 0.2f, 0.6f);
            _round = KeeperLight.Made(_light, 1, 0.25f, 0f, 0.15f);
            for (int i = 0; i < _guides.Length; i++)
            {
                _guides[i] = KeeperLight.Shape(transform, $"Shows It {i}", _outline, KeeperLight.Figure);
                _guides[i].enabled = false;
            }

            _halo = KeeperLight.Halo(transform, "Runner Light", _round);
            _bound = LightWay.Create(transform, "What It Is Bound To", _light, 2.6f, 5f, 0.75f);
            _slack = new Vector3[_tether.positionCount];
            _reels = Array.ConvertAll(_coils, coil => new HitReel(coil, white: 0.6f));
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            FindBlade();
        }

        /// <summary>Its sword's two ends: the hand is at the grip, and the parry sign gathers at the other one.</summary>
        void FindBlade()
        {
            foreach (MeshFilter part in _animator.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name.StartsWith("Greatsword") && part.sharedMesh != null)
                {
                    Bounds bounds = part.sharedMesh.bounds;
                    Vector3 size = bounds.size, along = Vector3.zero;
                    int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
                    along[axis] = size[axis] / 2f;
                    _sword = part.transform;
                    Vector3 hand = _sword.InverseTransformPoint(_sword.parent.position);
                    _tip = bounds.center + along;
                    _grip = bounds.center - along;
                    if ((_grip - hand).sqrMagnitude > (_tip - hand).sqrMagnitude)
                    {
                        (_tip, _grip) = (_grip, _tip);
                    }

                    return;
                }
            }
        }

        void Start()
        {
            Chase.Chain.Set();
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            Destroy(_outline);
            Destroy(_round);
        }

        public int Done => Chase.State == RunnerState.Held ? 1 : 0;

        /// <summary>It is gone, and the root with it.</summary>
        public void SetDone(int done)
        {
            Chase.Finish();
            _was = RunnerState.Held;
            foreach (GameObject coil in _coils)
            {
                coil.SetActive(false);
            }

            BeGone();
        }

        public bool IsSolved => Chase.State == RunnerState.Held;
        Vector3 IRiddle.Place => _middle;

        /// <summary>All its coils spring off at once, and it is held.</summary>
        public void Solve()
        {
            if (IsSolved)
            {
                return;
            }

            for (int i = 0; i < Chase.Coils && i < _coils.Length; i++)
            {
                Spring(_coils[i].transform.position);
            }

            Chase.Finish();
            _flinch = _jerk = 1f;
            CameraShake.Add(0.45f);
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            _isle.LoosenNext();
        }

        void BeGone()
        {
            _body.gameObject.SetActive(false);
            _tether.enabled = _halo.enabled = false;
            if (_glint != null)
            {
                _glint.Hide();
            }

            _bound.Wanted = 0f;
            foreach (MeshRenderer guide in _guides)
            {
                guide.enabled = false;
            }

            enabled = false;
        }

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
            ShowHow(dt);
            if (Chase.State != RunnerState.Held)
            {
                Chase.OnlyRuns = _showing;
                Chase.Fighters = Difficulty.Bodies(_joinManager.Players.Count);
                Chase.Tick(BossNumbers.Clock(dt, Chase.Tell), _hunters, Standing < 2, BellRings());
            }

            if (Chase.State != _was)
            {
                Changed();
            }

            if (Chase.Rolled != _rolled)
            {
                // It can roll twice running, so its state alone doesn't tell.
                _rolled = Chase.Rolled;
                SoundPlayer.PlayCue(lib => lib.Roll, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: At);
            }

            if (!_blowDone && (Chase.State == RunnerState.Strikes && Chase.Share >= RunnerChase.StrikesAt || Chase.State == RunnerState.Lunges && Chase.Share >= RunnerChase.LungesAt))
            {
                _blowDone = true;
                Strike();
            }

            Present(dt);
        }

        /// <summary>After its pose: the same parry sign as everybody's.</summary>
        void LateUpdate()
        {
            if (_sword != null)
            {
                Vector3 tip = _sword.TransformPoint(_tip);
                ParryCue.Show(_glint, tip, BossNumbers.RealTime(Chase.TimeToBlow, Chase.Tell), from: _sword.TransformPoint(_grip));
            }
        }

        /// <summary>Players who are really there and on their feet: what takes two pairs of hands asks here, not the difficulty.</summary>
        int Standing
        {
            get
            {
                int standing = 0;
                foreach (PlayerController player in _joinManager.Players)
                {
                    standing += player.IsDead ? 0 : 1;
                }

                return standing;
            }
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
            if (Standing < 2)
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

        /// <summary>
        /// Once, if they run after it for long without catching it: two of light come from far along the ring, one from each side, and stand
        /// before it and behind it. It answers them as it would answer the players: that is the whole trick.
        /// </summary>
        void ShowHow(float dt)
        {
            bool none = Chase.Coils == _config.Coils && Chase.Loosened <= 0f && Chase.State != RunnerState.Held;
            if (!_showing)
            {
                _hunted += _hunters.Count > 0 && none ? dt : 0f;
                if (_hasShown || !none || _hunted < _config.ShownAfter || Chase.State != RunnerState.Runs)
                {
                    FadeGuides(dt);
                    return;
                }

                _showing = _hasShown = true;
                _guided = 0f;
                for (int i = 0; i < 2; i++)
                {
                    _guideAt[i] = Chase.Angle + (i == 0 ? 110f : -110f);
                }

                SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.6f, pitchJitter: 0f, cooldown: 0.2f, worldPos: At);
            }

            _guided += dt;
            for (int i = 0; i < 2; i++)
            {
                float off = Mathf.DeltaAngle(_guideAt[i], Chase.Angle), stops = 2.4f / _radius * Mathf.Rad2Deg;
                // Never past it: one comes from before it and the other one from behind.
                float step = _config.ShownSpeed * dt / _radius * Mathf.Rad2Deg;
                _guideAt[i] += Mathf.Sign(off) * Mathf.Min(step, Mathf.Max(0f, Mathf.Abs(off) - stops));
                _hunters.Add(new RunnerChase.Hunter(Mathf.Repeat(_guideAt[i], 360f), 0f));
                Vector3 at = Place(_guideAt[i]), look = At - at;
                look.y = 0f;
                _guides[i].transform.SetPositionAndRotation(at + Vector3.up * (0.05f * Mathf.Abs(Mathf.Sin(_guided * 9f))), look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : _guides[i].transform.rotation);
                KeeperLight.Shine(_guides[i], _block, KeeperLight.Warm, KeeperLight.WarmPale, 1.7f * Mathf.Clamp01(_guided * 2f));
            }

            _shines = 1.7f;
            _showing = none && _guided < 12f && Chase.State != RunnerState.Leaps && Chase.State != RunnerState.Reels;
        }

        void FadeGuides(float dt)
        {
            if (!_guides[0].enabled)
            {
                return;
            }

            _shines = Mathf.MoveTowards(_shines, 0f, dt * 2.5f);
            foreach (MeshRenderer guide in _guides)
            {
                KeeperLight.Shine(guide, _block, KeeperLight.Warm, KeeperLight.WarmPale, _shines);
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
                case RunnerState.Baulks:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.35f, pitchJitter: 0.1f, cooldown: 0.1f, worldPos: At);
                    break;
                case RunnerState.Comes:
                    // It digs its heels in, and comes.
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.06f, cooldown: 0.1f, worldPos: At);
                    break;
                case RunnerState.Draws:
                case RunnerState.Feints:
                    BossSounds.Warn(lib => lib.DoubleTell, At, pitch: 1.08f + 0.1f * Chase.Blow);
                    break;
                case RunnerState.Lunges:
                    BossSounds.Do(lib => lib.LungeHeavy, At, 0.85f, 0.95f);
                    break;
                case RunnerState.AtBay:
                    BossSounds.Warn(lib => lib.DoubleTell, At);
                    break;
                case RunnerState.Strikes:
                    BossSounds.Do(lib => lib.Heavy, At, 0.8f, 0.84f);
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
                // Whoever has got behind it is out of its way.
                bool ahead = way.sqrMagnitude < 0.6f || Vector3.Dot(_body.forward, way.normalized) > -0.25f;
                if (!player.IsDead && ahead && way.magnitude < BlowReach && _struckNow.Add(player))
                {
                    float before = player.Life.Health.Current;
                    player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.RunnerDamage), way.sqrMagnitude < 0.01f ? _body.forward : way.normalized, 7f, true, Parried, from: At));
                    if (player.Life.Health.Current < before)
                    {
                        Chase.Land();
                    }
                }
            }
        }

        void Parried() => Caught(-_body.forward, true);

        public bool ReceiveHit(in HitInfo hit)
        {
            // In the middle of a leap it is only an echo: the blade goes through.
            int coils = Chase.Coils;
            if (!Chase.CanBeStruck)
            {
                return false;
            }

            Caught(hit.Direction, false, hit.IsChargedHeavy ? 2 : 1);
            if (Chase.Coils == coils)
            {
                SwordSounds.Hit(hit, At + Vector3.up);
            }

            return true;
        }

        void Caught(Vector3 direction, bool parried = false, int blows = 1)
        {
            int coils = Chase.Coils;
            if (!Chase.Catch(parried, blows))
            {
                return;
            }

            _flinch = 1f;
            if (parried && Chase.State == RunnerState.Lunges)
            {
                // Only this blow is stopped: the sword springs back a little, and it goes on.
                _jolt = 1f;
                _jerk = Mathf.Max(_jerk, 0.25f);
                CameraShake.Add(0.12f);
                ShardBurst.Spawn(_debrisMaterial, At + Vector3.up * 1.1f, direction + Vector3.up * 0.5f, Pale, Gold, 6, 4f, 0.12f);
                return;
            }

            if (Chase.Coils == coils)
            {
                // It gives a little: the next coil hangs looser with every blow.
                _jerk = Mathf.Max(_jerk, 0.45f);
                _reels[Mathf.Clamp(coils - 1, 0, _reels.Length - 1)].Hit(0f);
                CameraShake.Add(parried ? 0.3f : 0.15f);
                ShardBurst.Spawn(_debrisMaterial, At + Vector3.up * 1.1f, direction + Vector3.up * 0.5f, Pale, Gold, parried ? 14 : 9, 5f, 0.15f);
                return;
            }

            _jerk = 1f;
            foreach (HitReel reel in _reels)
            {
                reel.Hit(0f);
            }

            CameraShake.Add(0.45f);
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _middle);
            ShardBurst.Spawn(_debrisMaterial, At + Vector3.up, direction + Vector3.up, Pale, Gold, 22, 6f, 0.2f);
            GreenCore.Spill(_debrisMaterial, At + Vector3.up, direction + Vector3.up, 4, 6f, 0.18f);
            if (Chase.Coils < _coils.Length)
            {
                Spring(_coils[Chase.Coils].transform.position);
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

        /// <summary>A coil comes off the bollard.</summary>
        void Spring(Vector3 coil)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 round = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                ShardBurst.Spawn(_debrisMaterial, coil + round * 5.4f, round + Vector3.up, Pale, Gold, 8, 5f, 0.26f);
            }
        }

        void Present(float dt)
        {
            RunnerState state = Chase.State;
            _time += dt;
            _jerk = Mathf.MoveTowards(_jerk, 0f, dt * 1.6f);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt / 0.22f);
            _jolt = Mathf.MoveTowards(_jolt, 0f, dt / 0.16f);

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
            else if (state == RunnerState.Comes || state == RunnerState.Draws || state == RunnerState.Feints || state == RunnerState.Lunges)
            {
                ahead = Mathf.Abs(Chase.Along(Chase.Aim)) > 0.4f ? Place(Chase.Aim) - at : _body.forward;
            }
            else if ((state == RunnerState.Baulks || state == RunnerState.AtBay || state == RunnerState.Strikes || state == RunnerState.Open) && Nearest(out Vector3 whom))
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

            switch (state)
            {
                case RunnerState.Baulks:
                    // It stops short and looks at whoever bars its way.
                    _poser.Pose(_hit, _hit.length * Mathf.Min(0.45f, Chase.Share * 0.6f), 0.08f, dt);
                    break;
                case RunnerState.Runs when Mathf.Abs(Chase.Pace) < 0.5f:
                    _poser.Pose(_breath, Mathf.Repeat(_time, _breath.length), 0.2f, dt);
                    break;
                case RunnerState.Runs:
                case RunnerState.Comes:
                    Stride(dt);
                    break;
                case RunnerState.Draws:
                    // From the end of its last blow it swings straight back for the next one.
                    float drawn = Mathf.SmoothStep(0f, 1f, Chase.Share * 1.5f);
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(Chase.Blow > 0 ? _struck : 0f, _drawn, drawn), 0.12f, dt);
                    break;
                case RunnerState.Feints:
                    // The sword goes up as for a blow, and stays there.
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(_struck, _drawn, Mathf.SmoothStep(0f, 1f, Chase.Share * 1.9f)), 0.12f, dt);
                    break;
                case RunnerState.Rolls:
                    _poser.Pose(_roll, _roll.length * Mathf.Lerp(0.05f, 1f, Chase.Share), 0.05f, dt);
                    break;
                case RunnerState.Lunges:
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(_drawn, _struck, Mathf.Clamp01(Chase.Share * 1.4f) - 0.35f * Mathf.Sin(_jolt * Mathf.PI)), 0f, dt);
                    break;
                case RunnerState.AtBay:
                    _poser.Pose(_strike, _strike.length * _drawn * Mathf.SmoothStep(0f, 1f, Chase.Share * 1.6f), 0.12f, dt);
                    break;
                case RunnerState.Strikes:
                    _poser.Pose(_strike, _strike.length * Mathf.Lerp(_drawn, _struck, Chase.Share), 0f, dt);
                    break;
                case RunnerState.Open when _flinch > 0f:
                    _poser.Pose(_hit, _hit.length * 0.4f * (1f - _flinch), 0.04f, dt);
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

                // The one that comes off next breathes; all of them wince when it is caught.
                float loose = i == Chase.Coils - 1 ? Chase.Loosened : 0f;
                float breathes = i == Chase.Coils - 1 ? 0.035f * Mathf.Sin(Time.time * (3.2f + 9f * loose)) + 0.13f * loose : 0f;
                _coils[i].transform.localScale = Vector3.one * (1f + breathes - 0.09f * _jerk * _jerk + 0.05f * _jerk * Mathf.Sin(Time.time * 40f));
                _reels[i].Tick(dt);
            }

            Tie();
            Glow(state);
        }

        /// <summary>Its steps are as long as the way it makes: faster, slower, and from a jog into a run and back without a jump.</summary>
        void Stride(float dt)
        {
            float speed = Mathf.Abs(Chase.Pace);
            _sprints = speed > (_sprints ? 4.6f : 5.6f);
            AnimationClip gait = _sprints ? _run : _jog;
            _stride = Mathf.Repeat(_stride + speed / (_sprints ? RunClipSpeed : JogClipSpeed) * dt / gait.length, 1f);
            _poser.Pose(gait, _stride * gait.length, 0.22f, dt);
        }

        /// <summary>Pale while it only runs, glaring when it turns on somebody, gold and beating while a blow would catch it.</summary>
        void Glow(RunnerState state)
        {
            bool caught = Chase.CanBeCaught, over = state == RunnerState.Held;
            float beats = 0.7f + 0.3f * Mathf.Sin(Time.time * 15f);
            KeeperLight.FaceCamera(_halo.transform, At + Vector3.up * 1.05f, caught ? 4.4f : 2.6f, -0.3f);
            KeeperLight.Shine(_halo, _block, caught ? KeeperLight.Warm : KeeperLight.Violet, caught ? KeeperLight.WarmPale : KeeperLight.Pale, over ? 0f : caught ? 1.5f * beats : Chase.IsAngry ? 1.15f : 0.45f);
            _bound.Wanted = over ? 0f : 1f;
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
                BeGone();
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
            // It rolls past them and back: the loose end swings round after it.
            _side = Mathf.MoveTowards(_side, Chase.Way, Time.deltaTime * 5f);
            Vector3 from = Place(angle - _side * 55f, -_radius + 5.2f) + Vector3.up * (0.4f - 0.9f * (Chase.Coils > 0 ? 0f : 1f));
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                Vector3 point = Vector3.Lerp(from, hand, t);
                point.y -= Mathf.Sin(t * Mathf.PI) * (0.9f - 0.7f * _jerk);
                point.y = Mathf.Max(point.y, _middle.y + 0.1f);
                point += Vector3.up * (Mathf.Sin(t * 14f - Time.time * 9f) * 0.06f * Mathf.Sin(t * Mathf.PI));
                _tether.SetPosition(i, point);
                _slack[count - 1 - i] = point;
            }

            _bound.Lead(_slack);
        }
    }
}
