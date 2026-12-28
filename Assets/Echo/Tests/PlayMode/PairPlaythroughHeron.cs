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
    /// <summary>The Lantern Heron, fought by somebody who lets the bill strike beside them and keeps its lanterns burning.</summary>
    sealed class PairPlaythroughHeron : PairFight
    {
        readonly LanternHeron _boss = Object.FindAnyObjectByType<LanternHeron>();
        readonly HeronArena _arena = Object.FindAnyObjectByType<HeronArena>();
        readonly Flame _flame = Object.FindAnyObjectByType<Flame>();
        readonly string[] _did = new string[2];
        int _legs;

        HeronBrain B => _boss.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughHeron(PairSkill skill, int seed) : base(skill, seed)
        {
            _boss.Happened += one => _legs += one.Kind == HeronEventKind.WingDown ? 1 : 0;
        }

        public override string Name => "Lantern Heron";
        public override bool LeavesPiece => true;
        public override bool Begun => _arena.State == CourtState.Fighting;
        public override bool Won => _boss.IsFolded;
        public override int Wipes => _arena.Wipes;
        public override float Left => _boss.Health.Fraction;
        public override bool IsOpen => B.IsOpen;
        public override bool Threatens => !B.IsOpen && B.Phase != HeronPhase.Stalk && B.Phase != HeronPhase.Folded || B.Repeats.Count > 0;
        public override string Doing => $"{B.Phase} {B.Attack}";
        public override Vector2 At => B.IsOpen ? Flat(_boss.HeadAt) : B.Position;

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
            _jumpRest[who] -= dt;
            _parryRest[who] -= dt;
            _did[who] = "";
            if (p.IsDead)
            {
                return;
            }

            if (_jumpRest[who] > 0.15f)
            {
                h.Held = Act.Jump;
                return;
            }

            Vector2 me = Flat(p.transform.position), at = B.Position, fwd = B.Forward, rgt = new Vector2(fwd.y, -fwd.x), off = me - at;
            Vector2 mid = _boss.Middle;
            bool bears = _flame.Bearer == p;
            void Jump()
            {
                if (_jumpRest[who] <= 0f)
                {
                    h.Held = Act.Jump;
                    _jumpRest[who] = JumpRest;
                }
            }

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
                Vector2 to = me + way.normalized * 3f;
                return (to - mid).magnitude > _boss.Radius - 1f ? -way : way;
            }

            void Go(Vector2 to, float near = 0.5f)
            {
                Vector2 way = to - me;
                if (way.magnitude > near)
                {
                    h.Stick = way.normalized;
                }
            }

            string round = "r" + (B.Attacks(HeronAttack.Spear) + B.Attacks(HeronAttack.Dark)) + "." ;
            bool dark = B.Attack == HeronAttack.Dark;
            float sharp = dark ? Skill * 0.8f : Skill;

            // Its light, under me.
            if (B.Phase == HeronPhase.Spear && B.Marks.Count > 0)
            {
                HeronMark mark = B.Marks[0];
                string key = round + (B.Strike + (B.SinceStrike >= 0f ? 1 : 0));
                bool mine = mark.Target == who;
                float gap = (me - mark.At).magnitude;
                if (mine && !bears && Will(who, "stand" + key, 0.85f))
                {
                    _did[who] = "stand";
                    bool good = Will(who, "good" + key, sharp);

                    // Out of the water's second strike, if one comes here first.
                    HeronRepeat here = B.Repeats.Where(r => (r.At - me).magnitude < 1.7f && r.Left < mark.Left - 0.1f).OrderBy(r => r.Left).FirstOrDefault();
                    if (here != null && Will(who, "again" + key, sharp))
                    {
                        h.Stick = Safe(me - here.At + new Vector2(0.01f, 0f)).normalized;
                        return;
                    }

                    if (Will(who, "parry" + key, 0.6f))
                    {
                        if (mark.Left < (good ? 0.11f : 0.3f) && gap < 1.6f)
                        {
                            Parry();
                        }
                    }
                    else if (mark.Left < (good ? 0.15f : 0.02f))
                    {
                        Roll(Safe(rgt * (Vector2.Dot(off, rgt) >= 0f ? 1f : -1f)));
                    }

                    return;
                }

                if (gap < 2.2f && mark.Left < 0.6f && Will(who, "aside" + key, sharp))
                {
                    _did[who] = "aside";
                    if (gap < 1.4f && mark.Left < 0.2f && !bears)
                    {
                        Roll(Safe(me - mark.At));
                    }
                    else
                    {
                        h.Stick = Safe(me - mark.At + new Vector2(0.01f, 0f)).normalized;
                    }

                    return;
                }
            }

            foreach (HeronRepeat r in B.Repeats)
            {
                if ((r.At - me).magnitude < 1.8f && r.Left < 0.75f && Will(who, "rep" + r.GetHashCode(), sharp))
                {
                    _did[who] = "repeat";
                    h.Stick = Safe(me - r.At + new Vector2(0.01f, 0f)).normalized;
                    return;
                }
            }

            // Its wing.
            if (B.Phase == HeronPhase.Skim)
            {
                float ahead = Vector2.Dot(off, fwd), beside = Vector2.Dot(off, rgt) * B.LowWing, time = (ahead - 1f) / _boss.Config.SkimSpeed;
                string pass = "wing" + _legs;
                if (ahead > 0f && beside > 0.2f && beside < 7.4f && time < 0.9f && Will(who, pass, Skill))
                {
                    _did[who] = "wing";
                    if (bears && beside > 5f)
                    {
                        h.Stick = rgt * B.LowWing;
                        return;
                    }

                    if (time < 0.17f)
                    {
                        Jump();
                    }

                    return;
                }
            }

            // Its wings, when it stands over me.
            if (B.Phase == HeronPhase.Buffet && off.magnitude < 6.4f && B.PhaseTime < 0.62f)
            {
                string beat = "beat" + B.Attacks(HeronAttack.Buffet);
                if (B.PhaseTime > React && Will(who, beat, Skill))
                {
                    _did[who] = "beat";
                    float left = 0.6f - B.PhaseTime;
                    if (off.magnitude + left * 7f > 5.8f)
                    {
                        h.Stick = off.normalized;
                    }
                    else if (left < 0.22f)
                    {
                        Jump();
                    }
                    else
                    {
                        h.Stick = off.normalized;
                    }

                    return;
                }
            }

            // In the dark an echo is the only light: it strikes at that.
            if (dark && B.Burning == 0 && B.Phase == HeronPhase.Stalk && !bears)
            {
                MayPlant(p, who, "heron" + Mathf.FloorToInt(Time.time / 12f), 0.55f);
            }

            if (!B.IsOpen && Planting(h, p, who, was, off))
            {
                _did[who] = "plant";
                return;
            }

            // The bill sits fast: at its head.
            if (B.IsOpen && B.PhaseTime > React)
            {
                if (bears)
                {
                    h.Held = was == Act.None ? Act.Light : Act.None;
                    return;
                }

                Vector2 head = Flat(_boss.HeadAt);
                float side = players > 1 ? (who == 0 ? 1f : -1f) : Vector2.Dot(off, rgt) >= 0f ? 1f : -1f;
                _did[who] = "head";
                if ((me - head).magnitude > 1.9f)
                {
                    Go(head + rgt * (side * 1.4f), 0.2f);
                }
                else
                {
                    Strike(h, p, was, head - me);
                }

                return;
            }

            // Moths.
            Enemy foe = _arena.Herd.Where(e => e != null && !e.IsDead).OrderBy(e => (Flat(e.transform.position) - me).sqrMagnitude).FirstOrDefault();
            if (foe != null && !bears)
            {
                Vector2 to = Flat(foe.transform.position) - me;
                if (to.magnitude < 8f)
                {
                    _did[who] = "moth";
                    if (to.magnitude > 1.6f)
                    {
                        Go(Flat(foe.transform.position));
                    }
                    else
                    {
                        Strike(h, p, was, to);
                    }

                    return;
                }
            }

            // The lanterns: one of them sees to it.
            int keeper = players > 1 ? (_boss.Lanterns.Count(l => l.Burns) % 2) : 0;
            if (B.Burning > 0 && B.Burning < 4 && (bears || _flame.Bearer == null && who == keeper && Will(who, "keep" + _legs + "." + B.Burning, 0.65f)))
            {
                _did[who] = "lantern";
                FireSpot to = _boss.Lanterns.Where(l => l.Burns != bears).OrderBy(l => (Flat(l.transform.position) - me).sqrMagnitude).FirstOrDefault();
                if (to == null)
                {
                    return;
                }

                Vector2 spot = Flat(to.transform.position), beside = spot + (mid - spot).normalized * 1.45f;
                if ((me - beside).magnitude > 0.35f)
                {
                    Go(beside, 0.2f);
                }

                return;
            }

            if (bears)
            {
                h.Held = was == Act.None ? Act.Light : Act.None;
                return;
            }

            // On its feet: at its stilts for a little, or keep off. Always while it stumbles.
            if (B.Phase == HeronPhase.Reel || B.Phase == HeronPhase.Stalk && Will(who, "poke" + round, Bold) && off.magnitude < 9f)
            {
                _did[who] = "poke";
                Vector2 leg = Flat(_boss.LegAt(me));
                if ((me - leg).magnitude > 1.6f)
                {
                    Go(leg);
                }
                else
                {
                    Strike(h, p, was, leg - me);
                }

                return;
            }

            Vector2 goal = off.magnitude < 6f ? me + off.normalized * 3f : off.magnitude > 11f ? at : me;
            if ((goal - mid).magnitude > _boss.Radius - 2f)
            {
                goal = mid + new Vector2(who == 0 ? -6f : 6f, 0f);
            }

            Go(goal);
        }
    }
}
