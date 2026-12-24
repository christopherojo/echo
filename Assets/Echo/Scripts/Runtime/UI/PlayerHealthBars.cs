using System.Collections.Generic;
using Echo.Combat;
using Echo.Echoes;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;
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

        const float FlaskPipSize = 12f;
        const float FlaskPipSpacing = 22f;
        static readonly Color P1FlaskColor = new Color(1f, 0.80f, 0.36f, 0.96f);
        static readonly Color P2FlaskColor = new Color(0.42f, 0.94f, 0.96f, 0.96f);
        static readonly Color EmptyFlaskBorder = new Color(1f, 0.95f, 0.84f, 0.36f);
        static readonly Color EmptyFlaskFill = new Color(0.03f, 0.06f, 0.11f, 0.28f);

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
                ShowFlasks(bar, player, i);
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

        void ShowFlasks(Bar bar, PlayerController player, int playerIndex)
        {
            EchoFlaskState flask = player.Flask;
            if (flask == null)
            {
                if (bar.FlaskRow != null)
                {
                    bar.FlaskRow.gameObject.SetActive(false);
                }

                return;
            }

            if (bar.FlaskRow == null)
            {
                CreateFlaskRow(bar);
            }

            bar.FlaskRow.gameObject.SetActive(true);
            while (bar.FlaskPips.Count < flask.MaxCharges)
            {
                bar.FlaskPips.Add(CreateFlaskPip(bar, bar.FlaskPips.Count));
            }

            Color fullColor = playerIndex % 2 == 0 ? P1FlaskColor : P2FlaskColor;
            float pulse = player.IsDrinkingFlask ? (0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 16f)) : 1f;
            for (int i = 0; i < bar.FlaskPips.Count; i++)
            {
                bool show = i < flask.MaxCharges;
                FlaskPip pip = bar.FlaskPips[i];
                pip.Root.gameObject.SetActive(show);
                if (!show)
                {
                    continue;
                }

                bool filled = i < flask.Charges;
                pip.Fill.color = filled ? new Color(fullColor.r * pulse, fullColor.g * pulse, fullColor.b * pulse, fullColor.a) : EmptyFlaskFill;
                pip.Border.color = filled ? new Color(1f, 0.96f, 0.86f, 0.85f) : EmptyFlaskBorder;
            }

            bool showHint = !player.IsDead && player.Life.Health.Fraction < 0.999f && flask.Charges > 0;
            bar.FlaskHint.gameObject.SetActive(showHint);
            if (showHint)
            {
                bool gamepadOnly = UsesGamepadOnly(player.InputSource);
                bar.FlaskHint.text = gamepadOnly ? "Hold [LB]" : "Hold [Q]";
                float hintAlpha = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 4f);
                bar.FlaskHint.color = new Color(fullColor.r, fullColor.g, fullColor.b, hintAlpha);
            }
        }

        void CreateFlaskRow(Bar bar)
        {
            var row = new GameObject("Echo Flask Pips", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(bar.Root, false);
            float side = bar.Left ? 1f : 0f;
            row.anchorMin = row.anchorMax = new Vector2(side, 0.5f);
            row.pivot = new Vector2(bar.Left ? 0f : 1f, 0.5f);
            row.anchoredPosition = new Vector2(bar.Left ? 18f : -18f, 0f);
            row.sizeDelta = new Vector2(FlaskPipSpacing * 5f, 28f);

            var hint = new GameObject("Hint", typeof(RectTransform)).AddComponent<Text>();
            hint.rectTransform.SetParent(row, false);
            hint.rectTransform.anchorMin = new Vector2(bar.Left ? 0f : 1f, 0f);
            hint.rectTransform.anchorMax = new Vector2(bar.Left ? 0f : 1f, 0f);
            hint.rectTransform.pivot = new Vector2(bar.Left ? 0f : 1f, 1f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            hint.rectTransform.sizeDelta = new Vector2(104f, 20f);
            hint.font = _font;
            hint.fontSize = 15;
            hint.fontStyle = FontStyle.Bold;
            hint.alignment = bar.Left ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
            hint.raycastTarget = false;
            hint.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            hint.gameObject.SetActive(false);

            bar.FlaskRow = row;
            bar.FlaskHint = hint;
        }

        static FlaskPip CreateFlaskPip(Bar bar, int index)
        {
            var root = new GameObject($"Flask {index + 1}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(bar.FlaskRow, false);
            float side = bar.Left ? 0f : 1f;
            root.anchorMin = root.anchorMax = new Vector2(side, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            float x = (bar.Left ? 1f : -1f) * (index * FlaskPipSpacing + 10f);
            root.anchoredPosition = new Vector2(x, 0f);
            root.sizeDelta = new Vector2(FlaskPipSize + 3f, FlaskPipSize + 3f);
            root.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image border = CreateImage("Border", root, EmptyFlaskBorder);
            Image fill = CreateImage("Fill", root, EmptyFlaskFill);
            fill.rectTransform.offsetMin = new Vector2(1.8f, 1.8f);
            fill.rectTransform.offsetMax = new Vector2(-1.8f, -1.8f);
            border.raycastTarget = fill.raycastTarget = false;

            return new FlaskPip { Root = root, Border = border, Fill = fill };
        }

        static bool UsesGamepadOnly(PlayerInputSource input)
        {
            if (input == null)
            {
                return false;
            }

            bool hasGamepad = false;
            bool hasKeyboard = false;
            IReadOnlyList<InputDevice> devices = input.Devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Gamepad) hasGamepad = true;
                else if (devices[i] is Keyboard) hasKeyboard = true;
            }

            return hasGamepad && !hasKeyboard;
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
            public RectTransform FlaskRow;
            public Text FlaskHint;
            public readonly List<FlaskPip> FlaskPips = new List<FlaskPip>();
        }

        sealed class FlaskPip
        {
            public RectTransform Root;
            public Image Border;
            public Image Fill;
        }
    }
}
