using Echo.Bosses;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One lever, struck once. Getting to it is the work.</summary>
    public sealed class LeverSeal : Seal
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] WinchLever _lever;
        [SerializeField] string _hint = "";

        bool _done;

        public override bool IsDone => _done;

        public override string Hint =>
            PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.HintRange * _config.HintRange) ? _hint : "";

        void Awake()
        {
            _lever.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_lever != null)
            {
                _lever.Struck -= OnStruck;
            }
        }

        void OnStruck(WinchLever lever)
        {
            _done = true;
            lever.IsDown = true;
        }
    }
}
