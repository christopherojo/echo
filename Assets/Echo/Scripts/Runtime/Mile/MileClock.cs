using Echo.Session;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// The clock of the course, large in the world: one line for each player in their colour, and over them in violet the time the courier
    /// runs for. One hangs at the start, one at the bell, and one goes along with the runners from place to place.
    /// </summary>
    public sealed class MileClock : MonoBehaviour
    {
        static readonly Color Violet = new Color(0.8f, 0.62f, 1f);

        [Tooltip("The courier's line, then one for each player, from the top down.")]
        [SerializeField] WorldNumber _courier;
        [SerializeField] WorldNumber[] _lines = new WorldNumber[PlayerDeviceRoster.MaxPlayers];

        [Tooltip("Where it may hang; with more than one it goes along with the runners.")]
        [SerializeField] Vector3[] _along = System.Array.Empty<Vector3>();

        [Tooltip("How far apart the lines hang, across and down (m).")]
        [SerializeField] Vector2 _apart = new Vector2(2.6f, 0.9f);

        int _shown = -1;

        public Vector3[] Along => _along;

        /// <summary>Two hang one under the other; three and four in two columns. The courier's time hangs over them.</summary>
        public void Arrange(int players)
        {
            if (players == _shown)
            {
                return;
            }

            _shown = players;
            int columns = players > 2 ? 2 : 1, rows = (players + columns - 1) / columns;
            for (int i = 0; i < _lines.Length; i++)
            {
                float across = columns > 1 ? (i % columns - 0.5f) * _apart.x : 0f;
                _lines[i].transform.localPosition = new Vector3(across, ((rows - 1) * 0.5f - i / columns) * _apart.y, 0f);
            }

            _courier.transform.localPosition = Vector3.up * ((rows - 1) * 0.5f + 1.05f) * _apart.y;
        }

        /// <summary>Hangs where whoever is at this place sees it.</summary>
        public void Follow(Vector3 runner)
        {
            if (_along.Length < 2)
            {
                return;
            }

            int nearest = 0;
            for (int i = 1; i < _along.Length; i++)
            {
                nearest = (_along[i] - runner).sqrMagnitude < (_along[nearest] - runner).sqrMagnitude ? i : nearest;
            }

            transform.position = _along[nearest];
        }

        public void ShowCourier(float time) => _courier.ShowTime(time, Violet);

        public void Show(int player, float time, bool faint)
        {
            if (player < 0 || player >= _lines.Length)
            {
                return;
            }

            Color color = PracticeCheer.ColourOf(player);
            _lines[player].ShowTime(time, faint ? Color.Lerp(color, new Color(0.35f, 0.33f, 0.42f), 0.5f) : color);
        }

        public void Hide(int player)
        {
            if (player >= 0 && player < _lines.Length)
            {
                _lines[player].Hide();
            }
        }

        public void HideAll()
        {
            _courier.Hide();
            foreach (WorldNumber line in _lines)
            {
                line.Hide();
            }
        }
    }
}
