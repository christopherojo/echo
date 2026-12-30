using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The wreck's bell has to be rung out. Every toll calls another boarding party; whoever is quick may ring again before
    /// the last one is beaten. After a lost try it has to be rung from the first toll again, and they all come again. A light in the bell says that it hangs still and may be struck, and of the teeth round it one
    /// comes up with each toll that counted. From three players on they take turns at it, so that everybody has to get through to the
    /// bell once while the others keep the boarders off them: over it hangs a light for each in the colour of their cloak, small and
    /// breathing while their toll is awaited, large once they have rung (<see cref="HandLight"/>).
    /// </summary>
    public sealed class BellSeal : Seal, IStageWork, IRiddle
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] StrikeBell _bell;

        [Tooltip("Posts on call: the first toll brings the first of them, and so on.")]
        [SerializeField] GuardPost[] _boarders = new GuardPost[0];

        [Header("What it shows")]
        [Tooltip("The bell's mouth, where the light sits.")]
        [SerializeField] Transform _mouth;

        [Tooltip("On the deck under the bell: the middle of the ring of teeth.")]
        [SerializeField] Transform _ringAt;
        [SerializeField] Material _tooth;
        [SerializeField] Material _toothLit;
        [SerializeField] Material _glow;
        [SerializeField] Material _sparks;

        const float LightsHigh = 0.8f, LightsApart = 0.55f;

        readonly List<int> _able = new List<int>();
        readonly List<PlayerController> _turns = new List<PlayerController>();
        HandLight[] _hands;
        CallLight _light;
        ToothRing _ring;
        float _up;
        bool _wiped;

        public TollWork Work { get; private set; }
        public override bool IsDone => Work.IsDone;
        public override Vector3 Heart => _mouth.position;

        /// <summary>It glows: a blow on it would count.</summary>
        public bool Calls => _light.IsOn;
        bool Together => _joinManager.Players.Count > 1;

        void Awake()
        {
            Work = new TollWork(_config);
            _bell.Struck += OnStruck;
            _light = new CallLight(transform, _glow, _sparks, 0.95f);
            _hands = new HandLight[PlayerDeviceRoster.MaxPlayers];
            for (int i = 0; i < _hands.Length; i++)
            {
                _hands[i] = new HandLight(transform, 0.36f);
            }
        }

        /// <summary>As many tolls as it took, and this much more: it is rung out. Half rung is not rung.</summary>
        const int RungOut = 100;

        public int Done => IsDone ? Work.Tolls + RungOut : 0;

        public void SetDone(int done)
        {
            Work.Restore(done % RungOut, all: done >= RungOut);
            _up = IsDone ? Work.Needed(Together) : Work.Tolls;
        }

        public bool IsSolved => IsDone;
        public Vector3 Place => Heart;

        /// <summary>It is rung out with one toll, and nobody more comes aboard.</summary>
        public void Solve()
        {
            if (!IsDone)
            {
                Work.Restore(Work.Needed(Together), all: true);
                CameraShake.Add(0.5f);
                SoundPlayer.PlayCue(lib => lib.BellWest, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: _bell.transform.position, duckAmbience: true);
            }
        }

        void OnDestroy()
        {
            _ring?.Destroy();
            if (_bell != null)
            {
                _bell.Struck -= OnStruck;
            }
        }

        /// <summary>From three on: those on their feet, a controller in their hands. Nobody else is waited for.</summary>
        void TakeTurns()
        {
            _able.Clear();
            _turns.Clear();
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; players.Count > 2 && i < players.Count; i++)
            {
                if (!players[i].IsDead && players[i].InputSource.Devices.Count > 0)
                {
                    _able.Add(players[i].PlayerIndex);
                    _turns.Add(players[i]);
                }
            }

            Work.TakeTurns(_able);
        }

        void OnStruck(StrikeBell bell)
        {
            TakeTurns();
            bool isStill = !IsDone && Work.IsStill;
            if (!Work.Strike(Together, bell.LastStriker))
            {
                // It hung still, and yet it didn't count: somebody else's turn. Their lights throw sparks.
                for (int i = 0; isStill && i < _turns.Count; i++)
                {
                    if (Work.MayRing(_turns[i].PlayerIndex))
                    {
                        ShardBurst.Spawn(ShardBurst.DefaultMaterial, LightAt(i), Vector3.up, _turns[i].Color, Color.white, 9, 2.4f, 0.09f);
                    }
                }

                return;
            }

            // The whole deck feels a toll that counted.
            CameraShake.Add(0.5f);
            if (!Work.IsDone && Work.Tolls <= _boarders.Length)
            {
                _boarders[Work.Tolls - 1].CallAgain();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Work.Tick(Time.deltaTime);
            TakeTurns();
            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Work.BeginAnew();
            }

            Present(Time.deltaTime);
        }

        void Present(float deltaTime)
        {
            // One tooth for each toll it takes: more of them as soon as a second player is there.
            int needed = IsDone && _ring != null ? _ring.Teeth : Work.Needed(Together);
            if (_ring == null || _ring.Teeth != needed)
            {
                _ring?.Destroy();
                _ring = new ToothRing(_ringAt, needed, 1.55f, new Vector3(0.62f, 0.5f, 0.3f), 0.08f, _tooth, _toothLit);
            }

            float before = _up;
            _up = Mathf.MoveTowards(_up, IsDone ? needed : Work.Tolls, deltaTime * 2.2f);
            if (Mathf.FloorToInt(_up) > Mathf.FloorToInt(before))
            {
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.7f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: _ringAt.position);
            }

            _ring.Show(_up);
            bool near = PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.CallRange * _config.CallRange);
            _light.Tick(deltaTime, near && !IsDone && Work.IsStill, _mouth.position);
            for (int i = 0; i < _hands.Length; i++)
            {
                bool shows = near && !IsDone && i < _turns.Count;
                Color? cloak = shows ? _turns[i].Color : (Color?)null;
                _hands[i].Tick(deltaTime, shows, LightAt(i), shows && !Work.MayRing(_turns[i].PlayerIndex) ? cloak : null, cloak);
            }
        }

        Vector3 LightAt(int turn) => HandLight.InRow(_bell.transform.position + Vector3.up * LightsHigh, turn, Mathf.Max(1, _turns.Count), LightsApart);
    }
}
