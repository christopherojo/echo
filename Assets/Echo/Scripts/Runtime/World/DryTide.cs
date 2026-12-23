using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The dry tide in the scene: runs one <see cref="TideCycle"/> while somebody is near, shows its wave and
    /// the arrows that warn of it, and carries whoever it catches back to the last ledge they stood on. Nobody else moves.
    /// </summary>
    public sealed class DryTide : MonoBehaviour
    {
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] DryTideConfig _config;

        [Tooltip("Where it can hit: x min, z min, width, depth. The ledges are south and north of it.")]
        [SerializeField] Rect _channel;

        [Tooltip("The crest rises here and falls there (X).")]
        [SerializeField] float _fromX = 8f;
        [SerializeField] float _toX = 16f;

        [Tooltip("Waves only rise while a living player is between these (Z).")]
        [SerializeField] float _startZ;
        [SerializeField] float _endZ;

        [Tooltip("A carried player is put down this far from the channel (m).")]
        [SerializeField] float _ledgeDepth = 1.6f;

        [Tooltip("The wave: moved along X, squashed when it rises and falls. Its blend shapes ripple the lip in turn.")]
        [SerializeField] Transform _wave;
        [SerializeField] SkinnedMeshRenderer _lip;

        [Tooltip("Ripples per second.")]
        [SerializeField] float _ripple = 1.4f;

        [Tooltip("Arrows on the ledges, in the order the wave passes them.")]
        [SerializeField] Renderer[] _arrows = new Renderer[0];

        readonly Dictionary<PlayerController, bool> _north = new Dictionary<PlayerController, bool>();
        TideCycle _cycle;
        MaterialPropertyBlock _block;

        public TideCycle Cycle => _cycle;
        public int Caught { get; private set; }

        void Awake()
        {
            _cycle = new TideCycle(_config, _channel, _fromX, _toX, transform.position.y);
            _block = new MaterialPropertyBlock();
            Present();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _cycle.Tick(Time.deltaTime, PartyFight.Anyone(_joinManager.Players, position => position.z >= _startZ && position.z <= _endZ));
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 at = player.transform.position;
                if (at.z <= _channel.yMin || at.z >= _channel.yMax)
                {
                    _north[player] = at.z >= _channel.yMax;
                }
                else if (!player.IsDead && _cycle.Catches(at, player.BodyRadius))
                {
                    CarryBack(player);
                }
            }

            Present();
        }

        void CarryBack(PlayerController player)
        {
            Caught++;
            bool north = _north.TryGetValue(player, out bool last) && last;
            var ledge = new Vector3(Mathf.Clamp(player.transform.position.x, _channel.xMin + 0.8f, _channel.xMax - 0.8f), transform.position.y,
                north ? _channel.yMax + _ledgeDepth : _channel.yMin - _ledgeDepth);

            // Down to a last sliver of health, never dead.
            player.CarryTo(ledge, Mathf.Min(_config.Damage, player.Life.Health.Current - 1f));
        }

        void Present()
        {
            bool shown = _cycle.Height > 0.01f;
            _wave.gameObject.SetActive(shown);
            if (shown)
            {
                _wave.position = new Vector3(_cycle.CrestX, _wave.position.y, _wave.position.z);
                _wave.localScale = new Vector3(1f, Mathf.Max(0.01f, _cycle.Height), 1f);
                Ripple();
            }

            bool coming = _cycle.Phase == TidePhase.Rising || _cycle.Phase == TidePhase.Sweeping;
            for (int i = 0; i < _arrows.Length; i++)
            {
                // Pairs, south and north of the channel, light one after another and go out behind the wave.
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
