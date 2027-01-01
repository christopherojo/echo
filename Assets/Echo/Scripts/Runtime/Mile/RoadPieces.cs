using System;
using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>The pieces of road that go to and fro over the basin. With every start they begin anew, so that all runs are alike.</summary>
    public sealed class RoadPieces : MonoBehaviour
    {
        [Serializable]
        public struct Piece
        {
            [Tooltip("Its origin is the middle of its top.")]
            public Transform Body;
            public Vector3 From;
            public Vector3 To;

            [Tooltip("For one way (s).")]
            public float Takes;
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Piece[] _pieces = Array.Empty<Piece>();

        [Tooltip("Half as large as one is, along x and z (m).")]
        [SerializeField] Vector2 _half = new Vector2(1.8f, 1.7f);

        RaftState[] _states;
        DeckCarrier _carrier;

        public int Count => _pieces.Length;
        public Vector3 DeckAt(int piece) => _pieces[piece].Body.position;

        void Awake()
        {
            _carrier = new DeckCarrier(_joinManager, _half);
            _states = new RaftState[_pieces.Length];
            Begin();
        }

        public void Begin() => _states = Array.ConvertAll(_pieces, piece => new RaftState(isCalled: false, 0f, piece.Takes, 0f));

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; dt > 0f && i < _pieces.Length; i++)
            {
                _states[i].Tick(dt);
                _carrier.Move(_pieces[i].Body, Vector3.Lerp(_pieces[i].From, _pieces[i].To, _states[i].Share));
            }
        }
    }
}
