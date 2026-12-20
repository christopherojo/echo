using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Shows a coloured bubble on the screen edge, pointing at any player who is outside the shared camera's view.
    /// Lives on a screen-space canvas; bubbles are placeholder UI built in code.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class OffscreenPlayerIndicators : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Camera _camera;
        [SerializeField] PartyConfig _partyConfig;

        [Tooltip("Height above the player's feet that the bubble tracks (m).")]
        [SerializeField] float _targetHeight = 1f;

        readonly List<Bubble> _bubbles = new List<Bubble>(PlayerDeviceRoster.MaxPlayers);
        RectTransform _canvasRect;
        Sprite _circle;
        Font _font;

        public bool IsShowing(int playerIndex)
        {
            return playerIndex < _bubbles.Count && _bubbles[playerIndex].Root.gameObject.activeSelf;
        }

        void Awake()
        {
            _canvasRect = (RectTransform)transform;
            _circle = CreateCircleSprite(64);
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void OnDestroy()
        {
            if (_circle != null)
            {
                Destroy(_circle.texture);
                Destroy(_circle);
            }
        }

        void LateUpdate()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            Vector2 canvasSize = _canvasRect.rect.size;
            if (canvasSize.x <= 0f || canvasSize.y <= 0f)
            {
                return;
            }

            var margin = new Vector2(_partyConfig.OffscreenBubbleMargin / canvasSize.x, _partyConfig.OffscreenBubbleMargin / canvasSize.y);
            float aspect = canvasSize.x / canvasSize.y;

            for (int i = 0; i < Mathf.Max(players.Count, _bubbles.Count); i++)
            {
                if (i >= _bubbles.Count)
                {
                    _bubbles.Add(CreateBubble());
                }

                Bubble bubble = _bubbles[i];
                bool show = false;
                if (i < players.Count && players[i] != null)
                {
                    Vector3 target = players[i].transform.position + Vector3.up * _targetHeight;
                    Vector3 viewport = _camera.WorldToViewportPoint(target);
                    if (OffscreenIndicator.TryGetEdgePosition(viewport, margin, aspect, out Vector2 edge, out float angle))
                    {
                        show = true;
                        bubble.Show(players[i], edge * canvasSize, angle, _partyConfig.OffscreenBubbleSize);
                    }
                }

                bubble.Root.gameObject.SetActive(show);
            }
        }

        Bubble CreateBubble()
        {
            var root = new GameObject("Offscreen Bubble", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = Vector2.zero;

            Image body = CreateImage("Body", root, _circle);
            body.rectTransform.anchorMin = Vector2.zero;
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;

            var pivot = new GameObject("Arrow Pivot", typeof(RectTransform)).GetComponent<RectTransform>();
            pivot.SetParent(root, false);
            Image arrow = CreateImage("Arrow", pivot, null);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            label.rectTransform.SetParent(root, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.font = _font;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.raycastTarget = false;

            root.gameObject.SetActive(false);
            return new Bubble(root, body, pivot, arrow, label);
        }

        static Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static Sprite CreateCircleSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Offscreen Bubble Circle",
            };

            float radius = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        sealed class Bubble
        {
            public readonly RectTransform Root;
            readonly Image _body;
            readonly RectTransform _arrowPivot;
            readonly Image _arrow;
            readonly Text _label;

            public Bubble(RectTransform root, Image body, RectTransform arrowPivot, Image arrow, Text label)
            {
                Root = root;
                _body = body;
                _arrowPivot = arrowPivot;
                _arrow = arrow;
                _label = label;
            }

            public void Show(PlayerController player, Vector2 canvasPosition, float angleDegrees, float size)
            {
                Root.anchoredPosition = canvasPosition;
                Root.sizeDelta = new Vector2(size, size);
                _body.color = player.Color;
                _arrow.color = player.Color;
                _arrowPivot.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
                _arrow.rectTransform.sizeDelta = new Vector2(size * 0.32f, size * 0.32f);
                _arrow.rectTransform.anchoredPosition = new Vector2(size * 0.55f, 0f);
                _label.fontSize = Mathf.RoundToInt(size * 0.38f);
                _label.text = $"P{player.PlayerIndex + 1}";
            }
        }
    }
}
