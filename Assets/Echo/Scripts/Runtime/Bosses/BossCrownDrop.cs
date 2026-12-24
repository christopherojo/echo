using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.Valley;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Echo.Bosses
{
    /// <summary>
    /// Glowing floating Crown Piece dropped by a defeated boss (Valley Hounds, Lantern Keeper).
    /// Stays hidden until <see cref="Reveal"/> is called on boss defeat, bobs and spins with a warm golden-violet
    /// aura, credits collection when any living player walks over it, and plays a crisp non-blocking Crown Progress
    /// animation filling the newly recovered shard slot into the crown diagram.
    /// </summary>
    public sealed class BossCrownDrop : MonoBehaviour
    {
        const float PickupRadius = 2.25f;
        const float BobSpeed = 2.6f;
        const float BobHeight = 0.24f;
        const float SpinSpeed = 78f;
        const float BannerDuration = 3.1f;

        static readonly Color CrownGold = new Color(1f, 0.86f, 0.34f, 1f);
        static readonly Color CrownBright = new Color(1f, 0.96f, 0.72f, 1f);
        static readonly Color CrownViolet = new Color(0.76f, 0.48f, 1f, 1f);
        static readonly Color SlotEmpty = new Color(0.24f, 0.21f, 0.32f, 0.88f);
        static readonly Color ScrimInk = new Color(0.04f, 0.06f, 0.12f, 0.82f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] string _pieceTitle = "CROWN PIECE RECOVERED";
        [SerializeField] string _pieceSubtitle = "Another fragment of the shattered crown returns.";
        [SerializeField, Min(1)] int _filledShards = 8;
        [SerializeField, Min(1)] int _totalShards = 9;

        Transform _visualRoot;
        Transform _ring;
        SmallLight _light;
        Material _goldMat;
        Material _auraMat;
        Mesh _haloMesh;
        Vector3 _basePos;

        bool _revealed;
        bool _collected;
        float _revealTime;

        GameObject _bannerRoot;
        CanvasGroup _bannerGroup;
        Image _newSlotImage;
        RectTransform _newSlotRect;
        float _bannerTimer = -1f;

        public bool IsRevealed => _revealed;
        public bool IsCollected => _collected;

        public event Action Collected;

        void Awake()
        {
            _basePos = transform.position;
            BuildVisual();
            SetVisualActive(false);
        }

        void OnDestroy()
        {
            DestroySafe(_bannerRoot);
            DestroySafe(_goldMat);
            DestroySafe(_auraMat);
            DestroySafe(_haloMesh);
        }

        /// <summary>Reveals the floating Crown Piece at <paramref name="worldPosition"/> with a celebratory burst.</summary>
        public void Reveal(Vector3 worldPosition)
        {
            if (_collected)
            {
                return;
            }

            _basePos = worldPosition;
            transform.position = _basePos;
            _revealed = true;
            _revealTime = 0f;
            SetVisualActive(true);

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.75f, pitchJitter: 0f, cooldown: 0.1f, worldPos: _basePos);
            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, _basePos + Vector3.up * 0.9f, Vector3.up, CrownGold, CrownViolet, 24, 5.5f, 0.18f);
            }
        }

        /// <summary>Hides and resets the drop (e.g. on boss fight reset).</summary>
        public void ResetDrop()
        {
            _revealed = false;
            _collected = false;
            _revealTime = 0f;
            SetVisualActive(false);
            HideBanner();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_bannerTimer >= 0f)
            {
                TickBanner(Time.unscaledDeltaTime);
            }

            if (!_revealed || _collected)
            {
                return;
            }

            _revealTime += Time.deltaTime;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_revealTime / 0.65f));
            float bob = Mathf.Sin(_revealTime * BobSpeed) * BobHeight;
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = new Vector3(0f, Mathf.Lerp(0.25f, 1.15f, rise) + bob, 0f);
                _visualRoot.localRotation = Quaternion.Euler(0f, _revealTime * SpinSpeed, 0f);
                float scale = Mathf.Lerp(0.2f, 1f, rise);
                _visualRoot.localScale = Vector3.one * scale;
            }

            if (_ring != null)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(_revealTime * 4.2f);
                _ring.localScale = new Vector3(1.35f * pulse, 1f, 1.35f * pulse);
                _ring.localRotation = Quaternion.Euler(0f, -_revealTime * 42f, 0f);
            }

            if (_revealTime >= 0.45f && AnyLivingPlayerNear())
            {
                Collect();
            }
        }

        bool AnyLivingPlayerNear()
        {
            if (_joinManager == null)
            {
                return false;
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - _basePos;
                if (Mathf.Abs(off.y) < 2.6f && new Vector2(off.x, off.z).magnitude <= PickupRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Collects the crown piece immediately (also callable from tests).</summary>
        public void Collect()
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            _revealed = false;
            SetVisualActive(false);

            SoundPlayer.PlayCue(lib => lib.Shard, volume: 0.98f, pitchJitter: 0f, cooldown: 0.08f, worldPos: _basePos, duckAmbience: true);
            CameraShake.Add(0.32f);

            Material debris = _debrisMaterial != null ? _debrisMaterial : ShardBurst.DefaultMaterial;
            if (debris != null)
            {
                ShardBurst.Spawn(debris, _basePos + Vector3.up * 1.1f, Vector3.up, CrownGold, CrownViolet, 36, 7.2f, 0.22f);
            }

            ShowCrownProgressBanner();
            Collected?.Invoke();
        }

        void BuildVisual()
        {
            Shader glow = Shader.Find("Echo/Glow") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (glow != null)
            {
                _goldMat = new Material(glow) { name = "BossCrownGold", hideFlags = HideFlags.DontSave };
                if (_goldMat.HasProperty("_BaseColor"))
                {
                    _goldMat.SetColor("_BaseColor", CrownGold);
                    if (_goldMat.HasProperty("_Strength")) _goldMat.SetFloat("_Strength", 2.2f);
                }
                else
                {
                    _goldMat.color = CrownGold;
                }
            }

            _auraMat = ValleyQuestPrompts.CreateMemoryHaloMaterial("BossCrownAura",
                new Color(0.76f, 0.50f, 0.16f), CrownGold, CrownBright, alpha: 0.34f);
            _haloMesh = ValleyQuestPrompts.CreateHaloRingMesh(innerRadius: 0.72f, outerRadius: 1.0f, segments: 32);

            var visualObj = new GameObject("Crown Shard Visual");
            visualObj.transform.SetParent(transform, false);
            _visualRoot = visualObj.transform;

            // Central golden crown spire + two flanking golden prongs so it reads unmistakably as a Crown Piece.
            CreateCrystal(_visualRoot, "Center Spire", Vector3.zero, new Vector3(0.36f, 0.72f, 0.36f), Quaternion.Euler(0f, 45f, 0f), _goldMat);
            CreateCrystal(_visualRoot, "Left Prong", new Vector3(-0.34f, -0.08f, 0f), new Vector3(0.22f, 0.48f, 0.22f), Quaternion.Euler(0f, 20f, 22f), _goldMat);
            CreateCrystal(_visualRoot, "Right Prong", new Vector3(0.34f, -0.08f, 0f), new Vector3(0.22f, 0.48f, 0.22f), Quaternion.Euler(0f, -20f, -22f), _goldMat);
            CreateCrystal(_visualRoot, "Crown Band", new Vector3(0f, -0.34f, 0f), new Vector3(0.76f, 0.14f, 0.32f), Quaternion.identity, _goldMat);

            // Soft translucent Echo/Memory golden halo ring on the ground.
            var ringObj = new GameObject("Pickup Halo Ring");
            ringObj.transform.SetParent(transform, false);
            ringObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ringObj.transform.localScale = new Vector3(1.35f, 1f, 1.35f);
            ringObj.AddComponent<MeshFilter>().sharedMesh = _haloMesh;
            var ringMr = ringObj.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = _auraMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = false;
            _ring = ringObj.transform;

            var lightObj = new GameObject("Crown Light");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            _light = lightObj.AddComponent<SmallLight>();
            _light.SetColor(new Color(2.5f, 1.95f, 0.75f));
        }

        static GameObject CreateCrystal(Transform parent, string label, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat, PrimitiveType kind = PrimitiveType.Cube)
        {
            GameObject obj = GameObject.CreatePrimitive(kind);
            obj.name = label;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localRotation = localRot;
            obj.transform.localScale = localScale;
            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                DestroySafe(col);
            }

            Renderer r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                if (mat != null)
                {
                    r.sharedMaterial = mat;
                }

                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            return obj;
        }

        void SetVisualActive(bool active)
        {
            if (_visualRoot != null)
            {
                _visualRoot.gameObject.SetActive(active);
            }

            if (_ring != null)
            {
                _ring.gameObject.SetActive(active);
            }

            if (_light != null)
            {
                _light.gameObject.SetActive(active);
            }
        }

        void ShowCrownProgressBanner()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            HideBanner();
            _bannerRoot = new GameObject("Crown Progress Banner");
            var canvas = _bannerRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 115;
            var scaler = _bannerRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            _bannerGroup = _bannerRoot.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;

            var card = new GameObject("Card").AddComponent<Image>();
            card.transform.SetParent(_bannerRoot.transform, false);
            card.color = ScrimInk;
            RectTransform cardRect = card.rectTransform;
            cardRect.anchorMin = new Vector2(0.5f, 0.76f);
            cardRect.anchorMax = new Vector2(0.5f, 0.76f);
            cardRect.sizeDelta = new Vector2(680f, 168f);

            AddRule(cardRect, 78f);
            AddRule(cardRect, -78f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddLabel(cardRect, font, _pieceTitle, 26, new Vector2(0f, 44f), CrownBright);
            AddLabel(cardRect, font, _pieceSubtitle, 18, new Vector2(0f, -46f), new Color(0.92f, 0.89f, 0.96f, 0.95f));

            // Crown diagram row of shard diamonds showing prior shards + the newly slotting shard!
            int total = Mathf.Max(1, _totalShards);
            int filled = Mathf.Clamp(_filledShards, 1, total);
            float spacing = 46f;
            float startX = -(total - 1) * spacing * 0.5f;
            for (int i = 0; i < total; i++)
            {
                var shardImg = new GameObject($"Shard {i + 1}").AddComponent<Image>();
                shardImg.transform.SetParent(cardRect, false);
                RectTransform rect = shardImg.rectTransform;
                rect.anchoredPosition = new Vector2(startX + i * spacing, 0f);
                rect.sizeDelta = new Vector2(22f, 22f);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);

                bool isNew = i == filled - 1;
                bool isLit = i < filled - 1;
                shardImg.color = isLit ? CrownGold : SlotEmpty;
                if (isNew)
                {
                    _newSlotImage = shardImg;
                    _newSlotRect = rect;
                }
            }

            _bannerTimer = 0f;
        }

        void TickBanner(float dt)
        {
            _bannerTimer += dt;
            if (_bannerTimer >= BannerDuration)
            {
                HideBanner();
                return;
            }

            float fadeIn = Mathf.Clamp01(_bannerTimer / 0.35f);
            float fadeOut = Mathf.Clamp01((BannerDuration - _bannerTimer) / 0.55f);
            if (_bannerGroup != null)
            {
                _bannerGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            }

            if (_newSlotImage != null && _newSlotRect != null)
            {
                float slotT = Mathf.Clamp01((_bannerTimer - 0.55f) / 0.45f);
                float eased = slotT * slotT * (3f - 2f * slotT);
                _newSlotImage.color = Color.Lerp(SlotEmpty, CrownBright, eased);
                float punch = 1f + 0.48f * Mathf.Sin(slotT * Mathf.PI);
                _newSlotRect.localScale = Vector3.one * punch;
            }
        }

        void HideBanner()
        {
            _bannerTimer = -1f;
            DestroySafe(_bannerRoot);
            _bannerRoot = null;
            _bannerGroup = null;
            _newSlotImage = null;
            _newSlotRect = null;
        }

        static void AddRule(RectTransform parent, float y)
        {
            var rule = new GameObject("Rule").AddComponent<Image>();
            rule.transform.SetParent(parent, false);
            rule.color = new Color(CrownGold.r, CrownGold.g, CrownGold.b, 0.85f);
            RectTransform rect = rule.rectTransform;
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(620f, 2f);
        }

        static void AddLabel(RectTransform parent, Font font, string content, int size, Vector2 pos, Color color)
        {
            var txt = new GameObject("Label").AddComponent<Text>();
            txt.transform.SetParent(parent, false);
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform rect = txt.rectTransform;
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(640f, 40f);
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
