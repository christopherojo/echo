using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Guard-lord in the scene: runs the <see cref="GuardLordBrain"/>, moves and poses her, and hits through the players'
    /// normal defence. Nothing is drawn on the ground to show where she will strike (D49): her body says it, and dust flies only
    /// where the hook is. The ward's rings are water: they swell up at her feet, roll over the whole court and fall over its
    /// edge, also when the ward breaks behind them. A blow her shaft catches rings, throws sparks and does little. What echoes leave in
    /// her (<see cref="BossStrain"/>) throws her open once there is enough of it, but never out of her ward. What a parry holds
    /// has the gold sign on the hook; her dash and her leap have the red one, and must be dodged. Before the duel she walks her rounds. At the end she is disarmed and
    /// stays standing.
    /// </summary>
    public sealed class GuardLord : MonoBehaviour, IHittable
    {
        [SerializeField] GuardLordConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Called away from its own ground: no bells hang there, so she raises no ward, and her water runs over a round floor.")]
        [SerializeField] bool _isGuest;

        [Tooltip("Where her feet may be: x min, z min, width, depth.")]
        [SerializeField] Rect _ground;

        [Tooltip("Inside its walls: rings of water end here.")]
        [SerializeField] Rect _court;

        [Header("Before the duel")]
        [Tooltip("Where she stops on her rounds.")]
        [SerializeField] Vector3[] _rounds = new Vector3[0];

        [Tooltip("For each of them: a bell hangs there, and she tries it.")]
        [SerializeField] bool[] _tries = new bool[0];

        [Tooltip("Where she stands behind her door.")]
        [SerializeField] Vector3 _door;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _guard;
        [SerializeField] AnimationClip _walk;
        [SerializeField] AnimationClip _sideStep;
        [SerializeField] AnimationClip _lunge;
        [SerializeField] AnimationClip _reap;
        [SerializeField] AnimationClip _reapBack;
        [SerializeField] AnimationClip _dash;
        [SerializeField] AnimationClip _leap;
        [SerializeField] AnimationClip _hop;
        [SerializeField] AnimationClip _call;
        [SerializeField] AnimationClip _reel;
        [SerializeField] AnimationClip _disarm;
        [SerializeField] AnimationClip _heel;
        [SerializeField] AnimationClip _butt;
        [SerializeField] AnimationClip _block;

        [Tooltip("Follows the bend of the hook.")]
        [SerializeField] Transform _hook;
        [SerializeField] TrailRenderer _trail;

        [Header("What her blows stir up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] Material _waterMaterial;
        [SerializeField] Material _foamMaterial;

        [Tooltip("The two halves of the ward round her, each fed by one bell: left, right.")]
        [SerializeField] GameObject[] _wardHalves = new GameObject[0];
        [SerializeField] BossBar _bar;

        // Speeds at which the feet of the two walking takes keep pace (m/s) at the size she is drawn, from Art/Blender/Claude/GuardLord/build.py.
        const float WalkPace = 2.4f;
        const float SidePace = 1.47f;
        const float Fade = 0.14f;

        // The way back starts from her coil, this long before she is off (s).
        const float CoilFrom = 0.24f;

        // How fast the jolt of a stopped blow goes out of her again (shares a second).
        const float JoltFades = 4.5f;

        // From her fist to the butt of the shaft as drawn (m), and where in the take of a lunge she holds it back (s).
        const float ButtEnd = 0.6f;
        const float HoldAt = 0.5f;

        // A ring of water is drawn a little higher than it reaches, as its crest is thin.
        const float CrestOver = 1.15f;

        // The splinters that echoes leave in her circle so far outside her body (m).
        const float SplintersOut = 0.35f;

        // How far below the court the ground lies all round it, and in how many places a ring sends up spray there.
        const float EdgeDrop = 1.3f;
        const int SprayPlaces = 14;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Pale = new Color(0.8f, 0.8f, 0.8f);
        static readonly Color Sand = new Color(0.93f, 0.86f, 0.74f);
        static readonly Color SandShade = new Color(0.70f, 0.60f, 0.50f);
        static readonly Color Stone = new Color(0.74f, 0.66f, 0.58f);
        static readonly Color Spray = new Color(0.82f, 0.95f, 0.98f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WaterRing> _rings = new List<WaterRing>();
        readonly bool[] _fed = { true, true };
        float _feeding;
        readonly List<Renderer> _looks = new List<Renderer>();
        Collider[] _bodies;
        bool _hidden;
        bool _cracked;
        GuardLordBrain _brain;
        RingWaves _waves;
        Health _resolve;
        BossProgress _progress;
        BossStrain _strain;
        ClipPoser _poser;
        StarFlash _glint;
        StarFlash _heavySign;
        readonly SteadyCount _reaps = new SteadyCount();
        readonly SteadyCount _comes = new SteadyCount();
        Transform _sized;
        float _jolt;
        DustCloud _dust;
        HitReel _reelOnHit;
        float _floor;
        float _stride;
        float _dustClock;
        float _phaseBefore;
        float _sinceBlock = float.MaxValue;

        public GuardLordBrain Brain => _brain;
        public RingWaves Waves => _waves;

        /// <summary>What is left of her resolve. Nothing means disarmed, not dead.</summary>
        public Health Resolve => _resolve;
        public GuardLordConfig Config => _config;
        public StarFlash Glint => _glint;
        public StarFlash HeavySign => _heavySign;
        public DustCloud Dust => _dust;
        public Transform Hook => _hook;
        public bool IsDisarmed => _brain.Phase == LordPhase.Disarmed;
        public bool IsWarded => _brain.Phase == LordPhase.Ward;

        /// <summary>Two really stand against her: the bells of her ward go by that. Her strength and her pace may be those for two against one as well.</summary>
        public bool Together => _brain.Living > 1;

        /// <summary>On her rounds she has just struck the stones beside a bell, and it answers.</summary>
        public bool TriesBell => _brain.Station >= 0 && _brain.Station < _tries.Length && _tries[_brain.Station] && _brain.Stood >= _config.WaveFirst;

        /// <summary>Players her hook or her water has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _floor = transform.position.y;
            Grow();
            var rounds = new Vector2[_rounds.Length];
            for (int i = 0; i < rounds.Length; i++)
            {
                rounds[i] = new Vector2(_rounds[i].x, _rounds[i].z);
            }

            _brain = new GuardLordBrain(_config, _ground, transform.position, transform.forward, rounds, _isGuest ? (Vector2?)null : new Vector2(_door.x, _door.z), Random.Range(1, int.MaxValue)) { HasBells = !_isGuest };
            _waves = new RingWaves(_config.WaveSpeed, _config.WaveHalfWidth, _config.WaveHeight, _config.WaveReach, _floor, _config.WaveSwell, 0f);
            _resolve = new Health(_config.MaxResolve);
            _progress = new BossProgress(_config.Stages);
            _poser = new ClipPoser(_animator, "Guard-lord");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavySign = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Sand, SandShade);
            _reelOnHit = new HitReel(_animator.gameObject);
            _bodies = GetComponentsInChildren<Collider>(true);
            _looks.AddRange(_animator.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            _looks.AddRange(_animator.GetComponentsInChildren<MeshRenderer>(true));
            PrepareZones();
            _strain = BossStrain.On(_heart.Bone, _config.BodyRadius + SplintersOut, () => _joinManager.Players.Count);
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        /// <summary>As large as the config says, with all that is hers. Her takes move the model itself, so it hangs in something that is scaled.</summary>
        void Grow()
        {
            float size = _config.Size;
            _sized = new GameObject("Size").transform;
            _sized.SetParent(transform, false);
            _sized.localScale = Vector3.one * size;
            _animator.transform.SetParent(_sized, false);
            var solid = GetComponent<CapsuleCollider>();
            solid.radius = _config.BodyRadius;
            solid.height = _config.BodyHeight;
            solid.center = Vector3.up * (_config.BodyHeight * 0.5f);
            _trail.widthMultiplier *= size;
            foreach (GameObject half in _wardHalves)
            {
                half.transform.localScale *= size;
            }
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            foreach (WaterRing ring in _rings)
            {
                ring.Destroy();
            }
        }

        public void Begin()
        {
            _resolve = new Health(BossNumbers.Health(_config.MaxResolve, _config.PartnerResolve, _joinManager.Players.Count));
            float left = _progress.Start;
            _resolve.Set(_resolve.Max * left);
            _brain.ResolveLeft = left;
            _brain.Chain.Set();
            _brain.Begin();
            _bar.Show(_resolve.Fraction);
        }

        /// <summary>Whether somebody is near enough for her to go in. Only before the duel.</summary>
        public void Heed(bool somebodyNear) => _brain.Heed(somebodyNear);

        /// <summary>She was beaten long ago, and has gone.</summary>
        public void BeGone()
        {
            _brain.Disarm();
            gameObject.SetActive(false);
        }

        /// <summary>After a wipe: her resolve is whole and she is behind her door again.</summary>
        public void ResetFight()
        {
            _brain.Reset(within: true);
            _waves.Clear();
            _progress.Lost(_resolve.Fraction);
            _resolve.Restore();
            _reelOnHit.Clear();
            _strain.Clear();
            _sinceBlock = float.MaxValue;
            _jolt = 0f;
            _reaps.Reset();
            _comes.Reset();
            _bar.Hide();
            Present(0f);
        }

        /// <param name="bells">As much as so many of two bells feed the ward, however many there are.</param>
        /// <param name="left">This half of it is still there, and <paramref name="right"/> the other one.</param>
        /// <param name="cracked">It flickers.</param>
        public void Feed(float bells, bool left, bool right, bool cracked)
        {
            _feeding = bells;
            _fed[0] = left;
            _fed[1] = right;
            _cracked = cracked;
        }

        /// <summary>All struck together: the east half of it breaks away.</summary>
        public void CrackWard()
        {
            SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 1f, pitchJitter: 0f, cooldown: 0.06f, worldPos: transform.position, duckAmbience: true);
            ShardBurst.Spawn(_debrisMaterial, Chest + Vector3.right * (0.9f * _config.Size), Vector3.right + Vector3.up * 0.5f, Gold, Color.white, 26, 7f, 0.24f);
            CameraShake.Add(0.45f);
        }

        /// <summary>The bells are beaten. True if that broke her ward; the water already on its way rolls on.</summary>
        public bool SilenceBells()
        {
            if (!_brain.SilenceBells())
            {
                return false;
            }

            SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.95f, pitchJitter: 0f, cooldown: 0.06f, worldPos: transform.position, duckAmbience: true);
            ShardBurst.Spawn(_debrisMaterial, Chest, Vector3.up, Gold, Color.white, 34, 8f, 0.24f);
            CameraShake.Add(0.7f);
            return true;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.Dueling)
            {
                return false;
            }

            if (IsWarded)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                Vector3 cage = Chest - hit.Direction * (0.9f * _config.Size);
                ShardBurst.Spawn(_debrisMaterial, cage, -hit.Direction, Pale, Color.white, 6, 4f, 0.12f);
                _zones.Ring(cage, hit.Direction);
                return false;
            }

            GuardedBlow met = GuardedBlow.Through;
            if (MoveLedger.TryName(hit, out GuardMove move))
            {
                met = _brain.Meet(hit.AttackerIndex, move, hit.Kind != AttackKind.Light || hit.StepIndex <= 0, new Vector2(hit.Direction.x, hit.Direction.z), hit.IsEcho);
            }

            bool caught = met == GuardedBlow.Caught;
            float damage = caught ? hit.Damage * _config.CaughtShare : hit.Damage;
            float taken = BossNumbers.Taken(damage);
            float beforeResolve = _resolve.Current;

            // At the mark of the next stage it stops: first comes her ward.
            float room = Mathf.Max(0f, beforeResolve - _resolve.Max * _brain.LeastLeft);
            bool disarmed = _resolve.Damage(Mathf.Min(taken, room));
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeResolve - _resolve.Current, disarmed, boss: true);
            _brain.ResolveLeft = _resolve.Fraction;
            _brain.Hurt(damage, hit.AttackerIndex);
            _strain.Strike(hit);
            if (caught)
            {
                Catch(hit);
            }
            else
            {
                SwordSounds.Hit(hit, transform.position);
                _reelOnHit.Hit(hit.HitStop);
            }

            if (met == GuardedBlow.Opened)
            {
                BossSounds.Do(lib => lib.LordStagger, transform.position, 1f);
                ShardBurst.Spawn(_debrisMaterial, Chest, -hit.Direction + Vector3.up * 0.5f, Pearl, Color.white, 22, 6.5f, 0.2f);
                CameraShake.Add(0.4f);
            }

            if (room > 0f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * (2.4f * _config.Size), Mathf.RoundToInt(taken).ToString(), caught ? Pale : hit.DisplayColor);
            }

            _bar.Show(_resolve.Fraction);
            if (_resolve.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                _brain.Disarm();
                _strain.Clear();
                _bar.Hide();
                CameraShake.Add(0.5f);
            }

            return false;
        }

        /// <summary>The shaft is in its way: it rings, and sparks fly where the blade meets it.</summary>
        void Catch(in HitInfo hit)
        {
            _sinceBlock = 0f;
            Vector3 at = Chest - hit.Direction * (0.8f * _config.Size);
            SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: transform.position);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.4f, Gold, Color.white, 9, 5f, 0.1f);
            _zones.Ring(at, hit.Direction);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float dt = BossNumbers.Clock(_reelOnHit.Tick(Time.deltaTime), _brain.Tell);
            LordPhase phase = _brain.Phase;
            _phaseBefore = _brain.PhaseTime;
            int waves = _brain.Waves;
            _brain.Together = Difficulty.Together(_targets.FindAll(target => target.Alive).Count);
            _sinceBlock += dt;
            if (_strain.IsDue && _brain.StrainOpens())
            {
                _strain.Spend();
            }

            foreach (int id in _brain.Tick(dt, _targets))
            {
                Strike(players[id]);
            }

            _reaps.Tick(_brain.TimeToReap(_targets), dt);
            _comes.Tick(_brain.TimeToHeavy(_targets), dt);
            _jolt = Mathf.MoveTowards(_jolt, 0f, dt * JoltFades);

            if (IsWarded)
            {
                // Each bell that feeds the ward gives her a little back.
                _brain.ResolveLeft = _brain.Regain(_feeding, dt);
                _resolve.Set(_resolve.Max * _brain.ResolveLeft);
                _bar.Show(_resolve.Fraction);
            }

            foreach (int id in _waves.Tick(dt, _targets))
            {
                if (!IsDisarmed)
                {
                    Drench(players[id]);
                }
            }

            if (_brain.Waves > waves)
            {
                _waves.Send(_brain.WaveFrom, 0.7f);
                ShardBurst.Spawn(_debrisMaterial, Ground(_brain.WaveFrom) + (IsWarded ? transform.forward * 0.6f : Vector3.zero) + Vector3.up * 0.15f, Vector3.up, Spray, Color.white, 18, 5.5f, 0.2f);
                CameraShake.Add(0.3f);
            }

            Present(dt);
            KeepClear(players);
            Stir(phase);
        }

        // ---- Blows ------------------------------------------------------------------------------------------------

        void Strike(PlayerController player)
        {
            if (_brain.Phase == LordPhase.Open)
            {
                return; // the partner's parry, this very moment, has thrown her open
            }

            HitsDealt++;
            LordMove move = _brain.Move;
            Vector3 ahead = Ahead;
            float damage = BossNumbers.Dealt(move.Damage);
            Vector3 from = Ground(_brain.Phase == LordPhase.Leap ? _brain.LeapMark : _brain.Position);
            if (_brain.Phase == LordPhase.Lunge || Butting)
            {
                player.ReceiveHit(new IncomingHit(damage, _brain.Phase == LordPhase.Heel ? -ahead : ahead, move.Knockback, parryable: true, parried: Parried, from: from));
                return;
            }

            Vector3 away = player.transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : ahead;
            Vector3 along = Vector3.Cross(away, Vector3.up); // the way the first sweep turns, seen from here
            Vector3 push = _brain.Phase == LordPhase.Reap ? away + along : _brain.Phase == LordPhase.ReapBack ? away - along
                : _brain.Dashing ? ahead + away * 0.6f : away;
            player.ReceiveHit(new IncomingHit(damage, push.normalized, move.Knockback, parryable: !GuardLordBrain.IsTooHeavy(_brain.Phase), parried: Parried, throws: true, from: from));
        }

        /// <summary>A blade held: either it throws her open, or it only stops the hook, which jars her arms, and she goes on.</summary>
        void Parried()
        {
            Vector3 at = Butting ? ButtOfShaft : _hook.position;
            if (_brain.Parried())
            {
                return;
            }

            _jolt = 1f;
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, Gold, Color.white, 7, 4.5f, 0.13f);
        }

        void Drench(PlayerController player)
        {
            HitsDealt++;
            Vector3 away = player.transform.position - Ground(_brain.WaveFrom);
            away.y = 0f;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.WaveDamage), away.sqrMagnitude > 0.01f ? away.normalized : Ahead, _config.WaveKnockback, throws: true, from: Ground(_brain.WaveFrom)));
        }

        /// <summary>Nobody stands inside her; she passes through whoever she dashes past or leaps over.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Height > 0.3f || _brain.Hidden || _brain.Phase == LordPhase.Entrance || _brain.Dashing && _brain.Striking)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y - _floor > _config.BodyHeight)
                {
                    continue;
                }

                Vector3 out_ = player.transform.position - transform.position;
                out_.y = 0f;
                float inside = _config.BodyRadius + player.BodyRadius - out_.magnitude;
                if (inside > 0f)
                {
                    Vector3 way = out_.sqrMagnitude > 0.0004f ? out_.normalized : Ahead;
                    player.Shove(way * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- Dust -------------------------------------------------------------------------------------------------

        /// <summary>The same drawn breath of steel for all she does, higher the sooner the blow comes.</summary>
        void Warn(LordPhase move)
        {
            float pitch = move switch
            {
                LordPhase.Reap => 1f,
                LordPhase.ReapBack => 1.12f,
                LordPhase.Lunge => 1.2f,
                LordPhase.Dash => 0.9f,
                LordPhase.DashBack => 1.05f,
                LordPhase.Leap => 0.8f,
                LordPhase.Heel => 1.32f,
                LordPhase.Butt => 1.26f,
                _ => 0f,
            };
            if (pitch > 0f)
            {
                BossSounds.Warn(lib => lib.LordTell, transform.position, 1f, pitch);
            }
        }

        /// <summary>The dust each move throws: small under her feet while she winds up, big as it lands, as far as it reaches.</summary>
        void Stir(LordPhase before)
        {
            bool began = _brain.Phase != before;
            float t = _brain.PhaseTime;
            float was = began ? 0f : _phaseBefore;
            bool Passed(float at) => was < at && t >= at;
            bool puff = Every(0.045f);
            Vector3 feet = Ground(_brain.Position);
            Vector3 ahead = Ahead;
            Vector3 tip = _hook.position;
            bool low = tip.y - _floor < 0.45f * _config.Size;
            tip.y = _floor + 0.08f;
            LordMove move = _brain.Move;
            if (began)
            {
                Warn(_brain.Phase);
            }

            switch (_brain.Phase)
            {
                case LordPhase.Entrance:
                    if (Passed(_config.EntranceWait))
                    {
                        SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position);
                        CameraShake.Add(0.6f);
                    }

                    if (t > _config.EntranceWait && t < _config.EntranceWait + _config.EntranceRun)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            _dust.Throw(feet + Right * (Random.Range(-0.7f, 0.7f) * _config.Size), feet - ahead * Random.Range(0.4f, 1.4f) + Vector3.up * Random.Range(0.1f, 0.4f), 0.42f, 0.8f);
                        }
                    }

                    if (Passed(_config.EntranceWait + _config.EntranceRun))
                    {
                        _dust.Ring(feet, 1.6f, 22, 0.42f);
                    }

                    break;

                case LordPhase.Waiting when TriesBell && _brain.Stood - Time.deltaTime < _config.WaveFirst:
                    _dust.Scuff(tip, 0.25f, 5, 0.26f);
                    break;

                case LordPhase.Stalk when began && before == LordPhase.Hop:
                    _dust.Scuff(feet, 0.5f, 5, 0.3f);
                    break;

                case LordPhase.Reap:
                case LordPhase.ReapBack:
                    if (t < move.HitFrom)
                    {
                        // The hook grinds on the stones while she winds up.
                        if (puff && low && t > 0.2f)
                        {
                            _dust.Scuff(tip, 0.18f, 1, 0.3f);
                        }
                    }
                    else if (t <= move.HitTo + 0.05f)
                    {
                        // A wall of dust along the way the hook goes, out to its reach.
                        float angle = _brain.HookAngle(t);
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 way = Quaternion.AngleAxis(angle + Random.Range(-9f, 9f), Vector3.up) * ahead;
                            _dust.Throw(feet + way * (1.7f * _config.Size), feet + way * (_config.ReapReach * Random.Range(0.86f, 1f)) + Vector3.up * Random.Range(0.1f, 0.45f), 0.5f, 0.75f);
                        }
                    }

                    if (Passed(move.HitFrom))
                    {
                        SoundPlayer.PlayCue(lib => lib.HookLow, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                        CameraShake.Add(0.15f);
                    }

                    break;

                case LordPhase.Lunge:
                    if (Passed(0.3f))
                    {
                        _dust.Line(feet - ahead * 0.2f, feet - ahead * 0.9f, 0.15f, 4, 0.26f); // the rear foot digs in
                    }

                    if (Passed(move.HitFrom + 0.03f))
                    {
                        SoundPlayer.PlayCue(lib => lib.HookThrust, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                        _dust.Line(feet + ahead * 0.6f, feet + ahead * _config.LungeReach, _config.LungeHalfWidth, 16, 0.4f);
                        CameraShake.Add(0.25f);
                    }

                    break;

                case LordPhase.Heel:
                case LordPhase.Butt:
                    if (Passed(move.HitFrom))
                    {
                        Vector3 way = _brain.Phase == LordPhase.Heel ? -ahead : ahead;
                        SoundPlayer.PlayCue(lib => lib.HookThrust, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                        _dust.Line(feet + way * 0.6f, feet + way * (_brain.Phase == LordPhase.Heel ? _config.HeelReach : _config.ButtReach), 0.3f, 9, 0.32f);
                        CameraShake.Add(0.15f);
                    }

                    break;

                case LordPhase.Dash:
                case LordPhase.DashBack:
                    if (t < move.MoveFrom)
                    {
                        if (puff && t > 0.25f)
                        {
                            _dust.Throw(feet, feet - ahead * Random.Range(0.8f, 1.6f) + Right * Random.Range(-0.4f, 0.4f) + Vector3.up * 0.15f, 0.3f, 0.5f);
                        }
                    }
                    else if (t <= move.MoveTo)
                    {
                        // As wide as she and the hook reach.
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 at = feet + Right * Mathf.Lerp(-_config.DashLeft, _config.DashRight, (i + Random.value) / 4f);
                            _dust.Throw(at, at - ahead * Random.Range(0.1f, 0.6f) + Vector3.up * Random.Range(0.1f, 0.4f), 0.42f, 0.8f);
                        }
                    }

                    if (Passed(move.MoveFrom))
                    {
                        SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                        CameraShake.Add(0.25f);
                    }

                    break;

                case LordPhase.Open when began:
                    // By a parry, or worn down by echoes. A guard that swords have broken is heard where they meet it.
                    BossSounds.Do(lib => lib.LordStagger, feet, 1f);
                    break;

                case LordPhase.Ward when began:
                    SoundPlayer.PlayCue(lib => lib.WardRise, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                    break;

                case LordPhase.Leap:
                    Vector3 mark = Ground(_brain.LeapMark);
                    if (Passed(move.MoveFrom))
                    {
                        _dust.Ring(feet, 1f, 14, 0.3f);
                    }

                    if (Passed(move.HitFrom))
                    {
                        BossSounds.Do(lib => lib.LordLand, mark, 1f);
                        _dust.Ring(mark, _config.LeapRadius, 44, 0.62f);
                        ShardBurst.Spawn(_debrisMaterial, mark + Vector3.up * 0.12f, Vector3.up, Stone, Color.white, 14, 5f, 0.18f);
                        CameraShake.Add(0.6f);
                    }

                    break;

                case LordPhase.Hop when began:
                    _dust.Scuff(feet, 0.4f, 6, 0.3f);
                    break;
            }
        }

        bool Every(float seconds)
        {
            _dustClock += Time.deltaTime;
            if (_dustClock < seconds)
            {
                return false;
            }

            _dustClock = 0f;
            return true;
        }

        // ---- Looks ------------------------------------------------------------------------------------------------

        Vector3 Ahead => new Vector3(_brain.Facing.x, 0f, _brain.Facing.y);
        Vector3 Right => new Vector3(_brain.Facing.y, 0f, -_brain.Facing.x);
        Vector3 Chest => transform.position + Vector3.up * (1.2f * _config.Size);

        /// <summary>The other end of the shaft, seen from the hook.</summary>
        Vector3 ButtOfShaft => _hook.parent.position + (_hook.parent.position - _hook.position).normalized * (ButtEnd * _config.Size);
        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Present(float dt)
        {
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, Quaternion.LookRotation(Ahead));
            Pose(dt);
            float jolt = _jolt * _jolt * (_brain.Phase == LordPhase.Heel ? -1f : 1f);
            _sized.localPosition = Vector3.back * (0.14f * jolt);
            _sized.localRotation = Quaternion.Euler(-9f * jolt, 0f, 0f);
            if (_brain.Hidden != _hidden)
            {
                _hidden = _brain.Hidden;
                _looks.ForEach(look => look.enabled = !_hidden);
                System.Array.ForEach(_bodies, body => body.enabled = !_hidden);
            }

            // A cracked ward gutters like a lamp.
            bool gutters = _cracked && Mathf.PerlinNoise(Time.time * 9f, 0.5f) < 0.42f;
            _trail.emitting = _brain.Striking && !Butting;
            for (int i = 0; i < _wardHalves.Length; i++)
            {
                _wardHalves[i].SetActive(IsWarded && _fed[i] && !gutters && _brain.PhaseTime > 0.25f);
            }

            Vector3 fist = _hook.parent.position;
            ParryCue.Show(_glint, Butting ? ButtOfShaft : _hook.position, BossNumbers.RealTime(Mathf.Max(_brain.TimeToParry, _reaps.Left), _brain.Tell), _config.ParryCueTime, fist);
            ParryCue.ShowHeavy(_heavySign, _hook.position, BossNumbers.RealTime(_comes.Left, _brain.Tell));
            while (_rings.Count < _waves.Count)
            {
                _rings.Add(new WaterRing(transform.parent, _waterMaterial, _foamMaterial, _court, _floor, _config.WaveHeight * CrestOver, round: _isGuest, spill: _isGuest ? 0f : EdgeDrop));
            }

            for (int i = 0; i < _rings.Count; i++)
            {
                if (i < _waves.Count)
                {
                    _rings[i].Show(_waves.Centre(i), _waves.Radius(i), _waves.Strength(i));
                    Splash(_rings[i], _waves.Centre(i), _waves.Radius(i), dt);
                }
                else
                {
                    _rings[i].Hide();
                }
            }
        }

        /// <summary>Spray where a ring goes over the edge of the court just now.</summary>
        void Splash(WaterRing ring, Vector2 centre, float radius, float dt)
        {
            for (int i = 0; i < SprayPlaces; i++)
            {
                float angle = i * Mathf.PI * 2f / SprayPlaces;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float edge = ring.Edge(centre, way);
                if (radius >= edge && radius - _config.WaveSpeed * dt < edge)
                {
                    ShardBurst.Spawn(_debrisMaterial, Ground(centre + way * edge) + Vector3.up * 0.3f, new Vector3(way.x, 1.4f, way.y).normalized, Spray, Color.white, 5, 3.6f, 0.16f);
                }
            }
        }

        /// <summary>She strikes with the butt of the shaft, not with the hook.</summary>
        bool Butting => _brain.Phase == LordPhase.Heel || _brain.Phase == LordPhase.Butt;

        void Pose(float dt)
        {
            float t = _brain.TakeTime;
            if (_sinceBlock < _block.length && (_brain.OnGuard || _brain.Recovering))
            {
                _poser.Pose(_block, _sinceBlock, 0.04f, dt);
                return;
            }

            switch (_brain.Phase)
            {
                case LordPhase.Waiting when _brain.Station >= 0 && _brain.Station < _tries.Length && _tries[_brain.Station]:
                    _poser.Pose(_call, Mathf.Min(_brain.Stood, _call.length), 0.25f, dt);
                    break;
                case LordPhase.Within:
                    _poser.Pose(_guard, t % _guard.length, Fade, dt);
                    break;
                case LordPhase.Entrance:
                    // Coiled behind the door, out as it bursts, and up again.
                    float run = _config.Dash.MoveTo - _config.Dash.MoveFrom;
                    float at = t - _config.EntranceWait;
                    _poser.Pose(_dash, at < 0f ? Mathf.Max(0f, _config.Dash.MoveFrom + at) : at < _config.EntranceRun
                        ? _config.Dash.MoveFrom + run * at / _config.EntranceRun : _config.Dash.MoveTo + at - _config.EntranceRun, Fade, dt);
                    break;
                case LordPhase.Waiting:
                case LordPhase.Leaving:
                case LordPhase.Stalk:
                    Walk(dt);
                    break;
                case LordPhase.Lunge:
                    // Held back it stays at the coil, trembling a little, and then goes off as always.
                    float held = Mathf.Clamp(t - HoldAt, 0f, _brain.Hold);
                    _poser.Pose(_lunge, t - held + (held > 0f && held < _brain.Hold ? 0.012f * Mathf.Sin(t * 60f) : 0f), Fade, dt);
                    break;
                case LordPhase.Heel:
                    _poser.Pose(_heel, t, 0.08f, dt);
                    break;
                case LordPhase.Butt:
                    _poser.Pose(_butt, t, 0.08f, dt);
                    break;
                case LordPhase.Reap:
                    _poser.Pose(_reap, t, Fade, dt);
                    break;
                case LordPhase.ReapBack:
                    _poser.Pose(_reapBack, t, 0.08f, dt);
                    break;
                case LordPhase.Dash:
                    _poser.Pose(_dash, t, Fade, dt);
                    break;
                case LordPhase.DashBack:
                    // The same take: wound back to the coil as she turns, then on from there.
                    float coiled = _config.Dash.MoveFrom - CoilFrom;
                    float ended = _config.Dash.HitTo + _config.DashBackAfter;
                    float from = _config.DashBack.MoveFrom - CoilFrom;
                    _poser.Pose(_dash, t < from ? Mathf.SmoothStep(ended, coiled, t / from) : coiled + t - from, Fade, dt);
                    break;
                case LordPhase.Leap:
                    _poser.Pose(_leap, t, Fade, dt);
                    break;
                case LordPhase.Hop:
                    _poser.Pose(_hop, t, 0.06f, dt);
                    break;
                case LordPhase.Ward:
                    float loop = _call.length - _config.CallLoop;
                    // From the first ring on her blows keep time with the water, however fast it comes.
                    _poser.Pose(_call, _brain.WavesThisWard == 0 ? Mathf.Min(t, _call.length)
                        : _config.CallLoop + Mathf.Repeat(_config.WaveFirst - _config.CallLoop + _brain.WaveBeat * loop, loop), Fade, dt);
                    break;
                case LordPhase.Open:
                    _poser.Pose(_reel, CustomsMachine.HeldTime(t, _brain.OpenLength, _config.ReelTime, _reel.length - _config.RecoverTime, _reel.length), 0.08f, dt);
                    break;
                case LordPhase.Disarmed:
                    _poser.Pose(_disarm, t, Fade, dt);
                    break;
            }
        }

        /// <summary>Forward, back or sideways, the feet keeping pace with the ground.</summary>
        void Walk(float dt)
        {
            // Within a row there is only a beat before the next take begins.
            float fade = _brain.Chain.IsRunning ? Fade : 0.2f;
            Vector2 walking = _brain.Walking;
            bool sideways = Mathf.Abs(walking.x) > Mathf.Abs(walking.y);
            if (walking.sqrMagnitude < 0.01f)
            {
                _poser.Pose(_guard, _brain.PhaseTime % _guard.length, fade, dt);
                return;
            }

            // The side take steps to her left.
            _stride += (sideways ? -walking.x / SidePace : walking.y / WalkPace) * dt / _config.Size;
            AnimationClip clip = sideways ? _sideStep : _walk;
            _poser.Pose(clip, Mathf.Repeat(_stride, clip.length), fade, dt);
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        static readonly Color Pearl = new Color(0.72f, 0.58f, 1f);
        BossHitZones _zones;
        BossHitZones.Zone _heart, _wards;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Pearl);
            _zones.AlsoRings(_wardHalves);
            _heart = _zones.Weak("heart", "Torso", new Vector3(0f, 0.32f, 0.05f) * _config.Size, 0.8f * _config.Size);
            _wards = _zones.Plate("wards", "Torso", new Vector3(0f, 0.4f, 0.4f) * _config.Size);
        }

        void LateUpdate()
        {
            bool there = _brain.Dueling;
            _heart.Kind = there && !IsWarded ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _heart.Wide = there && _brain.Phase == LordPhase.Open;
            _wards.Kind = there && IsWarded ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_resolve.Fraction, _joinManager.Players);
        }
    }
}
