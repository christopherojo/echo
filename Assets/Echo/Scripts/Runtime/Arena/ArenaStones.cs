using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The stones in the arena's floor that stand up into another ground for every wave (<see cref="EndlessStonePlan"/>). Whoever is on
    /// one rides with it, whoever stands at its edge is moved aside, so that nobody is ever caught in it.
    /// </summary>
    public sealed class ArenaStones : MonoBehaviour
    {
        /// <summary>Whoever stands at the edge of a coming stone is moved aside no faster than this (m/s).</summary>
        const float AsideSpeed = 5f;

        /// <summary>Feet so far under its top stand on it all the same, and so far over it when it moves (m).</summary>
        const float Under = 0.4f, Over = 0.35f, LyingOver = 0.65f;
        const float Shiver = 0.018f, DustEvery = 0.09f;

        static readonly Color DustLight = new Color(0.86f, 0.76f, 0.62f), DustDark = new Color(0.58f, 0.48f, 0.42f);

        [SerializeField] EndlessConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("In the order of EndlessStonePlan, each with its origin in the middle of its top, as they stand when they are sunk.")]
        [SerializeField] Transform[] _stones = new Transform[0];

        [Tooltip("A toon material that shows vertex colours.")]
        [SerializeField] Material _dustMaterial;

        readonly List<PlayerController> _settle = new List<PlayerController>();
        readonly List<(PlayerController Player, Vector3 By)> _riders = new List<(PlayerController, Vector3)>();
        EndlessStoneMove[] _moves;
        Collider[] _solid;
        Vector3[] _rest;
        Vector2[] _half;
        DustCloud _dust;
        float _nextDust;
        bool _ground;

        public int Count => _stones.Length;
        public float Height(int stone) => _moves[stone].Height;
        public Transform Stone(int stone) => _stones[stone];

        /// <summary>There are foes on the ground: nobody can stay out of their reach on a stone for long.</summary>
        public bool Tires { get; set; }

        /// <summary>None of them moves or is about to.</summary>
        public bool IsStill
        {
            get
            {
                foreach (EndlessStoneMove move in _moves)
                {
                    if (!move.IsStill)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        void Awake()
        {
            int count = _stones.Length;
            _moves = new EndlessStoneMove[count];
            _solid = new Collider[count];
            _rest = new Vector3[count];
            _half = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                _moves[i] = new EndlessStoneMove();
                _solid[i] = _stones[i].GetComponentInChildren<Collider>();
                _rest[i] = _stones[i].position;
                _half[i] = new Vector2(_solid[i].bounds.extents.x, _solid[i].bounds.extents.z);
            }

            if (_dustMaterial != null)
            {
                _dust = new DustCloud(transform, _dustMaterial, DustLight, DustDark);
            }
        }

        /// <summary>Each to its height over the floor (m), after they have trembled a moment.</summary>
        public void Arrange(IReadOnlyList<float> heights)
        {
            for (int i = 0; i < _moves.Length; i++)
            {
                _moves[i].GoTo(i < heights.Count ? heights[i] : 0f, _config.TrembleTime);
            }

            Rumble();
        }

        /// <summary>All of them in the floor at once, while nobody sees it. Whoever stood on one has been put somewhere else.</summary>
        public void SinkAtOnce()
        {
            for (int i = 0; i < _moves.Length; i++)
            {
                _moves[i] = new EndlessStoneMove();
                _stones[i].position = _rest[i];
            }

            _ground = false;
            Physics.SyncTransforms();
        }

        void Rumble()
        {
            int middle = System.Array.FindIndex(_moves, move => !move.IsStill);
            if (middle >= 0 && !_ground)
            {
                _ground = true;
                CameraShake.Add(0.16f);
                SoundPlayer.PlayCue(lib => lib.StoneGrind, volume: 0.75f, pitchJitter: 0.05f, cooldown: 0.2f, worldPos: _rest[middle]);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _nextDust -= dt;
            bool dust = _nextDust <= 0f && _dust != null;
            for (int i = 0; i < _moves.Length; i++)
            {
                EndlessStoneMove move = _moves[i];
                if (move.Rest(Tires && SomebodyOn(i), dt, _config.PerchHeight, _config.PerchTime))
                {
                    move.GoTo(0f, _config.TrembleTime);
                    Rumble();
                }

                if (move.IsStill)
                {
                    continue;
                }

                float before = move.Height;
                Move(i, before, move.Tick(dt, _config.StoneSpeed));
                if (dust)
                {
                    float round = (_half[i].x + _half[i].y) * 0.5f;
                    _dust.Ring(_rest[i], round * 1.25f, 5, 0.34f);
                }
            }

            if (dust)
            {
                _nextDust = DustEvery;
            }

            if (_ground && IsStill)
            {
                _ground = false;
                CameraShake.Add(0.2f);
                SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.55f, pitchJitter: 0.05f, cooldown: 0.2f, worldPos: transform.position);
            }
        }

        void Move(int stone, float before, float moved)
        {
            float oldTop = _rest[stone].y + before, newTop = oldTop + moved;
            FindRiders(stone, moved, oldTop, newTop);
            if (moved >= 0f)
            {
                MakeRoom(stone, newTop);
                Carry();
                Put(stone);
            }
            else
            {
                Put(stone);
                Carry();
            }

            foreach (PlayerController rider in _settle)
            {
                rider.SettleOnPlatform(MovingPlatformPhysics.SettleDepthFor(moved));
            }
        }

        void Carry()
        {
            foreach ((PlayerController player, Vector3 by) in _riders)
            {
                player.Ride(by);
                player.RideLying(by);
            }
        }

        void Put(int stone)
        {
            Vector3 at = _rest[stone] + Vector3.up * _moves[stone].Height;
            if (_moves[stone].Trembles)
            {
                float time = Time.time * 47f + stone * 2.1f;
                at += new Vector3(Mathf.Sin(time), 0f, Mathf.Cos(time * 1.27f)) * Shiver;
            }

            _stones[stone].position = at;
            Physics.SyncTransforms();
        }

        /// <summary>Asked before it moves: a stone that sinks is no longer under them.</summary>
        void FindRiders(int stone, float moved, float oldTop, float newTop)
        {
            _riders.Clear();
            _settle.Clear();
            if (moved == 0f)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                if (!IsOver(stone, at))
                {
                    continue;
                }

                if (player.IsDead)
                {
                    if (at.y - oldTop >= -Under && at.y - oldTop <= LyingOver)
                    {
                        _riders.Add((player, Vector3.up * moved));
                    }

                    continue;
                }

                _riders.Add((player, MovingPlatformPhysics.ComputeCarryForPlayer(player, Vector3.up * moved, oldTop, newTop, carryHorizontalWhileAirborne: false, out bool settles)));
                if (settles)
                {
                    _settle.Add(player);
                }
            }
        }

        /// <summary>Whoever stands beside it, not on it, and would be touched by its side.</summary>
        void MakeRoom(int stone, float top)
        {
            if (!_moves[stone].Rises)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                // Over its top they come down on it, or on the ground beside it.
                bool above = at.y > top + (_moves[stone].Height > 0f ? 0.05f : Over);
                if (player.IsDead || above || at.y < _rest[stone].y - 1f || IsOver(stone, at))
                {
                    continue;
                }

                Vector2 aside = EndlessStoneMove.Aside(new Vector2(at.x - _rest[stone].x, at.z - _rest[stone].z), _half[stone], player.BodyRadius + 0.06f);
                if (aside.sqrMagnitude > 1e-6f)
                {
                    aside = Vector2.ClampMagnitude(aside, AsideSpeed * Time.deltaTime);
                    player.Shove(new Vector3(aside.x, 0f, aside.y));
                }
            }
        }

        /// <summary>The stone itself is right under that place, not only near it.</summary>
        bool IsOver(int stone, Vector3 at)
        {
            Vector3 from = at + Vector3.up * 1.2f;
            return _solid[stone].Raycast(new Ray(from, Vector3.down), out RaycastHit _, 6f);
        }

        bool SomebodyOn(int stone)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                float above = player.transform.position.y - _stones[stone].position.y;
                if (!player.IsDead && player.IsGrounded && above > -Under && above < Over && IsOver(stone, player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
