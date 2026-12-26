using UnityEngine;

namespace Echo.Menus
{
    /// <summary>Steps over a grid of things, row by row from the top left. Nobody falls off its edges.</summary>
    public static class GridWalk
    {
        /// <param name="way">x to the right, y up.</param>
        public static int Step(int at, Vector2Int way, int columns, int count)
        {
            int column = Mathf.Clamp(at % columns + way.x, 0, columns - 1);
            int row = Mathf.Clamp(at / columns - way.y, 0, (count - 1) / columns);
            return Mathf.Min(row * columns + column, count - 1);
        }
    }

    /// <summary>Turns a stick that is held into steps: one at once, then more as long as it is held.</summary>
    public sealed class StickSteps
    {
        const float On = 0.6f;
        const float Off = 0.35f;
        const float FirstWait = 0.38f;
        const float NextWait = 0.15f;

        Vector2Int _held;
        float _wait;

        public Vector2Int Tick(Vector2 stick, float deltaTime)
        {
            bool sideways = Mathf.Abs(stick.x) > Mathf.Abs(stick.y);
            float far = sideways ? Mathf.Abs(stick.x) : Mathf.Abs(stick.y);
            if (far < (_held == Vector2Int.zero ? On : Off))
            {
                _held = Vector2Int.zero;
                return Vector2Int.zero;
            }

            Vector2Int way = sideways ? new Vector2Int(stick.x > 0f ? 1 : -1, 0) : new Vector2Int(0, stick.y > 0f ? 1 : -1);
            _wait -= deltaTime;
            if (way == _held && _wait > 0f)
            {
                return Vector2Int.zero;
            }

            _wait = way == _held ? NextWait : FirstWait;
            _held = way;
            return way;
        }
    }
}
