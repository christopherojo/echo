using System.Collections.Generic;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round court under the hanging furnace. Against two players Cinderfins climb out of the metal the first time it pours,
    /// and again once the Kiln Pangolin is nearly beaten, fewer where its echoes are about; it rolls over them like over anybody else.
    /// </summary>
    public sealed class KilnArena : BossGround
    {
        [SerializeField] KilnPangolin _pangolin;

        [Tooltip("What climbs out of the metal while two play, and where.")]
        [SerializeField] Enemy _cinder;
        [SerializeField] Vector3[] _places = new Vector3[0];

        [Tooltip("What the ball does to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] Material _shards;

        BossHerd _herd;
        int _calls;

        public KilnPangolin Pangolin => _pangolin;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        /// <summary>How many of them it has rolled over, for tests.</summary>
        public int Trampled => _herd.Trampled;

        protected override string BossTitle => "KILN PANGOLIN";
        protected override Transform BossFocus => _pangolin != null ? _pangolin.transform : null;
        protected override Vector3 Middle => new Vector3(_pangolin.Middle.x, _pangolin.Floor, _pangolin.Middle.y);

        /// <summary>Halfway to the pangolin: as a ball it goes to every edge, and must not leave the picture there.</summary>
        protected override Vector3 Watched => new Vector3(Mathf.Lerp(Middle.x, _pangolin.Brain.Position.x, 0.55f), Middle.y, Mathf.Lerp(Middle.z, _pangolin.Brain.Position.y, 0.55f));
        protected override bool IsBeaten => _pangolin.IsFolded;
        protected override bool WaitForCrownPickup => _pangolin.HasPendingCrownDrop;
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x, position.z) - _pangolin.Middle).magnitude < _pangolin.Radius - 0.1f;
        protected override void StartFight() => _pangolin.Begin();

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_cinder, _places, _shards);
        }

        protected override void LieBeaten(bool pieceTaken) => _pangolin.BeGone(pieceTaken);

        protected override void ResetFight()
        {
            _pangolin.ResetFight();
            _herd.Dismiss();
            _calls = 0;
        }

        void OnEnable() => _pangolin.Happened += Follow;
        void OnDisable() => _pangolin.Happened -= Follow;

        void Follow(PangolinEvent one)
        {
            if (one.Kind == PangolinEventKind.Launch)
            {
                _herd.NextRun();
            }
            else if (one.Kind == PangolinEventKind.PourRuns && Difficulty.Together(Party.Players.Count) && _calls < _pangolin.Brain.Stage)
            {
                _calls = _pangolin.Brain.Stage;

                // Where its echoes roll they take the place of some of them: never more than two bodies besides it.
                int count = _pangolin.Brain.Tricks > 0f ? Mathf.Min(_places.Length, PangolinEchoes.Most - _calls) : _places.Length;
                if (count > 0)
                {
                    _herd.Call(count, Party.Players);
                }
            }
        }

        void LateUpdate()
        {
            if (_pangolin.IsFolded && _herd.Living.Count > 0)
            {
                _herd.Dismiss();
            }

            _herd.ForgetDead();
            PangolinBrain brain = _pangolin.Brain;
            brain.Crowd = _herd.Living.Count;
            if (brain.Phase == PangolinPhase.Roll && !brain.Digs && !brain.IsInAir)
            {
                _herd.Trample(brain.Position, brain.Forward, _pangolin.Config.BallRadius + 0.5f, _pangolin.Config.BallRadius, _trample);
            }
        }
    }
}
