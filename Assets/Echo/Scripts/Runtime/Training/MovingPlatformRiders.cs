using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The two rafts over the ravine, and whoever rides on them. The first sets off when the violet disc beside it rings, and that rings
    /// only from an echo: so one stands on the raft while the echo strikes. The second goes to and fro by itself.
    /// </summary>
    public sealed class MovingPlatformRiders : MonoBehaviour
    {
        /// <summary>Whoever is so far over a raft still goes along with it (m).</summary>
        const float Above = 2.4f, Below = 0.45f, SwayAngle = 24f, SwayTime = 0.9f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Violet = new Color(0.66f, 0.38f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;

        [Tooltip("The one that is called, then the one that goes by itself. Their origin is the middle of the deck's top.")]
        [SerializeField] Transform[] _rafts = new Transform[2];

        [Tooltip("Where each is at its near end and at its far one.")]
        [SerializeField] Vector3[] _from = new Vector3[2];
        [SerializeField] Vector3[] _to = new Vector3[2];

        [Tooltip("Half as wide as a deck is, each way (m).")]
        [SerializeField] float _half = 1.3f;
        [SerializeField] StrikePlate _disc;
        [SerializeField] Renderer _face;

        readonly RaftState[] _states = new RaftState[2];
        readonly List<(PlayerController Player, float Depth)> _settle = new List<(PlayerController, float)>();
        MaterialPropertyBlock _block;
        float _sinceStruck = float.PositiveInfinity;

        public RaftState State(int raft) => _states[raft];
        public Vector3 DeckAt(int raft) => _rafts[raft].position;
        public Vector3 DiscAt => _disc.transform.position;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _states[0] = new RaftState(isCalled: true, _config.RaftWaits, _config.RaftCrosses, _config.RaftRests);
            _states[1] = new RaftState(isCalled: false, _config.ShuttleRests, _config.ShuttleCrosses, _config.ShuttleRests);
            for (int i = 0; i < _rafts.Length; i++)
            {
                _rafts[i].position = _from[i];
            }

            _disc.Struck += OnDisc;
        }

        void OnDestroy()
        {
            if (_disc != null)
            {
                _disc.Struck -= OnDisc;
            }
        }

        void OnDisc(StrikePlate disc, HitInfo hit)
        {
            _sinceStruck = 0f;
            Vector3 at = _face.bounds.center;
            if (!hit.IsEcho)
            {
                PracticeCheer.Refuse(at, hit, Violet);
                return;
            }

            SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.6f, pitchJitter: 0f, worldPos: at);
            if (_states[0].Call())
            {
                PracticeCheer.Show(at, hit.AttackerIndex);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            for (int i = 0; i < _rafts.Length; i++)
            {
                bool changes = _states[i].Tick(dt);
                if (changes && i == 0 && (_states[i].Phase == RaftPhase.Going || _states[i].Phase == RaftPhase.There))
                {
                    SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.5f, worldPos: _rafts[i].position);
                }

                Move(_rafts[i], Vector3.Lerp(_from[i], _to[i], _states[i].Share));
            }

            Present(dt);
        }

        bool IsAboard(Vector3 at, Vector3 deck)
        {
            Vector3 offset = at - deck;
            return Mathf.Abs(offset.x) <= _half + 0.2f && Mathf.Abs(offset.z) <= _half + 0.2f && offset.y >= -Below && offset.y <= Above;
        }

        /// <summary>A deck that rises takes them up before it moves, so that it never cuts through their feet; otherwise it goes first.</summary>
        void Move(Transform raft, Vector3 to)
        {
            Vector3 from = raft.position, by = to - from;
            if (by.sqrMagnitude < 1e-10f)
            {
                return;
            }

            _settle.Clear();
            MovingPlatformPhysics.CarryLying(_joinManager.Players, at => IsAboard(at, from), by);
            if (by.y > 0f)
            {
                Carry(from, by);
            }

            raft.position = to;
            Physics.SyncTransforms();
            if (by.y <= 0f)
            {
                Carry(from, by);
            }

            foreach ((PlayerController player, float depth) in _settle)
            {
                player.SettleOnPlatform(depth);
            }
        }

        void Carry(Vector3 deck, Vector3 by)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || !IsAboard(player.transform.position, deck))
                {
                    continue;
                }

                Vector3 carry = MovingPlatformPhysics.ComputeCarryForPlayer(player, by, deck.y, deck.y + by.y, carryHorizontalWhileAirborne: true, out bool settles);
                if (carry.sqrMagnitude > 1e-10f)
                {
                    player.Ride(carry);
                }

                if (settles)
                {
                    _settle.Add((player, MovingPlatformPhysics.SettleDepthFor(by.y)));
                }
            }
        }

        void Present(float dt)
        {
            _sinceStruck += dt;
            float t = Mathf.Clamp01(_sinceStruck / SwayTime);
            _face.transform.parent.localRotation = Quaternion.Euler(SwayAngle * (1f - t) * (1f - t) * Mathf.Sin(t * Mathf.PI * 5f), 0f, 0f);
            bool here = _states[0].Phase == RaftPhase.Here;
            _block.SetColor(ColorId, Violet * (here ? 1f : 1.7f));
            _block.SetFloat(AlphaId, here ? 0.62f + 0.16f * Mathf.Sin(Time.time * 3f) : 1f);
            _face.SetPropertyBlock(_block);
        }
    }
}
