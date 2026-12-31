using System;
using System.Collections.Generic;
using Echo.Session;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The numbers of three or four on the page between two stages: a column for each under their mask, a row for each thing that is
    /// compared, the best of a row in gold with a blossom beside it, and below how many rows each of them won.
    /// </summary>
    public sealed class PartyNumbers : MonoBehaviour
    {
        const float Pictures = -560f;
        const float Column = 270f;
        const float TopRow = 322f;
        const float RowHeight = 74f;
        const float CountTime = 0.55f;
        const float RowStep = 0.12f;
        const float FirstRow = 0.45f;

        static readonly (Func<PlayerStageStats, int> Of, bool Lower)[] Feats =
        {
            (one => one.DamageDone, false),
            (one => one.DamageTaken, true),
            (one => one.EnemiesBeaten, false),
            (one => one.TimesDown, true),
            (one => one.Parries, false),
            (one => one.Finds, false),
            (one => one.LongestStreak, false),
        };

        readonly List<int> _players = new List<int>();
        readonly List<ReadyMark> _marks = new List<ReadyMark>();
        readonly List<(NumeralGraphic Number, int Row, int Value)> _counts = new List<(NumeralGraphic, int, int)>();

        /// <summary>Whose columns there are, from left to right.</summary>
        public IReadOnlyList<int> Players => _players;

        /// <param name="pictures">One for each <see cref="StageFeat"/>, in its order.</param>
        public static PartyNumbers Create(Transform page, StageStatsSnapshot snapshot, IReadOnlyList<Sprite> pictures)
        {
            PartyNumbers numbers = InkUi.Child<PartyNumbers>("Party Numbers", page);
            InkUi.Stretch(numbers);
            numbers.Draw(snapshot, pictures);
            return numbers;
        }

        void Draw(StageStatsSnapshot snapshot, IReadOnlyList<Sprite> pictures)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            for (int i = 0; i < snapshot.Players.Length; i++)
            {
                if (snapshot.Players[i].Participated)
                {
                    _players.Add(i);
                }
            }

            bool named = SymbolNames.Shown;
            for (int row = 0; row < Feats.Length; row++)
            {
                float y = TopRow - row * RowHeight, size = named ? 50f : 62f;
                InkUi.Picture($"{(StageFeat)row}", transform, pictures[row], InkUi.Cream, Pictures, named ? y + 9f : y, size, size);
                if (named)
                {
                    SymbolNames.Write(transform, StageSummaryPanel.Names[row], InkUi.Cream, Pictures, y - 26f, 210f, 19);
                }
            }

            int winner = snapshot.OverallWinner();
            for (int column = 0; column < _players.Count; column++)
            {
                int player = _players[column];
                PlayerStageStats stats = snapshot.Players[player];
                float x = PlaceOf(column);
                Color light = stats.Color;
                light.a = player == winner ? 0.3f : 0.13f;
                InkUi.Picture("Light", transform, glyphs.Glow, light, x, 40f, 420f, 980f);
                InkUi.Picture($"Player {player + 1}", transform, glyphs.Guard, stats.Color, x, TopRow + 98f, 104f, 104f);
                for (int row = 0; row < Feats.Length; row++)
                {
                    bool best = snapshot.Leader(Feats[row].Of, Feats[row].Lower) == player;
                    float y = TopRow - row * RowHeight;
                    _counts.Add((Write(glyphs, x, y, 52f, best ? InkUi.Gold : Color.Lerp(InkUi.Cream, stats.Color, 0.16f)), row, Feats[row].Of(stats)));
                    if (best)
                    {
                        InkUi.Picture("Best", transform, glyphs.Blossom, InkUi.Gold, x + 98f, y, 40f, 40f);
                    }
                }

                _marks.Add(ReadyMark.Create(transform, stats.Color, x, -470f, 84f));
            }
        }

        float PlaceOf(int column) => Pictures * 0.5f + 120f + (column - (_players.Count - 1) * 0.5f) * Column + 160f;

        NumeralGraphic Write(EchoGlyphs glyphs, float x, float y, float height, Color color)
        {
            NumeralGraphic number = InkUi.Child<NumeralGraphic>("Count", transform);
            InkUi.Place(number, x, y, 10f, height);
            number.Init(glyphs.Numerals, 0.5f);
            number.color = color;
            return number;
        }

        /// <summary>What that player's button does now.</summary>
        public void Show(int player, bool ready, bool here, PadInHand onPad, float deltaTime)
        {
            int column = _players.IndexOf(player);
            if (column >= 0)
            {
                _marks[column].Show(deltaTime, 1f, ready, here, onPad, 0f);
            }
        }

        /// <param name="time">Since the page came (s): the numbers count up, one row after the other.</param>
        public void Tick(float time)
        {
            foreach ((NumeralGraphic number, int row, int value) in _counts)
            {
                float share = InkUi.Out(InkUi.Part(time, FirstRow + row * RowStep, CountTime));
                number.Value = Mathf.RoundToInt(value * share);
                InkUi.Fade(number, InkUi.Part(time, FirstRow + row * RowStep, 0.2f));
            }
        }
    }
}
