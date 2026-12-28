using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Kiln Pangolin, fought by somebody who strikes the ball aside, gets out from under it when it leaps, and breaks the blades it leaves standing.</summary>
    sealed class PairPlaythroughPangolin : PairFight
    {
        readonly KilnPangolin _boss = Object.FindAnyObjectByType<KilnPangolin>();
        readonly KilnArena _arena = Object.FindAnyObjectByType<KilnArena>();
        int _legs;

        PangolinBrain B => _boss.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughPangolin(PairSkill skill, int seed) : base(skill, seed)
        {
            _boss.Happened += one => _legs += one.Kind == PangolinEventKind.Launch ? 1 : 0;
        }

        public override string Name => "Kiln Pangolin";
        public override bool LeavesPiece => true;
        public override bool Begun => _arena.State == CourtState.Fighting;
        public override bool Won => _boss.IsFolded;
        public override int Wipes => _arena.Wipes;
        public override float Left => _boss.Health.Fraction;
        public override bool IsOpen => B.IsOpen;
        public override bool Threatens => !B.IsOpen && B.Phase != PangolinPhase.Stalk && B.Phase != PangolinPhase.Folded || B.PourWarns;
        public override string Doing => B.Pours ? $"{B.Phase} (metal)" : B.Phase.ToString();
        public override Vector2 At => B.Position;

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
            float along = Vector2.Dot(off, fwd), aside = Vector2.Dot(off, rgt);
            Vector2 mid = B.Middle;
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
                if ((to - mid).magnitude > _boss.Radius - 1f)
                {
                    return -way;
                }

                if ((B.Pours || B.PourWarns) && (to - mid).magnitude < 5f)
                {
                    return -way;
                }

                return way;
            }

            void Go(Vector2 to, float near = 0.5f)
            {
                Vector2 way = to - me;
                if (way.magnitude > near)
                {
                    h.Stick = way.normalized;
                }

                if ((B.Pours || B.PourWarns) && h.Stick.sqrMagnitude > 0f)
                {
                    Vector2 m = me - mid;
                    if (m.magnitude < 6f && Vector2.Dot(h.Stick, -m) > 0f)
                    {
                        h.Stick = (h.Stick - m.normalized * Vector2.Dot(h.Stick, m.normalized) + m.normalized * 0.3f).normalized;
                    }
                }
            }

            // The ball.
            float blow = B.TimeToBlow(p.transform.position);
            if (B.Phase == PangolinPhase.Roll)
            {
                string leg = "leg" + _legs + "." + B.Returns;
                float lands = B.TimeToHeavy(p.transform.position);
                if (lands > 0f)
                {
                    Vector2 away = me - B.Landing;
                    away = Safe(away.sqrMagnitude < 0.04f ? rgt : away);
                    if (B.Leapt * _boss.Config.LeapTime > React && Will(who, "land" + leg, Skill))
                    {
                        if (lands < 0.4f)
                        {
                            Roll(away);
                        }
                        else
                        {
                            h.Stick = away.normalized;
                        }
                    }

                    return;
                }

                if (blow > 0f && blow < 1.6f)
                {
                    // Whoever has sent it back once goes on with it: only the last roll bursts, and only after enough of the others.
                    if (Will(who, "ret" + leg, B.Returns > 0 ? 0.95f : 0.75f))
                    {
                        h.Stick = -off.normalized * 0.2f;
                        if (Will(who, "good" + leg, Skill))
                        {
                            if (blow < 0.13f)
                            {
                                Parry();
                            }
                        }
                        else if (blow < 0.3f)
                        {
                            Parry();
                        }

                        return;
                    }

                    if (Will(who, "dodge" + leg, Skill))
                    {
                        Vector2 s = Safe(rgt * SideOf(who, leg, aside));
                        if (blow < 0.3f && Mathf.Abs(aside) < 2f)
                        {
                            Roll(s);
                        }
                        else
                        {
                            h.Stick = s.normalized;
                        }

                        return;
                    }
                }
            }

            // Blades in the air: a parry, a jump over those that fly home, or a step out of the way. Between those that fly out there is
            // room: whoever none of them would hit stands still, for a step or a roll only leads into the next one.
            bool between = false;
            for (int i = 0; i < B.Blades.Count; i++)
            {
                BladeState state = B.Blades.State(i);
                if (state != BladeState.Flies && state != BladeState.Homes)
                {
                    continue;
                }

                Vector2 to = me - B.Blades.At(i), way = B.Blades.Way(i);
                float a = Vector2.Dot(to, way), side = to.x * way.y - to.y * way.x, s = Mathf.Abs(side), time = a / 16f;
                between |= state == BladeState.Flies && a > 0f && s < 1.6f && time < 0.35f;
                if (a > 0f && s < 0.72f && time < 0.35f)
                {
                    string key = $"blade{i}.{state}.{B.Attacks(PangolinAttack.Throw)}.{_legs}";
                    if (!Will(who, key, Skill))
                    {
                        continue;
                    }

                    if (Will(who, "p" + key, Bold))
                    {
                        // Those that fly home come from behind.
                        Eyes[who] = me - way * 5f;
                        if (time < 0.13f)
                        {
                            Parry();
                        }

                        return;
                    }

                    if (state == BladeState.Homes && time < 0.22f)
                    {
                        Jump();
                        return;
                    }

                    h.Stick = new Vector2(way.y, -way.x) * (side >= 0f ? 1f : -1f);
                    return;
                }
            }

            if (between && Will(who, "stand" + B.Attacks(PangolinAttack.Throw), Skill))
            {
                return;
            }

            // Fire underfoot.
            MoltenPool fire = Object.FindObjectsByType<MoltenPool>(FindObjectsSortMode.None).Where(f => (Flat(f.transform.position) - me).magnitude < f.Radius + 0.4f).OrderBy(f => (Flat(f.transform.position) - me).sqrMagnitude).FirstOrDefault();
            if (fire != null && Will(who, "fire" + fire.GetInstanceID(), Skill))
            {
                Vector2 away = me - Flat(fire.transform.position);
                h.Stick = (away.sqrMagnitude < 0.01f ? Vector2.right : away).normalized;
                return;
            }

            if (B.PourWarns && (me - mid).magnitude < _boss.Config.PourRadius + 0.6f && Will(who, "pour" + (int)(Time.time / 10f), Skill))
            {
                h.Stick = (me - mid + new Vector2(0.01f, 0f)).normalized;
                return;
            }

            // Its claws.
            if (B.Phase == PangolinPhase.Rake)
            {
                string swing = "rake" + B.Attacks(PangolinAttack.Rake) + (B.PhaseTime > 0.8f ? "b" : "a");
                if (blow > 0f && Will(who, "parry" + swing, 0.5f))
                {
                    if (blow < 0.13f && Will(who, swing, Skill))
                    {
                        Parry();
                    }

                    return;
                }

                if (off.magnitude < 5.6f && B.PhaseTime > React && Will(who, swing, Skill))
                {
                    if (blow > 0f && blow < 0.2f)
                    {
                        Roll(Safe(off));
                    }
                    else
                    {
                        h.Stick = off.normalized;
                    }

                    return;
                }
            }

            // Its tail: over it, or out of reach.
            if (B.Phase == PangolinPhase.Whip && off.magnitude < 6.4f)
            {
                string whip = "whip" + B.Attacks(PangolinAttack.Whip);
                if (Will(who, whip, Skill))
                {
                    float behind = Mathf.Repeat(Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg - B.TailHeading, 360f), until = B.PhaseTime < 0.8f ? 0.8f - B.PhaseTime + behind / 650f : behind / 650f;
                    if (until < 0.22f && B.PhaseTime > 0.5f)
                    {
                        Jump();
                        return;
                    }

                    if (B.PhaseTime > React && B.PhaseTime < 0.5f)
                    {
                        h.Stick = off.normalized;
                    }

                    return;
                }
            }

            // Embers: when they come close.
            Enemy foe = _arena.Herd.Where(e => e != null && !e.IsDead).OrderBy(e => (Flat(e.transform.position) - me).sqrMagnitude).FirstOrDefault();
            if (foe != null && !B.IsOpen && (B.Phase != PangolinPhase.Roll || B.TargetId != who))
            {
                Vector2 to = Flat(foe.transform.position) - me;
                if (to.magnitude < 9f)
                {
                    if (to.magnitude > 1.8f)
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

            // Open: to its side, and strike.
            if (B.IsOpen && B.PhaseTime > React)
            {
                float side = players > 1 ? (who == 0 ? 1f : -1f) : aside >= 0f ? 1f : -1f;
                Vector2 near = at + fwd * Mathf.Clamp(along, -1.5f, 1.3f);
                if ((me - near).magnitude > 2.4f)
                {
                    Go(at + rgt * (side * 1.9f), 0.2f);
                }
                else
                {
                    Strike(h, p, was, near - me);
                }

                return;
            }

            // Blades that stand near: break them.
            int stands = -1;
            float best = 7f;
            for (int i = 0; i < B.Blades.Count; i++)
            {
                if (B.Blades.State(i) == BladeState.Stands)
                {
                    float d = (B.Blades.At(i) - me).magnitude;
                    if (d < best)
                    {
                        best = d;
                        stands = i;
                    }
                }
            }

            if (stands >= 0 && (B.Phase != PangolinPhase.Roll || B.TargetId != who || blow < 0f) && Will(who, "break" + B.Attacks(PangolinAttack.Throw), 0.8f))
            {
                Vector2 to = B.Blades.At(stands) - me;
                if (to.magnitude > 1.7f)
                {
                    Go(B.Blades.At(stands));
                }
                else
                {
                    Strike(h, p, was, to, Act.Light);
                }

                return;
            }

            // On guard: cut at its flank a little, or keep off.
            if ((B.Phase == PangolinPhase.Stalk || B.Phase == PangolinPhase.Throw) && Will(who, "poke" + _legs, 0.5f) && off.magnitude < 7f)
            {
                Vector2 near = at + fwd * Mathf.Clamp(along, -1.5f, 1.3f);
                if ((me - near).magnitude < 2.4f)
                {
                    Strike(h, p, was, near - me);
                }
                else
                {
                    Go(at + rgt * ((aside >= 0f ? 1f : -1f) * 1.9f));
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
