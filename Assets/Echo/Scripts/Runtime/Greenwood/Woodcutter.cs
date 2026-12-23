using System.Collections.Generic;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Greenwood
{
    /// <summary>
    /// The woodcutter's echo in the scene: runs the <see cref="WoodcutterBrain"/>, poses the model from its takes and hits
    /// through the players' normal defence. No mark on the ground says where the axe goes (D49): his body draws back, the
    /// chips of his long work lie as far as it reaches, and the stroke throws them up along its way. He takes shape out of
    /// light and fades back into it. After a wipe he starts over, unless he was already put to rest.
    /// </summary>
    public sealed class Woodcutter : MonoBehaviour, IHittable
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int FlashId = Shader.PropertyToID("_FlashColor");

        [SerializeField] WoodcutterConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Collider _body;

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

        public WoodcutterBrain Brain => _brain;
        public Health Health => _health;
        public WoodcutterConfig Config => _config;
        public StarFlash Glint => _glint;
        public Transform Edge => _edge;
        public bool IsAtRest => _brain.Phase == WoodcutterPhase.Resting;

        /// <summary>Players his axe has caught, for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        /// <summary>Throws of chips along his strokes, for tests.</summary>
        public int ChipsThrown { get; private set; }

        void Awake()
        {
            _brain = new WoodcutterBrain(_config, transform.position, transform.forward);
            _health = new Health(_config.MaxHealth);
            _poser = new ClipPoser(_animator, "Woodcutter");
            _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            _block = new MaterialPropertyBlock();
            _solid = _skin.sharedMaterials;
            _remembered = new Material[_solid.Length];
            System.Array.Fill(_remembered, _memory);
            Present();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain.Phase == WoodcutterPhase.Away || _brain.Phase == WoodcutterPhase.Forming || IsAtRest)
            {
                return false;
            }

            Vector3 over = transform.position + Vector3.up * 2.4f;
            if (hit.IsHeavy && _brain.TryCatch(new Vector2(hit.Direction.x, hit.Direction.z)))
            {
                FloatingText.Spawn(over, "caught!", Gold);
                ShardBurst.Spawn(_debrisMaterial, transform.position - hit.Direction * 0.5f + Vector3.up * 1.4f, Vector3.up * 0.6f - hit.Direction, Gold, Color.white, 12, 6f, 0.14f);
                CameraShake.Add(0.3f);
                return false;
            }

            bool stopped = _brain.Warning;
            _health.Damage(hit.Damage);
            _flash = FlashTime;
            FloatingText.Spawn(over, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            if (!_health.IsDead)
            {
                return false;
            }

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
            if (!IsAtRest && PartyFight.EveryoneDown(players))
            {
                _brain.Reset();
                _health.Restore();
            }

            PartyFight.Collect(players, _targets);
            bool wasWarning = _brain.Warning, wasSwinging = _brain.Swinging;
            foreach (int id in _brain.Tick(Time.deltaTime, _targets))
            {
                Strike(players[id]);
            }

            if (!wasWarning && _brain.Warning)
            {
                // He plants his feet.
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.06f, Vector3.up, Timber, Pale, 8, 2.4f, 0.1f);
            }

            if (!wasSwinging && _brain.Swinging)
            {
                CameraShake.Add(0.12f);
                _chipsAt = _config.SwingAngles[0];
            }

            if (_brain.Swinging)
            {
                ThrowChips(_brain.SwingAngle(_brain.PhaseTime));
            }

            _flash = Mathf.Max(0f, _flash - Time.deltaTime);
            Present();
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
            player.ReceiveHit(new IncomingHit(_config.Damage, (away + along).normalized, _config.Knockback, parryable: true, parried: Parried, throws: true));
        }

        void Parried()
        {
            _brain.Break();
            FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "OPEN!", Gold);
            ShardBurst.Spawn(_debrisMaterial, _edge.position, transform.forward + Vector3.up * 0.5f, Timber, Bark, 14, 5.5f, 0.18f);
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
            ParryCue.Show(_glint, _edge.position, _brain.TimeToBlow, _config.ParryCueTime);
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
                    _poser.Pose(_remember, 0f);
                    break;
                case WoodcutterPhase.Forming:
                    _poser.Pose(_remember, t);
                    break;
                case WoodcutterPhase.Hone:
                    _poser.Pose(_hone, t % _hone.length);
                    break;
                case WoodcutterPhase.Stroke:
                    _poser.Pose(_fell, CustomsMachine.HeldTime(t, _config.StrokeTime, _config.SwingTo, _config.FollowThroughTo, _fell.length));
                    break;
                case WoodcutterPhase.Broken:
                    _poser.Pose(_break, CustomsMachine.HeldTime(t, _config.BrokenTime, _config.BreakFrom, _config.BreakTo, _break.length));
                    break;
                case WoodcutterPhase.Resting:
                    _poser.Pose(_release, t);
                    break;
            }
        }
    }
}
