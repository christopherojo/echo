using System.Collections.Generic;
using Echo.Audio;
using Echo.Progression;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// What each of them did in the stage they leave, without a word unless they want the names of the signs (<see cref="SymbolNames"/>): the two guards on either side, between them a drawn
    /// picture for every feat with two strokes of the brush growing against each other, and a blossom that opens for the
    /// better one. Whoever has more blossoms gets the wreath. Below lie the things they found, each in its finder's colour, and what
    /// they have grown to; over a guard hang the boss they gave the last blow, crossed out, and the piece of the crown. Under each guard lies that player's button; pressed, the guard
    /// plants the sword. Alone, one side of it. The same page tells the whole journey at its end (<see cref="ShowJourney"/>).
    /// </summary>
    public sealed class StageSummaryPanel : MonoBehaviour
    {
        const float RowHeight = 84f;
        const float TopRow = 372f;
        const float FirstRow = 0.45f;
        const float RowStep = 0.17f;
        const float GrowTime = 0.55f;
        const float BlossomTime = 0.5f;
        const float ScoreRow = TopRow + 96f;
        const float TrophyRow = 396f;

        /// <summary>
        /// How far a row may reach from the middle, its number and blossom with it: beyond that hang the bosses. The longer the
        /// number, the shorter its stroke.
        /// </summary>
        const float Reach = 545f;
        const float ReachAlone = 700f;
        const float DigitWidth = 34.3f;
        const float BlossomRoom = 65f;

        /// <summary>From three bosses on they hang smaller, five side by side, outside of all numbers.</summary>
        const int TrophiesInARow = 5;
        const float TrophyStep = 76f;
        const float TrophyMiddle = 449f;

        /// <summary>From eleven on they hang in three rows, smaller again, in the room of two.</summary>
        const float ManyTrophiesStep = 62f;
        const float ManyTrophiesMiddle = 440f;
        const float FigureHeight = 800f;
        const float FigureTime = 0.6f;
        const float PlantRate = 15f;

        /// <summary>Below the rows: the things they found, and what they have grown to.</summary>
        const float FindsRow = -242f;
        const float GrownRow = -374f;
        const float LateStep = 0.07f;
        const float LateTime = 0.4f;

        /// <summary>Alone nothing is compared; a stroke is half as long as it can get at these numbers.</summary>
        static readonly float[] Usual = { 700f, 120f, 14f, 3f, 8f, 4f, 16f };

        /// <summary>One for each <see cref="StageFeat"/>, in its order; the page for three and four has them too.</summary>
        internal static readonly string[] Names = { "Damage dealt", "Damage taken", "Enemies beaten", "Times down", "Parries", "Trinkets", "Hit streak" };

        sealed class Row
        {
            public StageComparison.Row Numbers;
            public CanvasGroup Group;
            public Image Picture;
            public readonly Image[] Bars = new Image[2];
            public readonly NumeralGraphic[] Counts = new NumeralGraphic[2];
            public OpeningBlossom Blossom;
            public float Length;
            public bool Heard;
        }

        sealed class Side
        {
            public int Player;
            public int Hand;
            public float X;
            public CanvasGroup Group;
            public BreathingPicture Figure;
            public BreathingPicture Dye;
            public Image Light;
            public GuardFigures Look;
            public int[] Way;
            public float Plant;
            public ReadyMark Mark;
            public bool Ready;
        }

        /// <summary>Something that pops up after the rows.</summary>
        sealed class Arrival
        {
            public CanvasGroup Group;
            public float From;
            public float Alpha = 1f;
        }

        readonly List<Row> _rows = new List<Row>();
        readonly List<Arrival> _late = new List<Arrival>();
        readonly List<Side> _sides = new List<Side>();
        readonly Image[] _twigs = new Image[2];
        CanvasGroup _group;
        PartyNumbers _many;
        RectTransform _page;
        StageStatsSnapshot _snapshot;
        ThingsToFindConfig _kit;
        float _time;
        bool _names;
        bool _guards;

        // With the names the middle is wider, and the strokes make room for them.
        float BarStart => _names ? 104f : 62f;
        float BarLength => _names ? 236f : 268f;

        public StageComparison Comparison { get; private set; }

        /// <summary>Everything has come and been counted.</summary>
        public bool Settled => _time >= Mathf.Max(RowsEnd + GrowTime + BlossomTime, _late.Count > 0 ? _late[_late.Count - 1].From + LateTime : 0f);

        float RowsEnd => FirstRow + _rows.Count * RowStep;
        float Middle => Comparison.Two ? 0f : 210f;

        public int Sides => _sides.Count;

        /// <summary>The number that stands in a row now, while it counts up.</summary>
        public int Counted(int row, int side) => _rows[row].Counts[side].Value;

        /// <summary>Null without numbers to show.</summary>
        /// <param name="guards">Without: only the numbers, nothing of the picture round them.</param>
        public static StageSummaryPanel Build(Transform parent, StageStatsSnapshot snapshot, GuardFigures figures, bool guards = true)
        {
            if (parent == null || snapshot == null || snapshot.Players.Length == 0)
            {
                return null;
            }

            StageSummaryPanel panel = InkUi.Child<StageSummaryPanel>("Stage Summary", parent);
            InkUi.Stretch(panel);
            panel._guards = guards;
            panel.Create(new StageComparison(snapshot), snapshot, figures);
            panel.Tick(0f);
            return panel;
        }

        void Create(StageComparison comparison, StageStatsSnapshot snapshot, GuardFigures figures)
        {
            Comparison = comparison;
            _snapshot = snapshot;
            _kit = ThingsToFindConfig.Load();
            _names = SymbolNames.Shown;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            Image air = InkUi.Picture("Air", transform, glyphs.Air, InkUi.Night, 0f, 0f, 0f, 0f);
            InkUi.Stretch(air);

            RectTransform page = InkUi.Child<RectTransform>("Page", transform);
            InkUi.Place(page, 0f, 0f, 1920f, 1080f);
            _page = page;

            bool two = comparison.Two;
            float middle = two ? 0f : 40f;
            for (int i = 0; i < 2; i++)
            {
                float hand = i == 0 ? -1f : 1f;
                Image twig = InkUi.Picture("Twig", page, glyphs.Twig, InkUi.Gold, middle + hand * 208f, ScoreRow, 416f, 104f);
                twig.type = Image.Type.Filled;
                twig.fillMethod = Image.FillMethod.Horizontal;
                twig.transform.localScale = new Vector3(hand, 1f, 1f);
                _twigs[i] = twig;
            }

            Sprite[] pictures = { glyphs.Deal, glyphs.Take, glyphs.Mask, glyphs.Fall, glyphs.GainOf(UpgradeKind.ParryWindow), _kit.Found, _kit.Streak };
            if (comparison.Many)
            {
                _many = PartyNumbers.Create(page, snapshot, pictures);
                return;
            }

            int sides = two ? 2 : 1;
            for (int i = 0; i < sides; i++)
            {
                int player = two ? i : comparison.Left;
                AddSide(page, glyphs, figures, player, snapshot.Players[player].Color, two ? (i == 0 ? -676f : 676f) : -430f, comparison.Ahead(i));
            }

            for (int i = 0; i < comparison.Rows.Count; i++)
            {
                StageComparison.Row numbers = comparison.Rows[i];
                var row = new Row { Numbers = numbers, Group = InkUi.Child<CanvasGroup>($"{numbers.Feat}", page) };
                float number = NumeralGraphic.Digits(Mathf.Max(numbers.Left, numbers.Right)) * DigitWidth;
                row.Length = Mathf.Min(BarLength, (two ? Reach : ReachAlone) - BarStart - 14f - number - BlossomRoom);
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

                row.Picture = InkUi.Picture("Picture", at, pictures[(int)numbers.Feat], InkUi.Cream, 0f, _names ? 10f : 0f, _names ? 58f : 76f, _names ? 58f : 76f);
                if (_names)
                {
                    SymbolNames.Write(at, Names[(int)numbers.Feat], InkUi.Cream, 0f, -32f, 200f, 21);
                }

                if (numbers.Better >= 0)
                {
                    row.Blossom = OpeningBlossom.Create(at, glyphs, 0f, 0f, 58f);
                }

                _rows.Add(row);
            }
        }

        // ---- Below the rows ------------------------------------------------------------------------------------------

        /// <summary>The things of the stage behind them, each found one in its finder's colour, and got of total.</summary>
        /// <param name="finders">Which player found which, in any order; -1 for one that is still out there.</param>
        public void ShowStage(StageTally stage, IReadOnlyList<int> finders)
        {
            if (stage.Total > 0)
            {
                Sprite picture = _kit.LookOf(stage.Scene)?.Picture;
                const float Step = 68f;
                const float High = 54f;
                float count = GotOfTotal.Width(stage.Found, stage.Total, High);
                float left = Middle - (stage.Total * Step + 26f + count + (stage.Complete ? 92f : 0f)) * 0.5f;
                int at = 0;

                // Those they have first: which ones are missing is not told.
                for (int pass = 0; pass < 2; pass++)
                {
                    foreach (int finder in finders)
                    {
                        if (finder >= 0 != (pass == 0))
                        {
                            continue;
                        }

                        Color color = finder >= 0 ? Color.Lerp(InkUi.Cream, StageStatsColor(finder), 0.6f) : InkUi.Cream;
                        Late(InkUi.Picture("Find", _page, picture, color, left + (at + 0.5f) * Step, FindsRow, 60f, 60f), finder >= 0 ? 1f : 0.16f);
                        at++;
                    }
                }

                float right = left + stage.Total * Step + 26f;
                Late(GotOfTotal.Create(_page, stage.Found, stage.Total, stage.Complete ? InkUi.Gold : InkUi.Cream, right + count * 0.5f, FindsRow, High));
                if (stage.Complete)
                {
                    Late(InkUi.Picture("Star", _page, _kit.StarFull, InkUi.Gold, right + count + 52f, FindsRow + 2f, 78f, 78f));
                }

                if (_names)
                {
                    Late(SymbolNames.Write(_page, StageCollectiblesCatalog.ForStage(stage.Scene).CollectibleName, InkUi.Cream, Middle, FindsRow - 43f, 400f, 21));
                }
            }

            ShowGrown(stage.Level);
            foreach (Side side in _sides)
            {
                PlayerStageStats stats = _snapshot.Players[side.Player];
                ShowTrophies(side, stats.LastBlows > 0 ? new[] { stage.Scene } : System.Array.Empty<string>(), stats.CrownPieces);
            }

            ShowWinner();
        }

        /// <summary>
        /// The whole journey: the things of every stage that has any, with its star or its count, and a wreath for whoever came out
        /// ahead. A stage that is only a fight has its boss among the crossed ones and no place in the row.
        /// </summary>
        public void ShowJourney(JourneyTally journey)
        {
            const float Widest = 810f;
            var stages = new List<StageCollectibleInfo>();
            foreach (StageCollectibleInfo stage in StageCollectiblesCatalog.CampaignStages)
            {
                if (stage.HasCollectibles)
                {
                    stages.Add(stage);
                }
            }

            float step = Mathf.Min(90f, Widest / Mathf.Max(1, stages.Count - 1));
            float left = Middle - (stages.Count - 1) * step * 0.5f;
            int level = 0;
            foreach (StageTally stage in journey.Stages)
            {
                level = Mathf.Max(level, stage.Level);
            }

            for (int i = 0; i < stages.Count; i++)
            {
                StageTally stage = journey.Of(stages[i].StageScene);
                float x = left + i * step;
                bool complete = stage != null && stage.Complete;
                Late(InkUi.Picture("Stage", _page, _kit.LookOf(stages[i].StageScene)?.Picture, complete ? InkUi.Gold : InkUi.Cream, x, FindsRow + 22f, 62f, 62f), stage != null ? 1f : 0.16f);
                if (stage == null)
                {
                    continue;
                }

                if (complete)
                {
                    Late(InkUi.Picture("Star", _page, _kit.StarFull, InkUi.Gold, x, FindsRow - 34f, 38f, 38f));
                }
                else if (stage.Total > 0)
                {
                    Late(GotOfTotal.Create(_page, stage.Found, stage.Total, InkUi.Cream, x, FindsRow - 34f, 28f), 0.8f);
                }
            }

            ShowGrown(level);
            foreach (Side side in _sides)
            {
                var beaten = new List<string>();
                foreach (StageTally stage in journey.Stages)
                {
                    if (stage.Players != null && side.Player < stage.Players.Length && stage.Players[side.Player].LastBlows > 0)
                    {
                        beaten.Add(stage.Scene);
                    }
                }

                ShowTrophies(side, beaten, _snapshot.Players[side.Player].CrownPieces);
            }

            ShowWinner();
        }

        /// <summary>
        /// How many rows each of them won, and round the head of whoever won more a golden wreath. If it is a draw both have one,
        /// but a pale one.
        /// </summary>
        void ShowWinner()
        {
            if (!Comparison.Two)
            {
                return;
            }

            EchoGlyphs glyphs = EchoGlyphs.Load();
            bool draw = Comparison.Winner < 0;
            for (int i = 0; i < _sides.Count; i++)
            {
                Side side = _sides[i];
                bool won = Comparison.Winner == i;
                RectTransform score = InkUi.Child<RectTransform>("Rows Won", _page);
                InkUi.Place(score, side.Hand * 470f, ScoreRow, 0f, 0f);
                Color color = won ? InkUi.Gold : InkUi.Cream;
                InkUi.Picture("Blossom", score, glyphs.Blossom, color, side.Hand * 26f, 0f, 46f, 46f);
                NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", score);
                InkUi.Place(number, side.Hand * -20f, 0f, 10f, won ? 60f : 48f);
                number.Init(glyphs.Numerals, 0.5f);
                number.color = color;
                number.Value = Comparison.Won(i);
                if (_names && (won || draw))
                {
                    SymbolNames.Write(score, won ? "Winner" : "Draw", color, 0f, -42f, 130f, 24);
                }

                Late(score);
                if (_guards && (won || draw))
                {
                    Color gold = draw ? Color.Lerp(InkUi.Night, InkUi.Cream, 0.6f) : InkUi.Gold;
                    Image wreath = InkUi.Picture("Wreath", side.Group.transform, _kit.Wreath, gold, side.Hand * -26f, 176f, 350f, 350f);
                    wreath.transform.SetSiblingIndex(side.Figure != null ? side.Figure.transform.GetSiblingIndex() : 0);
                    Late(wreath);
                }
            }
        }

        /// <summary>The party's level in the middle, and on each side what that player chose for it.</summary>
        void ShowGrown(int level)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            RectTransform ring = InkUi.Child<RectTransform>("Level", _page);
            InkUi.Place(ring, Middle, GrownRow, 0f, 0f);
            InkUi.Picture("Ring", ring, glyphs.Ring, InkUi.Gold, 0f, 0f, 112f, 112f);
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Number", ring);
            InkUi.Place(number, 0f, 0f, 10f, 56f);
            number.Init(glyphs.Numerals, 0.5f);
            number.color = InkUi.Cream;
            number.Value = level;
            if (_names)
            {
                SymbolNames.Write(ring, "Level", InkUi.Cream, 0f, -68f, 120f, 21);
            }

            Late(ring);
            for (int i = 0; i < _sides.Count; i++)
            {
                Side side = _sides[i];
                PlayerUpgrades chosen = JourneyProgression.Current.UpgradesFor(side.Player);
                float hand = Comparison.Two ? side.Hand : 1f;
                int shown = 0;
                foreach (UpgradeKind kind in PlayerUpgrades.All)
                {
                    int times = chosen.CountOf(kind);
                    Sprite picture = glyphs.GainOf(kind);
                    if (times == 0 || picture == null)
                    {
                        continue;
                    }

                    RectTransform gain = InkUi.Child<RectTransform>($"{kind}", _page);
                    // With their names they need more room each, so they stand in two rows.
                    float x = _names ? 118f + shown % 5 * 78f : 104f + shown * 55f;
                    float y = _names ? 38f - shown / 5 * 78f : 0f;
                    shown++;
                    InkUi.Place(gain, Middle + hand * x, GrownRow + y, 0f, 0f);
                    if (_names)
                    {
                        SymbolNames.Write(gain, UpgradeWords.Short(kind), InkUi.Cream, 0f, -36f, 74f, 18);
                    }

                    InkUi.Picture("Picture", gain, picture, Color.Lerp(InkUi.Cream, StageStatsColor(side.Player), 0.35f), 0f, 0f, 48f, 48f);
                    if (times > 1)
                    {
                        NumeralGraphic count = InkUi.Child<NumeralGraphic>("Times", gain);
                        InkUi.Place(count, 20f, -22f, 10f, 28f);
                        count.Init(glyphs.Numerals, 0.5f);
                        count.color = InkUi.Gold;
                        count.Value = times;
                    }

                    Late(gain);
                }
            }
        }

        /// <summary>Over a guard: the bosses they gave the last blow, each under a cross, and the crown pieces they picked up.</summary>
        void ShowTrophies(Side side, IReadOnlyList<string> bosses, int crownPieces)
        {
            int all = bosses.Count + (crownPieces > 0 ? 1 : 0);
            float step = StepOfTrophies(all);
            float size = step * 0.92f;
            int at = 0;
            foreach (string scene in bosses)
            {
                RectTransform boss = AddTrophy(side, "Boss", at++, all);
                DrawBoss(boss, scene, StageStatsColor(side.Player), size);
                if (_names && all <= 2)
                {
                    SymbolNames.Write(boss, "Last blow", InkUi.Cream, 0f, size * 0.5f + 18f, step - 6f, 20);
                }

                Late(boss);
            }

            if (crownPieces > 0)
            {
                EchoGlyphs glyphs = EchoGlyphs.Load();
                RectTransform crown = AddTrophy(side, "Crown", at, all);
                Color dark = InkUi.Night;
                dark.a = 0.6f;
                InkUi.Picture("Blot", crown, glyphs.Blot, dark, 0f, 0f, size, size);
                InkUi.Picture("Picture", crown, glyphs.Shard, InkUi.Gold, 0f, 0f, size * 0.7f, size * 0.7f);
                if (crownPieces > 1)
                {
                    NumeralGraphic number = InkUi.Child<NumeralGraphic>("Times", crown);
                    InkUi.Place(number, size * 0.32f, -size * 0.32f, 10f, 40f);
                    number.Init(glyphs.Numerals, 0.5f);
                    number.color = InkUi.Cream;
                    number.Value = crownPieces;
                }

                if (_names && all <= 2)
                {
                    SymbolNames.Write(crown, "Crown piece", InkUi.Cream, 0f, size * 0.5f + 18f, step - 6f, 20);
                }

                Late(crown);
            }
        }

        RectTransform AddTrophy(Side side, string name, int number, int all)
        {
            RectTransform trophy = InkUi.Child<RectTransform>(name, side.Group.transform);
            Vector2 at = PlaceOfTrophy(number, all, side.Hand, Comparison.Two);
            InkUi.Place(trophy, at.x, at.y, 0f, 0f);
            return trophy;
        }

        static float StepOfTrophies(int all) => all <= 2 ? 112f : all <= 2 * TrophiesInARow ? TrophyStep : ManyTrophiesStep;

        /// <summary>From the middle of the guard: one or two over the head, more in rows of five beside the numbers.</summary>
        static Vector2 PlaceOfTrophy(int number, int all, int hand, bool two)
        {
            if (all <= 2)
            {
                return new Vector2((two ? hand * -26f : -60f) + (number - (all - 1) * 0.5f) * 112f, TrophyRow);
            }

            int rows = (all - 1) / TrophiesInARow + 1, row = number / TrophiesInARow;
            int inRow = Mathf.Min(TrophiesInARow, all - row * TrophiesInARow);
            float step = StepOfTrophies(all);
            return new Vector2((two ? hand * 64f : -170f) + (number % TrophiesInARow - (inRow - 1) * 0.5f) * step,
                (rows > 2 ? ManyTrophiesMiddle : TrophyMiddle) + ((rows - 1) * 0.5f - row) * step);
        }

        /// <summary>That stage's own boss in a ring, and over it a cross in the colour of whoever beat it.</summary>
        void DrawBoss(Transform at, string scene, Color color, float size)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            BossSigns signs = BossSigns.Load();
            Sprite picture = signs != null ? signs.Of(scene) : null;
            InkUi.Picture("Blot", at, glyphs.Blot, Color.Lerp(InkUi.Night, InkUi.Cream, 0.22f), 0f, 0f, size, size);
            if (picture == null)
            {
                InkUi.Picture("Picture", at, _kit.LastBlow, InkUi.Gold, 0f, 0f, size * 0.7f, size * 0.7f);
                return;
            }

            float inside = size * 0.92f;
            InkUi.Picture("Picture", at, picture, Color.white, 0f, 0f, inside, inside);
            InkUi.Picture("Ring", at, glyphs.Ring, InkUi.Gold, 0f, 0f, size, size);
            InkUi.Picture("Cross Edge", at, signs.CrossEdge, InkUi.Night, 0f, 0f, size, size);
            InkUi.Picture("Cross", at, signs.Cross, color, 0f, 0f, size, size);
        }

        Color StageStatsColor(int player) => player >= 0 && player < _snapshot.Players.Length ? _snapshot.Players[player].Color : InkUi.Cream;

        void Late(Component part, float alpha = 1f)
        {
            CanvasGroup group = part.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            _late.Add(new Arrival { Group = group, From = RowsEnd + 0.25f + _late.Count * LateStep, Alpha = alpha });
        }

        Image AddBar(Transform at, EchoGlyphs glyphs, Color color, float hand)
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
            if (_guards)
            {
                Color light = color;
                light.a = 0.2f;
                InkUi.Picture("Light", at, glyphs.Glow, light, 0f, 10f, 900f, 980f);
                light.a = 0.34f;
                side.Light = InkUi.Picture("Ground", at, glyphs.Glow, light, 0f, -352f, 560f, 150f);
            }

            if (_guards && figures != null && figures.IsReady)
            {
                side.Look = figures;
                side.Way = ahead ? GuardFigures.FromAhead : GuardFigures.FromBeside;
                side.Figure = AddFigure(at, "Figure", figures.Frames[side.Way[0]], Color.white, player);
                side.Dye = AddFigure(at, "Dye", figures.Dyes[side.Way[0]], color, player);
            }

            side.Mark = ReadyMark.Create(at, color, 0f, -448f, 116f);
            _sides.Add(side);
        }

        /// <summary>Everyone looks to the middle: the second player's picture is turned round.</summary>
        static BreathingPicture AddFigure(Transform at, string name, Texture2D picture, Color color, int player)
        {
            BreathingPicture figure = InkUi.Child<BreathingPicture>(name, at);
            figure.raycastTarget = false;
            figure.color = color;
            figure.Picture = picture;
            figure.Shift(player * 1.3f);
            InkUi.Place(figure, 0f, -362f + FigureHeight * 0.44f, FigureHeight * picture.width / picture.height, FigureHeight);
            figure.transform.localScale = new Vector3(player % 2 == 0 ? 1f : -1f, 1f, 1f);
            return figure;
        }

        /// <summary>What that player's button does now; the guard follows it.</summary>
        public void Show(int player, bool ready, bool here, PadInHand onPad, float deltaTime)
        {
            _many?.Show(player, ready, here, onPad, deltaTime);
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
            Fit();
            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, 0.45f)) * (1f - InkUi.InOut(fade));
            for (int i = 0; i < _twigs.Length; i++)
            {
                _twigs[i].fillAmount = InkUi.InOut(InkUi.Part(_time, 0.2f, 1f));
            }

            _many?.Tick(_time);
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

            foreach (Arrival late in _late)
            {
                float come = InkUi.Part(_time, late.From, LateTime);
                late.Group.alpha = InkUi.Out(come) * late.Alpha;
                late.Group.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, InkUi.OutBack(come));
            }
        }

        /// <summary>All of it is always on the screen: the canvas of the menus is lower than the page on a wide one.</summary>
        void Fit()
        {
            Vector2 there = ((RectTransform)transform).rect.size;
            float fits = there.x > 1f && there.y > 1f ? Mathf.Min(1f, there.x / 1920f, there.y / 1080f) : 1f;
            if (!Mathf.Approximately(_page.localScale.x, fits))
            {
                _page.localScale = Vector3.one * fits;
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
            int frame = Mathf.Min(side.Way[Mathf.RoundToInt(side.Plant)], side.Look.Frames.Length - 1);
            side.Figure.Picture = side.Look.Frames[frame];
            side.Dye.Picture = side.Look.Dyes[frame];
            side.Figure.Breathe(deltaTime);
            side.Dye.Breathe(deltaTime);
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
                float length = value > 0 ? Mathf.Max(26f, row.Length * share) * grown : 0f;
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
                    tip = hand * (at + NumeralGraphic.Digits(value) * DigitWidth + 36f);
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
