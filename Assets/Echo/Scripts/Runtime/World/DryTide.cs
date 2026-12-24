using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The dry tide in the scene: runs one <see cref="TideCycle"/> while somebody is near, shows its wave and the arrows that
    /// warn of it, and carries whoever it catches back to the last ledge they stood on. Enemies have no such luck: it
    /// throws them over and hurts them, so luring them in is worth it. The wave runs along this object's X; players cross
    /// along its Z.
    /// </summary>
    public sealed class DryTide : MonoBehaviour
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] DryTideConfig _config;

        [Tooltip("Where it can hit, seen from here: x min, z min, width, depth. The ledges are at both ends of its depth.")]
        [SerializeField] Rect _channel;

        [Tooltip("The crest rises here and falls there (X).")]
        [SerializeField] float _fromX = -4f;
        [SerializeField] float _toX = 4f;

        [Tooltip("Height of the ledges above the channel's floor (m).")]
        [SerializeField] float _ledgeHeight;

        [Tooltip("Waves only rise while a living player is this near its ends (m).")]
        [SerializeField] float _near = 4f;

        [Tooltip("A carried player is put down this far from the channel (m).")]
        [SerializeField] float _ledgeDepth = 1.6f;

        [Tooltip("The wave: moved along X, squashed when it rises and falls. Its blend shapes ripple the lip in turn.")]
        [SerializeField] Transform _wave;
        [SerializeField] SkinnedMeshRenderer _lip;

        [Tooltip("Ripples per second.")]
        [SerializeField] float _ripple = 2.6f;

        [Tooltip("Optional legacy arrows (unused after PT-27 wave crest overhaul).")]
        [SerializeField] Renderer[] _arrows = new Renderer[0];

        [Tooltip("Crest pitch angle (degrees) as the wave rises out of the channel ground (PT-27).")]
        [SerializeField] float _riseCrestAngle = 45f;

        [Tooltip("Vertical rise depth below the channel floor as the wave emerges (m).")]
        [SerializeField] float _riseDepth = 0.72f;

        static readonly Color FoamColor = new Color(0.94f, 0.99f, 1f);
        static readonly Color CrestCyan = new Color(0.45f, 0.86f, 0.96f);

        readonly Dictionary<PlayerController, bool> _far = new Dictionary<PlayerController, bool>();
        readonly HashSet<Enemy> _washed = new HashSet<Enemy>();
        readonly Collider[] _touched = new Collider[24];
        TideCycle _cycle;
        MaterialPropertyBlock _block;
        TidePhase _prevPhase;
        float _waveBaseY;
        float _waveBaseZ;
        float _sprayTimer;

        public TideCycle Cycle => _cycle;
        public int Caught { get; private set; }

        /// <summary>Enemies thrown over so far.</summary>
        public int Washed { get; private set; }

        void Awake()
        {
            _cycle = new TideCycle(_config, _channel, _fromX, _toX, 0f);
            _block = new MaterialPropertyBlock();
            if (_wave != null)
            {
                _waveBaseY = _wave.localPosition.y;
                _waveBaseZ = _wave.localPosition.z;
            }

            Present();
        }

        Vector3 Local(Vector3 position) => transform.InverseTransformPoint(position);

        bool IsNear(Vector3 position)
        {
            Vector3 at = Local(position);
            return at.z >= _channel.yMin - _near && at.z <= _channel.yMax + _near && Mathf.Abs(at.x - _channel.center.x) <= _channel.width;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _cycle.Tick(Time.deltaTime, PartyFight.Anyone(_joinManager.Players, IsNear));
            if (_cycle.Phase != _prevPhase)
            {
                Vector3 soundPos = _wave != null ? _wave.position : transform.position;
                switch (_cycle.Phase)
                {
                    case TidePhase.Rising:
                        SoundPlayer.PlayCue(lib => lib.TideDraw, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: soundPos);
                        break;
                    case TidePhase.Sweeping:
                        SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.95f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: soundPos);
                        break;
                    case TidePhase.Falling:
                        SoundPlayer.PlayCue(lib => lib.FoamFall, volume: 0.75f, pitchJitter: 0.02f, cooldown: 0.1f, worldPos: soundPos);
                        break;
                }

                _prevPhase = _cycle.Phase;
            }
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = Local(player.transform.position);
                if (at.z <= _channel.yMin || at.z >= _channel.yMax)
                {
                    _far[player] = at.z >= _channel.yMax;
                }
                else if (!player.IsDead && _cycle.Catches(at, player.BodyRadius))
                {
                    CarryBack(player, at);
                }
            }

            WashEnemies();
            Present();
        }

        void CarryBack(PlayerController player, Vector3 at)
        {
            Caught++;
            bool far = _far.TryGetValue(player, out bool last) && last;
            var ledge = new Vector3(Mathf.Clamp(at.x, _channel.xMin + 0.8f, _channel.xMax - 0.8f), _ledgeHeight,
                far ? _channel.yMax + _ledgeDepth : _channel.yMin - _ledgeDepth);

            // Down to a last sliver of health, never dead.
            player.CarryTo(transform.TransformPoint(ledge), Mathf.Min(_config.Damage, player.Life.Health.Current - 1f));
        }

        void WashEnemies()
        {
            if (_cycle.Phase != TidePhase.Sweeping || _cycle.Harmless)
            {
                _washed.Clear();
                return;
            }

            var crest = new Vector3(_cycle.CrestX, _config.CrestHeight * 0.5f, _channel.center.y);
            var half = new Vector3(_config.CrestHalfWidth, _config.CrestHeight * 0.5f, _channel.height * 0.5f);
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(crest), half, _touched, transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var enemy = _touched[i].GetComponentInParent<Enemy>();
                if (enemy != null && !enemy.IsDead && _washed.Add(enemy))
                {
                    Washed++;
                    enemy.Wash(transform.right, _config.EnemyDamage);
                }
            }
        }

        void Present()
        {
            bool shown = _cycle.Height > 0.01f;
            if (_wave != null)
            {
                _wave.gameObject.SetActive(shown);
            }

            if (shown && _wave != null)
            {
                float h = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_cycle.Height));
                float yOffset;
                float tiltZ;
                float scaleY;
                switch (_cycle.Phase)
                {
                    case TidePhase.Rising:
                        // Rise smoothly out of the sand channel at a 45° forward cresting angle (PT-27).
                        yOffset = Mathf.Lerp(-_riseDepth, 0f, h);
                        tiltZ = -Mathf.Lerp(_riseCrestAngle, 22f, h * h);
                        scaleY = Mathf.Lerp(0.32f, 1.05f, h);
                        break;

                    case TidePhase.Sweeping:
                        // Lean dynamically forward into the rapid surge with subtle crest swell.
                        float sweepU = Mathf.Clamp01(_cycle.PhaseTime / Mathf.Max(0.05f, _config.SweepTime));
                        yOffset = 0.04f * Mathf.Sin(sweepU * Mathf.PI);
                        tiltZ = -Mathf.Lerp(24f, 14f, sweepU);
                        scaleY = 1.0f + 0.08f * Mathf.Sin(sweepU * Mathf.PI);
                        break;

                    default: // Falling
                        yOffset = Mathf.Lerp(-_riseDepth, 0f, h);
                        tiltZ = -Mathf.Lerp(36f, 14f, h);
                        scaleY = Mathf.Lerp(0.20f, 1.0f, h);
                        break;
                }

                _wave.localPosition = new Vector3(_cycle.CrestX, _waveBaseY + yOffset, _waveBaseZ);
                _wave.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                _wave.localScale = new Vector3(1f, Mathf.Max(0.05f, scaleY), 1f);
                Ripple();

                // Emit crisp sea-spray along the rising & sweeping wave crest.
                _sprayTimer += Time.deltaTime;
                if ((_cycle.Phase == TidePhase.Rising || _cycle.Phase == TidePhase.Sweeping) && _sprayTimer >= 0.08f)
                {
                    _sprayTimer = 0f;
                    Material debris = ShardBurst.DefaultMaterial;
                    if (debris != null)
                    {
                        float alongZ = Random.Range(_channel.yMin * 0.75f, _channel.yMax * 0.75f);
                        Vector3 at = transform.TransformPoint(new Vector3(_cycle.CrestX, 0.35f * h, alongZ));
                        Vector3 dir = (transform.right * 0.8f + Vector3.up * 0.7f).normalized;
                        ShardBurst.Spawn(debris, at, dir, FoamColor, CrestCyan, 4, 4.4f, 0.12f);
                    }
                }
            }

            // Keep any legacy arrows completely hidden (removed in PT-27).
            for (int i = 0; i < _arrows.Length; i++)
            {
                if (_arrows[i] != null)
                {
                    _arrows[i].enabled = false;
                }
            }
        }

        void Ripple()
        {
            int shapes = _lip != null && _lip.sharedMesh != null ? _lip.sharedMesh.blendShapeCount : 0;
            float at = Time.time * _ripple * shapes;
            for (int i = 0; i < shapes; i++)
            {
                float away = Mathf.Abs(Mathf.Repeat(at - i + shapes * 0.5f, shapes) - shapes * 0.5f);
                _lip.SetBlendShapeWeight(i, 100f * Mathf.Clamp01(1f - away));
            }
        }
    }
}
