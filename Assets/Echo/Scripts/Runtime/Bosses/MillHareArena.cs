using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    public enum MillFightState
    {
        /// <summary>Open from the south; the north route is shut.</summary>
        Waiting,
        Fighting,

        /// <summary>The Hare is down; the shard waits at the court centre.</summary>
        Won,

        /// <summary>The shard is taken: the wheel settles and the north route is open.</summary>
        Done,
    }

    /// <summary>
    /// The mill court around the Mill Hare: walking in starts the fight and brings a partner who is behind in beside a
    /// player who is inside, so nobody is shut out; the way back closes while it runs. A wipe resets the Hare and opens
    /// the way back (players return to the checkpoint before the court). Defeat leaves one shared crown shard; taking it
    /// settles the wheel's afterimage and opens the north route. The won state lives in the scene, so retrying from a
    /// later checkpoint keeps it. (There is no save system yet: quitting loses it.)
    /// </summary>
    public sealed class MillHareArena : MonoBehaviour
    {
        [SerializeField] MillHare _hare;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Vector3 _centre = new Vector3(13f, 0f, 208f);

        [Tooltip("Walking this close to the centre (m) starts the fight.")]
        [SerializeField] float _startRadius = 7.8f;

        [Tooltip("The court's radius (m): anyone outside it while the fight runs is brought in.")]
        [SerializeField] float _courtRadius = 9.1f;

        [SerializeField] GameObject _southGate;
        [SerializeField] GameObject _northGate;
        [SerializeField] GameObject _shard;
        [SerializeField] Transform _wheelGhost;
        [SerializeField] Transform _wheel;

        [Tooltip("How long the wheel's afterimage takes to settle into the wheel (s).")]
        [SerializeField] float _settleTime = 1.5f;

        float _wonTime;
        float _settle;
        Vector3 _ghostStartPosition;
        Quaternion _ghostStartRotation;

        public MillFightState State { get; private set; }
        public MillHare Hare => _hare;
        public GameObject Shard => _shard;
        public bool SouthClosed => _southGate != null && _southGate.activeSelf;
        public bool NorthOpen => _northGate == null || !_northGate.activeSelf;

        /// <summary>Crown shards taken here: 0 or 1, never more.</summary>
        public int ShardsTaken { get; private set; }

        public int Wipes { get; private set; }

        void Awake()
        {
            if (_wheelGhost != null)
            {
                _ghostStartPosition = _wheelGhost.position;
                _ghostStartRotation = _wheelGhost.rotation;
            }

            SetGates(south: false, north: true);
            if (_shard != null)
            {
                _shard.SetActive(false);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused || _hare == null)
            {
                return;
            }

            switch (State)
            {
                case MillFightState.Waiting:
                    if (AnyoneWithin(_startRadius))
                    {
                        State = MillFightState.Fighting;
                        BringEveryoneIn();
                        SetGates(south: true, north: true);
                        _hare.Begin();
                    }

                    break;

                case MillFightState.Fighting:
                    if (_hare.IsDefeated)
                    {
                        State = MillFightState.Won;
                        _wonTime = 0f;
                        SetGates(south: false, north: true);
                    }
                    else if (EveryoneDown())
                    {
                        Wipes++;
                        _hare.ResetFight();
                        SetGates(south: false, north: true);
                        State = MillFightState.Waiting;
                    }
                    else
                    {
                        // A partner who joins or drops back mid-fight is never stuck behind the closed gate.
                        BringEveryoneIn();
                    }

                    break;

                case MillFightState.Won:
                    _wonTime += Time.deltaTime;
                    if (_shard != null)
                    {
                        bool show = _wonTime >= _hare.Config.ShardDelay;
                        _shard.SetActive(show);
                        if (show)
                        {
                            _shard.transform.rotation = Quaternion.Euler(0f, Time.time * 60f, 0f);
                            if (TakerOfShard() != null)
                            {
                                TakeShard();
                            }
                        }
                    }

                    break;

                case MillFightState.Done:
                    SettleWheel();
                    break;
            }
        }

        void TakeShard()
        {
            ShardsTaken = 1;
            _shard.SetActive(false);
            SetGates(south: false, north: false);
            State = MillFightState.Done;
            _settle = 0f;
        }

        PlayerController TakerOfShard()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _shard.transform.position;
                offset.y = 0f;
                if (offset.magnitude <= _hare.Config.ShardPickupRadius)
                {
                    return player;
                }
            }

            return null;
        }

        void SettleWheel()
        {
            if (_wheelGhost == null || !_wheelGhost.gameObject.activeSelf)
            {
                return;
            }

            _settle += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_settle / _settleTime));
            Vector3 to = _wheel != null ? _wheel.position : _ghostStartPosition;
            Quaternion toRotation = _wheel != null ? _wheel.rotation : _ghostStartRotation;
            _wheelGhost.SetPositionAndRotation(Vector3.Lerp(_ghostStartPosition, to, t), Quaternion.Slerp(_ghostStartRotation, toRotation, t));
            if (t >= 1f)
            {
                _wheelGhost.gameObject.SetActive(false);
            }
        }

        public bool WheelSettled => _wheelGhost == null || !_wheelGhost.gameObject.activeSelf;

        void SetGates(bool south, bool north)
        {
            if (_southGate != null)
            {
                _southGate.SetActive(south);
            }

            if (_northGate != null)
            {
                _northGate.SetActive(north);
            }
        }

        /// <summary>True when the position is on the court (within its radius).</summary>
        public bool IsOnCourt(Vector3 position)
        {
            Vector3 offset = position - _centre;
            offset.y = 0f;
            return offset.magnitude <= _courtRadius;
        }

        bool AnyoneWithin(float radius)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _centre;
                offset.y = 0f;
                if (offset.magnitude <= radius)
                {
                    return true;
                }
            }

            return false;
        }

        bool EveryoneDown()
        {
            if (_joinManager.Players.Count == 0)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead)
                {
                    return false;
                }
            }

            return true;
        }

        void BringEveryoneIn()
        {
            PlayerController anchor = null;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && IsOnCourt(player.transform.position))
                {
                    anchor = player;
                    break;
                }
            }

            if (anchor == null)
            {
                return;
            }

            int placed = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || IsOnCourt(player.transform.position))
                {
                    continue;
                }

                // Beside the player who is in, toward the middle of the court.
                placed++;
                Vector3 toCentre = _centre - anchor.transform.position;
                toCentre.y = 0f;
                Vector3 side = toCentre.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, toCentre.normalized) : Vector3.right;
                Vector3 spot = anchor.transform.position + (toCentre.normalized * 0.8f + side) * (1.2f * placed);
                if (!IsOnCourt(spot))
                {
                    spot = Vector3.MoveTowards(spot, _centre, (spot - _centre).magnitude - (_courtRadius - 1.2f));
                }

                spot.y = anchor.transform.position.y;
                player.PlaceAt(spot);
            }
        }
    }
}
