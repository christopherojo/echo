using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Belfry Stag's court in Greenwood's crown. Against two players Leafwings come down after each time it has rung its
    /// bells; it runs them over like anybody else who is in its way.
    /// </summary>
    public sealed class StagArena : BossGround
    {
        [SerializeField] BelfryStag _stag;

        [Tooltip("What comes down while two play, and where; so many the first time, one more the next.")]
        [SerializeField] Enemy _wing;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [Min(0)] [SerializeField] int _first = 2;

        [Tooltip("What its rack does to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] Material _shards;
        [SerializeField] string _runHint = "It runs where its rack points. Put a post in its way.";
        [SerializeField] string _echoHint = "Its echo runs the same way again.";
        [Min(0f)] [SerializeField] float _hintLasts = 7f;

        BossHerd _herd;
        float _runSaid;
        float _echoSaid;

        public BelfryStag Stag => _stag;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        protected override string BossTitle => "BELFRY STAG";
        protected override Transform BossFocus => _stag != null ? _stag.transform : null;
        protected override Vector3 Middle => new Vector3(_stag.Court.Middle.x, _stag.Floor, _stag.Court.Middle.y);
        protected override bool IsBeaten => _stag.IsBeaten;
        protected override bool WaitForCrownPickup => _stag.HasPendingCrownDrop;
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x, position.z) - _stag.Court.Middle).magnitude < _stag.Court.Radius - 0.1f;
        protected override void StartFight() => _stag.Begin();

        /// <summary>What a post is good for is said until one has caught it, or for long enough; then what the echo does.</summary>
        protected override string Hint
        {
            get
            {
                StagBrain brain = _stag.Brain;
                bool runs = brain.Phase == StagPhase.Scrape || brain.Phase == StagPhase.Run || brain.Phase == StagPhase.Turn || brain.Phase == StagPhase.Brake;
                if (runs && brain.Peals == 0 && brain.Snags == 0 && _runSaid < _hintLasts)
                {
                    _runSaid += Time.deltaTime;
                    return _runHint;
                }

                if (runs && brain.Peals > 0 && _echoSaid < _hintLasts * 0.6f)
                {
                    _echoSaid += Time.deltaTime;
                    return _echoHint;
                }

                return "";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_wing, _places, _shards);
        }

        protected override void ResetFight()
        {
            _stag.ResetFight();
            _herd.Dismiss();
        }

        void OnEnable() => _stag.Happened += Follow;
        void OnDisable() => _stag.Happened -= Follow;

        void Follow(StagEvent one)
        {
            if (one.Kind == StagEventKind.Launch)
            {
                _herd.NextRun();
            }
            else if (one.Kind == StagEventKind.Pealed && Party.Players.Count > 1)
            {
                _herd.Call(_first + one.Index - 1, Party.Players);
            }
        }

        void LateUpdate()
        {
            if (_stag.IsBeaten && _herd.Living.Count > 0)
            {
                _herd.Dismiss();
            }

            _herd.ForgetDead();
            StagBrain brain = _stag.Brain;
            if (brain.Phase == StagPhase.Run)
            {
                _herd.Trample(brain.Position, brain.Forward, _stag.Config.RackReach, _stag.Config.RunHalfWidth, _trample);
            }
        }
    }
}
