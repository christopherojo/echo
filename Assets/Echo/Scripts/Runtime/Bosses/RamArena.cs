using System.Collections.Generic;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round court the Clockhorn Ram lies buried in. Against two players a few of its herd come down with it after each
    /// avalanche, only one if its echo runs as well; it runs them over like anybody else who is in its way.
    /// </summary>
    public sealed class RamArena : BossGround
    {
        [SerializeField] ClockhornRam _ram;

        [Tooltip("What comes down with it while two play, and where; so many the first time, one more each time after.")]
        [SerializeField] Enemy _calf;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [Min(0)] [SerializeField] int _first = 2;

        [Tooltip("What its horns do to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] Material _shards;

        BossHerd _herd;
        int _calls;

        public ClockhornRam Ram => _ram;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        /// <summary>How many of its own it has run over, for tests.</summary>
        public int Trampled => _herd.Trampled;

        protected override string BossTitle => "CLOCKHORN RAM";
        protected override Transform BossFocus => _ram != null ? _ram.transform : null;
        protected override Vector3 Middle => new Vector3(_ram.Court.Middle.x, _ram.Floor, _ram.Court.Middle.y);

        /// <summary>Follows the Ram partway up the north slope during its avalanche so it stays in frame (issue 9).</summary>
        protected override Vector3 Watched => _ram.Brain.Phase == RamPhase.Leave || _ram.Brain.Phase == RamPhase.Above
            ? Vector3.Lerp(Middle, _ram.transform.position, 0.55f)
            : Middle;

        protected override bool IsBeaten => _ram.IsFolded;
        protected override bool WaitForCrownPickup => _ram.HasPendingCrownDrop;

        /// <summary>Whoever goes over the court's edge still belongs to it: the edge brings them back, not the closed gate.</summary>
        protected override bool IsInside(Vector3 position)
        {
            Vector2 off = new Vector2(position.x, position.z) - _ram.Court.Middle;
            float radius = _ram.Court.Radius;
            return off.magnitude < radius - 0.1f || off.magnitude < radius + 10f && off.y > 1.6f - radius;
        }

        protected override void StartFight()
        {
            _ram.Begin();
            _calls = _ram.Brain.Avalanches;
        }

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_calf, _places, _shards);
        }

        protected override void LieBeaten(bool pieceTaken) => _ram.BeGone(pieceTaken);

        protected override void ResetFight()
        {
            _ram.ResetFight();
            _herd.Dismiss();
            _calls = 0;
        }

        void OnEnable() => _ram.Happened += Follow;
        void OnDisable() => _ram.Happened -= Follow;

        void Follow(RamEvent one)
        {
            if (one.Kind == RamEventKind.Launch)
            {
                _herd.NextRun();
            }
            else if (one.Kind == RamEventKind.Landed && Difficulty.Together(Party.Players.Count))
            {
                bool echo = _ram.Brain.HasEcho; // never more than two bodies besides its own
                _herd.Call(echo ? 1 : _first + _calls, Party.Players, echo ? 0 : BossHerd.OneMore(Party.Players.Count));
                _calls++;
            }
        }

        void LateUpdate()
        {
            if (_ram.IsFolded && _herd.Living.Count > 0)
            {
                _herd.Dismiss();
            }

            _herd.ForgetDead();
            RamBrain brain = _ram.Brain;
            if (brain.Phase == RamPhase.Drive)
            {
                _herd.Trample(brain.Position, brain.Forward, _ram.Config.HornReach, _ram.Config.RunHalfWidth, _trample);
            }
        }
    }
}
