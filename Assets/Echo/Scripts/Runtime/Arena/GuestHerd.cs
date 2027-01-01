using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Session;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The small foes that help a boss against two and more, away from its own ground: called and run over as <see cref="StagArena"/>,
    /// <see cref="RamArena"/> and <see cref="KilnArena"/> do it at home. They leave no memory: a guest can be called as often as one likes.
    /// </summary>
    public sealed class GuestHerd : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Enemy _kind;
        [SerializeField] Vector3[] _places = new Vector3[0];

        [Tooltip("So many the first time, one more each time after that.")]
        [Min(0)] [SerializeField] int _first = 2;

        [Tooltip("What the boss does to one of them that is in its way.")]
        [Min(0f)] [SerializeField] float _trample = 60f;
        [SerializeField] Material _shards;

        BossHerd _herd;
        BelfryStag _stag;
        ClockhornRam _ram;
        KilnPangolin _pangolin;
        int _calls;

        public IReadOnlyList<Enemy> Living => _herd.Living;

        bool IsBeaten => _stag != null ? _stag.IsBeaten : _ram != null ? _ram.IsFolded : _pangolin.IsFolded;

        void Awake()
        {
            _herd = new BossHerd(_kind, _places, _shards);
            _stag = GetComponentInChildren<BelfryStag>();
            _ram = GetComponentInChildren<ClockhornRam>();
            _pangolin = GetComponentInChildren<KilnPangolin>();
        }

        void OnEnable()
        {
            if (_stag != null)
            {
                _stag.Happened += Follow;
            }

            if (_ram != null)
            {
                _ram.Happened += Follow;
            }

            if (_pangolin != null)
            {
                _pangolin.Happened += Follow;
            }
        }

        void OnDisable()
        {
            if (_stag != null)
            {
                _stag.Happened -= Follow;
            }

            if (_ram != null)
            {
                _ram.Happened -= Follow;
            }

            if (_pangolin != null)
            {
                _pangolin.Happened -= Follow;
            }
        }

        public void Dismiss() => _herd.Dismiss();

        void Follow(StagEvent one)
        {
            if (one.Kind == StagEventKind.Launch)
            {
                _herd.NextRun();
            }
            else if (one.Kind == StagEventKind.Pealed)
            {
                // Its echoes run with it: with them and the wings together there would be too many bodies.
                Call(1, oneMore: true);
            }
        }

        void Follow(RamEvent one)
        {
            if (one.Kind == RamEventKind.Launch)
            {
                _herd.NextRun();
            }
        }

        void Follow(PangolinEvent one)
        {
            if (one.Kind == PangolinEventKind.Launch)
            {
                _herd.NextRun();
            }
            else if (one.Kind == PangolinEventKind.PourRuns && _calls < _pangolin.Brain.Stage)
            {
                _calls = _pangolin.Brain.Stage;

                // Where its echoes roll they take the place of some of them: never more than two bodies besides it.
                int count = _pangolin.Brain.Tricks > 0f ? Mathf.Min(_places.Length, PangolinEchoes.Most - _calls) : _places.Length;
                if (count > 0)
                {
                    Call(count, oneMore: false);
                }
            }
        }

        void Call(int count, bool oneMore)
        {
            int players = _joinManager.Players.Count;
            if (!Difficulty.Together(players))
            {
                return;
            }

            _herd.Call(count, _joinManager.Players, oneMore ? BossHerd.OneMore(players) : 0);
            foreach (Enemy one in _herd.Living)
            {
                one.GivesMemory = false;
            }
        }

        void LateUpdate()
        {
            _herd.ForgetDead();
            if (IsBeaten)
            {
                if (_herd.Living.Count > 0)
                {
                    _herd.Dismiss();
                }

                return;
            }

            if (_stag != null)
            {
                _stag.Brain.Wood.Room = Mathf.Max(1, 2 - _herd.Living.Count);
            }

            if (_pangolin != null)
            {
                _pangolin.Brain.Crowd = _herd.Living.Count;
            }

            if (_stag != null && _stag.Brain.Phase == StagPhase.Run)
            {
                _herd.Trample(_stag.Brain.Position, _stag.Brain.Forward, _stag.Config.RackReach, _stag.Config.RunHalfWidth, _trample);
            }
            else if (_ram != null)
            {
                Watch(_ram.Brain);
            }
            else if (_pangolin != null && _pangolin.Brain.Phase == PangolinPhase.Roll && !_pangolin.Brain.Digs && !_pangolin.Brain.IsInAir)
            {
                PangolinConfig config = _pangolin.Config;
                _herd.Trample(_pangolin.Brain.Position, _pangolin.Brain.Forward, config.BallRadius + 0.5f, config.BallRadius, _trample);
            }
        }

        /// <summary>At home its calves come after each avalanche. Here there is none; they come where it would have been.</summary>
        void Watch(RamBrain brain)
        {
            if (_calls < brain.Avalanches)
            {
                _calls = brain.Avalanches;
                Call(brain.HasEcho ? 1 : _first + _calls - 1, oneMore: !brain.HasEcho);
            }

            if (brain.Phase == RamPhase.Drive)
            {
                _herd.Trample(brain.Position, brain.Forward, _ram.Config.HornReach, _ram.Config.RunHalfWidth, _trample);
            }
        }
    }
}
