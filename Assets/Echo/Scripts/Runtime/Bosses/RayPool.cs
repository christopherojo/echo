using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The still pool the Mirror Ray lives in. Walking out onto it starts the fight; collecting its Crown Piece unlocks the exit.</summary>
    public sealed class RayPool : BossGround
    {
        [SerializeField] MirrorRay _ray;

        [Tooltip("Nobody nearer the way in than this Z counts as on the pool.")]
        [SerializeField] float _nearZ;

        [Tooltip("Optional Crown Piece gate kept closed until the Mirror Ray's Crown Piece is picked up (PT-29).")]
        [SerializeField] GameObject _crownGate;

        [Tooltip("What its entrance shows: so much around a place (m) that all of the pool is in the picture.")]
        [Min(0f)] [SerializeField] float _seen = 7.8f;

        [Tooltip("That place lies so much nearer than the pool's middle (m): seen at a slant, the near bank needs more room.")]
        [SerializeField] float _seenNearer = 2.5f;

        public MirrorRay Ray => _ray;
        protected override string BossTitle => "MIRROR RAY";
        protected override Transform BossFocus => _ray != null ? _ray.transform : null;
        protected override Vector3 Middle => new Vector3(_ray.Pool.Centre.x, _ray.transform.position.y, _ray.Pool.Centre.y);
        protected override bool IsBeaten => _ray.IsSettled;
        protected override bool PieceLeft => _ray.CrownDrop != null && !_ray.CrownDrop.IsCollected;
        protected override bool IsInside(Vector3 position) => position.z >= _nearZ && _ray.Pool.Share(new Vector2(position.x, position.z)) < 1.08f;
        protected override void StartFight() => _ray.Begin();
        protected override void ResetFight() => _ray.ResetFight();

        protected override void LieBeaten(bool pieceTaken)
        {
            _ray.BeGone(pieceTaken);
            if (_crownGate != null)
            {
                _crownGate.SetActive(!pieceTaken);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (_crownGate != null)
            {
                _crownGate.SetActive(true);
            }
        }

        protected override void Start()
        {
            base.Start();
            GetComponent<BossEntrance>().Frame(Middle + Vector3.back * _seenNearer, _seen);
            if (_ray != null && _ray.CrownDrop != null)
            {
                _ray.CrownDrop.Collected += OnCrownCollected;
            }
        }

        void OnDestroy()
        {
            if (_ray != null && _ray.CrownDrop != null)
            {
                _ray.CrownDrop.Collected -= OnCrownCollected;
            }
        }

        void OnCrownCollected()
        {
            if (_crownGate != null)
            {
                _crownGate.SetActive(false);
            }
        }
    }
}
