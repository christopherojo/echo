using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The way from the start gate over the lane, the beams, the stones, the crag and the rafts to the bell, for everybody on their own:
    /// each has a clock, a best time and the last place they reached. Whoever falls on the way stands there again a moment later. A small
    /// light in their colour hangs over the place that comes next. Whoever isn't running walks out of pond and ravine by themselves.
    /// </summary>
    public sealed class ObstacleCourse : MonoBehaviour
    {
        const float LightSize = 0.34f, LightOver = 2.1f, LightApart = 0.5f, Beside = 0.55f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("From the start gate to the ground before the bell; whoever falls comes back to the last one they reached.")]
        [SerializeField] Vector3[] _places = new Vector3[0];

        [Tooltip("Half as wide as the start gate's ground (m). The course lies to the east of it.")]
        [SerializeField] float _gateHalf = 1.3f;
        [SerializeField] StrikerMast _mast;
        [SerializeField] CourseClocks _clocks;

        [Tooltip("Two corners of the pond: whose feet are in there has fallen into the water.")]
        [SerializeField] Vector3 _waterLow;
        [SerializeField] Vector3 _waterHigh;

        sealed class Runner
        {
            public CourseRun Run;
            public FallWatch Fall;
            public HandLight Light;
            public int Teleports;
            public bool IsBest;
        }

        readonly Dictionary<int, Runner> _runners = new Dictionary<int, Runner>();
        CourseRecords _records;

        public CourseRecords Records => _records;
        public IReadOnlyList<Vector3> Places => _places;

        /// <summary>This player's run; null until they were seen.</summary>
        public CourseRun RunOf(int player) => _runners.TryGetValue(player, out Runner runner) ? runner.Run : null;

        void Awake()
        {
            _records = CourseRecords.Load();
            _mast.Rang += OnRang;
        }

        void Start() => ShowBest();

        void OnDestroy()
        {
            if (_mast != null)
            {
                _mast.Rang -= OnRang;
            }
        }

        void ShowBest()
        {
            int fastest = _records.Fastest;
            _mast.ShowBest(fastest, fastest >= 0 ? _records.Best[fastest] : 0f);
        }

        void OnRang(int player)
        {
            if (!_runners.TryGetValue(player, out Runner runner) || !runner.Run.Finish())
            {
                return;
            }

            runner.IsBest = _records.Enter(player, runner.Run.Time);
            if (runner.IsBest)
            {
                _records.Keep();
                ShowBest();
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.7f);
            }
        }

        Runner Make(PlayerController player) => new Runner
        {
            Run = new CourseRun(_places, _config.PlaceReach, _config.StrayFrom, _config.StrayTime),
            Fall = new FallWatch(_config.FallsFrom, _config.BackAfter),
            Light = new HandLight(transform, LightSize),
            Teleports = player.TeleportCount,
        };

        void Update()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                if (!_runners.TryGetValue(player.PlayerIndex, out Runner runner))
                {
                    _runners[player.PlayerIndex] = runner = Make(player);
                }

                if (!player.IsDead)
                {
                    Follow(player, runner, Time.deltaTime);
                }

                bool runs = runner.Run.Phase == CoursePhase.Running;
                Vector3 light = HandLight.InRow(runner.Run.Next + Vector3.up * LightOver, player.PlayerIndex, _joinManager.Players.Count, LightApart);
                runner.Light.Tick(Time.deltaTime, runs, light, PracticeCheer.ColourOf(player.PlayerIndex));
                _clocks.Show(player, runner.Run, _records.Best[player.PlayerIndex], runner.IsBest, _config.ClockStays);
            }
        }

        void Follow(PlayerController player, Runner runner, float dt)
        {
            Vector3 at = player.transform.position, fromGate = at - _places[0];
            CourseRun run = runner.Run;
            CoursePhase before = run.Phase;
            bool inGate = Mathf.Abs(fromGate.x) <= _gateHalf && Mathf.Abs(fromGate.z) <= _gateHalf && Mathf.Abs(fromGate.y) < 2f;
            if (run.Tick(dt, at, player.IsGrounded, inGate, beyond: fromGate.x > _gateHalf * 0.5f))
            {
                PracticeCheer.Show(run.Back + Vector3.up * 1.2f, player.PlayerIndex, 1.8f, 1f + 0.08f * run.Reached);
            }

            if (before != CoursePhase.Ready && run.Phase == CoursePhase.Ready)
            {
                // Everybody sets out whole: the time tells how one runs, not what one had left.
                runner.IsBest = false;
                player.FullHeal();
            }
            else if (before == CoursePhase.Ready && run.Phase == CoursePhase.Running)
            {
                SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.6f, worldPos: at);
            }

            Catch(player, runner, at, dt);
        }

        void Catch(PlayerController player, Runner runner, Vector3 at, float dt)
        {
            if (player.TeleportCount != runner.Teleports)
            {
                runner.Teleports = player.TeleportCount;
                runner.Fall.Forget();
            }

            // From the bell's ground one may slide down; that is no fall.
            bool runs = runner.Run.Phase == CoursePhase.Running;
            if (!runner.Fall.Tick(dt, at.y, player.IsGrounded, runs && IsIn(at, _waterLow, _waterHigh), runs && !runner.Run.IsAtBell) || !runs)
            {
                return;
            }

            // Two who fall together don't come back into one another.
            Vector3 back = runner.Run.Back + Vector3.right * ((player.PlayerIndex - 1.5f) * Beside * 0.5f);
            PracticeCheer.Show(at + Vector3.up, player.PlayerIndex, 1.4f, 0.7f);
            player.PlaceAt(back);
            runner.Teleports = player.TeleportCount;
            PracticeCheer.Show(back + Vector3.up, player.PlayerIndex, 1.8f, 0.8f);
            SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.5f, worldPos: back);
        }

        static bool IsIn(Vector3 at, Vector3 low, Vector3 high) =>
            at.x >= low.x && at.x <= high.x && at.y >= low.y && at.y <= high.y && at.z >= low.z && at.z <= high.z;
    }
}
