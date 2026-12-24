using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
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
        [SerializeField] float _ripple = 1.4f;

        [Tooltip("Arrows on the ledges, in the order the wave passes them.")]
        [SerializeField] Renderer[] _arrows = new Renderer[0];

        readonly Dictionary<PlayerController, bool> _far = new Dictionary<PlayerController, bool>();
        readonly HashSet<Enemy> _washed = new HashSet<Enemy>();
        readonly Collider[] _touched = new Collider[24];
        TideCycle _cycle;
        MaterialPropertyBlock _block;
        TidePhase _prevPhase;

        public TideCycle Cycle => _cycle;
        public int Caught { get; private set; }

        /// <summary>Enemies thrown over so far.</summary>
        public int Washed { get; private set; }

        void Awake()
        {
            _cycle = new TideCycle(_config, _channel, _fromX, _toX, 0f);
            _block = new MaterialPropertyBlock();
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
            _wave.gameObject.SetActive(shown);
            if (shown)
            {
                _wave.localPosition = new Vector3(_cycle.CrestX, _wave.localPosition.y, _wave.localPosition.z);
                _wave.localScale = new Vector3(1f, Mathf.Max(0.01f, _cycle.Height), 1f);
                Ripple();
            }

            bool coming = _cycle.Phase == TidePhase.Rising || _cycle.Phase == TidePhase.Sweeping;
            for (int i = 0; i < _arrows.Length; i++)
            {
                // Pairs, one on each ledge, light one after another and go out behind the wave.
                float place = (i / 2 + 0.5f) / Mathf.Max(1, _arrows.Length / 2);
                float lit = _cycle.Phase == TidePhase.Rising ? Mathf.Clamp01((_cycle.Height - place * 0.7f) * 8f) : 1f;
                float passed = _cycle.Phase == TidePhase.Sweeping ? Mathf.Clamp01((_cycle.PhaseTime / _config.SweepTime - place) * 8f) : 0f;
                float glow = coming ? lit * (1f - passed) : 0f;
                _arrows[i].enabled = glow > 0.01f;
                _block.SetFloat(FadeId, glow);
                _arrows[i].SetPropertyBlock(_block);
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
