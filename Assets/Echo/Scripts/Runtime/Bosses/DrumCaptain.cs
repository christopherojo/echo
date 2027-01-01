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
    public sealed class DrumCaptain : MonoBehaviour, IHittable, IBossNotice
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

        [Tooltip("The dark on the ground under what is in the air: snowballs, and she herself. None: none is laid.")]
        [SerializeField] Material _shade;
        [SerializeField] BossBar _bar;

        const float Fade = 0.12f;

        // In her last take she sets the drum down here (s), this far ahead of her and this high (m in the model).
        const float SetsDown = 4.73f, DrumAhead = 0.86f, DrumHigh = 0.39f;

        // Moments of her takes that are held (s): one beater high up, both arms low, both arms wide, bent down to set the drum down.
        const float OneUp = 0.75f, ArmsLow = 3.6f, ArmsWide = 1.35f, BendsDown = 4.1f;

        /// <summary>After so much of a beat her arms are up in the hush.</summary>
        const float HushAt = 0.7f;

        /// <summary>The splinters of the players' echoes circle this far out (m).</summary>
        const float SplintersOut = 1.55f;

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
        BossStrain _strain;
        DrumCaptainLimbs _limbs;
        DrumCaptainEcho _echo;
        DrumCaptainStorm _storm;
        FallShade _fallShade;
        Quaternion _turned, _drumTurn = Quaternion.identity;
        float _clock, _tapClock, _hopClock, _shine, _rests, _headTurn;
        int _ballsHome;
        bool _drumIsDown, _breathless, _bare, _hushed, _rushes, _rolls;

        /// <summary>What just happened in the fight, once for each: for the stands, the music and the camera.</summary>
        public event Action<DrumEvent> Happened;

        public DrumCaptainBrain Brain => _brain;
        public DrumCaptainConfig Config => _config;

        /// <summary>Her head, for whoever wants to look her in the face.</summary>
        public Transform Eye => _body["Head"];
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

        /// <summary>Her echo, in violet light.</summary>
        public DrumCaptainEcho Echo => _echo;

        /// <summary>What the players' echoes have left on her.</summary>
        public BossStrain Strain => _strain;

        /// <summary>Players she has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _brain = new DrumCaptainBrain(_config, Flat(_middle), _radius, Flat(transform.position), Flat(transform.forward), Environment.TickCount);
            _health = new Health(_config.MaxHealth);
            _progress = new BossProgress(_config.Stages);
            _body = new DrumCaptainBody(_animator, _clips, _tips);
            _limbs = new DrumCaptainLimbs(_animator.transform, _tips);

            // Before anything is added to her: it is a copy of what is there.
            _strain = BossStrain.On(_body["Torso"], SplintersOut, () => _joinManager.Players.Count);
            _echo = new DrumCaptainEcho(transform.parent, _animator, _body, _tips, _glintMaterial, _strain);
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _heavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            _dust = new DustCloud(transform.parent, _debrisMaterial, Snow, SnowShade, 900);
            _storm = new DrumCaptainStorm(_brain, _config, _sounds, transform.parent, _middle, _radius, _dust, _debrisMaterial, _shade, _glintMaterial);
            _fallShade = _shade != null ? new FallShade(_shade, "Drum Captain Shade") : null;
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

        void OnDestroy()
        {
            _body?.Destroy();
            _echo?.Destroy();
            _storm?.Destroy();
            _fallShade?.Remove();
        }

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
            _brain.Plain = BossChain.Singly;

            // Where she is a guest nobody sits round her ground.
            _brain.Crowd = _cloth != null;
            _strain.Clear();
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
            ClearAway();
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

        /// <summary>Whatever hung in the air or stood beside her goes: a new try, or her end.</summary>
        void ClearAway()
        {
            _strain.Clear();
            _echo.Clear();
            _storm.Clear();
            _fallShade?.Hide();
        }

        void PutDrumDown(bool down)
        {
            _drumIsDown = down;
            TakeDrumOff(down);
            if (down)
            {
                _drumLeft.transform.SetPositionAndRotation(transform.position + transform.forward * (DrumAhead * _scale) + Vector3.up * (DrumHigh * _scale), transform.rotation);
            }
        }

        /// <summary>The drum she carries, or the one that stands by itself.</summary>
        void TakeDrumOff(bool off)
        {
            _bare = off;
            foreach (string part in new[] { "DC_Drum", "DC_Strap", "DC_Skin_r", "DC_Skin_l", "DC_Light_r", "DC_Light_l" })
            {
                _body.Part(part).enabled = !off;
            }

            if (off)
            {
                DrumCaptainBody.Shine(_drumLeft, Dim);
                _drumTurn = _turned;
            }

            _drumLeft.SetActive(off);
        }

        /// <summary>While she leaps the drum lies where the brain says, and rolls after her.</summary>
        void ShowDrum(float dt)
        {
            if (_brain.IsBare != _bare)
            {
                TakeDrumOff(_brain.IsBare);
            }

            if (!_bare)
            {
                return;
            }

            float high = DrumHigh * _scale, gone = _brain.DrumGone;
            if (gone > 0f)
            {
                _drumTurn = Quaternion.RotateTowards(_drumTurn, Quaternion.LookRotation(Flat3(_brain.DrumWay)), 400f * dt);
            }

            _drumLeft.transform.SetPositionAndRotation(Ground(_brain.DrumPlace) + Vector3.up * high, _drumTurn * Quaternion.AngleAxis(gone / high * Mathf.Rad2Deg, Vector3.right));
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
            DrumAnswer answer = _brain.Struck(Flat(from), out bool left, hit.IsEcho);
            bool full = answer == DrumAnswer.Open || answer == DrumAnswer.WrongNote;
            float before = _health.Current, taken = Hurt(hit.Damage * _brain.Share(answer));
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _health.Current, _health.IsDead, boss: true);
            _strain.Strike(hit);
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
            Weigh();
            return false;
        }

        /// <summary>It goes off her health, but no further than she lets it now; what it really took.</summary>
        float Hurt(float damage)
        {
            float taken = Mathf.Min(BossNumbers.Taken(damage), _brain.MostTaken * _health.Max);
            _health.Damage(taken);
            _brain.HealthLeft = _health.Fraction;
            return taken;
        }

        /// <summary>The bar after a blow, and her end when it was the last.</summary>
        void Weigh()
        {
            _bar.Show(_health.Fraction);
            if (_health.IsDead)
            {
                _brain.Beat();
                _bar.Hide();
                ClearAway();
                TakeDrumOff(false);
                _clock = 0f;
                SoundPlayer.PlayCue(lib => lib.GuardDisarm, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
                CameraShake.Add(0.4f);
                _shatter = BossShatter.Play(gameObject, _debrisMaterial, Crimson, Fur, _body.Length("LetGo"));
                if (KeepsCrownPart)
                {
                    _crownDrop = BossCrownDrop.Spawn(new Vector3(transform.position.x, _middle.y, transform.position.z), _joinManager.Players, "Drum Captain", CrownPart, _body.Length("LetGo") + CrownAfter);
                }
            }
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
                _targets.Add(new BossTarget(one.Id, one.Position - Vector3.up * _middle.y, one.Alive, one.Plunging, one.Drinking));
                alive += one.Alive ? 1 : 0;
            }

            // A hit makes her flash, but never holds her still: the beat goes on.
            _white.Tick(Time.deltaTime);
            float dt = BossNumbers.Clock(Time.deltaTime, Tell);
            _brain.Together = Difficulty.Together(alive);
            _brain.BeyondTwo = Difficulty.BeyondTwo(alive);
            if (_echo.IsBroken)
            {
                _brain.BreakEcho();
            }

            if (_strain.IsDue && _brain.GiveWay())
            {
                _strain.Spend();
            }

            DrumPhase was = _brain.Phase;
            foreach (DrumStrike strike in _brain.Tick(dt, _targets))
            {
                Strike(players[strike.Id], strike);
            }

            Hear(was, dt);
            Present(dt);
            _storm.Push(players, dt);
            _storm.Show(_targets, Tell, dt);
            ShowEcho(dt);
            KeepClear(players);
            Stir(dt);
        }

        /// <summary>
        /// On the hardest level her time runs faster, but never so fast that her shortest wind-up, one beat, is too short. Always reckoned
        /// with that one, so that the beat stays even (s).
        /// </summary>
        float Tell => _brain.Clock.BeatLength;

        void ShowEcho(float dt)
        {
            float heavy = 0f;
            foreach (BossTarget target in _targets)
            {
                float time = _brain.EchoTimeToHeavy(target);
                heavy = time > 0f && (heavy <= 0f || time < heavy) ? time : heavy;
            }

            _echo.Show(_brain, _middle.y, heavy, Tell, dt);
        }

        void Strike(PlayerController player, DrumStrike strike)
        {
            if (_brain.IsOpen || strike.ByEcho && !_brain.EchoIsThere)
            {
                // The partner has just parried this very blow, or broken the echo that struck it.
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
                DrumBlow.Snowball => (_config.SnowballDamage, _config.SnowballKnockback),
                DrumBlow.Rush => (_config.RushDamage, _config.RushKnockback),
                DrumBlow.Landing => (_config.LeapDamage, _config.LeapKnockback),
                DrumBlow.Drum => (_config.DrumDamage, _config.DrumKnockback),
                _ => (_config.AccentDamage, _config.AccentKnockback),
            };
            bool beater = strike.Blow == DrumBlow.Stroke || strike.Blow == DrumBlow.Downbeat || strike.Blow == DrumBlow.Turn;
            bool ball = strike.Blow == DrumBlow.Snowball;
            damage *= strike.ByEcho ? _config.EchoDamage : 1f;
            int hurt = player.HitsTaken;
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(damage), new Vector3(strike.Way.x, 0f, strike.Way.y), knockback, parryable: beater || ball, parried: beater || ball ? () => Parried(strike) : (Action)null, throws: !beater && !ball, from: Ground(strike.From)));
            if (player.HitsTaken != hurt)
            {
                _brain.Caught();
            }
        }

        void Parried(DrumStrike strike)
        {
            if (strike.Ball != null)
            {
                if (_brain.SendBack(strike.Ball))
                {
                    _storm.SentBack(_storm.PlaceOf(strike.Ball));
                }

                return;
            }

            if (strike.ByEcho)
            {
                BossSounds.Do(lib => lib.EchoBreak, _echo.Chest);
                _echo.Break();
                _brain.BreakEcho();
                return;
            }

            if (!_brain.Parried(strike.Blow))
            {
                // Only the blow is stopped.
                ShardBurst.Spawn(_debrisMaterial, _body.Tip(_brain.Cue.Left), Vector3.up, Gold, Color.white, 6, 4f, 0.12f);
            }
        }

        /// <summary>Nobody stands inside her, nor where she puts her drum at the end.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (!IsGone && _brain.Height < 0.6f)
            {
                KeepClear(players, transform.position, _config.BodyRadius);
            }

            if (_brain.IsBare && _brain.DrumGone <= 0f)
            {
                // As long as it stands there; on its way it runs over them instead.
                KeepClear(players, _drumLeft.transform.position, 0.75f);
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
                Happened?.Invoke(one);
                switch (one)
                {
                    case DrumEvent.Foot:
                        _storm.Swell();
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
                    default:
                        HearMore(one, here);
                        break;
                }
            }

            for (; _ballsHome > 0; _ballsHome--)
            {
                // Not while her events are read: this may be the end of her.
                float taken = IsBeaten ? 0f : Hurt(_config.SnowballBackDamage);
                if (taken > 0f)
                {
                    FloatingText.Spawn(here + Vector3.up * 3.1f, Mathf.RoundToInt(taken).ToString(), Gold);
                    Weigh();
                }
            }

            if (_brain.IsRolling || Greets)
            {
                // So many strokes that no beat is left in them, louder and louder.
                float grown = Greets ? 0.5f : Grown;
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

        /// <summary>One short roll for the stands before the first bar.</summary>
        bool Greets => _brain.Phase == DrumPhase.Halting && _brain.PhaseTime >= _config.HaltRolls;

        /// <summary>What she does besides her drumming.</summary>
        void HearMore(DrumEvent one, Vector3 here)
        {
            Vector3 chest = here + Vector3.up * 2f;
            switch (one)
            {
                case DrumEvent.Greet:
                    BossSounds.Do(lib => lib.WingSweep, chest, 0.6f, 1.25f);
                    break;
                case DrumEvent.Taunt:
                    _sounds.Play(DrumSound.Taunt, chest, 1f);
                    break;
                case DrumEvent.Bow:
                    BossSounds.Do(lib => lib.WingSweep, chest, 0.5f, 1.4f);
                    break;
                case DrumEvent.Rage:
                    _sounds.Play(DrumSound.Boot, here, 1f, 0.85f);
                    _sounds.Play(DrumSound.Rage, chest, rank: SoundRank.BossWarning);
                    CameraShake.Add(0.2f);
                    break;
                case DrumEvent.TornLoose:
                    // She has had enough, and shakes them all off.
                    ShardBurst.Spawn(_debrisMaterial, chest, Vector3.up, Gold, Crimson, 26, 8f, 0.2f);
                    _dust.Ring(here, 3f, 26, 0.5f);
                    BossSounds.Warn(lib => lib.StoneSlam, here, 0.8f, 1.25f);
                    CameraShake.Add(0.4f);
                    break;
                case DrumEvent.Gust:
                    _storm.Burst(here);
                    break;
                case DrumEvent.SnowballBack:
                    _ballsHome++;
                    ShardBurst.Spawn(_debrisMaterial, chest, Vector3.up, Snow, SnowShade, 24, 7f, 0.26f);
                    _sounds.Play(DrumSound.Wrong, _body["Drum"].position, 1f, 0.94f + 0.07f * _brain.Notes);
                    _body.Swing(_brain.TrippedLeft, 1.7f);
                    _white.Hit(0f);
                    CameraShake.Add(0.3f);
                    break;
                case DrumEvent.EchoComes:
                    BossSounds.Warn(lib => lib.EchoRush, chest, 0.8f);
                    break;
                case DrumEvent.EchoStrikes:
                    EchoLanded();
                    break;
                case DrumEvent.Mounts:
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.5f, 1.4f);
                    _dust.Scuff(Ground(_brain.Position), 1f, 8, 0.4f);
                    break;
                case DrumEvent.Leaps:
                    BossSounds.Warn(lib => lib.WingSweep, chest, 0.9f, 0.8f);
                    break;
            }
        }

        void EchoLanded()
        {
            DrumCue cue = _brain.EchoCue;
            Vector3 at = Ground(_brain.EchoPosition), ahead = Flat3(_brain.EchoFacing);
            BossSounds.Do(lib => lib.EchoRush, at + Vector3.up * 1.5f, 0.45f, 1.35f);
            BossSounds.Do(lib => lib.StoneSlam, at, 0.4f, 1.4f);
            switch (cue.Take)
            {
                case DrumTake.Downbeat:
                    _dust.Ring(at + ahead * _config.DownbeatAhead, _config.DownbeatRadius, 18, 0.45f);
                    break;
                case DrumTake.Broadside:
                    Vector3 right = Vector3.Cross(Vector3.up, ahead);
                    _dust.Fan(at + Vector3.up * 0.7f, right, 32f, _config.BlastReach, 14, 0.5f);
                    _dust.Fan(at + Vector3.up * 0.7f, -right, 32f, _config.BlastReach, 14, 0.5f);
                    break;
                default:
                    _dust.Fan(at, ahead, cue.Take == DrumTake.Stroke ? 40f : 80f, cue.Take == DrumTake.Stroke ? _config.StrokeReach : _config.TurnReach, 8, 0.32f);
                    break;
            }
        }

        /// <summary>How far the roll has come (0 to 1).</summary>
        float Grown => Mathf.Clamp01((float)((_brain.Clock.Beats - _brain.Cue.Start) / (_brain.Cue.Land - _brain.Cue.Start)));

        void Landed(Vector3 here)
        {
            DrumTake take = _brain.Landed.Take;
            switch (take)
            {
                case DrumTake.Stroke:
                case DrumTake.AboutTurn:
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.35f, 1.5f);
                    _dust.Fan(here, Ahead, take == DrumTake.Stroke ? 40f : 80f, take == DrumTake.Stroke ? _config.StrokeReach : _config.TurnReach, 9, 0.34f);
                    CameraShake.Add(0.1f);
                    break;
                case DrumTake.Sign:
                    // Her beaters knock together, over everybody's heads.
                    _sounds.Play(DrumSound.Beaters, here + Vector3.up * 3f, rank: SoundRank.BossWarning);
                    ShardBurst.Spawn(_debrisMaterial, (_body.Tip(false) + _body.Tip(true)) * 0.5f, Vector3.up, Gold, Color.white, 12, 5f, 0.13f);
                    break;
                case DrumTake.Rush:
                    BossSounds.Do(lib => lib.StoneSlam, here, 0.6f, 1.2f);
                    _dust.Fan(here, Ahead, 50f, 3.4f, 20, 0.5f);
                    CameraShake.Add(0.25f);
                    break;
                case DrumTake.Leap:
                    _sounds.Play(DrumSound.LeapLand, here);
                    _dust.Ring(Ground(_brain.Position), _config.LeapRadius, 30, 0.55f);
                    ShardBurst.Spawn(_debrisMaterial, Ground(_brain.Position) + Vector3.up * 0.1f, Vector3.up, Snow, SnowShade, 20, 6.5f, 0.22f);
                    CameraShake.Add(0.55f);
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
            StirMore(dt);
            _hopClock += dt;
            while (_hopClock > 0.03f)
            {
                _hopClock -= 0.03f;
                if (_brain.IsRolling)
                {
                    // The snow dances, higher and higher.
                    Spring(3 + Mathf.RoundToInt(5f * Grown), 0.15f + 0.7f * Grown);
                }

                if (_rushes)
                {
                    _dust.Scuff(transform.position, 0.8f, 2, 0.5f);
                }

                if (_brain.DrumGone > 0f && _brain.IsBare)
                {
                    _dust.Scuff(Ground(_brain.DrumPlace), 0.5f, 1, 0.42f);
                }

                foreach (DrumWave wave in _brain.Waves)
                {
                    Vector3 way = Flat3(wave.Way);
                    Vector3 across = Vector3.Cross(Vector3.up, way), at = Ground(wave.At);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 foot = at + across * Random.Range(-_config.WaveHalfWidth, _config.WaveHalfWidth) - way * Random.Range(0f, 0.5f);
                        _dust.Throw(foot, foot + way * 0.7f + Vector3.up * Random.Range(0.25f, _config.WaveHeight + 0.35f), 0.52f, 0.42f);
                    }
                }
            }
        }

        /// <summary>The snow that is drawn to her before the gale, runs with her rush, and is pressed away where she comes down.</summary>
        void StirMore(float dt)
        {
            DrumTake take = _brain.Phase == DrumPhase.Moving ? _brain.Cue.Take : DrumTake.Stroke;
            float since = (float)(_brain.Clock.Beats - _brain.Cue.Start);
            if (take == DrumTake.Whirl)
            {
                _storm.DrawIn(transform.position, since, dt);
            }

            bool rushes = take == DrumTake.Rush && since >= 1f && since < 2f;
            if (rushes && !_rushes)
            {
                BossSounds.Do(lib => lib.WingSweep, transform.position + Vector3.up * 1.5f, 1f, 0.9f);
            }

            _rushes = rushes;
            bool rolls = _brain.DrumGone > 0f && _brain.IsBare;
            if (rolls && !_rolls)
            {
                _sounds.Play(DrumSound.Rolls, Ground(_brain.DrumPlace));
            }

            _rolls = rolls;
            if (_brain.IsFlying)
            {
                float near = Mathf.Clamp01(since / 2f);
                _dust.Gust(Ground(_brain.LeapsTo), _config.LeapRadius, near, dt);
                _fallShade?.Lay(Ground(_brain.LeapsTo) + Vector3.up * 1.2f, 3f, _config.LeapRadius * Mathf.Lerp(0.35f, 1f, near));
            }
            else
            {
                _fallShade?.Hide();
            }
        }

        // ---- looks ------------------------------------------------------------------------------------------------------------

        static Vector3 Flat3(Vector2 way) => new Vector3(way.x, 0f, way.y);
        Vector3 Ahead => Flat3(_brain.Facing);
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
            transform.SetPositionAndRotation(Ground(_brain.Position) + Vector3.up * _brain.Height, _turned);
            if (!IsBeaten)
            {
                ShowDrum(dt);
            }

            Pose(dt);
            bool fights = _brain.Fighting, open = _brain.IsOpen, gathers = _brain.Phase == DrumPhase.Moving && _brain.Cue.Take == DrumTake.Stamp;
            float share = fights ? 1f : Dim;
            _shine = Mathf.MoveTowards(_shine, share, 2.5f * dt);
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 1;
                _body.Shine(left, _brain.IsTight && !gathers, !fights || _brain.IsLoose(left), dt > 0f ? _shine : share, dt);
            }

            _body.Part("DC_Heart").enabled = open || gathers || IsBeaten || _brain.IsBare;
            Vector3 fist = _body[_brain.Cue.Left ? "Hand_l" : "Hand_r"].position;
            ParryCue.Show(_glint, _body.Tip(_brain.Cue.Left), BossNumbers.RealTime(_brain.TimeToParry, Tell), from: fist);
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
                else if (_brain.Phase == DrumPhase.Moving && _brain.Cue.Take == DrumTake.Rush)
                {
                    at = _body["Drum"].position + Ahead * 0.8f + Vector3.up * 0.3f;
                }
                else
                {
                    at = (_body.Tip(false) + _body.Tip(true)) * 0.5f + Vector3.up * 0.25f;
                }
            }

            ParryCue.ShowHeavy(_heavy, at, BossNumbers.RealTime(Mathf.Max(0f, soonest), Tell));
        }

        /// <summary>Two beats of the marching takes from the beat of the bar.</summary>
        float InStep => DrumCaptainBody.InStep(_brain.Clock);

        void Pose(float dt)
        {
            float time = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case DrumPhase.Waiting:
                    _body.Loop("Tired", InStep, 0.3f, dt);
                    break;
                case DrumPhase.Halting:
                    Halt(time, dt);
                    break;
                case DrumPhase.Marching when _brain.Show != DrumShow.None:
                    ShowOff(dt);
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

            // Her eyes go before her body, but only until the first bar begins.
            float look = _brain.Phase == DrumPhase.Halting ? LookAt() * Mathf.SmoothStep(0f, 1f, (time - 0.25f) / 0.6f) : 0f;
            _headTurn = Mathf.MoveTowards(_headTurn, look, 300f * dt);
            if (Mathf.Abs(_headTurn) > 0.1f)
            {
                _limbs.TurnHead(_headTurn);
            }
        }

        /// <summary>How far to her right whoever is nearest stands, as far as a neck goes (degrees).</summary>
        float LookAt()
        {
            float least = float.MaxValue, turn = 0f;
            foreach (BossTarget target in _targets)
            {
                Vector3 off = target.Position - (transform.position - Vector3.up * _middle.y);
                off.y = 0f;
                if (target.Alive && off.sqrMagnitude > 0.04f && off.sqrMagnitude < least)
                {
                    least = off.sqrMagnitude;
                    turn = Mathf.Clamp(Vector3.SignedAngle(transform.forward, off, Vector3.up), -80f, 80f);
                }
            }

            return turn;
        }

        /// <summary>She listens, and her head goes round; then all of her; a beater goes up for the stands, and one short roll.</summary>
        void Halt(float time, float dt)
        {
            if (time < _config.HaltTurns)
            {
                // In its second half the take looks round by itself: here she looks at somebody.
                _body.Take("Halt", Mathf.Min(time, 0.85f), 0.1f, dt);
            }
            else if (time < _config.HaltGreets)
            {
                _body.Take("Face", time - _config.HaltTurns, 0.08f, dt);
            }
            else if (time < _config.HaltRolls)
            {
                _body.Take("LetGo", Mathf.Lerp(0.33f, OneUp, (time - _config.HaltGreets) / 0.35f), 0.15f, dt);
            }
            else
            {
                _body.Loop("Roll", time - _config.HaltRolls, 0.15f, dt);
            }
        }

        /// <summary>For the stands: what she does between two rows.</summary>
        void ShowOff(float dt)
        {
            float at = _brain.ShowBeats;
            switch (_brain.Show)
            {
                case DrumShow.Taunt when at >= 1f:
                    // And then a beater straight at them.
                    _body.Take("Call", Mathf.Min(at - 1f, 0.95f) * DrumCaptainBody.Beat, 0.12f, dt);
                    break;
                case DrumShow.Taunt:
                    _body.Take("Face", ArmsWide, 0.15f, dt);
                    _limbs.Lean(Ahead, -11f * Mathf.Sin(Mathf.PI * at));
                    break;
                case DrumShow.Bow:
                    _body.Take("Face", ArmsWide, 0.18f, dt);
                    _limbs.Lean(Ahead, 42f * Mathf.SmoothStep(0f, 1f, at / 0.6f) * Mathf.SmoothStep(1f, 0f, (at - 1.3f) / 0.6f));
                    break;
                default:
                    _body.Loop("Stamp", InStep, Fade, dt);
                    _limbs.Lean(Ahead, 7f * Mathf.Clamp01(at * 3f));
                    _limbs.TurnHead(16f * Mathf.Sin(at * Mathf.PI * 4f));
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
            float since = (float)(_brain.Clock.Beats - cue.Start);
            _hushed = cue.Take == DrumTake.Hush || _hushed && cue.Take == DrumTake.Slam;
            switch (cue.Take)
            {
                case DrumTake.Stamp:
                case DrumTake.Sign:
                    _body.Loop("Stamp", InStep, Fade, dt);
                    break;
                case DrumTake.Roll:
                    _body.Loop("Roll", since * _brain.Clock.BeatLength, Fade, dt);
                    break;
                case DrumTake.Hush:
                    _body.Take("Slam", Mathf.Min(since, HushAt) * DrumCaptainBody.Beat, Fade, dt);
                    break;
                case DrumTake.Whirl:
                    // Round over her head, faster and faster.
                    _body.Take("LetGo", OneUp, 0.15f, dt);
                    _limbs.TurnArm(false, Quaternion.AngleAxis(720f * since * since, Vector3.up) * Quaternion.AngleAxis(26f * Mathf.Clamp01(since * 4f), transform.right));
                    break;
                case DrumTake.Rush:
                    Rush(since, dt);
                    break;
                case DrumTake.Twirl:
                    Twirl(since, dt);
                    break;
                case DrumTake.Mount when since < DrumCaptainBrain.SetDownAt:
                    _body.Take("LetGo", Mathf.Lerp(BendsDown, SetsDown, since / DrumCaptainBrain.SetDownAt), 0.1f, dt);
                    break;
                case DrumTake.Mount:
                    _body.Loop("Mark", InStep, 0.1f, dt);
                    break;
                case DrumTake.Perch:
                    _body.Take("Face", ArmsWide, 0.15f, dt);
                    _limbs.Lean(Ahead, -8f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(since)));
                    break;
                default:
                    (string take, float time) = DrumCaptainBody.TakeOf(cue, _brain.Clock.Beats);

                    // She has turned to them already in the first bar, and after a hush her arms are up already.
                    time = _brain.Move == DrumMove.Face ? Mathf.Max(time, 0.24f) : _hushed ? Mathf.Max(time, HushAt * DrumCaptainBody.Beat) : time;
                    _body.Take(take, time, cue.Take == DrumTake.Stroke ? 0.07f : Fade, dt);
                    _limbs.Strike(cue, _brain.Clock.Beats, Ahead, _middle.y + _brain.Height);
                    break;
            }
        }

        /// <summary>One beat bent low behind her drum, one beat at a run, leaning into it.</summary>
        void Rush(float since, float dt)
        {
            if (since < 1f)
            {
                _body.Take("LetGo", Mathf.Lerp(ArmsLow, BendsDown, since * 1.4f), Fade, dt);
                _limbs.Lean(Ahead, 9f * since);
                return;
            }

            _body.Loop("March", since * 3f * DrumCaptainBody.Beat, 0.08f, dt);
            _limbs.Lean(Ahead, 22f * Mathf.SmoothStep(1f, 0f, (since - 2f) / 0.4f));
        }

        /// <summary>Behind her back the beaters go round for a beat, and then nothing moves at all.</summary>
        void Twirl(float since, float dt)
        {
            float back = Mathf.SmoothStep(0f, 1f, since / 0.3f) * Mathf.SmoothStep(1f, 0f, (since - 1.75f) / 0.25f);
            _body.Take("LetGo", ArmsLow, Fade, dt);
            _limbs.Lean(Ahead, -6f * back);
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 1;
                _limbs.TurnArm(left, Quaternion.AngleAxis(68f * back, transform.right));
                _limbs.Twirl(left, transform.right, 1080f * Mathf.SmoothStep(0f, 1f, since) * (left ? -1f : 1f));
            }
        }

        void LateUpdate()
        {
            bool there = _brain.Fighting, open = _brain.IsOpen || there && (_brain.Move == DrumMove.Gather || _brain.IsBare);
            _right.Kind = Skin(there, open, false);
            _left.Kind = Skin(there, open, true);
            _heart.Kind = !there ? (BodyZoneKind?)null : open ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _heart.Wide = there && _brain.IsOpen;
            _zones.Tick(_health.Fraction, _joinManager.Players);
        }

        BodyZoneKind? Skin(bool there, bool open, bool left) => !there || open ? (BodyZoneKind?)null : _brain.IsLoose(left) ? BodyZoneKind.Open : BodyZoneKind.Shielded;
    }
}
