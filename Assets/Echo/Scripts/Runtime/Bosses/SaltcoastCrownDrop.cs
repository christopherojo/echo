using System;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Floating glowing Crown Piece dropped on boss defeat (Guard-lord, Mirror Ray — PT-29): hovers, spins, and
    /// pulses with golden-violet light until any living player walks over it to collect it and unlock the way on.
    /// </summary>
    public sealed class SaltcoastCrownDrop : MonoBehaviour
    {
        static readonly Color CrownGold = new Color(1f, 0.86f, 0.35f);
        static readonly Color CrownViolet = new Color(0.72f, 0.44f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Transform _visual;
        [SerializeField] float _pickupRadius = 2.15f;
        [SerializeField] float _hoverHeight = 1.05f;
        [SerializeField] string _pickupLabel = "CROWN PIECE RECOVERED";

        Vector3 _anchor;
        float _spawnTime;
        Light _light;

        public bool IsDropped { get; private set; }
        public bool IsCollected { get; private set; }
        public event Action Collected;

        void Awake()
        {
            _anchor = transform.position;
            _light = GetComponentInChildren<Light>(true);
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }
        }

        /// <summary>Spawns/reveals the floating glowing Crown Piece at <paramref name="worldGroundPos"/>.</summary>
        public void DropAt(Vector3 worldGroundPos)
        {
            if (IsCollected)
            {
                return;
            }

            _anchor = worldGroundPos;
            transform.position = _anchor + Vector3.up * _hoverHeight;
            IsDropped = true;
            _spawnTime = 0f;
            if (_visual != null)
            {
                _visual.gameObject.SetActive(true);
            }

            if (_light != null)
            {
                _light.enabled = true;
            }

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.85f, pitchJitter: 0.02f, cooldown: 0.08f, worldPos: transform.position);
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, transform.position, Vector3.up, CrownGold, CrownViolet, 24, 5.5f, 0.16f);
            }
        }

        /// <summary>Hides the crown piece (e.g. on fight reset).</summary>
        public void ResetDrop()
        {
            IsDropped = false;
            IsCollected = false;
            _spawnTime = 0f;
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }

            if (_light != null)
            {
                _light.enabled = false;
            }
        }

        void Update()
        {
            if (!IsDropped || IsCollected || GamePause.IsPaused)
            {
                return;
            }

            _spawnTime += Time.deltaTime;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_spawnTime / 0.55f));
            float bob = Mathf.Sin(Time.time * 2.8f) * 0.16f;
            transform.position = _anchor + Vector3.up * (_hoverHeight * rise + bob);

            if (_visual != null)
            {
                _visual.rotation = Quaternion.Euler(14f * Mathf.Sin(Time.time * 1.9f), Time.time * 88f, 0f);
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 4.5f);
                _visual.localScale = Vector3.one * pulse;
            }

            if (_light != null)
            {
                _light.intensity = 2.6f + 0.6f * Mathf.Sin(Time.time * 4.5f);
            }

            if (_spawnTime >= 0.25f && AnyCollectorInRange())
            {
                Collect();
            }
        }

        bool AnyCollectorInRange()
        {
            if (_joinManager == null)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _anchor;
                offset.y = 0f;
                if (offset.magnitude <= _pickupRadius)
                {
                    return true;
                }
            }

            return false;
        }

        public void Collect()
        {
            if (IsCollected)
            {
                return;
            }

            IsCollected = true;
            IsDropped = false;
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }

            if (_light != null)
            {
                _light.enabled = false;
            }

            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.95f, pitchJitter: 0f, cooldown: 0.08f, worldPos: transform.position, duckAmbience: true);
            Material debris = ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, transform.position, Vector3.up, CrownGold, Color.white, 34, 7.2f, 0.2f);
                ShardBurst.Spawn(debris, transform.position, Vector3.up, CrownViolet, CrownGold, 18, 5.2f, 0.14f);
            }

            FloatingText.Spawn(transform.position + Vector3.up * 0.9f, _pickupLabel, CrownGold);
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool isMirrorRay = sceneName == Echo.Menus.SceneNames.SaltPans;
            Echo.UI.CrownProgressOverlay.ShowShardRecovered(isMirrorRay ? 3 : 2, isMirrorRay ? "MIRROR RAY" : "GUARD-LORD");
            Collected?.Invoke();
        }
    }
}
