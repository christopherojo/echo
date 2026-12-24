using System.Collections.Generic;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>
    /// Glowing floating Crown Piece dropped by mid-campaign bosses (Clockhorn Ram, Kiln Pangolin, Lantern Heron,
    /// Belfry Stag) on defeat, matching Mill Hare's shard pickup. Walking over it collects the piece, plays the shard
    /// chime, bursts golden-violet motes, and shows a brief non-blocking Crown Progress animation filling the newly
    /// recovered shard slot into place before fading smoothly away.
    /// </summary>
    public sealed class BossCrownDrop : MonoBehaviour
    {
        const float PickupRadius = 2.4f;
        const float FloatHeight = 1.25f;
        const float TotalCrownShards = 9f;

        static readonly Color GoldColor = new Color(1f, 0.84f, 0.34f, 1f);
        static readonly Color VioletColor = new Color(0.68f, 0.42f, 1f, 1f);

        static Material _crownMat;
        static Material _haloMat;

        IReadOnlyList<PlayerController> _players;
        string _bossName = "";
        int _shardIndex = 1;
        Vector3 _basePos;
        Transform _crystal;
        Transform _ring;
        float _age;
        float _appearDelay;
        bool _shown;
        bool _collected;

        public bool IsCollected => _collected;
        public bool IsShown => _shown && !_collected;

        public static BossCrownDrop Spawn(
            Vector3 worldPos,
            IReadOnlyList<PlayerController> players,
            string bossName,
            int shardNumber,
            float delay = 0.8f,
            Material debrisMaterial = null)
        {
            var host = new GameObject($"Crown Piece ({bossName})");
            host.transform.position = worldPos;
            var drop = host.AddComponent<BossCrownDrop>();
            drop._players = players;
            drop._bossName = bossName;
            drop._shardIndex = Mathf.Clamp(shardNumber, 1, (int)TotalCrownShards);
            drop._basePos = worldPos;
            drop._appearDelay = Mathf.Max(0f, delay);
            drop.BuildVisuals(debrisMaterial);
            return drop;
        }

        void BuildVisuals(Material debrisMaterial)
        {
            _crystal = new GameObject("Shard Crystal").transform;
            _crystal.SetParent(transform, false);
            _crystal.localPosition = Vector3.up * FloatHeight;

            // Faceted tall crown-shard prism built from two overlapping rotated cubes for crisp silhouette.
            for (int i = 0; i < 2; i++)
            {
                GameObject facet = GameObject.CreatePrimitive(PrimitiveType.Cube);
                facet.name = i == 0 ? "Core Facet" : "Outer Facet";
                Destroy(facet.GetComponent<Collider>());
                facet.transform.SetParent(_crystal, false);
                facet.transform.localRotation = Quaternion.Euler(45f, i * 45f, 45f);
                facet.transform.localScale = i == 0 ? new Vector3(0.42f, 0.78f, 0.42f) : new Vector3(0.28f, 1.05f, 0.28f);
                var r = facet.GetComponent<Renderer>();
                r.sharedMaterial = i == 0 ? CrownMaterial() : HaloMaterial();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            _ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            _ring.name = "Halo Ring";
            Destroy(_ring.GetComponent<Collider>());
            _ring.SetParent(transform, false);
            _ring.localPosition = Vector3.up * 0.14f;
            _ring.localScale = new Vector3(1.9f, 0.02f, 1.9f);
            var ringRenderer = _ring.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = HaloMaterial();
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;

            var lightHost = new GameObject("Crown Beacon Light");
            lightHost.transform.SetParent(_crystal, false);
            var point = lightHost.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = GoldColor;
            point.intensity = 2.8f;
            point.range = 6.5f;
            point.shadows = LightShadows.None;

            _crystal.gameObject.SetActive(false);
            _ring.gameObject.SetActive(false);

            if (debrisMaterial != null)
            {
                _cachedDebris = debrisMaterial;
            }
        }

        Material _cachedDebris;

        void Update()
        {
            if (_collected || GamePause.IsPaused)
            {
                return;
            }

            _age += Time.deltaTime;
            if (!_shown)
            {
                if (_age < _appearDelay)
                {
                    return;
                }

                _shown = true;
                _crystal.gameObject.SetActive(true);
                _ring.gameObject.SetActive(true);
                if (_cachedDebris != null)
                {
                    ShardBurst.Spawn(_cachedDebris, _basePos + Vector3.up * FloatHeight, Vector3.up, GoldColor, VioletColor, 20, 5.5f, 0.18f);
                }
            }

            float bob = Mathf.Sin((_age - _appearDelay) * 2.8f) * 0.22f;
            _crystal.localPosition = Vector3.up * (FloatHeight + bob);
            _crystal.localRotation = Quaternion.Euler(0f, (_age - _appearDelay) * 65f, 0f);
            float pulse = 1.75f + 0.35f * Mathf.Sin((_age - _appearDelay) * 3.5f);
            _ring.localScale = new Vector3(pulse, 0.02f, pulse);

            if (_players == null)
            {
                return;
            }

            for (int i = 0; i < _players.Count; i++)
            {
                PlayerController player = _players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 offset = player.transform.position - _basePos;
                offset.y = 0f;
                if (offset.magnitude <= PickupRadius)
                {
                    Collect(player);
                    return;
                }
            }
        }

        void Collect(PlayerController collector)
        {
            _collected = true;
            _crystal.gameObject.SetActive(false);
            _ring.gameObject.SetActive(false);
            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.95f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _basePos, duckAmbience: true);
            if (_cachedDebris != null)
            {
                ShardBurst.Spawn(_cachedDebris, collector.transform.position + Vector3.up * 1.1f, Vector3.up, GoldColor, Color.white, 28, 7f, 0.2f);
            }

            CrownProgressBanner.Show(_bossName, _shardIndex, (int)TotalCrownShards);
            Destroy(gameObject, 0.1f);
        }

        static Material CrownMaterial()
        {
            if (_crownMat != null)
            {
                return _crownMat;
            }

            Shader shader = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
            _crownMat = new Material(shader) { name = "BossCrownGold" };
            SetColor(_crownMat, GoldColor, 2.2f, 0.96f);
            return _crownMat;
        }

        static Material HaloMaterial()
        {
            if (_haloMat != null)
            {
                return _haloMat;
            }

            Shader shader = Shader.Find("Echo/Glow") ?? Shader.Find("Unlit/Color");
            _haloMat = new Material(shader) { name = "BossCrownViolet" };
            SetColor(_haloMat, VioletColor, 1.5f, 0.55f);
            return _haloMat;
        }

        static void SetColor(Material mat, Color color, float strength, float alpha)
        {
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }

            if (mat.HasProperty("_Strength"))
            {
                mat.SetFloat("_Strength", strength);
            }

            if (mat.HasProperty("_Alpha"))
            {
                mat.SetFloat("_Alpha", alpha);
            }
        }

        sealed class CrownProgressBanner : MonoBehaviour
        {
            const float ShowDuration = 3.1f;

            CanvasGroup _group;
            Image _newSlot;
            float _elapsed;

            public static void Show(string bossName, int shardNumber, int total)
            {
                var canvasGo = new GameObject("Crown Progress Toast");
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 85;
                var scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);

                var group = canvasGo.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(canvasGo.transform, false);
                var bg = panel.GetComponent<Image>();
                bg.color = new Color(0.04f, 0.03f, 0.09f, 0.88f);
                var pRect = (RectTransform)panel.transform;
                pRect.anchorMin = pRect.anchorMax = pRect.pivot = new Vector2(0.5f, 0.82f);
                pRect.sizeDelta = new Vector2(560f, 118f);

                var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(panel.transform, false);
                var title = titleGo.GetComponent<Text>();
                title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                title.text = $"CROWN PIECE RECOVERED · {bossName.ToUpperInvariant()}";
                title.fontSize = 20;
                title.fontStyle = FontStyle.Bold;
                title.color = new Color(1f, 0.90f, 0.56f, 1f);
                title.alignment = TextAnchor.MiddleCenter;
                var tRect = title.rectTransform;
                tRect.anchorMin = new Vector2(0f, 0.56f);
                tRect.anchorMax = new Vector2(1f, 0.96f);
                tRect.offsetMin = tRect.offsetMax = Vector2.zero;

                // Arc of 9 crown shard pips filling the newly recovered slot.
                Image newSlot = null;
                float spacing = 48f;
                float startX = -spacing * (total - 1) * 0.5f;
                for (int i = 0; i < total; i++)
                {
                    var pipGo = new GameObject($"Shard {i + 1}", typeof(RectTransform), typeof(Image));
                    pipGo.transform.SetParent(panel.transform, false);
                    var pip = pipGo.GetComponent<Image>();
                    bool filledBefore = i < shardNumber - 1;
                    bool isNew = i == shardNumber - 1;
                    pip.color = filledBefore ? GoldColor : new Color(0.28f, 0.24f, 0.36f, 0.72f);
                    var r = pip.rectTransform;
                    r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.3f);
                    float archY = Mathf.Cos((i - (total - 1) * 0.5f) / (total * 0.5f) * 1.15f) * 14f - 6f;
                    r.anchoredPosition = new Vector2(startX + i * spacing, archY);
                    r.sizeDelta = new Vector2(22f, 22f);
                    r.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    if (isNew)
                    {
                        newSlot = pip;
                    }
                }

                var banner = canvasGo.AddComponent<CrownProgressBanner>();
                banner._group = group;
                banner._newSlot = newSlot;
            }

            void Update()
            {
                _elapsed += Time.unscaledDeltaTime;
                if (_elapsed >= ShowDuration)
                {
                    Destroy(gameObject);
                    return;
                }

                float fadeIn = Mathf.Clamp01(_elapsed / 0.28f);
                float fadeOut = Mathf.Clamp01((ShowDuration - _elapsed) / 0.55f);
                _group.alpha = Mathf.Min(fadeIn, fadeOut);

                if (_newSlot != null)
                {
                    float fillT = Mathf.Clamp01((_elapsed - 0.35f) / 0.65f);
                    _newSlot.color = Color.Lerp(new Color(0.32f, 0.26f, 0.42f, 0.75f), GoldColor, fillT);
                    float pop = 1f + 0.48f * Mathf.Sin(fillT * Mathf.PI);
                    _newSlot.rectTransform.localScale = Vector3.one * pop;
                }
            }
        }
    }
}
