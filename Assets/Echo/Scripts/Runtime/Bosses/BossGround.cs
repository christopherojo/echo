using System;
using Echo.CameraRig;
using Echo.Level;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Open ground a boss is fought on: coming far enough onto it starts the fight, brings a partner along and shuts both ways
    /// off it, while the shared camera takes in all of it. A wipe opens the way back and starts it over; once the boss is
    /// beaten the way on is open.
    /// </summary>
    public abstract class BossGround : MonoBehaviour, IStageWork
    {
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The fight starts once a living player on the ground is past this Z.")]
        [SerializeField] float _startZ;

        [Tooltip("Shut while the fight runs.")]
        [SerializeField] GameObject _wayBack;

        [Tooltip("Shut until the boss is beaten.")]
        [SerializeField] GameObject _wayOn;

        [Tooltip("The camera's view of the ground, used only while the fight runs.")]
        [SerializeField] CameraOverlook _view;

        [Tooltip("The view just outside, which would fight with it over the camera.")]
        [SerializeField] CameraOverlook _entryView;
        [SerializeField] CinemachineTargetGroup _group;

        [Tooltip("The middle of the ground counts this much as a player for the camera's aim.")]
        [Min(0f)] [SerializeField] float _middleWeight = 1f;

        [SerializeField] Caption _words;
        [SerializeField] string _hint = "";
        [Min(0f)] [SerializeField] float _hintTime = 7f;

        [Tooltip("Once the boss is beaten, the way on opens after this long (s).")]
        [Min(0f)] [SerializeField] float _endTime = 2.4f;

        float _stateTime;
        Transform _centre;
        BossEntrance _entrance;

        public CourtState State { get; private set; }
        public bool Closed => _wayBack.activeSelf;
        public bool WayOnOpen => !_wayOn.activeSelf;
        public int Wipes { get; private set; }
        protected PlayerJoinManager Party => _joinManager;

        /// <summary>Raised whenever any boss fight begins, so leftover road guards can leave cleanly and music shifts to the boss theme.</summary>
        public static event Action FightStarted;

        /// <summary>Raised whenever any boss fight ends (victory or party wipe), so music can glide back to the biome theme.</summary>
        public static event Action FightEnded;

        /// <summary>Notifies listeners that a boss fight has begun.</summary>
        public static void NotifyFightStarted() => FightStarted?.Invoke();

        /// <summary>Notifies listeners that a boss fight has ended.</summary>
        public static void NotifyFightEnded() => FightEnded?.Invoke();

        /// <summary>Asked while <see cref="FightEnded"/> is raised: the boss was sent away, so nobody has won and nobody has lost.</summary>
        public static bool WasCalledOff { get; private set; }

        /// <summary>Notifies listeners that a boss that was called has been sent away again before the fight was decided.</summary>
        public static void NotifyFightCalledOff()
        {
            WasCalledOff = true;
            FightEnded?.Invoke();
            WasCalledOff = false;
        }

        protected abstract Vector3 Middle { get; }
        protected abstract bool IsBeaten { get; }

        /// <summary>When true, keeps the exit sealed after victory until the dropped Crown Piece is collected.</summary>
        protected virtual bool WaitForCrownPickup => false;

        /// <summary>It is beaten, and nobody has taken its piece of the crown yet.</summary>
        protected virtual bool PieceLeft => WaitForCrownPickup;
        protected abstract bool IsInside(Vector3 position);
        protected abstract void StartFight();
        protected abstract void ResetFight();

        /// <summary>What to say later in the fight, at the moment it is needed ("": nothing).</summary>
        protected virtual string Hint => "";

        /// <summary>Short boss title for the non-blocking entrance reveal ("": none).</summary>
        protected virtual string BossTitle => "";

        /// <summary>Transform the entrance camera focuses briefly before returning to the party.</summary>
        protected virtual Transform BossFocus => null;

        /// <summary>1: beaten, but its piece of the crown still lies there. 2: that is taken too.</summary>
        public int Done => State != CourtState.Won ? 0 : PieceLeft ? 1 : 2;

        public void SetDone(int done)
        {
            Enter(CourtState.Won);
            _stateTime = _endTime;
            LieBeaten(pieceTaken: done >= 2);
            _wayBack.SetActive(false);
            _wayOn.SetActive(done < 2);
            _view.On = false;
            _entryView.On = true;
        }

        /// <summary>The boss fell before the party left the game: nothing of it is there but, unless somebody took it, its piece of the crown.</summary>
        protected virtual void LieBeaten(bool pieceTaken)
        {
        }

        protected virtual void Awake()
        {
            _wayBack.SetActive(false);
            _wayOn.SetActive(true);
            _view.On = false;
            _centre = new GameObject("Middle").transform;
            _centre.SetParent(transform, false);
        }

        protected virtual void Start()
        {
            if (!string.IsNullOrEmpty(BossTitle))
            {
                _entrance = BossEntrance.Ensure(gameObject, _joinManager, BossTitle, BossFocus ?? _centre);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _stateTime += Time.deltaTime;
            if (State != CourtState.Waiting)
            {
                _centre.position = Vector3.MoveTowards(_centre.position, Watched, WatchSpeed * Time.deltaTime);
            }

            switch (State)
            {
                case CourtState.Waiting:
                    if (PartyFight.Anyone(_joinManager.Players, position => IsInside(position) && position.z >= _startZ))
                    {
                        Enter(CourtState.Fighting);
                        _wayBack.SetActive(true);
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, Middle);

                        // The first time the boss has to notice them, and its fight begins in the middle of that.
                        bool notices = _entrance != null && _entrance.IsToldInFull;
                        if (!notices)
                        {
                            StartFight();
                        }

                        NotifyFightStarted();
                        See(true);
                        if (_entrance != null)
                        {
                            _entrance.Play(BossTitle, BossFocus ?? _centre, notices ? StartFight : (Action)null);
                        }
                    }

                    break;

                case CourtState.Fighting:
                    if (IsBeaten)
                    {
                        Enter(CourtState.Won);
                        _wayBack.SetActive(false);
                        _words.Show("");
                        NotifyFightEnded();
                    }
                    else if (PartyFight.EveryoneDown(_joinManager.Players))
                    {
                        Wipes++;
                        if (_entrance != null)
                        {
                            _entrance.Stop();
                        }

                        ResetFight();
                        BreakableCrate.MendAll(IsInside);
                        _wayBack.SetActive(false);
                        _words.Show("");
                        Enter(CourtState.Waiting);
                        See(false);
                        _view.Stop();
                        NotifyFightEnded();
                    }
                    else
                    {
                        PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, Middle);
                        string wanted = _stateTime < _hintTime ? _hint : Hint;
                        if (_words.Shown != wanted)
                        {
                            _words.Show(wanted);
                        }
                    }

                    break;

                case CourtState.Won:
                    if (_stateTime >= _endTime && _wayOn.activeSelf && !WaitForCrownPickup)
                    {
                        // The camera stays for its end.
                        _wayOn.SetActive(false);
                        See(false);
                    }

                    break;
            }
        }

        /// <summary>Whom and what the players' camera has in the picture.</summary>
        protected CinemachineTargetGroup InView => _group;

        /// <summary>What the camera keeps in view besides the players. A boss that crosses the whole ground may pull this along.</summary>
        protected virtual Vector3 Watched => Middle;

        /// <summary>That point moves no faster than this (m/s), so that the picture doesn't sway.</summary>
        const float WatchSpeed = 5f;

        /// <summary>The camera draws back over the ground and keeps its middle in view, so that the boss is seen coming.</summary>
        void See(bool ground)
        {
            _view.On = ground;
            _entryView.On = !ground;
            if (ground)
            {
                _centre.position = Middle;
                _group.AddMember(_centre, _middleWeight, 2f);
            }
            else
            {
                _group.RemoveMember(_centre);
            }
        }

        void Enter(CourtState state)
        {
            State = state;
            _stateTime = 0f;
        }
    }
}
