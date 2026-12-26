using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The drowned court behind Fenlight's gate. The more of its four lanterns are out, the darker it gets. Against two players
    /// Snuffwings come for the light whenever a lantern has gone out and the last of them are gone. The darker it is, the more the
    /// players' own cloaks shine.
    /// </summary>
    public sealed class HeronArena : BossGround
    {
        [SerializeField] LanternHeron _heron;
        [SerializeField] Dusk _dusk;
        [SerializeField] Flame _flame;

        [Tooltip("What comes for the light while two play, and from where.")]
        [SerializeField] Enemy _moth;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [SerializeField] Material _shards;

        [Tooltip("No sooner than this after the last time (s).")]
        [Min(0f)] [SerializeField] float _rest = 12f;

        [Tooltip("What its wing and its feet do to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;

        /// <summary>How dark it is with some lanterns out; it takes this long to get as dark as it gets (s).</summary>
        const float Dimmer = 0.5f, DarkTime = 1.1f;

        readonly List<CloakLight> _cloaks = new List<CloakLight>();
        BossHerd _herd;
        float _called;

        public LanternHeron Heron => _heron;
        public IReadOnlyList<Enemy> Herd => _herd.Living;

        /// <summary>One for each player.</summary>
        public IReadOnlyList<CloakLight> Cloaks => _cloaks;

        protected override string BossTitle => "LANTERN HERON";
        protected override Transform BossFocus => _heron != null ? _heron.transform : null;
        protected override Vector3 Middle => new Vector3(_heron.Middle.x, _heron.Floor, _heron.Middle.y);

        /// <summary>A little toward the heron: in the air it goes past every edge.</summary>
        protected override Vector3 Watched => Vector3.Lerp(Middle, new Vector3(_heron.Brain.Position.x, Middle.y, _heron.Brain.Position.y), 0.35f);
        protected override bool IsBeaten => _heron.IsFolded;
        protected override bool WaitForCrownPickup => _heron.HasPendingCrownDrop;
        protected override bool IsInside(Vector3 position) => (new Vector2(position.x, position.z) - _heron.Middle).magnitude < _heron.Radius - 0.1f;
        protected override void StartFight() => _heron.Begin();

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_moth, _places, _shards);
        }

        protected override void LieBeaten(bool pieceTaken) => _heron.BeGone(pieceTaken);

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
            if (_flame != null)
            {
                _flame.InFight = false;
            }

            foreach (CloakLight cloak in _cloaks)
            {
                cloak.Remove();
            }

            _cloaks.Clear();
        }

        /// <summary>Whoever plays has a light of their own, and so has their planted echo.</summary>
        void ShineCloaks(float share)
        {
            IReadOnlyList<PlayerController> players = Party.Players;
            for (int i = _cloaks.Count - 1; i >= 0; i--)
            {
                if (_cloaks[i].IsGone)
                {
                    _cloaks[i].Remove();
                    _cloaks.RemoveAt(i);
                }
            }

            foreach (PlayerController player in players)
            {
                if (player != null && !_cloaks.Exists(cloak => cloak.Player == player))
                {
                    _cloaks.Add(new CloakLight(player, transform));
                }
            }

            foreach (CloakLight cloak in _cloaks)
            {
                cloak.Show(share, _heron.Config, Time.deltaTime);
            }
        }

        void Follow(HeronEvent one)
        {
            if (one.Kind == HeronEventKind.WingDown)
            {
                _herd.NextRun();
            }
            else if (one.Kind == HeronEventKind.PutOut && _heron.Brain.Phase != HeronPhase.Rise && Party.Players.Count > 1 && _herd.Living.Count == 0 && _called <= 0f)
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
            if (_flame != null)
            {
                _flame.InFight = State == CourtState.Fighting;
            }

            HeronBrain brain = _heron.Brain;
            ShineCloaks(State == CourtState.Fighting && !_heron.IsFolded ? _heron.Config.CloaksWith(brain.Burning) : 0f);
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
