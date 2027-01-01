using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// When the Belfry Stag's echoes are there. From its first peal on one repeats each of its runs from where that began. Out of the
    /// peal itself one stays standing where it rang, and later one stands where the stag ran before: those run together with it, from
    /// two sides, one shortly after the other. And a rake that nobody parried is swung once more.
    /// </summary>
    public sealed partial class StagBrain
    {
        const int Remembers = 8;

        /// <summary>From the side at best; not more than so far off that (degrees). And it doesn't stand in the stag itself (m).</summary>
        const float PairOff = 60f, PairApart = 4f;

        readonly List<Vector2> _ranFrom = new List<Vector2>();
        StagWood.EchoRun _pair;
        int _alone;
        bool _together;
        bool _rakesAgain;

        /// <summary>How often one of its echoes has run together with it.</summary>
        public int Pairs { get; private set; }

        void ForgetEchoes()
        {
            _ranFrom.Clear();
            _pair = null;
            _alone = Pairs = 0;
            _together = false;
            _rakesAgain = true;
        }

        /// <summary>The bells are still: it walks away, and what the world remembers of it stays where it stood. The next thing both do is run.</summary>
        void StepOut(IReadOnlyList<BossTarget> players)
        {
            _rakesAgain = true;
            _pair = _wood.Stand(Position, Forward, SomebodyElse(players));
            _together = _pair != null && _done >= Stage;
            if (_pair != null)
            {
                _events.Add(new StagEvent(StagEventKind.Parted, Position));
            }
        }

        /// <summary>It begins to scrape: an echo scrapes with it, if one waits already or if it is time for one again.</summary>
        void Pair(IReadOnlyList<BossTarget> players)
        {
            if (_pair == null || !_pair.Used || !_pair.Waits)
            {
                _pair = null;
                int whom = SomebodyElse(players);
                if (_done == 0 || _alone < Of(_config.PairAfter, _done - 1) || !_lastSeen.TryGetValue(whom, out Vector2 stands) || !PlaceFor(stands, out Vector2 at))
                {
                    return;
                }

                _pair = _wood.Stand(at, (stands - at).normalized, whom);
                if (_pair == null)
                {
                    return;
                }

                _events.Add(new StagEvent(StagEventKind.Parted, at));
            }

            _pair.Hunts = SomebodyElse(players);
        }

        /// <summary>It runs: one that waits for it comes in after it has struck. Otherwise this run comes once more.</summary>
        void Remember(IReadOnlyList<BossTarget> players)
        {
            _ranFrom.Add(Position);
            if (_ranFrom.Count > Remembers)
            {
                _ranFrom.RemoveAt(0);
            }

            if (_done == 0)
            {
                return;
            }

            if (!IsLured && _pair != null && _pair.Used && _pair.Waits)
            {
                float after = Strikes(Position, _targetId) + _config.PairBeat - Strikes(_pair.From, _pair.Hunts);
                _wood.Join(_pair, Mathf.Max(_config.AimLock + 0.1f, after));
                _pair = null;
                _together = false;
                _alone = 0;
                Pairs++;
                return;
            }

            // The echo doesn't know the posts: it runs through where one catches the stag.
            _alone++;
            _wood.Again(Position, Forward, Mathf.Max(1f, _runLeft + BrakeWay));
        }

        /// <summary>
        /// No echo strikes anybody at the same moment as the stag itself, for nobody can answer both. One that would holds on before it sets
        /// off, or with its rack drawn back.
        /// </summary>
        void KeepApart(IReadOnlyList<BossTarget> players)
        {
            for (int i = 0; i < StagWood.MostEchoes; i++)
            {
                StagWood.EchoRun echo = _wood.Echo(i);
                echo.Held = false;
                foreach (BossTarget player in players)
                {
                    float its = player.Alive ? _wood.TimeUntil(echo, player.Position) : -1f;
                    float own = its >= 0f ? Mathf.Max(TimeToRack(player.Position), TimeToHeavy(player.Position)) : -1f;
                    echo.Held |= own >= 0f && Mathf.Abs(own - its) < _config.EchoApart;
                }
            }
        }

        /// <summary>How long a run from there takes until it strikes them.</summary>
        float Strikes(Vector2 from, int whom) => _lastSeen.TryGetValue(whom, out Vector2 at) ? Mathf.Max(0f, (at - from).magnitude - _config.RunReach) / _config.RunSpeed : 0f;

        /// <summary>Every other rake that nobody parried, and the first after each peal.</summary>
        void RememberRake()
        {
            if (Attack != StagAttack.Rake || !HasTricks)
            {
                return;
            }

            if (_rakesAgain)
            {
                _wood.RakeAgain(Position, Forward);
            }

            _rakesAgain = !_rakesAgain;
        }

        /// <summary>Whom its echo is for: not the one it runs at itself, unless there is nobody else.</summary>
        int SomebodyElse(IReadOnlyList<BossTarget> players)
        {
            for (int i = 0; i < players.Count; i++)
            {
                BossTarget other = players[(_cursor + i) % players.Count];
                if (other.Alive && other.Id != _targetId)
                {
                    return other.Id;
                }
            }

            return _targetId;
        }

        /// <summary>One of the places where its runs began, so that the two lines cross at whoever stands there.</summary>
        bool PlaceFor(Vector2 stands, out Vector2 best)
        {
            float least = PairOff;
            best = default;
            foreach (Vector2 at in _ranFrom)
            {
                float off = Mathf.Abs(Vector2.Angle(at - stands, Position - stands) - 90f);
                if ((at - stands).magnitude >= _config.PairLeast && (at - Position).magnitude >= PairApart && off < least)
                {
                    least = off;
                    best = at;
                }
            }

            return least < PairOff;
        }
    }
}
