using System;
using System.Collections.Generic;
using Echo.UI;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The panel with which one calls foes and bosses into the ring. It stays open after a foe was called, and shuts once a boss comes.
    /// </summary>
    public sealed class CallPanel : StonePanel
    {
        const int Columns = 3, MostAtOnce = 5;

        static readonly string[] Tools = { "Send away", "Fill echoes", "All whole" };

        [SerializeField] RingCaller _ring;

        int _count = 1;

        /// <summary>How many come at one press.</summary>
        public int Count => _count;

        /// <summary>For tests: where things stand on it, counted from the top left.</summary>
        public int CellOfFoe(int foe) => MostAtOnce + foe;
        public int CellOfBoss(int boss) => MostAtOnce + _ring.Foes.Count + boss;
        public int CellOfTool(int tool) => MostAtOnce + _ring.Foes.Count + _ring.Bosses.Count + tool;

        void Choose(int count)
        {
            _count = count;
            Answer(true);
        }

        void CallBoss(int boss)
        {
            Answer(true);
            Close();
            _ring.CallBoss(boss);
        }

        void Use(int tool)
        {
            Answer(true);
            switch (tool)
            {
                case 0:
                    _ring.SendAway();
                    break;
                case 1:
                    _ring.FillEchoes();
                    break;
                default:
                    _ring.MakeWhole();
                    break;
            }
        }

        // ---- What stands on it -------------------------------------------------------------------------------------------

        protected override int First => _count - 1;

        protected override bool IsChosen(int cell) => cell == _count - 1;

        protected override void Draw()
        {
            int foes = _ring.Foes.Count, bosses = _ring.Bosses.Count;
            var cells = new List<int> { MostAtOnce };
            var columns = new List<int> { MostAtOnce };
            var gaps = new HashSet<int>();
            AddRows(cells, columns, gaps, foes);
            AddRows(cells, columns, gaps, bosses);
            AddRows(cells, columns, gaps, Tools.Length);
            gaps.Add(cells.Count);
            cells.Add(1);
            columns.Add(1);
            Lay("Call Panel", cells.ToArray(), columns.ToArray(), gaps);
        }

        static void AddRows(List<int> cells, List<int> columns, HashSet<int> gaps, int count)
        {
            if (count > 0)
            {
                gaps.Add(cells.Count);
            }

            for (int left = count; left > 0; left -= Columns)
            {
                cells.Add(Mathf.Min(left, Columns));
                columns.Add(Columns);
            }
        }

        protected override void Fill(Cell cell, int index, float width)
        {
            int foe = index - MostAtOnce, boss = foe - _ring.Foes.Count, tool = boss - _ring.Bosses.Count;
            if (foe < 0)
            {
                var number = new TimeNumerals(cell.Root, "Number", 28f);
                number.ShowNumber(index + 1, InkUi.Cream);
                cell.Words = number.Root.GetComponentInChildren<NumeralGraphic>();
                cell.Press = () => Choose(index + 1);
                return;
            }

            if (tool >= Tools.Length)
            {
                FillBack(cell, width);
                return;
            }

            string words = boss < 0 ? _ring.Foes[foe].Name : tool < 0 ? _ring.Bosses[boss].Title : Tools[tool];
            cell.Words = SymbolNames.Write(cell.Root, words, InkUi.Cream, 0f, 0f, width - 14f, 25);
            cell.Press = boss < 0 ? () => Answer(_ring.CallFoe(foe, _count) > 0) : tool < 0 ? () => CallBoss(boss) : (Action)(() => Use(tool));
        }
    }
}
