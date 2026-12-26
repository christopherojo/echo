using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The mask of a player who is outside the shared camera's view, in their colour on a blot of ink at the edge of the screen,
    /// with an arrow towards them. Lives on a screen-space canvas.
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

        public bool IsShowing(int playerIndex)
        {
            return playerIndex < _bubbles.Count && _bubbles[playerIndex].Root.gameObject.activeSelf;
        }

        void Awake()
        {
            _canvasRect = (RectTransform)transform;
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

            EchoGlyphs glyphs = EchoGlyphs.Load();
            Color night = InkUi.Night;
            night.a = 0.8f;
            Image blot = InkUi.Picture("Blot", root, glyphs.Blot, night, 0f, 0f, 0f, 0f);
            Image mask = InkUi.Picture("Mask", root, glyphs.Guard, Color.white, 0f, 0f, 0f, 0f);
            RectTransform pivot = InkUi.Child<RectTransform>("Arrow Pivot", root);
            InkUi.Place(pivot, 0f, 0f, 0f, 0f);
            Image arrow = InkUi.Picture("Arrow", pivot, glyphs.Arrow, Color.white, 0f, 0f, 0f, 0f);

            root.gameObject.SetActive(false);
            return new Bubble(root, blot, mask, pivot, arrow);
        }

        sealed class Bubble
        {
            public readonly RectTransform Root;
            readonly Image _blot;
            readonly Image _mask;
            readonly RectTransform _arrowPivot;
            readonly Image _arrow;

            public Bubble(RectTransform root, Image blot, Image mask, RectTransform arrowPivot, Image arrow)
            {
                Root = root;
                _blot = blot;
                _mask = mask;
                _arrowPivot = arrowPivot;
                _arrow = arrow;
            }

            public void Show(PlayerController player, Vector2 canvasPosition, float angleDegrees, float size)
            {
                Root.anchoredPosition = canvasPosition;
                Root.sizeDelta = new Vector2(size, size);
                _blot.rectTransform.sizeDelta = Vector2.one * (size * 1.5f);
                _mask.rectTransform.sizeDelta = Vector2.one * (size * 0.86f);
                _mask.color = Color.Lerp(player.Color, InkUi.Cream, 0.15f);
                _arrow.color = player.Color;
                _arrowPivot.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
                _arrow.rectTransform.sizeDelta = Vector2.one * (size * 0.44f);
                _arrow.rectTransform.anchoredPosition = new Vector2(size * 0.72f, 0f);
            }
        }
    }
}
