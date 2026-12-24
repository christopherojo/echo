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
    /// normal defence. Nothing is drawn on the ground to show where she will strike (D49): the hook drags and throws dust
    /// where it goes, dust is pushed aside where she comes down, and the ward's rings are water. At the end she is disarmed
    /// and stays standing.
    /// </summary>
    public sealed class GuardLord : MonoBehaviour, IHittable
    {
        [SerializeField] GuardLordConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Where her feet may be: x min, z min, width, depth.")]
        [SerializeField] Rect _ground;

        [Tooltip("Inside its walls: rings of water end here.")]
        [SerializeField] Rect _court;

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

        // Speeds at which the feet of the two walking takes keep pace (m/s), from Art/Blender/Claude/GuardLord/build.py.
        const float WalkPace = 2.4f;
        const float SidePace = 1.47f;
        const float Fade = 0.14f;

        // A ring of water is drawn a little higher than it reaches, as its crest is thin.
        const float CrestOver = 1.15f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Sand = new Color(0.93f, 0.86f, 0.74f);
        static readonly Color SandShade = new Color(0.70f, 0.60f, 0.50f);
        static readonly Color Stone = new Color(0.74f, 0.66f, 0.58f);
        static readonly Color Spray = new Color(0.82f, 0.95f, 0.98f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<WaterRing> _rings = new List<WaterRing>();
        readonly bool[] _fed = { true, true };
        GuardLordBrain _brain;
        RingWaves _waves;
        Health _resolve;
        ClipPoser _poser;
        StarFlash _glint;
        DustCloud _dust;
        HitReel _reelOnHit;
        float _floor;
        float _stride;
        float _dustClock;
        float _phaseBefore;

        public GuardLordBrain Brain => _brain;
        public RingWaves Waves => _waves;

        /// <summary>What is left of her resolve. Nothing means disarmed, not dead.</summary>
        public Health Resolve => _resolve;
        public GuardLordConfig Config => _config;
        public StarFlash Glint => _glint;
        public DustCloud Dust => _dust;
        public Transform Hook => _hook;
        public bool IsDisarmed => _brain.Phase == LordPhase.Disarmed;
        public bool IsWarded => _brain.Phase == LordPhase.Ward;

        /// <summary>Players her hook or her water has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new GuardLordBrain(_config, _ground, transform.position, transform.forward);
            _waves = new RingWaves(_config.WaveSpeed, _config.WaveHalfWidth, _config.WaveHeight, _config.WaveReach, _floor);
            _resolve = new Health(_config.MaxResolve);
            _poser = new ClipPoser(_animator, "Guard-lord");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Sand, SandShade);
            _reelOnHit = new HitReel(_animator.gameObject);
            PrepareZones();
            _bar.Hide();
            Present(0f);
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
            _resolve = new Health(_config.MaxResolve + _config.PartnerResolve * Mathf.Max(0, _joinManager.Players.Count - 1));
            _brain.Begin();
            _bar.Show(_resolve.Fraction);
        }

        /// <summary>After a wipe: her resolve is whole and she waits again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _waves.Clear();
            _resolve.Restore();
            _reelOnHit.Clear();
            _bar.Hide();
            Present(0f);
        }

        /// <summary>Which bells still feed the ward: left, right. The half of a silent one is gone.</summary>
        public void Feed(bool left, bool right)
        {
            _fed[0] = left;
            _fed[1] = right;
        }

        /// <summary>Both bells are silent. True if that broke her ward.</summary>
        public bool SilenceBells()
        {
            if (!_brain.SilenceBells())
            {
                return false;
            }

            _waves.Clear();
            SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.95f, pitchJitter: 0f, cooldown: 0.06f, worldPos: transform.position, duckAmbience: true);
            FloatingText.Spawn(transform.position + Vector3.up * 2.6f, "OPEN!", Gold);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.1f, Vector3.up, Gold, Color.white, 34, 8f, 0.24f);
            CameraShake.Add(0.7f);
            return true;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == LordPhase.Waiting || IsDisarmed)
            {
                return false;
            }

            if (IsWarded)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "warded", new Color(0.8f, 0.8f, 0.8f));
                _zones.Ring(transform.position + Vector3.up * 1.2f - hit.Direction * 0.9f, hit.Direction);
                return false;
            }

            float beforeResolve = _resolve.Current;
            bool disarmed = _resolve.Damage(hit.Damage);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeResolve - _resolve.Current, disarmed);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: transform.position);
            _brain.ResolveLeft = _resolve.Fraction;
            _brain.Hurt(hit.Damage);
            _reelOnHit.Hit(hit.HitStop);
            FloatingText.Spawn(transform.position + Vector3.up * 2.4f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _bar.Show(_resolve.Fraction);
            if (_resolve.IsDead)
            {
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                _brain.Disarm();
                _waves.Clear();
                _bar.Hide();
                CameraShake.Add(0.5f);
            }

            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float dt = _reelOnHit.Tick(Time.deltaTime);
            LordPhase phase = _brain.Phase;
            _phaseBefore = _brain.PhaseTime;
            int waves = _brain.Waves;
            foreach (int id in _brain.Tick(dt, _targets))
            {
                Strike(players[id]);
            }

            foreach (int id in _waves.Tick(dt, _targets))
            {
                Drench(players[id]);
            }

            if (_brain.Waves > waves)
            {
                _waves.Send(_brain.Position, 0.7f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + transform.forward * 0.6f + Vector3.up * 0.15f, Vector3.up, Spray, Color.white, 18, 5.5f, 0.2f);
                CameraShake.Add(0.3f);
            }

            Present(dt);
            KeepClear(players);
            Stir(phase);
        }

        // ---- Blows ------------------------------------------------------------------------------------------------

        void Strike(PlayerController player)
        {
            HitsDealt++;
            LordMove move = _brain.Move;
            Vector3 ahead = Ahead;
            if (_brain.Phase == LordPhase.Lunge)
            {
                player.ReceiveHit(new IncomingHit(move.Damage, ahead, move.Knockback, parryable: true, parried: _brain.Parried));
                return;
            }

            Vector3 away = player.transform.position - Ground(_brain.Position);
            if (_brain.Phase == LordPhase.Leap)
            {
                away = player.transform.position - Ground(_brain.LeapMark);
            }

            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : ahead;
            Vector3 along = Vector3.Cross(away, Vector3.up); // the way the first sweep turns, seen from here
            Vector3 push = _brain.Phase == LordPhase.Reap ? away + along : _brain.Phase == LordPhase.ReapBack ? away - along
                : _brain.Phase == LordPhase.Dash ? ahead + away * 0.6f : away;
            player.ReceiveHit(new IncomingHit(move.Damage, push.normalized, move.Knockback, throws: true));
        }

        void Drench(PlayerController player)
        {
            HitsDealt++;
            Vector3 away = player.transform.position - Ground(_brain.Position);
            away.y = 0f;
            player.ReceiveHit(new IncomingHit(_config.WaveDamage, away.sqrMagnitude > 0.01f ? away.normalized : Ahead, _config.WaveKnockback, throws: true));
        }

        /// <summary>Nobody stands inside her; she passes through whoever she dashes past or leaps over.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Height > 0.3f || _brain.Phase == LordPhase.Dash && _brain.Striking)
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

        /// <summary>The dust each move throws, before it lands (small, where it is going) and as it lands (big, as far as it reaches).</summary>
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
            bool low = tip.y - _floor < 0.45f;
            tip.y = _floor + 0.08f;
            LordMove move = _brain.Move;
            switch (_brain.Phase)
            {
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
                            _dust.Throw(feet + way * 1.7f, feet + way * (_config.ReapReach * Random.Range(0.86f, 1f)) + Vector3.up * Random.Range(0.1f, 0.45f), 0.5f, 0.75f);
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

                case LordPhase.Dash:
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

                case LordPhase.Ward when began:
                    SoundPlayer.PlayCue(lib => lib.WardRise, volume: 0.9f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                    break;

                case LordPhase.Leap:
                    Vector3 mark = Ground(_brain.LeapMark);
                    if (Passed(move.MoveFrom))
                    {
                        _dust.Ring(feet, 1f, 14, 0.3f);
                    }

                    // The air she brings down with her pushes the dust aside before she lands.
                    if (t > move.Lock && t < move.HitFrom)
                    {
                        _dust.Gust(mark, _config.LeapRadius, Mathf.InverseLerp(move.Lock, move.HitFrom, t), Time.deltaTime);
                    }

                    if (Passed(move.HitFrom))
                    {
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
        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Present(float dt)
        {
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, Quaternion.LookRotation(Ahead));
            Pose(dt);
            _trail.emitting = _brain.Striking;
            for (int i = 0; i < _wardHalves.Length; i++)
            {
                _wardHalves[i].SetActive(IsWarded && _fed[i] && _brain.PhaseTime > 0.25f);
            }

            ParryCue.Show(_glint, _hook.position, _brain.TimeToLunge, _config.ParryCueTime);
            while (_rings.Count < _waves.Count)
            {
                _rings.Add(new WaterRing(transform.parent, _waterMaterial, _foamMaterial, _court, _floor, _config.WaveHeight * CrestOver));
            }

            for (int i = 0; i < _rings.Count; i++)
            {
                if (i < _waves.Count)
                {
                    _rings[i].Show(_waves.Centre(i), _waves.Radius(i), _waves.Strength(i));
                }
                else
                {
                    _rings[i].Hide();
                }
            }
        }

        void Pose(float dt)
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case LordPhase.Waiting:
                    _poser.Pose(_guard, Time.time % _guard.length, Fade, dt);
                    break;
                case LordPhase.Stalk:
                    Walk(dt);
                    break;
                case LordPhase.Lunge:
                    _poser.Pose(_lunge, t, Fade, dt);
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
                case LordPhase.Leap:
                    _poser.Pose(_leap, t, Fade, dt);
                    break;
                case LordPhase.Hop:
                    _poser.Pose(_hop, t, 0.06f, dt);
                    break;
                case LordPhase.Ward:
                    float loop = _call.length - _config.CallLoop;
                    _poser.Pose(_call, t < _call.length ? t : _config.CallLoop + (t - _config.CallLoop) % loop, Fade, dt);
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
            Vector2 walking = _brain.Walking;
            bool sideways = Mathf.Abs(walking.x) > Mathf.Abs(walking.y);
            if (walking.sqrMagnitude < 0.01f)
            {
                _poser.Pose(_guard, _brain.PhaseTime % _guard.length, 0.2f, dt);
                return;
            }

            // The side take steps to her left.
            _stride += (sideways ? -walking.x / SidePace : walking.y / WalkPace) * dt;
            AnimationClip clip = sideways ? _sideStep : _walk;
            _poser.Pose(clip, Mathf.Repeat(_stride, clip.length), 0.2f, dt);
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        static readonly Color Pearl = new Color(0.72f, 0.58f, 1f);
        BossHitZones _zones;
        BossHitZones.Zone _heart, _wards;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Pearl);
            _zones.AlsoRings(_wardHalves);
            _heart = _zones.Weak("heart", "Torso", new Vector3(0f, 0.32f, 0.05f), 0.8f);
            _wards = _zones.Plate("wards", "Torso", new Vector3(0f, 0.4f, 0.4f));
        }

        void LateUpdate()
        {
            bool there = _brain.Phase != LordPhase.Waiting && !IsDisarmed;
            _heart.Kind = there && !IsWarded ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _heart.Wide = there && _brain.Phase == LordPhase.Open;
            _wards.Kind = there && IsWarded ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_resolve.Fraction, _joinManager.Players);
        }
    }
}
