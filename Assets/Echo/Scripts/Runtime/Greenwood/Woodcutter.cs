using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Greenwood
{
    /// <summary>
    /// The woodcutter's echo in the scene: runs the <see cref="WoodcutterBrain"/>, poses the model from its takes and hits
    /// through the players' normal defence. No mark on the ground says where the axe goes (D49): his body draws back, and
    /// the stroke throws earth and chips up along its way, as far as it reaches. He takes shape out of light and fades back
    /// into it. After a wipe, or when he has gone back to work, he starts over, unless he was already put to rest. As long as the
    /// wood he was sent for stands, he doesn't stay at rest: his echo begins its day again.
    /// </summary>
    public sealed class Woodcutter : MonoBehaviour, IHittable, IStageWork
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int FlashId = Shader.PropertyToID("_FlashColor");

        [SerializeField] WoodcutterConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Collider _body;

        [Tooltip("Where he may go: discs of x, z and radius. From placement.json.")]
        [SerializeField] Vector3[] _roams;

        [Tooltip("What he stands on.")]
        [SerializeField] Collider[] _ground;

        [Tooltip("What he is here to fell: only his axe goes through it.")]
        [SerializeField] Timber _wood;

        [Tooltip("What lies on his stump and is cut through while nobody disturbs him (optional).")]
        [SerializeField] StumpLog _log;

        [Tooltip("He comes only while two or more play.")]
        [SerializeField] bool _onlyTogether;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] SkinnedMeshRenderer _skin;

        [Tooltip("Worn while he takes shape and while he fades.")]
        [SerializeField] Material _memory;
        [SerializeField] AnimationClip _remember;
        [SerializeField] AnimationClip _hone;
        [SerializeField] AnimationClip _fell;
        [SerializeField] AnimationClip _break;
        [SerializeField] AnimationClip _release;
        [SerializeField] AnimationClip _stalk;
        [SerializeField] AnimationClip _back;
        [SerializeField] AnimationClip _stepLeft;
        [SerializeField] AnimationClip _stepRight;

        [Tooltip("Follows the middle of the axe's edge.")]
        [SerializeField] Transform _edge;
        [SerializeField] TrailRenderer _trail;

        [Header("Signs")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("Shrinks with his health; its parent is the bar.")]
        [SerializeField] Transform _healthFill;

        const float FlashTime = 0.12f;

        /// <summary>Degrees between two throws of chips along a stroke.</summary>
        const float ChipStep = 16f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static readonly Color Violet = new Color(0.78f, 0.6f, 1f);
        static readonly Color Bark = new Color(0.45f, 0.29f, 0.2f);
        static readonly Color Timber = new Color(0.86f, 0.68f, 0.45f);
        static readonly Color Pale = new Color(0.98f, 0.9f, 0.74f);

        readonly List<BossTarget> _targets = new List<BossTarget>();
        WoodcutterBrain _brain;
        Health _health;
        ClipPoser _poser;
        StarFlash _glint;
        MaterialPropertyBlock _block;
        Material[] _solid;
        Material[] _remembered;
        bool _isLight;
        float _flash;
        float _chipsAt;
        int _returns;
        Vector3 _home;
        float _stride;
        Transform[] _bones;
        (Vector3 Position, Quaternion Rotation, Vector3 Scale)[] _left;
        float _blend;

        public WoodcutterBrain Brain => _brain;
        public Health Health => _health;
        public WoodcutterConfig Config => _config;
        public StarFlash Glint => _glint;
        public Transform Edge => _edge;
        public bool IsAtRest => _brain.Phase == WoodcutterPhase.Resting;

        /// <summary>Players his axe has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Strokes he has swung since the scene began.</summary>
        public int Swings { get; private set; }

        /// <summary>Throws of chips along his strokes, for tests.</summary>
        public int ChipsThrown { get; private set; }

        /// <summary>He has let go of his work for good: what he cut at is through.</summary>
        public int Done => IsAtRest && (_wood == null || _wood.IsFelled) ? 1 : 0;

        public void SetDone(int done)
        {
            _brain.Rest();
            gameObject.SetActive(false);
        }

        void Awake()
        {
            _home = transform.position;
            _brain = new WoodcutterBrain(_config, _home, transform.forward, _roams);
            _health = new Health(_config.MaxHealth);
            _poser = new ClipPoser(_animator, "Woodcutter");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _block = new MaterialPropertyBlock();
            _solid = _skin.sharedMaterials;
            _remembered = new Material[_solid.Length];
            System.Array.Fill(_remembered, _memory);
            _bones = _skin.bones;
            _left = new (Vector3, Quaternion, Vector3)[_bones.Length];
            if (_wood != null)
            {
                _wood.Rang += Gleam;
            }

            Present();
        }

        void OnDestroy()
        {
            if (_wood != null)
            {
                _wood.Rang -= Gleam;
            }

            _poser?.Destroy();
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == WoodcutterPhase.Away || _brain.Phase == WoodcutterPhase.Forming || IsAtRest)
            {
                return false;
            }

            Vector3 over = transform.position + Vector3.up * 2.4f;
            if (_brain.TryStartle())
            {
                Opened(transform.position + Vector3.up * 1.2f);
            }
            else if (hit.IsHeavy && _brain.TryCatch(new Vector2(hit.Direction.x, hit.Direction.z)))
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.85f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: transform.position);
                ShardBurst.Spawn(_debrisMaterial, transform.position - hit.Direction * 0.5f + Vector3.up * 1.4f, Vector3.up * 0.6f - hit.Direction, Gold, Color.white, 12, 6f, 0.14f);
                CameraShake.Add(0.3f);
                return false;
            }

            bool stopped = _brain.Warning;
            float beforeHealth = _health.Current;
            float taken = BossNumbers.Taken(hit.Damage);
            bool defeated = _health.Damage(taken);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, defeated);
            SwordSounds.Hit(hit, transform.position);
            _flash = FlashTime;
            FloatingText.Spawn(over, Mathf.RoundToInt(taken).ToString(), hit.DisplayColor);
            if (!_health.IsDead)
            {
                return false;
            }

            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
            _brain.Rest();
            CameraShake.Add(0.35f);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.1f, Vector3.up, Violet, Color.white, 22, 5f, 0.2f);
            return stopped;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            bool goesOn = IsAtRest && _wood != null && !_wood.IsFelled && _brain.PhaseTime > _config.RestTime + _config.ReturnTime;
            if (goesOn || !IsAtRest && PartyFight.EveryoneDown(players))
            {
                _brain.Reset();
                MakeWhole(players.Count);
                transform.position = _home;
            }

            if (_onlyTogether && !Difficulty.Together(players.Count) && _brain.Phase == WoodcutterPhase.Away)
            {
                return;
            }

            PartyFight.Collect(players, _targets);
            float before = _brain.Phase == WoodcutterPhase.Stroke ? _brain.PhaseTime : float.MaxValue;
            if (!_brain.Hunting && _health.Fraction >= 1f)
            {
                MakeWhole(players.Count);
            }

            bool wasWarning = _brain.Warning, wasSwinging = _brain.Swinging, wasHunting = _brain.Hunting;
            foreach (int id in _brain.Tick(BossNumbers.Clock(Time.deltaTime, _brain.Warning ? _config.SwingTo : 0f), _targets))
            {
                Strike(players[id]);
            }

            transform.position = OnGround(_brain.Position);
            _brain.Floor = transform.position.y;
            if (!wasHunting && _brain.Hunting)
            {
                // His head comes up, and the light he is made of stirs.
                SoundPlayer.PlayCue(lib => lib.Reform, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2f, Vector3.up, Violet, Color.white, 7, 3f, 0.11f);
            }

            if (_returns != _brain.Returns)
            {
                // Back in his loop, from the beginning.
                _returns = _brain.Returns;
                MakeWhole(players.Count);
            }

            if (!wasWarning && _brain.Warning)
            {
                // He plants his feet.
                SoundPlayer.PlayCue(lib => lib.AxeTell, volume: _brain.Hunting ? 0.95f : 0.45f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position, rank: _brain.Hunting ? SoundRank.Warning : SoundRank.Small);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.06f, Vector3.up, Timber, Pale, 8, 2.4f, 0.1f);
            }

            if (!wasSwinging && _brain.Swinging)
            {
                if (_brain.Hunting)
                {
                    SoundPlayer.PlayCue(lib => lib.AxeSwing, volume: 0.95f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: transform.position);
                    CameraShake.Add(0.12f);
                }

                _chipsAt = _config.SwingAngles[0];
                Swings++;
            }

            if (_brain.Swinging)
            {
                if (_wood != null)
                {
                    _wood.Meet(this);
                }

                ThrowChips(_brain.SwingAngle(_brain.PhaseTime));
            }

            if (before < _config.CentreTime && _brain.Phase == WoodcutterPhase.Stroke && _brain.PhaseTime >= _config.CentreTime && !_brain.Hunting)
            {
                // Heard from afar: somebody is at work here.
                SoundPlayer.PlayCue(lib => lib.Heavy, volume: 0.55f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: _edge.position);
                SoundPlayer.PlayCue(lib => lib.DeckStep(Swings % 3), volume: 1f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: _edge.position);
                if (_log != null)
                {
                    _log.Strike();
                }
            }

            _flash = Mathf.Max(0f, _flash - Time.deltaTime);
            Present();
        }

        /// <summary>Nothing has touched him yet, or not any more: he has as much health as it takes for so many.</summary>
        void MakeWhole(int players)
        {
            _health.SetMax(BossNumbers.Health(_config.MaxHealth, 0f, players));
            _health.Restore();
        }

        /// <summary>This place, at the height of the ground there; low steps are taken smoothly.</summary>
        Vector3 OnGround(Vector2 place)
        {
            float y = float.MinValue;
            var down = new Ray(new Vector3(place.x, transform.position.y + 1.5f, place.y), Vector3.down);
            foreach (Collider ground in _ground)
            {
                if (ground.Raycast(down, out RaycastHit hit, 4f))
                {
                    y = Mathf.Max(y, hit.point.y);
                }
            }

            float now = transform.position.y;
            return new Vector3(place.x, y > float.MinValue ? Mathf.MoveTowards(now, y, 3f * Time.deltaTime) : now, place.y);
        }

        /// <summary>The blade drags up what lies at the end of its reach, as far round as it has come.</summary>
        void ThrowChips(float angle)
        {
            for (; _chipsAt >= angle; _chipsAt -= ChipStep)
            {
                Vector3 outward = Quaternion.AngleAxis(_chipsAt, Vector3.up) * transform.forward;
                Vector3 along = Vector3.Cross(outward, Vector3.up);
                ShardBurst.Spawn(_debrisMaterial, transform.position + outward * (_config.Reach - 0.25f) + Vector3.up * 0.08f, along + outward * 0.35f + Vector3.up * 0.7f, Timber, Pale, 7, 4.2f, 0.13f);
                ChipsThrown++;
            }
        }

        void Strike(PlayerController player)
        {
            HitsDealt++;

            // The axe comes round from his right: it carries them along and out.
            Vector3 away = player.transform.position - transform.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
            Vector3 along = Vector3.Cross(away, Vector3.up);
            player.ReceiveHit(new IncomingHit(BossNumbers.Dealt(_config.Damage), (away + along).normalized, _config.Knockback, parryable: true, parried: Parried, throws: true, from: transform.position));
        }

        void Parried()
        {
            _brain.Break();
            Opened(_edge.position);
        }

        void Opened(Vector3 at)
        {
            StarFlash.Spawn(_glintMaterial, transform.position + Vector3.up * 1.5f, 1.1f, 0.25f);
            ShardBurst.Spawn(_debrisMaterial, at, transform.forward + Vector3.up * 0.5f, Timber, Bark, 14, 5.5f, 0.18f);
        }

        /// <summary>Somebody has rung a sword on the wood he is here for: the edge of his axe shows what it takes.</summary>
        void Gleam()
        {
            if (_skin.enabled && !IsAtRest)
            {
                StarFlash.Spawn(_glintMaterial, _edge.position, 1.3f, 0.45f);
            }
        }

        void Present()
        {
            WoodcutterPhase phase = _brain.Phase;
            transform.rotation = Quaternion.LookRotation(new Vector3(_brain.Facing.x, 0f, _brain.Facing.y));
            _skin.enabled = phase != WoodcutterPhase.Away && !(IsAtRest && _brain.PhaseTime >= _config.RestTime);
            _body.enabled = phase != WoodcutterPhase.Away && !IsAtRest;
            Pose();
            Wear(phase == WoodcutterPhase.Forming || IsAtRest);

            _block.SetFloat(FadeId, IsAtRest ? 1f - Mathf.Clamp01(_brain.PhaseTime / _config.RestTime) : Mathf.Clamp01(_brain.PhaseTime / _config.FormTime));
            _block.SetColor(FlashId, new Color(1f, 0.96f, 1f, 0.75f * _flash / FlashTime));
            _skin.SetPropertyBlock(_block);

            _trail.emitting = _brain.Swinging;
            // Only a blow somebody could meet: at his work he swings at nobody (N310).
            float reach = _config.Reach + 1f;
            bool meant = _brain.Hunting || PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < reach * reach);
            ParryCue.Show(_glint, _edge.position, meant ? BossNumbers.RealTime(_brain.TimeToBlow) : 0f, _config.ParryCueTime);
            ShowHealth(_body.enabled && phase != WoodcutterPhase.Forming);
        }

        /// <summary>Light in the shape of a man, or himself.</summary>
        void Wear(bool light)
        {
            if (light == _isLight)
            {
                return;
            }

            _isLight = light;
            _skin.sharedMaterials = light ? _remembered : _solid;
            _skin.shadowCastingMode = light ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        void ShowHealth(bool shown)
        {
            Transform bar = _healthFill.parent;
            bar.gameObject.SetActive(shown);
            bar.rotation = Quaternion.identity;
            Vector3 scale = _healthFill.localScale;
            scale.x = _health.Fraction;
            _healthFill.localScale = scale;
            Vector3 position = _healthFill.localPosition;
            position.x = (_health.Fraction - 1f) * 0.5f;
            _healthFill.localPosition = position;
        }

        void Pose()
        {
            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case WoodcutterPhase.Away:
                    Show(_remember, 0f);
                    break;
                case WoodcutterPhase.Forming:
                    Show(_remember, t);
                    break;
                case WoodcutterPhase.Hone:
                    Show(_hone, t % _hone.length);
                    break;
                case WoodcutterPhase.Walk:
                    Walk();
                    break;
                case WoodcutterPhase.Stroke:
                    Show(_fell, CustomsMachine.HeldTime(t, _config.StrokeTime, _config.SwingTo, _config.FollowThroughTo, _fell.length));
                    break;
                case WoodcutterPhase.Broken:
                    Show(_break, CustomsMachine.HeldTime(t, _config.BrokenTime, _config.BreakFrom, _config.BreakTo, _break.length));
                    break;
                case WoodcutterPhase.Resting:
                    Show(_release, t);
                    break;
            }
        }

        /// <summary>The take that goes his way, as fast as he goes.</summary>
        void Walk()
        {
            Vector3 way = transform.InverseTransformDirection(new Vector3(_brain.Velocity.x, 0f, _brain.Velocity.y));
            bool sideways = Mathf.Abs(way.x) > Mathf.Abs(way.z);
            AnimationClip take = sideways ? way.x < 0f ? _stepLeft : _stepRight : way.z < -0.05f ? _back : _stalk;
            float pace = way.magnitude / (take == _stalk ? _config.StalkTakeSpeed : _config.SideTakeSpeed);
            _stride = Mathf.Repeat(_stride + pace * Time.deltaTime / take.length, 1f);
            Show(take, _stride * take.length);
        }

        /// <summary>A take at a time, coming out of whatever pose he was in.</summary>
        void Show(AnimationClip take, float time)
        {
            if (take != _poser.Clip && _poser.Clip != null)
            {
                for (int i = 0; i < _bones.Length; i++)
                {
                    _left[i] = (_bones[i].localPosition, _bones[i].localRotation, _bones[i].localScale);
                }

                _blend = _config.BlendTime;
            }

            _poser.Pose(take, time);
            if (_blend <= 0f)
            {
                return;
            }

            _blend -= Time.deltaTime;
            float old = Mathf.Clamp01(_blend / _config.BlendTime);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].localPosition = Vector3.Lerp(_bones[i].localPosition, _left[i].Position, old);
                _bones[i].localRotation = Quaternion.Slerp(_bones[i].localRotation, _left[i].Rotation, old);
                _bones[i].localScale = Vector3.Lerp(_bones[i].localScale, _left[i].Scale, old);
            }
        }
    }
}
