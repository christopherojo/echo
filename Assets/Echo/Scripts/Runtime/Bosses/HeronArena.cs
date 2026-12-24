using System.Collections.Generic;
using Echo.Enemies;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The drowned court behind Fenlight's gate. The more of its four lanterns are out, the darker it gets. Against two players
    /// Snuffwings come for the light whenever a lantern has gone out and the last of them are gone.
    /// </summary>
    public sealed class HeronArena : BossGround
    {
        [SerializeField] LanternHeron _heron;
        [SerializeField] Dusk _dusk;

        [Tooltip("What comes for the light while two play, and from where.")]
        [SerializeField] Enemy _moth;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [SerializeField] Material _shards;

        [Tooltip("No sooner than this after the last time (s).")]
        [Min(0f)] [SerializeField] float _rest = 12f;

        [Tooltip("What its wing and its feet do to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] string _spearHint = "Its light shows where it strikes. Stand, and parry or roll at the last moment: the bill sticks.";
        [SerializeField] string _pairHint = "It strikes at you both. If both of you answer, the bill sticks.";
        [SerializeField] string _lanternHint = "It puts the lanterns out. Carry the light from one that burns to one that doesn't.";
        [Min(0f)] [SerializeField] float _hintLasts = 7f;

        /// <summary>How dark it is with some lanterns out; it takes this long to get as dark as it gets (s).</summary>
        const float Dimmer = 0.3f, DarkTime = 1.1f;

        BossHerd _herd;
        float _called;
        float _spearSaid;
        float _lanternSaid;

        public LanternHeron Heron => _heron;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        protected override string BossTitle => "LANTERN HERON";
        protected override Transform BossFocus => _heron != null ? _heron.transform : null;
        protected override Vector3 Middle => new Vector3(_heron.Middle.x, _heron.Floor, _heron.Middle.y);

        /// <summary>A little toward the heron: in the air it goes past every edge.</summary>
        protected override Vector3 Watched => Vector3.Lerp(Middle, new Vector3(_heron.Brain.Position.x, Middle.y, _heron.Brain.Position.y), 0.35f);
        protected override bool IsBeaten => _heron.IsFolded;
        protected override bool WaitForCrownPickup => _heron.HasPendingCrownDrop;
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x, position.z) - _heron.Middle).magnitude < _heron.Radius - 0.1f;
        protected override void StartFight() => _heron.Begin();

        /// <summary>What makes the bill stick is said until somebody has done it, or for long enough; then what to do about the lanterns.</summary>
        protected override string Hint
        {
            get
            {
                HeronBrain brain = _heron.Brain;
                if (brain.Phase == HeronPhase.Spear && brain.Catches == 0 && _spearSaid < _hintLasts)
                {
                    _spearSaid += Time.deltaTime;
                    return brain.AnswersNeeded > 1 ? _pairHint : _spearHint;
                }

                if (brain.Burning < _heron.Lanterns.Count && _lanternSaid < _hintLasts)
                {
                    _lanternSaid += Time.deltaTime;
                    return _lanternHint;
                }

                return "";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_moth, _places, _shards);
        }

        protected override void ResetFight()
        {
            _heron.ResetFight();
            _herd.Dismiss();
            _called = 0f;
        }

        void OnEnable() => _heron.Happened += Follow;

        void OnDisable()
        {
            _heron.Happened -= Follow;
            _dusk.Night = 0f;
        }

        void Follow(HeronEvent one)
        {
            if (one.Kind == HeronEventKind.WingDown)
            {
                _herd.NextRun();
            }
            else if (one.Kind == HeronEventKind.PutOut && Party.Players.Count > 1 && _herd.Living.Count == 0 && _called <= 0f)
            {
                _called = _rest;
                _herd.Call(_places.Length, Party.Players);
            }
        }

        void LateUpdate()
        {
            if (_heron.IsFolded && _herd.Living.Count > 0)
            {
                _herd.Dismiss();
            }

            _herd.ForgetDead();
            _called = _herd.Living.Count > 0 ? _rest : _called - Time.deltaTime;
            HeronBrain brain = _heron.Brain;
            float dark = State != CourtState.Fighting ? 0f : brain.Burning == 0 ? 1f : Dimmer * (1f - (float)brain.Burning / _heron.Lanterns.Count);
            _dusk.Night = _heron.Night = Mathf.MoveTowards(_dusk.Night, dark, Time.deltaTime / DarkTime);
            if (brain.Phase == HeronPhase.Skim && brain.Height < 0.8f)
            {
                var ahead = brain.Forward;
                Vector2 low = brain.Position + new Vector2(ahead.y, -ahead.x) * (brain.LowWing * (_heron.Config.WingFrom + _heron.Config.WingTo) * 0.5f);
                _herd.Trample(low, ahead, 1.2f, (_heron.Config.WingTo - _heron.Config.WingFrom) * 0.5f, _trample);
            }
        }
    }
}
