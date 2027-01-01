using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Bosses
{
    /// <summary>
    /// The Cablewright in the scene: runs the <see cref="CablewrightBrain"/>, moves and poses its body, draws the line between its
    /// wheel and the pins, and hits through the players' normal defence. Nothing is drawn on the ground to show where it will strike:
    /// the body, the line and the pins are there to be seen.
    /// </summary>
    public sealed partial class Cablewright : MonoBehaviour, IHittable, IBossNotice
    {
        [SerializeField] CablewrightConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Of its round ground, on the floor.")]
        [SerializeField] Vector3 _middle;
        [Min(1f)] [SerializeField] float _radius = 16f;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("The cable while it is wound in.")]
        [SerializeField] Renderer _coil;

        [Tooltip("The light in the hub of its wheel and on its breast.")]
        [SerializeField] Renderer _hub;

        [Tooltip("How far out the cable lies on the wheel (m).")]
        [Min(0f)] [SerializeField] float _rim = 0.665f;
        [SerializeField] WrightPinBody[] _pins = new WrightPinBody[0];

        [Header("What it stirs up")]
        [SerializeField] Material _cableMaterial;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] BossBar _bar;

        // Speeds at which the feet of its walking takes keep pace (m/s), from build.py times the model's scale.
        const float WalkPace = 2.92f, TautPace = 2.66f, SidePace = 1.9f, RunPace = 10f;
        const float Fade = 0.14f;

        // In its entrance it lets go of the bridge here, and pulls the pin out of the ground here (s).
        const float LayDown = 1.9f, TakeUp = 2.33f;

        /// <summary>Its clasp of the crown rises this long after nothing is left of it (s): first the bridge settles.</summary>
        const float CrownAfter = 1.2f;
        const int CrownPart = 11;

        // The line on the ground while it mows: as high as a knee (m).
        const float KneeHigh = 0.42f;
        const float CableThick = 0.06f;

        /// <summary>The red sign hangs this far over the line, clear of the floor (m).</summary>
        const float SignOverLine = 0.9f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f), Pale = new Color(0.8f, 0.8f, 0.8f);
        static readonly Color Bronze = new Color(0.86f, 0.62f, 0.30f), Verdigris = new Color(0.34f, 0.62f, 0.55f);
        static readonly Color Dust = new Color(0.86f, 0.80f, 0.74f), DustShade = new Color(0.56f, 0.50f, 0.52f);
        static readonly Color Lamp = new Color(1f, 0.86f, 0.55f);

        readonly List<BossTarget> _seen = new List<BossTarget>(), _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _take = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, Transform> _bone = new Dictionary<string, Transform>();
        readonly List<Vector3> _line = new List<Vector3>();
        readonly List<Vector3>[] _lay = { new List<Vector3>(), new List<Vector3>() };
        readonly WrightCable[] _cables = new WrightCable[2];
        CablewrightBrain _brain;
        Health _health;
        BossProgress _progress;
        ClipPoser _poser;
        StarFlash _glint, _heavy;
        DustCloud _dust;
        HitReel _reelOnHit;
        BossShatter _shatter;
        BossCrownDrop _crownDrop;
        BossHitZones _zones;
        BossHitZones.Zone _breast, _wheel;
        Vector3 _axle, _down;
        int _step;
        bool _winded, _tears, _holds;
        float _dropping, _clock, _before, _stride, _spin, _spinning, _tight, _reachBefore, _dustClock, _runSound, _dragSound, _breath;

        public CablewrightBrain Brain => _brain;
        public CablewrightConfig Config => _config;
        public Health Health => _health;
        public StarFlash Glint => _glint;

        /// <summary>The red sign of what no blade holds.</summary>
        public StarFlash HeavySign => _heavy;
        public IReadOnlyList<WrightPinBody> PinBodies => _pins;
        public Vector3 Middle => _middle;
        public float Radius => _radius;

        /// <summary>It has let go of everything.</summary>
        public bool IsBeaten => _brain.Phase == WrightPhase.Beaten;

        /// <summary>And nothing of it is left.</summary>
        public bool IsGone => _shatter != null && _shatter.IsGone;

        /// <summary>It keeps a clasp of the crown: on its own ground, not where it is a guest.</summary>
        public bool KeepsCrownPart { get; set; }

        /// <summary>That has come out of it, and nobody has it yet.</summary>
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;

        /// <summary>It still has the bridge's cable over its shoulders.</summary>
        public bool HoldsBridge => _brain.Phase == WrightPhase.Waiting || _brain.Phase == WrightPhase.Entrance && _brain.PhaseTime < LayDown;

        /// <summary>Its head: what looks round at whoever comes.</summary>
        public Transform Eye => _bone["Head"];

        public Vector3 Fist(bool right) => _bone[right ? "Hand_r" : "Hand_l"].position;

        /// <summary>Players it has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>The line to a pin is drawn just now.</summary>
        public bool ShowsLine(int pin) => _cables[pin].IsShown;

        void Awake()
        {
            var middle = new Vector2(_middle.x, _middle.z);
            _brain = new CablewrightBrain(_config, middle, _radius, new Vector2(transform.position.x, transform.position.z), new Vector2(transform.forward.x, transform.forward.z), Environment.TickCount);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            foreach (AnimationClip clip in _clips)
            {
                _take[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                _bone[bone.name] = bone;
            }

            FindAxes();
            MakeEcho();
            _poser = new ClipPoser(_animator, "Cablewright");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Dust, DustShade);
            _reelOnHit = new HitReel(_animator.gameObject);
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Lamp, core: 0.3f);
            _breast = _zones.Weak("breast", "Torso", new Vector3(0f, 2.1f, 0.35f), 0.87f);
            _wheel = _zones.Weak("wheel", "Wheel", new Vector3(0f, 2.47f, -0.58f), 1f);
            for (int i = 0; i < _pins.Length; i++)
            {
                int pin = i;
                _pins[i].Own(hit => Hammered(pin, hit));
                _cables[i] = new WrightCable(transform.parent, $"Line {i + 1}", _cableMaterial, CableThick);
            }

            MakeEnds();
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            Present(0f);
        }

        /// <summary>All its bones rest alike, so what one of them says about up and ahead goes for the others.</summary>
        void FindAxes()
        {
            _axle = Vector3.back;
            _down = Vector3.down;
            const float leans = 14f * Mathf.Deg2Rad; // the wheel's top is further back than its foot
            foreach (SkinnedMeshRenderer skin in _animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int index = Array.IndexOf(skin.bones, _bone["Wheel"]);
                if (index < 0)
                {
                    continue;
                }

                Vector3 Rested(Vector3 way) => skin.sharedMesh.bindposes[index].MultiplyVector(skin.transform.InverseTransformDirection(transform.TransformDirection(way))).normalized;
                _axle = Rested(new Vector3(0f, Mathf.Sin(leans), -Mathf.Cos(leans)));
                _down = Rested(Vector3.down);
                return;
            }
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            foreach (WrightCable cable in _cables)
            {
                cable?.Destroy();
            }

            _memory?.Destroy();
            foreach (WrightCable cable in _upCables)
            {
                cable.Destroy();
            }

            _echoCable?.Destroy();
        }

        public void Begin()
        {
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, _joinManager.Players.Count));
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.HealthLeft = left;
            _brain.Chain.Set();
            _brain.Pressure = Difficulty.Pressure(_joinManager.Players.Count);
            _brain.Tricks = Difficulty.BossTricks;
            _brain.Sly = !BossChain.Singly;
            _brain.Begin();
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: it stands under the bridge's cable again.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _reelOnHit.Clear();
            if (_shatter != null)
            {
                _shatter.Restore();
            }

            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            _spinning = _dropping = 0f;
            _tears = false;
            ClearEcho();
            HideEnds();
            DimPins();
            _bar.Hide();
            Present(0f);
        }

        /// <summary>It was beaten long ago: nothing of it is there but its clasp of the crown, if nobody took that.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Beat();
            foreach (WrightPinBody pin in _pins)
            {
                pin.Show(false);
            }

            foreach (WrightCable cable in _cables)
            {
                cable.Hide();
            }

            ClearEcho();
            HideEnds();
            DimPins();
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(_middle, _joinManager.Players, "Cablewright", CrownPart);
            }

            gameObject.SetActive(false);
        }

        // ---- struck -----------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.Fighting)
            {
                return false;
            }

            float share = _brain.ShareOf(hit.IsEcho), before = _health.Current;
            float damage = hit.Damage * share, taken = _brain.Take(BossNumbers.Taken(damage) / _health.Max) * _health.Max;
            // Nothing is left but what the counting has lost on the way.
            taken = _brain.HealthLeft <= 0.0001f ? before : taken;
            bool rings = share < 1f || taken <= 0f, died = _health.Damage(taken);
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _health.Current, died, boss: true);
            _brain.HealthLeft = _health.Fraction;
            _brain.Hurt(damage, hit.AttackerIndex);
            if (share > 0f)
            {
                _strain.Strike(hit);
            }

            if (rings)
            {
                // The coils take most of it.
                Vector3 at = transform.position + Vector3.up * 1.7f - hit.Direction * 0.7f;
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: transform.position);
                _zones.Ring(at, hit.Direction);
            }
            else
            {
                SwordSounds.Hit(hit, transform.position);
                _reelOnHit.Hit(hit.HitStop);
            }

            if (taken > 0f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 3f, Mathf.RoundToInt(taken).ToString(), rings ? Pale : hit.DisplayColor);
            }

            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                _brain.Beat();
                _bar.Hide();
                ClearEcho();
                _spinning = 900f;
                BossSounds.Do(lib => lib.WrightFall, transform.position, 1f);
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                CameraShake.Add(0.5f);
                _shatter = BossShatter.Play(gameObject, _debrisMaterial, Bronze, Verdigris, _take["LetGo"].length);
                if (KeepsCrownPart)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _middle.y, transform.position.z), _joinManager.Players, "Cablewright", CrownPart, _take["LetGo"].length + CrownAfter);
                }
            }

            return false;
        }

        /// <summary>A pin is struck: it goes a notch deeper, and rings higher and throws more sparks the deeper it is. Fast it holds for good; one of two only half.</summary>
        bool Hammered(int index, HitInfo hit)
        {
            if (!_brain.Hammer(index, hit.IsHeavy))
            {
                return false;
            }

            WrightPin pin = _brain.Pins[index];
            Vector3 at = _pins[index].Eye;
            bool nailed = pin.State == PinState.Nailed, half = nailed && _brain.HalfNailed, held = nailed && !half;
            BossSounds.Do(lib => lib.WrightPinBlow, at, 0.9f, 0.85f + 0.4f * pin.Depth);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction * 0.4f, Gold, Color.white, held ? 26 : 6 + Mathf.RoundToInt(9f * pin.Depth), held ? 7f : 4f + 1.5f * pin.Depth, held ? 0.2f : 0.12f);
            CameraShake.Add(held ? 0.5f : 0.12f);
            if (half)
            {
                // It gives a dull knock and no more, and a light runs over to the one that is still to do.
                BossSounds.Do(lib => lib.WrightPinHalf, at);
                _pinGlows[index].Burst(at, _pins[1 - index].Eye);
            }
            else if (held)
            {
                BossSounds.Do(lib => lib.WrightPinFast, at, 1f);
                _dust.Ring(Ground(pin.Position), 1.6f, 20, 0.42f);
            }

            return true;
        }

        // ---- time -------------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _seen);
            _targets.Clear();
            int alive = 0;
            foreach (BossTarget one in _seen)
            {
                _targets.Add(new BossTarget(one.Id, one.Position - Vector3.up * _middle.y, one.Alive, one.Plunging, one.Drinking));
                alive += one.Alive ? 1 : 0;
            }

            float dt = BossNumbers.Clock(_reelOnHit.Tick(Time.deltaTime), _brain.Tell);
            // Both pins at once need two who are really there; how deep they must go, only how many it is meant for.
            _brain.Together = alive > 1;
            _brain.Fighters = Difficulty.Bodies(alive);
            _before = _brain.PhaseTime;
            WrightPhase was = _brain.Phase;
            if (_brain.EchoDoes != WrightEchoDoes.Nothing && _memory.IsBroken(0))
            {
                _brain.EchoBroke();
            }

            foreach (WrightStrike strike in _brain.Tick(dt, _targets))
            {
                Strike(players[strike.Id], strike);
            }

            if (_strain.IsDue && _brain.Strain())
            {
                _strain.Spend();
            }

            Hear(was);
            Present(dt);
            KeepClear(players);
            Stir(dt);
        }

        void Strike(PlayerController player, WrightStrike strike)
        {
            HitsDealt++;
            var way = new Vector3(strike.Way.x, 0f, strike.Way.y);
            WrightMove move = strike.Blow switch
            {
                WrightBlow.Pin => _config.Cast,
                WrightBlow.Hook => _config.Drop,
                WrightBlow.Line => _brain.Phase == WrightPhase.Low ? _config.Low : _brain.Phase == WrightPhase.Span ? _config.Span : _config.Round,
                WrightBlow.Body => _brain.Phase == WrightPhase.Zip ? _config.Zip : _brain.Phase == WrightPhase.Swing ? _config.Swing : _config.Round,
                WrightBlow.Ripple => _config.Ripple,
                WrightBlow.Dragged => _config.Haul,
                WrightBlow.Cuff => _config.Cuff,
                _ => _config.Shove,
            };
            bool turned = strike.Blow == WrightBlow.Pin || strike.Blow == WrightBlow.Cuff || strike.Blow == WrightBlow.Hook;
            Action answer = !turned ? null : strike.ByEcho ? EchoParried : (Action)Parried;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(move.Damage) * (strike.ByEcho ? _config.EchoShare : 1f), way, move.Knockback, parryable: turned, parried: answer, throws: !turned, from: Ground(strike.From)));
        }

        void Parried()
        {
            WrightPinBody pin = _pins[0];
            if (_brain.EchoDoes == WrightEchoDoes.Runs)
            {
                _memory.Break(0); // what it was running to catch comes back at both
            }

            if (!_brain.Parried())
            {
                // Only the blow is stopped.
                ShardBurst.Spawn(_debrisMaterial, pin.Tip, Vector3.up, Bronze, Color.white, 6, 4f, 0.12f);
            }
        }

        /// <summary>Nobody stands inside it; whoever it runs or flies into is struck instead.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (_brain.Mowing || _brain.Flying || _brain.SpanRuns || _brain.Swings || _brain.Lift > 1.2f || IsBeaten)
            {
                return;
            }

            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y - _middle.y > _config.BodyHeight)
                {
                    continue;
                }

                Vector3 off = player.transform.position - transform.position;
                off.y = 0f;
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    player.Shove((off.sqrMagnitude > 0.0004f ? off.normalized : Ahead) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- heard ------------------------------------------------------------------------------------------------------------

        bool Passed(float at) => _before < at && _brain.PhaseTime >= at;

        void Hear(WrightPhase was)
        {
            Vector3 here = transform.position;
            bool oncemore = _brain.PhaseTime <= 0f && _before > 0f; // the same again, straight after itself
            if (_brain.Phase != was || oncemore)
            {
                _clock = 0f;
                float pitch = _brain.Phase switch
                {
                    WrightPhase.Cast => 1f,
                    WrightPhase.CastAgain => 1.12f,
                    WrightPhase.Round => 0.86f,
                    WrightPhase.Ripple => 0.94f,
                    WrightPhase.Zip => 0.78f,
                    WrightPhase.Haul => 1.06f,
                    WrightPhase.Cuff => 1.22f,
                    WrightPhase.CuffBack => 1.3f,
                    WrightPhase.Shove => 1.16f,
                    WrightPhase.Swing => 0.8f,
                    WrightPhase.Drop => 1.04f,
                    WrightPhase.Low => 0.9f,
                    WrightPhase.Span => 0.92f,
                    _ => 0f,
                };
                if (pitch > 0f)
                {
                    BossSounds.Warn(lib => lib.WrightTell, here, 1f, pitch);
                }

                switch (_brain.Phase)
                {
                    case WrightPhase.Entrance:
                        BossSounds.Do(lib => lib.WrightStrain, here, 1f, 0.85f);
                        break;
                    case WrightPhase.Gather:
                        BossSounds.Do(lib => lib.WrightDrum, here, 1f);
                        BossSounds.Do(lib => lib.WrightBreath, here, 1f);
                        _spinning = 1400f;
                        break;
                    case WrightPhase.Hoist:
                    case WrightPhase.Fall:
                        HearUp(_brain.Phase);
                        break;
                    case WrightPhase.Reel:
                        BossSounds.Do(lib => lib.ShieldCrack, here, 0.9f);
                        ShardBurst.Spawn(_debrisMaterial, here + Vector3.up * 1.8f, Ahead + Vector3.up, Gold, Color.white, 20, 6f, 0.18f);
                        CameraShake.Add(0.35f);
                        break;
                }
            }

            if (_brain.IsWinded != _winded)
            {
                _winded = _brain.IsWinded;
                if (_winded)
                {
                    // The wheel runs on by itself, and he holds on to his knees.
                    BossSounds.Do(lib => lib.WrightBreath, here + Vector3.up * 2f, 1f, 0.92f);
                    _spinning = 700f;
                    _breath = 0.7f;
                }
            }

            if (_brain.HoldsBack != _holds)
            {
                _holds = _brain.HoldsBack;
                if (_holds)
                {
                    BossSounds.Do(lib => lib.WrightStrain, here, 0.7f, 1.3f);
                }
            }

            if (_brain.TearsLoose != _tears)
            {
                _tears = _brain.TearsLoose;
                if (_tears)
                {
                    // It has had enough of this, and shakes off whoever cuts at it.
                    BossSounds.Do(lib => lib.WrightPinTorn, here, 1f, 0.8f);
                    BossSounds.Do(lib => lib.WrightDrum, here, 1f, 1.2f);
                    _dust.Ring(here, 2.6f, 24, 0.44f);
                    _spinning = 1400f;
                    CameraShake.Add(0.4f);
                }
            }

            foreach (WrightEvent one in _brain.Events)
            {
                HearMore(one);
                switch (one)
                {
                    case WrightEvent.Thrown:
                        BossSounds.Do(lib => lib.WrightCast, here);
                        break;
                    case WrightEvent.Stuck:
                        foreach (WrightPin pin in _brain.Pins)
                        {
                            if (pin.State == PinState.Stuck && pin.Notches == 0)
                            {
                                Vector3 at = Ground(pin.Position);
                                BossSounds.Do(lib => lib.WrightPinLand, at, 1f);
                                _dust.Ring(at, 1.1f, 14, 0.34f);
                                ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.1f, Vector3.up, DustShade, Dust, 9, 4.5f, 0.15f);
                            }
                        }

                        CameraShake.Add(0.25f);
                        break;
                    case WrightEvent.Torn:
                        BossSounds.Do(lib => lib.WrightPinTorn, here, 0.95f);
                        break;
                    case WrightEvent.Home:
                        BossSounds.Do(lib => lib.WrightTaut, here, 0.6f, 1.25f);
                        break;
                    case WrightEvent.RippleSent:
                        BossSounds.Do(lib => lib.WrightRipple, here);
                        _dust.Scuff(here + Ahead * 1.2f, 0.4f, 7, 0.34f);
                        CameraShake.Add(0.2f);
                        break;
                    case WrightEvent.RippleBurst:
                        _dust.Ring(Ground(_brain.LastBurst), _config.RippleBurst, 20, 0.42f);
                        BossSounds.Do(lib => lib.WrightTaut, here, 0.8f, 0.9f);
                        break;
                    case WrightEvent.TurnedBack:
                        BossSounds.Warn(lib => lib.WrightTell, here, 1f, 0.95f);
                        if (!_brain.IsUp)
                        {
                            _dust.Fan(here, Ahead, 50f, 1.8f, 12, 0.4f);
                        }

                        break;
                    case WrightEvent.Struck:
                        bool low = _brain.Phase == WrightPhase.Zip;
                        BossSounds.Do(lib => low ? lib.LordLand : lib.WrightBlow, here, 0.95f);
                        if (low || _brain.Phase == WrightPhase.Shove)
                        {
                            _dust.Ring(here, low ? 2f : _config.ShoveReach, 22, 0.44f);
                        }

                        CameraShake.Add(low ? 0.45f : 0.15f);
                        break;
                }
            }

            if (_brain.Phase == WrightPhase.Entrance)
            {
                if (Passed(LayDown))
                {
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.8f, 1.2f);
                    CameraShake.Add(0.45f);
                }

                if (Passed(TakeUp + 0.3f))
                {
                    BossSounds.Do(lib => lib.WrightPinTorn, here, 0.9f, 0.9f);
                }
            }

            if (_brain.Phase == WrightPhase.Zip && _brain.Flying && _before < _config.Zip.Tell)
            {
                BossSounds.Do(lib => lib.WrightZip, here, 1f);
                CameraShake.Add(0.25f);
            }
        }

        /// <summary>Dust where the line and its boots drag over the stones.</summary>
        void Stir(float dt)
        {
            _dustClock += dt;
            if (_dustClock < 0.045f)
            {
                return;
            }

            _dustClock = 0f;
            Vector3 feet = Ground(_brain.Position);
            StirMore(feet);
            if (_brain.Mowing)
            {
                _dust.Throw(feet, feet - Ahead * Random.Range(0.6f, 1.3f) + Vector3.up * 0.15f, 0.42f, 0.55f);
                for (int i = 0; i < _pins.Length; i++)
                {
                    if (_brain.Pins[i].Holds)
                    {
                        // All along the line, so that it is seen from far off how far it reaches.
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 at = Vector3.Lerp(Ground(_brain.Pins[i].Position), feet, Random.Range(0.12f, 1f));
                            _dust.Throw(at, at - Ahead * Random.Range(0.3f, 0.9f) + Vector3.up * 0.12f, 0.3f, 0.45f);
                        }
                    }
                }

                _runSound -= 0.045f;
                if (_runSound <= 0f)
                {
                    _runSound = 0.42f;
                    BossSounds.Do(lib => lib.WrightHum, feet, 1f, 0.92f + 0.08f * _brain.Stage);
                }
            }
            else if (_brain.Flying)
            {
                _dust.Throw(feet, feet - Ahead * 1.2f + Vector3.up * 0.3f, 0.5f, 0.6f);
            }
            else if (_brain.Phase == WrightPhase.Nailed && Random.value < 0.4f)
            {
                _dust.Scuff(feet + Ahead * 0.35f, 0.3f, 1, 0.28f);
            }

            for (int i = 0; i < _pins.Length; i++)
            {
                if (_brain.Pins[i].State == PinState.Dragged)
                {
                    _dust.Scuff(Ground(_brain.Pins[i].Position), 0.35f, 2, 0.4f);
                    _dragSound -= 0.045f;
                    if (_dragSound <= 0f)
                    {
                        _dragSound = 0.4f;
                        BossSounds.Do(lib => lib.WrightPinDrag, Ground(_brain.Pins[i].Position), 1f);
                    }
                }
            }

            foreach (WrightHump hump in _brain.Humps)
            {
                _dust.Scuff(Ground(hump.At), 0.3f, 2, 0.32f);
            }
        }

        // ---- looks ------------------------------------------------------------------------------------------------------------

        Vector3 Ahead => new Vector3(_brain.Facing.x, 0f, _brain.Facing.y);
        Vector3 Ground(Vector2 at) => new Vector3(at.x, _middle.y, at.y);

        void Present(float dt)
        {
            if (IsGone)
            {
                FallDown(dt);
                return;
            }

            _clock += dt * _brain.Pace;
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Lift, Quaternion.LookRotation(Ahead) * Sway);
            Pose(dt);
            Transform head = Eye;
            head.rotation = Quaternion.AngleAxis(_brain.HeadTurn, Vector3.up) * head.rotation;
            ShowEcho(dt);
            PlacePins(dt);
            PlaceEnds(dt);
            float reach = 0f;
            for (int i = 0; i < _pins.Length; i++)
            {
                reach += _brain.Pins[i].IsOut ? Vector2.Distance(_brain.Position, _brain.Pins[i].Position) : 0f;
            }

            // The wheel turns as the line runs off it or onto it, runs up as it gathers, and spins free at the end.
            float turned = dt > 0f ? Mathf.Clamp((reach - _reachBefore) / _rim * Mathf.Rad2Deg, -90f, 90f) : 0f;
            _reachBefore = reach;
            _spinning = _brain.Phase == WrightPhase.Gather || IsBeaten ? _spinning : Mathf.MoveTowards(_spinning, 0f, 2600f * dt);
            _spin = Mathf.Repeat(_spin + turned - _spinning * dt, 360f);
            _bone["Wheel"].localRotation *= Quaternion.AngleAxis(_spin, _axle);
            _coil.enabled = !_brain.IsBare && !IsBeaten;
            _hub.enabled = _brain.IsBare || IsBeaten;
            for (int i = 0; i < _pins.Length; i++)
            {
                DrawLine(i, dt);
            }

            bool throws = _brain.Phase == WrightPhase.Cast || _brain.Phase == WrightPhase.CastAgain || _brain.Phase == WrightPhase.Drop || _brain.Phase == WrightPhase.Span;
            WrightPinBody mine = _pins[throws ? _brain.Throwing : 0];
            ParryCue.Show(_glint, throws ? mine.Eye : mine.Tip, BossNumbers.RealTime(_brain.TimeToParry, _brain.Tell), _config.ParryCueTime, throws ? transform.position + Vector3.up * 1.8f : mine.Eye);
            WarnOfHeavy();
        }

        /// <summary>The red sign: on the line where it will meet whoever is next, or on the chest when it comes itself.</summary>
        void WarnOfHeavy()
        {
            float soonest = -1f;
            Vector3 at = transform.position + Ahead * 0.7f + Vector3.up * 1.4f;
            Vector3 chest = at;
            foreach (BossTarget target in _targets)
            {
                float time = _brain.TimeToHeavy(target, out int line);
                if (time <= 0f || soonest > 0f && time >= soonest)
                {
                    continue;
                }

                soonest = time;
                at = chest;
                if (line >= 0)
                {
                    bool high = line >= CablewrightBrain.EndLines;
                    Vector3 pin = Ground(high ? _brain.Ends[line - CablewrightBrain.EndLines].Position : _brain.Pins[line].Position), way = Ground(high ? _brain.Hook : _brain.Position) - pin;
                    float along = Vector3.Distance(new Vector3(target.Position.x, _middle.y, target.Position.z), pin);
                    at = pin + Vector3.ClampMagnitude(way.normalized * along, way.magnitude) + Vector3.up * SignOverLine;
                }
            }

            ParryCue.ShowHeavy(_heavy, at, BossNumbers.RealTime(Mathf.Max(0f, soonest), _brain.Tell));
        }

        /// <summary>It is gone. Pins that stick stay where they stand, and what it held of the lines drops to the floor.</summary>
        void FallDown(float dt)
        {
            HideEnds();
            DimPins();
            ShowEcho(dt);
            for (int i = 0; i < _pins.Length; i++)
            {
                bool stays = _brain.Pins[i].Holds;
                _pins[i].Show(stays);
                if (!stays)
                {
                    _cables[i].Hide();
                    continue;
                }

                _pins[i].Tick(dt);
                _dropping += dt / _pins.Length;
                for (int k = 0; k < _lay[i].Count; k++)
                {
                    Vector3 at = _lay[i][k];
                    at.y = Mathf.Max(Mathf.Min(at.y, _middle.y + CableThick), at.y - 9f * _dropping * dt);
                    _lay[i][k] = at;
                }

                _cables[i].Show(_lay[i]);
            }
        }

        void PlacePins(float dt)
        {
            for (int i = 0; i < _pins.Length; i++)
            {
                WrightPin pin = _brain.Pins[i];
                WrightPinBody body = _pins[i];
                body.Show(true);
                body.Tick(dt);
                Vector3 home = Ground(_brain.Position) - Ground(pin.Position);
                home = home.sqrMagnitude > 0.01f ? home.normalized : -Ahead;
                switch (pin.State)
                {
                    case PinState.Held:
                        // The second hangs on its belt until it is thrown.
                        Transform hand = _bone[i == 0 || _brain.Phase == WrightPhase.CastAgain ? "Pin" : "PinB"];
                        body.Carry(hand.position, hand.TransformDirection(_down));
                        break;
                    case PinState.Flying when _brain.Phase == WrightPhase.Drop:
                        Vector3 down = Ground(pin.Position) + Vector3.up * _brain.HookHeight - _bone["Hand_r"].position;
                        body.Carry(Ground(pin.Position) + Vector3.up * (_brain.HookHeight + 0.95f), down.sqrMagnitude > 0.01f ? (down.normalized + Vector3.down).normalized : Vector3.down);
                        break;
                    case PinState.Caught:
                        if (_brain.EchoDoes == WrightEchoDoes.Holds)
                        {
                            Transform held = _memory.Part(0, _bone["Pin"]);
                            body.Carry(held.position, held.TransformDirection(_down));
                        }
                        else
                        {
                            body.Carry(Ground(pin.Position) + Vector3.up * 0.24f, -home);
                        }

                        break;
                    case PinState.Flying:
                        float left = Mathf.Clamp01(pin.Left / 6f);
                        body.Carry(Ground(pin.Position) - new Vector3(pin.Way.x, 0f, pin.Way.y) * 0.6f + Vector3.up * Mathf.Lerp(0.95f, 1.6f, left),
                            (new Vector3(pin.Way.x, 0f, pin.Way.y) + Vector3.down * Mathf.Lerp(0.9f, 0.05f, left)).normalized);
                        break;
                    case PinState.Dragged:
                        body.Carry(Ground(pin.Position) + home * 0.4f + Vector3.up * (0.24f + 0.08f * Mathf.Sin(Time.time * 45f)), (-home + Vector3.down * 0.08f).normalized);
                        break;
                    default:
                        if (_brain.Phase == WrightPhase.Nailed && Mathf.Repeat(_clock, 0.5f) < dt)
                        {
                            body.Shake(home);
                            BossSounds.Do(lib => lib.WrightStrain, transform.position, 0.8f);
                        }
                        else if (pin.State == PinState.Nailed && _brain.HalfNailed && Mathf.Repeat(_clock, 0.7f) < dt)
                        {
                            // Alone it can hardly hold him.
                            body.Shake(home * 0.5f);
                            BossSounds.Do(lib => lib.WrightStrain, body.Eye, 0.35f, 1.35f);
                        }

                        body.Stand(Ground(pin.Position), home, pin.Depth, pin.State == PinState.Stuck && _brain.Fighting && !_brain.IsUp, dt);
                        break;
                }

                _pinGlows[i].Tick(dt, _brain.HalfNailed && pin.State == PinState.Stuck, body.Eye + Vector3.up * 0.25f, 0.35f, false);
            }
        }

        /// <summary>From the pin's eye to a hand, over the shoulder and onto the wheel.</summary>
        void DrawLine(int index, float dt)
        {
            WrightPin pin = _brain.Pins[index];
            Vector3 eye = _pins[index].Eye;
            Transform right = _bone["Hand_r"], left = _bone["Hand_l"];
            bool two = _brain.Pins[0].IsOut && _brain.Pins[1].IsOut;
            Transform hand = two && index == 1 ? left : right;
            _line.Clear();
            if (!pin.IsOut)
            {
                // Only what it whirls the pin on.
                if ((eye - right.position).sqrMagnitude < 0.05f || index == 1 && _brain.Phase != WrightPhase.CastAgain || HoldsBridge || IsBeaten || _brain.Phase == WrightPhase.Entrance && _brain.PhaseTime < TakeUp)
                {
                    _cables[index].Hide();
                    return;
                }

                _line.Add(eye);
                _line.Add(right.position);
                _cables[index].Show(_line);
                return;
            }

            bool pulls = _brain.Phase == WrightPhase.Round || _brain.Phase == WrightPhase.Zip || _brain.Phase == WrightPhase.Haul || _brain.Phase == WrightPhase.Nailed || pin.State == PinState.Flying || pin.State == PinState.Caught;
            if (index == 0)
            {
                _tight = Mathf.MoveTowards(_tight, pulls ? 1f : 0f, 4f * dt);
            }

            Vector3 from = two || pin.State == PinState.Flying ? hand.position : left.position;
            Vector3 way = from - eye;
            float far = new Vector2(way.x, way.z).magnitude;
            bool caught = pin.State == PinState.Caught, mows = _brain.Phase == WrightPhase.Round || caught;
            int steps = Mathf.Clamp(Mathf.CeilToInt(far / 0.3f), 2, 90);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, near = far * (1f - t);
                Vector3 at = eye + way * t;
                float sag = Mathf.Lerp(0.2f * Mathf.Sqrt(far), 0.012f * far, _tight);
                float height = at.y - _middle.y - 4f * sag * t * (1f - t);
                if (mows)
                {
                    // Its own weight pulls it down to the height of a knee, right up to where the arms hold it.
                    height = Mathf.Min(height, Mathf.Lerp(from.y - _middle.y, KneeHigh, Mathf.Clamp01(near / 1.5f)));
                    height = caught ? Mathf.Min(height, Mathf.Lerp(eye.y - _middle.y, KneeHigh, Mathf.Clamp01((far - near) / 1.5f))) : height;
                    height = Mathf.Max(height, Mathf.Min(KneeHigh, at.y - _middle.y) - 0.04f);
                }

                foreach (WrightHump hump in _brain.Humps)
                {
                    float off = Vector2.Distance(new Vector2(at.x, at.z), hump.At) / 0.62f;
                    height += hump.Pin == index ? 1.05f * Mathf.Exp(-off * off) : 0f;
                }

                at.y = _middle.y + Mathf.Max(CableThick, height) + (_tight > 0.9f ? 0.015f * Mathf.Sin(Time.time * 80f + t * 30f) : 0f);
                _line.Add(at);
            }

            if (from != hand.position)
            {
                _line.Add(hand.position);
            }

            // Over the shoulder: the coil lies on the wheel where the line comes off it.
            Transform wheel = _bone["Wheel"], shoulder = _bone[hand == right ? "Upper_r" : "Upper_l"];
            Vector3 top = shoulder.position + Vector3.up * 0.26f, out_ = Vector3.ProjectOnPlane(top - wheel.position + Vector3.up * 0.35f, wheel.TransformDirection(_axle)).normalized;
            Vector3 rim = wheel.position + out_ * _rim, start = hand.position;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                _line.Add(Vector3.Lerp(Vector3.Lerp(start, top + Vector3.up * 0.2f, t), Vector3.Lerp(top + Vector3.up * 0.2f, rim, t), t));
            }

            _lay[index].Clear();
            _lay[index].AddRange(_line);
            _cables[index].Show(_line);
        }

        void Take(string name, float time, float fade, float dt)
        {
            AnimationClip clip = _take[name];
            _poser.Pose(clip, Mathf.Clamp(time, 0f, clip.length), fade, dt);
        }

        void Loop(string name, float time, float fade, float dt)
        {
            AnimationClip clip = _take[name];
            if (name.Contains("Walk") || name.Contains("Side") || name.Contains("Run"))
            {
                Tread(name, time / clip.length);
            }

            _poser.Pose(clip, Mathf.Repeat(time, clip.length), fade, dt);
        }

        /// <summary>Two steps to a stride. One is heard as the foot comes down.</summary>
        void Tread(string name, float strides)
        {
            int step = Mathf.FloorToInt(strides * 2f + 0.5f);
            if (step != _step)
            {
                _step = step;
                BossSounds.Do(lib => lib.WrightStep, transform.position, name.Contains("Run") ? 1f : 0.7f, name.Contains("Run") ? 1.08f : 1f);
            }
        }

        /// <summary>Heard between his blows, sooner the wearier he is.</summary>
        void Breathe(float dt)
        {
            if (_brain.Phase != WrightPhase.Stalk && !_brain.IsOpen)
            {
                return;
            }

            _breath -= dt;
            if (_breath <= 0f)
            {
                _breath = Mathf.Lerp(1.7f, 3.4f, _health.Fraction);
                BossSounds.Do(lib => lib.WrightBreath, transform.position + Vector3.up * 2f, Mathf.Lerp(1f, 0.6f, _health.Fraction));
            }
        }

        void Pose(float dt)
        {
            Breathe(dt);
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case WrightPhase.Waiting: Loop("Hold", _clock, 0.2f, dt); break;
                case WrightPhase.Stalk: Walk(dt); break;
                case WrightPhase.Cast:
                case WrightPhase.CastAgain:
                    // The brain waits for the pin to land; the arm swings on.
                    Take(_brain.Phase.ToString(), _clock, Fade, dt);
                    break;
                case WrightPhase.Round:
                    string side = _brain.RoundWay > 0f ? "" : "Left";
                    if (_brain.Mowing)
                    {
                        float speed = _config.RoundSpeed[Mathf.Min(_brain.Stage, _config.RoundSpeed.Length - 1)] * Mathf.Deg2Rad * Vector2.Distance(_brain.Position, _brain.Pins[_brain.Hub].Position);
                        _stride += Mathf.Clamp(speed / RunPace, 0.6f, 1.7f) * dt;
                        Loop("Run" + side, _stride, 0.12f, dt);
                    }
                    else if (t < _config.Round.Tell || _poser.Clip != null && _brain.IsRunning)
                    {
                        Take("Lean" + side, t < _config.Round.Tell ? t : 9f, 0.12f, dt);
                    }
                    else
                    {
                        Loop("Taut", _clock, 0.25f, dt);
                    }

                    break;
                case WrightPhase.Zip:
                    if (_brain.Flying)
                    {
                        Loop("ZipFly", _clock, 0.05f, dt);
                    }
                    else if (t < _config.Zip.Tell)
                    {
                        Take("Zip", t, Fade, dt);
                    }
                    else
                    {
                        Take("ZipEnd", t - _config.Zip.Tell, 0.04f, dt);
                    }

                    break;
                case WrightPhase.Haul:
                    bool drags = _brain.Pins[0].State == PinState.Dragged || _brain.Pins[1].State == PinState.Dragged;
                    if (drags)
                    {
                        Loop("HaulPull", _clock, 0.08f, dt);
                    }
                    else if (t < _config.Haul.Tell)
                    {
                        Take("Haul", t, Fade, dt);
                    }
                    else
                    {
                        Take("HaulEnd", t - _config.Haul.Tell, 0.08f, dt);
                    }

                    break;
                case WrightPhase.Cuff:
                    Take("Cuff", t, Fade, dt);
                    if (_brain.HoldsBack)
                    {
                        // Wound up to the last, and it trembles with it.
                        _bone["Torso"].localRotation *= Quaternion.Euler(0f, 1.6f * Mathf.Sin(Time.time * 60f), 0f);
                    }

                    break;
                case WrightPhase.CuffBack: Take("CuffBack", t, 0.06f, dt); break;
                case WrightPhase.Hoist:
                case WrightPhase.Hang:
                case WrightPhase.Swing:
                case WrightPhase.Drop:
                case WrightPhase.Low:
                case WrightPhase.Fall: PoseUp(t, dt); break;
                case WrightPhase.Span: PoseSpan(t, dt); break;
                case WrightPhase.Nailed:
                    bool both = _brain.Pins[0].Holds && _brain.Pins[1].Holds;
                    if (t < _take["Nailed"].length)
                    {
                        Take("Nailed", t, 0.05f, dt);
                    }
                    else
                    {
                        Loop(both ? "StrainTwo" : "Strain", t - _take["Nailed"].length, both ? 0.25f : 0.05f, dt);
                    }

                    break;
                case WrightPhase.Beaten: Take("LetGo", _clock, Fade, dt); break;
                case WrightPhase.Fallen:
                case WrightPhase.Reel: Take("Reel", t * _take["Reel"].length / Mathf.Max(0.1f, _brain.OpenLength), 0.05f, dt); break;
                default: Take(_brain.Phase.ToString(), t, Fade, dt); break; // Entrance, Ripple, Shove, Gather
            }
        }

        /// <summary>Ahead, back or aside, the feet keeping pace with the ground; with its line out it leans against it.</summary>
        void Walk(float dt)
        {
            bool taut = _brain.Pins[0].IsOut || _brain.Pins[1].IsOut;
            Vector2 walking = _brain.Walking;
            if (_brain.IsWinded)
            {
                Take("Reel", _brain.Breath * _take["Reel"].length, 0.2f, dt);
                return;
            }

            if (walking.sqrMagnitude < 0.01f)
            {
                Loop(taut ? "Taut" : "Guard", _clock, 0.2f, dt);
                return;
            }

            bool aside = Mathf.Abs(walking.x) > Mathf.Abs(walking.y);
            _stride += (aside ? walking.x / SidePace : walking.y / (taut ? TautPace : WalkPace)) * dt;
            Loop(taut ? aside ? "TautSide" : "TautWalk" : aside ? "Side" : "Walk", _stride, 0.2f, dt);
        }

        void LateUpdate()
        {
            bool there = _brain.Fighting;
            BodyZoneKind? kind = !there ? (BodyZoneKind?)null : _brain.IsBare ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _breast.Kind = _wheel.Kind = kind;
            _breast.Wide = _wheel.Wide = there && _brain.IsOpen;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }
    }
}
