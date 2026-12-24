using System.Collections.Generic;
using Echo.Audio;
using Echo.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// What each of them did in the stage they leave, without a word: the two guards on either side, between them a drawn
    /// picture for every feat with two strokes of the brush growing against each other, and a blossom that opens for the
    /// better one. Under each guard lies that player's button; pressed, the guard plants the sword. Alone, one side of it.
    /// </summary>
    public sealed class StageSummaryPanel : MonoBehaviour
    {
        const float RowHeight = 92f;
        const float TopRow = 372f;
        const float FirstRow = 0.45f;
        const float RowStep = 0.17f;
        const float GrowTime = 0.55f;
        const float BlossomTime = 0.5f;
        const float BarStart = 62f;
        const float BarLength = 268f;
        const float FigureHeight = 800f;
        const float FigureTime = 0.6f;
        const float PlantRate = 15f;

        /// <summary>Alone nothing is compared; a stroke is half as long as it can get at these numbers.</summary>
        static readonly float[] Usual = { 700f, 120f, 14f, 3f, 2f, 1f };

        sealed class Row
        {
            public StageComparison.Row Numbers;
            public CanvasGroup Group;
            public Image Picture;
            public readonly Image[] Bars = new Image[2];
            public readonly NumeralGraphic[] Counts = new NumeralGraphic[2];
            public OpeningBlossom Blossom;
            public bool Heard;
        }

        sealed class Side
        {
            public int Player;
            public int Hand;
            public float X;
            public CanvasGroup Group;
            public BreathingPicture Figure;
            public Image Light;
            public Texture2D[] Frames;
            public int[] Way;
            public float Plant;
            public ReadyMark Mark;
            public bool Ready;
        }

        readonly List<Row> _rows = new List<Row>();
        readonly List<Side> _sides = new List<Side>();
        readonly Image[] _twigs = new Image[2];
        CanvasGroup _group;
        float _time;

        public StageComparison Comparison { get; private set; }

        /// <summary>Everything has come and been counted.</summary>
        public bool Settled => _time >= FirstRow + _rows.Count * RowStep + GrowTime + BlossomTime;

        public int Sides => _sides.Count;

        /// <summary>The number that stands in a row now, while it counts up.</summary>
        public int Counted(int row, int side) => _rows[row].Counts[side].Value;

        /// <summary>Null without numbers to show.</summary>
        public static StageSummaryPanel Build(Transform parent, StageStatsSnapshot snapshot, GuardFigures figures)
        {
            if (parent == null || snapshot == null || snapshot.Players.Length == 0)
            {
                return null;
            }

            StageSummaryPanel panel = InkUi.Child<StageSummaryPanel>("Stage Summary", parent);
            InkUi.Stretch(panel);
            panel.Create(new StageComparison(snapshot), snapshot, figures);
            panel.Tick(0f);
            return panel;
        }

        void Create(StageComparison comparison, StageStatsSnapshot snapshot, GuardFigures figures)
        {
            Comparison = comparison;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            Image air = InkUi.Picture("Air", transform, glyphs.Air, InkUi.Night, 0f, 0f, 0f, 0f);
            InkUi.Stretch(air);

            RectTransform page = InkUi.Child<RectTransform>("Page", transform);
            InkUi.Place(page, 0f, 0f, 1920f, 1080f);

            bool two = comparison.Two;
            float middle = two ? 0f : 40f;
            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                Image twig = InkUi.Picture("Twig", page, glyphs.Twig, InkUi.Gold, middle + hand * 208f, TopRow + 96f, 416f, 104f);
                twig.type = Image.Type.Filled;
                twig.fillMethod = Image.FillMethod.Horizontal;
                twig.transform.localScale = new Vector3(hand, 1f, 1f);
                _twigs[i] = twig;
            }

            int sides = two ? 2 : 1;
            for (int i = 0; i < sides; i++)
            {
                int player = two ? i : comparison.Left;
                AddSide(page, glyphs, figures, player, snapshot.Players[player].Color, two ? (i == 0 ? -676f : 676f) : -430f, comparison.Ahead(i));
            }

            Sprite[] pictures = { glyphs.Deal, glyphs.Take, glyphs.Mask, glyphs.Fall, glyphs.Hand, glyphs.Hare };
            for (int i = 0; i < comparison.Rows.Count; i++)
            {
                StageComparison.Row numbers = comparison.Rows[i];
                var row = new Row { Numbers = numbers, Group = InkUi.Child<CanvasGroup>($"{numbers.Feat}", page) };
                Transform at = row.Group.transform;
                InkUi.Place(row.Group, two ? 0f : -20f, TopRow - i * RowHeight, 0f, 0f);
                if (i > 0)
                {
                    Color line = InkUi.Gold;
                    line.a = 0.34f;
                    InkUi.Picture("Rule", at, glyphs.Rule, line, two ? 0f : 230f, RowHeight * 0.5f, two ? 860f : 560f, 5f);
                }

                for (int side = 0; side < sides; side++)
                {
                    Color color = snapshot.Players[two ? side : comparison.Left].Color;
                    // Alone the stroke goes away from the guard, to the right.
                    float hand = two && side == 0 ? -1f : 1f;
                    row.Bars[side] = AddBar(at, glyphs, color, hand);
                    NumeralGraphic count = InkUi.Child<NumeralGraphic>("Count", at);
                    InkUi.Place(count, 0f, 0f, 10f, 64f);
                    count.Init(glyphs.Numerals, hand < 0f ? 1f : 0f);
                    count.color = Color.Lerp(InkUi.Cream, color, 0.16f);
                    row.Counts[side] = count;
                }

                row.Picture = InkUi.Picture("Picture", at, pictures[(int)numbers.Feat], InkUi.Cream, 0f, 0f, 76f, 76f);
                if (numbers.Better >= 0)
                {
                    row.Blossom = OpeningBlossom.Create(at, glyphs, 0f, 0f, 58f);
                }

                _rows.Add(row);
            }
        }

        static Image AddBar(Transform at, EchoGlyphs glyphs, Color color, float hand)
        {
            Image bar = InkUi.Picture("Stroke", at, glyphs.Stroke, color, hand * BarStart, 0f, BarLength, 26f);
            bar.rectTransform.pivot = new Vector2(0f, 0.5f);
            bar.transform.localScale = new Vector3(hand, 1f, 1f);
            return bar;
        }

        void AddSide(Transform page, EchoGlyphs glyphs, GuardFigures figures, int player, Color color, float x, bool ahead)
        {
            var side = new Side { Player = player, X = x, Hand = x < 0f ? -1 : 1, Group = InkUi.Child<CanvasGroup>($"Guard {player + 1}", page) };
            InkUi.Place(side.Group, x, 0f, 0f, 0f);
            Transform at = side.Group.transform;
            Color light = color;
            light.a = 0.2f;
            InkUi.Picture("Light", at, glyphs.Glow, light, 0f, 10f, 900f, 980f);
            light.a = 0.34f;
            side.Light = InkUi.Picture("Ground", at, glyphs.Glow, light, 0f, -352f, 560f, 150f);
            Texture2D[] frames = figures != null ? figures.Of(player) : null;
            if (frames != null && frames.Length > GuardFigures.Planted)
            {
                side.Frames = frames;
                side.Way = ahead ? GuardFigures.FromAhead : GuardFigures.FromBeside;
                side.Figure = InkUi.Child<BreathingPicture>("Figure", at);
                side.Figure.raycastTarget = false;
                side.Figure.Picture = frames[side.Way[0]];
                side.Figure.Shift(player * 1.3f);
                Texture2D picture = side.Figure.Picture;
                InkUi.Place(side.Figure, 0f, -362f + FigureHeight * 0.44f, FigureHeight * picture.width / picture.height, FigureHeight);
            }

            side.Mark = ReadyMark.Create(at, color, 0f, -448f, 116f);
            _sides.Add(side);
        }

        /// <summary>What that player's button does now; the guard follows it.</summary>
        public void Show(int player, bool ready, bool here, bool onPad, float deltaTime)
        {
            foreach (Side side in _sides)
            {
                if (side.Player == player)
                {
                    side.Ready = ready;
                    side.Mark.Show(deltaTime, InkUi.Part(_time, FirstRow, 0.3f), ready, here, onPad, 0f);
                }
            }
        }

        /// <param name="fade">0 to 1: the page goes again.</param>
        public void Tick(float deltaTime, float fade = 0f)
        {
            _time += deltaTime;
            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, 0.45f)) * (1f - InkUi.InOut(fade));
            for (int i = 0; i < _twigs.Length; i++)
            {
                _twigs[i].fillAmount = InkUi.InOut(InkUi.Part(_time, 0.2f, 1f));
            }

            foreach (Side side in _sides)
            {
                float come = InkUi.Out(InkUi.Part(_time, 0.08f, FigureTime));
                side.Group.alpha = come;
                ((RectTransform)side.Group.transform).anchoredPosition = new Vector2(side.X + side.Hand * 150f * (1f - come + InkUi.InOut(fade)), 0f);
                Stand(side, deltaTime);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                Come(_rows[i], _time - FirstRow - i * RowStep);
            }
        }

        static void Stand(Side side, float deltaTime)
        {
            if (side.Figure == null)
            {
                return;
            }

            int last = side.Way.Length - 1;
            side.Plant = Mathf.MoveTowards(side.Plant, side.Ready ? last : 0f, deltaTime * PlantRate);
            Texture2D frame = side.Frames[Mathf.Min(side.Way[Mathf.RoundToInt(side.Plant)], side.Frames.Length - 1)];
            side.Figure.Picture = frame;
            side.Figure.Breathe(deltaTime);
            InkUi.Fade(side.Light, 0.34f + 0.4f * side.Plant / last);
        }

        void Come(Row row, float time)
        {
            float come = InkUi.Out(InkUi.Part(time, 0f, 0.3f));
            row.Group.alpha = come;
            if (time > 0f && !row.Heard)
            {
                row.Heard = true;
                SoundPlayer.PlayCue(lib => lib.PlateClose, volume: 0.22f, pitchJitter: 0.05f, cooldown: 0.05f);
            }

            row.Picture.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, InkUi.OutBack(InkUi.Part(time, 0f, 0.35f)));
            float grown = InkUi.Out(InkUi.Part(time, 0.08f, GrowTime));
            float tip = 0f;
            for (int side = 0; side < 2; side++)
            {
                if (row.Bars[side] == null)
                {
                    continue;
                }

                int value = row.Numbers.Of(side);
                float share = Comparison.Two ? row.Numbers.Share(side) : value / (value + Usual[(int)row.Numbers.Feat]);
                float length = value > 0 ? Mathf.Max(26f, BarLength * share) * grown : 0f;
                Vector2 size = row.Bars[side].rectTransform.sizeDelta;
                if (!Mathf.Approximately(size.x, length))
                {
                    row.Bars[side].rectTransform.sizeDelta = new Vector2(length, size.y);
                }

                row.Counts[side].Value = Mathf.RoundToInt(value * grown);
                float hand = Comparison.Two && side == 0 ? -1f : 1f;
                float at = BarStart + length + 14f;
                ((RectTransform)row.Counts[side].transform).anchoredPosition = new Vector2(hand * at, 0f);
                if (row.Numbers.Better == side)
                {
                    tip = hand * (at + NumeralGraphic.Digits(value) * 34f + 36f);
                }
            }

            if (row.Blossom != null)
            {
                ((RectTransform)row.Blossom.transform).anchoredPosition = new Vector2(tip, 2f);
                row.Blossom.Open(InkUi.Part(time, 0.08f + GrowTime * 0.8f, BlossomTime));
            }
        }
    }
}
