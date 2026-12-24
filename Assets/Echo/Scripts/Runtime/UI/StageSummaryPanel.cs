using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Editorial dark-ink and warm-gold end-of-stage comparison card showing each player's damage done, damage taken,
    /// enemies beaten, times down, partners helped up, and golden hares. Positioned in the upper-left band so players
    /// have an unobstructed view of the connecting road and sprinting silhouettes underneath.
    /// </summary>
    public static class StageSummaryPanel
    {
        static readonly Color32 InkBackdropColor = new Color32(0x06, 0x0E, 0x1D, 0xD8);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xE6);
        static readonly Color32 SideBorderColor = new Color32(0xBF, 0xA8, 0x82, 0x4C);
        static readonly Color32 CrestDiamondColor = new Color32(0xFF, 0xEC, 0xA2, 0xE8);
        static readonly Color32 DividerColor = new Color32(0xDE, 0xB7, 0x78, 0x5C);
        static readonly Color RowTint = new Color(1f, 0.96f, 0.86f, 0.055f);
        static readonly Color32 HeaderColor = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 LabelColor = new Color32(0xF0, 0xE6, 0xD4, 0xF4);
        static readonly Color32 ValueColor = new Color32(0xD8, 0xD6, 0xDF, 0xEE);
        static readonly Color32 LeaderColor = new Color32(0xFF, 0xDA, 0x97, 0xFF);
        static readonly Color32 OutlineColor = new Color32(0x03, 0x06, 0x0E, 0xEB);

        public static RectTransform Build(Transform parent, StageStatsSnapshot snapshot)
        {
            if (parent == null || snapshot == null || snapshot.Players.Length == 0)
            {
                return null;
            }

            bool two = snapshot.TwoPlayers;
            float width = two ? 650f : 472f;
            const float height = 342f;

            var root = new GameObject("Stage Summary", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            Image bg = root.GetComponent<Image>();
            bg.color = InkBackdropColor;
            bg.raycastTarget = false;

            var rect = (RectTransform)root.transform;
            // Upper-left band: leaves the entire connecting road and bottom title/ready bar unobstructed.
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(56f, -40f);
            rect.sizeDelta = new Vector2(width, height);

            // Warm-gold top & bottom hairlines + subtle vertical frame rules + corner diamond crests.
            AddRule(root.transform, "Gold Border Top", GoldHairlineColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(root.transform, "Gold Border Bottom", GoldHairlineColor, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            AddRule(root.transform, "Border Left", SideBorderColor, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1f, 0f));
            AddRule(root.transform, "Border Right", SideBorderColor, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(1f, 0f));

            AddCrest(root.transform, "Crest Top Left", new Vector2(0f, 1f), new Vector2(14f, -14f));
            AddCrest(root.transform, "Crest Top Right", new Vector2(1f, 1f), new Vector2(-14f, -14f));

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddText(root.transform, font, "STAGE TALLY", 24, FontStyle.Bold, HeaderColor, TextAnchor.MiddleLeft, 0.06f, 0.58f, 294f, 38f);
            AddRule(root.transform, "Header Rule", DividerColor, new Vector2(0.05f, 0f), new Vector2(0.95f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(0f, 1f));

            // Column headers.
            if (two)
            {
                AddText(root.transform, font, "Player 1", 21, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.52f, 0.75f, 254f, 30f);
                AddText(root.transform, font, "Player 2", 21, FontStyle.Bold, snapshot.Players[1].Color, TextAnchor.MiddleCenter, 0.75f, 0.96f, 254f, 30f);
            }
            else
            {
                AddText(root.transform, font, "Player 1", 21, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.64f, 0.94f, 254f, 30f);
            }

            AddRow(root.transform, font, 0, "Damage done", snapshot, s => s.DamageDone, lowerIsBetter: false);
            AddRow(root.transform, font, 1, "Damage taken", snapshot, s => s.DamageTaken, lowerIsBetter: true);
            AddRow(root.transform, font, 2, "Enemies beaten", snapshot, s => s.EnemiesBeaten, lowerIsBetter: false);
            AddRow(root.transform, font, 3, "Times down", snapshot, s => s.TimesDown, lowerIsBetter: true);
            AddRow(root.transform, font, 4, "Partners helped up", snapshot, s => s.PartnersHelpedUp, lowerIsBetter: false);
            AddRow(root.transform, font, 5, "Golden hares", snapshot, s => s.GoldenHares, lowerIsBetter: false);

            return rect;
        }

        static void AddRow(Transform parent, Font font, int index, string title, StageStatsSnapshot snapshot,
            System.Func<PlayerStageStats, int> selector, bool lowerIsBetter)
        {
            float y = 212f - index * 38f;
            if (index % 2 == 0)
            {
                var band = new GameObject("Band_" + index, typeof(RectTransform), typeof(Image));
                band.transform.SetParent(parent, false);
                Image img = band.GetComponent<Image>();
                img.color = RowTint;
                img.raycastTarget = false;
                var br = (RectTransform)band.transform;
                br.anchorMin = new Vector2(0.03f, 0f);
                br.anchorMax = new Vector2(0.97f, 0f);
                br.pivot = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2(0f, y);
                br.sizeDelta = new Vector2(0f, 34f);
            }

            bool two = snapshot.TwoPlayers;
            int leader = snapshot.Leader(selector, lowerIsBetter);
            AddText(parent, font, title, 20, FontStyle.Normal, LabelColor, TextAnchor.MiddleLeft, 0.06f, two ? 0.52f : 0.64f, y, 34f);

            int p1 = selector(snapshot.Players[0]);
            AddText(parent, font, p1.ToString(), 22, leader == 0 ? FontStyle.Bold : FontStyle.Normal,
                leader == 0 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, two ? 0.52f : 0.64f, two ? 0.75f : 0.94f, y, 34f);

            if (two)
            {
                int p2 = selector(snapshot.Players[1]);
                AddText(parent, font, p2.ToString(), 22, leader == 1 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 1 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, 0.75f, 0.96f, y, 34f);
            }
        }

        static void AddRule(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;
        }

        static void AddCrest(Transform parent, string name, Vector2 anchor, Vector2 offset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = CrestDiamondColor;
            img.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(6f, 6f);
            rect.localEulerAngles = new Vector3(0f, 0f, 45f);
        }

        static void AddText(Transform parent, Font font, string text, int size, FontStyle style, Color color,
            TextAnchor align, float xMin, float xMax, float y, float height)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = new Vector2(1.25f, -1.25f);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(0f, height);
        }
    }
}
