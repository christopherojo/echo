using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A bad bridge: its weak boards shake and then break under whoever stands on them too long, and it may have holes to
    /// begin with. Whoever falls is put back, hurt, on the bank they set out from. Boards come back after a wipe.
    /// </summary>
    public sealed class WeakBridge : MonoBehaviour
    {
        // A falling player may have drifted this far to the side of the deck (m).
        const float SideMargin = 1.5f;

        // Standing this near either end of the deck is standing on that bank (m).
        const float BankReach = 0.5f;

        // Feet this far above or below a board still stand on it (m).
        const float StandAbove = 0.4f;
        const float StandBelow = 0.35f;

        // Whoever is no farther behind than this follows the one who touches a board (m).
        const float FollowReach = 9f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;

        [Tooltip("The weak boards, each with a box collider on itself and its model as children. Local Z runs along the bridge.")]
        [SerializeField] Transform[] _boards = new Transform[0];

        [Tooltip("The deck's two ends, at deck height.")]
        [SerializeField] Vector3 _from;
        [SerializeField] Vector3 _to;

        [Tooltip("From the middle of the deck to its edge (m).")]
        [SerializeField, Min(0f)] float _halfWidth = 1.5f;

        [Tooltip("Safe ground at each end: where someone who fell is put down.")]
        [SerializeField] Vector3 _fromBank;
        [SerializeField] Vector3 _toBank;

        [Header("How a board breaks")]
        [Tooltip("How far a board shakes just before it breaks (m).")]
        [SerializeField, Min(0f)] float _shake = 0.05f;

        [Tooltip("How fast a broken board gathers speed as it falls (m/s per second).")]
        [SerializeField, Min(0f)] float _drop = 16f;

        [Tooltip("How fast it turns over as it falls (degrees per second).")]
        [SerializeField] float _tumble = 110f;

        /// <summary>One board as it was built, and how far it has gone since.</summary>
        sealed class Board
        {
            public Transform Body;
            public BoxCollider Solid;
            public Matrix4x4 ToLocal;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Height;
            public Vector3[] Parts;
            public float SinceBroken;
            public bool Still = true;
        }

        readonly List<Board> _built = new List<Board>();
        readonly List<PlankWear> _wear = new List<PlankWear>();
        readonly Dictionary<PlayerController, bool> _cameFromFar = new Dictionary<PlayerController, bool>();
        Vector3 _along;
        float _length;
        bool _wiped;

        public IReadOnlyList<PlankWear> Boards => _wear;

        public bool IsBroken(int board) => _wear[board].IsBroken;

        /// <summary>How many falls it has caught.</summary>
        public int Falls { get; private set; }

        void Start()
        {
            Vector3 way = _to - _from;
            way.y = 0f;
            _length = way.magnitude;
            _along = way.normalized;
            foreach (Transform body in _boards)
            {
                var board = new Board
                {
                    Body = body,
                    Solid = body.GetComponent<BoxCollider>(),
                    ToLocal = body.worldToLocalMatrix,
                    Position = body.position,
                    Rotation = body.rotation,
                    Height = body.lossyScale.y,
                    Parts = new Vector3[body.childCount],
                };
                for (int i = 0; i < board.Parts.Length; i++)
                {
                    board.Parts[i] = body.GetChild(i).localPosition;
                }

                _built.Add(board);
                _wear.Add(new PlankWear(_config));
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Rebuild();
            }

            for (int i = 0; i < _built.Count; i++)
            {
                int standing = StandingOn(_built[i], out PlayerController first);
                int late = standing > 0 && !_wear[i].IsTriggered ? LateFor(_built[i], first) : 0;

                // Under four it would be gone before anybody could step off it.
                if (_wear[i].Tick(Mathf.Min(2, standing), Time.deltaTime, late))
                {
                    _built[i].Solid.enabled = false;
                    _built[i].SinceBroken = 0f;
                }

                Present(_built[i], _wear[i]);
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead)
                {
                    Watch(player);
                }
            }
        }

        int StandingOn(Board board, out PlayerController first)
        {
            first = null;
            int standing = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead || !player.IsGrounded)
                {
                    continue;
                }

                Vector3 at = board.ToLocal.MultiplyPoint3x4(player.transform.position) - board.Solid.center;
                Vector3 half = board.Solid.size * 0.5f;
                float above = (at.y - half.y) * board.Height;
                if (Mathf.Abs(at.x) <= half.x && Mathf.Abs(at.z) <= half.z && above <= StandAbove && above >= -StandBelow)
                {
                    first = first != null ? first : player;
                    standing++;
                }
            }

            return standing;
        }

        /// <summary>For how many a board lasts longer that <paramref name="first"/> has just touched: they come after them, from the same side.</summary>
        int LateFor(Board board, PlayerController first)
        {
            bool fromFar = _cameFromFar.TryGetValue(first, out bool far) && far;
            Vector3 way = fromFar ? -_along : _along;
            int living = 0, behind = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player.IsDead)
                {
                    continue;
                }

                living++;
                float back = Vector3.Dot(board.Position - player.transform.position, way);
                if (player != first && back > 0f && back < FollowReach)
                {
                    behind++;
                }
            }

            return PlankWear.Late(living, behind);
        }

        /// <summary>Remembers which bank a player set out from, and brings them back to it when they have fallen.</summary>
        void Watch(PlayerController player)
        {
            Vector3 offset = player.transform.position - _from;
            float along = Vector3.Dot(offset, _along);
            float below = (_to.y - _from.y) * Mathf.Clamp01(along / _length) - offset.y;
            bool atNear = along <= BankReach;
            bool atFar = along >= _length - BankReach;
            if ((atNear || atFar) && player.IsGrounded && below < _config.BridgeFallDepth)
            {
                _cameFromFar[player] = atFar;
            }

            offset.y = 0f;
            float aside = (offset - _along * along).magnitude;
            if (along < 0f || along > _length || aside > _halfWidth + SideMargin || below <= _config.BridgeFallDepth)
            {
                return;
            }

            Falls++;
            bool far = _cameFromFar.TryGetValue(player, out bool last) ? last : along > _length * 0.5f;
            player.FallOff(far ? _toBank : _fromBank);
        }

        void Present(Board board, PlankWear wear)
        {
            if (wear.IsBroken)
            {
                if (board.Body.gameObject.activeSelf)
                {
                    float t = board.SinceBroken += Time.deltaTime;
                    board.Body.SetPositionAndRotation(board.Position + Vector3.down * (0.5f * _drop * t * t),
                        board.Rotation * Quaternion.Euler(_tumble * t, 0f, _tumble * 0.35f * t));
                    board.Body.gameObject.SetActive(t < _config.BoardFallTime);
                }

                return;
            }

            if (board.Still && !wear.IsCreaking)
            {
                return;
            }

            // Only the model shakes: what people stand on stays put until it is gone.
            board.Still = !wear.IsCreaking;
            float size = wear.IsCreaking ? _shake * wear.Wear : 0f;
            for (int i = 0; i < board.Parts.Length; i++)
            {
                float beat = Time.time * 46f + i * 1.7f;
                var shake = new Vector3(Mathf.Sin(beat * 0.83f) * 0.5f, Mathf.Sin(beat), Mathf.Sin(beat * 1.21f) * 0.5f);
                board.Body.GetChild(i).localPosition = board.Parts[i] + shake * size;
            }
        }

        void Rebuild()
        {
            for (int i = 0; i < _built.Count; i++)
            {
                Board board = _built[i];
                _wear[i].Restore();
                board.Body.SetPositionAndRotation(board.Position, board.Rotation);
                board.Body.gameObject.SetActive(true);
                board.Solid.enabled = true;
                board.Still = false; // the next frame settles its model
            }
        }
    }
}
