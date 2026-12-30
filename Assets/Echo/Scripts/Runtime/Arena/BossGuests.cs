using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>The bosses that stand ready in a scene, in the order of the journey.</summary>
    public sealed class BossGuests : MonoBehaviour
    {
        [Tooltip("Each has an IBossGuest on it.")]
        [SerializeField] MonoBehaviour[] _guests = new MonoBehaviour[0];

        IBossGuest[] _all;

        public IReadOnlyList<IBossGuest> All => _all ??= _guests.OfType<IBossGuest>().ToArray();

        /// <summary>Whoever is on the ground now, or null.</summary>
        public IBossGuest Here => All.FirstOrDefault(guest => guest.IsHere);
    }
}
