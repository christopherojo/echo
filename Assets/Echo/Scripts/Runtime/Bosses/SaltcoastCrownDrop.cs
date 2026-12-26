using System;
using Echo.Level;
using Echo.Menus;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Bosses
{
    /// <summary>The Guard-lord's and the Mirror Ray's piece of the crown, which stands in their scenes from the start. See <see cref="CrownPiece"/>.</summary>
    public sealed class SaltcoastCrownDrop : MonoBehaviour, IStageWork
    {
        const float Delay = 0.8f;

        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("What stood here before there was a real piece; never shown.")]
        [SerializeField] Transform _visual;

        [SerializeField] float _pickupRadius = 2.15f;

        [Tooltip("Not used any more; the scene builder still fills it in.")]
        [SerializeField] string _pickupLabel;

        CrownPiece _piece;

        /// <summary>Its boss has fallen and nobody has it yet.</summary>
        public bool IsDropped => _piece != null && _piece.State.Phase != CrownPiecePhase.Hidden && !_piece.IsTaken;
        public bool IsCollected => _piece != null && _piece.IsTaken;

        public event Action Collected;

        void Awake()
        {
            if (_visual != null)
            {
                _visual.gameObject.SetActive(false);
            }

            int number = SceneManager.GetActiveScene().name == SceneNames.SaltPans ? 3 : 2;
            _piece = CrownPiece.On(gameObject, number, _pickupRadius, () => _joinManager != null ? _joinManager.Players : null);
            _piece.Taken += () => Collected?.Invoke();
        }

        /// <param name="fallen">Where the boss is; the piece rises beside it, towards the players.</param>
        /// <param name="delay">At least this long from now (s): until its body is out of the way.</param>
        public void DropAt(Vector3 fallen, float delay = Delay)
        {
            if (IsCollected)
            {
                return;
            }

            transform.position = CrownPiece.Beside(fallen, _joinManager != null ? _joinManager.Players : null);
            _piece.Call(delay);
        }

        /// <summary>Only that somebody has it: where it lies otherwise its court says (<see cref="LeftAt"/>).</summary>
        public int Done => IsCollected ? 1 : 0;

        public void SetDone(int done)
        {
            _piece.Gone();
        }

        /// <summary>It hangs there already: its boss fell before the party left the game, and nobody took it.</summary>
        public void LeftAt(Vector3 fallen)
        {
            transform.position = CrownPiece.Beside(fallen, _joinManager != null ? _joinManager.Players : null);
            _piece.Stand();
        }

        public void ResetDrop() => _piece?.Hide();

        /// <summary>Takes it at once (for tests).</summary>
        public void Collect() => _piece.Take();
    }
}
