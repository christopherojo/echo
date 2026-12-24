using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>
    /// The Mill Hare in the scene: runs the <see cref="MillHareBrain"/>, carries the wrapper along the leap, poses the
    /// model from its takes, stirs up the dust that shows where it lands and kicks (no marks on the ground, D49), shows the
    /// echo of its landing as a violet ghost, keeps players out of its body and legs, and applies each resolved hit through the players' normal defence. Its landing and kick throw
    /// whoever they catch; the kick can be parried.
    /// </summary>
    public sealed class MillHare : MonoBehaviour, IHittable
    {
        [SerializeField] MillHareConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Vector3 _arenaCentre = new Vector3(13f, 0f, 208f);

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] SkinnedMeshRenderer _body;

        [Tooltip("Index of the hip-core material on the body (flashes before a kick); -1 if none.")]
        [SerializeField] int _coreMaterialIndex = -1;

        [Tooltip("The four paw bones, for keeping players out of the legs.")]
        [SerializeField] Transform[] _paws = new Transform[0];

        [Tooltip("Toon material with vertex colour, for dust and shards.")]
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Glow material for the star that bursts out of it.")]

        [Header("The echo of its landing")]
        [SerializeField] Transform _echoGhost;
        [SerializeField] Animator _echoGhostAnimator;

        [Header("HUD")]
        [SerializeField] RectTransform _bar;
        [SerializeField] RectTransform _barFill;

        /// <summary>A paw lower than this is on the ground (m).</summary>
        const float PlantedHeight = 0.55f;

        /// <summary>How quickly the body turns to a new facing (1/s).</summary>
        const float TurnSharpness = 9f;

        static readonly Color Stone = new Color(0.83f, 0.75f, 0.7f);
        static readonly Color Dust = new Color(0.66f, 0.58f, 0.6f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);

        static readonly Color PaleDust = new Color(0.9f, 0.84f, 0.8f);
        static readonly Color PaleViolet = new Color(0.86f, 0.72f, 1f);

        MillHareBrain _brain;
        Health _health;
        ClipPoser _poser;
        ClipPoser _ghostPoser;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _byTake = new Dictionary<string, AnimationClip>();
        MaterialPropertyBlock _coreBlock;
        Vector3 _echoFacing;
        readonly List<Vector2> _planted = new List<Vector2>(4);
        Vector3 _shownFacing;
        float _impactFlash;
        float _hitFlash;
        float _hitStop;
        bool _flopped;
        DustCloud _dust;
        DustCloud _violet;
        HitReel _reel;
        SoundHandle _repeatWarningHandle;

        public MillHareBrain Brain => _brain;
        public Health Health => _health;

        /// <summary>The dust of its leaps and kicks, and the violet of its echo.</summary>
        public DustCloud LandingDust => _dust;
        public DustCloud EchoDust => _violet;
        public MillHareConfig Config => _config;
        public bool IsDefeated => _brain.Phase == HarePhase.Defeated;
        public bool IsActive => _brain.Phase != HarePhase.Dormant && !IsDefeated;

        /// <summary>It overloaded and burst after its defeat: nothing of the body is left.</summary>
        public bool HasBurst { get; private set; }

        /// <summary>Hits this Hare has dealt to players (each resolved hit once), for tests and tuning.</summary>
        public int HitsDealt { get; private set; }

        public event System.Action Defeated;

        void Awake()
        {
            _health = new Health(_config.MaxHealth);
            _brain = new MillHareBrain(_config, _arenaCentre, transform.position, transform.forward);
            foreach (AnimationClip clip in _clips)
            {
                foreach (string take in new[] { "BackKick", "Idle", "Tell", "Leap", "Recover", "Defeat" })
                {
                    if (clip != null && clip.name.Contains(take) && !_byTake.ContainsKey(take))
                    {
                        _byTake[take] = clip;
                        break;
                    }
                }
            }

            if (_animator != null)
            {
                _poser = new ClipPoser(_animator, "Mill Hare");
            }

            if (_echoGhostAnimator != null)
            {
                _ghostPoser = new ClipPoser(_echoGhostAnimator, "Mill Hare Echo");
            }

            _coreBlock = new MaterialPropertyBlock();
            _shownFacing = _brain.Facing;
            _dust = new DustCloud(transform.parent, _debrisMaterial, PaleDust, Dust);
            _violet = new DustCloud(transform.parent, _debrisMaterial, PaleViolet, Violet, 250);
            _reel = _animator != null ? new HitReel(_animator.gameObject) : null;
            if (_animator != null)
            {
                PrepareZones();
            }

            HideWarnings();
            ShowBar(false);
            Apply();
        }

        void OnDestroy()
        {
            _repeatWarningHandle.Stop();
            _poser?.Destroy();
            _ghostPoser?.Destroy();
        }

        /// <summary>The fight starts (the arena calls this).</summary>
        public void Begin()
        {
            _brain.Begin();
            ShowBar(true);
            SoundPlayer.PlayCue(lib => lib.HareDig, volume: 0.9f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
        }

        /// <summary>Back to the start after a wipe: full health, dormant at home, nothing pending.</summary>
        public void ResetFight()
        {
            _repeatWarningHandle.Stop();
            _brain.Reset();
            _health.Restore();
            _reel?.Clear();
            _hitStop = 0f;
            _flopped = false;
            _shownFacing = _brain.Facing;
            SetBurst(false);
            HideWarnings();
            ShowBar(false);
            Apply();
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!IsActive)
            {
                return false;
            }

            float beforeHealth = _health.Current;
            bool defeated = _health.Damage(hit.Damage);
            Echo.Session.StageStats.Current?.RecordDamageDone(hit.AttackerIndex, beforeHealth - _health.Current, defeated);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: transform.position);
            FloatingText.Spawn(transform.position + Vector3.up * 2f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _hitFlash = 0.12f;
            _reel?.Hit(hit.HitStop);
            _brain.BelowHalf = _health.Fraction <= 0.5f;
            if (_health.IsDead)
            {
                _repeatWarningHandle.Stop();
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: transform.position);
                _brain.Defeat();
                HideWarnings();
                Defeated?.Invoke();
            }

            UpdateBar();
            return false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = _reel != null ? _reel.Tick(Time.deltaTime) : Time.deltaTime;
            if (_hitStop > 0f)
            {
                // Its own blow connecting stops it for a moment, mid-pose.
                _hitStop -= Time.deltaTime;
                return;
            }

            _targets.Clear();
            IReadOnlyList<PlayerController> players = Players;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null)
                {
                    _targets.Add(new BossTarget(i, players[i].transform.position, !players[i].IsDead));
                }
            }

            HarePhase before = _brain.Phase;
            IReadOnlyList<HareEvent> events = _brain.Tick(dt, _targets);
            foreach (HareEvent hareEvent in events)
            {
                Resolve(hareEvent, players);
            }

            if (before != HarePhase.Recover && _brain.Phase == HarePhase.Recover)
            {
                SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.95f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _brain.Position);
                _impactFlash = 0.18f;
                CameraShake.Add(0.7f);
                Chips(_brain.Position, Vector3.up, Dust, Stone, 16, 6f, 0.2f);
                _dust.Ring(_brain.Position, _config.LandingRadius, 56, 0.85f);
            }

            if (_brain.Phase != HarePhase.BackKick)
            {
                _flopped = false;
            }
            else if (!_flopped && _brain.PhaseTime >= _config.KickFlopTime)
            {
                _flopped = true;
                CameraShake.Add(0.5f);
                _dust.Ring(_brain.Position, 1.6f, 22, 0.6f);
            }

            if (IsDefeated && !HasBurst && _brain.PhaseTime >= _config.BurstTime)
            {
                Burst();
            }

            Apply();
        }

        /// <summary>After every player has moved this frame: nobody ends it inside the Hare.</summary>
        void LateUpdate()
        {
            ShowZones();
            if (GamePause.IsPaused || HasBurst || _brain.Height > 0.4f || Time.deltaTime <= 0f)
            {
                return;
            }

            _planted.Clear();
            foreach (Transform paw in _paws)
            {
                if (paw != null && paw.position.y - transform.position.y < PlantedHeight)
                {
                    Vector3 local = transform.InverseTransformPoint(paw.position);
                    _planted.Add(new Vector2(local.x, local.z));
                }
            }

            foreach (PlayerController player in Players)
            {
                if (player == null || player.IsDead || player.transform.position.y - transform.position.y > _config.BodyHeight)
                {
                    continue;
                }

                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                Vector2 push = HareBody.PushOut(new Vector2(local.x, local.z), player.BodyRadius, _config, _planted);
                if (push.sqrMagnitude > 1e-8f)
                {
                    push = Vector2.ClampMagnitude(push, _config.ShoveSpeed * Time.deltaTime);
                    player.Shove(transform.TransformDirection(new Vector3(push.x, 0f, push.y)));
                }
            }
        }

        IReadOnlyList<PlayerController> Players =>
            _joinManager != null ? _joinManager.Players : (IReadOnlyList<PlayerController>)System.Array.Empty<PlayerController>();

        void Chips(Vector3 position, Vector3 direction, Color from, Color to, int count, float speed, float size)
        {
            ShardBurst.Spawn(_debrisMaterial, position + Vector3.up * 0.15f, direction, from, to, count, speed, size);
        }

        /// <summary>The end: the plates fly apart and settle around it. No star: that is the hostile laser's cue.</summary>
        void Burst()
        {
            SetBurst(true);
            CameraShake.Add(1f);
            Vector3 centre = transform.position + Vector3.up * 0.9f;
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.15f, Vector3.up, Stone, Color.white, 60, 7.5f, 0.55f, settle: true);
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.15f, Vector3.up, Brass, Brass, 18, 8f, 0.4f, settle: true);
            Chips(centre, Vector3.up, Violet, new Color(0.9f, 0.75f, 1f), 24, 9f, 0.24f);
        }

        void SetBurst(bool burst)
        {
            HasBurst = burst;
            if (_body != null)
            {
                _body.enabled = !burst;
            }
        }

        void Resolve(HareEvent hareEvent, IReadOnlyList<PlayerController> players)
        {
            switch (hareEvent.Kind)
            {
                case HareEventKind.EchoPlaced:
                    _echoFacing = _brain.Facing;
                    _repeatWarningHandle.Stop();
                    _repeatWarningHandle = SoundPlayer.PlayCue(lib => lib.RepeatWarning, volume: 0.85f, pitchJitter: 0f, cooldown: 0f, worldPos: _brain.EchoCentre);
                    return;
                case HareEventKind.EchoImpact:
                    _repeatWarningHandle.Stop();
                    SoundPlayer.PlayCue(lib => lib.HareLand, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: hareEvent.Centre);
                    _impactFlash = 0.18f;
                    CameraShake.Add(0.5f);
                    Chips(hareEvent.Centre, Vector3.up, Violet, new Color(0.9f, 0.75f, 1f), 12, 6f, 0.2f);
                    _violet.Ring(hareEvent.Centre, _config.LandingRadius, 52, 0.8f);
                    break;
                case HareEventKind.Kick:
                    SoundPlayer.PlayCue(lib => lib.HareKick, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: _brain.Position);
                    CameraShake.Add(0.35f);
                    _dust.Fan(_brain.Position, -_brain.Facing, _config.KickHalfAngle, _config.KickRange, 40, 0.75f);
                    break;
            }

            bool kick = hareEvent.Kind == HareEventKind.Kick;
            float damage = kick ? _config.KickDamage : hareEvent.Kind == HareEventKind.EchoImpact ? _config.EchoDamage : _config.LandingDamage;
            float knockback = kick ? _config.KickKnockback : _config.LandingKnockback;
            foreach (int id in hareEvent.Hits)
            {
                if (id < 0 || id >= players.Count || players[id] == null || players[id].IsDead)
                {
                    continue;
                }

                Vector3 away = players[id].transform.position - hareEvent.Centre;
                away.y = 0f;
                Vector3 direction = kick ? -_brain.Facing : away.sqrMagnitude > 0.01f ? away.normalized : _brain.Facing;
                HitsDealt++;
                _hitStop = _config.ImpactHitStop;
                players[id].ReceiveHit(new IncomingHit(damage, direction, knockback, parryable: kick, throws: true));
            }
        }

        // ---- Presentation ------------------------------------------------------------------------------------------

        void Apply()
        {
            // It turns its body to a new target instead of snapping round.
            _shownFacing = Vector3.Slerp(_shownFacing, _brain.Facing, 1f - Mathf.Exp(-TurnSharpness * Time.deltaTime));
            _shownFacing.y = 0f;
            if (_shownFacing.sqrMagnitude < 0.01f || _brain.Phase == HarePhase.Leap && _brain.PhaseTime <= Time.deltaTime)
            {
                _shownFacing = _brain.Facing;
            }

            transform.SetPositionAndRotation(_brain.Position + Vector3.up * _brain.Height, Quaternion.LookRotation(_shownFacing, Vector3.up));
            PoseModel();

            float dt = Time.deltaTime;
            if (_brain.MarkerVisible && _brain.TargetLocked)
            {
                // On its way down: the air it pushes ahead of it.
                float near = _brain.Phase == HarePhase.Leap ? Mathf.Clamp01(_brain.PhaseTime / Mathf.Max(0.01f, _config.LeapDuration)) : 0f;
                _dust.Gust(_brain.MarkerCentre, _config.LandingRadius, near, dt);
            }

            if (_brain.KickWarningVisible && Random.value < dt * 26f)
            {
                // The hind feet scrape before they fly out.
                Vector3 hind = _brain.Position - _brain.Facing * 1.1f;
                _dust.Throw(hind, hind - _brain.Facing * Random.Range(0.5f, 1.4f) + Vector3.Cross(Vector3.up, _brain.Facing) * Random.Range(-0.8f, 0.8f) + Vector3.up * 0.2f, 0.32f, 0.5f);
            }

            bool echo = _brain.EchoPending;
            if (echo)
            {
                // Drawn in from the edge of the coming blow, thicker as it comes due.
                _violet.DrawIn(_brain.EchoCentre, _config.LandingRadius, 1f - Mathf.Clamp01(_brain.EchoRemaining / Mathf.Max(0.01f, _config.EchoDelay)), dt);
            }

            if (_echoGhost != null)
            {
                _echoGhost.gameObject.SetActive(echo || _impactFlash > 0f && _echoGhost.gameObject.activeSelf);
                if (echo)
                {
                    _echoGhost.SetPositionAndRotation(_brain.EchoCentre, Quaternion.LookRotation(_echoFacing, Vector3.up));
                    _ghostPoser?.Pose(Take("Recover"), 0f);
                }
            }

            _impactFlash = Mathf.Max(0f, _impactFlash - dt);
            _hitFlash = Mathf.Max(0f, _hitFlash - dt);
            FlashCores(_brain.KickWarningVisible || _hitFlash > 0f || IsDefeated);
        }

        void PoseModel()
        {
            if (_poser == null)
            {
                return;
            }

            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case HarePhase.Dormant:
                case HarePhase.Idle:
                    // From the loop's first frame each time: every other take ends on that pose.
                    AnimationClip idle = Take("Idle");
                    float clock = _brain.Phase == HarePhase.Idle ? t : Time.time;
                    _poser.Pose(idle, idle != null ? clock % idle.length : 0f);
                    break;
                case HarePhase.Tell:
                    _poser.Pose(Take("Tell"), t);
                    break;
                case HarePhase.Leap:
                    _poser.Pose(Take("Leap"), t);
                    break;
                case HarePhase.Recover:
                    // A longer recovery (after an echo) is spent winded, not standing idle.
                    AnimationClip recover = Take("Recover");
                    _poser.Pose(recover, recover != null ? t * recover.length / Mathf.Max(0.01f, _brain.RecoverLength) : 0f);
                    break;
                case HarePhase.BackKick:
                    _poser.Pose(Take("BackKick"), t);
                    break;
                case HarePhase.Defeated:
                    _poser.Pose(Take("Defeat"), t);
                    break;
            }
        }

        AnimationClip Take(string name) => _byTake.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void FlashCores(bool on)
        {
            if (_body == null || _coreMaterialIndex < 0)
            {
                return;
            }

            if (!on)
            {
                // Nothing of its own: the core shows what the rest of the body does.
                _body.SetPropertyBlock(null, _coreMaterialIndex);
                return;
            }

            _coreBlock.Clear();
            float glow = 0.6f + 0.4f * Mathf.Sin(Time.time * 30f);
            _coreBlock.SetColor("_BaseColor", Color.Lerp(new Color(0.7f, 0.28f, 1f), Color.white, glow));
            _coreBlock.SetColor("_EmissionColor", new Color(0.8f, 0.4f, 1f) * (2f * glow));
            _body.SetPropertyBlock(_coreBlock, _coreMaterialIndex);
        }

        void HideWarnings()
        {
            _impactFlash = 0f;
            if (_echoGhost != null)
            {
                _echoGhost.gameObject.SetActive(false);
            }
        }

        void ShowBar(bool show)
        {
            if (_bar != null)
            {
                _bar.gameObject.SetActive(show);
            }

            UpdateBar();
        }

        void UpdateBar()
        {
            if (_barFill != null && _health != null)
            {
                _barFill.anchorMax = new Vector2(Mathf.Clamp01(_health.Fraction), 1f);
            }

            if (_bar != null && IsDefeated)
            {
                _bar.gameObject.SetActive(false);
            }
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        BossHitZones _zones;
        BossHitZones.Zone _coreLeft, _coreRight;

        void PrepareZones()
        {
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, Violet, core: 0.34f);
            _coreLeft = _zones.Weak("core_l", "HindL", new Vector3(-0.92f, 1.42f, -0.94f), 1.15f);
            _coreRight = _zones.Weak("core_r", "HindR", new Vector3(0.92f, 1.42f, -0.94f), 1.15f);
        }

        void ShowZones()
        {
            if (_zones == null)
            {
                return;
            }

            bool there = IsActive && !HasBurst;
            _coreLeft.Kind = _coreRight.Kind = there ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _coreLeft.Wide = _coreRight.Wide = there && (_brain.Phase == HarePhase.Recover || _brain.Phase == HarePhase.BackKick && _brain.PhaseTime >= _config.KickHitTime);
            _zones.Tick(_health.Fraction, Players);
        }
    }
}
