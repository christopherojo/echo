using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Second part: he holds on to the two of them. Two hooks on one chain, thrown at both at once; and the chain that ties one to the other,
    /// until they run past him with it between them.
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

        readonly Hook[] _hooks = new Hook[2];
        readonly List<(float Time, Vector2 At)> _path = new List<(float, Vector2)>();
        float _clock;
        float _tieLeft;
        float _tieRest;
        float _bothRest;
        float _lastBeside;
        bool _seesChain;
        KeeperAct? _plan;

        public Hook HookAt(int index) => _hooks[index];

        /// <summary>His chain runs from one of them to the other, or alone to their own echo.</summary>
        public bool IsTied { get; private set; }

        /// <summary>How long it is now (m), and between which places it runs.</summary>
        public float TieLength { get; private set; }
        public Vector2 TieFrom { get; private set; }
        public Vector2 TieTo { get; private set; }

        /// <summary>How tight it is: 1 and it holds them.</summary>
        public float TieTight => IsTied ? Mathf.Clamp01((TieTo - TieFrom).magnitude / Mathf.Max(0.1f, TieLength)) : 0f;

        /// <summary>It is an echo at the other end.</summary>
        public bool TiedToEcho => IsTied && TiedB < 0;

        /// <summary>Who hangs on it: two of them, or one and nobody (-1).</summary>
        public int TiedA { get; private set; } = -1;
        public int TiedB { get; private set; } = -1;

        void ClearHooks()
        {
            _hooks[0] = _hooks[1] = new Hook { Id = -1 };
            IsTied = false;
            _path.Clear();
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
            bool near = Pair && (Flat(_standing[0]) - Flat(_standing[1])).magnitude < 9.5f;
            bool leftAlone = _alone[target.Id] > _config.LeaveAlone && Wanted == null;
            float far = (Flat(target) - Position).magnitude, runs = _config.RunSpeed;
            return Pick((KeeperAct.Dance, Gets(far, 2.4f + Size, runs) ? 3f : 0f), (KeeperAct.Both, !leftAlone && _bothRest <= 0f && !OneIsDown && (near || !Pair) && (!Chain.IsRunning || CanThrow()) ? 3.5f : 0f),
                (KeeperAct.Bind, !leftAlone && CanTie() ? Last(IsAlwaysNext()) : 0f), (KeeperAct.Snatch, !Gets(far, 2.1f * Size, runs) ? 0f : Beside(2.4f) > 1 ? 3.5f : 1.3f),
                (KeeperAct.Spin, Gets(far, SpinComes, runs) ? SpinOften(0f) : 0f));
        }

        /// <summary>A place from which he reaches two of them.</summary>
        Vector2 Beside()
        {
            Vector2 middle = (Flat(_standing[0]) + Flat(_standing[1])) * 0.5f, way = Flat(_standing[0]) - middle, aside = new Vector2(way.y, -way.x).normalized;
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

            for (int i = 0; i < Mathf.Min(2, _standing.Count); i++)
            {
                float far = (Flat(_standing[i]) - Position).magnitude;
                if (far > _config.Both.Reach - 0.4f || far < 1.2f * Size)
                {
                    return false;
                }
            }

            return _standing.Count > 0;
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
            Attack(act);
            if (act != KeeperAct.Both)
            {
                return;
            }

            _bothRest = 6f;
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
            int parried = 0;
            for (int i = 0; i < 2; i++)
            {
                last = Mathf.Max(last, _hooks[i].LandsAt);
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
                    Say(KeeperEventKind.HooksThrown, _hooks[i].Aim, i);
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
                bool both = parried > 1;
                Say(KeeperEventKind.HooksDriven, both ? 2 : 1);
                OpenUp(both ? KeeperOpening.Both : KeeperOpening.One);
                return;
            }

            EndsAfter(last, _config.Both.After, KeeperMoves.BothHome - KeeperMoves.BothLands);
        }

        void ParriedHook(int player)
        {
            for (int i = 0; i < 2; i++)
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
            IsTied = true;
            TiedA = _standing[0].Id;
            TiedB = Pair ? _standing[1].Id : -1;
            _tieLeft = _config.TieTime;
            FindEnds();
            TieLength = Mathf.Max(_config.TieLength, (TieTo - TieFrom).magnitude);
            _lastBeside = 0f;
            Say(KeeperEventKind.Tied, (TieFrom + TieTo) * 0.5f, 0);
        }

        void Untie()
        {
            IsTied = false;
            _tieRest = _config.TieRest;
            Say(KeeperEventKind.Untied, (TieFrom + TieTo) * 0.5f, 0);
        }

        /// <summary>The way somebody alone has gone, for the echo that follows them.</summary>
        void Remember(float dt)
        {
            _clock += dt;
            if (_players.Count == 1)
            {
                _path.Add((_clock, Flat(_players[0])));
                while (_path.Count > 2 && _path[1].Time < _clock - _config.EchoBehind)
                {
                    _path.RemoveAt(0);
                }
            }
            else
            {
                _path.Clear();
            }
        }

        void FindEnds()
        {
            TryFind(TiedA, out BossTarget a);
            TieFrom = Flat(a);
            if (TryFind(TiedB, out BossTarget b))
            {
                TieTo = Flat(b);
                return;
            }

            // The echo keeps to the way they went, but never so far behind that the chain would hold them.
            int i = 0;
            while (i < _path.Count - 1 && (_path[i].At - TieFrom).magnitude > _config.TieLength)
            {
                i++;
            }

            TieTo = _path.Count > 0 ? _path[i].At : TieFrom;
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
            if (_tieLeft <= 0f || !_standing.Exists(one => one.Id == TiedA) || TiedB >= 0 && !_standing.Exists(one => one.Id == TiedB))
            {
                Untie();
                return;
            }

            FindEnds();
            TieLength = Mathf.MoveTowards(TieLength, _config.TieLength, _config.TieDraws * dt);
            if (!TiedToEcho)
            {
                HoldTogether(dt);
            }

            MindTheChain(dt);
        }

        /// <summary>
        /// The chain tightens before it stops anybody. It holds back whoever pulls away, by as much as they do; whoever stands still isn't
        /// dragged along.
        /// </summary>
        void HoldTogether(float dt)
        {
            Vector2 way = TieTo - TieFrom;
            float far = way.magnitude, tightens = TieLength * _config.TieTightens;
            if (far <= tightens || far < 0.01f)
            {
                return;
            }

            way /= far;
            int a = TiedA, b = TiedB;
            float outA = Mathf.Max(0f, -Vector2.Dot(_step[a], way)), outB = Mathf.Max(0f, Vector2.Dot(_step[b], way));
            float share = Mathf.Clamp01((far - tightens) / Mathf.Max(0.01f, TieLength - tightens));
            float backA = outA * share * 0.85f, backB = outB * share * 0.85f, over = far - TieLength - backA - backB;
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
        /// away. If only one came, or he had nothing else to do, he sees it.
        /// </summary>
        void MindTheChain(float dt)
        {
            Vector2 way = TieTo - TieFrom;
            float far = way.magnitude;
            if (far < 1.2f || Act == KeeperAct.Open || Act == KeeperAct.Rally || Act == KeeperAct.Hop)
            {
                _lastBeside = 0f;
                return;
            }

            way /= far;
            Vector2 off = Position - TieFrom;
            float along = Vector2.Dot(off, way), beside = Cross(way, off), before = _lastBeside;
            _lastBeside = beside;
            bool between = along > 0.45f && along < far - 0.45f;
            if (!between || Mathf.Abs(beside) > 1.5f * Size || before == 0f || Mathf.Sign(before) == Mathf.Sign(beside) && Mathf.Abs(beside) > 0.12f)
            {
                return;
            }

            // The way the chain went over him.
            Vector2 went = new Vector2(-way.y, way.x) * Mathf.Sign(before);
            float a = Vector2.Dot(_going[TiedA], went), other = TiedToEcho ? 0f : Vector2.Dot(_going[TiedB], went);
            bool together = TiedToEcho ? _going[TiedA].magnitude >= _config.TripPace : a >= _config.TripPace && other >= _config.TripPace;
            _lastBeside = -Mathf.Sign(before) * 0.5f;
            if (together && IsBusy)
            {
                IsTied = false;
                _tieRest = _config.TieRest;
                Say(KeeperEventKind.Tripped);
                OpenUp(KeeperOpening.Trip);
            }
            else if (Act == KeeperAct.Stalk)
            {
                // Only if they bring it to him: where he walks over it himself, it lies on the floor.
                _seesChain = Mathf.Max(a, other) >= _config.TripPace;
            }
        }
    }
}
