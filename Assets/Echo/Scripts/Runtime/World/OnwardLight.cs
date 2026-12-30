using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// For a guard who holds no piece of the crown: once the guard has fallen and the way on is open, the pull of the pieces the
    /// party carries already shows itself (<see cref="CrownPull"/>), and its small light flies ahead to the way out.
    /// </summary>
    public sealed class OnwardLight : MonoBehaviour
    {
        [SerializeField] StageExit _exit;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("The ground at the way out.")]
        [SerializeField] Vector3 _to;

        [Tooltip("The way is open so long before it flies (s): first one looks up.")]
        [Min(0f)] [SerializeField] float _after = 0.8f;

        float _open;

        /// <summary>It has flown. Once is enough: whoever needs it again gets the sign and the arrows of the way out.</summary>
        public bool HasFlown { get; private set; }

        public Vector3 To => _to;

        void Update()
        {
            if (HasFlown || GamePause.IsPaused || StageTravel.IsTravelling || !_exit.IsOpen)
            {
                return;
            }

            _open += Time.deltaTime;
            PlayerController from = _open >= _after ? Hindmost(_joinManager.Players, _to) : null;
            if (from != null)
            {
                HasFlown = true;
                CrownPull.Fly(from.transform.position, _to);
            }
        }

        /// <summary>Whoever is farthest from the way out and on their feet: from there it flies past everybody else. Null: nobody is.</summary>
        static PlayerController Hindmost(IReadOnlyList<PlayerController> players, Vector3 to)
        {
            PlayerController hindmost = null;
            float farthest = -1f;
            foreach (PlayerController player in players)
            {
                float far = player == null || player.IsDead ? -1f : (player.transform.position - to).sqrMagnitude;
                if (far > farthest)
                {
                    farthest = far;
                    hindmost = player;
                }
            }

            return hindmost;
        }
    }
}
