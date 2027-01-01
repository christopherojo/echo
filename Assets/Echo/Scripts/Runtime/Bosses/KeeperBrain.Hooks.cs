using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Second part: he holds on to the two of them. Two hooks on one chain, thrown at both at once; and the chain that ties one to the other,
    /// until they run past him with it between them. For three or four: <c>KeeperBrain.Party</c>.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        /// <summary>One of his two hooks on its way.</summary>
        public struct Hook
        {
            /// <summary>Whom it gets, or -1; and for whom it is: somebody who stands in the way of the chain is caught in their place.</summary>
            public int Id;
            public int Meant;
            public Vector2 Aim;
            public float LandsAt;
            public bool Landed;
            public bool Parried;

            /// <summary>It has them: he hauls them in.</summary>
            public bool Caught;
        }

        /// <summary>The right one and the left one; and for whom each is when he throws once more.</summary>
        readonly Hook[] _hooks = new Hook[4];
        readonly List<KeeperTie> _ties = new List<KeeperTie>();
        readonly Dictionary<int, List<(float Time, Vector2 At)>> _paths = new Dictionary<int, List<(float, Vector2)>>();
        KeeperTie _lastTie = new KeeperTie(-1, -1);
        int _onTheirOwn = -1;
        float _throwsAgain;
        bool _hasThrown;
        float _clock;
        float _tieLeft;
        float _tieRest;
        float _bothRest;
        float _rakeRest;
        readonly Vector2[] _rakeTo = new Vector2[2];
        bool _seesChain;
        KeeperAct? _plan;

        /// <summary>The hook in his right hand (0) or his left (1): where it flies now, or lands next.</summary>
        public Hook HookAt(int index) => _hasThrown && _hooks[index + 2].Id >= 0 ? _hooks[index + 2] : _hooks[index];

        /// <summary>For three or four he throws once more, and those land after so long (s). 0: only once.</summary>
        public float ThrowsAgain => _throwsAgain;

        /// <summary>The hook in this hand has landed and is needed once more: struck aside or not, it comes back.</summary>
        public bool HandThrowsAgain(int index) => !_hasThrown && _hooks[index + 2].Id >= 0;

        /// <summary>His chains between them: one, or two for three and four of them.</summary>
        public IReadOnlyList<KeeperTie> Ties => _ties;

        /// <summary>His chain runs from one of them to the other, or alone to their own echo.</summary>
        public bool IsTied => _ties.Count > 0;

        /// <summary>The first of them, or the last there was.</summary>
        KeeperTie FirstTie => IsTied ? _ties[0] : _lastTie;

        /// <summary>How long it is now (m), and between which places it runs.</summary>
        public float TieLength => FirstTie.Length;
        public Vector2 TieFrom => FirstTie.From;
        public Vector2 TieTo => FirstTie.To;

        /// <summary>How tight it is: 1 and it holds them.</summary>
        public float TieTight => IsTied ? FirstTie.Tight : 0f;

        /// <summary>It is an echo at the other end.</summary>
        public bool TiedToEcho => IsTied && FirstTie.ToEcho;

        /// <summary>Who hangs on it: two of them, or one and nobody (-1).</summary>
        public int TiedA => FirstTie.A;
        public int TiedB => FirstTie.B;

        static Hook NoHook => new Hook { Id = -1, Meant = -1 };

        void NoHooks()
        {
            for (int i = 0; i < _hooks.Length; i++)
            {
                _hooks[i] = NoHook;
            }

            _throwsAgain = 0f;
            _hasThrown = false;
        }

        void ClearHooks()
        {
            NoHooks();
            _ties.Clear();
            _paths.Clear();
            _tieLeft = _bothRest = 0f;
            _tieRest = 5f;
            _rakeRest = 4f;
            _seesChain = false;
            _plan = null;
        }

        bool IsAttackOfHooks => Act == KeeperAct.Both || Act == KeeperAct.Dance || Act == KeeperAct.Snatch || Act == KeeperAct.Spin || Act == KeeperAct.Fetch;

        void StalkWithHooks(in BossTarget target, float dt)
        {
            if (_seesChain)
            {
                _seesChain = false;
                Attack(KeeperAct.Hop);
                Say(KeeperEventKind.Hopped);
                return;
            }

            float away = (Flat(target) - Position).magnitude;
            if (Wanted == null && (_plan == KeeperAct.Fetch && !IsForFetching(away) || _plan == KeeperAct.Rake && !CanRake()))
            {
                _plan = null;
            }

            _plan ??= PlanHooks(target) ?? (Wanted == null ? KeeperAct.Dance : (KeeperAct?)null);
            if (_pause < -2.5f && Wanted == null)
            {
                _plan = KeeperAct.Dance;
            }

            Vector2 off = Flat(target) - Position;
            float far = off.magnitude;
            Vector2 toward = far > 0.01f ? off / far : Forward;
            bool getsAway = GetsAway(far);
            if (HasWiles && _pause <= 0f && _last != KeeperAct.Fetch && Runs(target) && IsForFetching(far) || getsAway)
            {
                // He was after them, and they only run.
                _plan = KeeperAct.Fetch;
            }

            bool can = _plan switch
            {
                null => false,
                KeeperAct.Bind => CanTie(),
                KeeperAct.Both => CanThrow(),
                KeeperAct.Snatch => far < 2.1f * Size,
                KeeperAct.Spin => far < SpinComes,
                KeeperAct.Fetch => (getsAway || IsForFetching(far)) && Vector2.Angle(Forward, off) < 60f,
                KeeperAct.Rake => CanRake(),
                _ => far < DanceNear && Vector2.Angle(Forward, off) < 60f,
            };
            if (_pause <= 0f && can)
            {
                StartHooks(_plan.Value);
                return;
            }

            // He runs, comes close and doesn't stop: up to them to strike, between them to throw, else round them.
            bool rests = _pause > 0f && !Chain.IsRunning;
            Vector2 wish = _plan == KeeperAct.Both && Pair ? Beside()
                : rests ? Flat(target) - toward * (2.6f * Size) + new Vector2(toward.y, -toward.x) * (_sideWay * 2.4f)
                : Flat(target) - toward * (1.6f * Size);
            Vector2 way = wish - Position;
            float speed = Mathf.Min(_config.RunSpeed * (rests && far < 4f ? 0.55f : 1f), way.magnitude / dt);
            Walk(way.sqrMagnitude > 1e-6f ? way.normalized * speed : Vector2.zero, dt);
            Face(far > 4.5f ? Position + way : Flat(target), _config.HooksTurn, dt);
        }

        /// <summary>What he runs for next.</summary>
        KeeperAct? PlanHooks(in BossTarget target)
        {
            bool near = Pair && Nearest() < 9.5f;
            bool leftAlone = _alone[target.Id] > LeavesAlone && Wanted == null;
            float far = (Flat(target) - Position).magnitude, runs = _config.RunSpeed;
            return Pick((KeeperAct.Dance, Gets(far, DanceNear, runs) ? 3f : 0f), (KeeperAct.Both, !leftAlone && _bothRest <= 0f && !OneIsDown && (near || !Pair) && (!Chain.IsRunning || CanThrow()) ? 3.5f : 0f),
                (KeeperAct.Bind, !leftAlone && CanTie() ? Last(IsAlwaysNext()) : 0f), (KeeperAct.Snatch, !Gets(far, 2.1f * Size, runs) ? 0f : Beside(2.4f) > 1 ? 3.5f : 1.3f),
                (KeeperAct.Spin, Gets(far, SpinComes, runs) ? SpinOften(0f) : 0f), (KeeperAct.Fetch, IsForFetching(far) && (Wanted == KeeperAct.Fetch || Runs(target)) ? Wile(KeeperAct.Fetch, 4f) : 0f),
                (KeeperAct.Rake, CanRake() ? Wile(KeeperAct.Rake, Last(3.2f)) : 0f));
        }

        /// <summary>How near to each other the two are who stand nearest (m).</summary>
        float Nearest()
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < _standing.Count; i++)
            {
                for (int k = i + 1; k < _standing.Count; k++)
                {
                    nearest = Mathf.Min(nearest, (Flat(_standing[i]) - Flat(_standing[k])).magnitude);
                }
            }

            return nearest;
        }

        /// <summary>A place from which he reaches two of them; of more than two the one from which he reaches most.</summary>
        Vector2 Beside()
        {
            Vector2 best = Beside(_standing[0], _standing[1]);
            float most = float.MinValue;
            for (int i = 0; Beyond > 0 && i < _standing.Count; i++)
            {
                for (int k = i + 1; k < _standing.Count; k++)
                {
                    Vector2 at = Beside(_standing[i], _standing[k]);
                    float worth = -0.05f * (at - Position).magnitude;
                    foreach (BossTarget player in _standing)
                    {
                        worth += Hookable(player, at) ? 1f : 0f;
                    }

                    if (worth > most)
                    {
                        most = worth;
                        best = at;
                    }
                }
            }

            return best;
        }

        Vector2 Beside(in BossTarget one, in BossTarget other)
        {
            Vector2 middle = (Flat(one) + Flat(other)) * 0.5f, way = Flat(one) - middle, aside = new Vector2(way.y, -way.x).normalized;
            return middle + aside * ((Vector2.Dot(Position - middle, aside) < 0f ? -1f : 1f) * 1.9f);
        }

        /// <summary>The first tie comes soon, and after a while without one it is due.</summary>
        float IsAlwaysNext() => _tieRest < -6f ? 12f : 4f;

        bool CanTie() => !IsTied && _tieRest <= 0f && !OneIsDown;

        /// <summary>A hook for each of two, or both for the only one: they have to be within its reach.</summary>
        bool CanThrow()
        {
            if (_bothRest > 0f || OneIsDown)
            {
                return false;
            }

            int near = 0;
            foreach (BossTarget player in _standing)
            {
                near += Hookable(player, Position) ? 1 : 0;
            }

            return near > 0 && near >= HooksFor;
        }

        int Beside(float distance)
        {
            int count = 0;
            foreach (BossTarget player in _players)
            {
                count += Reaches(player, distance, 180f) ? 1 : 0;
            }

            return count;
        }

        void StartHooks(KeeperAct act)
        {
            _plan = null;
            List<BossTarget> near = null;
            if (act == KeeperAct.Both && Beyond > 0)
            {
                near = _standing.FindAll(one => Hookable(one, Position));
                near.Sort((a, b) => _alone[b.Id].CompareTo(_alone[a.Id]));
            }

            Attack(act);
            if (act == KeeperAct.Fetch)
            {
                NoHooks();
                TryFind(TargetId, out BossTarget who);
                _hooks[0] = new Hook { Id = who.Id, Meant = who.Id, Aim = Flat(who), LandsAt = KeeperMoves.FetchLands };
                return;
            }

            if (act != KeeperAct.Both)
            {
                return;
            }

            _bothRest = 6f;
            NoHooks();
            if (near != null)
            {
                ThrowAt(near);
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                BossTarget at = _standing[Mathf.Min(i, _standing.Count - 1)];
                _hooks[i] = new Hook { Id = at.Id, Meant = at.Id, Aim = Flat(at), LandsAt = KeeperMoves.BothLands + (Pair ? 0f : i * _config.BothApart) };
            }

            // The right hook for whoever stands further right.
            if (Pair && Vector2.Dot(_hooks[0].Aim - Position, Right) < Vector2.Dot(_hooks[1].Aim - Position, Right))
            {
                (_hooks[0], _hooks[1]) = (_hooks[1], _hooks[0]);
            }
        }

        void TickHooks(float dt)
        {
            bool found = TryFind(TargetId, out BossTarget target);
            switch (Act)
            {
                case KeeperAct.Break:
                    if (Passed(KeeperMoves.BreakChange))
                    {
                        Say(KeeperEventKind.PoleBroke);
                    }

                    SayGrown();
                    if (Time >= KeeperMoves.Break)
                    {
                        Stalk(0f);
                    }

                    break;
                case KeeperAct.Both:
                case KeeperAct.Fetch:
                    TickHooksOut(dt);
                    break;
                case KeeperAct.Rake:
                    TickRake(dt);
                    break;
                case KeeperAct.Dance:
                    TickDance(target, found, dt);
                    break;
                case KeeperAct.Spin:
                    TickSpin(target, found, dt);
                    break;
                case KeeperAct.Snatch:
                    if (Passed(KeeperMoves.SnatchFrom))
                    {
                        Say(KeeperEventKind.Came);
                    }

                    if (During(new Vector2(KeeperMoves.SnatchFrom, KeeperMoves.SnatchTo)))
                    {
                        foreach (BossTarget player in _players)
                        {
                            if (Reaches(player, _config.Snatch.Reach, 180f) && player.Position.y < _config.SnatchHigh)
                            {
                                Catch(player, KeeperBlow.Snatch, 0, Flat(player) - Position);
                            }
                        }
                    }

                    EndsAfter(KeeperMoves.SnatchTo, _config.Snatch.After);
                    break;
                case KeeperAct.Bind:
                    if (found)
                    {
                        Face(Between(), _config.HooksTurn * 0.5f, dt);
                    }

                    if (Passed(KeeperMoves.BindAt) && !OneIsDown && _standing.Count > 0)
                    {
                        Tie();
                    }

                    if (HasWiles && IsTied && Time >= KeeperMoves.BindAt + 0.35f)
                    {
                        // Tied together they have him at them at once; and as long as he is busy they can take his legs away.
                        Stalk(0f);
                        _pause = 0f;
                        return;
                    }

                    EndsAfter(KeeperMoves.BindAt + 0.05f, 0.6f);
                    break;
                case KeeperAct.Hop:
                    if (Time >= KeeperMoves.Hop)
                    {
                        Stalk(0f);
                    }

                    break;
            }
        }

        // ---- One for each ---------------------------------------------------------------------------------------------------

        /// <summary>One for each of them, or one far out for somebody who runs.</summary>
        void TickHooksOut(float dt)
        {
            bool fetches = Act == KeeperAct.Fetch;
            LanternKeeperConfig.Blow blow = fetches ? _config.Fetch : _config.Both;
            float flies = fetches ? KeeperMoves.FetchFlies : KeeperMoves.HookFlies;
            Face(fetches ? _hooks[0].Aim : Between(), _config.HooksTurn * 0.4f, dt);
            float last = 0f;
            int parried = 0, thrown = 0;
            _hasThrown |= _throwsAgain > 0f && Time >= KeeperMoves.BothLands + KeeperMoves.BothBack;
            for (int i = 0; i < _hooks.Length; i++)
            {
                if (_hooks[i].Id >= 0 && Time < _hooks[i].LandsAt - flies)
                {
                    _hooks[i].Id = FirstInTheWay(_hooks[i].Meant);
                }

                if (_players.Count > 2 && _hooks[i].Id >= 0 && !_hooks[i].Landed && !Stands(_hooks[i].Id))
                {
                    // Down before it came: he keeps that one in his hand.
                    _hooks[i] = NoHook;
                }

                if (_hooks[i].Id < 0)
                {
                    continue;
                }

                last = Mathf.Max(last, _hooks[i].LandsAt);
                thrown++;
                parried += _hooks[i].Parried ? 1 : 0;
                if (!TryFind(_hooks[i].Id, out BossTarget player))
                {
                    continue;
                }

                if (player.Alive && Time < _hooks[i].LandsAt - _config.BothAims)
                {
                    _hooks[i].Aim = Flat(player);
                }

                if (Passed(_hooks[i].LandsAt - flies))
                {
                    Say(KeeperEventKind.HooksThrown, _hooks[i].Aim, i % 2);
                }

                if (Passed(_hooks[i].LandsAt))
                {
                    _hooks[i].Landed = true;
                    Vector2 off = _hooks[i].Aim - Position;

                    // Two chains that meet the same one strike them once.
                    bool alone = !Array.Exists(_hooks, one => one.Id == player.Id && one.Caught && one.LandsAt == _hooks[i].LandsAt);
                    if (alone && player.Alive && (Flat(player) - _hooks[i].Aim).magnitude <= _config.BothHalf && off.magnitude <= blow.Reach + BodyReach)
                    {
                        _hooks[i].Caught = true;
                        Catch(player, fetches ? KeeperBlow.Fetch : KeeperBlow.Hook, i, fetches || HasWiles ? -off : off);
                    }
                }
            }

            // Whoever parries does so in the same step or just after it.
            if (Time < last + 0.04f)
            {
                return;
            }

            if (parried > 0)
            {
                bool all = parried >= thrown && !fetches && (thrown < 2 || !Pair || _hooks[0].Id != _hooks[1].Id);
                Say(KeeperEventKind.HooksDriven, all ? 2 : 1);
                OpenUp(all ? KeeperOpening.Both : KeeperOpening.One, all || fetches ? 0f : ForSome(Mathf.Min(parried, thrown - 1), thrown, _config.OpenOne, _config.OpenBoth));
                return;
            }

            if ((fetches || HasWiles) && Array.Exists(_hooks, one => one.Caught))
            {
                HaulsThemIn(last + KeeperMoves.HookHolds, blow.After, dt);
                return;
            }

            EndsAfter(last, blow.After, KeeperMoves.BothHome - KeeperMoves.BothLands);
        }

        /// <summary>The first one a chain meets on its way to somebody, or they themselves. Nobody who has a hook of their own coming in the same throw, unless there are only two.</summary>
        int FirstInTheWay(int meant)
        {
            if (!TryFind(meant, out BossTarget target))
            {
                return meant;
            }

            Vector2 way = Flat(target) - Position;
            float nearest = way.magnitude - 0.8f;
            int first = meant;
            foreach (BossTarget player in _standing)
            {
                Vector2 off = Flat(player) - Position;
                if (player.Id == meant || off.magnitude >= nearest || Vector2.Dot(off, way) <= 0f || Mathf.Abs(Cross(way.normalized, off)) > _config.InTheWay || Beyond > 0 && Array.Exists(_hooks, one => one.Meant == player.Id))
                {
                    continue;
                }

                nearest = off.magnitude;
                first = player.Id;
            }

            return first;
        }

        /// <summary>
        /// Whoever hangs on a hook comes with it, over the floor to his feet. There the string goes on: with the dance for one of them, or with the chain
        /// off the floor under both.
        /// </summary>
        void HaulsThemIn(float from, float after, float dt)
        {
            float left = from + _config.ReelTakes - Time;
            int count = 0, first = -1;
            for (int i = 0; i < _hooks.Length; i++)
            {
                // Of three or four those of the first throw are off it again.
                if (!_hooks[i].Caught || from - _hooks[i].LandsAt > 0.8f || !TryFind(_hooks[i].Id, out BossTarget player) || !player.Alive)
                {
                    continue;
                }

                count++;
                first = first < 0 || _self != null && first == _self.TargetId ? player.Id : first;
                _hooks[i].Aim = Flat(player);
                Vector2 way = Position - Flat(player);
                float far = way.magnitude - _config.ReelsTo;
                if (Time >= from && left > 0f && far > 0f)
                {
                    Pull(player.Id, way.normalized * (far * Mathf.Min(1f, dt / Mathf.Max(dt, left))));
                }
            }

            if (left > 0f)
            {
                return;
            }

            // Not onto somebody his echo is about to strike.
            if (count > 0 && HasWiles && (_self == null || _self.Struck || Pair && (count > 1 || first != _self.TargetId)))
            {
                TargetId = first;
                LinksTo(count > 1 ? KeeperAct.Snatch : KeeperAct.Dance);
                return;
            }

            EndsAfter(from + _config.ReelTakes, after);
        }

        void ParriedHook(int player)
        {
            float landed = -1f;
            for (int i = 0; i < _hooks.Length; i++)
            {
                // Two that came at the same moment have both met the same blade.
                if (_hooks[i].Id == player && _hooks[i].Landed && !_hooks[i].Parried && Time - _hooks[i].LandsAt <= _config.BothWithin && (landed < 0f || _hooks[i].LandsAt == landed))
                {
                    _hooks[i].Parried = true;
                    _hooks[i].Caught = false;
                    landed = _hooks[i].LandsAt;
                }
            }
        }

        // ---- Far out, and across the hall -----------------------------------------------------------------------------------

        bool IsForFetching(float far) => far >= _config.FetchNear && far <= _config.Fetch.Reach - 0.5f;

        /// <summary>
        /// He has run after them for long and doesn't come near enough to strike: they are a little faster than he is, and whoever ran on in a
        /// wide circle would be safe from everything. If a hook was the last thing he tried, he runs for longer before he throws the next.
        /// </summary>
        bool GetsAway(float far) => HasWiles && -_pause > (_last == KeeperAct.Fetch ? _config.ChasesAgain : _config.Chases) && far >= DanceNear && far <= _config.Fetch.Reach - 0.5f;

        /// <summary>His hands are free for it, and somebody stands where the chain will come through.</summary>
        bool CanRake() => !IsTied && _rakeRest <= 0f && _standing.Exists(one => (Flat(one) - Position).magnitude > 2.4f && (Flat(one) - Position).magnitude < _config.Rake.Reach - 1.5f);

        /// <summary>Where each of the two hooks is, with the chain between them: the right one (0) and the left one (from the middle of the floor).</summary>
        public Vector2 RakeAt(int index) => RakeAt(index, Time);
        public Vector2 RakeTo(int index) => _rakeTo[index];
        Vector2 RakeAt(int index, float time) => Vector2.Lerp(_rakeTo[index], Position + Forward * (0.5f * Size) + Right * ((index == 0 ? 0.7f : -0.7f) * Size), KeeperMoves.RakeHome(time));

        void TickRake(float dt)
        {
            if (_before <= 0f)
            {
                _rakeRest = _config.RakeRest;
            }

            if (Time < KeeperMoves.RakeLands - KeeperMoves.RakeFlies)
            {
                // Out past the furthest of them who stands that way.
                Face(TryFind(TargetId, out BossTarget target) ? (Flat(target) + Between()) * 0.5f : Between(), _config.HooksTurn * 0.5f, dt);
                float far = 5.5f;
                foreach (BossTarget player in _standing)
                {
                    Vector2 off = Flat(player) - Position;
                    far = Vector2.Angle(Forward, off) < 60f ? Mathf.Max(far, Vector2.Dot(off, Forward) + 2f) : far;
                }

                for (int i = 0; i < 2; i++)
                {
                    Vector2 to = Position + Forward * Mathf.Min(far, _config.Rake.Reach) + Right * (i == 0 ? _config.RakeHalf : -_config.RakeHalf);
                    _rakeTo[i] = Vector2.ClampMagnitude(to, _radius - 0.7f);
                }
            }

            if (Passed(KeeperMoves.RakeLands - KeeperMoves.RakeFlies))
            {
                Say(KeeperEventKind.HooksThrown, _rakeTo[0], 0);
                Say(KeeperEventKind.HooksThrown, _rakeTo[1], 1);
            }

            if (Passed(KeeperMoves.RakeFrom))
            {
                Say(KeeperEventKind.Hauls, (_rakeTo[0] + _rakeTo[1]) * 0.5f, 1);
            }

            if (Time >= KeeperMoves.RakeFrom && _before < KeeperMoves.RakeEnds)
            {
                foreach (BossTarget player in _players)
                {
                    if (player.Alive && player.Position.y < _config.RakeHeight && OnTheChain(Flat(player), Time))
                    {
                        Catch(player, KeeperBlow.Rake, 0, Position - Flat(player));
                    }
                }
            }

            EndsAfter(KeeperMoves.RakeEnds, _config.Rake.After);
        }

        bool OnTheChain(Vector2 place, float time) => OffLine(place, RakeAt(0, time), RakeAt(1, time)) <= 0.3f + BodyReach;

        /// <summary>When the chain comes through somebody there, or -1 (s).</summary>
        float TimeToRake(int id, Vector2 place)
        {
            const float step = 1f / 60f;
            for (float t = Mathf.Max(Time, KeeperMoves.RakeFrom); t < Mathf.Min(Time + ParrySigns, KeeperMoves.RakeEnds) && !_caught.Contains(CaughtAs(id, 0)); t += step)
            {
                if (OnTheChain(place, t))
                {
                    return Mathf.Max(0.001f, t - Time);
                }
            }

            return -1f;
        }

        // ---- The dance ------------------------------------------------------------------------------------------------------

        /// <summary>A long step goes with each cut of the dance: it takes so long, and begins so long before the cut (s).</summary>
        const float DanceSteps = 0.24f, DanceStepsBefore = 0.168f;

        /// <summary>So far to each side a cut reaches (degrees), and so much of his usual turning he does meanwhile (share).</summary>
        const float DanceWide = 80f, DanceTurns = 0.55f;

        /// <summary>So near to them he stops, and so near to them he has to be before he begins it (m).</summary>
        float DanceStops => 1.2f * Size;
        float DanceNear => 2.4f + Size;

        /// <summary>He is in the middle of one of these steps.</summary>
        static bool IsDanceStep(float time)
        {
            foreach (Vector2 cut in KeeperMoves.Dance)
            {
                if (time >= cut.x - DanceStepsBefore && time < cut.x - DanceStepsBefore + DanceSteps)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Between the cuts he turns after them, until the last one comes.</summary>
        static bool IsDanceTurn(float before, float time)
        {
            foreach (Vector2 cut in KeeperMoves.Dance)
            {
                if (time >= cut.x && before <= cut.y)
                {
                    return false;
                }
            }

            return time < KeeperMoves.Dance[KeeperMoves.Dance.Length - 1].x;
        }

        float DanceReach(int cut) => (cut == KeeperMoves.Dance.Length - 1 ? _config.DanceLast.Reach : _config.Dance.Reach) * Size + BodyReach;

        /// <summary>
        /// When the next cut of the dance reaches somebody there, or -1 (s): frame after frame as it is going to be, with his step and his turn.
        /// Whoever he only comes up to in the middle of a cut has a sign as well; whoever is walking away from him so fast that it falls short has none.
        /// </summary>
        float TimeToCut(int id, Vector2 place)
        {
            const float frame = 1f / 60f;
            Vector2[] cuts = KeeperMoves.Dance;
            int next = 0;
            while (next < cuts.Length && (cuts[next].y < Time || _caught.Contains(CaughtAs(id, next))))
            {
                next++;
            }

            if (next == cuts.Length || next == cuts.Length - 1 && _breaksAfter == 1)
            {
                // None is left, or the last one isn't coming: no sign for it.
                return -1f;
            }

            // Only whether they go away from him or come counts: whoever runs round him stays as near as they are.
            Vector2 off = place - Position, way = off.sqrMagnitude > 1e-4f ? off.normalized : Forward, at = Position;
            float leaves = _going.TryGetValue(id, out Vector2 going) ? Vector2.Dot(going, way) : 0f, heading = Heading, step = frame * Pace;
            bool found = TryFind(TargetId, out BossTarget target);
            for (float before = Time, t = Time + step, gone = 0f; before <= cuts[next].y; before = t, t += step, gone += leaves * frame)
            {
                Vector2 there = Position + way * Mathf.Max(0.3f, off.magnitude + gone), aim = TargetId == id ? there : Flat(target);
                if (found && IsDanceStep(t))
                {
                    Vector2 to = aim - at;
                    at += to.normalized * Mathf.Clamp(to.magnitude - DanceStops, 0f, _config.DanceStep / DanceSteps * step);
                }

                if (t >= cuts[next].x && (there - at).magnitude <= DanceReach(next) && Vector2.Angle(Way(heading), there - at) <= DanceWide)
                {
                    return t - Time;
                }

                if (found && IsDanceTurn(before, t))
                {
                    heading = Mathf.MoveTowardsAngle(heading, HeadingOf(aim - at), _config.HooksTurn * DanceTurns * frame);
                }
            }

            return -1f;
        }

        void TickDance(in BossTarget target, bool found, float dt)
        {
            Vector2[] cuts = KeeperMoves.Dance;
            if (found && IsDanceStep(Time))
            {
                StepTo(target, _config.DanceStep / DanceSteps * Pace, DanceStops, dt);
            }

            for (int i = 0; i < cuts.Length; i++)
            {
                bool last = i == cuts.Length - 1;
                if (Passed(cuts[i].x))
                {
                    Say(KeeperEventKind.Came, i);
                    if (last)
                    {
                        Remembers(KeeperSelfKind.Cut);
                    }
                }

                if (!During(cuts[i]))
                {
                    continue;
                }

                foreach (BossTarget player in _players)
                {
                    if (Reaches(player, last ? _config.DanceLast.Reach : _config.Dance.Reach, DanceWide))
                    {
                        Catch(player, last ? KeeperBlow.LastCut : KeeperBlow.Cut, i, Flat(player) - Position);
                    }
                }
            }

            if (found && IsDanceTurn(_before, Time))
            {
                Face(Flat(target), _config.HooksTurn * DanceTurns, dt);
            }

            if (_breaksAfter == 1 && Time >= cuts[1].y + 0.08f && Time < cuts[2].x - 0.5f)
            {
                _breaksAfter = -1;
                if (Beside(_config.Snatch.Reach) > 0)
                {
                    // The same string, and instead of the last cut the chain comes up off the floor: a parry is no use against that.
                    LinksTo(KeeperAct.Snatch);
                    return;
                }
            }

            EndsAfter(cuts[2].y, _config.DanceLast.After);
        }

        // ---- Tied together --------------------------------------------------------------------------------------------------

        void Tie()
        {
            _ties.Clear();
            if (Beyond > 0)
            {
                TieAll();
            }
            else
            {
                _ties.Add(new KeeperTie(_standing[0].Id, Pair ? _standing[1].Id : -1));
            }

            _tieLeft = _config.TieTime;
            for (int i = 0; i < _ties.Count; i++)
            {
                KeeperTie tie = _ties[i];
                FindEnds(tie);
                tie.Length = Mathf.Max(_config.TieLength, (tie.To - tie.From).magnitude);
                Say(KeeperEventKind.Tied, (tie.From + tie.To) * 0.5f, i);
            }
        }

        void Untie(KeeperTie tie)
        {
            int which = _ties.IndexOf(tie);
            _ties.Remove(tie);
            _lastTie = tie;
            _tieRest = _config.TieRest;
            Say(KeeperEventKind.Untied, (tie.From + tie.To) * 0.5f, which);
        }

        /// <summary>The way somebody alone has gone, for the echo that follows them. One of three may have to do with theirs as well.</summary>
        void Remember(float dt)
        {
            _clock += dt;
            if (_players.Count == 2)
            {
                _paths.Clear();
                return;
            }

            foreach (BossTarget player in _players)
            {
                if (!_paths.TryGetValue(player.Id, out List<(float Time, Vector2 At)> path))
                {
                    _paths[player.Id] = path = new List<(float, Vector2)>();
                }

                path.Add((_clock, Flat(player)));
                while (path.Count > 2 && path[1].Time < _clock - _config.EchoBehind)
                {
                    path.RemoveAt(0);
                }
            }
        }

        void FindEnds(KeeperTie tie)
        {
            TryFind(tie.A, out BossTarget a);
            tie.From = Flat(a);
            if (TryFind(tie.B, out BossTarget b))
            {
                tie.To = Flat(b);
                return;
            }

            // The echo keeps to the way they went, but never so far behind that the chain would hold them.
            int i = 0;
            _paths.TryGetValue(tie.A, out List<(float Time, Vector2 At)> path);
            while (path != null && i < path.Count - 1 && (path[i].At - tie.From).magnitude > _config.TieLength)
            {
                i++;
            }

            tie.To = path != null && path.Count > 0 ? path[i].At : tie.From;
        }

        void TickTie(float dt)
        {
            _tieRest -= dt;
            _bothRest -= dt;
            _rakeRest -= dt;
            if (!IsTied)
            {
                return;
            }

            _tieLeft -= dt;
            for (int i = _ties.Count - 1; i >= 0; i--)
            {
                KeeperTie tie = _ties[i];
                if (_tieLeft <= 0f || !Stands(tie.A) || !tie.ToEcho && !Stands(tie.B) || OneIsDown)
                {
                    Untie(tie);
                }
            }

            foreach (KeeperTie tie in _ties)
            {
                FindEnds(tie);
                tie.Length = Mathf.MoveTowards(tie.Length, _config.TieLength, _config.TieDraws * dt);
                if (!tie.ToEcho)
                {
                    HoldTogether(tie, dt);
                }

                if (MindTheChain(tie))
                {
                    // He falls, and lets go of all of them.
                    _lastTie = tie;
                    _ties.Clear();
                    return;
                }
            }
        }

        /// <summary>
        /// The chain tightens before it stops anybody. It holds back whoever pulls away, by as much as they do; whoever stands still isn't
        /// dragged along.
        /// </summary>
        void HoldTogether(KeeperTie tie, float dt)
        {
            Vector2 way = tie.To - tie.From;
            float far = way.magnitude, tightens = tie.Length * _config.TieTightens;
            if (far <= tightens || far < 0.01f)
            {
                return;
            }

            way /= far;
            int a = tie.A, b = tie.B;
            float outA = Mathf.Max(0f, -Vector2.Dot(_step[a], way)), outB = Mathf.Max(0f, Vector2.Dot(_step[b], way));
            float share = Mathf.Clamp01((far - tightens) / Mathf.Max(0.01f, tie.Length - tightens));
            float backA = outA * share * 0.85f, backB = outB * share * 0.85f, over = far - tie.Length - backA - backB;
            if (over > 0f)
            {
                float sum = outA + outB, partA = sum > 1e-5f ? outA / sum : 0.5f;
                over = Mathf.Min(over, 9f * dt);
                backA += over * partA;
                backB += over * (1f - partA);
            }

            Pull(a, way * backA);
            Pull(b, -way * backB);
        }

        bool IsBusy => IsAttackOfHooks || Act == KeeperAct.Bind || Act == KeeperAct.Stalk && (Chain.IsRunning || Time < _config.TripGrace && _last != KeeperAct.Hop);

        /// <summary>
        /// Has the chain just come through him? If both ran with it, the same way and one on each side, while he was busy, it takes his legs
        /// away: then it says so. If only one came, or he had nothing else to do, he sees it.
        /// </summary>
        bool MindTheChain(KeeperTie tie)
        {
            Vector2 way = tie.To - tie.From;
            float far = way.magnitude;
            if (far < 1.2f || Act == KeeperAct.Open || Act == KeeperAct.Rally || Act == KeeperAct.Hop)
            {
                tie.Beside = 0f;
                return false;
            }

            way /= far;
            Vector2 off = Position - tie.From;
            float along = Vector2.Dot(off, way), beside = Cross(way, off), before = tie.Beside;
            tie.Beside = beside;
            bool between = along > 0.45f && along < far - 0.45f;
            if (!between || Mathf.Abs(beside) > 1.5f * Size || before == 0f || Mathf.Sign(before) == Mathf.Sign(beside) && Mathf.Abs(beside) > 0.12f)
            {
                return false;
            }

            // The way the chain went over him.
            Vector2 went = new Vector2(-way.y, way.x) * Mathf.Sign(before);
            float a = Vector2.Dot(_going[tie.A], went), other = tie.ToEcho ? 0f : Vector2.Dot(_going[tie.B], went);
            bool together = tie.ToEcho ? _going[tie.A].magnitude >= _config.TripPace : a >= _config.TripPace && other >= _config.TripPace;
            tie.Beside = -Mathf.Sign(before) * 0.5f;
            if (together && IsBusy)
            {
                _tieRest = _config.TieRest;
                Say(KeeperEventKind.Tripped);
                OpenUp(KeeperOpening.Trip);
                return true;
            }

            if (Act == KeeperAct.Stalk)
            {
                // Only if they bring it to him: where he walks over it himself, it lies on the floor.
                _seesChain = _seesChain && _ties.Count > 1 || Mathf.Max(a, other) >= _config.TripPace;
            }

            return false;
        }
    }
}
