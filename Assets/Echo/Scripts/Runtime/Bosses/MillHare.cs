using System.Collections.Generic;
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
    /// model from its takes, draws the warnings (landing circle, rear wedge, echo ring and ghost), keeps players out of
    /// its body and legs, and applies each resolved hit through the players' normal defence. Its landing and kick throw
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

        [Header("Warnings")]
        [SerializeField] Transform _landingDisc;
        [SerializeField] LineRenderer _landingRing;
        [SerializeField] MeshFilter _kickWedge;
        [SerializeField] LineRenderer _kickOutline;
        [SerializeField] LineRenderer _echoRing;

        [Tooltip("A still outline of the echo's circle, so the shrinking ring reads as timing and this as the area.")]
        [SerializeField] LineRenderer _echoBoundary;
        [SerializeField] Transform _echoGhost;
        [SerializeField] Animator _echoGhostAnimator;

        [Header("HUD")]
        [SerializeField] RectTransform _bar;
        [SerializeField] RectTransform _barFill;

        const int RingPoints = 48;

        /// <summary>A paw lower than this is on the ground (m).</summary>
        const float PlantedHeight = 0.55f;

        /// <summary>How quickly the body turns to a new facing (1/s).</summary>
        const float TurnSharpness = 9f;

        static readonly Color Stone = new Color(0.83f, 0.75f, 0.7f);
        static readonly Color Dust = new Color(0.66f, 0.58f, 0.6f);
        static readonly Color Brass = new Color(0.87f, 0.66f, 0.31f);
        static readonly Color Violet = new Color(0.62f, 0.28f, 1f);

        MillHareBrain _brain;
        Health _health;
        ClipPoser _poser;
        ClipPoser _ghostPoser;
        readonly List<HareTarget> _targets = new List<HareTarget>();
        readonly Dictionary<string, AnimationClip> _byTake = new Dictionary<string, AnimationClip>();
        MaterialPropertyBlock _coreBlock;
        Vector3 _echoFacing;
        readonly List<Vector2> _planted = new List<Vector2>(4);
        Vector3 _shownFacing;
        float _impactFlash;
        float _hitFlash;
        float _hitStop;
        bool _flopped;

        public MillHareBrain Brain => _brain;
        public Health Health => _health;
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
            if (_kickWedge != null)
            {
                _kickWedge.sharedMesh = Wedge(_config.KickRange, _config.KickHalfAngle);
            }

            SetCircle(_landingRing, _config.LandingRadius);
            SetCircle(_echoBoundary, _config.LandingRadius);
            SetWedgeOutline(_kickOutline, _config.KickRange, _config.KickHalfAngle);
            HideWarnings();
            ShowBar(false);
            Apply();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _ghostPoser?.Destroy();
        }

        /// <summary>The fight starts (the arena calls this).</summary>
        public void Begin()
        {
            _brain.Begin();
            ShowBar(true);
        }

        /// <summary>Back to the start after a wipe: full health, dormant at home, nothing pending.</summary>
        public void ResetFight()
        {
            _brain.Reset();
            _health.Restore();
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

            _health.Damage(hit.Damage);
            FloatingText.Spawn(transform.position + Vector3.up * 2f, Mathf.RoundToInt(hit.Damage).ToString(), hit.DisplayColor);
            _hitFlash = 0.12f;
            _brain.BelowHalf = _health.Fraction <= 0.5f;
            if (_health.IsDead)
            {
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
                    _targets.Add(new HareTarget(i, players[i].transform.position, !players[i].IsDead));
                }
            }

            HarePhase before = _brain.Phase;
            IReadOnlyList<HareEvent> events = _brain.Tick(Time.deltaTime, _targets);
            foreach (HareEvent hareEvent in events)
            {
                Resolve(hareEvent, players);
            }

            if (before != HarePhase.Recover && _brain.Phase == HarePhase.Recover)
            {
                _impactFlash = 0.18f;
                CameraShake.Add(0.7f);
                Chips(_brain.Position, Vector3.up, Dust, Stone, 26, 7f, 0.26f);
            }

            if (_brain.Phase != HarePhase.BackKick)
            {
                _flopped = false;
            }
            else if (!_flopped && _brain.PhaseTime >= _config.KickFlopTime)
            {
                _flopped = true;
                CameraShake.Add(0.5f);
                Chips(_brain.Position, Vector3.up, Dust, Stone, 16, 4.5f, 0.2f);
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
                    return;
                case HareEventKind.EchoImpact:
                    _impactFlash = 0.18f;
                    CameraShake.Add(0.5f);
                    Chips(hareEvent.Centre, Vector3.up, Violet, new Color(0.9f, 0.75f, 1f), 18, 6f, 0.2f);
                    break;
                case HareEventKind.Kick:
                    CameraShake.Add(0.35f);
                    Chips(hareEvent.Centre - _brain.Facing * 2.4f, Vector3.up, Dust, Stone, 10, 5f, 0.18f);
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

            bool marker = _brain.MarkerVisible;
            if (_landingDisc != null)
            {
                _landingDisc.gameObject.SetActive(marker || _impactFlash > 0f);
                _landingDisc.position = _brain.MarkerCentre + Vector3.up * 0.03f;
                // Before the lock the circle breathes; once locked it stays still and full.
                float pulse = _brain.TargetLocked || !marker ? 1f : 0.92f + 0.08f * Mathf.Sin(Time.time * 18f);
                _landingDisc.localScale = new Vector3(_config.LandingRadius * 2f * pulse, 0.01f, _config.LandingRadius * 2f * pulse);
            }

            if (_landingRing != null)
            {
                _landingRing.gameObject.SetActive(marker);
                _landingRing.transform.position = _brain.MarkerCentre + Vector3.up * 0.05f;
                _landingRing.widthMultiplier = _brain.TargetLocked ? 0.18f : 0.07f;
            }

            if (_kickWedge != null)
            {
                _kickWedge.gameObject.SetActive(_brain.KickWarningVisible);
                _kickWedge.transform.SetPositionAndRotation(_brain.Position + Vector3.up * 0.04f, Quaternion.LookRotation(-_brain.Facing, Vector3.up));
            }

            bool echo = _brain.EchoPending;
            if (_echoBoundary != null)
            {
                _echoBoundary.gameObject.SetActive(echo);
                _echoBoundary.transform.position = _brain.EchoCentre + Vector3.up * 0.05f;
            }

            if (_echoRing != null)
            {
                _echoRing.gameObject.SetActive(echo);
                if (echo)
                {
                    // Shrinks onto the landing circle as the echo comes due: a moving cue, not just a colour.
                    float left = Mathf.Clamp01(_brain.EchoRemaining / Mathf.Max(0.01f, _config.EchoDelay));
                    _echoRing.transform.position = _brain.EchoCentre + Vector3.up * 0.06f;
                    SetCircle(_echoRing, _config.LandingRadius * (1f + 0.8f * left));
                }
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

            float dt = Time.deltaTime;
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

            _coreBlock.Clear();
            if (on)
            {
                float glow = 0.6f + 0.4f * Mathf.Sin(Time.time * 30f);
                _coreBlock.SetColor("_BaseColor", Color.Lerp(new Color(0.7f, 0.28f, 1f), Color.white, glow));
                _coreBlock.SetColor("_EmissionColor", new Color(0.8f, 0.4f, 1f) * (2f * glow));
            }

            _body.SetPropertyBlock(_coreBlock, _coreMaterialIndex);
        }

        void HideWarnings()
        {
            _impactFlash = 0f;
            foreach (Component part in new Component[] { _landingDisc, _landingRing, _kickWedge, _echoRing, _echoBoundary, _echoGhost })
            {
                if (part != null)
                {
                    part.gameObject.SetActive(false);
                }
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

        static void SetCircle(LineRenderer ring, float radius)
        {
            if (ring == null)
            {
                return;
            }

            // The ring's transform is turned 90° about X (lying on the floor, facing up), so its local XY plane is the
            // ground.
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = RingPoints;
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }

        /// <summary>The kick wedge's edge (apex, arc, back to apex), on a child of the wedge turned like the rings.</summary>
        static void SetWedgeOutline(LineRenderer line, float radius, float halfAngle)
        {
            if (line == null)
            {
                return;
            }

            const int steps = 16;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = steps + 2;
            line.SetPosition(0, Vector3.zero);
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)steps) * Mathf.Deg2Rad;
                line.SetPosition(i + 1, new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, 0f));
            }
        }

        /// <summary>A flat fan along +Z: the rear cone the kick covers.</summary>
        static Mesh Wedge(float radius, float halfAngle)
        {
            const int steps = 16;
            var vertices = new Vector3[steps + 2];
            var triangles = new int[steps * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)steps) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            }

            for (int i = 0; i < steps; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            var mesh = new Mesh { name = "Kick Wedge", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
