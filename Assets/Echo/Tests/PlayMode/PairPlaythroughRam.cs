using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Clockhorn Ram, fought by somebody who lets it run into its walls and stands behind one when the snow comes.</summary>
    sealed class PairPlaythroughRam : PairFight
    {
        readonly ClockhornRam _ram = Object.FindAnyObjectByType<ClockhornRam>();
        readonly RamArena _arena = Object.FindAnyObjectByType<RamArena>();
        readonly bool _walls = true;
        readonly Vector2?[] _stand = new Vector2?[2];
        int _drives;
        RamPhase _was;

        RamBrain B => _ram.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughRam(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Clockhorn Ram";
        public override bool LeavesPiece => true;
        public override bool Begun => _arena.State == CourtState.Fighting;
        public override bool Won => _ram.IsFolded;
        public override int Wipes => _arena.Wipes;
        public override float Left => _ram.Health.Fraction;
        public override bool IsOpen => B.IsOpen;
        public override bool Threatens => !B.IsOpen && B.Phase != RamPhase.Stalk && B.Phase != RamPhase.Folded || _ram.Waves.Count > 0;
        public override string Doing => B.Slides.Count > 0 ? "Avalanche" : B.Phase.ToString();
        public override Vector2 At => B.Position;

        public override void Tick()
        {
            if (B.Phase == RamPhase.Drive && _was != RamPhase.Drive)
            {
                _drives++;
            }

            _was = B.Phase;
        }

        public override void Beat()
        {
            _ram.ReceiveHit(Crushing(B.Forward));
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
            _stand[who] = p.IsDead ? (Vector2?)null : Flat(p.transform.position);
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
            RamCourt court = _ram.Court;
            string stamp = $"{_drives}";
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

            void Go(Vector2 to, float near = 0.5f)
            {
                Vector2 way = to - me;
                if (way.magnitude > near)
                {
                    h.Stick = way.normalized;
                }
            }

            Vector2 Side(Vector2 dir)
            {
                Vector2 s = new Vector2(dir.y, -dir.x) * SideOf(who, $"run{_drives}.{B.Phase}", aside);
                if ((me + s * 3f - court.Middle).magnitude > court.Radius - 0.6f)
                {
                    s = -s;
                }

                return s;
            }

            // Rings of snow.
            for (int i = 0; i < _ram.Waves.Count; i++)
            {
                float gap = (me - _ram.Waves.Centre(i)).magnitude - _ram.Waves.Radius(i);
                if (gap > 0f && gap < 2f && Will(who, "ring" + _ram.Waves.Centre(i), Skill))
                {
                    Jump();
                    return;
                }
            }

            // Rocks its hooves shake loose, and the boulders: out of their shade.
            foreach (RockFall.Rock rock in B.Rocks.Falling)
            {
                Vector2 o = me - rock.At;
                float reach = (rock.IsBoulder ? rock.Radius * 0.6f + 1.4f : rock.Radius) + 0.35f, left = rock.Time - rock.Fallen;
                if (rock.Fallen > React && left < 0.7f && o.magnitude < reach && Will(who, "rock" + rock.At, Skill))
                {
                    h.Stick = (o + new Vector2(0.01f, 0f)).normalized;
                    return;
                }
            }

            // The avalanche comes from the north: to the south side of a wall that stands, both behind the same one, for each slide breaks
            // the wall that held it, and there are no more walls than slides.
            if (B.Phase == RamPhase.Above || B.Phase == RamPhase.Leave && B.PhaseTime > 0.6f || B.Slides.Count > 0)
            {
                int wall = -1;
                float nearest = 99f;
                for (int i = 0; i < court.Walls; i++)
                {
                    float far = _stand.Max(one => one.HasValue ? (court.Centre(i) - one.Value).magnitude : 0f);
                    if (court.IsStanding(i) && far < nearest)
                    {
                        nearest = far;
                        wall = i;
                    }
                }

                if (wall >= 0 && Will(who, "lee" + B.Avalanches + wall, Mathf.Lerp(Skill, 1f, 0.6f)))
                {
                    float turn = court.Yaw(wall) * Mathf.Deg2Rad;
                    Vector2 length = new Vector2(Mathf.Cos(turn), -Mathf.Sin(turn)), south = new Vector2(-Mathf.Sin(turn), -Mathf.Cos(turn)), from = me - court.Centre(wall);
                    float beside = Vector2.Dot(from, length);
                    if (Vector2.Dot(from, south) < 1.1f && Mathf.Abs(beside) < 3.4f)
                    {
                        Go(court.Centre(wall) + length * (beside < 0f ? -4f : 4f) + south * 1.6f);
                    }
                    else
                    {
                        Go(court.Centre(wall) + length * (who == 0 ? -0.7f : 0.7f) + south * 1.9f, 0.3f);
                    }

                    return;
                }
            }

            // Its horns.
            float horns = B.TimeToHorns(p.transform.position);
            if (B.Phase == RamPhase.Sweep)
            {
                string swing = "sweep" + B.Attacks(RamAttack.Sweep) + (B.PhaseTime > 0.85f ? "b" : "a");
                if (horns > 0f && Will(who, "parry" + swing, 0.45f))
                {
                    if (horns < 0.16f && Will(who, swing, Skill * 0.8f) && _parryRest[who] <= 0f)
                    {
                        h.Held = Act.Parry;
                        _parryRest[who] = 0.5f;
                    }

                    return;
                }

                if (off.magnitude < 6f && B.PhaseTime > React && Will(who, swing, Skill))
                {
                    if (horns > 0f && horns < 0.3f)
                    {
                        Roll(off);
                    }
                    else
                    {
                        h.Stick = along > 0f ? off.normalized : Vector2.zero;
                    }

                    return;
                }
            }

            // Runs: out of the lane. In the wind-up, those who know the trick stand behind a wall.
            if (B.Phase == RamPhase.Wind || B.Phase == RamPhase.Wheel || B.Phase == RamPhase.Drive)
            {
                bool target = B.TargetId == who;
                float left = B.Phase == RamPhase.Wind ? B.WindTime - B.PhaseTime : B.Phase == RamPhase.Wheel ? _ram.Config.WheelTime - B.PhaseTime : 0f;
                if (_walls && target && B.Phase == RamPhase.Wind && left > 0.25f && Will(who, "wall" + B.Attacks(RamAttack.Run), Skill * 0.9f))
                {
                    int best = -1;
                    float cost = 99f;
                    for (int i = 0; i < court.Walls; i++)
                    {
                        if (court.IsStanding(i))
                        {
                            Vector2 spot = court.Centre(i) + (court.Centre(i) - at).normalized * 2.4f;
                            float c = (spot - me).magnitude;
                            if (c < cost && (spot - court.Middle).magnitude < court.Radius - 0.5f)
                            {
                                cost = c;
                                best = i;
                            }
                        }
                    }

                    if (best >= 0 && cost < left * 6.5f + 1f)
                    {
                        Go(court.Centre(best) + (court.Centre(best) - at).normalized * 2.4f, 0.3f);
                        return;
                    }
                }

                if (_walls && target && court.Ahead(at, off.normalized, 0.4f, off.magnitude, out _) >= 0)
                {
                    return;
                }

                // the wall takes it
                bool lane = along > -1f && Mathf.Abs(aside) < 3f && along < 24f;
                if (B.Phase == RamPhase.Drive && lane && Will(who, "run" + stamp, Skill))
                {
                    float time = along / 17f;
                    if (time < 0.4f && Mathf.Abs(aside) < 2.4f)
                    {
                        Roll(Side(fwd));
                    }
                    else
                    {
                        h.Stick = Side(fwd);
                    }

                    return;
                }

                if (B.Phase != RamPhase.Drive && target && left < _ram.Config.AimLock && Will(who, "run" + (_drives + 1), Skill))
                {
                    h.Stick = Side(off.normalized * -1f);
                    return;
                }

                if (off.magnitude < 6f && B.Phase != RamPhase.Drive)
                {
                    h.Stick = off.normalized;
                    return;
                }

                if (B.Phase == RamPhase.Drive)
                {
                    return;
                }
            }

            // Hooves: out of reach. Kick: out from behind it.
            if (B.Phase == RamPhase.Stamp && off.magnitude < 6f && B.PhaseTime > React && Will(who, "stamp" + B.Attacks(RamAttack.Stamp), Skill))
            {
                Vector2 from = me - (at + fwd * _ram.Config.StampAhead);
                if (B.PhaseTime > 0.45f && from.magnitude < 3.6f)
                {
                    Roll(from);
                }
                else
                {
                    h.Stick = from.normalized;
                }

                return;
            }

            if (B.Phase == RamPhase.Kick && along < 0.5f && off.magnitude < 6f && B.PhaseTime > React && Will(who, "kick" + B.Kicks, Skill))
            {
                Roll((off.normalized + rgt * Mathf.Sign(aside)).normalized);
                return;
            }

            if (B.Phase == RamPhase.Return && (me - B.LandsAt).magnitude < 5f)
            {
                h.Stick = (me - B.LandsAt + new Vector2(0.01f, 0f)).normalized;
                return;
            }

            // Its herd, when it comes close.
            Enemy calf = _arena.Herd.Where(e => e != null && !e.IsDead).OrderBy(e => (Flat(e.transform.position) - me).sqrMagnitude).FirstOrDefault();
            if (calf != null && !B.IsOpen)
            {
                Vector2 to = Flat(calf.transform.position) - me;
                if (to.magnitude < 9f)
                {
                    if (to.magnitude > 1.8f)
                    {
                        h.Stick = to.normalized;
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
                Vector2 spot = at + rgt * (side * 2f) - fwd * 0.3f;
                Vector2 near = at + fwd * Mathf.Clamp(along, -1.8f, 1.8f);
                bool there = (me - near).magnitude < 2.35f;
                if (!there)
                {
                    if (along * 1f > 2f && Mathf.Abs(aside) < 1.6f)
                    {
                        Go(at + rgt * (side * 2.6f) + fwd * 2f, 0.3f);
                    }
                    else
                    {
                        Go(spot, 0.2f);
                    }

                    return;
                }

                Strike(h, p, was, near - me, B.Phase == RamPhase.Jam && B.PhaseTime < 1.4f ? Act.Heavy : Act.Light);
                return;
            }

            // On guard: cut at its flank a little, or keep off.
            if (B.Phase == RamPhase.Stalk && Will(who, "poke" + stamp, 0.35f) && off.magnitude < 6f)
            {
                Vector2 near = at + fwd * Mathf.Clamp(along, -1.8f, 1.8f);
                if (Mathf.Abs(aside) < 2.3f && along < 1f)
                {
                    Strike(h, p, was, near - me);
                }
                else
                {
                    Go(at + rgt * ((aside >= 0f ? 1f : -1f) * 2f) - fwd * 0.5f);
                }

                return;
            }

            Vector2 goal = off.magnitude < 7f ? me + off.normalized * 3f : off.magnitude > 11f ? at : me;
            if ((goal - court.Middle).magnitude > court.Radius - 2f)
            {
                goal = court.Middle + new Vector2(who == 0 ? -4f : 4f, 0f);
            }

            Go(goal);
        }
    }
}
