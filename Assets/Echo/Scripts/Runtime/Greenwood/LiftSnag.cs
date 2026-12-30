using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// What has rooted in the yard holds the lift's wheel. Whoever steps on too early sets the wheel pulling: the vines swell and shake,
    /// the boards jerk up and drop back, and each pull runs along the ground to whatever still holds on. With the last of it gone the
    /// vines wither and the lift goes, its wheel turning with it.
    /// </summary>
    public sealed class LiftSnag : MonoBehaviour, IStageWork, IRiddle
    {
        const float WitherTime = 1.4f;

        /// <summary>Degrees the wheel turns for a metre of rope.</summary>
        const float Winding = 92f;

        /// <summary>One pull of the wheel: it winds itself up, and slips back (s).</summary>
        const float PullTime = 0.95f, SlipTime = 0.3f;

        /// <summary>The wheel gets this far in a pull (degrees), and the boards this high (m).</summary>
        const float PullTurn = 13f, PullHeight = 0.07f;

        static readonly Color Vine = new Color(0.55f, 0.25f, 0.22f), Thorn = new Color(0.85f, 0.55f, 0.38f), Leaf = new Color(0.8f, 0.36f, 0.26f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardPost _holders;
        [SerializeField] PartyLift _lift;

        [Tooltip("What is seen of the platform. Its floor stays where it is.")]
        [SerializeField] Transform _boards;
        [SerializeField] Transform _vines;
        [SerializeField] Transform _wheel;
        [SerializeField] Material _debrisMaterial;

        Quaternion _rest, _vinesRest;
        Vector3 _boardsRest;
        DustCloud _torn;
        float _strain;
        float _pull;
        float _withered;
        bool _freeAtCheckpoint;

        public bool IsFree => _lift.enabled;

        /// <summary>How hard the vines are straining against somebody's weight now (0 to 1).</summary>
        public float Strain => _strain;

        /// <summary>Pulls they have held so far.</summary>
        public int Held { get; private set; }

        public int Done => IsFree ? 1 : 0;

        public void SetDone(int done)
        {
            _lift.enabled = _freeAtCheckpoint = true;
            _strain = _pull = 0f;
            _withered = 1f;
            _boards.localPosition = _boardsRest;
            _vines.gameObject.SetActive(false);
        }

        void Awake()
        {
            _rest = _wheel.localRotation;
            _vinesRest = _vines.localRotation;
            _boardsRest = _boards.localPosition;
            _torn = new DustCloud(transform, _debrisMaterial, Leaf, Vine, 200);
            _lift.enabled = false;
        }

        public bool IsSolved => IsFree;
        public Vector3 Place => _vines.position;

        /// <summary>The vines tear, though somebody still holds them.</summary>
        public void Solve()
        {
            if (!IsFree)
            {
                Free();
            }
        }

        void OnEnable()
        {
            PartyReturn.Saved += Remember;
            PartyReturn.WentBack += GoBack;
        }

        void OnDisable()
        {
            PartyReturn.Saved -= Remember;
            PartyReturn.WentBack -= GoBack;
        }

        void Remember() => _freeAtCheckpoint = IsFree;

        /// <summary>The party tries again: freed since the last checkpoint, it is held fast once more, down where they get on.</summary>
        void GoBack()
        {
            if (!IsFree || _freeAtCheckpoint)
            {
                return;
            }

            _lift.SetDone(1);
            _lift.enabled = false;
            _strain = _pull = _withered = 0f;
            _boards.localPosition = _boardsRest;
            _vines.localScale = Vector3.one;
            _vines.localRotation = _vinesRest;
            _vines.gameObject.SetActive(true);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (!IsFree)
            {
                if (!_holders.Cleared)
                {
                    Pull(Time.deltaTime);
                    return;
                }

                Free();
            }

            _wheel.localRotation = _rest * Quaternion.Euler(0f, 0f, -Winding * _lift.Ride.Height);
            if (_withered < 1f)
            {
                _withered = Mathf.Min(1f, _withered + Time.deltaTime / WitherTime);
                _vines.localScale = new Vector3(1f - 0.4f * _withered, 1f - _withered, 1f - 0.4f * _withered);
                _vines.gameObject.SetActive(_withered < 1f);
            }
        }

        void Free()
        {
            _lift.enabled = true;
            _boards.localPosition = _boardsRest;
            _vines.localRotation = _vinesRest;
            SoundPlayer.PlayCue(lib => lib.RootTear, volume: 1f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: _vines.position);
            CameraShake.Add(0.3f);
            ShardBurst.Spawn(_debrisMaterial, _vines.position, Vector3.up, Vine, Thorn, 34, 6f, 0.2f);
            GreenCore.Spill(_debrisMaterial, _vines.position, Vector3.up, 6, 6f, 0.18f);
        }

        /// <summary>It strains a little by itself, and hard while somebody stands on the boards. It doesn't move.</summary>
        void Pull(float dt)
        {
            bool loaded = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                loaded |= !player.IsDead && _lift.IsAboard(player.transform.position);
            }

            _strain = Mathf.MoveTowards(_strain, loaded ? 1f : 0f, dt / (loaded ? 0.25f : 0.6f));
            float was = _pull;
            _pull = _strain > 0f ? (_pull + dt) % (PullTime + SlipTime) : 0f;
            if (loaded && (was == 0f || _pull < was))
            {
                SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.2f, worldPos: _wheel.position);
            }

            if (was < PullTime && _pull >= PullTime)
            {
                Slip();
            }

            float tight = (_pull < PullTime ? Mathf.Pow(_pull / PullTime, 0.6f) : 1f - (_pull - PullTime) / SlipTime) * _strain;
            float shiver = Mathf.Sin(Time.time * 41f) * tight;
            float idle = 1.6f * Mathf.Sin(Time.time * 7f) * Mathf.Max(0f, Mathf.Sin(Time.time * 1.3f)) * (1f - _strain);
            _wheel.localRotation = _rest * Quaternion.Euler(0f, 0f, idle - PullTurn * tight + 1.2f * shiver);
            _vines.localScale = new Vector3(1f + 0.16f * tight, 1f - 0.07f * tight, 1f + 0.16f * tight) * (1f + 0.02f * shiver);
            _vines.localRotation = _vinesRest * Quaternion.Euler(0f, 0f, -4f * tight + 1.5f * shiver);
            _boards.localPosition = _boardsRest + _boards.parent.InverseTransformVector(Vector3.up * (PullHeight * tight + 0.008f * shiver));
        }

        /// <summary>The vines win again: the wheel jumps back, leaves fly, and the jerk goes on to all that still holds on out there.</summary>
        void Slip()
        {
            Held++;
            SoundPlayer.PlayCue(lib => lib.BudRustle, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: _vines.position);
            CameraShake.Add(0.16f);
            ShardBurst.Spawn(_debrisMaterial, _vines.position, Vector3.up, Leaf, Thorn, 12, 4.5f, 0.15f);
            foreach (Enemy holder in _holders.Alive)
            {
                Vector3 at = holder.transform.position + Vector3.up * 0.1f, from = _vines.position;
                from.y = at.y;
                _torn.Line(from, at, 0.35f, 22, 0.3f);
                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.6f, Vector3.up, Leaf, Thorn, 9, 3.6f, 0.14f);
            }
        }
    }
}
