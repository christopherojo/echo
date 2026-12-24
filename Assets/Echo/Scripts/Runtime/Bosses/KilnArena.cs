using System.Collections.Generic;
using Echo.Enemies;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round court under the hanging furnace. Against two players Cinderfins climb out of the metal the first time it pours,
    /// and again once the Kiln Pangolin is nearly beaten; it rolls over them like over anybody else.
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
        [SerializeField] string _rollHint = "Parry the ball, or strike it hard from the ground, and it goes back.";
        [SerializeField] string _bladeHint = "Break the blades before they fly home. Its coat grows thinner.";
        [Min(0f)] [SerializeField] float _hintLasts = 6f;

        BossHerd _herd;
        int _calls;
        float _rollSaid;
        float _bladeSaid;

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

        /// <summary>What sends the ball back is said until somebody has done it, or for long enough; then what the blades are for.</summary>
        protected override string Hint
        {
            get
            {
                PangolinBrain brain = _pangolin.Brain;
                if (brain.Phase == PangolinPhase.Roll && brain.Cracks == 0 && brain.Returns == 0 && _rollSaid < _hintLasts)
                {
                    _rollSaid += Time.deltaTime;
                    return _rollHint;
                }

                if (brain.Blades.Out > 0 && brain.Blades.Broken == 0 && _bladeSaid < _hintLasts)
                {
                    _bladeSaid += Time.deltaTime;
                    return _bladeHint;
                }

                return "";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_cinder, _places, _shards);
        }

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
            else if (one.Kind == PangolinEventKind.PourRuns && Party.Players.Count > 1 && _calls < _pangolin.Brain.Stage)
            {
                _calls = _pangolin.Brain.Stage;
                _herd.Call(_places.Length, Party.Players);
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
            if (brain.Phase == PangolinPhase.Roll && !brain.Digs)
            {
                _herd.Trample(brain.Position, brain.Forward, _pangolin.Config.BallRadius + 0.5f, _pangolin.Config.BallRadius, _trample);
            }
        }
    }
}
