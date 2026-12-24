using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;

namespace Echo.Level
{
    /// <summary>
    /// When any living player reaches it, the whole party respawns here from then on (and after falling into a pit).
    /// Checkpoints only move forward: reaching an earlier one again does nothing. On open ground, those that share an order may
    /// be marked to count again: then the party returns to the last of them it was at.
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color InactiveColor = new Color(0.45f, 0.45f, 0.5f);
        static readonly Color ActiveColor = new Color(0.35f, 0.85f, 1f);
        static readonly Color RefugeGold = new Color(1f, 0.84f, 0.42f);
        static readonly Color RefugeViolet = new Color(0.68f, 0.44f, 1f);
        const float PulseDuration = 1.4f;

        [SerializeField] LevelConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Position along the level; higher is further. The level start counts as -1.")]
        [SerializeField] int _order;

        [Tooltip("Coming back to it counts again, unless a later one was reached since.")]
        [SerializeField] bool _again;

        [Tooltip("Placeholder marker that lights up once reached.")]
        [SerializeField] Renderer _marker;

        MaterialPropertyBlock _block;
        bool _wasHere;
        Light _refugeLight;
        CheckpointCampfireBeacon _campfire;
        float _pulseTimer = -1f;

        public int Order => _order;
        public bool IsReached { get; private set; }
        public CheckpointCampfireBeacon Campfire => _campfire;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            SetColor(InactiveColor);
            _campfire = CheckpointCampfireBeacon.Attach(gameObject);
            _campfire?.SetLit(false);
        }

        void Update()
        {
            UpdatePulse(Time.deltaTime);
            if (_joinManager == null)
            {
                return;
            }

            bool here = AnyoneHere();
            if (here && !_wasHere)
            {
                if (!IsReached || _again)
                {
                    Reach();
                }
                else
                {
                    TryRestAndRefillAtLitShrine();
                }
            }

            _wasHere = here;
        }

        bool AnyoneHere()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - transform.position;
                bool inRange = Mathf.Abs(offset.y) <= _config.CheckpointHeight
                    && new Vector2(offset.x, offset.z).magnitude <= _config.CheckpointRadius;
                if (inRange)
                {
                    return true;
                }
            }

            return false;
        }

        void Reach()
        {
            IsReached = true;
            if (_joinManager.SetCheckpoint(transform.position, _order, _again))
            {
                SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.85f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position);
                Material debris = ShardBurst.DefaultMaterial;
                if (debris != null)
                {
                    ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.25f, Vector3.up, RefugeGold, RefugeViolet, 26, 4.2f, 0.16f);
                    ShardBurst.Spawn(debris, transform.position + Vector3.up * 0.65f, Vector3.up, RefugeViolet, Color.white, 12, 2.8f, 0.1f);
                }

                TriggerLightPulse();

                bool refilledAny = RefillPartyFlasks();
                CheckpointRefugeVfx.SpawnRefuge(transform.position, flaskRefilled: refilledAny);

                if (refilledAny)
                {
                    SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.65f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
                    FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "Checkpoint · Flasks Refilled", ActiveColor);
                }
                else
                {
                    FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "Checkpoint", ActiveColor);
                }
            }

            SetColor(ActiveColor);
            _campfire?.SetLit(true, triggerFlare: true);
        }

        void TryRestAndRefillAtLitShrine()
        {
            if (!RefillPartyFlasks())
            {
                return;
            }

            TriggerLightPulse();
            _campfire?.SetLit(true, triggerFlare: true);
            CheckpointRefugeVfx.SpawnRefuge(transform.position, flaskRefilled: true);
            SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.65f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
            FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "Flasks Refilled", ActiveColor);
        }

        bool RefillPartyFlasks()
        {
            bool refilledAny = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && !player.IsDead && player.TryRefillFlaskAtCheckpoint())
                {
                    refilledAny = true;
                }
            }

            return refilledAny;
        }

        void TriggerLightPulse()
        {
            if (_refugeLight == null)
            {
                var lightObj = new GameObject("Refuge Light");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = Vector3.up * 1.4f;
                _refugeLight = lightObj.AddComponent<Light>();
                _refugeLight.type = LightType.Point;
                _refugeLight.range = 7.5f;
                _refugeLight.color = Color.Lerp(RefugeGold, RefugeViolet, 0.35f);
                _refugeLight.shadows = LightShadows.None;
            }

            _pulseTimer = 0f;
            _refugeLight.intensity = 4.2f;
        }

        void UpdatePulse(float dt)
        {
            if (_refugeLight == null || _pulseTimer < 0f)
            {
                return;
            }

            _pulseTimer += dt;
            float t = Mathf.Clamp01(_pulseTimer / PulseDuration);
            if (t < 0.18f)
            {
                _refugeLight.intensity = Mathf.Lerp(1.8f, 4.6f, t / 0.18f);
            }
            else
            {
                float k = (t - 0.18f) / 0.82f;
                float decay = 1f - Mathf.Pow(1f - k, 3f);
                _refugeLight.intensity = Mathf.Lerp(4.6f, 0.7f, decay);
            }
        }

        void SetColor(Color color)
        {
            if (_marker == null)
            {
                return;
            }

            _block.SetColor(BaseColorId, color);
            _marker.SetPropertyBlock(_block);
        }
    }
}
