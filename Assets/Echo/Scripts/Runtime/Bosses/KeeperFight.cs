using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Capital;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using Unity.Cinemachine;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Lantern Keeper as one fight, on a round floor whose middle is this object: runs the <see cref="KeeperBrain"/>, hits through the
    /// players' normal defence, and shows what hangs in the air. After the players' own movement, so that nobody trembles on his chain. The
    /// stage hears of it only through <see cref="Started"/>, <see cref="Lost"/> and <see cref="Beaten"/>.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class KeeperFight : MonoBehaviour
    {
        [SerializeField] LanternKeeperConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] LanternKeeper _keeper;
        [SerializeField, Min(5f)] float _radius = 18f;

        [Tooltip("Begins by itself when somebody has come this far in from the rim (m). Off: only when the stage says so.")]
        [SerializeField] bool _beginsByItself = true;
        [SerializeField, Min(0f)] float _comesIn = 2f;

        [Tooltip("The small lamps round the hall, in their order, and which of them he hangs up himself.")]
        [SerializeField] KeeperLampLight[] _lamps = new KeeperLampLight[0];
        [SerializeField] int _lastLamp = 2;
        [SerializeField] KeeperLampLight _lampPrefab;

        [Tooltip("Somebody in the light. Off, and nobody is seen there.")]
        [SerializeField] GameObject _lostOne;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;
        [SerializeField] Material _chainMaterial;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("What something in the air throws on the floor under it.")]
        [SerializeField] Material _shadeMaterial;

        [Tooltip("The camera keeps him and the floor in view, besides the players.")]
        [SerializeField] CinemachineTargetGroup _group;
        [SerializeField, Min(0f)] float _watchWeight = 0.7f;
        [SerializeField, Min(0f)] float _looksAside = 5.5f;

        [Tooltip("Where he can crawl out of the hall when his echo has thrown him aside (the scene's builder looks for them).")]
        [SerializeField] KeeperWay[] _ways = Array.Empty<KeeperWay>();

        [Tooltip("What is left of the whole fight.")]
        [SerializeField] KeeperBar _bar;

        [Header("Those who join him")]
        [Tooltip("Foes of the city that come close, and one that shoots; dressed as echoes.")]
        [SerializeField] Enemy[] _fighters = new Enemy[0];
        [SerializeField] Enemy _shooter;
        [SerializeField] EchoDress _dress;

        [Tooltip("An echo of the players' own kind: round the edge, and beside them in the last part.")]
        [SerializeField] DoubleGhost _echoOfThem;

        [Tooltip("Echoes of the bosses they have beaten on the way, one of each: the great echo calls them.")]
        [SerializeField] KeeperPastBody[] _pasts = new KeeperPastBody[0];

        /// <summary>When the great echo bursts, time runs this slowly for so long (real s).</summary>
        const float Slow = 0.25f, SlowFor = 0.9f;

        /// <summary>Half as long as a man who lies on the ground (m).</summary>
        const float HalfLong = 0.85f;

        /// <summary>So long the camera takes to have all of the great echo in the picture (s).</summary>
        const float Widens = 1.6f;

        /// <summary>So much of the floor in front of them stays in the picture while the great echo fights (m).</summary>
        const float SeenBefore = 4f;

        /// <summary>When it roars every third lamp of the hall bursts. So quiet and dark it is while he seems to be dead (0 to 1).</summary>
        const int BurstsEvery = 3;
        const float Quiet = 0.7f;

        static readonly Color Dust = new Color(0.86f, 0.8f, 0.92f), DustShade = new Color(0.52f, 0.44f, 0.66f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<int, KeeperArcLight> _arcs = new Dictionary<int, KeeperArcLight>();
        readonly Dictionary<int, KeeperLampLight> _burning = new Dictionary<int, KeeperLampLight>();
        readonly Dictionary<int, int> _burnsFor = new Dictionary<int, int>();
        readonly Dictionary<int, float> _drunk = new Dictionary<int, float>();
        readonly List<int> _pricked = new List<int>(), _over = new List<int>();
        readonly List<Enemy> _company = new List<Enemy>();
        readonly List<Vector3> _living = new List<Vector3>();
        KeeperBrain _brain;
        KeeperCompany _calls;
        KeeperEchoes _echoes;
        KeeperMirrors _mirrors;
        KeeperFloorLight _floor;
        KeeperPasts _past;
        FallShade _shade;
        readonly HashSet<int> _broken = new HashSet<int>();
        float _quiet;
        float _stirs;
        float _palmWas;
        readonly Vector3[] _dragged = new Vector3[3];
        bool _lies;
        KeeperPart _reached;
        MeshRenderer _drawn;
        float _draws;
        float _slow;
        bool _slowed;
        int _foes;
        DustCloud _dust;
        readonly KeeperChain[] _ties = new KeeperChain[2];
        KeeperBeams _beams;
        KeeperGrip _grip;
        MeshRenderer _figure, _figureLight, _echo;
        Material _arcLight, _outline, _echoLight, _halo, _drop;
        MaterialPropertyBlock _block;
        Transform _watched;

        /// <summary>The great echo from its feet to its head: the camera has all of it in the picture. How much it minds that by now (0 to 1).</summary>
        Transform _feet, _head;

        /// <summary>The floor a little nearer to the camera than whoever stands nearest: what comes from there is seen, and nobody fights behind its bar.</summary>
        Transform _before;
        float _whole;
        int _seen;
        float _barLeft;
        float _down;
        bool _again;
        bool _watching;

        public KeeperBrain Brain => _brain;
        public LanternKeeperConfig Config => _config;
        public LanternKeeper Keeper => _keeper;
        public KeeperBar Bar => _bar;
        public float Radius => _radius;
        public Vector3 Middle => transform.position;
        public IReadOnlyDictionary<int, KeeperArcLight> Arcs => _arcs;
        public IReadOnlyDictionary<int, KeeperLampLight> Burning => _burning;

        /// <summary>He has noticed them: his entrance begins, or the fight itself if they have been here before.</summary>
        public event Action Started;

        /// <summary>Everybody was down. He waits for them again.</summary>
        public event Action Lost;

        /// <summary>The great echo has burst, and the crown is free: it hangs in the air at this place.</summary>
        public event Action<Vector3> CrownFreed;

        /// <summary>Foes who fight beside him now.</summary>
        public IReadOnlyList<Enemy> Company => _company;
        public KeeperEchoes Echoes => _echoes;

        /// <summary>The echoes of beaten bosses that are there now, and how many lamps of the hall have burst.</summary>
        public KeeperPasts Pasts => _past;
        public int LampsBroken => _broken.Count;

        /// <summary>Nobody joins him, so that one attack can be looked at by itself (for tests).</summary>
        public bool ComesAlone { get; set; }

        /// <summary>It is over: he lies at this place, his lantern is dark, and the lamps of the hall burn warm.</summary>
        public event Action<Vector3> Beaten;

        /// <summary>The stage looks at him with a camera of its own when he is shown lying there. Off: the players' camera goes over to him.</summary>
        public bool StageShowsHim { get; set; }

        /// <summary>What happened in this frame.</summary>
        public event Action<KeeperEvent> Happened;

        /// <summary>Players caught, for tests and tuning.</summary>
        public int[] HitsBy { get; } = new int[Enum.GetValues(typeof(KeeperBlow)).Length];

        void Awake()
        {
            _brain = new KeeperBrain(_config, _radius);
            _block = new MaterialPropertyBlock();
            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 500);
            _arcLight = KeeperLight.Made(_light, 0, 0.55f, 0.35f, 0.5f, 0.1f);
            _outline = KeeperLight.Made(_light, 3, 0.3f, 0.15f, 0.8f);
            _echoLight = KeeperLight.Made(_light, 3, 0.25f, 0.4f, 0.4f);
            _halo = KeeperLight.Made(_light, 1, 0.12f, 0.4f, 0.1f);
            for (int i = 0; i < _ties.Length; i++)
            {
                _ties[i] = new KeeperChain(transform, "Between Them", KeeperChain.Link, _chainMaterial);
            }

            _beams = new KeeperBeams(transform, _light);
            _grip = new KeeperGrip(transform, _light);
            _calls = new KeeperCompany(_config);
            _echoes = new KeeperEchoes(transform, _echoOfThem, _keeper.EchoSkin, _radius);
            _mirrors = new KeeperMirrors(transform, _echoOfThem, number =>
            {
                if (_brain.BreakMirror(number))
                {
                    _keeper.Strain.StrikeMemory();
                }
            });
            _floor = new KeeperFloorLight(transform, _light);
            _past = new KeeperPasts(transform, _pasts, _keeper.EchoSkin, _glintMaterial, number =>
            {
                if (_brain.BreakPast(number))
                {
                    _keeper.Strain.StrikeMemory();
                }
            });
            _shade = _shadeMaterial != null ? new FallShade(_shadeMaterial, "Keeper's Shade") : null;
            _drawn = KeeperLight.Halo(transform, "Crown Drawn From", _halo);
            _drawn.enabled = false;
            _echo = KeeperLight.Shape(transform, "Your Echo", _echoLight, KeeperLight.Figure);
            _echo.enabled = false;
            _drop = KeeperLight.Made(_light, 1, 0.45f, 0f, 0.25f);
            if (_bar != null)
            {
                _bar.Hide();
            }

            if (_lostOne != null)
            {
                _figure = KeeperLight.Shape(_lostOne.transform, "Outline", _outline, KeeperLight.Figure);
                _figureLight = KeeperLight.Halo(_lostOne.transform, "Light", _halo);
                _figure.enabled = _figureLight.enabled = false;
            }

            _watched = new GameObject("Watched").transform;
            _watched.SetParent(transform, false);
            _feet = new GameObject("Its Feet").transform;
            _head = new GameObject("Its Head").transform;
            _before = new GameObject("The Floor before Them").transform;
            _feet.SetParent(transform, false);
            _head.SetParent(transform, false);
            _before.SetParent(transform, false);
            if (_lastLamp >= 0 && _lastLamp < _lamps.Length)
            {
                // He stands where his lamp comes to hang on its hook.
                Vector3 hangs = transform.InverseTransformPoint(_lamps[_lastLamp].transform.position), reach = _keeper.LampHangs;
                float heading = Mathf.Atan2(hangs.x, hangs.z) * Mathf.Rad2Deg;
                Vector3 stands = hangs - Quaternion.Euler(0f, heading, 0f) * new Vector3(reach.x, 0f, reach.z);
                _brain.HomeHeading = heading;
                _brain.Home = new Vector2(stands.x, stands.z);
                _brain.Reset();
            }

            _keeper.Wake(_brain, _config, _radius, WayOf, player => _pricked.Add(player), () => _joinManager.Players.Count);
            Lamps(true);
        }

        void OnDestroy()
        {
            Hurry();
            _floor?.Dispose();
            _beams?.Dispose();
            _grip?.Dispose();
            _shade?.Remove();
            foreach (Material made in new[] { _arcLight, _outline, _echoLight, _halo, _drop })
            {
                Destroy(made);
            }

            GiveBackLight();
        }

        /// <summary>From whoever struck to him. An echo strikes the way it looks.</summary>
        Vector2 WayOf(HitInfo hit)
        {
            if (!hit.IsEcho && hit.AttackerIndex >= 0 && hit.AttackerIndex < _joinManager.Players.Count)
            {
                Vector3 off = _keeper.transform.position - _joinManager.Players[hit.AttackerIndex].transform.position;
                if (off.x * off.x + off.z * off.z > 0.01f)
                {
                    return new Vector2(off.x, off.z);
                }
            }

            return new Vector2(hit.Direction.x, hit.Direction.z);
        }

        // ---- Beginning and end ----------------------------------------------------------------------------------------------

        /// <summary>He notices them now. The first time he makes his entrance.</summary>
        public void Begin()
        {
            if (_brain.Stage != KeeperStage.Away)
            {
                return;
            }

            PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, Middle);
            FindWaysOut();
            _brain.Chain.Set();
            _brain.Begin(_again, _reached);
            _again = true;
            _down = 0f;
            Watch(true);
            Started?.Invoke();
        }

        /// <summary>He has come in and greeted them already, and stands there: he changes before their eyes, and then he fights. Only once.</summary>
        /// <param name="at">Where he stands (world), and which way he looks (degrees).</param>
        public void Unveil(Vector3 at, float heading)
        {
            if (_brain.Stage != KeeperStage.Away)
            {
                return;
            }

            Vector3 here = transform.InverseTransformPoint(at);
            _reached = KeeperPart.Pole;
            FindWaysOut();
            _brain.Chain.Set();
            _brain.Unveil(new Vector2(here.x, here.z), heading);
            _keeper.Present(0.001f, _joinManager.Players); // seen in this very frame: he already stands there
            _again = true;
            _down = 0f;
            Watch(true);
            Started?.Invoke();
        }

        /// <summary>Where he can crawl out of the hall when his echo has thrown him aside.</summary>
        void FindWaysOut()
        {
            if (_ways.Length == 0)
            {
                Survey();
            }

            _keeper.Man.Ways = _ways;
            _brain.WaysOut = Array.ConvertAll(_ways, way => way.Heading);
        }

        /// <summary>Looks for them. The scene's builder does it while all that one sees has colliders; what stands round the hall has none in the game.</summary>
        public void Survey() => _ways = KeeperWayOut.Survey(transform, _radius - KeeperMoves.LandsInside, KeeperMoves.Crawls, _lamps).ToArray();

        /// <summary>They don't want to see the rest of it: he is the other one and fights.</summary>
        public void SkipArrival() => _brain.SkipArrival();

        /// <summary>They had seen him change before they left the game: he waits as he does for a party that he has beaten.</summary>
        /// <param name="hatAt">Where he laid down his hat (world: his feet, and the way he looked).</param>
        public void StayChanged(Vector3 hatAt, float heading)
        {
            _again = true;
            _reached = KeeperPart.Pole;
            ResetFight();
            _keeper.LeaveHat(hatAt, heading);
            Lamps(true);
        }

        /// <summary>It was over before they left the game: he lies there, and there are his hat and the warm lamps.</summary>
        public void StayBeaten(Vector3 hatAt, float heading)
        {
            StayChanged(hatAt, heading);
            FindWaysOut();
            _brain.StayBeaten();
            _keeper.Crown.IsGiven = true;
            _keeper.Present(0.001f, _joinManager.Players);
            Lamps(true);
        }

        /// <summary>For tests and for looking at one part: the fight has already come this far.</summary>
        public void SkipTo(KeeperPart part, int fewer = 0)
        {
            _reached = part;
            FindWaysOut();
            ResetFight();
            _brain.Chain.Set();
            _brain.SkipTo(part, fewer);
            _again = true;
            Watch(true);
            _whole = part == KeeperPart.Echo ? 1f : 0f;
            Started?.Invoke();
        }

        /// <summary>He waits for them again, at the beginning of the part that is kept (<see cref="_reached"/>).</summary>
        public void ResetFight()
        {
            _brain.Reset(there: _again, _reached);
            Dismiss();
            _echoes.Clear();
            _mirrors.Clear();
            _floor.Clear();
            _past.Clear();
            _shade?.Hide();
            _broken.Clear();
            _quiet = 0f;
            Hurry();
            _seen = 0;
            _keeper.Restore();
            foreach (KeeperArcLight arc in _arcs.Values)
            {
                Destroy(arc.gameObject);
            }

            foreach (KeeperLampLight lamp in _burning.Values)
            {
                Destroy(lamp.gameObject);
            }

            _arcs.Clear();
            _burning.Clear();
            _burnsFor.Clear();
            _drunk.Clear();
            _barLeft = 0f;
            ShowBar(0f);
            GiveBackLight();
            Watch(false);
        }

        public bool IsInside(Vector3 place)
        {
            Vector3 off = place - Middle;
            return Mathf.Abs(off.y) < 4f && off.x * off.x + off.z * off.z < _radius * _radius;
        }

        void Watch(bool on)
        {
            if (_group == null || on == _watching)
            {
                return;
            }

            _watching = on;
            if (on)
            {
                _watched.position = Middle;
                _whole = 0f;
                _group.AddMember(_watched, _watchWeight, 2f);
                _group.AddMember(_feet, 0f, 1f);
                _group.AddMember(_head, 0f, 1f);
                _group.AddMember(_before, 0f, 0.5f);
            }
            else
            {
                _group.RemoveMember(_watched);
                _group.RemoveMember(_feet);
                _group.RemoveMember(_head);
                _group.RemoveMember(_before);
            }
        }

        /// <summary>What the camera looks at besides the players: him, and when his echo has burst, the man who lies there.</summary>
        Vector3 Him => _brain.HasBurst && _brain.HasMan ? _keeper.Man.Position : Middle + new Vector3(_brain.Position.x, 0f, _brain.Position.y);

        /// <summary>While he comes, and at his end, the camera looks at him; in between at the players and a little at the hall.</summary>
        void Look(float dt)
        {
            int place = _watching ? _group.FindMember(_watched) : -1;
            if (place < 0)
            {
                return;
            }

            bool his = _brain.Stage != KeeperStage.Fight || _brain.Drawing > 0f || _brain.Act == KeeperAct.FalseEnd;
            Vector3 him = Him;
            // Not further than this, or it would lose the players.
            float far = 0f, calm = 1f - Mathf.Exp(-2f * dt);
            int others = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                far += Flat(player.transform.position - him).magnitude;
                others++;
            }

            far /= Mathf.Max(1, others);
            float shift = Mathf.Min(_looksAside, far * 0.45f), weight = others * shift / Mathf.Max(0.5f, far - shift);
            _watched.position = Vector3.Lerp(_watched.position, his ? him : Middle, calm);
            CinemachineTargetGroup.Target target = _group.Targets[place];
            bool great = _brain.Part == KeeperPart.Echo && !_brain.HasBurst;
            target.Weight = Mathf.Lerp(target.Weight, great ? 0f : his ? weight : _watchWeight, calm);
            // The larger he is, the more room he needs.
            target.Radius = Mathf.Lerp(target.Radius, 2f + (_brain.HasBurst || great ? 0f : (_brain.Size - 1f) * 1.6f), calm);
            _group.Targets[place] = target;
            LookAtAllOfIt(great, him, dt);
        }

        /// <summary>From the moment it tears itself out the camera makes room for the size it is going to have, so it is there when the echo is.</summary>
        void LookAtAllOfIt(bool great, Vector3 him, float dt)
        {
            _whole = Mathf.MoveTowards(_whole, great ? 1f : 0f, dt / Widens);
            if (great)
            {
                // Outside, where only the upper half of it is seen, the floor with those who fight there is what counts.
                bool outside = _brain.IsOutside;
                Vector3 feet = outside ? Middle + Vector3.ClampMagnitude(him - Middle, _radius) : him;
                float calm = outside || _brain.Act == KeeperAct.Leap ? 1f - Mathf.Exp(-4f * dt) : 1f;
                _feet.position = Vector3.Lerp(_feet.position, feet, calm);
                _head.position = Vector3.Lerp(_head.position, feet + Vector3.up * (_config.SizeEcho * _config.EchoTall * (outside ? 0.5f : 1f)), calm);
            }

            Vector3 nearest = Middle + Vector3.forward * _radius;
            foreach (PlayerController player in _joinManager.Players)
            {
                nearest = player.transform.position.z < nearest.z ? player.transform.position : nearest;
            }

            _before.position = new Vector3(nearest.x, Middle.y, nearest.z - SeenBefore);
            foreach (Transform end in new[] { _feet, _head, _before })
            {
                int place = _group.FindMember(end);
                CinemachineTargetGroup.Target target = _group.Targets[place];
                target.Weight = Mathf.SmoothStep(0f, 1f, _whole);
                _group.Targets[place] = target;
            }
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            // Two clocks: his own, which the difficulty can make faster, for all that he is and does, and everybody else's.
            // While he falls and is torn up both are the same: its sounds are as long as they are.
            float dt = Time.deltaTime, his = _brain.Act == KeeperAct.FalseEnd ? dt : BossNumbers.Clock(dt, _brain.Tell);
            if (_slowed)
            {
                _slow -= Time.unscaledDeltaTime;
                if (_slow <= 0f)
                {
                    Hurry();
                }
            }

            Look(dt);
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (_brain.Stage == KeeperStage.Away && _beginsByItself && PartyFight.Anyone(players, at => IsInside(at) && Flat(at - Middle).magnitude < _radius - _comesIn))
            {
                Begin();
            }

            if (_brain.Stage == KeeperStage.Fight && PartyFight.EveryoneDown(players))
            {
                _down += dt;
                if (_down > 0.8f)
                {
                    _down = 0f;

                    // They begin again at its beginning. Only the testing switch lets them go on with the part they had come to.
                    _reached = TestingCheats.KeepBossProgress ? _reached : KeeperPart.Pole;
                    ResetFight();
                    Lost?.Invoke();
                }
            }
            else
            {
                _down = 0f;
            }

            // What the players' swords have done since the last step; and enough blows of their echoes, and he can't hold himself any more.
            if (_keeper.Strain.IsDue && _brain.OpensByStrain())
            {
                _keeper.Strain.Spend();
            }

            ShowNew();
            foreach (int player in _pricked)
            {
                Prick(players[player]);
            }

            _pricked.Clear();
            _targets.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null)
                {
                    _targets.Add(new BossTarget(i, players[i].transform.position - Middle, !players[i].IsDead, drinking: players[i].IsDrinkingFlask));
                }
            }

            _brain.HasEchoes = !BossChain.Singly;
            _brain.Guests = _company.Count;
            IReadOnlyList<KeeperHit> hits = _brain.Tick(his, _targets);
            _seen = 0;
            for (int i = 0; i < hits.Count; i++)
            {
                Strike(players[hits[i].Id], hits[i]);
            }

            ShowNew();
            foreach (BossTarget target in _targets)
            {
                Vector2 pull = _brain.PullOn(target.Id);
                players[target.Id].Shove(new Vector3(pull.x, 0f, pull.y));
                players[target.Id].LightShare = _brain.LightOf(target.Id);
            }

            KeepClear(players);
            _keeper.Present(his, players);
            StirsBehindIt(dt);
            _keeper.Cue(_targets);
            _mirrors.Show(_brain, players, his);
            GlintOnMirrors();
            _past.Show(_brain, _targets, time => BossNumbers.RealTime(time, _brain.Tell), his);
            _floor.Show(_brain, _config, Middle, his);
            _echoes.Show(_brain, _keeper.transform.position, dt);
            Draw(dt);
            Fallen(dt);
            StirsBeforeTheHand(dt);
            Shadow(dt);
            Join(players, dt);
            HangArcs();
            Tie(players);
            Lighthouse();
            HoldsThem(players);
            LampsForThem(players);
            Lamps(false);
            Somebody();
            ShowBar(dt);
            Vector3 wanted = Vector3.Lerp(Middle, Him, _brain.Stage == KeeperStage.Fight && _brain.Act != KeeperAct.FalseEnd ? 0.55f : 0.8f);
            _watched.position = Vector3.MoveTowards(_watched.position, wanted, 5f * dt);
        }

        void OnDisable() => Hurry();

        void SlowDown()
        {
            _slowed = true;
            _slow = SlowFor;
            Time.timeScale = Slow;
        }

        /// <summary>Time runs as usual again.</summary>
        void Hurry()
        {
            if (!_slowed)
            {
                return;
            }

            _slowed = false;
            if (!GamePause.IsPaused)
            {
                Time.timeScale = 1f;
            }
        }

        void GiveBackLight()
        {
            if (_joinManager == null)
            {
                return;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null)
                {
                    player.LightShare = 1f;
                }
            }
        }

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        /// <summary>How fast a throw has to send them to get this far: they slide to a stop at 16 m/s².</summary>
        static float ThrownSpeed(float metres) => Mathf.Sqrt(2f * 16f * metres);

        /// <summary>From above, into the points of his crown.</summary>
        void Prick(PlayerController player)
        {
            Vector3 way = player.transform.position - _keeper.transform.position;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : -_keeper.transform.forward;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.Points.Damage), way, ThrownSpeed(_config.Points.Push), throws: true));
        }

        void Strike(PlayerController player, in KeeperHit hit)
        {
            HitsBy[(int)hit.Blow]++;
            KeeperBlow kind = hit.Blow;
            var way = new Vector3(hit.Push.x, 0f, hit.Push.y);
            switch (kind)
            {
                case KeeperBlow.Pull:
                    player.Drain(BossNumbers.Dealt(_config.PullDamage));
                    return;
                case KeeperBlow.Lamp:
                    // A sip of their life. It hurts, and it is seen to go; but no lamp takes the very last of anybody.
                    float before = player.Life.Health.Current, sip = Mathf.Min(BossNumbers.Dealt(player.Life.Health.Max * _brain.SipShare), before - 1f);
                    if (sip > 0f)
                    {
                        player.Drain(sip);
                        _drunk[hit.Id] = (_drunk.TryGetValue(hit.Id, out float so) ? so : 0f) + before - player.Life.Health.Current;
                    }

                    return;
                case KeeperBlow.Pole when player.Parry.Phase == ParryPhase.Active
                    || !player.IsAttacking && player.Parry.Phase != ParryPhase.Recovering && _brain.OwnBlow(hit.Id, Flat(player.transform.position - Middle)) > 0f:
                    // The pole isn't the blow: the sign counts down to the lantern, which is there a moment later. Whoever holds that isn't hurt
                    // by the pole at all, and whoever doesn't takes both at once. Only whoever strikes at him meanwhile is stopped by it.
                    return;
            }

            KeeperSelf self = kind == KeeperBlow.Self || kind == KeeperBlow.SelfDrop ? _brain.Self : null;
            LanternKeeperConfig.Blow blow = kind switch
            {
                KeeperBlow.Pole => _config.Pole,
                KeeperBlow.Lantern => _config.Lantern,
                KeeperBlow.Drop => _config.Drop,
                KeeperBlow.Prod => _config.Prod,
                KeeperBlow.Ward => _config.Ward,
                KeeperBlow.Crush => _config.Crush,
                KeeperBlow.Ring => _brain.Part == KeeperPart.Echo ? _config.Ring : _config.Stomp,
                KeeperBlow.Palm => _config.Palm,
                KeeperBlow.Reap => _config.Reap,
                KeeperBlow.Mirror => _config.Mirror,
                KeeperBlow.Arc => _config.Arc,
                KeeperBlow.Hook => _config.Both,
                KeeperBlow.Cut => _config.Dance,
                KeeperBlow.LastCut => _config.DanceLast,
                KeeperBlow.Snatch => _config.Snatch,
                KeeperBlow.Beam => _config.Beam,
                KeeperBlow.Hands => _config.Hands,
                KeeperBlow.Pounce => _config.Pounce,
                KeeperBlow.Leap => _config.Leap,
                KeeperBlow.StrikeIn => _config.StrikeIn,
                KeeperBlow.Past => _config.Past,
                KeeperBlow.Spin => _config.Spin,
                KeeperBlow.Cast => _config.Cast,
                KeeperBlow.Haul => _config.Haul,
                KeeperBlow.Fetch => _config.Fetch,
                KeeperBlow.Rake => _config.Rake,
                KeeperBlow.Self or KeeperBlow.SelfDrop => _config.Repeats(self.Kind),
                _ => _config.Flail,
            };
            int id = hit.Id, number = hit.Past;
            KeeperPast past = null;
            foreach (KeeperPast one in _brain.Pasts)
            {
                past = kind == KeeperBlow.Past && one.Number == number ? one : past;
            }

            bool parryable = kind == KeeperBlow.Lantern || kind == KeeperBlow.Prod || kind == KeeperBlow.Hook || kind == KeeperBlow.Cut || kind == KeeperBlow.LastCut || kind == KeeperBlow.Flail || kind == KeeperBlow.Reap || kind == KeeperBlow.Mirror
                || kind == KeeperBlow.Cast || kind == KeeperBlow.Fetch || kind == KeeperBlow.Self || past != null && past.CanBeParried;
            bool throws = kind == KeeperBlow.Lantern || kind == KeeperBlow.Drop || kind == KeeperBlow.Hook || kind == KeeperBlow.LastCut || kind == KeeperBlow.Snatch || kind == KeeperBlow.Hands || kind == KeeperBlow.Ward || kind == KeeperBlow.Crush || kind == KeeperBlow.Reap
                || kind == KeeperBlow.Pounce || kind == KeeperBlow.Leap || kind == KeeperBlow.StrikeIn || kind == KeeperBlow.Spin || kind == KeeperBlow.Past
                || kind == KeeperBlow.Cast || kind == KeeperBlow.Rake || kind == KeeperBlow.Self || kind == KeeperBlow.SelfDrop;
            bool drags = kind == KeeperBlow.Prod || kind == KeeperBlow.Fetch || kind == KeeperBlow.Haul || kind == KeeperBlow.Beam || kind == KeeperBlow.Arc || kind == KeeperBlow.Palm;
            Action parried = parryable ? () => _brain.Parried(kind, id, number) : (Action)null;
            float push = kind == KeeperBlow.Arc ? 0.5f : blow.Push;

            int taken = player.HitsTaken;

            // Echoes and the lantern from outside come from somewhere else than he does: that is where they have to look to parry.
            Vector3 from = past != null ? Middle + new Vector3(past.At.x, 0f, past.At.y) : self != null ? Middle + new Vector3(self.At.x, 0f, self.At.y) : kind == KeeperBlow.Mirror || kind == KeeperBlow.StrikeIn ? player.transform.position - way.normalized * 1.2f : _keeper.transform.position;
            float damage = blow.Damage * (past != null ? past.Damage : self != null ? _config.SelfShare : 1f) + (kind == KeeperBlow.Lantern && _brain.PoleMet(id) ? _config.Pole.Damage : 0f);
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), way, throws ? ThrownSpeed(push) : player.SpeedToSend(push), parryable, parried, throws, drags, from));
            if (player.HitsTaken == taken)
            {
                _brain.Evaded(kind, id);
            }
        }

        /// <summary>Nobody stands inside him.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Stage == KeeperStage.Away)
            {
                return;
            }

            float size = _brain.Size;
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y > Middle.y + 1.7f * size)
                {
                    continue;
                }

                Vector2 at = Flat(player.transform.position - Middle);
                if (!_brain.HasBurst && _brain.Lift < 2.4f && !_brain.IsOutside)
                {
                    PushOut(player, at - _brain.Position, _config.BodyRadius * size);
                }

                if (_brain.HasMan && player.transform.position.y < Middle.y + 1.7f)
                {
                    // He is long only where he lies.
                    Vector2 off = at - _brain.Man, lies = _brain.Man.normalized;
                    float half = _brain.ManTime > _brain.ManLies ? HalfLong : 0f;
                    PushOut(player, off - lies * Mathf.Clamp(Vector2.Dot(off, lies), -half, half), _config.BodyRadius);
                }
            }
        }

        void PushOut(PlayerController player, Vector2 off, float radius)
        {
            float inside = radius + player.BodyRadius - off.magnitude;
            if (inside > 0f)
            {
                Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : _brain.Right;
                player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
            }
        }

        // ---- He draws from the crown ----------------------------------------------------------------------------------------

        /// <summary>The world shakes, light runs to him out of the lamps and from the whole edge, and a little grit comes down. It hurts nobody.</summary>
        void Draw(float dt)
        {
            float draws = _brain.Drawing;
            Vector3 crown = _keeper.Head + Vector3.up * (0.3f * _brain.Size);
            KeeperLight.FaceCamera(_drawn.transform, crown, (1.6f + 1.6f * draws) * Mathf.Min(_brain.Size, 2f), 0.4f);
            KeeperLight.Shine(_drawn, _block, new Color(1f, 0.75f, 0.35f), KeeperLight.WarmPale, draws * (1.1f + 0.3f * Mathf.Sin(Time.time * 23f)));
            if (draws <= 0f)
            {
                _draws = 0f;
                return;
            }

            _draws -= dt;
            if (_draws > 0f)
            {
                return;
            }

            _draws = 0.1f;
            CameraShake.Add(0.12f + 0.1f * draws);
            for (int i = 0; i < 2; i++)
            {
                Vector3 rim = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * (_radius + 0.5f), from = Middle + rim + Vector3.up * UnityEngine.Random.Range(0.3f, 1.8f);
                bool lamp = i == 0 && _lamps.Length > 0;
                from = lamp ? _lamps[UnityEngine.Random.Range(0, _lamps.Length)].Middle : from;
                LifeMote.Fly(transform, _drop, from, () => _keeper.Head + Vector3.up * (0.4f * _brain.Size), 0.95f, 1.1f, lamp ? KeeperLight.Warm : KeeperLight.Violet, lamp ? KeeperLight.WarmPale : KeeperLight.Pale, 3.4f, 0f, null);
            }

            // Grit from above, no more than that.
            Vector2 aside = UnityEngine.Random.insideUnitCircle * _radius;
            Vector3 falls = Middle + new Vector3(aside.x, 6.5f, aside.y);
            _dust.Throw(falls, falls + Vector3.down * 6.4f, UnityEngine.Random.Range(0.04f, 0.09f), 0.9f);
        }

        // ---- Those who join him ---------------------------------------------------------------------------------------------

        void Join(IReadOnlyList<PlayerController> players, float dt)
        {
            _company.RemoveAll(one => one == null || one.IsDead);
            int more = BossHerd.OneMore(players.Count);
            if (_brain.Stage == KeeperStage.Fight && _brain.Act == KeeperAct.Away && _brain.Time >= KeeperMoves.AwayGoes && !ComesAlone)
            {
                KeeperGuest comes = _brain.WantsFoes ? _calls.TickOutside(dt, _brain.Together, more, _company.Count) : KeeperGuest.Nobody;
                if (comes != KeeperGuest.Nobody)
                {
                    Bring(comes, players);
                }
                else if (_calls.AllCame(_brain.Together) && _company.Count == 0)
                {
                    _brain.FoesAreGone();
                }

                return;
            }

            if (_brain.Stage != KeeperStage.Fight || _brain.Part != KeeperPart.Crown || _brain.Act == KeeperAct.FalseEnd || _brain.Drawing > 0f || ComesAlone)
            {
                _calls.Reset();
                Dismiss();
                return;
            }

            int shooters = 0;
            foreach (Enemy one in _company)
            {
                shooters += _shooter != null && one.name == _shooter.name ? 1 : 0;
            }

            bool busy = _brain.Act == KeeperAct.BeamStart || _brain.Act == KeeperAct.Beam || _brain.Act == KeeperAct.Grasp || _brain.IsDark;
            foreach (BossTarget player in _targets)
            {
                busy |= !player.Alive;
            }

            Bring(_calls.Tick(dt, !busy, _brain.Together, _company.Count, shooters, more), players);
        }

        void Bring(KeeperGuest guest, IReadOnlyList<PlayerController> players)
        {
            Enemy kind = guest == KeeperGuest.Shooter ? _shooter : guest == KeeperGuest.Fighter && _fighters.Length > 0 ? _fighters[_foes++ % _fighters.Length] : null;
            if (kind == null)
            {
                return;
            }

            _living.Clear();
            foreach (PlayerController player in players)
            {
                if (!player.IsDead)
                {
                    _living.Add(player.transform.position);
                }
            }

            // On the side of the hall where he isn't.
            Vector2 way = _brain.Position.sqrMagnitude > 1f ? -_brain.Position.normalized : Vector2.up;
            Vector3 side = Quaternion.Euler(0f, UnityEngine.Random.Range(-60f, 60f), 0f) * new Vector3(way.x, 0f, way.y);
            Vector3 at = GuardArrival.PickSafeSpot(Middle + side * (_radius - 4f), Middle, _living, GuardArrival.MinAmbushClearance);
            Vector3 off = Vector3.ClampMagnitude(new Vector3(at.x - Middle.x, 0f, at.z - Middle.z), _radius - 2f);
            Enemy made = Instantiate(kind, Middle + off + Vector3.up * 0.05f, Quaternion.LookRotation(-side));
            made.name = kind.name;
            made.Initialize(_joinManager.Players, alert: true, pendingArrival: true);
            made.GivesMemory = PartyReturn.IsFirstTry;
            if (_dress != null)
            {
                _dress.Take(made);
            }

            made.BeginArrival(_debrisMaterial);
            _company.Add(made);
        }

        /// <summary>Whoever is still there goes when the part is over.</summary>
        void Dismiss()
        {
            foreach (Enemy one in _company)
            {
                if (one != null && !one.IsDead)
                {
                    one.Dissolve(_debrisMaterial);
                }
            }

            _company.Clear();
        }

        /// <summary>A gold glint on the blade of each one's own echo, just before it strikes.</summary>
        void GlintOnMirrors()
        {
            if (_brain.Act != KeeperAct.Mirror)
            {
                return;
            }

            for (int player = 0; player < _joinManager.Players.Count; player++)
            {
                KeeperMirror next = null;
                foreach (KeeperMirror mirror in _brain.Mirrors)
                {
                    next = mirror.Player == player && !mirror.Struck && (next == null || mirror.StrikesAt < next.StrikesAt) ? mirror : next;
                }

                _keeper.Glint(player, next != null ? _mirrors.Tip(next.Number) : Middle, next != null ? next.StrikesAt - _brain.Time : 0f);
            }
        }

        // ---- What hangs in the air ------------------------------------------------------------------------------------------

        void HangArcs()
        {
            foreach (KeeperArc arc in _brain.Arcs)
            {
                if (!_arcs.ContainsKey(arc.Number))
                {
                    _arcs.Add(arc.Number, KeeperArcLight.Create(transform, arc, _arcLight, (number, hit) => _brain.CutLoose(number, hit.AttackerIndex)));
                }
            }

            // Whatever he has forgotten goes home.
            _over.Clear();
            foreach (int number in _arcs.Keys)
            {
                bool hangs = false;
                foreach (KeeperArc arc in _brain.Arcs)
                {
                    hangs |= arc.Number == number;
                }

                if (!hangs)
                {
                    _over.Add(number);
                }
            }

            foreach (int number in _over)
            {
                _arcs[number].GoHome(_keeper.LanternAt);
                _arcs.Remove(number);
            }
        }

        /// <summary>One chain, or two among three or four; at one of them at most hangs an echo.</summary>
        void Tie(IReadOnlyList<PlayerController> players)
        {
            _echo.enabled = false;
            for (int i = 0; i < _ties.Length; i++)
            {
                if (i < _brain.Ties.Count)
                {
                    Tie(players, _brain.Ties[i], _ties[i]);
                }
                else
                {
                    _ties[i].Hide();
                }
            }
        }

        void Tie(IReadOnlyList<PlayerController> players, KeeperTie tie, KeeperChain chain)
        {
            Vector3 from = players[tie.A].transform.position + Vector3.up * 0.95f, to;
            if (tie.ToEcho)
            {
                var at = new Vector3(tie.To.x, 0f, tie.To.y);
                to = Middle + at + Vector3.up * 0.95f;
                _echo.transform.localPosition = at;
                Vector3 look = from - to;
                look.y = 0f;
                _echo.transform.rotation = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : _echo.transform.rotation;
                KeeperLight.Shine(_echo, _block, KeeperLight.Violet, KeeperLight.Pale, 0.95f);
            }
            else
            {
                to = players[tie.B].transform.position + Vector3.up * 0.95f;
            }

            float tight = tie.Tight;
            chain.Show(from, to, tie.Length, Middle.y, 0.22f + 0.78f * Mathf.Clamp01((tight - _config.TieTightens) / (1f - _config.TieTightens)));
        }

        void Lighthouse() =>
            _beams.Show(_keeper.transform.position, _brain.BeamHeading, _brain.BeamCount, _config.BeamWidth, _radius + 0.9f, _brain.BeamLight * Weaker);

        /// <summary>With every flame that is struck out the light he uses grows weaker.</summary>
        float Weaker => Mathf.Lerp(0.5f, 1f, _brain.FlamesShare);

        void HoldsThem(IReadOnlyList<PlayerController> players)
        {
            // Only round somebody's body: stretched out to anything else these fingers become a cage across the hall.
            for (int i = 0; i < KeeperGrip.Most; i++)
            {
                bool reaches = _brain.Act == KeeperAct.Grasp && i < players.Count && !players[i].IsDead;
                Vector3 body = reaches ? players[i].transform.position + Vector3.up : Vector3.zero, off = body - _keeper.transform.position;
                if (!reaches || Flat(off).magnitude > _config.PullReach)
                {
                    _grip.Hide(i);
                    continue;
                }

                // They come out of his hands while he opens them, and are there when they begin to pull.
                float reach = Mathf.SmoothStep(0f, 1f, (_brain.Time - 0.3f) / (KeeperMoves.PullFrom - 0.2f)), gone = Mathf.Clamp01((_brain.Time - KeeperMoves.HandsClosed) / 0.3f);
                Vector3 hand = Vector3.Dot(off, _keeper.transform.right) > 0f ? _keeper.RightHand : _keeper.LeftHand;
                _grip.Show(i, hand, body, reach, (0.8f + 0.35f * _brain.Pulling) * (1f - gone) * Weaker);
            }
        }

        void LampsForThem(IReadOnlyList<PlayerController> players)
        {
            foreach (KeeperLampFor lamp in _brain.Lamps)
            {
                if (!_burning.TryGetValue(lamp.Number, out KeeperLampLight light))
                {
                    light = Instantiate(_lampPrefab, transform);
                    light.transform.position = Middle + new Vector3(lamp.At.x, 1.75f, lamp.At.y);
                    light.Violet = 1f;
                    light.Size = 1.5f;
                    int number = lamp.Number;
                    light.BurnFor(hit => _brain.StrikeLamp(number, hit.IsHeavy), lamp.Flames);
                    light.FlyFrom(_keeper.SmallLamp);
                    _burning.Add(lamp.Number, light);
                    _burnsFor[lamp.Number] = lamp.Owner;
                    _drunk[lamp.Owner] = 0f;
                }

                // Struck out, it only glimmers, and grows again as its time runs out.
                light.Bright = lamp.Dark > 0f ? 0.1f + 0.2f * (1f - lamp.Dark / _config.LampGlimmers) * (0.6f + 0.4f * Mathf.Sin(Time.time * 20f)) : 0.45f + 0.55f * lamp.Share;
                light.Bind(players[lamp.Owner].transform.position + Vector3.up * 1.05f, lamp.Share, lamp.Flames, lamp.Chokes > 0f || lamp.Dark > 0f);
            }

            // Whatever burns on after he has let go of it goes out, and gives back what it has drunk.
            _over.Clear();
            foreach (int number in _burning.Keys)
            {
                bool burns = false;
                foreach (KeeperLampFor lamp in _brain.Lamps)
                {
                    burns |= lamp.Number == number;
                }

                if (!burns)
                {
                    _over.Add(number);
                }
            }

            foreach (int number in _over)
            {
                PutOut(number, false);
            }
        }

        void PutOut(int number, bool burnt)
        {
            if (!_burning.TryGetValue(number, out KeeperLampLight light))
            {
                return;
            }

            ShardBurst.Spawn(_debrisMaterial, light.Middle, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, burnt ? 26 : 18, 5f, 0.15f);
            GoesOn(light.Middle, _burnsFor[number], burnt);
            Destroy(light.gameObject);
            _burning.Remove(number);
        }

        /// <summary>What a lamp has drunk isn't lost: struck out, most of it flies home; burnt down, all of it goes into his crown.</summary>
        void GoesOn(Vector3 from, int owner, bool burnt)
        {
            float drunk = _drunk.TryGetValue(owner, out float so) ? so : 0f;
            _drunk[owner] = 0f;
            const int drops = 6;
            PlayerController player = _joinManager.Players[owner];
            for (int i = 0; i < drops; i++)
            {
                bool last = i == drops - 1;
                if (burnt)
                {
                    LifeMote.Fly(transform, _drop, from, () => _keeper.Head + Vector3.up * 0.3f, 0.75f, 1.1f, KeeperLight.Violet, KeeperLight.Pale, 2.2f, i * 0.07f, last ? Fed : (Action)null);
                }
                else if (drunk > 0f && !player.IsDead)
                {
                    LifeMote.Fly(transform, _drop, from, () => player.transform.position + Vector3.up * 1.05f, 0.6f, 0.9f, KeeperLight.Warm, KeeperLight.WarmPale, 1.4f, i * 0.06f, last ? () => GiveBack(player, drunk) : (Action)null);
                }
            }
        }

        void GiveBack(PlayerController player, float drunk)
        {
            if (player != null && player.ReceiveHeal(drunk * _config.LampGivesBack) > 0f)
            {
                Sound(lib => lib.HealthMote, 0.8f, player.transform.position);
            }
        }

        void Fed()
        {
            Sound(lib => lib.Reform, 0.9f, _keeper.Head);
            CameraShake.Add(0.25f);
            ShardBurst.Spawn(_debrisMaterial, _keeper.Head + Vector3.up * 0.3f, Vector3.up, KeeperLight.Violet, KeeperLight.Pale, 18, 4f, 0.13f);
        }

        /// <summary>What is left of the fight, as long as it goes on, and a moment longer to see the last of it go.</summary>
        void ShowBar(float dt)
        {
            if (_bar == null)
            {
                return;
            }

            // It goes when he seems to be dead, as every beaten boss's does.
            _barLeft = _brain.LooksDead ? Mathf.Min(_barLeft, 0.8f) - dt : _brain.Stage == KeeperStage.Fight ? KeeperMoves.ShatterAt + 0.4f : _brain.Stage == KeeperStage.Away ? 0f : _barLeft - dt;
            if (_barLeft > 0f)
            {
                _bar.Show(_brain, _brain.IsDark, dt);
            }
            else if (_bar.IsShown)
            {
                _bar.Hide();
            }
        }

        /// <summary>
        /// The lamps round the hall turn violet one after the other, away from the last one he has hung up. While his own light is out they all
        /// burn warm again: wherever anybody looks, they see that he is open.
        /// </summary>
        void Lamps(bool atOnce)
        {
            int count = _lamps.Length;
            bool dead = _brain.LooksDead;
            _quiet = Mathf.MoveTowards(_quiet, dead ? 1f : 0f, Time.deltaTime / (dead ? 1.2f : 0.4f));
            for (int i = 0; i < count; i++)
            {
                int away = Mathf.Abs(i - _lastLamp);
                away = Mathf.Min(away, count - away);
                float turns = Mathf.Clamp01(_brain.LampsTurned * (count / 2 + 1.5f) - away);
                turns = _brain.IsDark ? 0f : turns;
                _lamps[i].Violet = atOnce ? turns : Mathf.MoveTowards(_lamps[i].Violet, turns, Time.deltaTime * (_brain.Stage == KeeperStage.Fight ? 7f : 4f));
                bool hung = i != _lastLamp || _brain.Stage != KeeperStage.Away && !(_brain.Act == KeeperAct.HangLamp && _brain.Time < KeeperMoves.LampHangs) || _again;

                // They gutter while he draws the light out of them.
                float gutters = 1f - _brain.Drawing * (0.45f + 0.35f * Mathf.Sin(Time.time * 31f + i * 2.1f));
                _lamps[i].Bright = hung && !_broken.Contains(i) ? (_brain.IsDark ? 1.35f : 1f) * gutters * (1f - Quiet * _quiet) : 0f;
                if (_lamps[i].gameObject.activeSelf != hung)
                {
                    _lamps[i].gameObject.SetActive(hung);
                }
            }
        }

        /// <summary>Somebody in the light: an outline and nothing else.</summary>
        void Somebody()
        {
            if (_figure == null || !_lostOne.activeSelf)
            {
                return;
            }

            float clear = _brain.Stage == KeeperStage.Away || _brain.HasBurst || _brain.Act == KeeperAct.Rise || _brain.Act == KeeperAct.FalseEnd ? 0f : _brain.Part == KeeperPart.Crown ? Mathf.Lerp(0.4f, 1f, _brain.Clearness) : _brain.Clearness;
            Vector3 stands = new Vector3(_brain.Outline.x, 0f, _brain.Outline.y);
            _figure.transform.localPosition = stands + Vector3.up * (0.05f + 0.04f * Mathf.Sin(Time.time * 1.1f));
            _figure.transform.localRotation = Quaternion.Euler(0f, 180f + 8f * Mathf.Sin(Time.time * 0.5f), 0f);
            KeeperLight.Shine(_figure, _block, KeeperLight.Violet, KeeperLight.Pale, clear * 1.6f);
            KeeperLight.FaceCamera(_figureLight.transform, _lostOne.transform.TransformPoint(stands + Vector3.up * 0.9f), 3.8f, -0.4f);
            KeeperLight.Shine(_figureLight, _block, KeeperLight.Violet, KeeperLight.Violet, clear * 0.6f);
        }

        // ---- What goes over the floor ---------------------------------------------------------------------------------------

        /// <summary>He has gone down on his knees, and now he falls on his face.</summary>
        void Fallen(float dt)
        {
            bool lies = _brain.Act == KeeperAct.FalseEnd && _brain.Time >= KeeperMoves.FallenAt;
            if (lies && !_lies)
            {
                Vector3 at = _keeper.transform.position + _keeper.transform.forward * 0.8f;
                BossSounds.Do(lib => lib.LordLand, at, 0.6f, 1.3f);
                CameraShake.Add(0.2f);
                _dust.Ring(at, 1.4f, 22, 0.42f);
            }

            _lies = lies;
        }

        /// <summary>Dust that the light of the hand pushes along before it, at their ankles. While the palm lies there and waits only a little of it stirs.</summary>
        void StirsBeforeTheHand(float dt)
        {
            float light = _brain.PalmLight, now = _brain.PalmHeading, turns = Mathf.DeltaAngle(_palmWas, now);
            _palmWas = now;
            if (light < 0.3f)
            {
                _stirs = 0f;
                return;
            }

            bool moves = Mathf.Abs(turns) > 0.2f * dt * 60f;
            float side = moves ? Mathf.Sign(turns) : _brain.SweepWay;
            for (_stirs += dt * (moves ? 130f : 26f); _stirs >= 1f; _stirs--)
            {
                float far = UnityEngine.Random.Range(1.8f, _config.Palm.Reach);
                Quaternion way = Quaternion.Euler(0f, now + side * UnityEngine.Random.Range(1f, 5f), 0f);
                Vector3 at = _keeper.transform.position + way * Vector3.forward * far, along = way * Vector3.right * (side * (moves ? UnityEngine.Random.Range(1.2f, 2.6f) : 0.4f));
                at.y = Middle.y + 0.1f;
                _dust.Throw(at, at + along + Vector3.up * UnityEngine.Random.Range(0.1f, 0.45f), UnityEngine.Random.Range(0.22f, 0.46f), moves ? 0.55f : 0.4f);
            }
        }

        /// <summary>
        /// What he drags home over the floor stirs up dust: the hooks, all of the chain between them, and the lantern. And while his hands pull at
        /// them it runs inward from as far as they will close.
        /// </summary>
        void StirsBehindIt(float dt)
        {
            for (int i = 0; i < _dragged.Length; i++)
            {
                bool lamp = i == 2, drags = lamp ? _brain.Act == KeeperAct.Cast && _brain.Time >= KeeperMoves.CastHauls : _keeper.IsOut(i);
                Vector3 at = lamp ? _keeper.Lantern : _keeper.Hook(i), goes = at - _dragged[i];
                _dragged[i] = at;
                if (!drags || at.y > Middle.y + 0.6f || goes.magnitude < 1.5f * dt || goes.magnitude > 60f * dt)
                {
                    continue;
                }

                Vector3 floor = new Vector3(at.x, Middle.y + 0.08f, at.z);
                if (_brain.Act == KeeperAct.Rake)
                {
                    Vector3 other = _keeper.Hook(1 - i);
                    floor = Vector3.Lerp(floor, new Vector3(other.x, floor.y, other.z), UnityEngine.Random.value * 0.5f);
                }

                _dust.Throw(floor, floor + Vector3.up * UnityEngine.Random.Range(0.15f, 0.6f) - goes.normalized * 0.7f + UnityEngine.Random.insideUnitSphere * 0.25f, UnityEngine.Random.Range(0.24f, lamp ? 0.55f : 0.42f), 0.5f);
            }

            if (_brain.Pulling > 0f)
            {
                Vector2 way = UnityEngine.Random.insideUnitCircle.normalized;
                Vector3 rim = new Vector3(_keeper.transform.position.x, Middle.y + 0.1f, _keeper.transform.position.z) + new Vector3(way.x, 0f, way.y) * (_config.Hands.Reach * _brain.Size);
                _dust.Throw(rim, rim + new Vector3(-way.y, 0.25f, way.x) * 1.5f, UnityEngine.Random.Range(0.25f, 0.45f), 0.5f);
            }
        }

        /// <summary>Under it while it is up there, and under the lantern when that comes in from outside: a shadow that grows as they come down.</summary>
        void Shadow(float dt)
        {
            float dark = _brain.ShadowDark;
            if (_shade == null || dark <= 0f)
            {
                _shade?.Hide();
                return;
            }

            Vector3 under = Middle + new Vector3(_brain.ShadowAt.x, 0f, _brain.ShadowAt.y);
            _shade.Lay(under + Vector3.up * 1.2f, 3f, _brain.ShadowWide);
            if (dark > 0.8f)
            {
                // The air it pushes ahead of it.
                _dust.Gust(under, _brain.ShadowWide, dark, dt);
            }
        }

        // ---- What is heard and stirred up -----------------------------------------------------------------------------------

        void ShowNew()
        {
            for (; _seen < _brain.Events.Count; _seen++)
            {
                KeeperEvent one = _brain.Events[_seen];
                Show(one);
                Happened?.Invoke(one);
            }
        }

        static void Sound(Func<AudioLibrary, AudioClip> which, float volume, Vector3 at, float jitter = 0.04f, bool duck = false) =>
            SoundPlayer.PlayCue(which, volume: volume, pitchJitter: jitter, cooldown: 0.05f, worldPos: at, duckAmbience: duck);

        void Show(in KeeperEvent one)
        {
            Vector3 at = Middle + new Vector3(one.At.x, 0f, one.At.y), ahead = _keeper.transform.forward;
            switch (one.Kind)
            {
                case KeeperEventKind.Winds:
                    Winds((KeeperAct)one.Index, at);
                    break;
                case KeeperEventKind.LampHung:
                    Sound(lib => lib.Chain, 0.5f, at);
                    break;
                case KeeperEventKind.HatOff:
                    Sound(lib => lib.Roll, 0.4f, at);
                    break;
                case KeeperEventKind.Changed:
                    _keeper.LeaveHat();
                    Sound(lib => lib.WardRise, 1f, at, 0f, true);
                    CameraShake.Add(0.5f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, Color.white, 40, 7f, 0.18f);
                    break;
                case KeeperEventKind.PoleSwept:
                    BossSounds.Do(lib => lib.KeeperPole, at);
                    break;
                case KeeperEventKind.LanternSwept:
                    BossSounds.Do(lib => lib.KeeperPole, at, 1f, 0.8f);
                    break;
                case KeeperEventKind.Came:
                    Comes(one, at, ahead);
                    break;
                case KeeperEventKind.ArcLeft:
                    Sound(lib => lib.Record, 0.45f, at, 0.06f);
                    break;
                case KeeperEventKind.ArcCut:
                    if (_arcs.TryGetValue(one.Index, out KeeperArcLight cuts))
                    {
                        Sound(lib => lib.Cut, 0.9f, cuts.Middle, 0.03f);
                        cuts.Cut();
                        _arcs.Remove(one.Index);
                        CameraShake.Add(0.14f);
                    }

                    break;
                case KeeperEventKind.ArcLoosed:
                    if (_arcs.TryGetValue(one.Index, out KeeperArcLight loose))
                    {
                        Sound(lib => lib.Replay, 0.7f, loose.Middle);
                        ShardBurst.Spawn(_debrisMaterial, loose.Middle, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 10, 4f, 0.12f);
                        loose.GoHome(_keeper.LanternAt);
                        _arcs.Remove(one.Index);
                        Sound(lib => lib.ShieldCrack, 0.5f, _keeper.Lantern);
                    }

                    break;
                case KeeperEventKind.Burst:
                    Sound(lib => lib.ShellShatter, 1f, at, 0.02f);
                    CameraShake.Add(0.45f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Lantern, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 36, 8f, 0.16f);
                    break;
                case KeeperEventKind.Opened:
                    // His light goes out.
                    CameraShake.Add(0.3f);
                    Sound(lib => lib.ShieldCrack, 1f, _keeper.Lantern, 0f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Lantern, Vector3.up, KeeperLight.WarmPale, KeeperLight.Warm, 22, 6f, 0.15f);
                    if (_brain.FallsDown)
                    {
                        // His knee meets the floor.
                        BossSounds.Do(lib => lib.LordLand, at, 0.7f, _brain.Part == KeeperPart.Echo ? 0.8f : 1.2f);
                        _dust.Ring(at, 0.5f * _brain.Size, 20, 0.45f);
                    }

                    break;
                case KeeperEventKind.PieceFell:
                    Sound(lib => lib.EchoBreak, 1f, at, 0f, true);
                    Sound(lib => lib.RelayBreak, 0.8f, at);
                    CameraShake.Add(0.6f);
                    _keeper.Crown.Fall(one.Index, _brain.Size);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Head + Vector3.up * 0.3f, Vector3.up, new Color(1f, 0.8f, 0.35f), KeeperLight.Violet, 26, 6.5f, 0.17f);
                    break;
                case KeeperEventKind.PoleBroke:
                    Sound(lib => lib.ShellShatter, 0.9f, at);
                    CameraShake.Add(0.35f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart + ahead * 0.5f, Vector3.up, new Color(0.45f, 0.3f, 0.24f), KeeperLight.Violet, 22, 6f, 0.16f);
                    break;
                case KeeperEventKind.HooksThrown:
                    Sound(lib => lib.Hook, 0.8f, at);
                    break;
                case KeeperEventKind.HooksDriven:
                    Sound(lib => lib.HookThrust, 1f, at);
                    CameraShake.Add(0.4f);
                    break;
                case KeeperEventKind.Tied:
                    Sound(lib => lib.HookLow, 1f, at);
                    Sound(lib => lib.Chain, 0.9f, at);
                    CameraShake.Add(0.25f);
                    break;
                case KeeperEventKind.Untied:
                    Sound(lib => lib.Dissolve, 0.6f, at);
                    break;
                case KeeperEventKind.Hopped:
                    Sound(lib => lib.AirDrop, 0.6f, at);
                    break;
                case KeeperEventKind.Tripped:
                    BossSounds.Do(lib => lib.LordLand, at, 1f, 0.9f);
                    CameraShake.Add(0.6f);
                    _dust.Ring(at, 1.6f, 26, 0.5f);
                    break;
                case KeeperEventKind.HooksDropped:
                    Sound(lib => lib.Chain, 0.9f, at);
                    break;
                case KeeperEventKind.ShredsOn:
                    Sound(lib => lib.Dissolve, 0.9f, at, 0f, true);
                    CameraShake.Add(0.3f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, new Color(0.3f, 0.16f, 0.6f), 34, 6f, 0.2f);
                    break;
                case KeeperEventKind.BeamLit:
                    Sound(lib => lib.WardOpen, 1f, at, 0f, true);
                    CameraShake.Add(0.3f);
                    break;
                case KeeperEventKind.BeamTurned:
                    Sound(lib => lib.StoneSkid, 0.5f, at);
                    break;
                case KeeperEventKind.Warded:
                    BossSounds.Do(lib => lib.KeeperPole, at, 1f, 0.7f);
                    CameraShake.Add(0.3f);
                    _dust.Ring(at, _config.Ward.Reach * 0.8f, 26, 0.4f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, KeeperLight.Pale, 24, 7f, 0.15f);
                    break;
                case KeeperEventKind.LampLit:
                    Sound(lib => lib.BellEast, 0.7f, at, 0f);
                    break;
                case KeeperEventKind.LampStruck:
                    Sound(lib => lib.BladeHit, 0.8f, at);
                    Sound(lib => lib.ShieldCrack, 0.6f, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 10, 4f, 0.12f);
                    break;
                case KeeperEventKind.LampDims:
                    Sound(lib => lib.KeeperLampDims, 1f, at);
                    Sound(lib => lib.BellHollow, 0.5f, at, 0f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.6f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 18, 5f, 0.14f);
                    break;
                case KeeperEventKind.LampBurnsAgain:
                    Sound(lib => lib.KeeperLampWakes, 1f, at, 0f);
                    break;
                case KeeperEventKind.Hauls:
                    if (one.Index == 0)
                    {
                        BossSounds.Do(lib => lib.StoneSkid, at, 0.9f, 0.8f);
                    }
                    else
                    {
                        BossSounds.Do(lib => lib.KeeperChainDrag, at);
                    }

                    break;
                case KeeperEventKind.SelfCame:
                    BossSounds.Warn(lib => lib.KeeperEchoOut, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.1f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 18, 4.5f, 0.14f);
                    break;
                case KeeperEventKind.SelfStrikes:
                    BossSounds.Do(lib => lib.KeeperPole, at, 0.8f, 1.15f);
                    _dust.Ring(at, 0.8f, 12, 0.32f);
                    break;
                case KeeperEventKind.SelfBreaks:
                    Sound(lib => lib.EchoBreak, 0.9f, at);
                    _keeper.Self.Break();
                    break;
                case KeeperEventKind.LampOut:
                    Sound(lib => lib.EchoBreak, 0.8f, at);
                    PutOut(one.Index, false);
                    break;
                case KeeperEventKind.LampBurnt:
                    Sound(lib => lib.RearBell, 1f, at, 0f, true);
                    CameraShake.Add(0.5f);
                    PutOut(one.Index, true);
                    break;
                case KeeperEventKind.Pulls:
                    Sound(lib => lib.LifeDraw, 0.9f, at);
                    break;
                case KeeperEventKind.HandsClosed:
                    Sound(lib => lib.Finisher, 0.9f, at);
                    CameraShake.Add(0.4f);
                    break;
                case KeeperEventKind.ShowsHim:
                    // Only he is left, and nobody may miss it. Quiet, and short.
                    if (!StageShowsHim)
                    {
                        MechanismCameraFocus.Play(this, at + Vector3.up * 0.3f, KeeperMoves.Fall - KeeperMoves.ShowsHim, 7f, 0f, 0f, letterbox: true);
                    }

                    break;
                case KeeperEventKind.LampDies:
                    Sound(lib => lib.PlateClose, 0.5f, at);
                    Sound(lib => lib.BellHollow, 0.6f, at, 0f, true);
                    break;
                case KeeperEventKind.Ended:
                    Watch(false);
                    Beaten?.Invoke(at);
                    break;
                case KeeperEventKind.Draws:
                    Dismiss();
                    if ((KeeperPart)one.Index == KeeperPart.Echo)
                    {
                        // That sound began when he was pulled up off the floor.
                        break;
                    }

                    Sound(lib => lib.WardRise, 1f, at, 0f, true);
                    Sound(lib => lib.Surge, 0.9f, at);
                    CameraShake.Add(0.5f);
                    break;
                case KeeperEventKind.Grown:
                    // So far they have come, for the testing switch.
                    _reached = (KeeperPart)one.Index;
                    BossSounds.Do(lib => lib.LordLand, at, 1f, 0.7f);
                    CameraShake.Add(0.8f);
                    _dust.Ring(at, 2f * _brain.Size, 24, 0.3f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, KeeperLight.Pale, 40, 9f, 0.2f);
                    break;
                case KeeperEventKind.SeemsOver:
                    // All of it looks as if this had been the end: time slows, the music goes, and he falls.
                    Dismiss();
                    _keeper.Strain.Clear();
                    Sound(lib => lib.KeeperFalseEnd, 1f, at, 0f);
                    SoundPlayer.DuckAmbience(1.2f, KeeperMoves.HeartAt + 0.3f); // the most of it that can be taken down, the music too
                    CameraShake.Add(0.6f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.WarmPale, KeeperLight.Violet, 36, 6f, 0.18f);
                    SlowDown();
                    break;
                case KeeperEventKind.GoesDark:
                    BossSounds.Do(lib => lib.LordLand, at, 0.45f, 1.5f);
                    _dust.Ring(at, 0.9f, 14, 0.34f);
                    break;
                case KeeperEventKind.HeartBeats:
                    if (one.Index == 0)
                    {
                        // Both beats are in it.
                        Sound(lib => lib.KeeperHeart, 1f, at, 0f);
                    }

                    CameraShake.Add(0.22f + 0.14f * one.Index);
                    CameraShake.PunchFov(0.5f + 0.5f * one.Index);
                    foreach (KeeperLampLight lamp in _lamps)
                    {
                        lamp.Flash();
                    }

                    break;
                case KeeperEventKind.PulledUp:
                    Sound(lib => lib.KeeperRise, 1f, at, 0f, true);
                    CameraShake.Add(0.5f);
                    _dust.Ring(at, 1.6f, 26, 0.4f);
                    break;
                case KeeperEventKind.Kicked:
                    BossSounds.Do(lib => lib.LordLand, at, 1f, 1.15f);
                    Sound(lib => lib.Finisher, 0.9f, at);
                    CameraShake.Add(0.9f);
                    _dust.Fan(at, ahead, 35f, 3.5f, 26, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, ahead + Vector3.up * 0.4f, KeeperLight.Pale, KeeperLight.Violet, 26, 8f, 0.17f);
                    break;
                case KeeperEventKind.Roused:
                    Rouses(at);
                    break;
                case KeeperEventKind.LeapsUp:
                    bool great = _brain.Part == KeeperPart.Echo;
                    BossSounds.Do(lib => lib.LordLand, at, great ? 0.9f : 0.5f, great ? 0.95f : 1.5f);
                    CameraShake.Add(great ? 0.45f : 0.15f);
                    _dust.Ring(at, 0.7f * _brain.Size, great ? 34 : 14, great ? 0.6f : 0.36f);
                    break;
                case KeeperEventKind.Lands:
                    bool falls = _brain.Part == KeeperPart.Echo;
                    BossSounds.Do(lib => lib.LordLand, at, 1f, falls ? 0.6f : 1.05f);
                    CameraShake.Add(falls ? 1f : 0.4f);
                    _dust.Ring(at, (falls ? _config.Leap.Reach : 1f), falls ? 44 : 20, falls ? 0.7f : 0.45f);
                    if (falls)
                    {
                        // All of the hall feels it.
                        CameraShake.AddImpulse(Vector3.down, 1f);
                        CameraShake.PunchFov(2.2f);
                        Sound(lib => lib.IsleCrash, 0.8f, at);
                        _dust.Ring(at, _config.Leap.Reach * 1.7f, 36, 0.55f);
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 44, 11f, 0.2f);
                    }

                    if (!falls)
                    {
                        Sound(lib => lib.ShieldCrack, 0.6f, _keeper.Lantern);
                        ShardBurst.Spawn(_debrisMaterial, _keeper.Lantern, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 16, 5f, 0.14f);
                    }

                    break;
                case KeeperEventKind.GoneOut:
                    _calls.GoesOut();
                    Sound(lib => lib.IsleCrash, 0.5f, at);
                    CameraShake.Add(0.4f);
                    break;
                case KeeperEventKind.ComesBack:
                    Dismiss();
                    break;
                case KeeperEventKind.StrikesIn:
                    BossSounds.Warn(lib => lib.Winch, at, 1f, 0.9f);
                    break;
                case KeeperEventKind.PastCame:
                    BossSounds.Warn(lib => lib.RepeatWarning, at, 1f, 1.15f);
                    Sound(lib => lib.Replay, 0.9f, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 20, 5f, 0.14f);
                    break;
                case KeeperEventKind.PastStrikes:
                    BossSounds.Do(lib => lib.KeeperPole, at, 1f, 0.85f);
                    _dust.Ring(at, 0.9f, 14, 0.4f);
                    break;
                case KeeperEventKind.Dives:
                    // It is heard a moment before it is there.
                    BossSounds.Warn(lib => lib.WingDive, at, 1f, 0.8f);
                    break;
                case KeeperEventKind.PastBreaks:
                    // One sees why it goes down on its knee: that light was its own, and comes home into its breast.
                    Sound(lib => lib.EchoBreak, 1f, at, 0f);
                    for (int i = 0; i < 5; i++)
                    {
                        LifeMote.Fly(transform, _drop, at + Vector3.up * (0.6f + 0.3f * i), () => _keeper.Heart, 0.24f + 0.04f * i, 1.5f, KeeperLight.Warm, KeeperLight.WarmPale, 1.4f, 0f, null);
                    }

                    break;
                case KeeperEventKind.Checked:
                    // Stopped, no more: the iron sings and he goes on.
                    _keeper.Jolt();
                    break;
                case KeeperEventKind.PastGone:
                    Sound(lib => lib.EchoBreak, 0.7f, at, 0.05f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 34, 7f, 0.17f);
                    break;
                case KeeperEventKind.Torn:
                    Sound(lib => lib.ShellShatter, 1f, at, 0f, true);
                    Sound(lib => lib.EchoBreak, 1f, at);
                    CameraShake.Add(1f);
                    CameraShake.PunchFov(2.4f);
                    ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, Color.white, 60, 10f, 0.22f);
                    break;
                case KeeperEventKind.RingSent:
                    BossSounds.Do(lib => lib.LordLand, at, 1f, 0.75f);
                    CameraShake.Add(0.65f);
                    _dust.Ring(at, 1.8f, 34, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 30, 8f, 0.18f);
                    break;
                case KeeperEventKind.Sweeps:
                    BossSounds.Do(lib => lib.KeeperPole, at, 1f, _brain.Act == KeeperAct.Palm ? 0.55f : 0.7f);
                    CameraShake.Add(0.25f);
                    break;
                case KeeperEventKind.MirrorsCome:
                    Sound(lib => lib.Replay, 1f, at, 0f, true);
                    break;
                case KeeperEventKind.MirrorStrikes:
                    Sound(lib => lib.Cut, 0.9f, at);
                    break;
                case KeeperEventKind.MirrorBreaks:
                    Sound(lib => lib.EchoBreak, 0.9f, at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 34, 7f, 0.16f);
                    break;
                case KeeperEventKind.Falls:
                    _keeper.Strain.Clear();
                    Sound(lib => lib.BellHollow, 1f, at, 0f, true);
                    Sound(lib => lib.Surge, 1f, at);
                    CameraShake.Add(0.8f);
                    break;
                case KeeperEventKind.Shattered:
                    Shatter(at);
                    break;
            }
        }

        /// <summary>Half of it is gone, and it roars: lamps of the hall burst and stay dark, and the floor has cracks of light from now on.</summary>
        void Rouses(Vector3 at)
        {
            Sound(lib => lib.WardRise, 1f, at, 0f, true);
            Sound(lib => lib.ShellShatter, 0.9f, at);
            CameraShake.Add(1f);
            CameraShake.PunchFov(1.6f);
            _dust.Ring(at, 3f, 40, 0.5f);
            ShardBurst.Spawn(_debrisMaterial, _keeper.Heart, Vector3.up, KeeperLight.Violet, KeeperLight.Pale, 50, 10f, 0.2f);
            for (int i = 1; i < _lamps.Length; i += BurstsEvery)
            {
                _broken.Add(i);
                ShardBurst.Spawn(_debrisMaterial, _lamps[i].Middle, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 14, 5f, 0.13f);
            }
        }

        /// <summary>The great echo bursts: time slows, the hall shakes, all of it flies apart, and the crown is free.</summary>
        void Shatter(Vector3 at)
        {
            Sound(lib => lib.ShellShatter, 1f, at, 0f, true);
            Sound(lib => lib.Finisher, 1f, at);
            Sound(lib => lib.WakeReturn, 0.8f, at);
            CameraShake.Add(1f);
            CameraShake.PunchFov(2.5f);
            Vector3 heart = _keeper.Heart, crown = _keeper.Head + Vector3.up * (0.3f * _brain.Size);
            for (int i = 0; i < 5; i++)
            {
                ShardBurst.Spawn(_debrisMaterial, Vector3.Lerp(at + Vector3.up * 0.5f, crown, i / 4f), Vector3.up, i % 2 == 0 ? Color.white : KeeperLight.Pale, KeeperLight.Violet, 60, 9f + 2f * i, 0.26f);
            }

            ShardBurst.Spawn(_debrisMaterial, heart, Vector3.up, KeeperLight.WarmPale, KeeperLight.Warm, 40, 12f, 0.2f);
            _dust.Ring(at, 5f, 40, 0.5f);
            _floor.Burst(at);

            // And the light of the hall comes back.
            _broken.Clear();
            foreach (KeeperLampLight lamp in _lamps)
            {
                lamp.Flash();
            }

            _keeper.Crown.IsGiven = true;
            SlowDown();
            CrownFreed?.Invoke(crown);
        }

        static void Winds(KeeperAct act, Vector3 at)
        {
            switch (act)
            {
                case KeeperAct.Swing:
                case KeeperAct.Drop:
                    BossSounds.Warn(lib => lib.KeeperTell, at);
                    break;
                case KeeperAct.Shut:
                    BossSounds.Warn(lib => lib.RepeatWarning, at);
                    break;
                case KeeperAct.Both:
                case KeeperAct.Snatch:
                    BossSounds.Warn(lib => lib.Chain, at);
                    break;
                case KeeperAct.Ward:
                    BossSounds.Warn(lib => lib.RepeatWarning, at, 1f, 1.3f);
                    break;
                case KeeperAct.Fetch:
                    BossSounds.Warn(lib => lib.KeeperHook, at);
                    break;
                case KeeperAct.Rake:
                    BossSounds.Warn(lib => lib.Winch, at, 1f, 0.85f);
                    break;
                case KeeperAct.Cast:
                    BossSounds.Warn(lib => lib.KeeperCast, at);
                    break;
                case KeeperAct.Bind:
                    BossSounds.Warn(lib => lib.Winch, at);
                    break;
                case KeeperAct.Dance:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 0.9f, 1.25f);
                    break;
                case KeeperAct.BeamStart:
                    BossSounds.Warn(lib => lib.WardRise, at);
                    break;
                case KeeperAct.LightLamp:
                    Sound(lib => lib.BellWest, 0.6f, at, 0f);
                    break;
                case KeeperAct.Grasp:
                    BossSounds.Warn(lib => lib.Surge, at);
                    break;
                case KeeperAct.Flail:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 0.9f, 1.15f);
                    break;
                case KeeperAct.Stamp:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 1f, 0.7f);
                    break;
                case KeeperAct.Stomp:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 1f, 0.85f);
                    break;
                case KeeperAct.Pounce:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 1f, 1.05f);
                    break;
                case KeeperAct.Leap:
                case KeeperAct.Away:
                    BossSounds.Warn(lib => lib.KeeperTell, at, 1f, 0.58f);
                    break;
                case KeeperAct.Call:
                    BossSounds.Warn(lib => lib.BellHollow, at, 0.8f, 1.2f);
                    break;
                case KeeperAct.Rouse:
                    BossSounds.Warn(lib => lib.Surge, at, 1f, 0.7f);
                    break;
                case KeeperAct.Palm:
                    BossSounds.Warn(lib => lib.Surge, at, 1f, 0.8f);
                    break;
                case KeeperAct.Spin:
                    // Not the one that goes with a blow to be parried.
                    BossSounds.Warn(lib => lib.Winch, at, 1f, 1.15f);
                    break;
                case KeeperAct.Reap:
                    BossSounds.Warn(lib => lib.Winch, at, 1f, 0.8f);
                    break;
                case KeeperAct.Mirror:
                    BossSounds.Warn(lib => lib.RepeatWarning, at, 1f, 0.8f);
                    break;
            }
        }

        void Comes(in KeeperEvent one, Vector3 at, Vector3 ahead)
        {
            switch (_brain.Act)
            {
                case KeeperAct.Drop:
                    BossSounds.Do(lib => lib.LordLand, at, 0.9f, 1.2f);
                    CameraShake.Add(0.35f);
                    _dust.Ring(at, 0.9f, 18, 0.42f);
                    break;
                case KeeperAct.Cast:
                    BossSounds.Do(lib => lib.KeeperCastLands, at);
                    CameraShake.Add(0.4f);
                    _dust.Ring(at, _config.CastHalf, 22, 0.45f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.4f, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, 14, 5f, 0.13f);
                    break;
                case KeeperAct.Prod:
                    BossSounds.Do(lib => lib.KeeperPole, at, 0.8f, 1.3f);
                    break;
                case KeeperAct.Dance:
                    Sound(lib => lib.Cut, one.Index == 2 ? 1f : 0.75f, at);
                    _dust.Fan(at + ahead * 0.5f, -ahead, 40f, 1.4f, 8, 0.32f);
                    break;
                case KeeperAct.Snatch:
                    BossSounds.Do(lib => lib.KeeperPole, at, 1f, 0.7f);
                    CameraShake.Add(0.25f);
                    _dust.Ring(at, _config.Snatch.Reach * _brain.Size, 24, 0.36f);
                    break;
                case KeeperAct.Flail:
                    BossSounds.Do(lib => lib.KeeperPole, at, 0.85f, 1.1f);
                    break;
                case KeeperAct.Away:
                    BossSounds.Do(lib => lib.LordLand, at, 1f, 0.85f);
                    CameraShake.Add(0.5f);
                    _dust.Ring(at, _config.StrikeIn.Reach, 26, 0.5f);
                    break;
            }
        }
    }
}
