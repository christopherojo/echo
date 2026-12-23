using Echo.Bosses;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>Tells whoever stands before a barred gate what is wrong with it, until its winch has been turned.</summary>
    public sealed class BarredGate : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Winch _winch;

        [Tooltip("In front of the gate: x min, z min, width, depth.")]
        [SerializeField] Rect _area;

        [SerializeField] Caption _message;
        [SerializeField] string _words = "";

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            bool read = !_winch.IsTurned && PartyFight.Anyone(_joinManager.Players, at => _area.Contains(new Vector2(at.x, at.z)));
            if (read && _message.Shown.Length == 0)
            {
                _message.Show(_words);
            }
            else if (!read && _message.Shown == _words)
            {
                _message.Show("");
            }
        }
    }
}
