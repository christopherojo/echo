using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The Mill Hare: out from under its leaps, a parry for its paws, over its sweep, and at it when it has missed.</summary>
    sealed class PairPlaythroughHare : PairFight
    {
        static readonly Vector2 Middle = new Vector2(13f, 208f);
        readonly MillHareArena _arena = Object.FindAnyObjectByType<MillHareArena>();

        MillHare Hare => _arena.Hare;
        MillHareBrain B => Hare.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughHare(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Mill Hare";
        public override bool Begun => _arena.State == MillFightState.Fighting;
        public override bool Won => Hare.IsDefeated;
        public override int Wipes => _arena.Wipes;
        public override float Left => Hare.Health.Fraction;
        public override bool IsOpen => B.IsOpen;
        public override string Doing => B.Phase == HarePhase.Leap ? $"Leap {B.Leaping}" : B.Phase.ToString();
        public override Vector2 At => Flat(B.Position);

        public override bool Threatens => B.Flying.Count > 0 || B.Phase == HarePhase.Tell || B.Phase == HarePhase.Leap || B.Phase == HarePhase.BackKick || B.Phase == HarePhase.Box ||
            B.Phase == HarePhase.Haymaker || B.Phase == HarePhase.Sweep || B.Phase == HarePhase.Stones || B.Phase == HarePhase.Dive || B.Phase == HarePhase.Shed;

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            if (p.IsDead || h.Held != Act.None)
            {
                return;
            }

            MillHareConfig c = Hare.Config;
            float radius = c.ArenaRadius;
            Vector2 me = Flat(p.transform.position), at = At, fwd = Flat(B.Facing).normalized, rgt = new Vector2(fwd.y, -fwd.x), off = me - at;
            float along = Vector2.Dot(off, fwd), aside = Vector2.Dot(off, rgt);
            string round = $"{B.Leaps}.{B.Kicks}.{B.Boxes}.{B.Haymakers}.{B.Sweeps}.{B.Volleys}.{B.Dives}.{B.NextJab}";
            Vector2 Away(Vector2 from) => Safe(me, me - from + new Vector2(0.01f, 0f), Middle, radius);

            foreach (MillHareStone stone in B.Flying)
            {
                Vector2 way = Flat(stone.Velocity).normalized, to = me - Flat(stone.Position);
                float ahead = Vector2.Dot(to, way), beside = to.x * way.y - to.y * way.x, time = ahead / Mathf.Max(1f, Flat(stone.Velocity).magnitude);
                if (ahead < 0f || Mathf.Abs(beside) > 0.95f || time > 0.4f || !Will(who, "stone" + round + stone.Id, Skill))
                {
                    continue;
                }

                Eyes[who] = Flat(stone.Position);
                if (!Will(who, "back" + round + stone.Id, 0.4f))
                {
                    h.Stick = Safe(me, new Vector2(way.y, -way.x) * (beside >= 0f ? 1f : -1f), Middle, radius).normalized;
                }
                else if (time < 0.13f)
                {
                    Parry(h, who);
                }

                return;
            }

            bool comes = B.Phase == HarePhase.Tell && B.TargetLocked && B.PhaseTime > React || B.Phase == HarePhase.Leap || B.Phase == HarePhase.Dive || B.Phase == HarePhase.Perch;
            if (comes && (me - Flat(B.LandsAt)).magnitude < c.LandingRadius + 0.5f && Will(who, "land" + round, Skill))
            {
                if (B.Phase != HarePhase.Tell && B.PhaseLength - B.PhaseTime < 0.22f)
                {
                    Roll(h, who, was, Away(Flat(B.LandsAt)));
                }
                else
                {
                    h.Stick = Away(Flat(B.LandsAt)).normalized;
                }

                return;
            }

            float blow = B.NextBlow;
            if (B.Phase == HarePhase.BackKick && along < 0f && off.magnitude < c.KickRange + 0.6f && B.PhaseTime > React && Will(who, "kick" + round, Skill))
            {
                h.Stick = Safe(me, rgt * SideOf(who, round, aside) + fwd * 0.5f, Middle, radius).normalized;
                return;
            }

            if ((B.Phase == HarePhase.Box || B.Phase == HarePhase.Haymaker) && off.magnitude < 5f && along > -0.5f && blow > 0f)
            {
                bool rightly = Will(who, "paw" + round, Skill);
                if (Will(who, "parry" + round, 0.6f))
                {
                    if (blow < (rightly ? 0.11f : 0.3f))
                    {
                        Parry(h, who);
                    }

                    return;
                }

                if (rightly && B.PhaseTime > React)
                {
                    if (blow < 0.2f)
                    {
                        Roll(h, who, was, Away(at));
                    }
                    else
                    {
                        h.Stick = Away(at).normalized;
                    }

                    return;
                }
            }

            if (B.Phase == HarePhase.Sweep && off.magnitude < c.SweepRange + 0.8f && Will(who, "sweep" + round, Skill))
            {
                if (blow > 0f && blow < 0.24f)
                {
                    Jump(h, who);
                }

                return;
            }

            if (B.Phase == HarePhase.Shed && off.magnitude < c.ShedRadius + 0.6f)
            {
                h.Stick = Away(at).normalized;
                return;
            }

            if (B.IsOpen && B.PhaseTime > React || B.Phase == HarePhase.Idle && Will(who, "poke" + round, Bold))
            {
                if (off.magnitude < 1.9f)
                {
                    Strike(h, p, was, -off);
                }
                else
                {
                    Go(h, me, at + rgt * (who == 0 ? 1.4f : -1.4f), 0.2f);
                }

                return;
            }

            Vector2 goal = off.magnitude < 4f ? me + off.normalized * 2f : off.magnitude > 7f ? at : me;
            if ((goal - Middle).magnitude > radius - 1.5f)
            {
                goal = Middle + new Vector2(who == 0 ? -3f : 3f, 0f);
            }

            Go(h, me, goal);
        }

        public override void Beat()
        {
            Hare.ReceiveHit(Crushing(Flat(B.Facing)));
        }
    }

    /// <summary>The Guard-lord: a parry for the lunge and for some of her swings, over the hook, and each at a bell while she stands behind her ward.</summary>
    sealed class PairPlaythroughLord : PairFight
    {
        static readonly Vector2 Middle = new Vector2(24.5f, 434f);
        static readonly Vector2[] BesideBell = { new Vector2(15.95f, 439.8f), new Vector2(33.05f, 439.8f), new Vector2(28.35f, 424.3f), new Vector2(20.65f, 424.3f) };
        static readonly Vector2[] Bell = { new Vector2(14.3f, 440.2f), new Vector2(34.7f, 440.2f), new Vector2(30f, 423.9f), new Vector2(19f, 423.9f) };
        const float Ground = 9f;

        /// <summary>How fast she runs past somebody (m/s).</summary>
        const float DashSpeed = 20f;
        readonly GuardLordCourt _court = Object.FindAnyObjectByType<GuardLordCourt>();
        readonly bool[] _ready = new bool[4];
        float _struck = -9f;

        GuardLord Lord => _court.Lord;
        GuardLordBrain B => Lord.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughLord(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Guard-lord";
        public override bool LeavesPiece => true;
        public override bool Begun => _court.State == CourtState.Fighting;
        public override bool Won => Lord.IsDisarmed || _court.State == CourtState.Won;
        public override int Wipes => _court.Wipes;
        public override float Left => Lord.Resolve.Fraction;
        public override bool IsOpen => B.Phase == LordPhase.Open;
        public override bool Threatens => B.Attacking || Lord.Waves.Count > 0;
        public override string Doing => Lord.Waves.Count > 0 && !B.Striking ? $"Ring ({B.Phase})" : B.Phase.ToString();
        public override Vector2 At => B.Position;

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            _ready[who] = false;
            if (p.IsDead || h.Held != Act.None)
            {
                return;
            }

            Vector2 me = Flat(p.transform.position), at = At, fwd = B.Facing, rgt = new Vector2(fwd.y, -fwd.x), off = me - at;
            if (OverRings(h, who, me, Lord.Waves))
            {
                return;
            }

            if (Lord.IsWarded)
            {
                AtTheBell(h, me, who);
                return;
            }

            if (B.Attacking && Answer(h, who, was, me, fwd, rgt, off))
            {
                return;
            }

            // An echo where she stands throws her out of her guard or her wind-up.
            if (!IsOpen && off.magnitude < 3f && B.TargetId != p.PlayerIndex)
            {
                MayPlant(p, who, "lord" + Mathf.FloorToInt(Time.time / 12f), 0.55f);
            }

            if (Planting(h, p, who, was, -off))
            {
                return;
            }

            // From the front the shaft catches it: only from behind her.
            bool pokes = B.Phase == LordPhase.Stalk && B.TargetId != p.PlayerIndex && Vector2.Dot(off, fwd) < 0.3f && Will(who, "poke" + B.Attacks(LordPhase.Lunge) + "." + B.Attacks(LordPhase.Reap), Bold);
            if (IsOpen && B.PhaseTime > React || pokes)
            {
                if (off.magnitude < 1.8f)
                {
                    Strike(h, p, was, -off);
                }
                else
                {
                    Go(h, me, at - fwd * 1.2f + rgt * (who == 0 ? 0.7f : -0.7f), 0.2f);
                }

                return;
            }

            Vector2 goal = off.magnitude < 4.3f ? me + off.normalized * 2f : off.magnitude > 7f ? at : me;
            if ((goal - Middle).magnitude > Ground - 2f)
            {
                goal = Middle + new Vector2(who == 0 ? -3f : 3f, 0f);
            }

            Go(h, me, goal);
        }

        /// <summary>Each at their own bell, and all strike at the same moment.</summary>
        void AtTheBell(TestControls h, Vector2 me, int who)
        {
            int bell = _court.Bells.BellOf(who);
            if (bell < 0)
            {
                return; // Struck: waits for the others.
            }

            Vector2 to = BesideBell[bell] - me;
            if (to.magnitude > 0.5f)
            {
                h.Stick = to.normalized;
                return;
            }

            _ready[who] = true;
            h.Stick = (Bell[bell] - me).normalized;
            int ready = System.Array.FindAll(_ready, one => one).Length;
            if (ready >= _court.Bells.Hands && _court.Bells.RestLeft <= 0f && Time.time - _struck > 1.3f)
            {
                _struck = Time.time;
            }

            h.Held = Time.time - _struck < 0.1f ? Act.Light : Act.None;
        }

        bool Answer(TestControls h, int who, Act was, Vector2 me, Vector2 fwd, Vector2 rgt, Vector2 off)
        {
            float along = Vector2.Dot(off, fwd), aside = Vector2.Dot(off, rgt), left = B.Move.HitFrom - B.PhaseTime;
            string round = $"{B.Phase}.{B.Attacks(B.Phase)}";
            bool rightly = Will(who, round, Skill), seen = B.PhaseTime > React;
            Vector2 beside = Safe(me, rgt * SideOf(who, round, aside), Middle, Ground);
            bool butt = B.Phase == LordPhase.Heel ? along < 0.5f && along > -4f : B.Phase == LordPhase.Butt && along > -0.5f && along < 4.4f;
            if ((butt || B.Phase == LordPhase.Lunge && along > -0.5f && along < 7.5f) && Mathf.Abs(aside) < 1.7f)
            {
                if (Will(who, "parry" + round, 0.6f))
                {
                    if (B.TimeToParry > 0f && B.TimeToParry < (rightly ? 0.11f : 0.3f))
                    {
                        Parry(h, who);
                    }
                }
                else if (rightly && seen && left < 0.16f)
                {
                    // She turns with them until so shortly before.
                    Roll(h, who, was, beside);
                }
                else if (rightly && seen)
                {
                    h.Stick = beside.normalized;
                }

                return true;
            }

            bool reaps = (B.Phase == LordPhase.Reap || B.Phase == LordPhase.ReapBack) && off.magnitude < 5.4f;
            if (reaps && Will(who, "parry" + round, 0.6f))
            {
                float lands = B.TimeToReap(new[] { new BossTarget(who, new Vector3(me.x, 0f, me.y), true) });
                if (lands > 0f && lands < (rightly ? 0.11f : 0.3f))
                {
                    Parry(h, who);
                }

                return true;
            }

            if (!rightly)
            {
                return false;
            }

            if (reaps)
            {
                if (left < 0.2f)
                {
                    Jump(h, who);
                }
                else if (seen && off.magnitude < 5f)
                {
                    h.Stick = Safe(me, off, Middle, Ground).normalized;
                }

                return true;
            }

            if (B.Dashing && along > -0.6f && along < 11.5f && aside > -1.7f && aside < 4.1f)
            {
                // Too fast and too wide for a roll: over the hook as she comes by. It hangs out to her right.
                float comes = Mathf.Max(0f, left) + Mathf.Max(0f, along - 1.4f) / DashSpeed;
                if (comes < 0.21f)
                {
                    Jump(h, who);
                }
                else if (seen && aside < -0.5f)
                {
                    h.Stick = Safe(me, -rgt, Middle, Ground).normalized;
                }

                return true;
            }

            if (B.Phase == LordPhase.Leap && (me - B.LeapMark).magnitude < 3.9f && seen)
            {
                if (left < 0.16f && left > 0f && (me - B.LeapMark).magnitude < 3.1f)
                {
                    Jump(h, who);
                }

                h.Stick = Safe(me, me - B.LeapMark + new Vector2(0.01f, 0f), Middle, Ground).normalized;
                return true;
            }

            return false;
        }

        public override void Beat()
        {
            if (Lord.IsWarded)
            {
                Lord.SilenceBells();
            }

            Lord.ReceiveHit(Crushing(B.Facing));
        }
    }

    /// <summary>The customs machine: one holds its eye, the other goes round and rings the bell on its back.</summary>
    sealed class PairPlaythroughMachine : PairFight
    {
        static readonly Vector2 Middle = new Vector2(12f, 365.5f);
        readonly CustomsYard _yard = Object.FindAnyObjectByType<CustomsYard>();

        CustomsMachine Machine => _yard.Machine;
        CustomsMachineBrain B => Machine.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughMachine(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Customs machine";
        public override bool Begun => B.Phase != MachinePhase.Asleep && !Machine.IsDown;
        public override bool Won => Machine.IsDown;
        public override int Wipes => _yard.Wipes;
        public override float Left => Machine.Health.Fraction;
        public override bool IsOpen => B.IsOpenForDamage;
        public override bool Threatens => B.IsAttacking;
        public override string Doing => B.Phase.ToString();
        public override Vector2 At => B.Position;

        /// <summary>That way, or to the middle where a wall is.</summary>
        static Vector2 Inside(Vector2 me, Vector2 way)
        {
            Vector2 to = me + way.normalized * 2f;
            return to.x < 4f || to.x > 20f || to.y < 360.8f || to.y > 370.2f ? Middle - me : way;
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            if (p.IsDead || h.Held != Act.None)
            {
                return;
            }

            Vector2 me = Flat(p.transform.position), at = At, fwd = B.Facing, rgt = new Vector2(fwd.y, -fwd.x), off = me - at;
            float along = Vector2.Dot(off, fwd), aside = Vector2.Dot(off, rgt);

            // Its shield is over its head or behind it: a blow from the front counts, if there is still time to get away.
            bool lets = B.IsShieldAside && B.Phase != MachinePhase.SpinWindup && B.Phase != MachinePhase.Spinning && !(B.TimeToSlam > 0f && B.TimeToSlam < 0.45f);
            if (lets && along > 0f && off.magnitude < 3.4f && Will(who, $"greed{B.Phase}.{B.Slams}.{Mathf.FloorToInt(Time.time / 4f)}", Bold))
            {
                if (off.magnitude < 1.9f)
                {
                    Strike(h, p, was, -off);
                }
                else
                {
                    Go(h, me, at, 1.6f);
                }

                return;
            }

            if (Answer(h, p.transform.position, who, was, rgt, off, along, aside))
            {
                return;
            }

            if (players > 1 && B.TargetId == p.PlayerIndex && !B.IsOpenForDamage)
            {
                // Keeps its eye, a little way off.
                h.Stick = off.magnitude < 2.6f ? Inside(me, off).normalized : off.magnitude > 4f ? -off.normalized : Vector2.zero;
                return;
            }

            if ((B.IsOpenForDamage || along < -0.4f) && off.magnitude < 1.9f)
            {
                Strike(h, p, was, -off);
            }
            else if (along > 0f && !B.IsOpenForDamage)
            {
                Go(h, me, at + rgt * (aside >= 0f ? 2.6f : -2.6f) - fwd * 0.6f, 0.2f);
            }
            else
            {
                Go(h, me, at - fwd * 1.5f, 0.2f);
            }
        }

        bool Answer(TestControls h, Vector3 place, int who, Act was, Vector2 rgt, Vector2 off, float along, float aside)
        {
            Vector2 me = Flat(place);
            string round = $"{B.Phase}.{B.Bashes}.{B.Charges}.{B.Slams}.{B.Spins}";
            bool rightly = Will(who, round, Skill), seen = B.PhaseTime > React;
            if (B.TimeToBash > 0f && B.InBash(place))
            {
                if (Will(who, "parry" + round, 0.65f))
                {
                    if (B.TimeToBash < (rightly ? 0.11f : 0.3f))
                    {
                        Parry(h, who);
                    }
                }
                else if (rightly && B.TimeToBash < 0.22f)
                {
                    Roll(h, who, was, Inside(me, off));
                }

                return true;
            }

            // The quick shove before a bash: a parry takes the hurt out of it.
            if (B.TimeToJab > 0f && B.InBash(place))
            {
                if (Will(who, $"parry{round}.{B.Jabs}", 0.65f) && B.TimeToJab < (rightly ? 0.11f : 0.3f))
                {
                    Parry(h, who);
                }

                return true;
            }

            if (!rightly)
            {
                return false;
            }

            if (B.TimeToSlam > 0f && off.magnitude < 5f)
            {
                if (B.TimeToSlam < 0.2f)
                {
                    Jump(h, who);
                }
                else if (seen)
                {
                    h.Stick = Inside(me, off).normalized;
                }

                return true;
            }

            if ((B.TimeToCharge > 0f && seen || B.Phase == MachinePhase.Charging) && along > -0.5f && Mathf.Abs(aside) < 2f)
            {
                Vector2 beside = Inside(me, rgt * SideOf(who, round, aside));
                if (B.TimeToCharge < 0.15f)
                {
                    Roll(h, who, was, beside);
                }
                else
                {
                    h.Stick = beside.normalized;
                }

                return true;
            }

            if ((B.TimeToSpin > 0f && seen || B.Phase == MachinePhase.Spinning) && off.magnitude < 4.6f)
            {
                h.Stick = Inside(me, off).normalized;
                return true;
            }

            return false;
        }

        public override void Beat()
        {
            B.Expose(2f);
            Machine.ReceiveHit(Crushing(-B.Facing));
        }
    }

    /// <summary>The Valley's two hounds: aside from the one that runs, and at the flank of the one that is open.</summary>
    sealed class PairPlaythroughHounds : PairFight
    {
        readonly HoundsCourt _court = Object.FindAnyObjectByType<HoundsCourt>();

        ValleyHounds Hounds => _court.Hounds;
        HoundsBrain B => Hounds.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughHounds(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Valley Hounds";
        public override bool LeavesPiece => true;
        public override bool Begun => _court.State == CourtState.Fighting;
        public override bool Won => B.IsWon;
        public override int Wipes => _court.Wipes;
        public override float Left => B.Share;
        public override bool IsOpen => B.Dog(0).IsOpen || B.Dog(1).IsOpen;
        public override bool Threatens => B.Dog(0).IsDangerous || B.Dog(1).IsDangerous || B.Held >= 0;
        public override string Doing => $"{B.Figure} {(B.Dog(0).IsDangerous ? B.Dog(0).Act : B.Dog(1).Act)}";
        public override Vector2 At => B.Dog(0).IsDown || !B.Dog(0).Solid ? B.Dog(1).Position : B.Dog(0).Position;
        public override IReadOnlyDictionary<string, int> Hits => Counted<HoundBlow>(Hounds.HitsBy);

        public override IDictionary<string, object> More => new Dictionary<string, object> { ["echoesPlanted"] = Planted, ["lured"] = B.Lures };

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            if (p.IsDead || h.Held != Act.None)
            {
                return;
            }

            if (B.Held == p.PlayerIndex)
            {
                h.Held = Time.frameCount % 6 < 3 ? Act.Light : Act.None;
                return;
            }

            Vector2 me = Flat(p.transform.position), middle = Flat(Hounds.Middle);
            for (int i = 0; i < 2; i++)
            {
                // A high leap has no glint, for nobody can parry it: out of where it comes down.
                Hound high = B.Dog(i);
                Vector2 under = me - high.To - high.Forward * high.PounceAhead;
                if (high.Act == HoundAct.Pounce && high.High && high.Solid && high.Time > React && high.Time < Hound.PounceAt + 0.07f && under.magnitude < Hounds.Config.LandRadius + 0.4f
                    && Will(who, $"high{i}.{_count[i]}", Skill))
                {
                    Vector2 clear = Safe(me, under + new Vector2(0.01f, 0f), middle, Hounds.Radius);
                    if (Hound.PounceAt - high.Time < 0.28f)
                    {
                        Roll(h, who, was, clear);
                    }
                    else
                    {
                        h.Stick = clear.normalized;
                    }

                    return;
                }
            }

            for (int i = 0; i < 2; i++)
            {
                if (B.Dog(i).IsDangerous && Answer(h, who, was, p.transform.position, B.Dog(i)))
                {
                    // It bites in passing: against the way it runs, not after it.
                    Hound dog = B.Dog(i);
                    bool passes = dog.Act == HoundAct.Charge || dog.Act == HoundAct.Bite;
                    Eyes[who] = passes ? me - (dog.Way + dog.Right * (Vector2.Dot(me - dog.Position, dog.Right) >= 0f ? 0.6f : -0.6f)) * 5f : dog.Position;
                    return;
                }
            }

            // First whoever wants to wake the other one, then whoever is open.
            Hound prey = B.Rescuer != null && B.Rescuer.Solid && !B.Rescuer.IsDown
                ? B.Rescuer
                : new[] { B.Dog(0), B.Dog(1) }.Where(dog => dog.Solid && !dog.IsDown).OrderBy(dog => (dog.Position - me).magnitude - (dog.IsOpen ? 8f : 0f)).FirstOrDefault();
            if (prey == null)
            {
                Go(h, me, middle + new Vector2(who % 2 == 0 ? -2f : 2f, 0f));
                return;
            }

            Vector2 to = prey.Position - me;
            if (prey.IsOpen || prey == B.Rescuer)
            {
                Vector2 flank = prey.Position + prey.Right * (Vector2.Dot(-to, prey.Right) >= 0f ? 1.5f : -1.5f);
                if ((me - flank).magnitude < 0.8f)
                {
                    Strike(h, p, was, to);
                }
                else
                {
                    Go(h, me, flank, 0.2f);
                }

                return;
            }

            // An echo is something that runs: the nearer one goes for it.
            if ((B.Figure == HoundsFigure.Prowl || B.Figure == HoundsFigure.Hunt) && to.magnitude > 3.5f && to.magnitude < 9f)
            {
                MayPlant(p, who, "hounds" + Mathf.FloorToInt(Time.time / 20f), 0.5f);
            }

            if (Planting(h, p, who, was, to))
            {
                return;
            }

            Vector2 goal = to.magnitude < 5f ? me - to.normalized * 2f : to.magnitude > 9f ? prey.Position : me;
            if ((goal - middle).magnitude > Hounds.Radius - 2f)
            {
                goal = middle + new Vector2(who % 2 == 0 ? -3f : 3f, 0f);
            }

            Go(h, me, goal);
        }

        // Which of its acts each of them is at, counted: in one hunt they bite many times, and each time is one of its own.
        readonly HoundAct[] _acts = new HoundAct[2];
        readonly float[] _acted = new float[2];
        readonly int[] _count = new int[2];

        public override void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                Hound dog = B.Dog(i);
                bool bites = dog.Act == HoundAct.Bite && _acts[i] == HoundAct.Charge; // the end of the same run
                _count[i] += (dog.Act != _acts[i] || dog.Time < _acted[i]) && !bites ? 1 : 0;
                (_acts[i], _acted[i]) = (dog.Act, dog.Time);
            }
        }

        bool Answer(TestControls h, int who, Act was, Vector3 at, Hound dog)
        {
            Vector2 me = Flat(at), off = me - dog.Position;
            float along = Vector2.Dot(off, dog.Forward), aside = Vector2.Dot(off, dog.Right), left = B.TimeToBlow(dog.Index, at);
            bool runs = along > -0.6f && along < 7f && Mathf.Abs(aside) < 1.7f && (dog.Act == HoundAct.Charge || dog.Act == HoundAct.Bite || B.Figure != HoundsFigure.Hunt && dog.Speed > 5f);
            string blow = $"{dog.Index}.{_count[dog.Index]}";
            if (left < 0f && !runs || !Will(who, blow, Skill))
            {
                return false;
            }

            Vector2 beside = Safe(me, dog.Right * SideOf(who, blow, aside), Flat(Hounds.Middle), Hounds.Radius);
            Hound other = B.Other(dog);

            // Two of them from two sides: nobody parries both.
            bool both = other.IsDangerous && other.Solid && (other.Position - me).magnitude < 7f && Vector2.Angle(other.Position - me, -off) > 70f;
            bool parries = !both && Will(who, "parry" + blow, 0.6f) && _parryRest[who] <= 0f && (left >= 0f || dog.Act == HoundAct.Charge);
            if (parries)
            {
                // They stand, look at it and wait for the teeth.
                if (left >= 0f && left < 0.135f)
                {
                    Parry(h, who);
                }
            }
            else if (left >= 0f ? left < 0.32f : along < 4.2f)
            {
                Roll(h, who, was, beside);
            }
            else
            {
                h.Stick = beside.normalized;
            }

            return true;
        }

        public override void Beat()
        {
            // Nobody beats both before one has got the other up again: unless it has nothing left.
            B.GoOnFrom(0f);
            B.Hurt(0, 1f);
            B.Hurt(1, 1f);
        }
    }

    /// <summary>The players' own double, with the sparring partner its own tests use.</summary>
    sealed class PairPlaythroughDouble : PairFight
    {
        readonly DoubleFight _fight;
        readonly PlayerController[] _party;
        readonly DoubleSparring[] _bots = new DoubleSparring[2];

        public PairPlaythroughDouble(PairSkill skill, int seed, DoubleFight fight, IReadOnlyList<PlayerController> party) : base(skill, seed)
        {
            _fight = fight;
            _party = party.ToArray();
            for (int i = 0; i < 2; i++)
            {
                _bots[i] = new DoubleSparring(fight, i, seed) { Skill = skill.Skill, React = skill.React };
            }
        }

        public override string Name => "The Double";
        public override bool Begun => _fight.Stage == DoubleStage.Fighting;
        public override bool Won => _fight.Stage == DoubleStage.Over;
        public override int Wipes => _fight.Wipes;
        public override float Left => _fight.Brain.Health / Mathf.Max(1f, _fight.Brain.MaxHealth);
        public override bool IsOpen => _fight.Brain.IsOpen;
        protected override BossChain Chain => _fight.Brain?.Chain;
        public override bool Threatens => _party.Any(player => !player.IsDead && _fight.Brain.Playing.Any(one => ComesSoon(one, player)));
        public override string Doing => _fight.Brain.Body.Act.ToString();
        public override Vector2 At => _fight.Brain.Body.At;

        bool ComesSoon(DoubleFighter one, PlayerController player)
        {
            float left = _fight.Brain.TimeToBlow(one, Flat(player.transform.position));
            return left >= 0f && left < 0.8f;
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            _bots[who].Play(h, p, players > 1 ? _party[1 - who] : null);
            Eyes[who] = null;
        }

        public override void Beat()
        {
            DoubleBrain brain = _fight.Brain;
            for (int i = 0; i < MoveLedger.Attacks; i++)
            {
                brain.Strike(0, (GuardMove)i, 0, 900f, brain.Body.At - brain.Body.Forward, false, 0f, Time.time, echo: true);
            }
        }
    }

    /// <summary>
    /// The Lantern Keeper, with the bot that measured him; it also knows how to be with him at the end. Its parries are pressed here:
    /// it counts in frames of a faster clock, and a press of its own would come too late, with their back to him.
    /// </summary>
    sealed class PairPlaythroughKeeper : PairFight
    {
        readonly KeeperFight _fight;
        readonly PlayerController[] _party;
        readonly KeeperBot[] _bots = new KeeperBot[2];
        readonly PairSkill _skill;
        readonly Dictionary<string, float> _errors = new Dictionary<string, float>();
        readonly System.Random _hand;

        // Which part he was in at the end of each lost try, how much he had left and how long it took; and how long each part took in all.
        readonly List<string> _tries = new List<string>();
        readonly SortedDictionary<string, float> _parts = new SortedDictionary<string, float>();
        KeeperPart _part;
        float _share = 1f, _lasted;
        int _wipes, _met, _parried;

        public PairPlaythroughKeeper(PairSkill skill, int seed, KeeperFight fight, IReadOnlyList<PlayerController> party) : base(skill, seed)
        {
            _fight = fight;
            _party = party.ToArray();
            _skill = skill;
            _hand = new System.Random(seed * 53);
            fight.Lost += () =>
            {
                _wipes++;
                _tries.Add($"{_part} at {_share:P0} after {_lasted:F0} s");
                _lasted = 0f;
            };
        }

        KeeperBrain B => _fight.Brain;
        protected override BossChain Chain => B?.Chain;
        public override string Name => "Lantern Keeper";
        public override bool Begun => B != null && B.Stage != KeeperStage.Away && B.Stage != KeeperStage.Arrive && B.Stage != KeeperStage.Over;
        public override bool Won => B != null && B.Stage == KeeperStage.Over;
        public override int Wipes => _wipes;
        public override float Left => B.Share;
        public override bool IsOpen => B.IsOpen;
        public override bool Threatens => B.Stage == KeeperStage.Fight && B.Act != KeeperAct.Idle && B.Act != KeeperAct.Open && B.Act != KeeperAct.FalseEnd && B.Drawing <= 0f;
        public override string Doing => B.Act.ToString();
        public override Vector2 At => Flat(_fight.Middle) + (B != null ? B.Position : Vector2.zero);
        public override IReadOnlyDictionary<string, int> Hits => Counted<KeeperBlow>(_fight.HitsBy);

        public override IDictionary<string, object> More => new Dictionary<string, object> { ["partAtEachWipe"] = _tries, ["secondsInEachPart"] = _parts, ["parriesTried"] = _met, ["parriesPressedInTime"] = _parried };

        public override void Tick()
        {
            if (B == null || B.Stage != KeeperStage.Fight)
            {
                return;
            }

            // Kept from frame to frame: when a try is lost, he has already begun again.
            (_part, _share) = (B.Part, B.Share);
            _lasted += Time.deltaTime;
            string part = B.Part.ToString();
            _parts[part] = (_parts.TryGetValue(part, out float so) ? so : 0f) + Time.deltaTime;
        }

        /// <summary>He looks at what comes, and parries it. False while there is nothing to parry yet.</summary>
        bool Parries(TestControls h, PlayerController p, int who)
        {
            const float Waits = 0.3f, Ahead = 0.12f;
            Vector2 middle = Flat(_fight.Middle), at = Flat(p.transform.position) - middle, off = at - B.Position;
            float left = B.Stage == KeeperStage.Fight ? B.TimeToBlow(who, at) : -1f;
            if (left <= 0f || left > Waits || B.Act == KeeperAct.Prod && Vector2.Dot(off, B.Forward) < 0f)
            {
                return false;
            }

            Vector2 from = B.Position;
            foreach (KeeperMirror mirror in B.Mirrors)
            {
                from = B.Act == KeeperAct.Mirror && mirror.Player == who && !mirror.Struck && Mathf.Abs(mirror.StrikesAt - B.Time - left) < 0.02f ? mirror.At : from;
            }

            foreach (KeeperPast past in B.Pasts)
            {
                from = past.TargetId == who && past.CanBeParried && !past.Broken && Mathf.Abs(past.TimeToBlow(at, who) - left) < 0.02f ? past.At : from;
            }

            from = B.Self != null && Mathf.Abs(B.TimeToSelf(who, at, heavy: false) - left) < 0.02f ? B.Self.At : from;

            // A swing reaches them sooner or later as they move, and it is still the same one.
            bool swings = B.Act == KeeperAct.Swing || B.Act == KeeperAct.SwingBack;
            string blow = $"{B.Act}.{B.Times(B.Act)}.{_wipes}.{(swings ? 0 : Mathf.RoundToInt((B.Time + left) * 4f))}";
            if (!_errors.TryGetValue(who + blow, out float error))
            {
                _errors[who + blow] = error = (float)(_hand.NextDouble() + _hand.NextDouble() - 1.0) * 2.4f * _skill.Off;
                _met++;
            }

            h.Held = Act.None;
            h.Stick = Vector2.zero;
            Eyes[who] = middle + from;
            if (left < Ahead + error && _parryRest[who] <= 0f && Will(who, blow, Skill))
            {
                h.Held = Act.Parry;
                _parryRest[who] = 0.3f;
                _parried++;
            }

            return true;
        }

        /// <summary>
        /// The pole comes before the lantern and can't be parried: out of its reach, but not out of the lantern's, or behind him. True while
        /// that is all there is time for.
        /// </summary>
        bool KeepsOff(TestControls h, PlayerController p, int who)
        {
            if (B.Stage != KeeperStage.Fight || B.Act != KeeperAct.Swing && B.Act != KeeperAct.SwingBack || B.Time < React)
            {
                return false;
            }

            Vector2 off = Flat(p.transform.position) - Flat(_fight.Middle) - B.Position;
            float far = off.magnitude, over = KeeperMoves.ActTime(B.Act, KeeperMoves.PoleFrames(B.Act).y / 30f, _fight.Config.SwingPace), reach = _fight.Config.Pole.Reach;
            if (B.Time > over || far > 5f || Vector2.Dot(off.normalized, B.Forward) < -0.35f || !Will(who, $"pole{B.Act}.{B.Times(B.Act)}.{_wipes}", Skill))
            {
                return false;
            }

            h.Held = Act.None;
            h.Stick = far < reach + 0.55f ? off.normalized : far > reach + 0.85f ? -off.normalized * 0.5f : Vector2.zero;
            return far < reach + 0.4f;
        }

        /// <summary>
        /// Between the two beams, a little ahead of the middle of the dark, and a blow only when there is dark enough left for as long as it
        /// takes. False when there is none to follow.
        /// </summary>
        bool Follows(TestControls h, PlayerController p, int who, Act was)
        {
            if (B.Stage != KeeperStage.Fight || B.Act != KeeperAct.Beam && B.Act != KeeperAct.BeamStart || B.BeamCount < 2 || _party.Any(one => one.IsDead) || B.Time < React || !Will(who, $"beam{B.Times(KeeperAct.BeamStart)}.{_wipes}", Skill))
            {
                return false;
            }

            Vector2 off = Flat(p.transform.position) - Flat(_fight.Middle) - B.Position;
            float now = Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg, dark = B.BeamHeading + (who == 0 ? 90f : -90f);
            float turn = Mathf.DeltaAngle(now, dark + Mathf.Clamp(B.BeamSpeed * 0.3f, -16f, 16f)), goes = (now + Mathf.Clamp(turn, -45f, 45f)) * Mathf.Deg2Rad;
            float near = Mathf.Abs(turn) < 40f ? 1.7f : Mathf.Clamp(off.magnitude, 2.4f, 4f);
            Vector2 to = new Vector2(Mathf.Sin(goes), Mathf.Cos(goes)) * near - off;
            h.Held = Act.None;
            h.Stick = to.magnitude > 0.15f ? Vector2.ClampMagnitude(to * 1.6f, 1f) : Vector2.zero;
            if (B.Act == KeeperAct.Beam && B.Time > 0.4f && off.magnitude < 2.1f && Mathf.Abs(turn) < 14f)
            {
                Eyes[who] = Flat(_fight.Middle) + B.Position;
                Strike(h, p, was, -off);
            }

            return true;
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = h.Held;
            _parryRest[who] -= Time.deltaTime;
            _bots[who] ??= new KeeperBot(_fight, h, p, players > 1 ? _party[1 - who] : null, who, _skill.Slips, _skill.Off, _skill.React, KeeperBot.Way.Plays, Seed);
            _bots[who].Think(Time.deltaTime);
            Eyes[who] = null;
            h.Held &= ~Act.Parry;
            if (!p.IsDead && p.IsGrounded && !Follows(h, p, who, was) && !KeepsOff(h, p, who))
            {
                Parries(h, p, who);
            }
        }

        public override void Beat()
        {
            if (B.Stage == KeeperStage.Fight)
            {
                B.Strike(0, -B.Forward, false, 9999f, out _);
            }
        }
    }

    /// <summary>
    /// The one who runs round the broken bridge: they close in from both sides, and strike as soon as it stands at bay. When it turns on one
    /// of them, that one parries its blow or rolls away along the ring, and then it stands open.
    /// </summary>
    sealed class PairPlaythroughRunner : PairFight
    {
        static readonly Vector2 Middle = new Vector2(52f, 80f);
        const float Ring = 12.2f;

        readonly BridgeRunner _runner = Object.FindAnyObjectByType<BridgeRunner>();
        readonly CapitalIsle _isle = Object.FindAnyObjectByType<CapitalIsle>();
        readonly PlayerController[] _party;
        readonly int _loose;
        readonly Dictionary<string, int> _caught = new Dictionary<string, int>();
        int _blows, _bays, _coils = -1;
        RunnerState _was;

        /// <summary>The first one comes at it from ahead, against the way the angles grow; the other one from the other side.</summary>
        bool _ahead;

        public PairPlaythroughRunner(PairSkill skill, int seed, IReadOnlyList<PlayerController> party) : base(skill, seed)
        {
            _loose = _isle.Loose;
            _party = party.ToArray();
        }

        RunnerChase Chase => _runner.Chase;
        protected override BossChain Chain => Chase.Chain;
        public override string Name => "Bridge Runner";

        /// <summary>It runs from the first moment on: the hunt is on while one of them is on its ring.</summary>
        public override bool Begun => !Won && _party.Any(player => !player.IsDead && IsOnRing(player));
        public override bool Won => Chase.State == RunnerState.Held || _isle.Loose > _loose;
        public override int Wipes => 0;
        public override float Left => Chase.Coils / 3f;
        public override bool IsOpen => Chase.State == RunnerState.Open;
        public override bool Threatens => Chase.State == RunnerState.Draws || Chase.State == RunnerState.Lunges || Chase.State == RunnerState.Strikes;
        public override bool HasCompany => true;
        public override string Doing => Chase.State.ToString();
        public override Vector2 At => Flat(_runner.At);
        public override IDictionary<string, object> More => new Dictionary<string, object> { ["timesAtBay"] = _bays, ["itsOwnBlows"] = _blows, ["caughtWhile"] = _caught };

        static bool IsOnRing(PlayerController player)
        {
            Vector3 at = player.transform.position;
            return Mathf.Abs((Flat(at) - Middle).magnitude - Ring) < 3.4f && at.y > 4f && at.y < 9.5f;
        }

        static float AngleOf(Vector2 at) => Mathf.Atan2(at.y - Middle.y, at.x - Middle.x) * Mathf.Rad2Deg;

        /// <summary>How far one of them has to run to it round the ring if they come from ahead of it, or from behind (m).</summary>
        float Round(int who, bool ahead)
        {
            float off = AngleOf(Flat(_party[who].transform.position)) - Chase.Angle;
            return Mathf.Repeat(ahead ? off : -off, 360f) * Mathf.Deg2Rad * Ring;
        }

        public override void Tick()
        {
            if (Won)
            {
                return;
            }

            RunnerState now = Chase.State;
            _blows += now == RunnerState.Lunges && _was != now ? 1 : 0;
            _bays += now == RunnerState.AtBay && _was != now ? 1 : 0;
            if (_coils > Chase.Coils)
            {
                string was = _was.ToString();
                _caught[was] = (_caught.TryGetValue(was, out int times) ? times : 0) + 1;
            }

            (_was, _coils) = (now, Chase.Coils);

            // Whoever comes from which side: so that the longer of the two ways is the shorter one, and not a new plan at every step.
            float so = Mathf.Max(Round(0, _ahead), Round(1, !_ahead)), other = Mathf.Max(Round(0, !_ahead), Round(1, _ahead));
            _ahead = other + 6f < so ? !_ahead : _ahead;
        }

        /// <summary>Until its blow lands (s); far off when none is on its way.</summary>
        float Lands => Chase.TimeToBlow > 0f ? Chase.TimeToBlow : 9f;

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            if (p.IsDead || h.Held != Act.None)
            {
                return;
            }

            Vector2 me = Flat(p.transform.position), to = At - me, off = me - Middle, grows = new Vector2(-off.y, off.x).normalized;
            Vector2 keeps = off.normalized * ((Ring - off.magnitude) * 0.6f);
            if (!IsOnRing(p))
            {
                Go(h, me, Middle + off.normalized * Ring);
                return;
            }

            PlayerController partner = _party[1 - who];
            bool ahead = players > 1 && !partner.IsDead && IsOnRing(partner) ? (who == 0) == _ahead : Round(who, true) < Round(who, false);
            Vector2 near = ahead ? -grows : grows, on = (near + keeps).normalized, back = (-near + keeps).normalized;
            bool bay = Chase.State == RunnerState.AtBay || Chase.State == RunnerState.Strikes;
            float mine = Mathf.Abs(Mathf.DeltaAngle(Chase.Aim, AngleOf(me))), theirs = partner.IsDead ? 999f : Mathf.Abs(Mathf.DeltaAngle(Chase.Aim, AngleOf(Flat(partner.transform.position))));
            bool atMe = (Chase.State == RunnerState.Draws || Chase.State == RunnerState.Lunges) && mine <= theirs && to.magnitude < 7f;
            string blow = $"runner{_blows}.{_bays}.{Chase.Blow}";

            // A blow of theirs that lands before its own does goes first.
            bool first = Chase.CanBeCaught && to.magnitude < 2f && (p.IsAttacking || Lands > 0.3f);
            if ((atMe || bay && to.magnitude < 2.6f) && Lands < 0.6f && !first)
            {
                bool rightly = Will(who, blow, Skill);
                if (Will(who, "parry" + blow, 0.6f))
                {
                    if (Lands < (rightly ? 0.12f : 0.3f))
                    {
                        Parry(h, who);
                    }
                }
                else if (rightly && Lands < 0.2f)
                {
                    Roll(h, who, was, back);
                }

                return;
            }

            if (Chase.CanBeCaught)
            {
                // It is at bay, or has missed: in, and strike. Not into its stroke, if that would come first.
                if (to.magnitude < 1.9f)
                {
                    Strike(h, p, was, to);
                }
                else if (!bay || Lands > 0.25f + to.magnitude / 7f || to.magnitude > 3.2f)
                {
                    h.Stick = (to.normalized + keeps * 0.5f).normalized;
                }

                return;
            }

            // It leaps over whoever only stands there, and past it nobody is between it and the way out.
            h.Stick = to.magnitude > 2.4f ? on : back;
        }

        public override void Beat()
        {
            Chase.Catch();
        }
    }
}
