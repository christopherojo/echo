using System;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// A row of targets that wait for each other for a shorter and shorter while (<see cref="QuickRowState"/>). The next one glows
    /// yellow; what somebody has behind them shines in their colour; when their time is over it all goes out again. The last one is
    /// reached only by a blow out of a roll.
    /// </summary>
    public sealed class QuickRow : MonoBehaviour
    {
        const float LightOver = 0.75f, Size = 0.3f, SwayAngle = 30f, SwayTime = 0.8f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("In the order in which they are struck.")]
        [SerializeField] StrikePlate[] _targets = new StrikePlate[0];

        [Tooltip("What sways of each, about its own origin; and what lights up.")]
        [SerializeField] Transform[] _bodies = new Transform[0];

        [Tooltip("Whoever is this near to the row is at it (m).")]
        [SerializeField] float _reach = 9f;

        HandLight[] _lights;
        StrikeGlow[] _glows;
        float[] _sinceStruck;
        int _runner = -1;

        public QuickRowState State { get; private set; }

        /// <summary>How often somebody came all the way to the last one.</summary>
        public int TimesDone { get; private set; }

        public Vector3 TargetAt(int index) => _bodies[index].position;

        void Awake()
        {
            var windows = new float[Mathf.Max(1, _targets.Length - 1)];
            for (int i = 0; i < windows.Length; i++)
            {
                windows[i] = _config.RowWindows[Mathf.Min(i, _config.RowWindows.Length - 1)];
            }

            State = new QuickRowState(windows, _config.RowRest);
            _lights = new HandLight[_targets.Length];
            _glows = new StrikeGlow[_targets.Length];
            _sinceStruck = new float[_targets.Length];
            for (int i = 0; i < _targets.Length; i++)
            {
                _lights[i] = new HandLight(transform, Size);
                _glows[i] = new StrikeGlow(transform, _bodies[i].GetComponentsInChildren<Renderer>(), ShardBurst.DefaultMaterial);
                _sinceStruck[i] = float.PositiveInfinity;
                _targets[i].Struck += OnStruck;
            }
        }

        void OnDestroy()
        {
            foreach (StrikePlate target in _targets)
            {
                if (target != null)
                {
                    target.Struck -= OnStruck;
                }
            }
        }

        void OnStruck(StrikePlate target, HitInfo hit)
        {
            int index = Array.IndexOf(_targets, target), player = hit.AttackerIndex;
            _sinceStruck[index] = 0f;
            switch (State.Strike(player, index, PracticeBlows.IsOutOfRoll(hit)))
            {
                case RowAnswer.Right:
                    _runner = player;
                    _glows[index].Burst(_bodies[index].position, _bodies[index + 1].position);
                    PracticeCheer.Show(_bodies[index].position, player, 1.5f, 1f + 0.1f * index);
                    break;
                case RowAnswer.Done:
                    _runner = player;
                    TimesDone++;
                    foreach (Transform body in _bodies)
                    {
                        PracticeCheer.Show(body.position, player, 1.8f, 1.6f);
                    }

                    break;
                default:
                    PracticeCheer.Refuse(_bodies[index].position, hit, Color.white);
                    break;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool here = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                here |= PracticeNear.Is(player, transform.position, _reach);
                if (State.Tick(player.PlayerIndex, dt))
                {
                    SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.6f, worldPos: transform.position);
                }
            }

            int next = State.Next(_runner), behind = _runner < 0 ? 0 : next < 0 ? _targets.Length : next;
            for (int i = 0; i < _targets.Length; i++)
            {
                _sinceStruck[i] += dt;
                float t = Mathf.Clamp01(_sinceStruck[i] / SwayTime);
                _bodies[i].localRotation = Quaternion.Euler(SwayAngle * (1f - t) * (1f - t) * Mathf.Sin(t * Mathf.PI * 4f), 0f, 0f);
                bool on = here && IsNextForAnybody(i);
                _glows[i].Tick(dt, on, _bodies[i].position, 0.16f, on && i > 0);
                _lights[i].Tick(dt, here, _bodies[i].position + Vector3.up * LightOver, i < behind ? PracticeCheer.ColourOf(_runner) : (Color?)null);
            }
        }

        bool IsNextForAnybody(int index)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && State.Next(player.PlayerIndex) == index && (index > 0 || PracticeNear.Is(player, transform.position, _reach)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
