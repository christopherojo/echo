using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Echo.Bosses
{
    /// <summary>
    /// The Drum Captain in the scene: runs the <see cref="DrumCaptainBrain"/>, moves and poses her body, makes the beat heard and seen, and hits
    /// through the players' normal defence. Her drum never stops for a hit: whoever has the beat in their feet can trust it.
    /// </summary>
    public sealed class DrumCaptain : MonoBehaviour, IHittable
    {
        [SerializeField] DrumCaptainConfig _config;
        [SerializeField] DrumSounds _sounds;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Of her round ground, on the floor.")]
        [SerializeField] Vector3 _middle;
        [Min(1f)] [SerializeField] float _radius = 15.5f;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("Where the head of a beater is, seen from its bone: right, left.")]
        [SerializeField] Vector3[] _tips = new Vector3[2];
        [Min(0.1f)] [SerializeField] float _scale = 1.6f;

        [Header("What goes with the beat")]
        [Tooltip("The banners round her ground; none where she is a guest.")]
        [SerializeField] BeatCloth _cloth;
        [SerializeField] DrumCompany _company;

        [Tooltip("Her drum by itself. It stays when she has gone.")]
        [SerializeField] GameObject _drumLeft;

        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] BossBar _bar;

        const float Fade = 0.12f;

        // In her last take she sets the drum down here (s), this far ahead of her and this high (m in the model).
        const float SetsDown = 4.73f, DrumAhead = 0.86f, DrumHigh = 0.39f;

        /// <summary>Her clasp of the crown rises this long after nothing but her drum is left of her (s).</summary>
        const float CrownAfter = 0.35f;
        const int CrownPart = 10;

        /// <summary>The light in her drum while nobody fights over it (share).</summary>
        const float Dim = 0.5f;

        /// <summary>So much of a beat before a move ends she is already marching, so that the next stroke is one.</summary>
        const float MarchesEarly = 0.35f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.4f), Pale = new Color(0.8f, 0.8f, 0.8f);
        static readonly Color Crimson = new Color(0.62f, 0.16f, 0.22f), Fur = new Color(0.32f, 0.27f, 0.33f);
        static readonly Color Snow = new Color(0.94f, 0.97f, 1f), SnowShade = new Color(0.66f, 0.76f, 0.94f);
        static readonly Color Lamp = new Color(1f, 0.86f, 0.55f);

        readonly List<BossTarget> _seen = new List<BossTarget>(), _targets = new List<BossTarget>();
        DrumCaptainBrain _brain;
        DrumCaptainBody _body;
        Health _health;
        BossProgress _progress;
        StarFlash _glint, _heavy;
        DustCloud _dust;
        HitReel _white;
        BossShatter _shatter;
        BossCrownDrop _crownDrop;
        BossHitZones _zones;
        BossHitZones.Zone _right, _left, _heart;
        Quaternion _turned;
        float _clock, _tapClock, _hopClock, _shine, _rests;
        bool _drumIsDown, _breathless;

        public DrumCaptainBrain Brain => _brain;
        public DrumCaptainConfig Config => _config;
        public Health Health => _health;
        public StarFlash Glint => _glint;

        /// <summary>The red sign of what no blade holds.</summary>
        public StarFlash HeavySign => _heavy;
        public DrumCompany Company => _company;
        public Vector3 Middle => _middle;
        public float Radius => _radius;
        public bool IsBeaten => _brain.Phase == DrumPhase.Beaten;

        /// <summary>And nothing of her is left.</summary>
        public bool IsGone => _shatter != null && _shatter.IsGone;

        /// <summary>She keeps a clasp of the crown: on her own ground, not where she is a guest.</summary>
        public bool KeepsCrownPart { get; set; }

        /// <summary>It has come out of her, and nobody has it yet.</summary>
        public bool HasPendingCrownDrop => _crownDrop != null && !_crownDrop.IsCollected;

        /// <summary>Her drum stands in the snow without her.</summary>
        public bool DrumIsDown => _drumIsDown;

        /// <summary>Players she has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _brain = new DrumCaptainBrain(_config, Flat(_middle), _radius, Flat(transform.position), Flat(transform.forward), Environment.TickCount);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            _body = new DrumCaptainBody(_animator, _clips, _tips);
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Snow, SnowShade, 900);
            _white = new HitReel(_animator.gameObject);
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Lamp, core: 0.3f);
            _right = _zones.Weak("right", "Skin_r", new Vector3(0.54f, 1.12f, 0.59f) * _scale, 0.62f);
            _left = _zones.Weak("left", "Skin_l", new Vector3(-0.54f, 1.12f, 0.59f) * _scale, 0.62f);
            _heart = _zones.Weak("heart", "Torso", new Vector3(0f, 1.62f, 0.2f) * _scale, 0.72f);
            _bar.SetMarks(_config.Stages);
            _bar.Hide();
            PutDrumDown(false);
            _turned = transform.rotation;
            Present(0f);
        }

        void OnDestroy() => _body?.Destroy();

        static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);

        public void Begin()
        {
            int players = _joinManager.Players.Count;
            _health = new Health(BossNumbers.Health(_config.MaxHealth, _config.PartnerHealth, players));
            float left = _progress.Start;
            _health.Set(_health.Max * left);
            _brain.HealthLeft = left;
            _brain.Chain.Set();
            _brain.Pressure = Difficulty.Pressure(players);
            _brain.Tricks = Difficulty.BossTricks;
            _brain.Begin();
            _body.Part("DC_Mantle").enabled = _brain.Stage == 0;
            _bar.Show(_health.Fraction);
        }

        /// <summary>After a wipe: she drums into the pass again, her back to the ground.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _progress.Lost(_health.Fraction);
            _health.Restore();
            _white.Clear();
            if (_shatter != null)
            {
                _shatter.Restore();
            }

            if (_crownDrop != null)
            {
                Destroy(_crownDrop.gameObject);
                _crownDrop = null;
            }

            PutDrumDown(false);
            _body.Part("DC_Mantle").enabled = true;
            _bar.Hide();
            _turned = Quaternion.LookRotation(Ahead);
            Present(0f);
        }

        /// <summary>She was beaten long ago: only her drum is there, and her clasp of the crown if nobody took it.</summary>
        public void BeGone(bool pieceTaken)
        {
            _brain.Beat();
            PutDrumDown(true);
            if (!pieceTaken)
            {
                _crownDrop = BossCrownDrop.Left(_middle, _joinManager.Players, "Drum Captain", CrownPart);
            }

            gameObject.SetActive(false);
        }

        void PutDrumDown(bool down)
        {
            _drumIsDown = down;
            foreach (string part in new[] { "DC_Drum", "DC_Strap", "DC_Skin_r", "DC_Skin_l", "DC_Light_r", "DC_Light_l" })
            {
                _body.Part(part).enabled = !down;
            }

            if (down)
            {
                DrumCaptainBody.Shine(_drumLeft, Dim);
                _drumLeft.transform.SetPositionAndRotation(transform.position + transform.forward * (DrumAhead * _scale) + Vector3.up * (DrumHigh * _scale), transform.rotation);
            }

            _drumLeft.SetActive(down);
        }

        // ---- struck -----------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!_brain.Fighting)
            {
                return false;
            }

            // Which part it was goes by where the blade comes from.
            PlayerController striker = !hit.IsEcho && hit.AttackerIndex >= 0 && hit.AttackerIndex < _joinManager.Players.Count ? _joinManager.Players[hit.AttackerIndex] : null;
            Vector3 from = striker != null ? striker.transform.position : transform.position - hit.Direction * 2f;
            DrumAnswer answer = _brain.Struck(Flat(from), out bool left);
            float taken = BossNumbers.Taken(hit.Damage * _brain.Share(answer)), before = _health.Current;
            bool died = _health.Damage(taken), full = answer == DrumAnswer.Open || answer == DrumAnswer.WrongNote;
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _health.Current, died, boss: true);
            _brain.HealthLeft = _health.Fraction;
            Vector3 skin = _body.SkinAt(left);
            switch (answer)
            {
                case DrumAnswer.Tight:
                    // The beat is hers: the skin throws the blade back, and whoever holds it.
                    _sounds.Play(DrumSound.Tight, skin);
                    ShardBurst.Spawn(_debrisMaterial, skin, Vector3.up * 0.6f - hit.Direction, Color.white, Gold, 10, 6f, 0.13f);
                    _body.Swing(left, 0.6f);
                    if (striker != null)
                    {
                        Vector3 away = from - transform.position;
                        away.y = 0f;
                        striker.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.TightDamage), away.sqrMagnitude > 0.01f ? away.normalized : -hit.Direction, _config.TightKnockback, from: transform.position));
                    }

                    break;
                case DrumAnswer.WrongNote:
                    _sounds.Play(DrumSound.Wrong, skin, 1f, 0.94f + 0.07f * _brain.Notes);
                    SwordSounds.Hit(hit, transform.position, 0.6f);
                    ShardBurst.Spawn(_debrisMaterial, skin, Vector3.up * 0.7f - hit.Direction, Gold, Crimson, 12, 5f, 0.13f);
                    _body.Swing(left, 1.7f);
                    _white.Hit(0f);
                    CameraShake.Add(0.15f);
                    break;
                case DrumAnswer.Open:
                    SwordSounds.Hit(hit, transform.position);
                    _white.Hit(0f);
                    break;
                default:
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: transform.position);
                    _zones.Ring(transform.position + Vector3.up * 1.7f - hit.Direction * 0.7f, hit.Direction);
                    break;
            }

            FloatingText.Spawn(transform.position + Vector3.up * 3.1f, Mathf.RoundToInt(taken).ToString(), full ? hit.DisplayColor : Pale);
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                _brain.Beat();
                _bar.Hide();
                _clock = 0f;
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                CameraShake.Add(0.4f);
                _shatter = BossShatter.Play(gameObject, _debrisMaterial, Crimson, Fur, _body.Length("LetGo"));
                if (KeepsCrownPart)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _middle.y, transform.position.z), _joinManager.Players, "Drum Captain", CrownPart, _body.Length("LetGo") + CrownAfter);
                }
            }

            return false;
        }

        void GhostStruck(DrumRank rank, int index, HitInfo hit)
        {
            int notes = _brain.Notes;
            if (!_brain.BreakOne(rank, index))
            {
                return;
            }

            SwordSounds.Hit(hit, transform.position, 0.8f);
            BossSounds.Do(lib => lib.EchoBreak, _company.transform.position, 0.45f, 1.3f);
            if (_brain.Notes != notes)
            {
                // The row is broken, and she stumbles over it as over a wrong note.
                _sounds.Play(DrumSound.Wrong, _body["Drum"].position, 1f, 0.94f + 0.07f * _brain.Notes);
                _body.Swing(_brain.TrippedLeft, 1.7f);
                CameraShake.Add(0.15f);
            }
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
                _targets.Add(new BossTarget(one.Id, one.Position - Vector3.up * _middle.y, one.Alive, one.Plunging));
                alive += one.Alive ? 1 : 0;
            }

            // A hit makes her flash, but never holds her still: the beat goes on.
            _white.Tick(Time.deltaTime);
            float dt = BossNumbers.Clock(Time.deltaTime);
            _brain.Together = Difficulty.Together(alive);
            _brain.BeyondTwo = Difficulty.BeyondTwo(alive);
            DrumPhase was = _brain.Phase;
            foreach (DrumStrike strike in _brain.Tick(dt, _targets))
            {
                Strike(players[strike.Id], strike);
            }

            Hear(was, dt);
            Present(dt);
            KeepClear(players);
            Stir(dt);
        }

        void Strike(PlayerController player, DrumStrike strike)
        {
            if (_brain.IsOpen)
            {
                // The partner has just parried this very blow.
                return;
            }

            HitsDealt++;
            (float damage, float knockback) = strike.Blow switch
            {
                DrumBlow.Stroke => (_config.StrokeDamage, _config.StrokeKnockback),
                DrumBlow.Downbeat => (_config.DownbeatDamage, _config.DownbeatKnockback),
                DrumBlow.Blast => (_config.BlastDamage, _config.BlastKnockback),
                DrumBlow.Wave => (_config.WaveDamage, _config.WaveKnockback),
                DrumBlow.Ground => (_config.GroundDamage, _config.GroundKnockback),
                DrumBlow.Turn => (_config.TurnDamage, _config.TurnKnockback),
                DrumBlow.Company => (_config.CompanyDamage, _config.CompanyKnockback),
                _ => (_config.AccentDamage, _config.AccentKnockback),
            };
            bool beater = strike.Blow == DrumBlow.Stroke || strike.Blow == DrumBlow.Downbeat || strike.Blow == DrumBlow.Turn;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), new Vector3(strike.Way.x, 0f, strike.Way.y), knockback, parryable: beater, parried: beater ? () => Parried(strike.Blow) : (Action)null, throws: !beater, from: Ground(strike.From)));
        }

        void Parried(DrumBlow blow)
        {
            if (!_brain.Parried(blow))
            {
                // Only the blow is stopped.
                ShardBurst.Spawn(_debrisMaterial, _body.Tip(_brain.Cue.Left), Vector3.up, Gold, Color.white, 6, 4f, 0.12f);
            }
        }

        /// <summary>Nobody stands inside her, nor where she puts her drum at the end.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (!IsGone)
            {
                KeepClear(players, transform.position, _config.BodyRadius);
            }

            if (IsBeaten)
            {
                KeepClear(players, _drumIsDown ? _drumLeft.transform.position : transform.position + transform.forward * (DrumAhead * _scale), 0.75f);
            }
        }

        void KeepClear(IReadOnlyList<PlayerController> players, Vector3 at, float radius)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || player.transform.position.y - _middle.y > _config.BodyHeight)
                {
                    continue;
                }

                Vector3 off = player.transform.position - at;
                off.y = 0f;
                float inside = radius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    player.Shove((off.sqrMagnitude > 0.0004f ? off.normalized : Ahead) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        // ---- the beat, for ears and eyes --------------------------------------------------------------------------------------

        void Hear(DrumPhase was, float dt)
        {
            Vector3 here = transform.position, drum = _body["Drum"].position;
            bool fights = _brain.Fighting;
            if (_brain.Phase != was)
            {
                _clock = 0f;
            }

            if (_brain.IsBreathless != _breathless)
            {
                _breathless = _brain.IsBreathless;
                if (_breathless)
                {
                    BossSounds.Do(lib => lib.WrightBreath, here + Vector3.up * 2f, 0.9f, 1.15f);
                }
            }

            foreach (DrumHand hand in _brain.Drummed)
            {
                bool both = hand == DrumHand.Both;

                // In the roll one can't hear it any more: the banners still show it.
                bool drowned = _brain.IsRolling && _brain.Stage >= _config.RollHides;
                if (!drowned)
                {
                    _sounds.Play(!fights ? DrumSound.Faint : both ? DrumSound.Both : hand == DrumHand.Left ? DrumSound.Left : DrumSound.Right, drum, both ? 1f : 0.9f, rank: both ? SoundRank.BossWarning : SoundRank.Warning);
                }

                if (hand != DrumHand.Left)
                {
                    _body.Swing(false, both ? 1.4f : 1f);
                }

                if (hand != DrumHand.Right)
                {
                    _body.Swing(true, both ? 1.4f : 1f);
                }

                float hard = !fights ? 0.35f : both ? 1f : 0.62f;
                if (_cloth != null)
                {
                    _cloth.Kick(hard);
                }

                Spring(Mathf.RoundToInt(16f * hard), 0.5f * hard);
            }

            foreach (DrumEvent one in _brain.Events)
            {
                switch (one)
                {
                    case DrumEvent.Foot:
                        if (fights && (_brain.Phase == DrumPhase.Marching || _brain.Cue.Take == DrumTake.Stamp))
                        {
                            _sounds.Play(DrumSound.Boot, here, _brain.Cue.Take == DrumTake.Stamp ? 1f : 0.7f, rank: SoundRank.Usual);
                            _dust.Scuff(here, 0.5f, 3, 0.3f);
                        }

                        break;
                    case DrumEvent.Landed:
                        Landed(here);
                        break;
                    case DrumEvent.WaveSent:
                        _sounds.Play(DrumSound.Blast, here, 1f, rank: SoundRank.BossWarning);
                        foreach (DrumWave wave in _brain.Waves)
                        {
                            _dust.Fan(Ground(wave.From) + Vector3.up * 0.7f, new Vector3(wave.Way.x, 0f, wave.Way.y), 32f, _config.BlastReach, 22, 0.62f);
                        }

                        CameraShake.Add(0.45f);
                        break;
                    case DrumEvent.CompanyStep:
                        _sounds.Play(DrumSound.Rank, _middle, 0.9f);
                        CameraShake.Add(0.08f);
                        break;
                    case DrumEvent.LostBeat:
                        _sounds.Play(DrumSound.Lost, drum, 1f, _brain.Phase == DrumPhase.OnKnee ? 1.15f : 1f, SoundRank.BossWarning);
                        BossSounds.Do(lib => lib.ShieldCrack, here, 0.7f);
                        ShardBurst.Spawn(_debrisMaterial, _body["Torso"].position, Vector3.up, Gold, Color.white, 18, 6f, 0.17f);
                        _body.Swing(false, 2f);
                        _body.Swing(true, 2f);
                        CameraShake.Add(0.35f);
                        break;
                    case DrumEvent.FoundBeat:
                        _dust.Ring(Ground(_brain.Position), _config.AccentReach, 26, 0.5f);
                        CameraShake.Add(0.35f);
                        break;
                    case DrumEvent.NewStage:
                        if (_body.Part("DC_Mantle").enabled)
                        {
                            // She throws off the mantle, and marches lighter.
                            _body.Part("DC_Mantle").enabled = false;
                            for (int i = -1; i <= 1; i++)
                            {
                                ShardBurst.Spawn(_debrisMaterial, _body["Torso"].position + transform.right * (0.5f * i), (Vector3.up - Ahead + transform.right * i).normalized, Fur, Crimson, 14, 5f, 0.26f);
                            }
                        }

                        CameraShake.Add(0.3f);
                        break;
                }
            }

            if (_brain.IsRolling)
            {
                // So many strokes that no beat is left in them, louder and louder.
                float grown = Grown;
                _tapClock -= dt;
                if (_tapClock <= 0f)
                {
                    _tapClock = 0.075f;
                    _sounds.Play(DrumSound.Tap, drum, Mathf.Lerp(0.35f, 1f, grown), 0.95f + 0.15f * grown);
                    bool left = Random.value < 0.5f;
                    _body.Swing(left, 0.5f);
                }
            }
        }

        /// <summary>How far the roll has come (0 to 1).</summary>
        float Grown => Mathf.Clamp01((float)((_brain.Clock.Beats - _brain.Cue.Start) / (_brain.Cue.Land - _brain.Cue.Start)));

        void Landed(Vector3 here)
        {
            switch (_brain.Cue.Take)
            {
                case DrumTake.Stroke:
                case DrumTake.AboutTurn:
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.35f, 1.5f);
                    _dust.Fan(here, Ahead, _brain.Cue.Take == DrumTake.Stroke ? 40f : 80f, _config.StrokeReach, 9, 0.34f);
                    CameraShake.Add(0.1f);
                    break;
                case DrumTake.Downbeat:
                    Vector3 at = here + Ahead * _config.DownbeatAhead;
                    BossSounds.Do(lib => lib.StoneSlam, at, 0.8f, 1.1f);
                    _dust.Ring(at, _config.DownbeatRadius, 22, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.1f, Vector3.up, Snow, SnowShade, 14, 5.5f, 0.2f);
                    CameraShake.Add(0.4f);
                    break;
                case DrumTake.Slam:
                    // All of the ground jumps at once.
                    Spring(110, 1.5f);
                    _dust.Ring(here, 3.4f, 24, 0.55f);
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.9f, 0.85f);
                    CameraShake.Add(0.6f);
                    break;
            }
        }

        /// <summary>Snow springs off the ground, all over it.</summary>
        void Spring(int count, float high)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 off = Random.insideUnitCircle * (_radius - 0.4f);
                Vector3 at = _middle + new Vector3(off.x, 0.02f, off.y);
                _dust.Throw(at, at + Vector3.up * (high * Random.Range(0.4f, 1f)), 0.15f + 0.16f * high, 0.34f + 0.1f * high);
            }
        }

        void Stir(float dt)
        {
            _hopClock += dt;
            while (_hopClock > 0.03f)
            {
                _hopClock -= 0.03f;
                if (_brain.IsRolling)
                {
                    // The snow dances, higher and higher.
                    Spring(3 + Mathf.RoundToInt(5f * Grown), 0.15f + 0.7f * Grown);
                }

                foreach (DrumWave wave in _brain.Waves)
                {
                    var way = new Vector3(wave.Way.x, 0f, wave.Way.y);
                    Vector3 across = Vector3.Cross(Vector3.up, way), at = Ground(wave.At);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 foot = at + across * Random.Range(-_config.WaveHalfWidth, _config.WaveHalfWidth) - way * Random.Range(0f, 0.5f);
                        _dust.Throw(foot, foot + way * 0.7f + Vector3.up * Random.Range(0.25f, _config.WaveHeight + 0.35f), 0.52f, 0.42f);
                    }
                }
            }
        }

        // ---- looks ------------------------------------------------------------------------------------------------------------

        Vector3 Ahead => new Vector3(_brain.Facing.x, 0f, _brain.Facing.y);
        Vector3 Ground(Vector2 at) => new Vector3(at.x, _middle.y, at.y);

        void Present(float dt)
        {
            _company.Show(_brain, _middle.y, _config.CompanyRise, _config.CompanyStride, _dust, GhostStruck, dt);
            _clock += dt;
            if (IsBeaten && dt > 0f)
            {
                _company.Farewell(_middle, _radius, transform.position, _clock, _dust, dt);
            }

            if (IsGone)
            {
                return;
            }

            // An about-face is quick, but one sees it.
            _turned = Quaternion.RotateTowards(_turned, Quaternion.LookRotation(Ahead), 900f * dt);
            transform.SetPositionAndRotation(Ground(_brain.Position), _turned);
            Pose(dt);
            bool fights = _brain.Fighting, open = _brain.IsOpen, gathers = _brain.Phase == DrumPhase.Moving && _brain.Cue.Take == DrumTake.Stamp;
            float share = fights ? 1f : Dim;
            _shine = Mathf.MoveTowards(_shine, share, 2.5f * dt);
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 1;
                _body.Shine(left, _brain.IsTight && !gathers, !fights || _brain.IsLoose(left), dt > 0f ? _shine : share, dt);
            }

            _body.Part("DC_Heart").enabled = open || gathers || IsBeaten;
            Vector3 fist = _body[_brain.Cue.Left ? "Hand_l" : "Hand_r"].position;
            ParryCue.Show(_glint, _body.Tip(_brain.Cue.Left), BossNumbers.RealTime(_brain.TimeToParry), from: fist);
            WarnOfHeavy();
            if (IsBeaten && !_drumIsDown && _clock >= SetsDown)
            {
                PutDrumDown(true);
                _sounds.Play(DrumSound.Down, _drumLeft.transform.position);
                _dust.Ring(_drumLeft.transform.position + Vector3.down * 0.4f, 1.2f, 16, 0.4f);
            }
        }

        /// <summary>The red sign: over her raised arms, on the skin that points at somebody, on the snow that comes.</summary>
        void WarnOfHeavy()
        {
            float soonest = -1f;
            Vector3 at = Vector3.zero;
            foreach (BossTarget target in _targets)
            {
                float time = _brain.TimeToHeavy(target, out Vector2? wave);
                if (time <= 0f || soonest > 0f && time >= soonest)
                {
                    continue;
                }

                soonest = time;
                if (wave.HasValue)
                {
                    at = Ground(wave.Value) + Vector3.up;
                }
                else if (_brain.Phase == DrumPhase.Moving && _brain.Cue.Take == DrumTake.Broadside)
                {
                    bool left = Vector3.Dot(transform.right, target.Position - (transform.position - Vector3.up * _middle.y)) < 0f;
                    at = _body.SkinAt(left) + transform.right * (left ? -0.35f : 0.35f);
                }
                else
                {
                    at = (_body.Tip(false) + _body.Tip(true)) * 0.5f + Vector3.up * 0.25f;
                }
            }

            ParryCue.ShowHeavy(_heavy, at, BossNumbers.RealTime(Mathf.Max(0f, soonest)));
        }

        /// <summary>Two beats of the marching takes from the beat of the bar.</summary>
        float InStep => (float)(_brain.Clock.Beats - Math.Floor(_brain.Clock.Beats / 2d) * 2d) * DrumCaptainBody.Beat;

        void Pose(float dt)
        {
            float time = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case DrumPhase.Waiting:
                    _body.Loop("Tired", InStep, 0.3f, dt);
                    break;
                case DrumPhase.Halting:
                    _body.Take("Halt", time, 0.1f, dt);
                    break;
                case DrumPhase.Marching:
                    March(dt);
                    break;
                case DrumPhase.Moving:
                    if (_brain.Cue.Take != DrumTake.Stamp && _brain.Clock.Beats > _brain.MoveEnds - MarchesEarly && _brain.Clock.Beats > _brain.Cue.Land + 0.3d)
                    {
                        March(dt);
                    }
                    else
                    {
                        Act(_brain.Cue, dt);
                    }

                    break;
                case DrumPhase.OutOfStep:
                    if (time < _body.Length("Lost"))
                    {
                        _body.Take("Lost", time, 0.05f, dt);
                    }
                    else
                    {
                        _body.Loop("Reel", time - _body.Length("Lost"), 0.1f, dt);
                    }

                    break;
                case DrumPhase.OnKnee:
                    if (time < _body.Length("Parried"))
                    {
                        _body.Take("Parried", time, 0.05f, dt);
                    }
                    else
                    {
                        _body.Loop("Knee", time - _body.Length("Parried"), 0.1f, dt);
                    }

                    break;
                default:
                    _body.Take("LetGo", _clock, Fade, dt);
                    break;
            }
        }

        void March(float dt)
        {
            string trip = _brain.TrippedLeft ? "TripL" : "TripR";
            if (_brain.SinceTrip < _body.Length(trip))
            {
                _body.Take(trip, _brain.SinceTrip, 0.05f, dt);
                return;
            }

            _body.Loop(_brain.IsStepping && _brain.Phase == DrumPhase.Marching ? "March" : "Mark", InStep, Fade, dt);
            _rests = Mathf.MoveTowards(_rests, Resting, 5f * dt);
            _body.KeepBar(_brain.Clock, _rests);
        }

        /// <summary>Out of breath she lets both beaters lie on the skins, but for the one stroke that is left of a bar (0 to 1).</summary>
        float Resting
        {
            get
            {
                if (!_brain.IsBreathless)
                {
                    return 0f;
                }

                float inBar = (float)(_brain.Clock.Beats % BeatClock.BeatsInBar);
                return Mathf.SmoothStep(0f, 1f, (Mathf.Min(inBar, BeatClock.BeatsInBar - inBar) - 0.5f) / 0.4f);
            }
        }

        void Act(DrumCue cue, float dt)
        {
            (string take, float lands) = cue.Take switch
            {
                DrumTake.Stroke => (cue.Left ? "StrokeL" : "StrokeR", 1f),
                DrumTake.AboutTurn => (cue.Left ? "AboutTurnL" : "AboutTurn", 1f),
                DrumTake.Call => (cue.Left ? "CallL" : "Call", 1f),
                DrumTake.Slam => ("Slam", 1f),
                DrumTake.Rise => ("Rise", 1f),
                _ => (cue.Take.ToString(), 2f), // Downbeat, Broadside, Face, Find
            };
            float since = (float)(_brain.Clock.Beats - cue.Start), long_ = (float)(cue.Land - cue.Start);
            if (cue.Take == DrumTake.Stamp)
            {
                _body.Loop("Stamp", InStep, Fade, dt);
            }
            else if (cue.Take == DrumTake.Roll)
            {
                _body.Loop("Roll", since * _brain.Clock.BeatLength, Fade, dt);
            }
            else
            {
                // Up to its landing it takes as long as the beats give it, and after that it swings out at the beat's pace.
                float beats = since < long_ ? since / long_ * lands : lands + since - long_;
                _body.Take(take, beats * DrumCaptainBody.Beat, cue.Take == DrumTake.Stroke ? 0.07f : Fade, dt);
            }
        }

        void LateUpdate()
        {
            bool there = _brain.Fighting, open = _brain.IsOpen || there && _brain.Move == DrumMove.Gather;
            _right.Kind = Skin(there, open, false);
            _left.Kind = Skin(there, open, true);
            _heart.Kind = !there ? (BodyZoneKind?)null : open ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _heart.Wide = there && _brain.IsOpen;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }

        BodyZoneKind? Skin(bool there, bool open, bool left) => !there || open ? (BodyZoneKind?)null : _brain.IsLoose(left) ? BodyZoneKind.Open : BodyZoneKind.Shielded;
    }
}
