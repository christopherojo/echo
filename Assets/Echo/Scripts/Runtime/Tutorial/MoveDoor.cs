using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Something right across the way that gives way to one combined move (N012): a board hung on a rope overhead, a wedge to be
    /// driven in from above, shoots that bend away from a slow blade, a ram to be thrust through the snow. Any other blow makes it
    /// swing a little. While somebody stands before it, the picture of the move is up.
    /// </summary>
    public sealed class MoveDoor : MonoBehaviour, IHittable, IStageWork, IRiddle
    {
        /// <summary>One piece that moves, about its own pivot and in its own axes.</summary>
        [Serializable]
        public sealed class Piece
        {
            public Transform Part;

            [Tooltip("How far a wrong blow swings it (m, degrees).")]
            public Vector3 NudgeMove;
            public Vector3 NudgeTurn;

            [Tooltip("Where the right one takes it (m, degrees).")]
            public Vector3 OpenMove;
            public Vector3 OpenTurn;

            [Tooltip("When it starts after the blow, and how long it takes (s).")]
            public float After;
            public float Time = 0.5f;

            [Tooltip("It gathers speed, like something let go.")]
            public bool Falls;

            [Tooltip("Nothing of it is seen afterwards.")]
            public bool Gone;

            [NonSerialized] public Vector3 Home;
        }

        [SerializeField] MoveDoorConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] GuardMove _needs;
        [SerializeField] Piece[] _pieces = new Piece[0];

        [Tooltip("What lies there once it is open.")]
        [SerializeField] GameObject _rest;

        [Tooltip("What nobody walks through until it is open.")]
        [SerializeField] Collider[] _blocks = new Collider[0];

        [Tooltip("The colours of what flies off it.")]
        [SerializeField] Color _chips = Color.white;
        [SerializeField] Color _chipsLight = Color.white;

        MoveDoorState _state;
        MoveSign _sign;
        AbilityGuide _guide;
        bool _settled;

        public MoveDoorState State => _state ??= _config != null
            ? new MoveDoorState(_needs, _config.ClearAfter, _config.NudgeTime, _config.NudgeSwings)
            : new MoveDoorState(_needs, 0.45f, 0.75f, 2.5f);

        public bool IsOpen => State.IsOpen;
        public bool WayClear => State.WayClear;

        /// <summary>The move whose picture is up, if any.</summary>
        public PlayerAbility? Shown => _sign != null ? _sign.Shown : null;

        public int Done => IsOpen ? 1 : 0;

        public void SetDone(int done)
        {
            State.Finish();
            if (_rest != null)
            {
                _rest.SetActive(true);
            }

            Pose();
        }

        public bool IsSolved => IsOpen;
        public Vector3 Place => transform.position;

        /// <summary>It gives way as if the right move had met it.</summary>
        public void Solve()
        {
            if (!IsOpen)
            {
                State.Open();
                Open(transform.position + Vector3.up, transform.forward, _needs == GuardMove.DashSlash);
            }
        }

        public bool IsFoe => false;

        public bool IsHitBy(in HitInfo hit) => !IsOpen;

        void Awake()
        {
            foreach (Piece piece in _pieces)
            {
                piece.Home = piece.Part.localPosition;
            }

            if (_rest != null)
            {
                _rest.SetActive(false);
            }
        }

        void Start()
        {
            _guide = _joinManager != null ? _joinManager.GetComponentInChildren<AbilityGuide>() : null;
            _sign = MoveSign.Create(transform);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            DoorAnswer answer = State.Strike(hit);
            Vector3 at = Struck(hit.AttackerIndex);
            Vector3 back = -hit.Direction + Vector3.up * 0.5f;
            bool soft = _needs == GuardMove.DashSlash;
            if (answer == DoorAnswer.Wrong)
            {
                float loud = soft ? 0.8f : 0.6f;
                if (soft)
                {
                    SoundPlayer.PlayCue(lib => lib.BudRustle, volume: loud, pitchJitter: 0.06f, worldPos: at);
                }
                else
                {
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: loud, pitchJitter: 0.05f, worldPos: at);
                }

                ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, back, _chipsLight, _chips, 5, 2.4f, 0.06f);
            }
            else if (answer == DoorAnswer.Opens)
            {
                Open(at, hit.Direction, soft);
            }

            return false;
        }

        void Open(Vector3 at, Vector3 along, bool soft)
        {
            CameraShake.Add(soft ? 0.15f : _config != null ? _config.OpenShake : 0.4f);
            if (soft)
            {
                SoundPlayer.PlayCue(lib => lib.RootTear, worldPos: at);
            }
            else if (_needs == GuardMove.Aerial)
            {
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, worldPos: at);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.ShellShatter, worldPos: at);
            }

            for (int side = -1; side <= 1; side++)
            {
                Vector3 from = transform.position + transform.right * (side * 1.1f) + Vector3.up * 0.9f;
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, from, along + Vector3.up * 0.7f, _chipsLight, _chips, 14, 4.8f, soft ? 0.1f : 0.18f, settle: true);
                if (soft)
                {
                    GreenCore.Spill(ShardBurst.DefaultMaterial, from, along + Vector3.up * 0.7f, 2, 4.8f, 0.1f, settle: true);
                }
            }

            if (_rest != null)
            {
                _rest.SetActive(true);
            }

            if (_sign != null && _sign.Shown.HasValue)
            {
                _sign.Done();
            }
        }

        /// <summary>Where the blade met it, roughly.</summary>
        Vector3 Struck(int attacker)
        {
            if (_joinManager != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player != null && player.PlayerIndex == attacker)
                    {
                        return Vector3.MoveTowards(player.transform.position, transform.position, 1.2f) + Vector3.up;
                    }
                }
            }

            return transform.position + Vector3.up;
        }

        void Update()
        {
            if (_settled)
            {
                return;
            }

            State.Tick(Time.deltaTime);
            Pose();
            ShowPicture();
        }

        void Pose()
        {
            bool done = State.WayClear;
            float nudge = IsOpen ? 0f : State.Nudge;
            foreach (Piece piece in _pieces)
            {
                float part = IsOpen ? MoveDoorState.Part(State.SinceOpened, piece.After, piece.Time, piece.Falls) : 0f;
                piece.Part.localPosition = piece.Home + piece.NudgeMove * nudge + piece.OpenMove * part;
                piece.Part.localRotation = Quaternion.Euler(piece.NudgeTurn * nudge + piece.OpenTurn * part);
                if (part >= 1f && piece.Gone)
                {
                    piece.Part.gameObject.SetActive(false);
                }

                done &= part >= 1f;
            }

            foreach (Collider block in _blocks)
            {
                block.enabled = !State.WayClear;
            }

            _settled = done;
        }

        /// <summary>One picture at a time: the guide's own goes first, and nothing shows over a pause or on the road.</summary>
        void ShowPicture()
        {
            if (_sign == null || IsOpen)
            {
                return;
            }

            bool near = false, keyboard = false;
            PadInHand pad = default;
            float reach = _config != null ? _config.SignReach : 7.5f;
            if (_joinManager != null && !AbilityGuideState.ShouldSuppress(GamePause.IsPaused, StageTravel.IsTravelling, false, false) && (_guide == null || !_guide.Shown.HasValue))
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player == null)
                    {
                        continue;
                    }

                    PadInHand onPad = HudCorner.InHand(player.InputSource);
                    if (onPad && !pad)
                    {
                        pad = onPad;
                        _sign.PadOf = player.PlayerIndex;
                    }

                    keyboard |= !onPad;
                    near |= !player.IsDead && (player.transform.position - transform.position).sqrMagnitude < reach * reach;
                }
            }

            if (near)
            {
                _sign.Show(Picture(_needs), keyboard, pad);
            }
            else
            {
                _sign.Hide();
            }
        }

        public static PlayerAbility Picture(GuardMove move)
        {
            return move switch
            {
                GuardMove.Aerial => PlayerAbility.AerialSlash,
                GuardMove.JumpingHeavy => PlayerAbility.PlungingSmash,
                GuardMove.DashSlash => PlayerAbility.DashSlash,
                GuardMove.RollingLunge => PlayerAbility.RollingLunge,
                GuardMove.Echo => PlayerAbility.PlantedEcho,
                _ => PlayerAbility.ChargedHeavy,
            };
        }
    }
}
