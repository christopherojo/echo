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
    /// be marked to count again: then the party returns to the last of them it was at. Every rest there keeps what the party has
    /// become since (<see cref="PartyReturn"/>), and is shown by its flame alone. It heals nobody and fills nothing (N221): before a boss a well does (<see cref="Echo.World.BossWell"/>).
    /// While a boss has the party shut in none can be reached, and one behind a boss counts only once the boss is beaten (N229).
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour, IStageWork
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color InactiveColor = new Color(0.45f, 0.45f, 0.5f);
        static readonly Color ActiveColor = new Color(1f, 0.84f, 0.42f);
        static readonly Color RefugeGold = new Color(1f, 0.84f, 0.42f);
        static readonly Color RefugeViolet = new Color(0.68f, 0.44f, 1f);
        const float PulseDuration = 1.4f;

        [SerializeField] LevelConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("Position along the level; higher is further. The level start counts as -1.")]
        [SerializeField] int _order;

        [Tooltip("Coming back to it counts again, unless a later one was reached since.")]
        [SerializeField] bool _again;

        [Tooltip("Optional: the boss's ground it lies behind. It can't be reached before that is won.")]
        [SerializeField] MonoBehaviour _after;

        [Tooltip("Optional: the ground that counts as having come to it, where it stands beside a way they could pass it on. Without a reach it is the ground round it.")]
        [SerializeField] Vector3 _passedAt;
        [Min(0f)] [SerializeField] float _passedReach;

        [Tooltip("Placeholder marker that lights up once reached.")]
        [SerializeField] Renderer _marker;

        MaterialPropertyBlock _block;
        bool _wasHere;
        Light _refugeLight;
        CheckpointMark _mark;
        CheckpointCampfireBeacon _campfire;
        float _pulseTimer = -1f;

        public int Order => _order;
        public bool IsReached { get; private set; }

        /// <summary>This stage's own sign for it; null where a plain campfire stands (Arena, training).</summary>
        public CheckpointMark Mark => _mark;
        public CheckpointCampfireBeacon Campfire => _campfire;

        public int Done => IsReached ? 1 : 0;

        /// <summary>It burns already, and whoever Continue puts beside it isn't just coming to it.</summary>
        public void SetDone(int done)
        {
            IsReached = true;
            _wasHere = true;
            SetColor(ActiveColor);
            Shine(true, flare: false);
        }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            SetColor(InactiveColor);
        }

        void Start()
        {
            _mark = CheckpointMark.Put(transform.position, gameObject.scene);
            if (_mark == null)
            {
                _campfire = CheckpointCampfireBeacon.Attach(gameObject);
            }

            Shine(IsReached, flare: false);
        }

        void Update()
        {
            UpdatePulse(Time.deltaTime);
            if (_joinManager == null)
            {
                return;
            }

            bool here = IsOpen && AnyoneHere();
            if (here && !_wasHere)
            {
                if (!IsReached || _again)
                {
                    Reach();
                }
                else
                {
                    Rest();
                }
            }

            _wasHere = here;
        }

        /// <summary>Whatever has to be beaten before it is.</summary>
        bool IsOpen => IsReached || !(_after is IStageWork before) || before.Done != 0;

        bool AnyoneHere()
        {
            bool ownGround = _passedReach > 0f;
            Vector3 middle = ownGround ? _passedAt : transform.position;
            float reach = ownGround ? _passedReach : _config.CheckpointRadius;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || player.IsShutIn)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - middle;
                bool inRange = Mathf.Abs(offset.y) <= _config.CheckpointHeight
                    && new Vector2(offset.x, offset.z).magnitude <= reach;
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
                CheckpointRefugeVfx.SpawnRefuge(transform.position);
            }

            Keep();
            SetColor(ActiveColor);
            Shine(true, flare: true);
        }

        void Rest()
        {
            Keep();
            TriggerLightPulse();
            Shine(true, flare: true);
        }

        /// <summary>Someone may rest at an earlier one while the party would come back at a later: what they have is kept all the same.</summary>
        void Keep()
        {
            PartyReturn back = PartyReturn.Here;
            if (back != null && back.Party == _joinManager)
            {
                back.Save();
            }
        }

        void Shine(bool lit, bool flare)
        {
            if (_mark != null)
            {
                _mark.SetLit(lit, flare);
            }

            if (_campfire != null)
            {
                _campfire.SetLit(lit, triggerFlare: flare);
            }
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
