using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Enemies;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A winch with two levers that are struck in turn until gates somewhere else open. Two players take a lever each, keep the
    /// wheel from running back, and hold off the guards its noise calls in. One player gets by with a few strokes and no such
    /// guards. Once wound it stays wound, also after a wipe. Ice can hold it fast until the guards of its hall are beaten. From
    /// then on exactly the lever that is next glows yellow; struck, its light runs over to the other. How far it is wound shows on
    /// it (<see cref="WinchShow"/>).
    /// </summary>
    public sealed class Winch : MonoBehaviour, IStageWork, IRiddle
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] HighmarchConfig _config;

        [Tooltip("Left, right.")]
        [SerializeField] WinchLever[] _levers = new WinchLever[WinchWork.Levers];

        [Tooltip("The wheel: turns about its local Z.")]
        [SerializeField] Transform _wheel;

        [Tooltip("What it opens: plain gates, or the great one.")]
        [SerializeField] LiftGate[] _gates = new LiftGate[0];
        [SerializeField] HeavyGate _greatGate;

        [Tooltip("With two players, each of these comes running once the wheel is this far round: the first at the first stroke, the rest spread over the work.")]
        [SerializeField] GuardPost[] _relief = new GuardPost[0];

        [Tooltip("Optional: the levers are fast in the ice until these are beaten.")]
        [SerializeField] GuardPost _roomGuard;
        [SerializeField] WinchIce _ice;

        [Tooltip("Optional: what shows how far it is.")]
        [SerializeField] WinchShow _show;

        [Tooltip("Where the camera looks as the great gate opens.")]
        [SerializeField] Vector3 _gateFocusPosition;
        [SerializeField] CavePassage _cavePassage;

        /// <summary>The camera looks at the ice as it goes if somebody is this near (m).</summary>
        const float ThawSeenFrom = 30f;

        /// <summary>The snow that comes down half way is watched for so long before the camera looks at the gate (s).</summary>
        const float SnowFirst = 1f;

        WinchWork _work;
        Quaternion _wheelRest;
        float _shown;
        bool _thawing;
        bool _thawedAtCheckpoint;
        float _sinceHalf;
        bool _glanced;

        public bool IsTurned => _work.IsDone;

        /// <summary>The ice has not let go of it yet; without ice: its hall is still guarded. Guards who come back later don't freeze it.</summary>
        public bool IsFrozen => _ice != null ? !_ice.IsLoose : IsGuarded;

        bool IsGuarded => _roomGuard != null && !_roomGuard.Cleared;

        /// <summary>0 at rest, 1 when it is wound up.</summary>
        public float Share => _work.Share(Together);

        bool Together => _joinManager.Players.Count > 1;

        /// <summary>The lever that glows: the one to strike now. -1: none, for it is fast in the ice or wound up.</summary>
        public int Next => IsFrozen ? -1 : _work.Next;

        public bool IsSolved => IsTurned;
        public Vector3 Place => transform.position;

        /// <summary>The ice lets go and the wheel goes round by itself, all in one: the snow comes down and the gate opens.</summary>
        public void Solve()
        {
            if (IsTurned)
            {
                return;
            }

            _thawing = true;
            if (_ice != null)
            {
                _ice.Melt(_config.WinchThaw);
            }

            _work.Finish();
            Wind();
            ShowTurn();
        }

        /// <summary>1: the ice has let go of it. 2: it is wound up as well.</summary>
        public int Done => IsTurned ? 2 : _thawing ? 1 : 0;

        public void SetDone(int done)
        {
            _thawing = _thawedAtCheckpoint = true;
            if (_ice != null)
            {
                _ice.BeGone();
            }

            if (done < 2)
            {
                return;
            }

            _work.Finish();
            _shown = 1f;
            _glanced = true;
            if (_show != null)
            {
                _show.Finish();
            }
        }

        void Awake()
        {
            _work = new WinchWork(_config);
            _wheelRest = _wheel.localRotation;
            foreach (WinchLever lever in _levers)
            {
                lever.Struck += OnStruck;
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

        void Remember() => _thawedAtCheckpoint = _thawing;

        /// <summary>The party tries again: ice that went since the last checkpoint holds it once more, unless it is wound up already.</summary>
        void GoBack()
        {
            if (_thawing && !_thawedAtCheckpoint && !IsTurned)
            {
                _thawing = false;
                _ice.Freeze();
            }
        }

        void OnDestroy()
        {
            foreach (WinchLever lever in _levers)
            {
                if (lever != null)
                {
                    lever.Struck -= OnStruck;
                }
            }
        }

        void OnStruck(WinchLever lever)
        {
            if (IsFrozen)
            {
                if (_ice != null)
                {
                    _ice.Chip(lever.transform.position + new Vector3(0f, 0.6f, -0.6f));
                }

                return;
            }

            if (!_work.Strike(System.Array.IndexOf(_levers, lever), Together))
            {
                if (!IsTurned)
                {
                    // It is the other one's turn: a dead knock, nothing moves, and the right one flares up.
                    _levers[_work.Next].Flare();
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.35f, pitchJitter: 0.05f, cooldown: 0.12f, worldPos: lever.transform.position);
                }

                return;
            }

            lever.PutOut(IsTurned ? null : _levers[_work.Next]);
            ShowTurn();
            Wind();
        }

        /// <summary>A stroke that counted, or all of them at once.</summary>
        void Wind()
        {
            if (_show != null)
            {
                _show.Stroke(Share);
            }

            SoundPlayer.PlayCue(lib => lib.Winch, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: _wheel.position);
            if (IsTurned)
            {
                OpenUp();
            }
            else if (Together)
            {
                for (int i = 0; i < _relief.Length; i++)
                {
                    if (_relief[i] != null && Share * _relief.Length >= i)
                    {
                        _relief[i].Call();
                    }
                }
            }
        }

        /// <summary>Half way, once the snow is down, somebody alone sees what it is all for: the gate has come ajar. Two have their hands full.</summary>
        void GlanceAtGate(float dt)
        {
            if (_glanced || _greatGate == null || _work.LoadsDown == 0)
            {
                return;
            }

            _sinceHalf += dt;
            if (_sinceHalf < SnowFirst)
            {
                return;
            }

            _glanced = true;
            if (IsTurned || Together)
            {
                return;
            }

            if (_cavePassage != null)
            {
                _cavePassage.PeekOutdoors(_config.WinchGlance + 0.1f);
            }

            _greatGate.Rattle();
            MechanismCameraFocus.Play(this, _gateFocusPosition, duration: _config.WinchGlance, focusWeight: 12f);
        }

        void OpenUp()
        {
            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _wheel.position);
            CameraShake.Add(0.5f);
            foreach (LiftGate gate in _gates)
            {
                gate.Open();
            }

            if (_greatGate == null)
            {
                return;
            }

            // The whole of it is worth seeing, unless somebody is still at their throats.
            _greatGate.Open();
            float look = AnyRelief() ? _config.GateGlance : _greatGate.Time + 0.5f;
            if (_cavePassage != null)
            {
                _cavePassage.PeekOutdoors(look + 0.1f);
            }

            MechanismCameraFocus.Play(this, _gateFocusPosition, duration: look, focusWeight: 12f, letterbox: true);
        }

        bool AnyRelief()
        {
            foreach (GuardPost post in _relief)
            {
                if (post != null && post.Alive.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_ice != null && !_thawing && !IsGuarded)
            {
                _thawing = true;
                _ice.Melt(_config.WinchThaw);
                if (PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < ThawSeenFrom * ThawSeenFrom))
                {
                    MechanismCameraFocus.Play(this, _wheel.position + new Vector3(0f, -0.6f, -2f), _config.WinchThaw + 0.4f, focusWeight: 6f);
                }
            }

            _work.Tick(Time.deltaTime, Together);
            GlanceAtGate(Time.deltaTime);
            ShowTurn();
            _shown = Mathf.MoveTowards(_shown, Share, Time.deltaTime / _config.WinchTurnTime);
            _wheel.localRotation = _wheelRest * Quaternion.Euler(0f, 0f, 360f * _config.WinchTurns * _shown);
            if (_show != null)
            {
                _show.Tick(Time.deltaTime, _shown, _work.LoadsDown);
            }
        }

        /// <summary>The levers stand as they should, and the one that is next glows. At the very moment of the blow, so that it is never both and never none.</summary>
        void ShowTurn()
        {
            for (int i = 0; i < _levers.Length; i++)
            {
                _levers[i].IsDown = !_work.IsUp(i);
                _levers[i].Glows = i == Next;
                _levers[i].Hurries = _work.IsSlipping(Together);
            }
        }
    }
}
