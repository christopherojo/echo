using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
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

        [Tooltip("The camera keeps him and the floor in view, besides the players.")]
        [SerializeField] CinemachineTargetGroup _group;
        [SerializeField, Min(0f)] float _watchWeight = 0.7f;
        [SerializeField, Min(0f)] float _looksAside = 5.5f;

        static readonly Color Dust = new Color(0.86f, 0.8f, 0.92f), DustShade = new Color(0.52f, 0.44f, 0.66f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<int, KeeperArcLight> _arcs = new Dictionary<int, KeeperArcLight>();
        readonly Dictionary<int, KeeperLampLight> _burning = new Dictionary<int, KeeperLampLight>();
        readonly List<int> _pricked = new List<int>(), _over = new List<int>();
        KeeperBrain _brain;
        DustCloud _dust;
        KeeperChain _tie;
        KeeperBeams _beams;
        KeeperGrip _grip;
        KeeperVigil _vigil;
        MeshRenderer _figure, _figureLight, _echo;
        Material _arcLight, _outline, _echoLight, _halo;
        MaterialPropertyBlock _block;
        Transform _watched;
        int _seen;
        float _leaves;
        float _down;
        bool _again;
        bool _watching;

        public KeeperBrain Brain => _brain;
        public LanternKeeperConfig Config => _config;
        public LanternKeeper Keeper => _keeper;
        public float Radius => _radius;
        public Vector3 Middle => transform.position;
        public IReadOnlyDictionary<int, KeeperArcLight> Arcs => _arcs;
        public IReadOnlyDictionary<int, KeeperLampLight> Burning => _burning;

        /// <summary>He has noticed them: his entrance begins, or the fight itself if they have been here before.</summary>
        public event Action Started;

        /// <summary>Everybody was down. He waits for them again.</summary>
        public event Action Lost;

        /// <summary>He has let go. The crown lies on the floor at this place, between the players.</summary>
        public event Action<Vector3> Beaten;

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
            _tie = new KeeperChain(transform, "Between Them", KeeperChain.Link, _chainMaterial);
            _beams = new KeeperBeams(transform, _light);
            _grip = new KeeperGrip(transform, _light);
            _vigil = new KeeperVigil(transform);
            _echo = KeeperLight.Shape(transform, "Your Echo", _echoLight, KeeperLight.Figure);
            _echo.enabled = false;
            if (_lostOne != null)
            {
                _figure = KeeperLight.Shape(_lostOne.transform, "Outline", _outline, KeeperLight.Figure);
                _figureLight = KeeperLight.Halo(_lostOne.transform, "Light", _halo);
                _figure.enabled = _figureLight.enabled = false;
            }

            _watched = new GameObject("Watched").transform;
            _watched.SetParent(transform, false);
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

            _keeper.Wake(_brain, _config, _radius, WayOf, player => _pricked.Add(player));
            Lamps(true);
        }

        void OnDestroy()
        {
            _beams?.Dispose();
            _grip?.Dispose();
            foreach (Material made in new[] { _arcLight, _outline, _echoLight, _halo })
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
            _brain.Begin(_again);
            _again = true;
            _down = 0f;
            Watch(true);
            Started?.Invoke();
        }

        /// <summary>For tests and for looking at one part: the fight has already come this far.</summary>
        public void SkipTo(KeeperPart part, int fewer = 0)
        {
            ResetFight();
            _brain.SkipTo(part, fewer);
            _again = true;
            Watch(true);
        }

        /// <summary>He waits for them again, with a whole crown.</summary>
        public void ResetFight()
        {
            _brain.Reset(there: _again);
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
            _leaves = 0f;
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
                _group.AddMember(_watched, _watchWeight, 2f);
            }
            else
            {
                _group.RemoveMember(_watched);
            }
        }

        /// <summary>While he comes, and at his end, the camera looks at him; in between at the players and a little at the hall.</summary>
        void Look(float dt)
        {
            int place = _watching ? _group.FindMember(_watched) : -1;
            if (place < 0)
            {
                return;
            }

            bool his = _brain.Stage != KeeperStage.Fight;
            // Not further than this, or it would lose the players.
            float far = 0f, calm = 1f - Mathf.Exp(-2f * dt);
            int others = 0;
            foreach (PlayerController player in _joinManager.Players)
            {
                far += Flat(player.transform.position - _keeper.transform.position).magnitude;
                others++;
            }

            far /= Mathf.Max(1, others);
            float shift = Mathf.Min(_looksAside, far * 0.45f), weight = others * shift / Mathf.Max(0.5f, far - shift);
            _watched.position = Vector3.Lerp(_watched.position, his ? _keeper.transform.position : Middle, calm);
            CinemachineTargetGroup.Target target = _group.Targets[place];
            target.Weight = Mathf.Lerp(target.Weight, his ? weight : _watchWeight, calm);
            _group.Targets[place] = target;
        }

        // ---- Time -----------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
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
                    ResetFight();
                    Lost?.Invoke();
                }
            }
            else
            {
                _down = 0f;
            }

            // What the players' swords have done since the last step.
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
                    _targets.Add(new BossTarget(i, players[i].transform.position - Middle, !players[i].IsDead));
                }
            }

            IReadOnlyList<KeeperHit> hits = _brain.Tick(dt, _targets);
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
            _keeper.Present(dt, players);
            _keeper.Cue(_targets);
            HangArcs();
            Tie(players);
            Lighthouse();
            HoldsThem(players);
            LampsForThem(players);
            Lamps(false);
            Somebody(dt);
            _vigil.Show(_keeper.transform.position + Vector3.up * 2.05f, _brain.Act == KeeperAct.KneelHold, _brain.Vigil);
            Vector3 wanted = Vector3.Lerp(Middle, _keeper.transform.position, _brain.Stage == KeeperStage.Fight ? 0.55f : 0.8f);
            _watched.position = Vector3.MoveTowards(_watched.position, wanted, 5f * dt);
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
            player.ReceiveHit(new IncomingHit(_config.Points.Damage, way, ThrownSpeed(_config.Points.Push), throws: true));
        }

        void Strike(PlayerController player, in KeeperHit hit)
        {
            HitsBy[(int)hit.Blow]++;
            KeeperBlow kind = hit.Blow;
            var way = new Vector3(hit.Push.x, 0f, hit.Push.y);
            switch (kind)
            {
                case KeeperBlow.Pull:
                    player.Drain(_config.PullDamage);
                    return;
                case KeeperBlow.Lamp:
                    // Their light has burnt down, and they go down with it.
                    player.Drain(9999f);
                    return;
                case KeeperBlow.Pole when player.Parry.Phase == ParryPhase.Active:
                    // The pole isn't the blow: it must not break the guard that waits for the lantern.
                    return;
            }

            LanternKeeperConfig.Blow blow = kind switch
            {
                KeeperBlow.Pole => _config.Pole,
                KeeperBlow.Lantern => _config.Lantern,
                KeeperBlow.Drop => _config.Drop,
                KeeperBlow.Prod => _config.Prod,
                KeeperBlow.Arc => _config.Arc,
                KeeperBlow.Hook => _config.Both,
                KeeperBlow.Cut => _config.Dance,
                KeeperBlow.LastCut => _config.DanceLast,
                KeeperBlow.Snatch => _config.Snatch,
                KeeperBlow.Beam => _config.Beam,
                KeeperBlow.Hands => _config.Hands,
                _ => _config.Flail,
            };
            bool parryable = kind == KeeperBlow.Lantern || kind == KeeperBlow.Prod || kind == KeeperBlow.Hook || kind == KeeperBlow.Cut || kind == KeeperBlow.LastCut || kind == KeeperBlow.Flail;
            bool throws = kind == KeeperBlow.Lantern || kind == KeeperBlow.Drop || kind == KeeperBlow.Hook || kind == KeeperBlow.LastCut || kind == KeeperBlow.Snatch || kind == KeeperBlow.Hands;
            bool drags = kind == KeeperBlow.Prod || kind == KeeperBlow.Beam || kind == KeeperBlow.Arc;
            int id = hit.Id;
            Action parried = parryable ? () => _brain.Parried(kind, id) : (Action)null;
            float push = kind == KeeperBlow.Arc ? 0.5f : blow.Push;
            player.ReceiveHit(new IncomingHit(blow.Damage, way, throws ? ThrownSpeed(push) : player.SpeedToSend(push), parryable, parried, throws, drags, _keeper.transform.position));
        }

        /// <summary>Nobody stands inside him.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Stage == KeeperStage.Away)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y > Middle.y + 1.7f)
                {
                    continue;
                }

                Vector2 off = Flat(player.transform.position - Middle) - _brain.Position;
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : _brain.Right;
                    player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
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

        void Tie(IReadOnlyList<PlayerController> players)
        {
            bool echo = _brain.IsTied && _brain.TiedToEcho;
            _echo.enabled = false;
            if (!_brain.IsTied)
            {
                _tie.Hide();
                return;
            }

            Vector3 from = players[_targets[0].Id].transform.position + Vector3.up * 0.95f, to;
            if (echo)
            {
                var at = new Vector3(_brain.TieTo.x, 0f, _brain.TieTo.y);
                to = Middle + at + Vector3.up * 0.95f;
                _echo.transform.localPosition = at;
                Vector3 look = from - to;
                look.y = 0f;
                _echo.transform.rotation = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : _echo.transform.rotation;
                KeeperLight.Shine(_echo, _block, KeeperLight.Violet, KeeperLight.Pale, 0.95f);
            }
            else
            {
                to = players[_targets[1].Id].transform.position + Vector3.up * 0.95f;
            }

            float tight = _brain.TieTight;
            _tie.Show(from, to, _brain.TieLength, Middle.y, 0.22f + 0.78f * Mathf.Clamp01((tight - _config.TieTightens) / (1f - _config.TieTightens)));
        }

        void Lighthouse()
        {
            Vector3 centre = _keeper.transform.position;
            if (_brain.Act == KeeperAct.Guide)
            {
                int fallen = _brain.Fallen;
                if (fallen >= 0 && fallen < _joinManager.Players.Count)
                {
                    float far = Flat(_joinManager.Players[fallen].transform.position - centre).magnitude, comes = Mathf.Clamp01(_brain.Time - 0.6f) * Mathf.Clamp01((5f - _brain.Time) * 2f);
                    _beams.Show(centre, _brain.Heading, 1, 1.5f, far + 1.8f, comes, warm: true);
                }

                return;
            }

            _beams.Show(centre, _brain.BeamHeading, _brain.BeamCount, _config.BeamWidth, _radius + 0.9f, _brain.BeamLight, warm: false);
        }

        void HoldsThem(IReadOnlyList<PlayerController> players)
        {
            for (int i = 0; i < 2; i++)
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
                _grip.Show(i, hand, body, reach, (0.8f + 0.35f * _brain.Pulling) * (1f - gone));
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
                    light.BurnFor(hit => _brain.StrikeLamp(number, hit.AttackerIndex, hit.IsHeavy));
                    light.FlyFrom(_keeper.SmallLamp);
                    _burning.Add(lamp.Number, light);
                }

                light.Bright = 0.45f + 0.55f * lamp.Share;
                light.Bind(players[lamp.Owner].transform.position + Vector3.up * 1.05f, lamp.Share);
            }
        }

        void PutOut(int number, bool burnt)
        {
            if (!_burning.TryGetValue(number, out KeeperLampLight light))
            {
                return;
            }

            ShardBurst.Spawn(_debrisMaterial, light.Middle, Vector3.up, KeeperLight.Pale, KeeperLight.Violet, burnt ? 26 : 18, 5f, 0.15f);
            Destroy(light.gameObject);
            _burning.Remove(number);
        }

        /// <summary>The lamps round the hall turn violet one after the other, away from the last one he has hung up.</summary>
        void Lamps(bool atOnce)
        {
            int count = _lamps.Length;
            for (int i = 0; i < count; i++)
            {
                int away = Mathf.Abs(i - _lastLamp);
                away = Mathf.Min(away, count - away);
                float turns = Mathf.Clamp01(_brain.LampsTurned * (count / 2 + 1.5f) - away);
                _lamps[i].Violet = atOnce ? turns : Mathf.MoveTowards(_lamps[i].Violet, turns, Time.deltaTime * 4f);
                bool hung = i != _lastLamp || _brain.Stage != KeeperStage.Away && !(_brain.Act == KeeperAct.HangLamp && _brain.Time < KeeperMoves.LampHangs) || _again;
                _lamps[i].Bright = hung ? 1f : 0f;
                if (_lamps[i].gameObject.activeSelf != hung)
                {
                    _lamps[i].gameObject.SetActive(hung);
                }
            }
        }

        /// <summary>Somebody in the light: an outline and nothing else. At the end they come to him and shut the lantern.</summary>
        void Somebody(float dt)
        {
            if (_figure == null || !_lostOne.activeSelf)
            {
                return;
            }

            float clear = _brain.Part == KeeperPart.Crown && _brain.Stage != KeeperStage.Away && _brain.Act != KeeperAct.Rise ? Mathf.Lerp(0.4f, 1f, _brain.Clearness) : 0f;
            Vector3 stands = new Vector3(_brain.Outline.x, 0f, _brain.Outline.y);
            float looks = 180f;
            if (_brain.Stage == KeeperStage.LettingGo || _brain.Stage == KeeperStage.Over)
            {
                _leaves += dt;
                Vector3 lantern = transform.InverseTransformPoint(_keeper.Lantern), beside = lantern + (stands - lantern).normalized * 0.55f;
                beside.y = 0f;
                stands = Vector3.Lerp(stands, beside, Mathf.SmoothStep(0f, 1f, _leaves / (KeeperBrain.OutlineComes - 0.3f)));
                Vector3 toHim = _keeper.transform.localPosition - stands;
                looks = Mathf.Atan2(toHim.x, toHim.z) * Mathf.Rad2Deg;
                clear = Mathf.Max(0.75f, clear) * Mathf.Clamp01((KeeperBrain.OutlineComes + 2.4f - _leaves) / 2.2f);
            }

            _figure.transform.localPosition = stands + Vector3.up * (0.05f + 0.04f * Mathf.Sin(Time.time * 1.1f));
            _figure.transform.localRotation = Quaternion.Euler(0f, looks + 8f * Mathf.Sin(Time.time * 0.5f), 0f);
            KeeperLight.Shine(_figure, _block, KeeperLight.Violet, KeeperLight.Pale, clear * 1.6f);
            KeeperLight.FaceCamera(_figureLight.transform, _lostOne.transform.TransformPoint(stands + Vector3.up * 0.9f), 3.8f, -0.4f);
            KeeperLight.Shine(_figureLight, _block, KeeperLight.Violet, KeeperLight.Violet, clear * 0.6f);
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
                    Sound(lib => lib.SoldierSweep, 0.7f, at);
                    break;
                case KeeperEventKind.LanternSwept:
                    Sound(lib => lib.HookLow, 0.85f, at);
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
                    CameraShake.Add(0.22f);
                    break;
                case KeeperEventKind.PieceFell:
                    Sound(lib => lib.EchoBreak, 1f, at, 0f, true);
                    Sound(lib => lib.RelayBreak, 0.8f, at);
                    CameraShake.Add(0.6f);
                    _keeper.Crown.Fall(one.Index);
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
                    Sound(lib => lib.HareLand, 1f, at);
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
                case KeeperEventKind.LampLit:
                    Sound(lib => lib.BellEast, 0.7f, at, 0f);
                    break;
                case KeeperEventKind.LampStruck:
                    Sound(lib => lib.BladeHit, 0.8f, at);
                    break;
                case KeeperEventKind.LampRefused:
                    Sound(lib => lib.Shield, 0.6f, at);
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
                    Sound(lib => lib.TideDraw, 0.9f, at);
                    break;
                case KeeperEventKind.HandsClosed:
                    Sound(lib => lib.Finisher, 0.9f, at);
                    CameraShake.Add(0.4f);
                    break;
                case KeeperEventKind.Kneels:
                    Sound(lib => lib.BellWest, 1f, at, 0f, true);
                    break;
                case KeeperEventKind.Eased:
                    Sound(lib => lib.WakeReturn, 0.9f, at, 0f, true);
                    break;
                case KeeperEventKind.LanternShut:
                    _keeper.LanternOut = true;
                    Sound(lib => lib.PlateClose, 0.8f, at);
                    break;
                case KeeperEventKind.CrownDown:
                    Sound(lib => lib.BellEast, 0.9f, at, 0f);
                    Watch(false);
                    Beaten?.Invoke(at);
                    break;
            }
        }

        static void Winds(KeeperAct act, Vector3 at)
        {
            switch (act)
            {
                case KeeperAct.Swing:
                case KeeperAct.Drop:
                    Sound(lib => lib.Windup, 0.7f, at);
                    break;
                case KeeperAct.Shut:
                    Sound(lib => lib.RepeatWarning, 1f, at, 0f, true);
                    break;
                case KeeperAct.Both:
                case KeeperAct.Snatch:
                    Sound(lib => lib.Chain, 0.9f, at);
                    break;
                case KeeperAct.Bind:
                    Sound(lib => lib.Winch, 1f, at);
                    break;
                case KeeperAct.Dance:
                    Sound(lib => lib.EchoRush, 0.55f, at);
                    break;
                case KeeperAct.BeamStart:
                    Sound(lib => lib.WardRise, 0.9f, at, 0f);
                    break;
                case KeeperAct.LightLamp:
                case KeeperAct.Guide:
                    Sound(lib => lib.BellWest, 0.6f, at, 0f);
                    break;
                case KeeperAct.Grasp:
                    Sound(lib => lib.Surge, 0.8f, at);
                    break;
                case KeeperAct.Flail:
                    Sound(lib => lib.HookLow, 0.6f, at);
                    break;
            }
        }

        void Comes(in KeeperEvent one, Vector3 at, Vector3 ahead)
        {
            switch (_brain.Act)
            {
                case KeeperAct.Drop:
                    Sound(lib => lib.HareLand, 0.9f, at);
                    CameraShake.Add(0.35f);
                    _dust.Ring(at, 0.9f, 18, 0.42f);
                    break;
                case KeeperAct.Prod:
                    Sound(lib => lib.HookThrust, 0.6f, at);
                    break;
                case KeeperAct.Dance:
                    Sound(lib => lib.Cut, one.Index == 2 ? 1f : 0.75f, at);
                    _dust.Fan(at + ahead * 0.5f, -ahead, 40f, 1.4f, 8, 0.32f);
                    break;
                case KeeperAct.Snatch:
                    Sound(lib => lib.HookLow, 1f, at);
                    CameraShake.Add(0.25f);
                    _dust.Ring(at, _config.Snatch.Reach, 24, 0.36f);
                    break;
                case KeeperAct.Flail:
                    Sound(lib => lib.HookLow, 0.8f, at);
                    break;
            }
        }
    }
}
