using System;
using UnityEngine;

namespace Echo.Training
{
    /// <summary>
    /// The cells of a panel in rows that need not be equally long. One goes from cell to cell with a stick or keys: sideways within a
    /// row, up and down to the cell that is nearest above or below. Nobody falls off its edges.
    /// </summary>
    public sealed class PanelRows
    {
        readonly int[] _cells;
        readonly int[] _columns;

        /// <param name="cells">How many cells each row has; a row with none is left out.</param>
        /// <param name="columns">Into how many equal parts each row is divided: more than its cells if it isn't full.</param>
        public PanelRows(int[] cells, int[] columns)
        {
            if (cells.Length != columns.Length)
            {
                throw new ArgumentException("Every row needs both numbers.", nameof(columns));
            }

            _cells = cells;
            _columns = columns;
            foreach (int row in cells)
            {
                Count += Mathf.Max(0, row);
            }
        }

        public int Count { get; }

        public (int Row, int Column) Of(int cell)
        {
            int row = 0;
            while (row < _cells.Length - 1 && cell >= _cells[row])
            {
                cell -= _cells[row];
                row++;
            }

            return (row, cell);
        }

        /// <summary>The middle of a cell from the left edge, as a share of the row.</summary>
        public float Across(int row, int column) => (column + 0.5f) / Mathf.Max(1, _columns[row]);

        /// <param name="way">x to the right, y up.</param>
        public int Step(int at, Vector2Int way)
        {
            (int row, int column) = Of(at);
            column = Mathf.Clamp(column + way.x, 0, Mathf.Max(0, _cells[row] - 1));
            float across = Across(row, column);
            int next = row;
            for (int left = Mathf.Abs(way.y); left > 0; left--)
            {
                int to = next - Math.Sign(way.y);
                while (to >= 0 && to < _cells.Length && _cells[to] <= 0)
                {
                    to -= Math.Sign(way.y);
                }

                next = to >= 0 && to < _cells.Length ? to : next;
            }

            if (next != row)
            {
                row = next;
                column = 0;
                for (int i = 1; i < _cells[row]; i++)
                {
                    column = Mathf.Abs(Across(row, i) - across) < Mathf.Abs(Across(row, column) - across) ? i : column;
                }
            }

            int first = 0;
            for (int i = 0; i < row; i++)
            {
                first += _cells[i];
            }

            return first + column;
        }
    }
}
