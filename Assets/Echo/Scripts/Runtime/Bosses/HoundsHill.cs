using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The ring tower's hill in the Lost Valley, where the two Hounds wait. Coming onto it brings them over the rim; the way on, to the
    /// last scene, opens once both lie by the pear tree. Each howl turns the court from morning to night or back: the sun takes the
    /// other light, and for a while only the dog of that time is solid.
    /// </summary>
    public sealed class HoundsHill : BossGround
    {
        [SerializeField] ValleyHounds _hounds;
        [SerializeField] BossCrownDrop _crownDrop;

        [Tooltip("The light of the court at night, and how strong it is then (a share of its own).")]
        [SerializeField] Light _sun;
        [SerializeField] Color _nightLight = new Color(0.55f, 0.5f, 0.95f);
        [Range(0f, 1f)] [SerializeField] float _nightStrength = 0.55f;
        [Min(0.1f)] [SerializeField] float _turnTime = 2.5f;

        Color _dayLight;
        float _dayStrength;
        float _night;
        bool _crownSpawned;

        public ValleyHounds Hounds => _hounds;
        public BossCrownDrop CrownDrop => _crownDrop;

        /// <summary>0 by day, 1 at night.</summary>
        public float Nightfall => _night;

        protected override Vector3 Middle => _hounds.Middle;
        protected override bool IsBeaten => _hounds.AreAtRest && (_crownDrop == null || _crownDrop.IsCollected);
        protected override string BossTitle => "THE TWO HOUNDS";
        protected override string Hint => _crownSpawned && _crownDrop != null && !_crownDrop.IsCollected
            ? "Collect the Crown Piece in the court to open the road to the Old Capital."
            : "";
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x - _hounds.Middle.x, position.z - _hounds.Middle.z)).magnitude < _hounds.Radius - 0.1f;
        protected override void StartFight()
        {
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            _hounds.Begin();
        }

        protected override void ResetFight()
        {
            _hounds.ResetFight();
            _crownSpawned = false;
            _crownDrop?.ResetDrop();
            _night = 0f;
            Shine(0f);
        }

        protected override void Awake()
        {
            base.Awake();
            if (_sun != null)
            {
                _dayLight = _sun.color;
                _dayStrength = _sun.intensity;
            }
        }

        void LateUpdate()
        {
            if (!_crownSpawned && _hounds != null && _hounds.IsBeaten && _crownDrop != null)
            {
                _crownSpawned = true;
                _crownDrop.Reveal(Middle);
            }

            float wanted = _hounds.Brain.Night ? 1f : 0f;
            if (!Mathf.Approximately(_night, wanted))
            {
                _night = Mathf.MoveTowards(_night, wanted, Time.deltaTime / _turnTime);
                Shine(_night);
            }
        }

        void Shine(float night)
        {
            if (_sun == null)
            {
                return;
            }

            _sun.color = Color.Lerp(_dayLight, _nightLight, night);
            _sun.intensity = Mathf.Lerp(_dayStrength, _dayStrength * _nightStrength, night);
        }

        void OnDisable() => Shine(0f);
    }
}
