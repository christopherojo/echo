using System.Collections.Generic;
using Echo.Enemies;
using Echo.Session;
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

        [Tooltip("What comes down while two play, and where; so many after each peal. Its echoes are on the floor by then, and it should stay open.")]
        [SerializeField] Enemy _wing;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [Min(0)] [SerializeField] int _wings = 1;

        [Tooltip("What its rack does to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] Material _shards;

        /// <summary>So many extra bodies at once, wings and echoes together; one echo there always is.</summary>
        const int MostOthers = 2;

        BossHerd _herd;

        public BelfryStag Stag => _stag;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        protected override string BossTitle => "BELFRY STAG";
        protected override Transform BossFocus => _stag != null ? _stag.transform : null;
        protected override Vector3 Middle => new Vector3(_stag.Court.Middle.x, _stag.Floor, _stag.Court.Middle.y);
        protected override bool IsBeaten => _stag.IsBeaten;
        protected override bool WaitForCrownPickup => _stag.HasPendingCrownDrop;
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x, position.z) - _stag.Court.Middle).magnitude < _stag.Court.Radius - 0.1f;
        protected override void StartFight() => _stag.Begin();

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_wing, _places, _shards);
        }

        protected override void LieBeaten(bool pieceTaken) => _stag.BeGone(pieceTaken);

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
            else if (one.Kind == StagEventKind.Pealed && Difficulty.Together(Party.Players.Count))
            {
                _herd.Call(_wings, Party.Players, BossHerd.OneMore(Party.Players.Count));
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
            brain.Wood.Room = Mathf.Max(1, MostOthers - _herd.Living.Count);
            if (brain.Phase == StagPhase.Run)
            {
                _herd.Trample(brain.Position, brain.Forward, _stag.Config.RunReach, _stag.Config.RunHalfWidth, _trample);
            }
        }
    }
}
