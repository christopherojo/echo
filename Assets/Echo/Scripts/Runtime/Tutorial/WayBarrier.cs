using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Something right across the way that one blow, and no lesser one, breaks: dry thorns, a barricade, a walled-up gateway.
    /// It rings and shivers under a blow that is too weak, shows every good one, and leaves its remains beside the way. Where the
    /// blow is a lesson, every player owes it one: their own bolt falls under it, in the colour of their cloak.
    /// </summary>
    public sealed class WayBarrier : MonoBehaviour, IHittable, IStageWork, IRiddle
    {
        const float ShiverTime = 0.32f;

        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] BlowNeeded _needs;

        [Tooltip("It whole, then as it looks after each good blow.")]
        [SerializeField] GameObject[] _looks = new GameObject[0];

        [Tooltip("What stays when it is broken; lets everyone through.")]
        [SerializeField] GameObject _rest;
        [SerializeField] BoxCollider _blocker;

        [Tooltip("One for each player. None: any single blow by anybody will do.")]
        [SerializeField] LessonBolts _bolts;

        [Tooltip("The colours of what flies off it.")]
        [SerializeField] Color _chips = Color.white;
        [SerializeField] Color _chipsLight = Color.white;

        [Tooltip("Where the remembered guard shows the blow, looking at it.")]
        [SerializeField] Transform _lesson;

        readonly List<int> _players = new List<int>(PlayerDeviceRoster.MaxPlayers);
        Predicate<int> _hasDone;
        BarrierState _state;
        float _shiver;
        float _shiverSize;

        public BarrierState State => _state ??= new BarrierState(_needs, Blows());
        public BlowNeeded Needs => _needs;
        public bool IsBroken => State.IsBroken;
        public Transform Lesson => _lesson;

        /// <summary>Every player has to strike it.</summary>
        public bool IsForEach => _bolts != null;
        public LessonBolts Bolts => _bolts;

        /// <summary>When a player last struck it (scaled time); long ago until then.</summary>
        public float LastStruck { get; private set; } = float.NegativeInfinity;

        public bool IsFoe => false;

        int Blows()
        {
            if (_config == null)
            {
                return 1;
            }

            return _needs == BlowNeeded.Any ? 1 : _needs == BlowNeeded.Heavy ? _config.BarricadeBlows : _config.WalledGateBlows;
        }

        void Awake() => Dress();

        public int Done => IsBroken ? 1 : 0;

        public void SetDone(int done)
        {
            State.Finish();
            if (_bolts != null)
            {
                _bolts.BeGone();
            }

            Dress();
        }

        public bool IsSolved => IsBroken;
        public Vector3 Place => transform.position;

        /// <summary>It breaks as under the last good blow, and with it whatever bolts still hold it.</summary>
        public void Solve()
        {
            if (!IsBroken)
            {
                State.Finish();
                Break(transform.forward);
                Dress();
            }
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            BlowAnswer answer = State.Strike(hit);
            if (answer == BlowAnswer.Nothing)
            {
                return false;
            }

            LastStruck = Time.time;
            Vector3 at = Touched(hit.AttackerIndex);
            Vector3 back = -hit.Direction + Vector3.up * 0.5f;
            switch (answer)
            {
                case BlowAnswer.Bounced:
                    Shiver(0.03f);
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.05f, worldPos: at);
                    ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, back, _chipsLight, _chips, 5, 2.6f, 0.06f);
                    break;
                case BlowAnswer.NotYours:
                    Shiver(0.03f);
                    if (_bolts != null)
                    {
                        _bolts.Rattle();
                    }

                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, worldPos: at);
                    break;
                case BlowAnswer.Cracked:
                    Shiver(0.09f);
                    CameraShake.Add(0.25f);
                    SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.9f, worldPos: at);
                    ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, back, _chipsLight, _chips, 18, 4.6f, 0.16f, settle: true);
                    break;
                case BlowAnswer.Broken:
                    Break(hit.Direction);
                    break;
            }

            Dress();
            return false;
        }

        /// <summary>The remembered blow lands: it answers, but only the living break it.</summary>
        public void Remember()
        {
            if (IsBroken)
            {
                return;
            }

            Shiver(0.045f);
            Vector3 at = Touched(-1);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.35f, pitchJitter: 0.05f, worldPos: at);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, -transform.forward + Vector3.up * 0.6f, _chipsLight, _chips, 8, 3f, 0.09f);
        }

        void Break(Vector3 along)
        {
            bool thorns = _needs == BlowNeeded.Any;
            float wide = _blocker != null ? _blocker.size.x : 3f;
            int bursts = Mathf.Max(3, Mathf.RoundToInt(wide));
            for (int i = 0; i < bursts; i++)
            {
                float side = ((i + 0.5f) / bursts - 0.5f) * wide * 0.85f;
                Vector3 at = transform.position + transform.right * side + Vector3.up * 0.7f;
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, at, along + Vector3.up * 0.7f, _chipsLight, _chips, 14, 5.6f, thorns ? 0.12f : 0.24f, settle: true);
                if (thorns)
                {
                    GreenCore.Spill(ShardBurst.DefaultMaterial, at, along + Vector3.up * 0.7f, 2, 5.6f, 0.11f, settle: true);
                }
            }

            CameraShake.Add(thorns ? 0.12f : _needs == BlowNeeded.Heavy ? 0.4f : 0.6f);
            Vector3 middle = transform.position + Vector3.up;
            if (thorns)
            {
                SoundPlayer.PlayCue(lib => lib.BudRustle, worldPos: middle);
            }
            else
            {
                SoundPlayer.PlayCue(lib => lib.ShellShatter, worldPos: middle);
            }
        }

        /// <summary>Where the blade met it; for a remembered blow, in front of the one who remembers.</summary>
        Vector3 Touched(int attacker)
        {
            if (_blocker == null)
            {
                return transform.position + Vector3.up;
            }

            Vector3 from = _lesson != null ? _lesson.position : transform.position;
            if (_joinManager != null)
            {
                foreach (PlayerController player in _joinManager.Players)
                {
                    if (player != null && player.PlayerIndex == attacker)
                    {
                        from = player.transform.position;
                    }
                }
            }

            return _blocker.ClosestPoint(from + Vector3.up);
        }

        void PresentBolts()
        {
            _players.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    _players.Add(player.PlayerIndex);
                }
            }

            if (State.SetPupils(_players))
            {
                Break(transform.forward);
                Dress();
            }

            _hasDone ??= State.HasDone;
            _bolts.Present(_players, _hasDone, Time.deltaTime);
        }

        void Shiver(float size)
        {
            _shiver = ShiverTime;
            _shiverSize = size;
        }

        void Dress()
        {
            int look = IsBroken ? -1 : Mathf.Min(State.Taken, _looks.Length - 1);
            for (int i = 0; i < _looks.Length; i++)
            {
                _looks[i].SetActive(i == look);
            }

            if (_rest != null)
            {
                _rest.SetActive(IsBroken);
            }

            if (_blocker != null)
            {
                _blocker.enabled = !IsBroken;
            }
        }

        void Update()
        {
            if (_bolts != null)
            {
                PresentBolts();
            }

            if (_shiver <= 0f)
            {
                return;
            }

            _shiver = Mathf.Max(0f, _shiver - Time.deltaTime);
            float left = _shiver / ShiverTime;
            float by = Mathf.Sin(left * 40f) * left * _shiverSize;
            foreach (GameObject look in _looks)
            {
                look.transform.localPosition = new Vector3(by * 0.4f, 0f, by);
            }
        }
    }
}
