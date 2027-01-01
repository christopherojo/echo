using Echo.Audio;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The two rafts over the ravine, and whoever rides on them. The first sets off when the violet disc beside it rings, and that rings
    /// only from an echo: so one stands on the raft while the echo strikes. The second goes to and fro by itself.
    /// </summary>
    public sealed class MovingPlatformRiders : MonoBehaviour
    {
        const float SwayAngle = 24f, SwayTime = 0.9f;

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
        DeckCarrier _carrier;
        MaterialPropertyBlock _block;
        float _sinceStruck = float.PositiveInfinity;

        public RaftState State(int raft) => _states[raft];
        public Vector3 DeckAt(int raft) => _rafts[raft].position;
        public Vector3 DiscAt => _disc.transform.position;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _carrier = new DeckCarrier(_joinManager, Vector2.one * _half);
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

                _carrier.Move(_rafts[i], Vector3.Lerp(_from[i], _to[i], _states[i].Share));
            }

            Present(dt);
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
