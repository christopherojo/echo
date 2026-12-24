using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Continuously flowing rapid water barrier across a Saltcoast exit crossing (PT-28): replaces flat yellow barrier
    /// lines during crab encounters with a roaring foaming torrent that actively pushes players laterally off the edge
    /// and holds them back until all crab waves are defeated, then cleanly subsides.
    /// </summary>
    public sealed class FlowingWaterBarrier : MonoBehaviour
    {
        static readonly Color Foam = new Color(0.94f, 0.99f, 1f);
        static readonly Color Torrent = new Color(0.26f, 0.78f, 0.86f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Transform _streamVisual;
        [SerializeField] Transform _crestVisual;
        [SerializeField] float _width = 6f;
        [SerializeField] float _depth = 2.6f;

        [Tooltip("Lateral push speed carrying anyone who enters the torrent toward the seaward edge (m/s).")]
        [SerializeField] float _lateralPushSpeed = 12.5f;

        [Tooltip("Backward push speed resisting forward crossing while the crabs remain alive (m/s).")]
        [SerializeField] float _backPushSpeed = 8.5f;

        [Tooltip("Local direction (+1 = local right, -1 = local left) the rapid water surges toward.")]
        [SerializeField] float _flowSign = 1f;

        float _sprayTimer;
        Vector3 _baseScale = Vector3.one;
        Vector3 _crestBaseScale = Vector3.one;
        bool _cached;

        /// <summary>Total frames/pushes applied to players attempting to cross while active.</summary>
        public int PushesApplied { get; private set; }

        void CacheScales()
        {
            if (_cached)
            {
                return;
            }

            _cached = true;
            if (_streamVisual != null)
            {
                _baseScale = _streamVisual.localScale;
            }

            if (_crestVisual != null)
            {
                _crestBaseScale = _crestVisual.localScale;
            }
        }

        void OnEnable()
        {
            CacheScales();
            SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.72f, pitchJitter: 0.04f, cooldown: 0.2f, worldPos: transform.position);
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            CacheScales();
            float t = Time.time;

            // Animate roaring rushing torrent thickness and rolling white foam crest.
            if (_streamVisual != null)
            {
                float surge = 1f + 0.14f * Mathf.Sin(t * 7.5f) + 0.08f * Mathf.Sin(t * 13.2f);
                _streamVisual.localScale = new Vector3(_baseScale.x, _baseScale.y * surge, _baseScale.z);
            }

            if (_crestVisual != null)
            {
                float slide = Mathf.Repeat(t * 2.8f, 1f) - 0.5f;
                float bob = 0.08f * Mathf.Sin(t * 11f);
                _crestVisual.localPosition = new Vector3(slide * _width * 0.25f * _flowSign, 0.36f + bob, -0.35f + 0.12f * Mathf.Sin(t * 6.4f));
                _crestVisual.localScale = new Vector3(_crestBaseScale.x, _crestBaseScale.y * (1f + 0.18f * Mathf.Sin(t * 9.5f)), _crestBaseScale.z);
            }

            // Continuous foaming spray particles sweeping across the crossing.
            _sprayTimer += Time.deltaTime;
            if (_sprayTimer >= 0.14f)
            {
                _sprayTimer = 0f;
                Material debris = ShardBurst.DefaultMaterial;
                if (debris != null)
                {
                    float offset = Random.Range(-_width * 0.42f, _width * 0.42f);
                    Vector3 at = transform.TransformPoint(new Vector3(offset, 0.28f, Random.Range(-_depth * 0.35f, _depth * 0.35f)));
                    Vector3 flowDir = (transform.right * _flowSign + Vector3.up * 0.45f).normalized;
                    ShardBurst.Spawn(debris, at, flowDir, Foam, Torrent, 4, 4.2f, 0.12f);
                }
            }

            PushPlayers();
        }

        void PushPlayers()
        {
            if (_joinManager == null)
            {
                return;
            }

            float halfW = _width * 0.52f;
            float halfD = _depth * 0.55f;
            Vector3 flowWorld = transform.right * _flowSign;
            Vector3 backWorld = -transform.forward;

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                if (Mathf.Abs(local.x) > halfW || Mathf.Abs(local.z) > halfD || local.y < -1.2f || local.y > 2.2f)
                {
                    continue;
                }

                PushesApplied++;
                Vector3 push = (flowWorld * _lateralPushSpeed + backWorld * _backPushSpeed) * Time.deltaTime;
                player.Shove(push);
                SoundPlayer.PlayCue(lib => lib.TideDraw, volume: 0.65f, pitchJitter: 0.05f, cooldown: 0.35f, worldPos: player.transform.position);
            }
        }
    }
}
