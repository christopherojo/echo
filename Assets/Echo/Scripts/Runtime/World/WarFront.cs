using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The First War Front: two remembered formations charge across their own strips of the road on a fixed cycle
    /// (<see cref="ChargeBand"/>). Spears rise before any motion; only a formation that is moving can hit, once per
    /// player per charge; the ground between the strips is always safe. No gates. Once every living player is past
    /// <see cref="_endZ"/> (the Silent Road), the memory ends.
    /// </summary>
    public sealed class WarFront : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Strip
        {
            public float Z = 238f;
            public float Depth = 3f;
            public float FromX = 5f;
            public float ToX = 21f;
            public float Delay;

            [Tooltip("The formation (moved along X), and its spears (raised before the charge).")]
            public Transform Formation;

            public Transform[] Spears = new Transform[0];
        }

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Strip[] _strips = new Strip[0];
        [Min(0.1f)] [SerializeField] float _cycle = 4.8f;
        [Min(0f)] [SerializeField] float _warning = 1.2f;
        [Min(0.1f)] [SerializeField] float _cross = 1.6f;

        [Tooltip("The formation's size along X (m).")]
        [Min(0.1f)] [SerializeField] float _formationWidth = 2.4f;

        [SerializeField] float _damage = 15f;
        [SerializeField] float _knockback = 7f;
        [SerializeField] float _playerRadius = 0.4f;

        [Tooltip("The memory ends once every living player is past this Z.")]
        [SerializeField] float _endZ = 261f;

        ChargeBand[] _bands;
        float _time;
        readonly HashSet<(int strip, int player, int cycle)> _struck = new HashSet<(int, int, int)>();

        public IReadOnlyList<ChargeBand> Bands => _bands;
        public float Time => _time;
        public bool Ended { get; private set; }
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _bands = new ChargeBand[_strips.Length];
            for (int i = 0; i < _strips.Length; i++)
            {
                Strip s = _strips[i];
                _bands[i] = new ChargeBand(s.Z, s.Depth, s.FromX, s.ToX, s.Delay, _cycle, _warning, _cross, _formationWidth);
            }

            Present();
        }

        void Update()
        {
            if (GamePause.IsPaused || Ended)
            {
                return;
            }

            _time += UnityEngine.Time.deltaTime;
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool anyoneBefore = false;
            for (int p = 0; p < players.Count; p++)
            {
                PlayerController player = players[p];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 position = player.transform.position;
                anyoneBefore |= position.z < _endZ;
                for (int i = 0; i < _bands.Length; i++)
                {
                    ChargeBand band = _bands[i];
                    var key = (i, player.GetInstanceID(), band.CycleIndex(_time));
                    if (band.Strikes(_time, position, _playerRadius) && _struck.Add(key))
                    {
                        HitsDealt++;
                        float direction = Mathf.Sign(band.ToX - band.FromX);
                        player.ReceiveHit(new IncomingHit(_damage, new Vector3(direction, 0f, 0f), _knockback));
                    }
                }
            }

            if (!anyoneBefore && players.Count > 0)
            {
                Ended = true;
            }

            Present();
        }

        void Present()
        {
            for (int i = 0; i < _strips.Length; i++)
            {
                Strip strip = _strips[i];
                if (strip.Formation == null)
                {
                    continue;
                }

                ChargeBand band = _bands[i];
                ChargePhase phase = band.PhaseAt(_time);
                bool shown = !Ended && phase != ChargePhase.Waiting;
                strip.Formation.gameObject.SetActive(shown);
                Vector3 at = strip.Formation.position;
                strip.Formation.position = new Vector3(band.FormationX(_time), at.y, strip.Z);
                foreach (Transform spear in strip.Spears)
                {
                    // Spears rest low; they rise in the warning and stay up through the charge.
                    float raise = phase == ChargePhase.Waiting ? 0f : Mathf.Clamp01(band.CycleTime(_time) / Mathf.Max(0.01f, _warning * 0.5f));
                    spear.localRotation = Quaternion.Euler(Mathf.Lerp(70f, 0f, raise), 0f, 0f);
                }
            }
        }
    }
}
