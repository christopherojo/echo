using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Training;
using Echo.UI;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// The place where the road is gone: too wide for any jump, and just right for one an echo pushes on. Once those who can are over, roots
    /// grow into a bridge behind them, for whoever can't.
    /// </summary>
    public sealed class EchoGap : LessonWay
    {
        const float GrowTime = 1.4f;

        static readonly Color Green = new Color(0.55f, 0.95f, 0.6f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TangledMileConfig _config;

        [Tooltip("The edge one jumps from, and the ground on the other side that counts.")]
        [SerializeField] Vector3 _near;
        [SerializeField] Vector3 _beyond;
        [SerializeField] float _beyondReach = 3f;

        [Tooltip("Grows from its own origin along its z; solid once it is there.")]
        [SerializeField] Transform _bridge;
        [SerializeField] Collider _bridgeSolid;

        CrossingState _crossing;
        float _grown;

        public override Vector3 Place => _near;
        public CrossingState Crossing => _crossing;

        void Awake()
        {
            _crossing = new CrossingState(_config.WaitsForPartner);
            Grow(0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsOpen)
            {
                if (_grown < 1f)
                {
                    Grow(_grown + dt / GrowTime);
                }

                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (PracticeNear.Is(player, _beyond, _beyondReach) && player.IsGrounded)
                {
                    _crossing.Cross(player.PlayerIndex);
                }
            }

            if (_crossing.Tick(dt, _joinManager.Players.Count))
            {
                Open();
            }
        }

        protected override void OnOpened(bool atOnce)
        {
            _crossing.Open();
            if (atOnce)
            {
                Grow(1f);
                return;
            }

            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 0.7f, worldPos: _bridge.position);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, _bridge.position, Vector3.up, Green, Color.white, 14, 4f, 0.12f);
        }

        void Grow(float share)
        {
            _grown = Mathf.Clamp01(share);
            _bridge.gameObject.SetActive(_grown > 0f);
            _bridge.localScale = new Vector3(1f, 1f, Mathf.Max(0.01f, InkUi.Out(_grown)));
            _bridgeSolid.enabled = _grown >= 1f;
        }
    }
}
