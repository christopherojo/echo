using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Continuously flowing rapid water barrier across a Saltcoast exit crossing (PT-28): replaces flat yellow barrier
    /// lines during crab encounters with a roaring sculpted Echo/Water waterfall torrent that actively sweeps players
    /// laterally over the seaward lip into <see cref="OceanWaterHazard"/> until all crab waves are defeated, then cleanly
    /// subsides.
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
        [SerializeField] float _lateralPushSpeed = 16.5f;

        [Tooltip("Gentle back current resisting forward crossing while the torrent sweeps players laterally off the edge (m/s).")]
        [SerializeField] float _backPushSpeed = 0.8f;

        [Tooltip("Local direction (+1 = local right, -1 = local left) the rapid water surges toward.")]
        [SerializeField] float _flowSign = 1f;

        readonly Dictionary<PlayerController, float> _edgePinTime = new Dictionary<PlayerController, float>();
        readonly Dictionary<PlayerController, float> _tossRemaining = new Dictionary<PlayerController, float>();
        float _sprayTimer;
        Vector3 _baseScale = Vector3.one;
        Vector3 _crestBasePos;
        Vector3 _crestBaseScale = Vector3.one;
        bool _cached;

        /// <summary>Total frames/pushes applied to players attempting to cross while active.</summary>
        public int PushesApplied { get; private set; }

        /// <summary>Number of times the waterfall lip swept a pinned player clean over the seaward rail into the ocean.</summary>
        public int WashedOverEdge { get; private set; }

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
                _crestBasePos = _crestVisual.localPosition;
                _crestBaseScale = _crestVisual.localScale;
            }
        }

        void OnEnable()
        {
            CacheScales();
            _edgePinTime.Clear();
            _tossRemaining.Clear();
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

            // Animate roaring rushing torrent thickness and rolling sculpted whitewater crest.
            if (_streamVisual != null)
            {
                float surge = 1f + 0.10f * Mathf.Sin(t * 7.2f) + 0.06f * Mathf.Sin(t * 13.0f);
                _streamVisual.localScale = new Vector3(_baseScale.x, _baseScale.y * surge, _baseScale.z);
            }

            if (_crestVisual != null)
            {
                float slide = Mathf.Repeat(t * 2.4f, 1f) - 0.5f;
                float bob = 0.06f * Mathf.Sin(t * 10.5f);
                _crestVisual.localPosition = _crestBasePos + new Vector3(slide * _width * 0.16f * _flowSign, bob, 0.08f * Mathf.Sin(t * 6.4f));
                _crestVisual.localScale = new Vector3(_crestBaseScale.x, _crestBaseScale.y * (1f + 0.16f * Mathf.Sin(t * 9.5f)), _crestBaseScale.z);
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
            if (_joinManager == null || Time.deltaTime <= 1e-6f)
            {
                return;
            }

            float halfW = _width * 0.55f;
            float halfD = _depth * 0.58f;
            Vector3 flowWorld = transform.right * _flowSign;
            Vector3 backWorld = -transform.forward;

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    _edgePinTime.Remove(player);
                    _tossRemaining.Remove(player);
                    continue;
                }

                // Active wave-crest toss carries a player who hit the seaward lip cleanly over the 0.92 m rail into deep water.
                if (_tossRemaining.TryGetValue(player, out float rem) && rem > 0f)
                {
                    float step = Mathf.Min(rem, Time.deltaTime);
                    rem -= step;
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                    {
                        float tNorm = 1f - rem / 0.36f;
                        // Strong upward crest arc in the first half to overcome gravity and clear the 0.92 m parapet,
                        // followed by a brisk outward waterfall throw past the shore rocks into the deep ocean below.
                        float upSpeed = tNorm < 0.50f ? 12.5f : 1.0f;
                        Vector3 arc = (Vector3.up * upSpeed + flowWorld * 23.5f) * step;
                        cc.Move(arc);
                    }

                    if (rem <= 0f)
                    {
                        _tossRemaining.Remove(player);
                    }
                    else
                    {
                        _tossRemaining[player] = rem;
                    }

                    continue;
                }

                Vector3 local = transform.InverseTransformPoint(player.transform.position);
                if (Mathf.Abs(local.x) > halfW || Mathf.Abs(local.z) > halfD || local.y < -1.2f || local.y > 2.2f)
                {
                    _edgePinTime.Remove(player);
                    continue;
                }

                PushesApplied++;
                Vector3 before = player.transform.position;
                Vector3 push = (flowWorld * _lateralPushSpeed + backWorld * _backPushSpeed) * Time.deltaTime;
                player.Shove(push);
                float movedFlow = Vector3.Dot(player.transform.position - before, flowWorld);
                float expectedFlow = _lateralPushSpeed * Time.deltaTime;
                SoundPlayer.PlayCue(lib => lib.TideDraw, volume: 0.65f, pitchJitter: 0.05f, cooldown: 0.35f, worldPos: player.transform.position);

                // When the torrent pins a grounded player against the seaward lip (SL_Rail), crest upward & wash them right off the edge!
                bool nearSeaLip = local.x * _flowSign >= _width * 0.20f;
                bool blockedByLip = movedFlow < expectedFlow * 0.45f;
                if (nearSeaLip && blockedByLip)
                {
                    float pinned = (_edgePinTime.TryGetValue(player, out float prev) ? prev : 0f) + Time.deltaTime;
                    _edgePinTime[player] = pinned;
                    if (pinned >= 0.05f)
                    {
                        _edgePinTime.Remove(player);
                        _tossRemaining[player] = 0.36f;
                        WashedOverEdge++;
                        SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.15f, worldPos: player.transform.position);
                        Material debris = ShardBurst.DefaultMaterial;
                        if (debris != null)
                        {
                            ShardBurst.Spawn(debris, player.transform.position + Vector3.up * 0.5f, (flowWorld + Vector3.up * 0.7f).normalized, Foam, Torrent, 16, 6.2f, 0.16f);
                        }
                    }
                }
                else
                {
                    _edgePinTime.Remove(player);
                }
            }
        }
    }
}
