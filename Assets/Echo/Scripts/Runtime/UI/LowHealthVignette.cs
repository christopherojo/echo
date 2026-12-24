using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Thin, translucent crimson-violet edge vignette that softly pulses whenever any living player drops below 30% HP.
    /// Zero text, zero center obstruction, capped at alpha 0.24, and immediately clears when healed or paused.
    /// Attached automatically by <see cref="SceneFadeIn"/> so no scene rebuild is required.
    /// </summary>
    public sealed class LowHealthVignette : MonoBehaviour
    {
        public const float LowHealthThreshold = 0.30f;
        public const float MaxAlpha = 0.24f;
        const float ClearInnerEdge = 0.64f;
        const float FadeOutRate = 4f;
        const float FadeInRate = 2.4f;
        const int TextureSize = 256;

        static readonly Color VignetteColor = new Color(0.545f, 0.102f, 0.290f, 1f);

        [SerializeField] PlayerJoinManager _joinManager;

        readonly LowHealthHeartbeatLogic _heartbeat = new LowHealthHeartbeatLogic();
        SoundHandle _heartbeatHandle;
        Image _overlay;
        Texture2D _texture;
        Sprite _sprite;
        float _currentAlpha;
        bool _lookedUpManager;

        public float CurrentAlpha => _currentAlpha;
        public LowHealthHeartbeatLogic Heartbeat => _heartbeat;

        /// <summary>Ensures a single <see cref="LowHealthVignette"/> exists on <paramref name="hudRoot"/>.</summary>
        public static LowHealthVignette Attach(Transform hudRoot, PlayerJoinManager joinManager = null)
        {
            LowHealthVignette existing = hudRoot.GetComponent<LowHealthVignette>();
            if (existing == null)
            {
                existing = hudRoot.gameObject.AddComponent<LowHealthVignette>();
            }

            if (joinManager != null)
            {
                existing._joinManager = joinManager;
                existing._lookedUpManager = true;
            }

            return existing;
        }

        /// <summary>Target vignette alpha for the lowest living player HP fraction.</summary>
        public static float ComputeTargetAlpha(float minLivingFraction, bool paused, float time)
        {
            if (paused || minLivingFraction < 0f || minLivingFraction >= LowHealthThreshold)
            {
                return 0f;
            }

            float severity = Mathf.Clamp01((LowHealthThreshold - minLivingFraction) / LowHealthThreshold);
            float frequency = Mathf.Lerp(2.4f, 4.4f, severity);
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * frequency);
            float peak = Mathf.Lerp(0.11f, MaxAlpha, severity);
            float floor = peak * 0.45f;
            return Mathf.Clamp(Mathf.Lerp(floor, peak, pulse), 0f, MaxAlpha);
        }

        void Awake()
        {
            _texture = CreateVignetteTexture(TextureSize);
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f);

            _overlay = new GameObject("Low Health Vignette", typeof(RectTransform)).AddComponent<Image>();
            RectTransform rect = _overlay.rectTransform;
            rect.SetParent(transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _overlay.sprite = _sprite;
            _overlay.color = new Color(VignetteColor.r, VignetteColor.g, VignetteColor.b, 0f);
            _overlay.raycastTarget = false;
            _overlay.enabled = false;
        }

        void OnDisable()
        {
            StopHeartbeat();
        }

        void OnDestroy()
        {
            StopHeartbeat();

            if (_sprite != null)
            {
                Destroy(_sprite);
            }

            if (_texture != null)
            {
                Destroy(_texture);
            }
        }

        void LateUpdate()
        {
            if (_overlay == null)
            {
                return;
            }

            if (GamePause.IsPaused)
            {
                SetAlpha(0f);
                StopHeartbeat();
                return;
            }

            if (_joinManager == null && !_lookedUpManager)
            {
                _joinManager = FindFirstObjectByType<PlayerJoinManager>();
                _lookedUpManager = true;
            }

            float minFraction = LowestLivingFraction(_joinManager != null ? _joinManager.Players : null);
            float target = ComputeTargetAlpha(minFraction, paused: false, Time.unscaledTime);
            if (target <= 0f)
            {
                SetAlpha(Mathf.MoveTowards(_currentAlpha, 0f, FadeOutRate * Time.unscaledDeltaTime));
            }
            else
            {
                SetAlpha(Mathf.MoveTowards(_currentAlpha, target, FadeInRate * Time.unscaledDeltaTime));
            }

            if (_heartbeat.Tick(Time.unscaledDeltaTime, minFraction, paused: false, out float beatVolume, out bool shouldStop))
            {
                _heartbeatHandle = SoundPlayer.PlayCue(
                    library => library.SfxHeartbeat,
                    volume: beatVolume,
                    pitchJitter: 0.02f,
                    cooldown: 0.4f);
            }
            else if (shouldStop)
            {
                StopHeartbeat();
            }
        }

        void StopHeartbeat()
        {
            _heartbeat.Reset();
            if (_heartbeatHandle.IsPlaying)
            {
                _heartbeatHandle.Stop();
            }

            _heartbeatHandle = default;
        }

        void SetAlpha(float alpha)
        {
            _currentAlpha = Mathf.Clamp(alpha, 0f, MaxAlpha);
            _overlay.color = new Color(VignetteColor.r, VignetteColor.g, VignetteColor.b, _currentAlpha);
            _overlay.enabled = _currentAlpha > 0.001f;
        }

        static float LowestLivingFraction(IReadOnlyList<PlayerController> players)
        {
            if (players == null || players.Count == 0)
            {
                return -1f;
            }

            float minFraction = 2f;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.Life == null || player.Life.IsDead)
                {
                    continue;
                }

                float fraction = player.Life.Health.Fraction;
                if (fraction < minFraction)
                {
                    minFraction = fraction;
                }
            }

            return minFraction <= 1f ? minFraction : -1f;
        }

        static Texture2D CreateVignetteTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Low Health Vignette",
            };

            var pixels = new Color32[size * size];
            float inv = 2f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float ny = y * inv - 1f;
                float ay = Mathf.Abs(ny);
                for (int x = 0; x < size; x++)
                {
                    float nx = x * inv - 1f;
                    float ax = Mathf.Abs(nx);
                    float boxEdge = Mathf.Max(ax, ay);
                    float radial = Mathf.Min(1f, Mathf.Sqrt(ax * ax + ay * ay));
                    float distance = Mathf.Lerp(boxEdge, radial, 0.45f);
                    float t = Mathf.Clamp01((distance - ClearInnerEdge) / (1f - ClearInnerEdge));
                    float alpha = t * t;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
