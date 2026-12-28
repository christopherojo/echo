using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Belfry Stag, fought by somebody who waits behind its posts and strikes its flank while it is open.</summary>
    sealed class PairPlaythroughStag : PairFight
    {
        struct Threat
        {
            public Vector2 At;
            public float Radius;
            public float Left;
        }

        readonly BelfryStag _boss = Object.FindAnyObjectByType<BelfryStag>();
        readonly StagArena _arena = Object.FindAnyObjectByType<StagArena>();
        readonly List<Threat> _threats = new List<Threat>();
        readonly string[] _did = new string[4];

        StagBrain B => _boss.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughStag(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Belfry Stag";
        public override bool LeavesPiece => true;
        public override bool Begun => _arena.State == CourtState.Fighting;
        public override bool Won => _boss.IsBeaten;
        public override int Wipes => _arena.Wipes;
        public override float Left => _boss.Health.Fraction;
        public override bool IsOpen => B.IsOpen;
        public override bool Threatens => !B.IsOpen && B.Phase != StagPhase.Stalk && B.Phase != StagPhase.Kneel || B.Wood.Falling > 0;
        public override string Doing => B.Phase.ToString();
        public override Vector2 At => B.Position;
        public override IReadOnlyDictionary<string, int> Hits => Counted<StagBlow>(_boss.HitsBy);

        public override IDictionary<string, object> More => new Dictionary<string, object> { ["echoesPlanted"] = Planted, ["lured"] = B.Lures };

        public override void Beat()
        {
            _boss.ReceiveHit(Crushing(B.Forward));
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = h.Held;
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            float dt = Time.deltaTime;
            _rollRest[who] -= dt;
            _parryRest[who] -= dt;
            _did[who] = "";
            if (p.IsDead)
            {
                return;
            }

            StagConfig c = _boss.Config;
            Vector2 me = Flat(p.transform.position), at = B.Position, fwd = B.Forward, rgt = new Vector2(fwd.y, -fwd.x), off = me - at;
            Vector2 mid = _boss.Court.Middle;
            float R = _boss.Court.Radius;
            string round = "r" + System.Enum.GetValues(typeof(StagAttack)).Cast<StagAttack>().Sum(a => B.Attacks(a)) + "." + B.Kicks + "." + B.Tosses + "." + B.Peals + ".";
            void Roll(Vector2 way)
            {
                h.Stick = way.normalized;
                if (_rollRest[who] <= 0f && was != Act.Roll)
                {
                    h.Held = Act.Roll;
                    _rollRest[who] = 0.75f;
                }
            }

            void Parry()
            {
                if (_parryRest[who] <= 0f)
                {
                    h.Held = Act.Parry;
                    _parryRest[who] = 0.5f;
                }
            }

            Vector2 Safe(Vector2 way)
            {
                Vector2 to = me + way.normalized * 2.5f;
                return (to - mid).magnitude > R - 0.8f ? -way : way;
            }

            void Go(Vector2 to, float near = 0.4f)
            {
                Vector2 way = to - me;
                if (way.magnitude > near)
                {
                    h.Stick = way.normalized;
                }
            }

            // What comes down and breaks through, as far as I have seen it.
            _threats.Clear();
            for (int i = 0; i < StagWood.MostBoughs; i++)
            {
                StagWood.Thing b = B.Wood.Bough(i);
                float left = c.FallTime - b.Age;
                if (b.Used && left > 0f && b.Age > React && Will(who, "b" + i + "." + Mathf.RoundToInt(b.At.x * 31f) + "." + Mathf.RoundToInt(b.At.y * 31f), 1f - (1f - Skill) * 0.5f))
                {
                    _threats.Add(new Threat { At = b.At, Radius = c.BoughRadius + 0.2f, Left = left });
                }
            }

            for (int i = 0; i < StagWood.MostRoots; i++)
            {
                StagWood.Thing b = B.Wood.Root(i);
                float left = c.RootWarning - b.Age;
                if (b.Used && left > 0f && left < 0.6f && Will(who, "root" + round, Skill))
                {
                    _threats.Add(new Threat { At = b.At, Radius = c.RootRadius + 0.2f, Left = left });
                }
            }

            bool Clear(Vector2 way, out int worst)
            {
                worst = 0;
                foreach (Threat t in _threats)
                {
                    if (((me + way * (7f * Mathf.Min(t.Left, 0.9f))) - t.At).magnitude < t.Radius)
                    {
                        worst += t.Left < 0.35f ? 3 : 1;
                    }
                }

                return worst == 0;
            }

            void Mind()
            {
                // Bends the way it wants to go round what is coming down.
                Vector2 want = h.Stick.magnitude > 0.5f ? h.Stick.normalized : Vector2.zero;
                if (Clear(want, out int least))
                {
                    return;
                }

                Vector2 best = want;
                float score = least * 10f;
                for (int i = 0; i < 16; i++)
                {
                    var way = new Vector2(Mathf.Sin(i * 0.3927f), Mathf.Cos(i * 0.3927f));
                    if ((me + way * 1.6f - mid).magnitude > R - 0.4f)
                    {
                        continue;
                    }

                    Clear(way, out int worst);
                    float value = worst * 10f + (want == Vector2.zero ? 0f : 1f - Vector2.Dot(way, want));
                    if (value < score)
                    {
                        score = value;
                        best = way;
                    }
                }

                _did[who] += "+dodge";
                h.Stick = best;
                h.Held = Act.None;
                foreach (Threat t in _threats)
                {
                    if (t.Left < 0.16f && (me - t.At).magnitude < t.Radius - 0.1f && Will(who, "late" + round, Skill))
                    {
                        Roll(best == Vector2.zero ? rgt : best);
                        break;
                    }
                }
            }

            // An echo that is about to run, or runs.
            for (int i = 0; i < StagWood.MostEchoes; i++)
            {
                StagWood.EchoRun e = B.Wood.Echo(i);
                if (!e.Used || e.Age < -0.6f)
                {
                    continue;
                }

                Vector2 o = me - e.Position(c.RunSpeed), r = new Vector2(e.Way.y, -e.Way.x);
                float along = Vector2.Dot(o, e.Way), aside = Vector2.Dot(o, r);
                if (along > -1f && Mathf.Abs(aside) < c.EchoHalfWidth + 0.45f && Will(who, "echo" + round + i, Skill))
                {
                    _did[who] = "echo";
                    float time = (along - c.RackReach) / c.RunSpeed - Mathf.Min(0f, e.Age);
                    Vector2 way = Safe(r * SideOf(who, "echo" + round + i, aside));
                    if (time < 0.2f)
                    {
                        Roll(way);
                    }
                    else
                    {
                        h.Stick = way.normalized;
                    }

                    Mind();
                    return;
                }
            }

            bool lines = B.Phase == StagPhase.Scrape && B.PhaseTime > B.ScrapeFor - c.AimLock + React || B.Phase == StagPhase.Turn && B.PhaseTime > B.TurnFor - c.AimLock + React || B.Phase == StagPhase.Run || B.Phase == StagPhase.Gather;
            if (lines)
            {
                float along = Vector2.Dot(off, fwd), aside = Vector2.Dot(off, rgt);
                if (along > 0f && Mathf.Abs(aside) < c.RunHalfWidth + 0.5f && Will(who, "run" + round + B.Phase, Skill))
                {
                    bool sheltered = _boss.Court.Ahead(at, fwd, c.RunHalfWidth * 0.7f, along, out _) >= 0;
                    if (!sheltered)
                    {
                        _did[who] = "aside";
                        Vector2 way = Safe(rgt * SideOf(who, "run" + round + B.Phase, aside));
                        if (B.Phase == StagPhase.Run && along < 7f)
                        {
                            Roll(way);
                        }
                        else
                        {
                            h.Stick = way.normalized;
                        }

                        Mind();
                        return;
                    }
                }
            }
            else if ((B.Phase == StagPhase.Scrape || B.Phase == StagPhase.Turn) && B.TargetId == who && Will(who, "bait" + round, Skill * 0.9f))
            {
                // Behind a post.
                int post = Enumerable.Range(0, _boss.Court.Posts).Where(_boss.Court.IsStanding).OrderBy(i => (_boss.Court.Post(i) + (_boss.Court.Post(i) - at).normalized * 2.4f - me).magnitude).DefaultIfEmpty(-1).First();
                if (post >= 0)
                {
                    Vector2 to = _boss.Court.Post(post) + (_boss.Court.Post(post) - at).normalized * 2.4f;
                    if ((to - me).magnitude < 7f)
                    {
                        _did[who] = "bait";
                        Go(to, 0.25f);
                        Mind();
                        return;
                    }
                }
            }

            if (B.Phase == StagPhase.Rake)
            {
                float time = B.TimeToRack(p.transform.position);
                bool good = Will(who, "good" + round + B.PhaseTime.ToString("F0"), Skill);
                if (time > 0f && Will(who, "parry" + round, 0.6f))
                {
                    _did[who] = "parry";
                    if (time < (good ? 0.11f : 0.3f))
                    {
                        Parry();
                    }

                    return;
                }

                if (time > 0f)
                {
                    _did[who] = "back";
                    if (time < (good ? 0.32f : 0.02f))
                    {
                        Roll(Safe(off));
                    }
                    else if (B.PhaseTime > React)
                    {
                        h.Stick = Safe(off).normalized;
                    }

                    Mind();
                    return;
                }
            }

            if (B.Phase == StagPhase.Slam && B.PhaseTime > React + 0.2f && B.PhaseTime < StagBrain.SlamAt)
            {
                Vector2 o = me - (at + fwd * c.SlamAhead);
                if (o.magnitude < c.SlamRadius + 0.4f && Will(who, "slam" + round, Skill))
                {
                    _did[who] = "slam";
                    if (StagBrain.SlamAt - B.PhaseTime < 0.2f && o.magnitude < c.SlamRadius)
                    {
                        Roll(Safe(o));
                    }
                    else
                    {
                        h.Stick = o.normalized;
                    }

                    Mind();
                    return;
                }
            }

            if (B.Phase == StagPhase.Leap && B.IsLeaping)
            {
                Vector2 o = me - B.LandsAt;
                float left = StagBrain.LeapUp + c.LeapTime - B.PhaseTime;
                if (o.magnitude < c.LandRadius + 0.9f && B.PhaseTime > StagBrain.LeapUp + React && Will(who, "land" + round + B.PhaseTime.ToString("F0"), Skill))
                {
                    _did[who] = "land";
                    if (left < 0.2f && o.magnitude < c.LandRadius + 0.2f)
                    {
                        Roll(Safe(o + new Vector2(0.01f, 0f)));
                    }
                    else
                    {
                        h.Stick = Safe(o + new Vector2(0.01f, 0f)).normalized;
                    }

                    Mind();
                    return;
                }
            }

            if (B.Phase == StagPhase.Toss && B.PhaseTime < 0.5f && off.magnitude < c.TossReach)
            {
                _did[who] = "toss";
                h.Stick = Safe(off).normalized;
                Mind();
                return;
            }

            if (B.Phase == StagPhase.Kick && B.PhaseTime < 0.5f && Vector2.Angle(-fwd, off) < c.KickAngle + 8f && off.magnitude < c.KickReach && Will(who, "kick" + round, Skill))
            {
                _did[who] = "kick";
                h.Stick = (rgt * (Vector2.Dot(off, rgt) >= 0f ? 1f : -1f) + fwd * 0.4f).normalized;
                if (B.PhaseTime > 0.36f)
                {
                    Roll(h.Stick);
                }

                Mind();
                return;
            }

            // Leafwings and whatever else came down.
            Enemy foe = _arena.Herd.Where(e => e != null && !e.IsDead).OrderBy(e => (Flat(e.transform.position) - me).sqrMagnitude).FirstOrDefault();
            float side = players > 1 ? (who % 2 == 0 ? 1f : -1f) : Vector2.Dot(off, rgt) >= 0f ? 1f : -1f;
            Vector2 flank = at + rgt * (side * 1.75f) - fwd * 0.2f;
            if (B.IsOpen && B.PhaseTime > React)
            {
                _did[who] = "open";
                if ((me - flank).magnitude > 0.7f)
                {
                    Go(flank, 0.2f);
                }
                else
                {
                    Strike(h, p, was, -rgt * side);
                }

                Mind();
                return;
            }

            if (foe != null)
            {
                Vector2 to = Flat(foe.transform.position) - me;
                if (to.magnitude < 7f)
                {
                    _did[who] = "wing";
                    if (to.magnitude > 1.6f)
                    {
                        Go(Flat(foe.transform.position));
                    }
                    else
                    {
                        Strike(h, p, was, to);
                    }

                    Mind();
                    return;
                }
            }

            // Its ears: an echo's sword, well away from it.
            if (_threats.Count == 0 && B.Phase == StagPhase.Stalk && off.magnitude > 6f)
            {
                MayPlant(p, who, "stag" + Mathf.FloorToInt(Time.time / 18f), 0.5f);
            }

            if (Planting(h, p, who, was, -off))
            {
                _did[who] = "plant";
                return;
            }

            bool onGuard = B.Phase == StagPhase.Stalk || B.Phase == StagPhase.Scrape || B.Phase == StagPhase.Stomp || B.Phase == StagPhase.Peal;
            if (onGuard && Will(who, "poke" + round + B.Phase, Bold) && off.magnitude < 9f && !(B.Phase == StagPhase.Scrape && B.TargetId == who))
            {
                _did[who] = "poke";
                if ((me - flank).magnitude > 0.8f)
                {
                    Go(flank, 0.2f);
                }
                else
                {
                    Strike(h, p, was, -rgt * side);
                }

                Mind();
                return;
            }

            Vector2 goal = off.magnitude < 5.5f ? me + off.normalized * 3f : off.magnitude > 10f ? at : me;
            if ((goal - mid).magnitude > R - 2f)
            {
                goal = mid + new Vector2(who % 2 == 0 ? -6f : 6f, 0f);
            }

            Go(goal);
            Mind();
        }
    }
}
