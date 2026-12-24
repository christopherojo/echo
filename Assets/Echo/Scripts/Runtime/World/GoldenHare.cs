using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.World
{
    /// <summary>
    /// Tiny golden hare in the world (D63): watches for nearby players, flees with a bright golden hop, avoids walls and
    /// drop-offs, can be caught by running into it or tapping it with a sword (not a foe, so no echo charge), credits
    /// the catching player in <see cref="GoldenHareTracker"/>, and bursts into gold sparkles.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class GoldenHare : MonoBehaviour, IHittable
    {
        const float GroundStickSpeed = 4f;
        const float WallProbeDistance = 0.85f;
        const float WallProbeRadius = 0.24f;
        const float CliffLookAhead = 0.65f;
        const float CliffProbeHeight = 0.9f;
        const float CliffProbeDepth = 2.4f;
        const float SwordCreditRange = 4.5f;

        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color GoldBright = new Color(1f, 0.92f, 0.35f);
        static readonly Color GoldWarm = new Color(0.95f, 0.65f, 0.12f);
        static readonly Color GoldText = new Color(1f, 0.88f, 0.25f);
        static readonly Color ShimmerTint = new Color(1f, 0.95f, 0.6f, 1f);

        [SerializeField] GoldenHareConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Transform _visual;
        [SerializeField] Renderer[] _renderers = new Renderer[0];
        [SerializeField] SmallLight _light;

        [Tooltip("Toon material with vertex colour for the gold sparkle burst on catch.")]
        [SerializeField] Material _sparkleMaterial;

        readonly List<Vector3> _livingPositions = new List<Vector3>(4);
        readonly List<int> _livingIndices = new List<int>(4);
        CharacterController _controller;
        GoldenHareBrain _brain;
        MaterialPropertyBlock _shimmerBlock;
        float _visualRestY;
        float _shimmerPhase;
        bool _catchApplied;

        /// <summary>Not a foe: tapping a golden hare earns no echo charge and echoes ignore it.</summary>
        public bool IsFoe => false;

        public GoldenHareConfig Config => _config;
        public GoldenHareBrain Brain => _brain;
        public GoldenHareState State => _brain != null ? _brain.State : GoldenHareState.Idle;
        public bool IsCaught => _brain != null && _brain.State == GoldenHareState.Caught;
        public int CaughtByPlayerIndex => _brain != null ? _brain.CaughtByPlayerIndex : -1;

        public void Bind(PlayerJoinManager joinManager)
        {
            _joinManager = joinManager;
        }

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _shimmerBlock = new MaterialPropertyBlock();
            _shimmerPhase = (transform.position.x * 0.7f + transform.position.z * 0.3f) % (Mathf.PI * 2f);

            if (_visual != null)
            {
                _visualRestY = _visual.localPosition.y;
                if (_config != null)
                {
                    _visual.localScale = Vector3.one * _config.Scale;
                }
            }

            if (_config != null)
            {
                _brain = new GoldenHareBrain(_config, transform.position);
            }

            GoldenHareTracker.Register(this);
        }

        void Start()
        {
            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            }
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (IsCaught || _brain == null)
            {
                return false;
            }

            int catcher = FindStrikingPlayerIndex();
            if (_brain.CatchBy(catcher))
            {
                ApplyCatch(catcher);
            }

            return false;
        }

        void Update()
        {
            if (IsCaught || _brain == null || _config == null || GamePause.IsPaused || StageTravel.IsTravelling)
            {
                return;
            }

            CollectLivingPlayers();
            float dt = Time.deltaTime;
            _brain.Tick(dt, transform.position, _livingPositions, _livingIndices, out Vector3 desiredVelocity);

            if (_brain.State == GoldenHareState.Caught)
            {
                ApplyCatch(_brain.CaughtByPlayerIndex);
                return;
            }

            if (desiredVelocity.sqrMagnitude > 1e-4f)
            {
                Vector3 steeredVelocity = AvoidWallsAndCliffs(desiredVelocity);
                Vector3 move = steeredVelocity * dt + Vector3.down * (GroundStickSpeed * dt);
                if (_controller != null && _controller.enabled)
                {
                    _controller.Move(move);
                }
                else
                {
                    transform.position += steeredVelocity * dt;
                }

                Vector3 flatDir = new Vector3(steeredVelocity.x, 0f, steeredVelocity.z);
                if (flatDir.sqrMagnitude > 1e-4f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, _config.TurnSpeed * dt);
                }
            }

            UpdateVisuals(dt);
        }

        void CollectLivingPlayers()
        {
            _livingPositions.Clear();
            _livingIndices.Clear();
            if (_joinManager == null)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                _livingPositions.Add(player.transform.position);
                _livingIndices.Add(player.PlayerIndex);
            }
        }

        Vector3 AvoidWallsAndCliffs(Vector3 desiredVelocity)
        {
            float speed = desiredVelocity.magnitude;
            if (speed <= 1e-4f)
            {
                return Vector3.zero;
            }

            Vector3 dir = desiredVelocity / speed;
            Vector3 probeOrigin = transform.position + Vector3.up * 0.32f;

            // Slide smoothly along walls/rails instead of nose-bumping or oscillating head-on into them.
            if (Physics.SphereCast(probeOrigin, WallProbeRadius, dir, out RaycastHit wallHit, WallProbeDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 alongWall = Vector3.ProjectOnPlane(dir, wallHit.normal);
                alongWall.y = 0f;
                if (alongWall.sqrMagnitude > 0.04f)
                {
                    dir = alongWall.normalized;
                }
                else
                {
                    Vector3 tangent = Vector3.Cross(Vector3.up, wallHit.normal);
                    tangent.y = 0f;
                    if (tangent.sqrMagnitude > 0.04f)
                    {
                        tangent.Normalize();
                        Vector3 toHome = new Vector3(_brain.Home.x - transform.position.x, 0f, _brain.Home.z - transform.position.z);
                        bool posBlocked = Physics.SphereCast(probeOrigin, WallProbeRadius, tangent, out _, WallProbeDistance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        bool negBlocked = Physics.SphereCast(probeOrigin, WallProbeRadius, -tangent, out _, WallProbeDistance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        if (posBlocked && !negBlocked)
                        {
                            dir = -tangent;
                        }
                        else if (negBlocked && !posBlocked)
                        {
                            dir = tangent;
                        }
                        else
                        {
                            dir = Vector3.Dot(tangent, toHome) >= 0f ? tangent : -tangent;
                        }
                    }
                    else
                    {
                        dir = -dir;
                    }
                }
            }

            // Never step off an unrailed cliff or drop-off.
            Vector3 aheadProbe = transform.position + dir * CliffLookAhead + Vector3.up * CliffProbeHeight;
            if (!Physics.Raycast(aheadProbe, Vector3.down, out RaycastHit groundHit, CliffProbeDepth,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || groundHit.normal.y < 0.65f)
            {
                Vector3 toHome = new Vector3(_brain.Home.x - transform.position.x, 0f, _brain.Home.z - transform.position.z);
                if (toHome.sqrMagnitude > 0.04f)
                {
                    dir = toHome.normalized;
                }
                else
                {
                    return Vector3.zero;
                }
            }

            return dir * speed;
        }

        void UpdateVisuals(float dt)
        {
            _shimmerPhase += dt * (_brain.State == GoldenHareState.Fleeing ? 7.5f : 3.2f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(_shimmerPhase);

            if (_visual != null)
            {
                Vector3 local = _visual.localPosition;
                float idleBob = _brain.State == GoldenHareState.Idle ? 0.025f * pulse : 0f;
                local.y = _visualRestY + _brain.HopOffset + idleBob;
                _visual.localPosition = local;
            }

            if (_light != null)
            {
                _light.Glow = 0.75f + 0.35f * pulse;
            }

            if (_renderers != null && _renderers.Length > 0)
            {
                Color flash = new Color(ShimmerTint.r, ShimmerTint.g, ShimmerTint.b, 0.06f + 0.14f * pulse);
                _shimmerBlock.SetColor(FlashColorId, flash);
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].SetPropertyBlock(_shimmerBlock);
                    }
                }
            }
        }

        int FindStrikingPlayerIndex()
        {
            if (_joinManager == null || _joinManager.Players.Count == 0)
            {
                return 0;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            int bestAttacking = -1;
            float bestAttackingDist = SwordCreditRange;
            int nearestLiving = -1;
            float nearestDist = float.PositiveInfinity;

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                float dist = Vector3.Distance(transform.position, player.transform.position);
                if (player.IsAttacking && dist < bestAttackingDist)
                {
                    bestAttackingDist = dist;
                    bestAttacking = player.PlayerIndex;
                }

                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestLiving = player.PlayerIndex;
                }
            }

            if (bestAttacking >= 0)
            {
                return bestAttacking;
            }

            return nearestLiving >= 0 ? nearestLiving : 0;
        }

        void ApplyCatch(int playerIndex)
        {
            if (_catchApplied)
            {
                return;
            }

            _catchApplied = true;
            GoldenHareTracker.RecordCatch(playerIndex, this);
            StageStats.Current?.RecordGoldenHare(playerIndex);
            JourneySave.RecordHareCaught($"{gameObject.scene.name}:{gameObject.name}");
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: transform.position);

            if (_sparkleMaterial != null && _config != null)
            {
                ShardBurst.Spawn(_sparkleMaterial, transform.position + Vector3.up * 0.35f, Vector3.up,
                    GoldBright, GoldWarm, _config.CatchBurstCount, _config.CatchBurstSpeed, _config.CatchBurstSize);
            }

            int caught = GoldenHareTracker.TotalCaught;
            int total = Mathf.Max(caught, GoldenHareTracker.TotalInStage);
            string celebration = $"Golden Hare! ({caught}/{total})";
            FloatingText.Spawn(transform.position + Vector3.up * 1.4f, celebration, GoldText);

            bool coop = _joinManager != null && _joinManager.Players.Count > 1;
            string toast = coop && playerIndex >= 0
                ? $"P{playerIndex + 1} · {celebration}"
                : celebration;
            GoldenHareToast.Show(toast);

            if (_controller != null)
            {
                _controller.enabled = false;
            }

            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            if (_light != null)
            {
                _light.enabled = false;
            }

            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }
        }

        /// <summary>Subtle non-blocking golden toast in the top-right corner when a hare is caught.</summary>
        sealed class GoldenHareToast : MonoBehaviour
        {
            const float HoldDuration = 1.6f;
            const float FadeDuration = 0.6f;

            static GoldenHareToast s_active;

            CanvasGroup _group;
            Text _label;
            float _age;

            public static void Show(string message)
            {
                if (s_active == null)
                {
                    var root = new GameObject("Golden Hare Toast");
                    var canvas = root.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 25;
                    var scaler = root.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);

                    var group = root.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.interactable = false;

                    var labelObject = new GameObject("Label", typeof(RectTransform));
                    labelObject.transform.SetParent(root.transform, false);
                    var label = labelObject.AddComponent<Text>();
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    label.fontSize = 34;
                    label.fontStyle = FontStyle.Bold;
                    label.alignment = TextAnchor.UpperRight;
                    label.color = GoldText;
                    label.raycastTarget = false;

                    var outline = labelObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0.16f, 0.09f, 0.02f, 0.85f);
                    outline.effectDistance = new Vector2(2f, -2f);

                    RectTransform rect = label.rectTransform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
                    rect.anchoredPosition = new Vector2(-42f, -34f);
                    rect.sizeDelta = new Vector2(560f, 64f);

                    s_active = root.AddComponent<GoldenHareToast>();
                    s_active._group = group;
                    s_active._label = label;
                }

                s_active._label.text = message;
                s_active._age = 0f;
                s_active._group.alpha = 1f;
            }

            void Update()
            {
                _age += Time.unscaledDeltaTime;
                if (_age >= HoldDuration + FadeDuration)
                {
                    Destroy(gameObject);
                    return;
                }

                if (_age > HoldDuration)
                {
                    _group.alpha = 1f - (_age - HoldDuration) / FadeDuration;
                }
            }

            void OnDestroy()
            {
                if (s_active == this)
                {
                    s_active = null;
                }
            }
        }
    }
}
