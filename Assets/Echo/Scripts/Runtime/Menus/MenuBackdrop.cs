using System.Collections.Generic;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Full-screen painted menu backdrop with gentle unscaled breathing motion, drifting pear-blossom / echo motes
    /// matching the menu studies in docs/gameplay/menus/, and optional live per-stage crossfade previews on the Levels panel.
    /// </summary>
    public sealed class MenuBackdrop : MonoBehaviour
    {
        const int MoteCount = 18;
        const float CrossfadeDuration = 0.35f;
        const float BaseScale = 1.032f;
        const float ScalePulse = 0.012f;
        const float DriftX = 9f;
        const float DriftY = 5f;

        readonly Dictionary<string, Texture2D> _textureCache = new Dictionary<string, Texture2D>();

        RectTransform _motionRect;
        RawImage _baseImage;
        AspectRatioFitter _baseFitter;
        RawImage _fadeImage;
        AspectRatioFitter _fadeFitter;

        string _defaultKey;
        string _activeKey;
        string _lastSelectedName;
        bool _enableStagePreviews;
        bool _crossfading;
        float _crossfadeElapsed;

        RectTransform[] _motes;
        Vector2[] _moteStarts;
        Vector2[] _moteVel;
        float[] _motePhase;
        Image[] _moteImages;

        /// <summary>
        /// Maps a Levels panel button label to its <c>Resources/Menus/</c> preview painting path, or null for the default
        /// Levels backdrop (e.g. Back or unrecognized entries).
        /// </summary>
        public static string StagePreviewKeyForLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return null;
            }

            switch (label)
            {
                case "Awakening":
                    return "Stages/Awakening";
                case "War Front and Saltcoast":
                    return "Stages/WarFront";
                case "The Salt Pans":
                    return "Stages/SaltPans";
                case "Highmarch's Road":
                    return "Stages/Highmarch";
                case "The Buried Pass":
                case "Buried Pass":
                    return "Stages/BuriedPass";
                case "Ashforge":
                    return "Stages/Ashforge";
                case "Fenlight":
                    return "Stages/Fenlight";
                case "The Tangled Mile":
                    return "Stages/TangledMile";
                case "The Muster Ground":
                    return "Stages/MusterGround";
                case "The Last Span":
                    return "Stages/LastSpan";
                case "The Fen Ferry":
                    return "Stages/FenFerry";
                case "Greenwood":
                    return "Stages/Greenwood";
                case "The Lost Valley":
                    return "Stages/LostValley";
                case "The Old Capital":
                    return "Stages/OldCapital";
                case "Combat Arena":
                    return "Stages/CombatArena";
                case "Training Ground":
                    return "Stages/TrainingGround";
                default:
                    return null;
            }
        }

        public static MenuBackdrop Attach(Transform parent, string resourceName, string objectName = "Menu Backdrop", bool enableStagePreviews = false)
        {
            if (resourceName == TitlePicture.Usual)
            {
                resourceName = TitlePicture.Now;
            }

            Texture2D art = Resources.Load<Texture2D>($"Menus/{resourceName}");
            if (art == null)
            {
                return null;
            }

            bool useStagePreviews = enableStagePreviews || resourceName == LevelsPanel.Name;

            var root = new GameObject(objectName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.SetAsFirstSibling();
            var rootRect = (RectTransform)root.transform;
            MenuUi.Stretch(rootRect, 0f);

            var mask = root.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;

            // Keep breathing scale and drift on a dedicated wrapper so AspectRatioFitter never fights anchoredPosition.
            var motionGo = new GameObject("Artwork Motion", typeof(RectTransform));
            motionGo.transform.SetParent(root.transform, false);
            var motionRect = (RectTransform)motionGo.transform;
            MenuUi.Stretch(motionRect, 0f);
            motionRect.localScale = new Vector3(BaseScale, BaseScale, 1f);

            CreateArtworkLayer(motionRect, "Artwork", art, out RawImage baseImage, out AspectRatioFitter baseFitter);
            CreateArtworkLayer(motionRect, "Artwork Fade", art, out RawImage fadeImage, out AspectRatioFitter fadeFitter);
            fadeImage.color = new Color(1f, 1f, 1f, 0f);
            fadeImage.enabled = false;

            // Soft center readability band matching the calm navy center of the paintings.
            var band = new GameObject("Center Scrim", typeof(RectTransform)).AddComponent<Image>();
            band.transform.SetParent(root.transform, false);
            band.color = new Color(0.024f, 0.059f, 0.106f, useStagePreviews ? 0.34f : 0.22f);
            band.raycastTarget = false;
            MenuUi.Stretch(band.rectTransform, 0f);

            var backdrop = root.AddComponent<MenuBackdrop>();
            backdrop._motionRect = motionRect;
            backdrop._baseImage = baseImage;
            backdrop._baseFitter = baseFitter;
            backdrop._fadeImage = fadeImage;
            backdrop._fadeFitter = fadeFitter;
            backdrop._defaultKey = resourceName;
            backdrop._activeKey = resourceName;
            backdrop._enableStagePreviews = useStagePreviews;
            backdrop._textureCache[resourceName] = art;
            backdrop.BuildMotes(root.transform);
            return backdrop;
        }

        static void CreateArtworkLayer(Transform parent, string name, Texture2D texture, out RawImage raw, out AspectRatioFitter fitter)
        {
            var artGo = new GameObject(name, typeof(RectTransform));
            artGo.transform.SetParent(parent, false);
            var artRect = (RectTransform)artGo.transform;
            MenuUi.Stretch(artRect, 0f);
            raw = artGo.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = Color.white;
            raw.raycastTarget = false;
            fitter = artGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)texture.width / Mathf.Max(1, texture.height);
        }

        void OnEnable()
        {
            _lastSelectedName = null;
        }

        void BuildMotes(Transform parent)
        {
            _motes = new RectTransform[MoteCount];
            _moteStarts = new Vector2[MoteCount];
            _moteVel = new Vector2[MoteCount];
            _motePhase = new float[MoteCount];
            _moteImages = new Image[MoteCount];

            EchoGlyphs glyphs = EchoGlyphs.Load();
            Color petal = new Color(1f, 0.88f, 0.86f, 0.45f);
            Color echo = new Color(0.47f, 0.93f, 0.98f, 0.42f);

            for (int i = 0; i < MoteCount; i++)
            {
                bool rightSide = i >= MoteCount / 2;
                float u = (i * 0.371f) % 1f;
                float v = ((i * 0.619f) + 0.17f) % 1f;
                float size = 13f + (i % 4) * 5f;

                var go = new GameObject($"Mote {i}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.Euler(0f, 0f, i * 67f);

                var img = go.AddComponent<Image>();
                img.sprite = rightSide ? glyphs.Diamond : glyphs.Petal;
                img.enabled = img.sprite != null;
                img.color = rightSide ? echo : petal;
                img.raycastTarget = false;

                float x = rightSide ? Mathf.Lerp(260f, 920f, u) : Mathf.Lerp(-920f, -260f, u);
                float y = Mathf.Lerp(-500f, 500f, v);
                _motes[i] = rect;
                _moteStarts[i] = new Vector2(x, y);
                _moteVel[i] = rightSide ? new Vector2(-10f - (i % 3) * 4f, 16f + (i % 4) * 5f) : new Vector2(14f + (i % 3) * 5f, -14f - (i % 4) * 4f);
                _motePhase[i] = i * 1.13f;
                _moteImages[i] = img;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            if (_motionRect != null)
            {
                float scale = BaseScale + ScalePulse * Mathf.Sin(t * 0.28f);
                _motionRect.localScale = new Vector3(scale, scale, 1f);
                _motionRect.anchoredPosition = new Vector2(Mathf.Sin(t * 0.19f) * DriftX, Mathf.Cos(t * 0.15f) * DriftY);
            }

            if (_enableStagePreviews)
            {
                UpdateStagePreview(dt);
            }

            if (_motes == null)
            {
                return;
            }

            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null)
                {
                    continue;
                }

                float phase = _motePhase[i];
                Vector2 pos = _moteStarts[i] + _moteVel[i] * ((t + phase * 3f) % 18f);
                pos.x += Mathf.Sin(t * 0.9f + phase) * 18f;
                if (pos.y > 540f) pos.y -= 1080f;
                if (pos.y < -540f) pos.y += 1080f;
                _motes[i].anchoredPosition = pos;
                _motes[i].localRotation = Quaternion.Euler(0f, 0f, i * 67f + t * (i % 2 == 0 ? 14f : -11f));

                Color c = _moteImages[i].color;
                c.a = 0.18f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f + phase));
                _moteImages[i].color = c;
            }
        }

        void UpdateStagePreview(float dt)
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            // A stage in the dark doesn't show its picture either.
            bool lit = selected != null && selected.activeInHierarchy && (!selected.TryGetComponent(out Selectable item) || item.interactable);
            // By what is written on it: a journey's row says where it stands.
            Text written = lit ? selected.GetComponentInChildren<Text>() : null;
            string selectedName = written != null ? written.text : null;
            if (selectedName != _lastSelectedName)
            {
                _lastSelectedName = selectedName;
                string targetKey = StagePreviewKeyForLabel(selectedName) ?? _defaultKey;
                if (targetKey != _activeKey)
                {
                    BeginCrossfade(targetKey);
                }
            }

            if (!_crossfading || _fadeImage == null)
            {
                return;
            }

            _crossfadeElapsed += dt;
            float progress = Mathf.Clamp01(_crossfadeElapsed / CrossfadeDuration);
            float eased = progress * progress * (3f - 2f * progress);
            _fadeImage.color = new Color(1f, 1f, 1f, eased);

            if (progress >= 1f)
            {
                ApplyTexture(_baseImage, _baseFitter, _fadeImage.texture);
                _fadeImage.color = new Color(1f, 1f, 1f, 0f);
                _fadeImage.enabled = false;
                _crossfading = false;
            }
        }

        void BeginCrossfade(string resourceKey)
        {
            Texture2D next = LoadCached(resourceKey);
            if (next == null)
            {
                return;
            }

            // If interrupting an active fade that is mostly done, commit it to base so rapid scrolling stays smooth.
            if (_crossfading && _fadeImage.color.a >= 0.5f && _fadeImage.texture != null)
            {
                ApplyTexture(_baseImage, _baseFitter, _fadeImage.texture);
            }

            _activeKey = resourceKey;
            ApplyTexture(_fadeImage, _fadeFitter, next);
            _fadeImage.color = new Color(1f, 1f, 1f, 0f);
            _fadeImage.enabled = true;
            _crossfadeElapsed = 0f;
            _crossfading = true;
        }

        Texture2D LoadCached(string resourceKey)
        {
            if (_textureCache.TryGetValue(resourceKey, out Texture2D cached))
            {
                return cached;
            }

            Texture2D loaded = Resources.Load<Texture2D>($"Menus/{resourceKey}");
            _textureCache[resourceKey] = loaded;
            return loaded;
        }

        static void ApplyTexture(RawImage raw, AspectRatioFitter fitter, Texture texture)
        {
            if (raw == null || texture == null)
            {
                return;
            }

            raw.texture = texture;
            if (fitter != null)
            {
                fitter.aspectRatio = (float)texture.width / Mathf.Max(1, texture.height);
            }
        }
    }
}
