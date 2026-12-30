using Echo.Player;
using Echo.Session;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The edge of the ring. While a boss is there it is shut by mist, as every boss's own ground is: nobody stands safely outside and
    /// strikes in. Whoever comes up to the mist from outside is taken in, so nobody is shut out either; whoever practises elsewhere is
    /// left alone. It opens the moment the boss is beaten or sent away. The camera keeps an eye on the boss meanwhile.
    /// </summary>
    public sealed class RingEdge : MonoBehaviour
    {
        /// <summary>Whoever is no nearer to the middle than this, seen from the mist, stands in it when it comes; later so far behind it (m).</summary>
        const float InMist = -0.7f, Behind = 0.2f;
        const float PutIn = 1.4f, Storey = 4f;

        /// <summary>How much the boss counts for the camera beside a player, and how wide it is there (m).</summary>
        const float BossWeight = 0.7f, BossWide = 2f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] TrainingCourseConfig _config;
        [SerializeField] RingCaller _ring;

        [Tooltip("All of the mist, switched off as long as nobody is called.")]
        [SerializeField] GameObject _mist;

        [Tooltip("The stone at which one calls: a boss walks through it, and one can still strike it to send the boss away.")]
        [SerializeField] Collider _stone;

        [Tooltip("What the shared camera follows.")]
        [SerializeField] CinemachineTargetGroup _group;

        Transform _watched;

        public bool IsShut => _mist.activeSelf;

        void Awake() => _mist.SetActive(false);

        void OnDisable()
        {
            _mist.SetActive(false);
            Watch(null);
        }

        void Update()
        {
            bool shut = _ring.IsBossFight, comes = shut && !_mist.activeSelf;
            _mist.SetActive(shut);
            _stone.isTrigger = shut;

            Watch(shut ? _ring.Boss.Body : null);
            for (int i = 0; shut && i < _joinManager.Players.Count; i++)
            {
                TakeIn(_joinManager.Players[i], comes ? InMist : Behind);
            }
        }

        void TakeIn(PlayerController player, float past)
        {
            if (player == null || player.IsDead)
            {
                return;
            }

            Vector3 offset = player.transform.position - transform.position;
            float high = Mathf.Abs(offset.y);
            offset.y = 0f;
            float far = offset.magnitude;
            if (high > Storey || far <= _config.RingRadius + past || far > _config.RingRadius + _config.MistCatches)
            {
                return;
            }

            Vector3 inside = transform.position + offset / far * (_config.RingRadius - PutIn);
            player.PlaceAt(inside);
            PracticeCheer.Show(inside + Vector3.up, player.PlayerIndex, 1.8f, 0.8f);
        }

        void Watch(Transform boss)
        {
            if (_watched == boss)
            {
                return;
            }

            if (_watched != null && _group != null)
            {
                _group.RemoveMember(_watched);
            }

            _watched = boss;
            if (_watched != null && _group != null)
            {
                _group.AddMember(_watched, BossWeight, BossWide);
            }
        }
    }
}
