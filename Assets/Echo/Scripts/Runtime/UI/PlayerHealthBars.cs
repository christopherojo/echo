using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// One health bar per player in the top corners (player 1 left, player 2 right), in the player's colour, with a
    /// respawn countdown while dead. Placeholder UI built in code.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerHealthBars : MonoBehaviour
    {
        static readonly Vector2 BarSize = new Vector2(360f, 28f);
        const float Margin = 32f;

        [SerializeField] PlayerJoinManager _joinManager;

        readonly List<Bar> _bars = new List<Bar>(PlayerDeviceRoster.MaxPlayers);
        Font _font;

        /// <summary>Fill fraction shown for a player (for tests); -1 if there is no bar.</summary>
        public float ShownFraction(int playerIndex)
        {
            return playerIndex < _bars.Count && _bars[playerIndex].Root.gameObject.activeSelf ? _bars[playerIndex].Fraction : -1f;
        }

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void LateUpdate()
        {
            IReadOnlyList<PlayerController> players = _joinManager != null ? _joinManager.Players : null;
            int count = players?.Count ?? 0;
            while (_bars.Count < count)
            {
                _bars.Add(CreateBar(_bars.Count));
            }

            for (int i = 0; i < _bars.Count; i++)
            {
                Bar bar = _bars[i];
                bool show = i < count && players[i] != null;
                bar.Root.gameObject.SetActive(show);
                if (!show)
                {
                    continue;
                }

                PlayerController player = players[i];
                PlayerLife life = player.Life;
                bar.Fill.color = player.Color;
                SetFraction(bar, life.Health.Fraction);
                bar.Label.text = life.IsDead
                    ? $"P{i + 1}  respawning in {Mathf.CeilToInt(life.RespawnTimeLeft)}"
                    : $"P{i + 1}  {Mathf.CeilToInt(life.Health.Current)}";
            }
        }

        Bar CreateBar(int index)
        {
            bool left = index % 2 == 0;
            var root = new GameObject($"Health Bar P{index + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(left ? 0f : 1f, 1f);
            root.anchoredPosition = new Vector2(left ? Margin : -Margin, -Margin);
            root.sizeDelta = BarSize;

            Image back = CreateImage("Back", root, new Color(0f, 0f, 0f, 0.55f));
            Image fill = CreateImage("Fill", root, Color.white);
            fill.rectTransform.offsetMin = new Vector2(3f, 3f);
            fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            back.raycastTarget = fill.raycastTarget = false;

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            label.rectTransform.SetParent(root, false);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(1f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.sizeDelta = new Vector2(0f, 30f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            label.font = _font;
            label.fontSize = 22;
            label.fontStyle = FontStyle.Bold;
            label.alignment = left ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
            label.color = Color.white;
            label.raycastTarget = false;
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            return new Bar { Root = root, Fill = fill, Label = label, Left = left };
        }

        static void SetFraction(Bar bar, float fraction)
        {
            // Shrinks toward the screen edge the bar is anchored to.
            bar.Fraction = Mathf.Clamp01(fraction);
            RectTransform rect = bar.Fill.rectTransform;
            rect.anchorMin = new Vector2(bar.Left ? 0f : 1f - bar.Fraction, 0f);
            rect.anchorMax = new Vector2(bar.Left ? bar.Fraction : 1f, 1f);
        }

        static Image CreateImage(string name, RectTransform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.color = color;
            return image;
        }

        sealed class Bar
        {
            public RectTransform Root;
            public Image Fill;
            public Text Label;
            public bool Left;
            public float Fraction = 1f;
        }
    }
}
