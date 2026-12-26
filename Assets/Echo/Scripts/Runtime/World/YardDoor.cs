using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The door of a guarded yard: it slams behind the party once everybody is in, and swings open again when the guards are
    /// beaten, or when nobody is left standing inside.
    /// </summary>
    public sealed class YardDoor : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;
        [SerializeField] GuardPost _guard;

        [Tooltip("They stand open as they are placed, and turn this many degrees to shut, the right one the other way round.")]
        [SerializeField] Transform _left;
        [SerializeField] Transform _right;
        [SerializeField] float _swing = 90f;
        [SerializeField] Collider _block;

        [Tooltip("Whoever is north of this is inside; it slams once everyone is north of that, or anyone is north of the last.")]
        [SerializeField] float _insideZ;
        [SerializeField] float _slamZ;
        [SerializeField] float _farZ;

        [Tooltip("The middle of the yard.")]
        [SerializeField] Vector3 _middle;
        [SerializeField] Material _debrisMaterial;

        /// <summary>It waits this long before it opens again, so that the way on is seen first (s).</summary>
        const float OpensAfter = 2.4f;

        static readonly Color Snow = new Color(0.94f, 0.96f, 1f);
        static readonly Color SnowShade = new Color(0.7f, 0.76f, 0.92f);

        Quaternion _leftOpen, _rightOpen;
        DustCloud _dust;
        float _shut;
        float _free;

        public bool IsShut { get; private set; }

        /// <summary>Nothing of it stands in the way.</summary>
        public bool WayClear => !_block.enabled;

        bool IsGuarded => _guard != null && !_guard.Cleared;

        void Awake()
        {
            _leftOpen = _left.localRotation;
            _rightOpen = _right.localRotation;
            _block.enabled = false;
            _dust = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 160);
        }

        bool IsIn(Vector3 at) => at.z > _insideZ;

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (!IsShut && IsGuarded && EveryoneIsIn())
            {
                IsShut = true;
                _free = 0f;
                _block.enabled = true;
            }

            if (IsShut)
            {
                bool anyone = PartyFight.Anyone(_joinManager.Players, IsIn);
                if (anyone && IsGuarded)
                {
                    PartyFight.BringEveryoneIn(_joinManager.Players, IsIn, _middle);
                    _free = 0f;
                }
                else
                {
                    _free += dt;
                    if (_free >= (anyone ? OpensAfter : 0.4f))
                    {
                        IsShut = false;
                        _block.enabled = false;
                        SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.8f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: transform.position);
                    }
                }
            }

            float before = _shut;
            _shut = Mathf.MoveTowards(_shut, IsShut ? 1f : 0f, dt / (IsShut ? _config.YardShut : _config.YardOpen));
            if (IsShut && before < 1f && _shut >= 1f)
            {
                Slam();
            }

            // It falls to faster and faster; it opens slowly and comes to rest.
            float turned = IsShut ? _shut * _shut : Mathf.SmoothStep(0f, 1f, _shut);
            _left.localRotation = _leftOpen * Quaternion.Euler(0f, -_swing * turned, 0f);
            _right.localRotation = _rightOpen * Quaternion.Euler(0f, _swing * turned, 0f);
        }

        bool EveryoneIsIn()
        {
            bool all = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                float z = player.transform.position.z;
                if (z > _farZ)
                {
                    return true;
                }

                if (z < _slamZ)
                {
                    return false;
                }

                all = true;
            }

            return all;
        }

        void Slam()
        {
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position);
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 1f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position);
            CameraShake.Add(0.7f);
            _dust.Line(_left.position, _right.position, 1f, 34, 0.6f);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2.6f, Vector3.up, Snow, SnowShade, 18, 3.5f, 0.2f);
        }
    }
}
