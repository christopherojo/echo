using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Builds a side-by-side end-of-stage comparison panel showing each player's damage done, damage taken, enemies
    /// beaten, times down, partners helped up, and a slot for golden hares. Non-blocking so it sits cleanly on the
    /// transition card or over an end-of-build exit.
    /// </summary>
    public static class StageSummaryPanel
    {
        static readonly Color BackdropColor = new Color(0.08f, 0.06f, 0.11f, 0.84f);
        static readonly Color RowTint = new Color(1f, 1f, 1f, 0.06f);
        static readonly Color LabelColor = new Color(0.95f, 0.92f, 0.86f);
        static readonly Color ValueColor = new Color(0.84f, 0.82f, 0.86f);
        static readonly Color LeaderColor = new Color(1f, 0.9f, 0.45f);

        public static RectTransform Build(Transform parent, StageStatsSnapshot snapshot)
        {
            if (parent == null || snapshot == null || snapshot.Players.Length == 0)
            {
                return null;
            }

            bool two = snapshot.TwoPlayers;
            var root = new GameObject("Stage Summary", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            Image bg = root.GetComponent<Image>();
            bg.color = BackdropColor;
            bg.raycastTarget = false;

            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.56f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(two ? 760f : 520f, 386f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddText(root.transform, font, "Stage Tally", 30, FontStyle.Bold, LabelColor, TextAnchor.MiddleCenter, 0f, 1f, 336f, 44f);

            // Column headers.
            if (two)
            {
                AddText(root.transform, font, "Player 1", 24, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.50f, 0.74f, 294f, 34f);
                AddText(root.transform, font, "Player 2", 24, FontStyle.Bold, snapshot.Players[1].Color, TextAnchor.MiddleCenter, 0.74f, 0.98f, 294f, 34f);
            }
            else
            {
                AddText(root.transform, font, "Player 1", 24, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.62f, 0.96f, 294f, 34f);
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
            float y = 246f - index * 44f;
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
                br.sizeDelta = new Vector2(0f, 38f);
            }

            bool two = snapshot.TwoPlayers;
            int leader = snapshot.Leader(selector, lowerIsBetter);
            AddText(parent, font, title, 23, FontStyle.Normal, LabelColor, TextAnchor.MiddleLeft, 0.06f, two ? 0.50f : 0.62f, y, 38f);

            int p1 = selector(snapshot.Players[0]);
            AddText(parent, font, p1.ToString(), 24, leader == 0 ? FontStyle.Bold : FontStyle.Normal,
                leader == 0 ? LeaderColor : ValueColor, TextAnchor.MiddleCenter, two ? 0.50f : 0.62f, two ? 0.74f : 0.96f, y, 38f);

            if (two)
            {
                int p2 = selector(snapshot.Players[1]);
                AddText(parent, font, p2.ToString(), 24, leader == 1 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 1 ? LeaderColor : ValueColor, TextAnchor.MiddleCenter, 0.74f, 0.98f, y, 38f);
            }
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
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(0f, height);
        }
    }
}
