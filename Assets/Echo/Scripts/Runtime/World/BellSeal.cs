using System.Linq;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The wreck's bell has to be rung out. Every toll calls another boarding party; whoever is quick may ring again before
    /// the last one is beaten.
    /// </summary>
    public sealed class BellSeal : Seal
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SaltPansConfig _config;
        [SerializeField] StrikeBell _bell;

        [Tooltip("Posts on call: the first toll brings the first of them, and so on.")]
        [SerializeField] GuardPost[] _boarders = new GuardPost[0];

        bool _wiped;

        public TollWork Work { get; private set; }
        public override bool IsDone => Work.IsDone;
        bool Together => _joinManager.Players.Count > 1;

        public override string Hint
        {
            get
            {
                if (!PartyFight.Anyone(_joinManager.Players, at => (at - transform.position).sqrMagnitude < _config.HintRange * _config.HintRange))
                {
                    return "";
                }

                string count = $"{Work.Tolls} of {Work.Needed(Together)}";
                return Work.Tolls == 0 ? "Ring the bell out" : Work.IsStill ? $"Ring it again \u00b7 {count}" : $"Let it swing out \u00b7 {count}";
            }
        }

        void Awake()
        {
            Work = new TollWork(_config);
            _bell.Struck += OnStruck;
        }

        void OnDestroy()
        {
            if (_bell != null)
            {
                _bell.Struck -= OnStruck;
            }
        }

        void OnStruck(StrikeBell bell)
        {
            if (Work.Strike(Together) && !Work.IsDone && Work.Tolls <= _boarders.Length)
            {
                _boarders[Work.Tolls - 1].Call();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            Work.Tick(Time.deltaTime);
            if (PartyFight.EveryoneDown(_joinManager.Players))
            {
                _wiped = true;
            }
            else if (_wiped)
            {
                _wiped = false;
                Work.FallBackTo(_boarders.TakeWhile(post => post.Cleared).Count());
            }
        }
    }
}
