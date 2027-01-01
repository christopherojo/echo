using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// Pairs of roots beside a narrow way that snap at whoever comes between them (<see cref="SnatcherState"/>). In the lesson the last pair
    /// lies across the way until they have hold of an echo somebody left behind in a roll; then all but the one that holds it lean away, and
    /// everybody walks through. On the course a single pair snaps once, and a roll goes under it.
    /// </summary>
    public sealed class RootSnatchers : LessonWay
    {
        /// <summary>An echo left behind just before the first pair is still within their reach (m).</summary>
        const float ReachesOut = 2f;

        /// <summary>Turned round their hinges: the arm and the claw, lurking and shut (degrees).</summary>
        const float ArmOpen = 22f, ArmShut = -38f, TipOpen = 30f, TipShut = -62f;
        const float ShutsIn = 0.07f, OpensIn = 0.45f, Trembles = 5f;

        static readonly Color Green = new Color(0.5f, 0.95f, 0.55f);

        [Serializable]
        public struct Arm
        {
            [Tooltip("Turned round its z: the hinge over the stump, and the claw on it.")]
            public Transform Root;
            public Transform Tip;

            [Tooltip("Which pair it belongs to; the last pair bars the way.")]
            public int Pair;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The middle of each pair, on the floor, in the order one comes to them.")]
        [SerializeField] Vector3[] _pairs = Array.Empty<Vector3>();
        [SerializeField] Arm[] _arms = Array.Empty<Arm>();

        [Tooltip("The roots reach so far along the way, and so far to each side of its middle (m).")]
        [SerializeField] float _reachAlong = 1.4f;
        [SerializeField] float _reachAside = 2.1f;

        [Tooltip("What one runs into while the last pair lies across the way.")]
        [SerializeField] Collider _bar;

        [Tooltip("The ground behind them that counts as through.")]
        [SerializeField] Vector3 _beyond;
        [SerializeField] float _beyondReach = 3f;

        SnatcherState _state;
        CrossingState _crossing;
        float[] _shut;
        int _holdingPair = -1;
        float _snapped;
        bool _trembled;

        public SnatcherState State => _state;
        public override Vector3 Place => _pairs[0];

        /// <summary>The middle of each pair, on the floor.</summary>
        public IReadOnlyList<Vector3> Pairs => _pairs;

        /// <summary>How often they bit somebody.</summary>
        public int Bitten { get; private set; }

        void Awake()
        {
            _state = IsOnCourse
                ? new SnatcherState(1, _config.CourseSnapsAfter, 0f, _config.CourseSnatcherRests, _config.HoldsEcho)
                : new SnatcherState(2, _config.SnapsAfter, _config.SnapsAgainAfter, _config.SnatcherRests, _config.HoldsEcho);
            _crossing = new CrossingState(_config.WaitsForPartner);
            _shut = new float[_pairs.Length];
            Bar();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            bool inside = false, near = false;
            EchoGhost left = null;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                if (!player.IsDead)
                {
                    Vector3 at = player.transform.position;
                    inside |= PairAt(at, 0f) >= 0;
                    near |= PairAt(at, _config.TremblesFrom) >= 0;
                }

                // Only one that stayed behind in a roll stands still enough to be caught.
                if (player.TryGetComponent(out EchoCaster caster) && caster.LastHelp == EchoHelpKind.Dodge && caster.Helper.IsVisible
                    && PairAt(caster.Helper.transform.position, ReachesOut) >= 0)
                {
                    left = caster.Helper;
                }
            }

            if (_state.Tick(dt, inside, left != null))
            {
                Catch(left);
            }

            if (_state.Bites)
            {
                Bite();
            }

            _snapped = _state.Bites ? 0.16f : Mathf.Max(0f, _snapped - dt);
            Bar();
            Pose(dt, near);
            if (!IsOnCourse && !IsOpen)
            {
                Follow(dt);
            }
        }

        void Follow(float dt)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (PracticeNear.Is(player, _beyond, _beyondReach))
                {
                    _crossing.Cross(player.PlayerIndex);
                }
            }

            if (_crossing.Tick(dt, _joinManager.Players.Count))
            {
                Open();
            }
        }

        /// <summary>Between which pair this is; -1 for none.</summary>
        /// <param name="before">So much further out it still counts (m).</param>
        int PairAt(Vector3 at, float before)
        {
            for (int i = 0; i < _pairs.Length; i++)
            {
                Vector3 offset = at - _pairs[i], along = Along(i);
                float on = Vector3.Dot(offset, along);
                if (Mathf.Abs(offset.y) < 2.6f && on >= -_reachAlong - (i == 0 ? before : 0f) && on <= _reachAlong && (offset - along * on - Vector3.up * offset.y).magnitude <= _reachAside)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The way one goes between this pair, level.</summary>
        Vector3 Along(int pair)
        {
            Vector3 along = _pairs.Length > 1 ? _pairs[Mathf.Min(pair + 1, _pairs.Length - 1)] - _pairs[Mathf.Min(pair, _pairs.Length - 2)] : transform.forward;
            along.y = 0f;
            return along.normalized;
        }

        void Catch(EchoGhost echo)
        {
            _holdingPair = Mathf.Max(0, PairAt(echo.transform.position, ReachesOut));
            echo.Hold(_config.HoldsEcho);
            Vector3 at = echo.transform.position + Vector3.up * 1.1f;
            SoundPlayer.PlayCue(lib => lib.SnatcherSnap, volume: 1f, worldPos: at);
            SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.6f, worldPos: at);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, Vector3.up, Green, Color.white, 16, 4.6f, 0.12f);
            CameraShake.Add(0.15f);
        }

        void Bite()
        {
            SoundPlayer.PlayCue(lib => lib.SnatcherSnap, volume: 0.9f, pitchJitter: 0.06f, cooldown: 0.02f, worldPos: _pairs[0]);
            foreach (PlayerController player in _joinManager.Players)
            {
                int pair = player != null && !player.IsDead ? PairAt(player.transform.position, 0f) : -1;
                if (pair < 0 || player.IsRolling)
                {
                    continue;
                }

                Bitten++;
                PracticeHarm.Hurt(player, _config.LessonDamage, -Along(pair), IsOnCourse ? _config.CourseSnapThrows : _config.SnapThrows);
                CameraShake.Add(0.2f);
            }
        }

        void Bar()
        {
            if (_bar != null)
            {
                _bar.enabled = _state.IsBarred;
            }
        }

        void Pose(float dt, bool near)
        {
            for (int i = 0; i < _pairs.Length; i++)
            {
                bool holds = _state.Phase == SnatcherPhase.Holding && i == _holdingPair;
                bool bars = _bar != null && _state.IsBarred && i == _pairs.Length - 1;
                bool shut = holds || bars || _snapped > 0f;
                _shut[i] = Mathf.MoveTowards(_shut[i], shut ? 1f : 0f, dt / (shut ? ShutsIn : OpensIn));
            }

            bool trembles = near && _state.Phase != SnatcherPhase.Gone && _state.Phase != SnatcherPhase.Holding;
            if (trembles && !_trembled)
            {
                SoundPlayer.PlayCue(lib => lib.SnatcherCreak, volume: 0.9f, cooldown: 0.6f, worldPos: _pairs[0], rank: SoundRank.Warning);
            }

            _trembled = trembles;
            for (int i = 0; i < _arms.Length; i++)
            {
                float shut = _shut[_arms[i].Pair];
                float shiver = trembles ? Mathf.Sin(Time.time * 31f + i * 1.7f) * Trembles * (1f - shut) : 0f;
                _arms[i].Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(ArmOpen, ArmShut, shut) + shiver);
                _arms[i].Tip.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(TipOpen, TipShut, shut) + shiver * 1.6f);
            }
        }

        protected override void OnOpened(bool atOnce)
        {
            _crossing.Open();
            _state.LetGo();
            Bar();
            if (!atOnce)
            {
                SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.7f, worldPos: _pairs[_pairs.Length - 1]);
            }
        }
    }
}
