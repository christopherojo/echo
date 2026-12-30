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
            /// <summary>For whom it is, or -1.</summary>
            public int Id;
            public Vector2 Aim;
            public float LandsAt;
            public bool Landed;
            public bool Parried;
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

        void NoHooks()
        {
            for (int i = 0; i < _hooks.Length; i++)
            {
                _hooks[i] = new Hook { Id = -1 };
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
            _seesChain = false;
            _plan = null;
        }

        bool IsAttackOfHooks => Act == KeeperAct.Both || Act == KeeperAct.Dance || Act == KeeperAct.Snatch || Act == KeeperAct.Spin;

        void StalkWithHooks(in BossTarget target, float dt)
        {
            if (_seesChain)
            {
                _seesChain = false;
                Attack(KeeperAct.Hop);
                Say(KeeperEventKind.Hopped);
                return;
            }

            _plan ??= PlanHooks(target) ?? (Wanted == null ? KeeperAct.Dance : (KeeperAct?)null);
            if (_pause < -2.5f && Wanted == null)
            {
                _plan = KeeperAct.Dance;
            }

            Vector2 off = Flat(target) - Position;
            float far = off.magnitude;
            Vector2 toward = far > 0.01f ? off / far : Forward;
            bool can = _plan switch
            {
                null => false,
                KeeperAct.Bind => CanTie(),
                KeeperAct.Both => CanThrow(),
                KeeperAct.Snatch => far < 2.1f * Size,
                KeeperAct.Spin => far < SpinComes,
                _ => far < 2.4f + Size && Vector2.Angle(Forward, off) < 60f,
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
            return Pick((KeeperAct.Dance, Gets(far, 2.4f + Size, runs) ? 3f : 0f), (KeeperAct.Both, !leftAlone && _bothRest <= 0f && !OneIsDown && (near || !Pair) && (!Chain.IsRunning || CanThrow()) ? 3.5f : 0f),
                (KeeperAct.Bind, !leftAlone && CanTie() ? Last(IsAlwaysNext()) : 0f), (KeeperAct.Snatch, !Gets(far, 2.1f * Size, runs) ? 0f : Beside(2.4f) > 1 ? 3.5f : 1.3f),
                (KeeperAct.Spin, Gets(far, SpinComes, runs) ? SpinOften(0f) : 0f));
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
                _hooks[i] = new Hook { Id = at.Id, Aim = Flat(at), LandsAt = KeeperMoves.BothLands + (Pair ? 0f : i * _config.BothApart) };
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
                    TickBoth(dt);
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

        void TickBoth(float dt)
        {
            Face(Between(), _config.HooksTurn * 0.4f, dt);
            float last = 0f;
            int parried = 0, thrown = 0;
            _hasThrown |= _throwsAgain > 0f && Time >= KeeperMoves.BothLands + KeeperMoves.BothBack;
            for (int i = 0; i < _hooks.Length; i++)
            {
                if (_players.Count > 2 && _hooks[i].Id >= 0 && !_hooks[i].Landed && !Stands(_hooks[i].Id))
                {
                    // Down before it came: he keeps that one in his hand.
                    _hooks[i] = new Hook { Id = -1 };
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

                if (Passed(_hooks[i].LandsAt - 0.1f))
                {
                    Say(KeeperEventKind.HooksThrown, _hooks[i].Aim, i % 2);
                }

                if (Passed(_hooks[i].LandsAt))
                {
                    _hooks[i].Landed = true;
                    Vector2 off = _hooks[i].Aim - Position;
                    if (player.Alive && (Flat(player) - _hooks[i].Aim).magnitude <= _config.BothHalf && off.magnitude <= _config.Both.Reach + BodyReach)
                    {
                        Catch(player, KeeperBlow.Hook, i, off);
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
                bool all = parried >= thrown;
                Say(KeeperEventKind.HooksDriven, all ? 2 : 1);
                OpenUp(all ? KeeperOpening.Both : KeeperOpening.One, all ? 0f : ForSome(parried, thrown, _config.OpenOne, _config.OpenBoth));
                return;
            }

            EndsAfter(last, _config.Both.After, KeeperMoves.BothHome - KeeperMoves.BothLands);
        }

        void ParriedHook(int player)
        {
            for (int i = 0; i < _hooks.Length; i++)
            {
                if (_hooks[i].Id == player && _hooks[i].Landed && !_hooks[i].Parried && Time - _hooks[i].LandsAt <= _config.BothWithin)
                {
                    _hooks[i].Parried = true;
                    return;
                }
            }
        }

        // ---- The dance ------------------------------------------------------------------------------------------------------

        void TickDance(in BossTarget target, bool found, float dt)
        {
            Vector2[] cuts = KeeperMoves.Dance;
            for (int i = 0; i < cuts.Length; i++)
            {
                bool last = i == cuts.Length - 1;
                // A long step with each cut.
                float steps = 0.24f, from = cuts[i].x - steps * 0.7f;
                if (found && Time >= from && Time < from + steps)
                {
                    StepTo(target, _config.DanceStep / steps * Pace, 1.2f * Size, dt);
                }

                if (Passed(cuts[i].x))
                {
                    Say(KeeperEventKind.Came, i);
                }

                if (!During(cuts[i]))
                {
                    continue;
                }

                foreach (BossTarget player in _players)
                {
                    if (Reaches(player, last ? _config.DanceLast.Reach : _config.Dance.Reach, 80f))
                    {
                        Catch(player, last ? KeeperBlow.LastCut : KeeperBlow.Cut, i, Flat(player) - Position);
                    }
                }
            }

            if (found && !During(cuts[0]) && !During(cuts[1]) && !During(cuts[2]) && Time < cuts[2].x)
            {
                Face(Flat(target), _config.HooksTurn * 0.55f, dt);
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
