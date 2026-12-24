using System.Collections.Generic;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// One health bar per player in the top corners (player 1 left, player 2 right), in the player's colour, with a
    /// respawn countdown while dead, and their echo charges below it. Placeholder UI built in code.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerHealthBars : MonoBehaviour
    {
        static readonly Vector2 BarSize = new Vector2(360f, 28f);
        const float Margin = 32f;

        static readonly Vector2 ChargeSize = new Vector2(64f, 14f);
        const float ChargeGap = 8f;
        const float ChargeTop = -66f;

        /// <summary>How bright a charge that is still filling looks next to a ready one.</summary>
        const float FillingAlpha = 0.45f;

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
            if (GetComponent<ProgressionHud>() == null)
            {
                var hud = gameObject.AddComponent<ProgressionHud>();
                hud.Initialize(_joinManager);
            }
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
                if (life.IsDead && life.WaitingForPartner)
                {
                    bar.Fill.color = life.IsBeingRevived ? new Color(0.32f, 1f, 0.62f) : player.Color;
                    SetFraction(bar, life.IsBeingRevived ? life.ReviveProgress : 0f);
                    bar.Label.text = life.IsBeingRevived
                        ? $"P{i + 1}  reviving {Mathf.RoundToInt(life.ReviveProgress * 100f)}%"
                        : $"P{i + 1}  down — stand near";
                }
                else
                {
                    bar.Fill.color = player.Color;
                    SetFraction(bar, life.Health.Fraction);
                    bar.Label.text = life.IsDead
                        ? $"P{i + 1}  respawning in {Mathf.CeilToInt(life.RespawnTimeLeft)}"
                        : $"P{i + 1}  {Mathf.CeilToInt(life.Health.Current)}";
                }
                ShowCharges(bar, player);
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

        void ShowCharges(Bar bar, PlayerController player)
        {
            if (bar.Player != player)
            {
                bar.Player = player;
                bar.Caster = player.GetComponent<EchoCaster>();
            }

            int count = bar.Caster != null ? bar.Caster.Charges.Max : 0;
            while (bar.Charges.Count < count)
            {
                bar.Charges.Add(CreateCharge(bar, bar.Charges.Count));
            }

            for (int i = 0; i < count; i++)
            {
                float filled = bar.Caster.Charges.FillOf(i);
                Image fill = bar.Charges[i];
                Color color = player.Color;
                color.a = filled >= 1f ? 1f : FillingAlpha;
                fill.color = color;
                fill.rectTransform.anchorMin = new Vector2(bar.Left ? 0f : 1f - filled, 0f);
                fill.rectTransform.anchorMax = new Vector2(bar.Left ? filled : 1f, 1f);
                fill.enabled = filled > 0f;
            }
        }

        static Image CreateCharge(Bar bar, int index)
        {
            var root = new GameObject($"Echo Charge {index + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(bar.Root, false);
            float side = bar.Left ? 0f : 1f;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(side, 1f);
            root.anchoredPosition = new Vector2((bar.Left ? 1f : -1f) * index * (ChargeSize.x + ChargeGap), ChargeTop);
            root.sizeDelta = ChargeSize;
            Image back = CreateImage("Back", root, new Color(0f, 0f, 0f, 0.55f));
            Image fill = CreateImage("Fill", root, Color.white);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            back.raycastTarget = fill.raycastTarget = false;
            return fill;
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
            public PlayerController Player;
            public EchoCaster Caster;
            public readonly List<Image> Charges = new List<Image>();
        }
    }
}
