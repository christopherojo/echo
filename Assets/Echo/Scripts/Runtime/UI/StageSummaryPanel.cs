using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// Editorial dark-ink and warm-gold stage tally card showing each player's damage done, damage taken,
    /// enemies beaten, times down, partners helped up, and accurate per-stage collectibles (<c>X / Total</c> or
    /// <c>None</c> when the stage has no collectibles). In 2P co-op, clearly crowns the overall WINNER / MVP and
    /// highlights winner vs. runner-up columns based on category wins.
    /// </summary>
    public static class StageSummaryPanel
    {
        static readonly Color32 InkBackdropColor = new Color32(0x06, 0x0E, 0x1D, 0xDC);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xE6);
        static readonly Color32 SideBorderColor = new Color32(0xBF, 0xA8, 0x82, 0x4C);
        static readonly Color32 CrestDiamondColor = new Color32(0xFF, 0xEC, 0xA2, 0xE8);
        static readonly Color32 DividerColor = new Color32(0xDE, 0xB7, 0x78, 0x5C);
        static readonly Color RowTint = new Color(1f, 0.96f, 0.86f, 0.055f);
        static readonly Color WinnerColumnTint = new Color(1f, 0.85f, 0.45f, 0.11f);
        static readonly Color RunnerUpColumnTint = new Color(0.02f, 0.04f, 0.08f, 0.24f);
        static readonly Color MvpBannerTint = new Color(0.95f, 0.78f, 0.36f, 0.14f);
        static readonly Color32 HeaderColor = new Color32(0xFF, 0xF3, 0xD8, 0xFF);
        static readonly Color32 LabelColor = new Color32(0xF0, 0xE6, 0xD4, 0xF4);
        static readonly Color32 ValueColor = new Color32(0xD8, 0xD6, 0xDF, 0xEE);
        static readonly Color32 MutedValueColor = new Color32(0x9A, 0x98, 0xA6, 0xCC);
        static readonly Color32 LeaderColor = new Color32(0xFF, 0xDA, 0x97, 0xFF);
        static readonly Color32 WinnerBadgeColor = new Color32(0xFF, 0xE2, 0x8A, 0xFF);
        static readonly Color32 RunnerUpBadgeColor = new Color32(0xA4, 0xA2, 0xB2, 0xD8);
        static readonly Color32 OutlineColor = new Color32(0x03, 0x06, 0x0E, 0xEB);

        public static RectTransform Build(Transform parent, StageStatsSnapshot snapshot)
        {
            return Build(parent, snapshot, snapshot != null ? snapshot.StageScene : string.Empty,
                snapshot != null ? snapshot.StageCollectibleTotal : -1);
        }

        public static RectTransform Build(Transform parent, StageStatsSnapshot snapshot, string stageScene, int liveCollectibleTotal = -1)
        {
            if (parent == null || snapshot == null || snapshot.Players.Length == 0)
            {
                return null;
            }

            string resolvedScene = !string.IsNullOrEmpty(stageScene) ? stageScene : snapshot.StageScene;
            int resolvedLiveTotal = liveCollectibleTotal >= 0 ? liveCollectibleTotal : snapshot.StageCollectibleTotal;

            bool two = snapshot.TwoPlayers;
            int winner = two ? snapshot.OverallWinner() : -1;
            int p1Wins = two ? snapshot.CategoryWins(0) : 0;
            int p2Wins = two ? snapshot.CategoryWins(1) : 0;

            float width = two ? 684f : 492f;
            float height = two ? 404f : 342f;
            float topOffset = two ? 62f : 0f;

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

            // 2P Winner / Runner-up column backdrop highlights.
            if (two && winner >= 0)
            {
                float winMin = winner == 0 ? 0.52f : 0.74f;
                float winMax = winner == 0 ? 0.74f : 0.96f;
                float loseMin = winner == 0 ? 0.74f : 0.52f;
                float loseMax = winner == 0 ? 0.96f : 0.74f;

                AddColumnHighlight(root.transform, "Winner Column Highlight", WinnerColumnTint, winMin, winMax, 60f, 344f);
                AddColumnHighlight(root.transform, "RunnerUp Column Highlight", RunnerUpColumnTint, loseMin, loseMax, 60f, 344f);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AddText(root.transform, font, "STAGE TALLY", 24, FontStyle.Bold, HeaderColor, TextAnchor.MiddleLeft, 0.06f, 0.58f, 294f + topOffset, 38f);
            AddRule(root.transform, "Header Rule", DividerColor, new Vector2(0.05f, 0f), new Vector2(0.95f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f + topOffset), new Vector2(0f, 1f));

            if (!string.IsNullOrEmpty(resolvedScene))
            {
                StageCollectibleInfo info = StageCollectiblesCatalog.ForStage(resolvedScene);
                if (!string.IsNullOrEmpty(info.StageTitle))
                {
                    AddText(root.transform, font, info.StageTitle.ToUpperInvariant(), 15, FontStyle.Bold, GoldHairlineColor, TextAnchor.MiddleRight, 0.50f, 0.94f, 298f + topOffset, 28f);
                }
            }

            // Column headers & 2P WINNER/MVP vs RUNNER-UP badges.
            if (two)
            {
                float headerY = 262f + topOffset - 8f;
                AddText(root.transform, font, "Player 1", 21, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.52f, 0.74f, headerY, 28f);
                AddText(root.transform, font, "Player 2", 21, FontStyle.Bold, snapshot.Players[1].Color, TextAnchor.MiddleCenter, 0.74f, 0.96f, headerY, 28f);

                string p1Badge = winner == 0 ? "♛ MVP · WINNER" : winner == 1 ? "RUNNER-UP" : "◆ EVEN ◆";
                string p2Badge = winner == 1 ? "♛ MVP · WINNER" : winner == 0 ? "RUNNER-UP" : "◆ EVEN ◆";
                Color p1BadgeCol = winner == 0 ? (Color)WinnerBadgeColor : (Color)RunnerUpBadgeColor;
                Color p2BadgeCol = winner == 1 ? (Color)WinnerBadgeColor : (Color)RunnerUpBadgeColor;

                AddNamedText(root.transform, "P1 Result Badge", font, p1Badge, 14, FontStyle.Bold, p1BadgeCol, TextAnchor.MiddleCenter, 0.52f, 0.74f, headerY - 22f, 22f);
                AddNamedText(root.transform, "P2 Result Badge", font, p2Badge, 14, FontStyle.Bold, p2BadgeCol, TextAnchor.MiddleCenter, 0.74f, 0.96f, headerY - 22f, 22f);
            }
            else
            {
                AddText(root.transform, font, "Player 1", 21, FontStyle.Bold, snapshot.Players[0].Color, TextAnchor.MiddleCenter, 0.62f, 0.94f, 254f, 30f);
            }

            float firstRowY = two ? 256f : 212f;
            AddRow(root.transform, font, 0, firstRowY, "Damage done", snapshot, s => s.DamageDone, lowerIsBetter: false);
            AddRow(root.transform, font, 1, firstRowY, "Damage taken", snapshot, s => s.DamageTaken, lowerIsBetter: true);
            AddRow(root.transform, font, 2, firstRowY, "Enemies beaten", snapshot, s => s.EnemiesBeaten, lowerIsBetter: false);
            AddRow(root.transform, font, 3, firstRowY, "Times down", snapshot, s => s.TimesDown, lowerIsBetter: true);
            AddRow(root.transform, font, 4, firstRowY, "Partners helped up", snapshot, s => s.PartnersHelpedUp, lowerIsBetter: false);
            AddCollectiblesRow(root.transform, font, 5, firstRowY, snapshot, resolvedScene, resolvedLiveTotal);

            // 2P overall MVP / Winner summary banner along the bottom of the card.
            if (two)
            {
                var bannerBg = new GameObject("MVP Banner", typeof(RectTransform), typeof(Image));
                bannerBg.transform.SetParent(root.transform, false);
                Image bImg = bannerBg.GetComponent<Image>();
                bImg.color = MvpBannerTint;
                bImg.raycastTarget = false;
                var br = (RectTransform)bannerBg.transform;
                br.anchorMin = new Vector2(0.03f, 0f);
                br.anchorMax = new Vector2(0.97f, 0f);
                br.pivot = new Vector2(0.5f, 0f);
                br.anchoredPosition = new Vector2(0f, 12f);
                br.sizeDelta = new Vector2(0f, 38f);

                AddRule(bannerBg.transform, "MVP Rule Top", DividerColor, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 1f));

                string bannerText = winner == 0
                    ? $"♛  PLAYER 1 WINS  ·  STAGE MVP  ({p1Wins} – {p2Wins})"
                    : winner == 1
                        ? $"♛  PLAYER 2 WINS  ·  STAGE MVP  ({p2Wins} – {p1Wins})"
                        : $"◆  TIED STAGE  ({p1Wins} – {p2Wins})  ◆";
                Color bannerCol = winner >= 0 ? (Color)WinnerBadgeColor : (Color)HeaderColor;
                AddNamedText(bannerBg.transform, "MVP Banner Label", font, bannerText, 18, FontStyle.Bold, bannerCol, TextAnchor.MiddleCenter, 0.02f, 0.98f, 2f, 34f);
            }

            return rect;
        }

        static void AddRow(Transform parent, Font font, int index, float firstRowY, string title, StageStatsSnapshot snapshot,
            System.Func<PlayerStageStats, int> selector, bool lowerIsBetter)
        {
            float y = firstRowY - index * 38f;
            AddRowBand(parent, index, y);

            bool two = snapshot.TwoPlayers;
            int leader = snapshot.Leader(selector, lowerIsBetter);
            AddText(parent, font, title, 20, FontStyle.Normal, LabelColor, TextAnchor.MiddleLeft, 0.06f, two ? 0.52f : 0.62f, y, 34f);

            int p1 = selector(snapshot.Players[0]);
            AddText(parent, font, p1.ToString(), 22, leader == 0 ? FontStyle.Bold : FontStyle.Normal,
                leader == 0 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, two ? 0.52f : 0.62f, two ? 0.74f : 0.94f, y, 34f);

            if (two)
            {
                int p2 = selector(snapshot.Players[1]);
                AddText(parent, font, p2.ToString(), 22, leader == 1 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 1 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, 0.74f, 0.96f, y, 34f);
            }
        }

        static void AddCollectiblesRow(Transform parent, Font font, int index, float firstRowY, StageStatsSnapshot snapshot,
            string stageScene, int liveCollectibleTotal)
        {
            float y = firstRowY - index * 38f;
            AddRowBand(parent, index, y);

            bool two = snapshot.TwoPlayers;
            bool hasStageContext = !string.IsNullOrEmpty(stageScene) || liveCollectibleTotal >= 0;
            StageCollectibleInfo info = StageCollectiblesCatalog.ForStage(stageScene);
            string rowTitle = hasStageContext ? info.CollectibleName : StageCollectiblesCatalog.DefaultCollectibleName;

            int total = hasStageContext
                ? StageCollectiblesCatalog.ResolveTotal(stageScene, liveCollectibleTotal)
                : -1;
            int p1 = snapshot.Players[0].GoldenHares;
            int p2 = two && snapshot.Players.Length > 1 ? snapshot.Players[1].GoldenHares : 0;
            int partyFound = p1 + p2;

            AddText(parent, font, rowTitle, 20, FontStyle.Normal, LabelColor, TextAnchor.MiddleLeft, 0.06f, two ? 0.52f : 0.62f, y, 34f);

            if (!hasStageContext)
            {
                // Preserve exact legacy behavior when built without stage context (e.g. unit tests).
                int leader = snapshot.Leader(s => s.GoldenHares, lowerIsBetter: false);
                AddText(parent, font, p1.ToString(), 22, leader == 0 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 0 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, two ? 0.52f : 0.62f, two ? 0.74f : 0.94f, y, 34f);

                if (two)
                {
                    AddText(parent, font, p2.ToString(), 22, leader == 1 ? FontStyle.Bold : FontStyle.Normal,
                        leader == 1 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, 0.74f, 0.96f, y, 34f);
                }

                return;
            }

            if (total <= 0 && partyFound == 0)
            {
                // Stage has no collectibles: show crisp "None" rather than falsely implying missing secrets.
                AddNamedText(parent, "Collectible Progress", font, "None", 20, FontStyle.Italic, MutedValueColor,
                    TextAnchor.MiddleCenter, two ? 0.52f : 0.62f, two ? 0.96f : 0.94f, y, 34f);
                return;
            }

            if (!two)
            {
                string progress = StageCollectiblesCatalog.FormatProgress(p1, total);
                Color col = p1 >= total && total > 0 ? (Color)LeaderColor : (Color)ValueColor;
                AddNamedText(parent, "Collectible Progress", font, progress, 22, p1 >= total && total > 0 ? FontStyle.Bold : FontStyle.Normal,
                    col, TextAnchor.MiddleCenter, 0.62f, 0.94f, y, 34f);
            }
            else
            {
                int leader = snapshot.Leader(s => s.GoldenHares, lowerIsBetter: false);
                int clampedTotal = Mathf.Max(partyFound, total);
                AddNamedText(parent, "P1 Collectibles", font, $"{p1} / {clampedTotal}", 21, leader == 0 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 0 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, 0.52f, 0.74f, y, 34f);
                AddNamedText(parent, "P2 Collectibles", font, $"{p2} / {clampedTotal}", 21, leader == 1 ? FontStyle.Bold : FontStyle.Normal,
                    leader == 1 ? (Color)LeaderColor : (Color)ValueColor, TextAnchor.MiddleCenter, 0.74f, 0.96f, y, 34f);
            }
        }

        static void AddRowBand(Transform parent, int index, float y)
        {
            if (index % 2 != 0)
            {
                return;
            }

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

        static void AddColumnHighlight(Transform parent, string name, Color color, float xMin, float xMax, float yBottom, float yTop)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, yBottom);
            rect.sizeDelta = new Vector2(0f, Mathf.Max(0f, yTop - yBottom));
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
            AddNamedText(parent, text, font, text, size, style, color, align, xMin, xMax, y, height);
        }

        static void AddNamedText(Transform parent, string objectName, Font font, string text, int size, FontStyle style, Color color,
            TextAnchor align, float xMin, float xMax, float y, float height)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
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
