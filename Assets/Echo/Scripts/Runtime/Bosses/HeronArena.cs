using System.Collections.Generic;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The drowned court behind Fenlight's gate. The more of its four lanterns are out, the darker it gets. In a fight for two
    /// Snuffwings come for the light whenever a lantern has gone out and the last of them are gone. The darker it is, the more the
    /// players' own cloaks shine.
    /// </summary>
    public sealed class HeronArena : BossGround
    {
        [SerializeField] LanternHeron _heron;
        [SerializeField] Dusk _dusk;
        [SerializeField] Flame _flame;

        [Tooltip("What comes for the light in a fight for two, and from where: the last place is for one more, if it is a fight for more.")]
        [SerializeField] Enemy _moth;
        [SerializeField] Vector3[] _places = new Vector3[0];
        [SerializeField] Material _shards;

        [Tooltip("No sooner than this after the last time (s).")]
        [Min(0f)] [SerializeField] float _rest = 12f;

        [Tooltip("What its wing and its feet do to one of them.")]
        [Min(0f)] [SerializeField] float _trample = 60f;

        /// <summary>How dark it is with some lanterns out; it takes this long to get as dark as it gets (s).</summary>
        const float Dimmer = 0.5f, DarkTime = 1.1f;

        /// <summary>So many come at a time in a fight for two.</summary>
        const int Moths = 2;

        /// <summary>None of them comes this soon (s).</summary>
        const float NoMothsAtFirst = 8f;

        /// <summary>What its entrance shows: so much round a place a little nearer than the middle (m).</summary>
        const float Seen = 9f, SeenNearer = 1.5f;

        /// <summary>As it comes down the camera has all of it in the picture: its head is this high (m), counts so much, and is let go again in so long (s).</summary>
        const float HeadHigh = 6.5f, HeadWeight = 1.6f, HeadGoes = 1.4f;

        /// <summary>So much of the floor before them stays in the picture (m).</summary>
        const float SeenBefore = 4f;

        readonly List<CloakLight> _cloaks = new List<CloakLight>();
        BossHerd _herd;
        Transform _head;
        float _headSeen;

        /// <summary>The floor a little nearer to the camera than whoever stands nearest, so that both see themselves above the bar while it lands.
        /// Not later: whoever stands at the gate would be hidden by its great lantern.</summary>
        Transform _before;
        float _beforeSeen;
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
        protected override void StartFight()
        {
            // The lanterns that go out as it lands call nobody yet.
            _called = NoMothsAtFirst;
            _heron.Begin(brief: Wipes > 0);
        }

        protected override void Awake()
        {
            base.Awake();
            _herd = new BossHerd(_moth, _places, _shards);
        }

        /// <summary>It comes from above: the picture is of the water and of them, and not of a place in the sky.</summary>
        protected override void Start()
        {
            base.Start();
            GetComponent<BossEntrance>().Frame(Middle + Vector3.back * SeenNearer, Seen);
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

        /// <summary>Whoever stands at the edge of the court would only see its legs come down.</summary>
        void LookAtItsHead(float dt)
        {
            Look(ref _head, "Its Head", ref _headSeen, State == CourtState.Fighting && _heron.Brain.Arrives, HeadWeight, Middle + Vector3.up * HeadHigh, dt);
        }

        void LookBeforeThem(float dt)
        {
            Vector3 nearest = Middle;
            bool any = false;
            foreach (PlayerController player in Party.Players)
            {
                Vector3 at = player.transform.position;
                if (!any || at.z < nearest.z)
                {
                    (nearest, any) = (at, true);
                }
            }

            Look(ref _before, "The Floor before Them", ref _beforeSeen, State == CourtState.Fighting && _heron.Brain.Arrives, 1f, new Vector3(nearest.x, Middle.y, nearest.z - SeenBefore), dt);
        }

        /// <summary>One more thing for the camera to keep in the picture, which comes and goes gently.</summary>
        void Look(ref Transform what, string called, ref float seen, bool wanted, float weight, Vector3 at, float dt)
        {
            if (wanted && what == null)
            {
                what = new GameObject(called).transform;
                what.SetParent(transform, false);
                InView.AddMember(what, 0f, 1f);
            }

            if (what == null)
            {
                return;
            }

            seen = Mathf.MoveTowards(seen, wanted ? 1f : 0f, dt / HeadGoes);
            if (seen <= 0f && !wanted)
            {
                InView.RemoveMember(what);
                Destroy(what.gameObject);
                what = null;
                return;
            }

            what.position = at;
            int place = InView.FindMember(what);
            CinemachineTargetGroup.Target target = InView.Targets[place];
            target.Weight = weight * Mathf.SmoothStep(0f, 1f, seen);
            InView.Targets[place] = target;
        }

        void Follow(HeronEvent one)
        {
            if (one.Kind == HeronEventKind.WingDown)
            {
                _herd.NextRun();
            }
            else if (one.Kind == HeronEventKind.PutOut && !_heron.Brain.Arrives && Difficulty.Together(Party.Players.Count) && _herd.Living.Count == 0 && _called <= 0f)
            {
                _called = _rest;
                _herd.Call(Moths + BossHerd.OneMore(Party.Players.Count), Party.Players);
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

            LookAtItsHead(Time.deltaTime);
            LookBeforeThem(Time.deltaTime);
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
