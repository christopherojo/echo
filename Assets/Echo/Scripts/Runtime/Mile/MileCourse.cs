using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// The race over the couriers' road. When everybody stands in the start gate three lamps light one after the other, the gate drops, and all
    /// run at once, each with their own clock. Whoever falls stands at the last place they reached a moment later and the clock goes on. A
    /// violet courier runs ahead at the pace of the next better medal. The first bronze opens the way on (<see cref="SealGate"/>).
    /// </summary>
    public sealed class MileCourse : MonoBehaviour
    {
        const float LightSize = 0.34f, LightOver = 2.1f, LightApart = 0.5f, Beside = 0.3f, BackFrom = 2f, SpringCalls = 8f;
        const float BellSway = 26f, BellSwayTime = 2.2f, CourierFades = 0.6f, CourierStays = 2.5f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color LampColor = new Color(1f, 0.78f, 0.36f), GoColor = new Color(0.55f, 1f, 0.6f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("From the start gate to the ground before the bell; whoever falls comes back to the last one they reached.")]
        [SerializeField] Vector3[] _places = Array.Empty<Vector3>();

        [Tooltip("Places on the two branches of the fork.")]
        [SerializeField] CourseRest[] _rests = Array.Empty<CourseRest>();

        [Header("Start")]
        [Tooltip("The ground behind the start gate: its middle, and half its size along x and z (m).")]
        [SerializeField] Vector3 _startAt;
        [SerializeField] Vector2 _startHalf = new Vector2(2.1f, 2.6f);

        [Tooltip("Where each of them stands who comes back to the start.")]
        [SerializeField] Vector3[] _startPlaces = new Vector3[PlayerDeviceRoster.MaxPlayers];
        [SerializeField] Transform _startGate;
        [SerializeField] Collider _startSolid;
        [SerializeField] float _startSinks = 2.9f;
        [SerializeField] Renderer[] _lamps = new Renderer[StartLamps.Count];

        [Header("Bell")]
        [SerializeField] StrikePlate _bell;

        [Tooltip("Swings round its own z.")]
        [SerializeField] Transform _bellSwings;

        [Header("What belongs to it")]
        [SerializeField] MileClock[] _clocks = Array.Empty<MileClock>();
        [SerializeField] Courier _courier;
        [SerializeField] CourierKey[] _courierWay = Array.Empty<CourierKey>();
        [SerializeField] RootKnot _knot;
        [SerializeField] RoadPieces _road;
        [SerializeField] SealGate _gate;
        [SerializeField] RaceMarks _marks;
        [SerializeField] EchoSpring[] _springs = Array.Empty<EchoSpring>();

        sealed class Runner
        {
            public CourseRun Run;
            public HandLight Light;

            /// <summary>How much of the way, by the courier's time for it, lies behind them.</summary>
            public float Share;

            /// <summary>So long has nobody held their controller (s).</summary>
            public float Padless;
        }

        readonly Dictionary<int, Runner> _runners = new Dictionary<int, Runner>();
        readonly RaceLedger _ledger = new RaceLedger();
        StartLamps _lights;
        MedalTimes _medals;
        CourierPath _path;
        CourseRecords _records;
        CourseMusic _music;
        MaterialPropertyBlock _block;
        Vector3 _gateRest;
        float _clock;
        float _gateDown;
        float _sinceRung = float.PositiveInfinity;
        float _sinceGo = float.PositiveInfinity;
        float _courierFor;
        float _sinceCourier;
        bool _isOn;
        CourseMedal _bestOfRace;

        /// <summary>Somebody is on the course.</summary>
        public bool IsOn => _isOn;
        public int LampsLit => _lights.Lit;
        public RaceLedger Ledger => _ledger;
        public MedalTimes Medals => _medals;
        public CourseRecords Records => _records;
        public IReadOnlyList<Vector3> Places => _places;
        public IReadOnlyList<CourseRest> Rests => _rests;
        public Vector3 BellAt => _bell.transform.position;
        public Vector3 StartAt => _startAt;
        public Courier Courier => _courier;

        /// <summary>The time the courier runs for now (s).</summary>
        public float CourierTime => _courierFor;

        /// <summary>This player's run; null until they were seen.</summary>
        public CourseRun RunOf(int player) => _runners.TryGetValue(player, out Runner runner) ? runner.Run : null;
        public bool IsRunning(int player) => RunOf(player)?.Phase == CoursePhase.Running;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _lights = new StartLamps(_config.LampEvery);
            _medals = _config.Medals();
            _path = new CourierPath(_courierWay);
            _records = CourseRecords.Load(CourseRecords.MileKey);
            _music = gameObject.AddComponent<CourseMusic>();
            _gateRest = _startGate.localPosition;
            _bell.Struck += OnBell;
        }

        void Start()
        {
            _courier.Hide();
            foreach (EchoSpring spring in _springs)
            {
                spring.Needed = player => PracticeNear.Is(player, spring.transform.position, SpringCalls);
            }
        }

        void OnDestroy()
        {
            if (_bell != null)
            {
                _bell.Struck -= OnBell;
            }
        }

        /// <summary>The ground on the course's side of the start gate.</summary>
        Vector3 Outside => _startGate.position - _startGate.up * (_startGate.localPosition.y - _gateRest.y) + (_places[1] - _places[0]).normalized * (BackFrom + 0.4f);

        CourseMedal BestSoFar => (CourseMedal)Mathf.Max(_records.Medal, (int)_gate.Board.Best);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            int waiting = 0, missing = 0, running = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                Runner runner = Of(player.PlayerIndex);
                runner.Padless = IsHeld(player) ? 0f : runner.Padless + dt;
                Follow(player, runner, dt);
                CoursePhase phase = runner.Run.Phase;
                running += phase == CoursePhase.Running ? 1 : 0;
                // Nobody waits for whoever lies somewhere or whose controller is gone.
                if (!player.IsDead && IsHeld(player))
                {
                    waiting += phase == CoursePhase.Ready ? 1 : 0;
                    missing += phase == CoursePhase.Ready ? 0 : 1;
                }
            }

            ForgetWhoLeft(dt);
            if (_isOn && running == 0)
            {
                End();
            }

            Lamps(dt, waiting > 0 && missing == 0 && !_isOn);
            if (_isOn)
            {
                _clock += dt;
                Beat();
            }

            RunCourier(dt, waiting > 0 && missing == 0);
            Show(dt);
        }

        /// <summary>Whoever plays no longer has no run, and no light shows them the way.</summary>
        void ForgetWhoLeft(float dt)
        {
            foreach (KeyValuePair<int, Runner> one in _runners)
            {
                if (PracticeNear.Of(_joinManager, one.Key) == null)
                {
                    one.Value.Run.GiveUp();
                    one.Value.Light.Tick(dt, false, one.Value.Run.Back, null);
                }
            }
        }

        Runner Of(int player)
        {
            if (!_runners.TryGetValue(player, out Runner runner))
            {
                _runners[player] = runner = new Runner
                {
                    Run = new CourseRun(_places, _config.PlaceReach, _config.StrayFrom, _config.StrayTime, startsTogether: true, _config.PlacesMissed, _rests),
                    Light = new HandLight(transform, LightSize),
                };
            }

            return runner;
        }

        /// <summary>Somebody plays them.</summary>
        static bool IsHeld(PlayerController player) => player.InputSource != null && (player.InputSource.Devices.Count > 0 || player.InputSource.Scripted != null);

        bool IsInStart(Vector3 at) =>
            Mathf.Abs(at.x - _startAt.x) <= _startHalf.x && Mathf.Abs(at.z - _startAt.z) <= _startHalf.y && Mathf.Abs(at.y - _startAt.y) < 2f;

        void Follow(PlayerController player, Runner runner, float dt)
        {
            CourseRun run = runner.Run;
            bool runs = run.Phase == CoursePhase.Running;
            if (runs && (player.IsDead || run.Time > _config.LongestRun || runner.Padless > _config.StrayTime))
            {
                // Out of this one; their partner runs on.
                run.GiveUp();
                return;
            }

            if (player.IsDead)
            {
                return;
            }

            Vector3 at = player.transform.position;
            if (run.Tick(dt, at, player.IsGrounded, IsInStart(at), beyond: false))
            {
                PracticeCheer.Show(run.Back + Vector3.up * 1.2f, player.PlayerIndex, 1.8f, 1f + 0.06f * run.Reached);
            }

            if (run.Phase == CoursePhase.Running)
            {
                runner.Share = _path.ShareAt(at, runner.Share);
            }
        }

        void Lamps(float dt, bool everybody)
        {
            switch (_lights.Tick(dt, everybody))
            {
                case LampStep.Lit:
                    SoundPlayer.PlayCue(lib => lib.MileLamp(_lights.Lit), volume: 0.8f, pitchJitter: 0f, cooldown: 0f, worldPos: _startAt);
                    break;
                case LampStep.Out:
                    SoundPlayer.PlayCue(lib => lib.Dissolve, volume: 0.35f, worldPos: _startAt);
                    break;
                case LampStep.Go:
                    Go();
                    break;
            }
        }

        void Go()
        {
            int runners = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                Runner runner = player != null ? Of(player.PlayerIndex) : null;
                if (runner == null || player.IsDead || !runner.Run.Begin())
                {
                    continue;
                }

                // Everybody sets out whole and with all their echoes: the time tells how one runs, not what one had left.
                runners++;
                runner.Share = 0f;
                player.FullHeal();
                if (player.TryGetComponent(out EchoCaster caster))
                {
                    caster.Charges.Fill();
                }
            }

            _ledger.Begin(runners);
            _marks.TakeWreath();
            _knot.GrowAgain();
            _road.Begin();
            _music.Begin(_config.BeatVolume);
            _isOn = true;
            _clock = 0f;
            _sinceGo = 0f;
            _bestOfRace = CourseMedal.None;
            _courierFor = _medals.Of(MedalTimes.After(BestSoFar));
            _sinceCourier = 0f;
            SoundPlayer.PlayCue(lib => lib.MileGo, volume: 0.95f, pitchJitter: 0f, cooldown: 0f, worldPos: _startAt);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, worldPos: _startAt);
            CameraShake.Add(0.15f);
        }

        /// <summary>The last of them is over the line or has given up.</summary>
        void End()
        {
            _isOn = false;
            _music.End();
            // Whoever turned round at once hasn't tried.
            if (_bestOfRace == CourseMedal.None && _clock >= _medals.Bronze)
            {
                _medals.Miss();
            }
        }

        void OnBell(StrikePlate bell, HitInfo hit)
        {
            _sinceRung = 0f;
            SoundPlayer.PlayCue(lib => lib.MileBell, volume: 1f, pitchJitter: 0f, worldPos: BellAt);
            int player = hit.AttackerIndex;
            if (!_runners.TryGetValue(player, out Runner runner) || !runner.Run.Finish())
            {
                return;
            }

            float time = runner.Run.Time;
            CourseMedal medal = _medals.For(time);
            SoundPlayer.PlayCue(lib => lib.MileMedal((int)medal), volume: 0.9f, pitchJitter: 0f);
            _bestOfRace = medal > _bestOfRace ? medal : _bestOfRace;
            bool isFirst = _ledger.Ring(player) == 1;
            bool isBest = _records.Enter(player, time);
            if (_records.EnterMedal((int)medal) || isBest)
            {
                _records.Keep(CourseRecords.MileKey);
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.6f, pitchJitter: 0f, pitch: 1.5f); // in the key of the medals
            }

            PracticeCheer.Show(BellAt, player, 4f, 1.3f);
            if (isFirst)
            {
                _marks.Hang(player, medal);
            }

            if (_ledger.First == player)
            {
                _marks.Crown(player);
            }

            _gate.Win(medal, player);
        }

        /// <summary>
        /// Somebody has fallen. True if they stand again: on a run at their last place, and otherwise, under the course, at its start, so that
        /// nobody who gave up on the way stays out there.
        /// </summary>
        public bool PutBack(PlayerController player, bool underCourse)
        {
            CourseRun run = RunOf(player.PlayerIndex);
            bool runs = run != null && run.Phase == CoursePhase.Running;
            if (!runs && !underCourse)
            {
                return false;
            }

            // Two who fall together don't come back into one another.
            Vector3 back = runs ? run.Back + Vector3.right * ((player.PlayerIndex - 1.5f) * Beside) : _startPlaces[player.PlayerIndex];
            PracticeCheer.Show(player.transform.position + Vector3.up * 2f, player.PlayerIndex, 1.4f, 0.7f);
            player.PlaceAt(back);
            PracticeCheer.Show(back + Vector3.up, player.PlayerIndex, 1.8f, 0.8f);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.5f, worldPos: back);
            return true;
        }

        /// <summary>One voice from the start, and one more for each medal whose pace the fastest keeps.</summary>
        void Beat()
        {
            CourseMedal pace = _bestOfRace;
            foreach (Runner runner in _runners.Values)
            {
                CourseMedal keeps = runner.Run.Phase == CoursePhase.Running ? _medals.Pace(runner.Run.Time, runner.Share) : CourseMedal.None;
                pace = keeps > pace ? keeps : pace;
            }

            _music.Keep(1 + (int)pace);
        }

        /// <summary>It stands ready beside them while the lamps light, runs, and waits a moment at the bell.</summary>
        void RunCourier(float dt, bool everybodyReady)
        {
            _sinceCourier += dt;
            float left = _courierFor + CourierStays - _sinceCourier;
            if (_courierFor > 0f && left > 0f)
            {
                CourierPose pose = _path.At(_sinceCourier, _courierFor);
                if (_sinceCourier >= _courierFor)
                {
                    pose = new CourierPose(pose.At, pose.Way, CourierMove.Stand, 0f, 0f);
                }

                _courier.Show(pose, _path.Whole / _courierFor, Mathf.Clamp01(left / CourierFades) * _config.CourierShows, dt);
            }
            else if (everybodyReady && !_isOn)
            {
                CourierPose first = _path.At(0f);
                _courier.Show(new CourierPose(first.At, first.Way, CourierMove.Stand, 0f, 0f), 1f, _config.CourierShows, dt);
            }
            else
            {
                _courier.Hide();
            }
        }

        void Show(float dt)
        {
            _sinceGo += dt;
            _sinceRung += dt;

            // The gate is down as long as anybody runs, and for whoever comes back to it from outside.
            bool down = _isOn || PracticeNear.Anybody(_joinManager, Outside, BackFrom);
            _gateDown = Mathf.MoveTowards(_gateDown, down ? 1f : 0f, dt / (down ? _config.GateDrops : _config.GateDrops * 4f));
            _startGate.localPosition = _gateRest + Vector3.down * (_startSinks * InkUi.InOut(_gateDown));
            _startSolid.enabled = _gateDown < 0.5f;
            for (int i = 0; i < _lamps.Length; i++)
            {
                bool go = _sinceGo < 1.2f;
                _block.SetColor(ColorId, go ? GoColor : LampColor);
                _block.SetFloat(AlphaId, go || i < _lights.Lit ? 1f : 0.08f);
                _lamps[i].SetPropertyBlock(_block);
            }

            float sway = Mathf.Clamp01(_sinceRung / BellSwayTime);
            _bellSwings.localRotation = Quaternion.Euler(0f, 0f, BellSway * (1f - sway) * (1f - sway) * Mathf.Sin(sway * Mathf.PI * 7f));

            Vector3 farthest = _startAt;
            float most = -1f;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                Runner runner = Of(player.PlayerIndex);
                bool runs = runner.Run.Phase == CoursePhase.Running;
                Vector3 light = HandLight.InRow(runner.Run.Next + Vector3.up * LightOver, player.PlayerIndex, _joinManager.Players.Count, LightApart);
                runner.Light.Tick(dt, runs, light, PracticeCheer.ColourOf(player.PlayerIndex));
                if (runs && runner.Share > most)
                {
                    most = runner.Share;
                    farthest = player.transform.position;
                }
            }

            foreach (MileClock clock in _clocks)
            {
                Clock(clock, farthest);
            }
        }

        void Clock(MileClock clock, Vector3 farthest)
        {
            bool travels = clock.Along.Length > 1;
            if (travels && !_isOn)
            {
                clock.HideAll();
                return;
            }

            clock.Arrange(_joinManager.Players.Count);
            clock.Follow(farthest);
            clock.ShowCourier(_isOn ? _courierFor : _medals.Of(MedalTimes.After(BestSoFar)));
            for (int i = 0; i < PlayerDeviceRoster.MaxPlayers; i++)
            {
                CourseRun run = PracticeNear.Of(_joinManager, i) != null ? RunOf(i) : null;
                float best = _records.Best[i];
                if (run == null)
                {
                    clock.Hide(i);
                }
                else if (run.Phase == CoursePhase.Running || run.Phase == CoursePhase.Done)
                {
                    clock.Show(i, run.Time, faint: false);
                }
                else if (best > 0f && !travels)
                {
                    clock.Show(i, best, faint: true);
                }
                else if (travels)
                {
                    clock.Hide(i);
                }
                else
                {
                    clock.Show(i, 0f, faint: true);
                }
            }
        }
    }
}
