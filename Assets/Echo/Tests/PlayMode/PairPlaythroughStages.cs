using System.Collections.Generic;
using System.Linq;
using Echo.Capital;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Player;
using Echo.Tutorial;
using Echo.Valley;
using Echo.World;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The way through each stage: where they walk, what they have to work, and whom they meet at its end.</summary>
    public sealed partial class PairPlaythrough
    {
        IEnumerable<Step> Steps(string scene)
        {
            switch (scene)
            {
                case "Awakening": return Awakening();
                case "WarFront": return WarFront();
                case "SaltPans": return SaltPans();
                case "Greenwood": return Greenwood();
                case "Highmarch": return Highmarch();
                case "BuriedPass": return BuriedPass();
                case "Ashforge": return Ashforge();
                case "Fenlight": return Fenlight();
                case "LostValley": return LostValley();
                default: return OldCapital();
            }
        }

        // ---- Awakening -------------------------------------------------------------------------------------------------------

        IEnumerable<Step> Awakening()
        {
            Step waking = Riddle("Waking", who => Body(who).Held = Time.frameCount % 30 < 4 ? Act.Light : Act.None, () => _step.Time > 5f);
            waking.GoesOn = true;
            yield return waking;
            yield return Walk("To the thorns", W(0f, 6f), W(1.5f, 17f), W(0f, 25.4f));
            yield return Riddle("Over the low wall", who =>
            {
                // Off the ground just before it, one beside the other.
                Vector3 me = Player(who).transform.position;
                float aside = who == 0 ? -0.6f : 0.6f;
                bool over = me.z > 28.8f;
                Body(who).Stick = over ? Vector2.zero : new Vector2(Mathf.Clamp(aside - me.x, -1f, 1f), 1f).normalized;
                Body(who).Held = me.z > 26.2f && !over ? Act.Jump : Act.None;
            }, () => Player(0).transform.position.z > 28.6f && Player(1).transform.position.z > 28.6f, () => PutBothAt(W(0f, 29.2f)), 15f);
            foreach (Step step in Barriers(0f, 60f))
            {
                yield return step;
            }

            foreach (Lesson lesson in new[] { Lesson.Combo, Lesson.Dodge, Lesson.Parry })
            {
                yield return Learn(lesson);
            }

            yield return Walk("Down the road", W(-9f, 78f), W(-9f, 82.5f), W(-3f, 86f), W(0f, 92f), W(3f, 98.5f));
            yield return DrawnBridge();
            yield return Walk("Over the bridge", W(4f, 100.6f), W(6f, 106f));
            foreach (Step step in Barriers(60f, 135f))
            {
                yield return step;
            }

            yield return Walk("To the echo's gate", W(13f, 128f), W(13f, 136f), W(13f, 142f));
            yield return EchoGateStep();
            var upgrade = The<FirstUpgrade>();
            yield return Riddle("The first upgrade", who => StandAt(who, W(12.4f + 1.8f * who, 158f), 1f), () => !upgrade.Gate.activeSelf, LessonsInTheWay.Clear, 40f, W(13f, 158f));
            yield return Walk("Through the orchard", W(13f, 152f), W(13f, 160f), W(13f, 167f), W(13f, 178f), W(13f, 188f), W(13f, 196f));
            foreach (Step step in Boss(new PairPlaythroughHare(_skill, _seed), 40f, W(13f, 200f), W(13f, 205f)))
            {
                yield return step;
            }

            yield return MillShard();
            yield return Walk("Past the mill", W(13f, 216f), W(13.6f, 225f), W(18f, 230f), W(25.4f, 233.6f), W(31.4f, 239f), W(31.6f, 246f), W(29f, 251f));
            yield return Exit(W(28f, 257f));
        }

        /// <summary>One of them strikes the lever of the winch beside the bridge whenever it glows; the other one waits at the edge.</summary>
        Step DrawnBridge()
        {
            var bridge = The<BridgeWinch>();
            Vector3 winch = bridge.Lever.GetComponent<Collider>().bounds.center;
            return Riddle("The drawn bridge", who =>
            {
                if (who == 1)
                {
                    StandAt(1, bridge.transform.TransformPoint(new Vector3(1.6f, 0f, -2.8f)));
                }
                else if (bridge.Lever.Glows)
                {
                    StrikeAt(0, winch, 1.9f);
                }
            }, () => bridge.IsOut, bridge.Solve, 30f, W(3f, 98.5f));
        }

        IEnumerable<Step> Barriers(float from, float to)
        {
            foreach (WayBarrier barrier in Object.FindObjectsByType<WayBarrier>(FindObjectsSortMode.None).Where(one => one.transform.position.z >= from && one.transform.position.z < to).OrderBy(one => one.transform.position.z).ToArray())
            {
                Vector3 at = barrier.transform.position;
                float charge = 0f;
                yield return Riddle($"{barrier.name} ({barrier.Needs})", who =>
                {
                    if (who == 1 && !barrier.IsForEach)
                    {
                        StandAt(1, at + new Vector3(1.6f, 0f, -3.4f), 0.8f);
                        return;
                    }

                    Vector3 stand = at + new Vector3(who == 0 ? -0.6f : 0.6f, 0f, -1.7f);
                    if (barrier.Needs == BlowNeeded.Any || !StandAt(who, stand))
                    {
                        if (barrier.Needs == BlowNeeded.Any)
                        {
                            StrikeAt(who, at + Vector3.right * (who == 0 ? -0.6f : 0.6f), 2.3f);
                        }

                        return;
                    }

                    // A heavy blow, or one held until it is full.
                    charge += who == 0 ? Tick : 0f;
                    Body(who).Stick = Vector2.Angle(Flat(Player(who).transform.forward), Vector2.up) > 15f ? Vector2.up : Vector2.zero;
                    float hold = barrier.Needs == BlowNeeded.ChargedHeavy ? 2f : 0.15f;
                    Body(who).Held = Mathf.Repeat(charge, hold + 1.2f) < hold ? Act.Heavy : Act.None;
                }, () => barrier.IsBroken, () =>
                {
                    for (int i = 0; i < 40 && !barrier.IsBroken; i++)
                    {
                        barrier.ReceiveHit(new HitInfo(10f, AttackKind.Heavy, -1, Vector3.forward, 0f, attackerIndex: i % 2, chargeLevel: 2));
                    }
                }, 30f, barrier.Needs == BlowNeeded.Any ? W(at.x, at.z - 2f) : W(at.x, at.z - 4f));
            }
        }

        /// <summary>One of the three remembered lessons: what it asks for, over and over, until both have it.</summary>
        Step Learn(Lesson lesson)
        {
            var director = The<TutorialDirector>();
            float middle = lesson == Lesson.Combo ? 35f : lesson == Lesson.Dodge ? 55f : 73f;
            return Riddle($"Lesson {lesson}", who =>
            {
                PlayerController me = Player(who);
                TestControls hands = Body(who);
                bool passed = director.Progress.HasPassed(lesson, me.GetInstanceID());
                Vector3 stand = W(who == 0 ? -3f : 3f, middle);
                if (director.Progress.PhaseOf(lesson) != LessonPhase.Practising || passed)
                {
                    StandAt(who, stand, 1f);
                    return;
                }

                if (lesson == Lesson.Combo)
                {
                    ComboState combo = me.GetComponent<PlayerCombat>().Combo;
                    if (combo.IsAttacking || StandAt(who, stand, 1.5f))
                    {
                        hands.Held = !combo.IsAttacking ? Time.frameCount % 8 < 4 ? Act.Light : Act.None : combo.Elapsed > 0.44f && Time.frameCount % 6 < 3 ? Act.Light : Act.None;
                    }
                }
                else if (lesson == Lesson.Dodge)
                {
                    DodgeDrill drill = director.DodgeOf(me);
                    if (drill != null && drill.Phase == DrillPhase.Locked)
                    {
                        // Out of the lane, on the side where the room is.
                        Vector2 lane = Flat(drill.Direction).normalized, right = new Vector2(lane.y, -lane.x);
                        hands.Stick = right * (Vector2.Dot(right, Flat(stand - me.transform.position)) >= 0f ? 1f : -1f);
                        hands.Held = Time.frameCount % 6 < 3 ? Act.Roll : Act.None;
                    }
                    else if (!me.IsRolling)
                    {
                        StandAt(who, stand, 1.5f);
                    }
                }
                else
                {
                    ParryDrill drill = director.ParryOf(me);
                    if (drill != null && drill.Phase == DrillPhase.Aiming)
                    {
                        // Turned to the blade, and the guard goes up just before it lands.
                        Vector2 to = Flat(director.ParryFrom(me)).normalized;
                        hands.Stick = Vector2.Angle(Flat(me.transform.forward), to) > 25f && drill.TimeToContact > 0.12f ? to : Vector2.zero;
                        hands.Held = drill.TimeToContact < 0.1f ? Act.Parry : Act.None;
                    }
                    else
                    {
                        StandAt(who, stand, 1.5f);
                    }
                }
            }, () => _step.Time > 0.5f && director.Progress.IsDone(lesson) && !director.IsSeamClosed(lesson), () =>
            {
                director.Progress.ReportSuccess(lesson);
            }, 75f, lesson == Lesson.Combo ? new[] { W(0f, 34f) } : lesson == Lesson.Dodge ? new[] { W(-8f, 42f), W(-8f, 47f), W(-5f, 50.5f), W(0f, 53f) } : new[] { W(9f, 60f), W(9f, 64.5f), W(5f, 70f), W(0f, 72f) });
        }

        /// <summary>Each does it for themself, one after the other: an echo that strikes the first disc, and their own blade on the second while it rings.</summary>
        Step EchoGateStep()
        {
            var gate = The<EchoGate>();
            float planted = -9f, before = -1f;
            Vector3 Before(int disc) => gate.DiscAt(disc) + Vector3.back * 1.4f;
            return Riddle("The echo's gate", who =>
            {
                int turn = gate.State.HasDone(Player(0).PlayerIndex) ? 1 : 0;
                if (who != turn)
                {
                    StandAt(who, W(14.6f, 139f), 1f);
                    return;
                }

                if (before != turn)
                {
                    (before, planted) = (turn, -9f);
                }

                if (_clock - planted < 6f)
                {
                    // The echo stands there, goes through it once more and strikes: until it rings they wait at the other disc.
                    if (_clock - planted > 0.7f && StandAt(who, Before(EchoGateState.Living), 0.5f))
                    {
                        Body(who).Stick = PairLook.Off(Player(who), Vector2.up) > 15f ? Vector2.up : Vector2.zero;
                        if (gate.State.Ringing(EchoGateState.Echoed, Player(who).PlayerIndex) > 0f)
                        {
                            StrikeAt(who, gate.DiscAt(EchoGateState.Living), 2.3f);
                        }
                    }

                    return;
                }

                if (TakesEcho(who, Before(EchoGateState.Echoed), gate.DiscAt(EchoGateState.Echoed)))
                {
                    Body(who).Held = Time.frameCount % 8 < 4 ? Act.Light : Act.None;
                }

                if (Echoes(Player(who)).Phase == EchoPhase.Recording)
                {
                    planted = _clock;
                }
            }, () => gate.IsOpen, LessonsInTheWay.Clear, 60f, W(13f, 143f));
        }

        /// <summary>What the hare leaves lies in its yard, and the gate behind stays shut until it is taken.</summary>
        Step MillShard()
        {
            var arena = The<Echo.Bosses.MillHareArena>();
            return Riddle("The hare's shard", who =>
            {
                if (arena.Shard.activeInHierarchy)
                {
                    StandAt(who, arena.Shard.transform.position, 0.2f);
                }
            }, () => arena.ShardsTaken > 0 && _step.Time > 1f, () => PutBothAt(arena.Shard.transform.position), 25f);
        }

        // ---- War Front ---------------------------------------------------------------------------------------------------------

        IEnumerable<Step> WarFront()
        {
            yield return Walk("Onto the downs", W(-12f, 4.1f, 92f));
            yield return Door();
            yield return Walk("Over the downs", W(-5f, 4.9f, 106f), W(5f, 6.2f, 114f), W(11f, 7.8f, 125f), W(8f, 9.2f, 136f), W(0f, 10.4f, 145f), W(-4f, 10.5f, 153f), W(-3f, 9.85f, 162f), W(5f, 7.4f, 171f),
                W(14f, 4.85f, 179f), W(20f, 3f, 188f), W(19f, 1.87f, 199f), W(13f, 0f, 216f), W(13f, 0f, 222f));
            yield return Walk("The front", W(13f, 0f, 234f), W(13f, 0f, 244f), W(13f, 0f, 252f));
            MeleeKnot knot = Object.FindObjectsByType<MeleeKnot>(FindObjectsSortMode.None).OrderBy(one => Mathf.Abs(one.transform.position.x - 13f)).FirstOrDefault();
            if (knot != null)
            {
                yield return Riddle("Through the melee", who => StrikeAt(who, knot.transform.position + Vector3.right * (who == 0 ? -0.5f : 0.5f), 2.2f), () => !knot.Round.Solid || !knot.gameObject.activeInHierarchy, () => knot.Round.Break(), 30f);
            }

            yield return Walk("To the market", W(13f, 0f, 262f), W(13f, 0f, 268f), W(11.2f, 0f, 276f));
            if (_friend != null)
            {
                yield return Riddle("The friend hauls up the beam", who => StandAt(who, W(who == 0 ? 11f : 13f, 0f, 278f), 0.5f), () => _friend.HasHelped, null, 9f);
            }

            yield return Walk("Under the beam", W(12f, 0f, 290f), W(12f, 0f, 304f), W(12f, 0f, 316f), W(12f, 0f, 326f), W(12f, 0f, 336f), W(12f, 0f, 343.4f));
            yield return TwinBells();
            yield return Walk("To the customs yard", W(12f, 0f, 353f), W(12f, 0f, 358f));
            foreach (Step step in Boss(new PairPlaythroughMachine(_skill, _seed), 40f, W(12f, 0.8f, 362f)))
            {
                yield return step;
            }

            yield return Walk("Down the coast", W(12f, 0.75f, 374.6f), W(9.3f, 1.5f, 380f), W(8.3f, 2.9f, 385.6f), W(11.3f, 4.34f, 391.2f), W(17.6f, 4.4f, 395f), W(24.6f, 4.28f, 394f), W(30.1f, 2.7f, 391.4f), W(34.7f, 0.75f, 388.9f),
                W(39f, 0.75f, 388f));
            DryTide[] tides = Object.FindObjectsByType<DryTide>(FindObjectsSortMode.None).OrderBy(tide => tide.transform.position.x).ToArray();
            yield return AfterTheWave("The first dry tide", tides.FirstOrDefault(), W(39.8f, 0.75f, 388f));
            yield return Walk("Over the first tide", W(46f, 0.4f, 388f), W(54.6f, 0.75f, 388f), W(57f, 0.75f, 392f));
            yield return AfterTheWave("The second dry tide", tides.LastOrDefault(), W(57f, 0.75f, 392.8f));
            yield return Walk("Over the second tide", W(57f, 0.4f, 399f), W(57f, 0.75f, 407f), W(52.8f, 0.85f, 410.5f), W(45f, 3.05f, 413.8f), W(39.2f, 3.77f, 414.6f), W(32f, 5.48f, 416.4f), W(25f, 5.5f, 418f));
            foreach (Step step in Boss(new PairPlaythroughLord(_skill, _seed), 40f, W(24.5f, 6.5f, 424.2f), W(24.5f, 6.5f, 430f)))
            {
                yield return step;
            }

            yield return Exit(W(30f, 474f), W(24.5f, 6.5f, 444f), W(27f, 452f), W(30f, 464f));
        }

        /// <summary>Waits on the bank until a wave has gone by, and then there is time to cross. No wave comes unless somebody stands near.</summary>
        Step AfterTheWave(string name, DryTide tide, Vector3 bank)
        {
            int before = -1;
            return Riddle(name, who =>
            {
                Vector2 off = Flat(tide.transform.position - bank).normalized;
                StandAt(who, bank + new Vector3(off.y, 0f, -off.x) * (who == 0 ? 0.6f : -0.6f), 0.4f);
                before = before < 0 && tide.Cycle.Wanted ? tide.Cycle.Sweeps : before;
            }, () => tide == null || before >= 0 && tide.Cycle.Sweeps > before && tide.Cycle.Phase == TidePhase.Dry && tide.Cycle.PhaseTime < 0.3f, null, 25f);
        }

        /// <summary>Each plants an echo that strikes a bell, both at once; when those ring, both strike again.</summary>
        Step TwinBells()
        {
            var tide = The<TideLock>();
            StrikeBell[] bells = Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).Where(bell => Mathf.Abs(bell.transform.position.z - 350f) < 6f).OrderBy(bell => bell.transform.position.x).ToArray();
            var armed = new bool[2];
            float struck = -9f, rang = -9f;
            return Riddle("The twin bells", who =>
            {
                Vector3 bell = bells[who].transform.position, spot = W(who == 0 ? 9.3f : 14.7f, 0f, 350f);
                if (_clock - struck < 6f)
                {
                    // Both echoes strike once more what they struck: when they hear that, both strike as well.
                    armed[who] = false;
                    rang = rang < struck && _clock - struck > 0.8f && bells.Any(one => one.LastWasEcho) && tide.Bells.Lit > 0 ? _clock : rang;
                    bool now = rang > struck && _clock - rang > _skill.React && _clock - rang < _skill.React + 0.12f;
                    Body(who).Held = now || _clock - struck < 0.12f ? Act.Light : Act.None;
                    if (_clock - struck > 0.6f && !Player(who).IsAttacking && PairLook.Off(Player(who), Flat(bell - Player(who).transform.position)) > 30f && Echoes(Player(who)).Phase != EchoPhase.Recording)
                    {
                        Body(who).Stick = Flat(bell - Player(who).transform.position).normalized;
                    }

                    return;
                }

                // Both take their echo to hand, and strike in the same moment.
                armed[who] = TakesEcho(who, spot, bell);
                if (armed[0] && armed[1])
                {
                    struck = _clock;
                    Body(0).Held = Body(1).Held = Act.Light;
                }
            }, () => tide.WayClear, () =>
            {
                for (int who = 0; who < bells.Length; who++)
                {
                    foreach (bool byEcho in new[] { false, true })
                    {
                        bells[who].ReceiveHit(new HitInfo(5f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: who, isEcho: byEcho));
                    }
                }
            }, 70f, W(12f, 0f, 343.8f));
        }

        // ---- Salt Pans ----------------------------------------------------------------------------------------------------------

        IEnumerable<Step> SaltPans()
        {
            yield return Walk("Off the landing", W(3.4f, 1.6f));
            yield return Door();
            yield return Walk("Over the causeways", W(8.6f, 3.6f), W(13.6f, 7.4f), W(14.6f, 12.4f), W(11.4f, 16.4f), W(5.6f, 20f), W(3.4f, 25f), W(-0.6f, 29.4f), W(-2.2f, 31.4f), W(-2.4f, 1.3f, 37.6f), W(-1.4f, 1.3f, 40f), W(0f, 1.3f, 43.2f));
            yield return Walk("Over the mast to the wreck", W(-5.4f, 1.3f, 44.4f), W(-7f, 1.3f, 48f), W(-11f, 1.3f, 49.4f), W(-15.4f, 1.3f, 48.4f), W(-18.8f, 0.2f, 41f), W(-18.6f, 0.2f, 34.4f), W(-21.4f, 1.3f, 35.2f), W(-24f, 1.9f, 37.6f), W(-27.2f, 3.2f, 40.6f), W(-30f, 3.6f, 42.2f));
            var bell = The<BellSeal>();
            Vector3 mouth = bell.transform.position;
            yield return Riddle("The wreck's bell", who =>
            {
                if (who == 1 || !bell.Calls)
                {
                    StandAt(who, W(mouth.x + (who == 0 ? 0f : 1.8f), mouth.y - 0.5f, mouth.z - 1.6f), 0.6f);
                    return;
                }

                StrikeAt(0, mouth, 1.8f);
            }, () => bell.IsDone, () =>
            {
                for (int i = 0; i < 12 && !bell.IsDone; i++)
                {
                    bell.Work.Tick(20f);
                    bell.Work.Strike(false);
                }
            }, 80f, W(mouth.x, mouth.y - 0.5f, mouth.z - 2f));

            yield return Walk("To the wheels", W(-30f, 3.6f, 42.2f), W(-27.2f, 3.2f, 40.6f), W(-24f, 1.9f, 37.6f), W(-21.4f, 1.3f, 35.2f), W(-19f, 0.2f, 41f), W(-19.6f, 0.2f, 47f), W(-24.4f, 0.2f, 53f), W(-26.4f, 0.2f, 60f), W(-30f, 0.2f, 67f));
            var valves = The<ValveSeal>();
            yield return Riddle("The two wheels", who => StandAt(who, who == 0 ? W(-31f, 70f) : W(-18f, 74f), 1.1f), () => valves.IsDone, () =>
            {
                for (int i = 0; i < 10 && !valves.IsDone; i++)
                {
                    valves.Work.Tick(60f, true, true, true);
                }
            }, 100f);

            yield return Walk("Back from the wheels to the crane", W(-18f, 0.2f, 72f), W(-13f, 0.2f, 69f), W(-8.6f, 0.2f, 62.6f), W(-3f, 0.2f, 58f), W(1.4f, 1.3f, 54f), W(3.4f, 1.3f, 50f), W(3.6f, 1.3f, 43.6f), W(-1.4f, 1.3f, 40f), W(-2.6f, 1.3f, 36.8f),
                W(-2.2f, 1.3f, 31.4f), W(-0.6f, 1.3f, 29.4f), W(3.4f, 1.3f, 25f), W(5.6f, 1.3f, 20f), W(11.4f, 1.3f, 16.4f), W(13.4f, 0.4f, 19.6f), W(14.6f, 0.2f, 21.8f));
            // Two shooters stand on the racks out in the basin: from the crane nobody gets to them.
            bool OnTheRacks(Enemy foe) => foe.transform.position.x > 23f && foe.transform.position.x < 34f && foe.transform.position.z > 34f && foe.transform.position.z < 56f;
            Step stairs = Walk("Up the crane's stairs", W(17.4f, 21f), W(21f, 21.2f), W(24.6f, 23.2f), W(27f, 5f, 26f)), ride = Ride(OnTheRacks);
            stairs.OutOfReach = OnTheRacks;
            yield return stairs;
            yield return ride;
            var lever = The<LeverSeal>();
            Vector3 knob = lever.transform.position;
            yield return Riddle("The store's lever", who =>
            {
                if (who == 0)
                {
                    StrikeAt(0, knob);
                }
            }, () => lever.IsDone, () => PutBothAt(new Vector3(knob.x, knob.y - 0.9f, knob.z - 1.3f)), 30f, W(knob.x, 5f, knob.z - 2f));
            yield return Walk("Over the broken aqueduct", W(33.8f, 5f, 69.2f), W(28f, 5f, 72.5f), W(20.2f, 5f, 76f), W(12.4f, 5f, 78.6f), W(9.6f, 1.3f, 76.6f), W(6f, 1.3f, 80.5f));
            var gate = The<SealedGate>();
            yield return Riddle("The sealed gate", who => StandAt(who, W(who == 0 ? 5.2f : 6.8f, 1.3f, 81f)), () => gate.IsOpen && _step.Time > 3f, null, 20f);
            yield return Walk("Through the gate", W(6f, 1.3f, 84f), W(6f, 1.3f, 89.4f));
            foreach (Step step in Boss(new PairPlaythroughRay(_skill, _seed), 40f, W(6f, 0.3f, 98.5f), W(6f, 0.3f, 103f)))
            {
                yield return step;
            }

            yield return Exit(W(-39.5f, 123f), W(-4f, 114f), W(-14f, 118f), W(-26f, 122f), W(-34f, 123f));
        }

        /// <summary>
        /// Over the deep water in the baskets, which never stop: each waits at the edge for one of their own, and gets off on the other side.
        /// Shots from the racks are parried on the way, and whoever has come down somewhere else goes up again.
        /// </summary>
        Step Ride(System.Func<Enemy, bool> onTheRacks)
        {
            var rope = The<Ropeway>();
            Vector3 stop = rope.Loop.At(0), far = W(35.2f, 5f, 64f), edge = W(28.7f, 5f, 29.3f);

            // The basket each of them goes for or stands in, and whether they are on their way off it.
            var takes = new Transform[2];
            var leaves = new bool[2];
            Transform Under(int who) => rope.Baskets.FirstOrDefault(basket => Mathf.Abs(basket.position.x - Player(who).transform.position.x) < 1.15f && Mathf.Abs(basket.position.z - Player(who).transform.position.z) < 1.15f);
            bool Over(int who) => Player(who).transform.position.z > 60.8f && Player(who).transform.position.y > 4f;
            void Off(int who, Vector3 to)
            {
                Vector3 at = Player(who).transform.position, way = to - at;
                way.y = 0f;
                Body(who).Stick = Flat(way).normalized;
                bool jumps = Player(who).IsGrounded ? !Floor(at + way.normalized * 0.6f, 1.2f) : Player(who).Velocity.y > 0f;
                Body(who).Held = jumps ? Act.Jump : Act.None;
            }

            // True while this one waits for a shot and turns it back. Nobody rolls in a basket.
            bool Parries(int who)
            {
                Vector3 at = Player(who).transform.position;
                List<Enemy> shooters = _foes.Where(foe => foe != null && !foe.IsDead && foe.HasArrived && onTheRacks(foe)).ToList();
                TestControls hands = Body(who);
                _brawlers[who].Spares = true;
                _brawlers[who].Play(hands, Player(who), shooters, _dangers);
                _brawlers[who].Spares = false;
                hands.Held &= Act.Parry;
                if (!_brawlers[who].Busy || !Floor(at + new Vector3(hands.Stick.x, 0f, hands.Stick.y) * 0.7f, 1f))
                {
                    hands.Stick = Vector2.zero;
                }

                return _brawlers[who].Busy;
            }

            Step ride = Riddle("The ropeway", who =>
            {
                // Nobody fights from a basket.
                _step.FoesFirst = !rope.Rides(Player(0)) && !rope.Rides(Player(1));
                PlayerController me = Player(who);
                Vector3 at = me.transform.position;
                if (Over(who))
                {
                    (takes[who], leaves[who], _boards[who]) = (null, false, false);
                    if (!Defends(who, 7f))
                    {
                        StandAt(who, W(36f + who * 1.4f, 5f, 64f), 0.6f);
                    }

                    return;
                }

                Transform basket = Under(who);
                if (me.IsGrounded && basket != null && at.y > 3.5f)
                {
                    (takes[who], _boards[who]) = (basket, false);
                    leaves[who] = basket.position.z > 58.2f;
                    if (leaves[who])
                    {
                        Off(who, far);
                    }
                    else if (!Parries(who))
                    {
                        Vector2 off = Flat(basket.position - at);
                        Body(who).Stick = off.magnitude > 0.4f ? off.normalized : Vector2.zero;
                    }

                    return;
                }

                if (!me.IsGrounded)
                {
                    // In the air there is one place to come down on: the basket, or the land beyond.
                    Off(who, leaves[who] || takes[who] == null && at.z > 45f ? far : takes[who] != null ? takes[who].position : edge);
                    return;
                }

                if (at.y < 3.5f || at.z > 45f)
                {
                    // Down there again: up the way they came.
                    (takes[who], leaves[who], _boards[who]) = (null, false, false);
                    if (_crumbs.Count > 0)
                    {
                        Returned(who);
                    }

                    if (_back[who] < 0)
                    {
                        Steer(who, at.z > 45f ? far : edge);
                    }

                    return;
                }

                if (_boards[who])
                {
                    // It may have gone without them.
                    _boards[who] = Flat(takes[who].position - at).magnitude < 4.2f;
                    if (_boards[who])
                    {
                        Off(who, takes[who].position);
                    }

                    return;
                }

                // One after the other from the same spot: two of them in one basket push each other out.
                bool free = who == 0 || Over(0) || takes[0] != null && !_boards[0] && Player(0).IsGrounded;
                Transform next = rope.Baskets.OrderBy(one => (one.position - stop).sqrMagnitude).First();
                takes[who] = null;
                bool ready = StandAt(who, free ? edge : W(26.6f, 5f, 27.4f), 0.4f), comes = Flat(next.position - stop).magnitude < 1.4f && next.position.z < stop.z + 0.2f;
                if (ready && free && comes && next != takes[1 - who])
                {
                    (takes[who], _boards[who]) = (next, true);
                    Off(who, next.position);
                }
                else if (ready)
                {
                    Parries(who);
                }
            }, () => Over(0) && Over(1) && Player(0).IsGrounded && Player(1).IsGrounded, () => PutBothAt(W(36.8f, 5.2f, 62f)), 90f);
            ride.OutOfReach = onTheRacks;
            return ride;
        }

        readonly bool[] _boards = new bool[2];

        // ---- Greenwood -----------------------------------------------------------------------------------------------------------

        IEnumerable<Step> Greenwood()
        {
            yield return Walk("Along the ridge", W(-16f, -21f), W(-15.4f, -17.5f));
            yield return Door();
            yield return Walk("Into the wood", W(-12.4f, -12f), W(-7.6f, -8.2f), W(-1.4f, -7.2f), W(4.8f, -5.2f), W(10f, -2f), W(12f, 2.2f), W(9.2f, 5.6f), W(4.6f, 7.4f), W(0f, 9f), W(0f, 13f), W(0f, 17.6f), W(0.4f, 21f));
            yield return Walk("Up the rise", W(-1.6f, 26f), W(-3.6f, 30f), W(-3.4f, 34f), W(-1.5f, 38f), W(1.6f, 41f), W(2.4f, 45.5f));
            yield return Walk("To the barred gate", W(0.2f, 49f), W(0.9f, 52.6f), W(2.4f, 57f), W(3f, 60.6f));
            var gate = The<TimberGate>();
            yield return Fell("The gate's bar", gate.GetComponent<Timber>(), W(3.05f, 61.5f), W(1.7f, 60.4f), () => gate.IsOpen, "Woodcutter");
            yield return Walk("To the lift", W(3.05f, 64f), W(3.1f, 70f), W(-3.6f, 75.4f), W(-9.6f, 77f), W(-16f, 80.4f), W(-22f, 86.4f), W(-22.6f, 93f), W(-21f, 97.4f), W(-18.4f, 99.6f), W(-15.2f, 99.6f), W(-14.6f, 106f), W(-13f, 114f));
            yield return Riddle("The lift", who => StandAt(who, W(who == 0 ? -13.7f : -12.3f, 119.4f), 0.3f), () => Player(0).transform.position.y > 13.4f && Player(1).transform.position.y > 13.4f,
                () => PutBothAt(W(-13f, 13.6f, 124f)), 70f);
            yield return Walk("Over the treetops", W(-13f, 13.6f, 124f), W(-9.6f, 127.2f), W(-3f, 128.7f), W(3.6f, 131.2f), W(8f, 133f), W(11.6f, 135f), W(13.2f, 136.3f), W(16.4f, 139f), W(19.6f, 143.2f), W(21.4f, 149f), W(27f, 155f));
            var pond = The<LogPond>();
            var onto = new[] { -1, -1 };
            Step river = Riddle("The river of logs", who =>
            {
                // Nobody fights on a raft. Whoever is over deals with those who wait there.
                if (Player(who).transform.position.x < 53f)
                {
                    StepOver(pond, who, onto);
                }
                else
                {
                    Defends(who, 8f);
                }
            }, () => Player(0).transform.position.x > 52.5f && Player(1).transform.position.x > 52.5f, () => PutBothAt(W(57f, 6.4f, 154.6f)), 80f);
            river.FoesFirst = false;

            // Whoever falls in lies up in the treetops, and whoever is over already has to come back for them.
            river.ToFallen = who =>
            {
                bool over = Player(who).transform.position.x > 30.6f && Player(1 - who).transform.position.x < 30f;
                if (over)
                {
                    StepOver(pond, who, onto, back: true);
                }

                return over;
            };
            yield return river;
            _crumbs.Add(W(57f, 6.4f, 154.6f));

            // Whoever is set down before the river again, later on, has to come over by raft like the first time; and whoever goes back for
            // a fallen partner as well.
            bool AtTheRiver(Vector3 at) => at.x > 20f && at.x < 59f && at.y < 9f && at.z > 143f && at.z < 170f;
            _ford = who =>
            {
                Vector3 me = Player(who).transform.position, other = Player(1 - who).transform.position;
                bool fetches = Player(1 - who).IsDowned && other.x < 30.6f;
                if (!AtTheRiver(me) || (fetches ? me.x < 30.6f : me.x > 53f))
                {
                    onto[who] = -1;
                    return false;
                }

                StepOver(pond, who, onto, fetches);
                return true;
            };
            yield return Walk("Up to the ringed tree", W(58.6f, 159f), W(64.4f, 167f), W(66f, 176f), W(61.4f, 183.6f), W(55.2f, 188f), W(49.4f, 188.6f));
            Timber tree = Object.FindObjectsByType<Timber>(FindObjectsSortMode.None).FirstOrDefault(one => one.GetComponent<RingedTree>() != null);
            if (tree != null)
            {
                Vector3 at = tree.transform.position;
                yield return Fell("The ringed tree", tree, W(at.x + 1.8f, at.y, at.z - 1f), W(at.x + 1.8f, at.y, at.z + 1f), () => tree.IsFelled && _step.Time > 3f, "Woodcutter South");
            }

            yield return Walk("To the stag's court", W(47f, 190.3f), W(40f, 190.3f), W(33f, 190.3f), W(28.4f, 190.3f));
            foreach (Step step in Boss(new PairPlaythroughStag(_skill, _seed), 40f, W(24.6f, 15f, 190.3f), W(18f, 15f, 193f)))
            {
                yield return step;
            }

            yield return Exit(W(-2.2f, 225.3f), W(11f, 200f), W(8.4f, 203f), W(5.6f, 206.9f), W(2.4f, 211f), W(-1.6f, 218f));
        }

        /// <summary>A woodcutter's axe has to go into it: they stand before it until he strikes, and get out of the way.</summary>
        Step Fell(string name, Timber timber, Vector3 one, Vector3 other, System.Func<bool> done, string cutter)
        {
            return Riddle(name, who =>
            {
                Woodcutter near = _cutters.Where(his => his != null && his.isActiveAndEnabled).OrderBy(his => Vector3.Distance(his.transform.position, Player(who).transform.position)).FirstOrDefault();
                if (near != null && _brawlers[who].AsideFrom(Body(who), Player(who), near))
                {
                    return;
                }

                StandAt(who, who == 0 ? one : other, 0.6f);
            }, done, () =>
            {
                Vector3 at = timber.transform.position;
                for (int i = 0; i < 40 && !timber.IsFelled; i++)
                {
                    timber.Chop(at, at + (i % 2 == 0 ? Vector3.left : Vector3.right) * 1.5f);
                }

                foreach (Woodcutter his in _cutters.Where(his => his != null && his.name.StartsWith(cutter)))
                {
                    his.gameObject.SetActive(false);
                }
            }, 50f);
        }

        /// <summary>
        /// From raft to raft as they go by: to the corner next to the one that lies further up in the next lane, and over. Never onto the
        /// one the other is on or jumps to: under two it goes down.
        /// </summary>
        void StepOver(LogPond pond, int who, int[] rafts, bool back = false)
        {
            // How far a raft drifts while they are in the air (m).
            const float Drifts = 1.3f;
            float side = back ? -1f : 1f;
            ref int onto = ref rafts[who];
            PlayerController player = Player(who), other = Player(1 - who);
            int taken = other.IsDead ? -1 : rafts[1 - who];
            TestControls hands = Body(who);
            Vector3 me = player.transform.position;
            bool IsOn(Transform raft, Vector3 at) => Mathf.Abs(raft.InverseTransformPoint(at).x) < 1.4f && Mathf.Abs(raft.InverseTransformPoint(at).z) < 2.7f;
            Vector3 Nearest(Transform raft, Vector3 to, float wide, float along)
            {
                Vector3 inside = raft.InverseTransformPoint(to);
                return raft.TransformPoint(new Vector3(Mathf.Clamp(inside.x, -wide, wide), 0f, Mathf.Clamp(inside.z, -along, along)));
            }

            if (!player.IsGrounded)
            {
                Vector3 land = onto >= 0 ? Nearest(pond.Rafts[onto], me, 0.6f, 1.9f) - me : Vector3.right * side;
                hands.Stick = Vector2.ClampMagnitude(Flat(land) * 3f, 1f);
                hands.Held = player.Velocity.y > 0f ? Act.Jump : Act.None;
                return;
            }

            onto = -1;
            Transform under = pond.Rafts.FirstOrDefault(raft => IsOn(raft, me));
            Vector3 from = me, next = me + Vector3.right * (2f * side);
            if (back ? me.x > 34.8f : me.x < 49.4f)
            {
                float best = 0f;
                for (int i = 0; i < pond.Rafts.Count; i++)
                {
                    Transform raft = pond.Rafts[i];
                    float ahead = side * (raft.position.x - (under != null ? under.position.x : back ? 54.6f : 29.4f));
                    if (i == taken || !other.IsDead && IsOn(raft, other.transform.position))
                    {
                        continue;
                    }

                    if (ahead < 2f || ahead > 7f || raft.position.z < 151f || raft.position.z > 163f || raft.position.z < best)
                    {
                        continue;
                    }

                    Vector3 leave = under != null ? Nearest(under, raft.position, 1.05f, 2.3f) : me, land = Nearest(raft, leave + Vector3.forward * Drifts, 0.8f, 2f) + Vector3.back * Drifts;
                    if (Flat(land - leave).magnitude < 3.3f)
                    {
                        (best, onto, from, next) = (raft.position.z, i, leave, land);
                    }
                }

                if (onto < 0)
                {
                    // On the bank: up to where the first ones come by.
                    if (under == null)
                    {
                        StandAt(who, new Vector3(back ? 53.2f : 31f, me.y, 157f - who), 0.3f);
                    }

                    return;
                }
            }
            else if (under != null)
            {
                from = Nearest(under, me + Vector3.right * (3f * side), 1.05f, 2.3f);
            }

            bool there = Flat(from - me).magnitude < 0.3f;
            hands.Stick = Flat((there ? next : from) - me).normalized;
            hands.Held = there && (under != null || onto >= 0) ? Act.Jump : Act.None;
        }

        // ---- Highmarch -----------------------------------------------------------------------------------------------------------

        IEnumerable<Step> Highmarch()
        {
            yield return Walk("Up from the gate", W(1.5f, 3f));
            yield return Door();
            yield return Walk("The high road", W(9f, 1.1f, 12.5f), W(16.5f, 3.2f, 18f), W(24f, 5.4f, 23.5f), W(31f, 7.8f, 30f), W(38f, 10f, 41f), W(33.5f, 10.7f, 47.5f), W(26f, 12f, 50.6f), W(18f, 13.2f, 51.6f), W(11f, 14.2f, 53.6f),
                W(4.6f, 14.5f, 62f), W(-2.4f, 14.5f, 69f));
            var cave = The<CavePassage>();
            yield return Riddle("Into the cave", who => Body(who).Stick = Vector2.up, () => cave.InCave && !cave.IsPassing && _step.Time > 0.5f, null, 12f);
            yield return Walk("Through the cave", W(-7.6f, 78f), W(-9.4f, 82f), W(-15.6f, 87.6f), W(-19.6f, 91f), W(-25f, 10f, 97f));
            var winch = The<Winch>();
            WinchLever[] levers = Object.FindObjectsByType<WinchLever>(FindObjectsSortMode.None).OrderBy(lever => lever.transform.position.x).ToArray();
            yield return Riddle("The winch", who =>
            {
                if (StandAt(who, W(who == 0 ? -28.9f : -21.1f, 10f, 100.4f), 0.5f))
                {
                    Body(who).Stick = Player(who).IsAttacking ? Vector2.zero : Vector2.up;
                    Body(who).Held = levers[who].Glows && Time.frameCount % 6 < 3 ? Act.Light : Act.None;
                }
            }, () => winch.IsTurned, null, 120f);
            yield return Walk("To the cave's far door", W(-20.6f, 10f, 100f), W(-18f, 103f), W(-14.4f, 10.9f, 106.2f));
            yield return Riddle("Out of the cave", who => Body(who).Stick = Vector2.right, () => !cave.InCave && !cave.IsPassing && _step.Time > 0.5f, null, 12f);
            yield return Walk("Along the heights", W(1.4f, 15.2f, 100.4f), W(4.6f, 95f), W(8f, 89.6f), W(12.4f, 18f, 83.4f), W(22f, 18f, 82.8f), W(31f, 18f, 83.4f), W(32f, 21.6f, 95f), W(32f, 25.5f, 107f), W(32f, 25.5f, 115f));
            var gate = The<HeavyGate>();
            yield return Riddle("The keep's gate", who => StandAt(who, W(who == 0 ? 31.2f : 32.8f, 25.5f, 116f)), () => gate.WayClear, () => gate.Open(), 20f);
            yield return Walk("Through the yard", W(32f, 25.5f, 122f), W(32f, 25.5f, 132f), W(32f, 25.5f, 140f));
            yield return Riddle("Until the yard is won", who => StandAt(who, W(who == 0 ? 31f : 33f, 25.5f, 140f)), () => _step.Time > 3f, null, 8f);
            yield return Exit(W(32f, 160f), W(32f, 27.6f, 150f));
        }

        // ---- Buried Pass ----------------------------------------------------------------------------------------------------------

        IEnumerable<Step> BuriedPass()
        {
            yield return Walk("From the keep's door", W(0f, 3f), W(4f, 6f), W(11f, 11.6f), W(18f, 17f), W(26f, 23f), W(33f, 28.6f), W(33.6f, 33f), W(29f, 37f), W(24.4f, 42.6f), W(17.6f, 45.6f), W(11f, 48.4f), W(8.6f, 3.1f, 48.6f));
            var wagon = The<GaleWagon>();
            yield return Riddle("Behind the wagon", who =>
            {
                Vector3 behind = wagon.Gale.At(wagon.Gale.Wagon - (who == 0 ? 3.4f : 4.4f), out _) - Player(who).transform.position;
                Vector2 way = Flat(behind);
                Body(who).Stick = way.magnitude > 0.25f ? way.normalized * Mathf.Clamp(way.magnitude, 0.45f, 1f) : Vector2.zero;
            }, () => wagon.IsThrough, () => PutBothAt(W(14.4f, 10.8f, 98f)), 200f);
            yield return Walk("Over the top", W(14.4f, 10.8f, 98f), W(21f, 11.3f, 99.6f), W(26.6f, 11.4f, 100f), W(29.6f, 11.4f, 102.4f), W(31f, 12.8f, 113f), W(30.2f, 13.5f, 119.6f));
            foreach (Step step in Boss(new PairPlaythroughRam(_skill, _seed), 40f, W(30f, 13.5f, 126.2f), W(30f, 13.5f, 132f)))
            {
                yield return step;
            }

            yield return Exit(W(0f, 176.6f), W(21f, 13.5f, 144f), W(15.6f, 13.5f, 147.2f), W(11f, 13.8f, 151.4f), W(6.4f, 14.8f, 156.4f), W(2f, 16f, 161.4f), W(0f, 16f, 166.4f));
        }

        // ---- Ashforge ---------------------------------------------------------------------------------------------------------------

        IEnumerable<Step> Ashforge()
        {
            yield return Walk("Down to the quay", W(-1f, 0f), W(-5.6f, 0f, 0.6f), W(-10.6f, -1.4f, 3.6f), W(-14.6f, -3.2f, 8f), W(-15.6f, -3.2f, 12f));
            HandWheel main = Named<HandWheel>("Quay Main") ?? The<HandWheel>();
            Vector3 at = main.transform.position;
            yield return Riddle("The quay's main", who => StandAt(who, new Vector3(at.x + (who == 0 ? -1f : 1.6f), at.y, at.z + (who == 0 ? -0.8f : -2f)), 0.3f), () => main.IsDone, null, 25f);
            yield return Walk("Up from the quay", W(-15.6f, -3.2f, 17f), W(-16.4f, -1.4f, 24f), W(-12.4f, 1.2f, 30.4f), W(-8f, 3f, 36f), W(0f, 3f, 38f), W(9f, 3f, 43f), W(14.4f, 2.5f, 45.4f), W(23f, 1.4f, 45f));
            var slag = The<SlagField>();
            Vector3 valve = slag.Valve(0);
            Step channel = Riddle("Over the first channel", who =>
            {
                // Nobody fights on the crust: the first one stays at the valve, or it melts under the other one.
                float x = Player(who).transform.position.x;
                if (who == 0)
                {
                    if (!Defends(0, 2.6f))
                    {
                        StandAt(0, new Vector3(valve.x - 1f, valve.y, valve.z - 0.6f), 0.35f);
                    }
                }
                else if (x > 26.5f || slag.IsHeld(0) && slag.Work.IsSolid(0))
                {
                    if (x < 34f || !Defends(1))
                    {
                        StandAt(1, W(35.6f, 1.4f, 38.6f));
                    }
                }
                else if (!Defends(1))
                {
                    StandAt(1, W(25f, 42.8f));
                }
            }, () => Flat(Player(1).transform.position - new Vector3(35.6f, 0f, 38.6f)).magnitude < 1.5f, null, 60f);
            channel.FoesFirst = false;
            yield return channel;
            yield return Carry("Over the rest of the slag", W(62f, 1.4f, 61f));
            yield return Walk("Up to the casting yard", W(66f, 3.2f, 66.4f), W(66.4f, 5.9f, 73f), W(62.4f, 8.2f, 78.6f), W(59f, 9f, 82f), W(54.4f, 9f, 87.6f));
            var yard = The<CastingYard>();
            var gear = The<CastGear>();
            yield return new Step
            {
                Name = "The ladle",
                Shown = true,
                Longest = 90f,
                Way = new[] { W(54.4f, 9f, 87.6f) },
                Play = who =>
                {
                    LadleRing ring = yard.Ring;
                    float left = Mathf.DeltaAngle(ring.Bearing, ring.Metal < 1f ? 90f : ring.RightBearing), off = Mathf.Abs(left);
                    if (who == 0 && Mathf.Abs(ring.Spin) < 4f && off > 15f && ring.PouringInto < 0)
                    {
                        ring.Strike(Mathf.Sign(left) * (off < 26f ? 0.02f : 1f), off > 95f);
                    }
                },
                Done = () => yard.Ring.IsCast,
            };
            var presses = The<PressWalk>();
            Vector3[] rail =
            {
                W(47.4f, 94.2f), W(45.4f, 101.3f), W(39.5f, 104.6f), W(32.2f, 105.5f), W(24.3f, 105.6f), W(16.4f, 105.6f), W(8.6f, 105.2f), W(1.5f, 104.1f), W(-0.5f, 100.1f),
                W(3.1f, 93.8f), W(5f, 86.9f), W(4f, 79.5f), W(1.1f, 71.8f), W(-0.9f, 64.2f), W(0.1f, 56.7f), W(3.8f, 50.9f),
            };
            int OnRail(Vector3 at) => Enumerable.Range(0, rail.Length).OrderBy(i => (Flat(rail[i]) - Flat(at)).sqrMagnitude).First();
            yield return Riddle("With the great wheel", who =>
            {
                if (!gear.IsOut)
                {
                    return;
                }

                // It waits for whoever stays behind, and goes on along its rail: so do they. Beside it where it stops between two presses.
                Vector3 me = Player(who).transform.position, wheel = gear.Position;
                int mine = OnRail(me), its = OnRail(wheel);
                Vector3 by = wheel.z > 100f && wheel.x > 6f ? new Vector3(0f, 0f, -2.4f - who * 1.1f) : new Vector3(who, 0f, 3f);
                Vector3 to = Mathf.Abs(mine - its) > 1 ? rail[mine + (its > mine ? 1 : -1)] : W(wheel.x + by.x, wheel.z + by.z);
                for (int i = 0; i < presses.Count; i++)
                {
                    // Under a hammer only when it has just gone up.
                    Vector2 off = Flat(me - presses.Bed(i));
                    if (Mathf.Abs(off.y) < 4f && Mathf.Abs(off.x) > 2.3f && Mathf.Abs(off.x) < 3.4f && (to.x - me.x) * off.x < 0f && Mathf.Abs(to.x - me.x) > 0.6f && !presses.IsClearFor(i, 1.1f))
                    {
                        return;
                    }
                }

                StandAt(who, to, 0.8f);
            }, () => gear.IsSeated, gear.Skip, 140f);
            yield return Walk("Down to the hoist", W(5f, 7.6f, 101.6f), W(0f, 7.6f, 95f), W(2.6f, 6.9f, 86f), W(0.6f, 5.9f, 77f), W(-3f, 4.7f, 68f), W(-3f, 3.5f, 59f), W(-3f, 3f, 48f));
            var hoist = The<Hoist>();
            Vector3 foot = hoist.SledAt;
            bool IsUp(int who) => !Player(who).IsDead && Player(who).transform.position.y > 20f;
            void Ride(int who)
            {
                // Up there without the other one: off it, so that it goes down again. Below without it: beside its foot, where it sees them.
                bool away = Mathf.Abs(hoist.SledAt.y - Player(who).transform.position.y) > 2.5f;
                StandAt(who, IsUp(who) ? W(-38f, 22f, 90f) : away ? foot + new Vector3(6f, 0f, who) : hoist.SledAt + new Vector3(who == 0 ? -1f : 1f, 0f, 0f), 0.4f);
            }

            Step ride = Riddle("Up with the hoist", Ride, () => IsUp(0) && IsUp(1), () => PutBothAt(W(-38f, 22f, 89f)), 110f);

            // Whoever went over its edge lies on the sled and rides along: straight to them, for no way that was made before still fits.
            // Whoever fell elsewhere lies far back. The other one rides on: the checkpoint up there brings them along.
            ride.ToFallen = who =>
            {
                Vector3 me = Player(who).transform.position, off = Player(1 - who).transform.position - me;
                if (Mathf.Abs(off.y) < 2.4f && Flat(off).magnitude < 9f)
                {
                    Body(who).Stick = Flat(off).magnitude > Player(who).ReviveRadius * 0.55f ? Flat(off).normalized : Vector2.zero;
                    return true;
                }

                bool rides = hoist.Ride.Phase == HoistPhase.Climbing && Mathf.Abs(hoist.SledAt.y - me.y) < 3f && Flat(hoist.SledAt - me).magnitude < 5.5f;
                if (rides || IsUp(who) && Player(1 - who).transform.position.y < 15f)
                {
                    StandAt(who, rides ? hoist.SledAt : W(-38f, 22f, 91f), 0.4f);
                    return true;
                }

                return false;
            };
            yield return ride;
            _crumbs.Add(W(-38f, 22f, 90f));

            // Whoever is set down below later on rides up again, and whoever is up there already waits beside it, or it never comes down.
            _ford = who =>
            {
                Vector3 me = Player(who).transform.position;
                PlayerController other = Player(1 - who);
                bool waits = IsUp(who) && other.transform.position.y < 15f && (!other.IsDead || other.IsDowned);
                if (IsUp(who) && !waits || _near.Any(foe => foe != null && Vector3.Distance(foe.transform.position, me) < 7f) || !waits && other.IsDowned && Mathf.Abs(other.transform.position.y - me.y) < 3f)
                {
                    return false;
                }

                Ride(who);
                return true;
            };
            yield return Walk("At the top", W(-38f, 22f, 90f), W(-39.4f, 22f, 96f));
            foreach (Step step in Boss(new PairPlaythroughPangolin(_skill, _seed), 40f, W(-40f, 22f, 102.4f), W(-40f, 22f, 108f)))
            {
                yield return step;
            }

            yield return Exit(W(-42f, 154.5f), W(-41.6f, 22f, 127f), W(-42f, 22f, 131f), W(-43.6f, 22.6f, 134.6f), W(-42f, 23.6f, 140f), W(-42f, 23.6f, 144.6f));
        }

        // ---- Fenlight -----------------------------------------------------------------------------------------------------------------

        IEnumerable<Step> Fenlight()
        {
            Flame flame = The<Flame>();
            Lagoon lagoon = The<Lagoon>();
            var town = The<LanternTown>();

            // On the broken walk, with water all round.
            bool IsCutOff(Enemy foe) => !foe.Flies && foe.transform.position.x > -21f && foe.transform.position.x < -12f && foe.transform.position.z > 34f && foe.transform.position.z < 42f;
            yield return Walk("To the shrine", W(0f, 0f), W(1.6f, 6.4f), W(6.4f, 11.4f), W(8.6f, 17f), W(9.6f, 21.6f), W(12f, 27.6f));
            yield return Riddle("The light is taken up", who => StandAt(who, W(who == 0 ? 12f : 14.4f, 28.8f), 0.25f), () => flame.Bearer != null, null, 25f);
            // The other way west is broken off: back to the landing, and over the boats.
            yield return Walk("West with the light", W(12f, 27.6f), W(9.6f, 21.6f), W(8.6f, 17f), W(6.4f, 11.4f), W(1.6f, 6.4f), W(-1.6f, 2f), W(-6f, 2.4f), W(-12f, 4.6f), W(-18f, 10f), W(-22f, 14f), W(-27f, 21f));
            DryReeds reeds = Object.FindObjectsByType<DryReeds>(FindObjectsSortMode.None).OrderBy(one => one.transform.position.z).First();
            yield return Riddle("The dry reeds", who =>
            {
                if (!FetchesLight(who))
                {
                    StandAt(who, W(flame.Bearer == Player(who) ? -29.2f : -27f, flame.Bearer == Player(who) ? 24.9f : 21.5f), 0.3f);
                }
            }, () => reeds.IsGone, () => reeds.SetDone(1), 60f);
            Step yard = Walk("To the net yard", W(-28.4f, 23.6f), W(-31.8f, 30f), W(-33.4f, 35.4f), W(-36f, 42f));
            yard.OutOfReach = IsCutOff;
            yield return yard;
            Step first = Beacon("The net yard's beacon", flame, W(-39.2f, 45f), 1);
            first.OutOfReach = IsCutOff;
            yield return first;
            yield return Walk("To the sluice", W(-37f, 52.4f), W(-37.4f, 57f), W(-36f, 62f), W(-32.6f, 66.6f), W(-25f, 70f), W(-16f, 69.4f), W(-8f, 64f), W(0f, 63f), W(6f, 68f), W(8f, 74f), W(9.4f, 79f), W(11.4f, 85f), W(13f, 91f));
            Step sluice = Beacon("The sluice's beacon", flame, W(14f, 95f), 2);
            sluice.OutOfReach = IsCutOff;
            sluice.Longest = 150f;
            yield return sluice;
            yield return Riddle("The two wheels", who =>
            {
                // One at each: a wheel holds for 8 s, and that is not enough to run to the other one and turn it.
                StandAt(who, who == 0 ? W(-8.2f, 100f) : W(36.2f, 98f), 0.4f);
            }, () => lagoon.Work.IsHigh, lagoon.Flood, 80f, W(13f, 93f));

            // The gate wants the light as well: over the floats with it, from the fire they have just lit.
            yield return Riddle("Light for the gate", who =>
            {
                if (!FetchesLight(who))
                {
                    StandAt(who, W(13f + who, 93f), 0.6f);
                }
            }, () => flame.Bearer != null, null, 60f, W(13f, 93f));
            var floats = new List<Vector3> { W(35.4f, 101f) };
            floats.AddRange(lagoon.Floats.Select(one => W(one.position.x, one.position.z)));
            floats.Add(W(6.4f, 129f));
            yield return Walk("Over the floats", floats.ToArray());

            // Nobody leaves a trace on what floats, but whoever has to go back goes over them again.
            _crumbs.RemoveAll(one => one.z > 112f);
            _crumbs.AddRange(lagoon.Floats.Select(one => one.position));
            _crumbs.Add(Player(0).transform.position);
            yield return Beacon("The gate's beacon", flame, W(2f, 133.8f), 3);
            yield return Riddle("Lantern Town opens", who => StandAt(who, W(3.6f + who, 135.6f), 0.6f), () => town.IsOpen, null, 15f);
            yield return Walk("Into the town", W(4.4f, 137f), W(2.6f, 143f), W(2f, 0.4f, 147f));
            foreach (Step step in Boss(new PairPlaythroughHeron(_skill, _seed), 40f, W(2f, 0.05f, 156.4f), W(2f, 0.05f, 162f)))
            {
                yield return step;
            }

            yield return Exit(W(-1f, 210.3f), W(2f, 181f), W(2f, 185f), W(0.6f, 1.1f, 189.6f), W(-0.6f, 2.2f, 194f), W(-1f, 2.2f, 200f));
        }

        /// <summary>Whoever has the light brings it; if nobody has, the first fetches it from the next fire.</summary>
        Step Beacon(string name, Flame flame, Vector3 place, int order)
        {
            return Riddle(name, who =>
            {
                if (!FetchesLight(who))
                {
                    StandAt(who, flame.Bearer == Player(who) ? place : place + new Vector3(1.8f, 0f, -1f), 0.25f);
                }
            }, () => Party.CheckpointOrder >= order, () =>
            {
                FireSpot.Everywhere.Where(one => one != null && !one.Burns).OrderBy(one => Flat(one.transform.position - place).magnitude).FirstOrDefault()?.Kindle();
            }, 90f, place + Vector3.back * 1.5f);
        }

        // ---- Lost Valley ---------------------------------------------------------------------------------------------------------------

        IEnumerable<Step> LostValley()
        {
            var valley = The<ValleyMorning>();
            var mill = The<MillHome>();
            var market = The<MarketHome>();
            var washing = The<WashingHome>();
            yield return Walk("Into the valley", W(0f, -20f), W(-1f, -16f), W(-7f, -8f), W(-13f, 0f), W(-12f, 9f), W(-5f, 16f), W(0f, 24f), W(0f, 32f));
            yield return Walk("To the mill", W(-9f, 35f), W(-19f, 37f), W(-29f, 41f), W(-37f, 48f), W(-43f, 56f), W(-46f, 62f));
            yield return Riddle("The mill's crank", who =>
            {
                // One at the brake; the wheel then turns slowly enough, but nobody rides it here: the test brings the crank home.
                StandAt(who, who == 0 ? mill.BrakePlace + Vector3.back : W(-51f, 56f), 0.35f);
            }, () => valley.Morning.IsAtRest(0), () => valley.Rest(0, null), 12f);
            yield return Walk("Under the mill", W(-46f, 65f), W(-46f, 74f), W(-44f, 84f), W(-37f, 94f), W(-26f, 100f), W(-13f, 103f), W(0f, 103.5f), W(12f, 103f), W(22f, 101f));
            yield return Riddle("The queue at the market", who => StandAt(who, who == 0 ? market.GuestPlace : market.GuestPlace + new Vector3(-3f, 0f, -2f), 0.3f), () => market.Work.Done, () => valley.Rest(2, null), 45f);
            yield return Walk("To the washing", W(35f, 103f), W(46f, 103f), W(57f, 100f), W(65f, 92f), W(66f, 85f));
            Vector3[] up = { W(66f, 83f), W(61f, 77.5f), W(54f, 73f), W(49f, 72.6f) };
            int at = 0;
            yield return Riddle("The long pole", who =>
            {
                if (washing.Bearers < 2)
                {
                    StandAt(who, washing.HandAt(who), 0.2f);
                    return;
                }

                int front = Player(0).transform.position.z < Player(1).transform.position.z ? 0 : 1;
                Vector2 now = Flat(Player(front).transform.position), rear = Flat(Player(1 - front).transform.position);
                if (who == front)
                {
                    Vector2 way = Flat(up[at]) - now;
                    at = way.magnitude < 1.2f ? Mathf.Min(at + 1, up.Length - 1) : at;
                    Body(who).Stick = way.normalized;
                }
                else
                {
                    Vector2 keep = now - (now - rear).normalized * 4.2f - rear;
                    Body(who).Stick = keep.magnitude > 0.2f ? keep.normalized : Vector2.zero;
                }
            }, () => washing.Stands, () => valley.Rest(1, null), 60f);
            yield return Walk("Back to the bridge", W(54f, 72f), W(49f, 64f), W(44f, 58f), W(36f, 50f), W(27f, 44f), W(17f, 39f), W(8f, 35f), W(0f, 41f));
            yield return Riddle("The bridge comes back", who => StandAt(who, W(who == 0 ? -0.8f : 0.8f, 42.4f), 0.5f), () => valley.Morning.Finished && _step.Time > 12f, null, 20f);
            yield return Walk("Over the bridge", W(0f, 58f), W(0f, 76f), W(0f, 94f), W(0f, 112f), W(0f, 130f), W(0f, 148f), W(0f, 160f));
            yield return Walk("Up the hill", W(-8f, 167f), W(-15f, 174f), W(-13f, 183f), W(-5f, 189f), W(2f, 194f));
            foreach (Step step in Boss(new PairPlaythroughHounds(_skill, _seed), 40f, W(3f, 199f), W(4f, 19f, 204f)))
            {
                yield return step;
            }

            yield return Exit(W(6f, 242f), W(6f, 212f), W(8f, 220f), W(11f, 226f), W(9f, 234f));
        }

        // ---- Old Capital -----------------------------------------------------------------------------------------------------------------

        IEnumerable<Step> OldCapital()
        {
            var scales = The<CapitalScales>();
            var hand = The<CapitalHand>();
            var hall = The<CapitalHall>();
            var choice = The<CapitalChoice>();
            yield return Walk("To the broken end", W(4f, 21f, -28f), W(3f, -20f), W(0f, -12f), W(-2f, -5f), W(-7f, -3.4f), W(-15f, -4.4f), W(-24f, -2f), W(-32.6f, 4f), W(-39.6f, 11.6f), W(-45f, 20f), W(-47.5f, 13f, 34f));
            Vector3[] pans = { W(-59.4f, 13f, 55f), W(-37.4f, 13f, 55f) };

            // Off the west pan, along the quay and onto the east one. Pushing toward a way off is enough: then they hang level.
            Vector3[] quay = { W(-57.6f, 13f, 49.4f), W(-56.4f, 13f, 45.6f), W(-52f, 13f, 39f), W(-43f, 13f, 39f), W(-39.6f, 13f, 45.6f), W(-38.4f, 13f, 49.4f) };
            var over = new[] { -1, -1 };
            bool ToTheOtherPan(int who)
            {
                PlayerController me = Player(who);
                Vector3 there = Player(1 - who).transform.position;
                int mine = scales.PanOf(me.transform.position), theirs = Flat(there - pans[0]).magnitude < 10f ? 0 : Flat(there - pans[1]).magnitude < 10f ? 1 : -1;
                if (over[who] < 0 && (mine < 0 || theirs < 0 || mine == theirs))
                {
                    return false;
                }

                over[who] = Mathf.Max(over[who], 0);
                Vector3 next = quay[theirs == 1 ? over[who] : quay.Length - 1 - over[who]];
                Body(who).Stick = Flat(next - me.transform.position).normalized;
                if (Flat(next - me.transform.position).magnitude < 1.2f && ++over[who] >= quay.Length)
                {
                    over[who] = -1;
                }

                return true;
            }
            yield return new Step
            {
                Name = "The scales",
                FoesFirst = false,
                Longest = 180f,
                Done = () => scales.Rules.IsFree,
                Skip = _isle.LoosenNext,
                ToFallen = ToTheOtherPan,
                Play = who =>
                {
                    // One cuts the knot over a risen pan, while the other keeps the guests on the far one. Whoever has a knot within reach
                    // already is the one who cuts, whichever was meant to be first.
                    bool Within(int one) => scales.Rules.Strands(one) > 0 && scales.Reaches(one) && !Player(one).IsDead;
                    int pan = Within(0) ? 0 : Within(1) ? 1 : scales.Rules.Strands(0) > 0 ? 0 : 1;
                    over[who] = -1;
                    PlayerController me = Player(who);
                    Vector3 at = me.transform.position;
                    if (who != pan)
                    {
                        // The guests are worth more standing: only out of their way, round and round, and a drink in between. Whoever has
                        // none left and is badly hurt strikes back after all; then new ones come.
                        bool lasts = me.Life.Health.Fraction > 0.45f || me.Flask.Charges > 0;
                        if (Defends(who, 3.4f, lasts))
                        {
                            return;
                        }

                        Enemy nearest = _near.Where(foe => foe != null).OrderBy(foe => (foe.transform.position - at).sqrMagnitude).FirstOrDefault();
                        Vector2 off = nearest != null ? Flat(at - nearest.transform.position) : new Vector2(9f, 0f), home = Flat(pans[1 - pan] - at);
                        Body(who).Held = Act.None;
                        Body(who).Stick = off.magnitude < 3.4f ? (off.normalized + new Vector2(off.y, -off.x).normalized * 0.7f + home * 0.16f).normalized : home.magnitude > 1.5f ? home.normalized : Vector2.zero;
                        KeepOnLand(who);
                        Care(who, !_near.Any(foe => foe != null && foe.IsWindingUp && Vector3.Distance(foe.transform.position, at) < 5f), off.magnitude > 4f);
                        return;
                    }

                    // Whoever cuts has to be the only one on this pan: every guest on it weighs it down.
                    if (Defends(who, scales.Reaches(pan) ? 3f : 9f))
                    {
                        return;
                    }

                    if (StandAt(who, pans[pan] + new Vector3(0f, 0f, 9.2f), 0.4f) && scales.Reaches(pan))
                    {
                        Body(who).Stick = Vector2.up * 0.3f;
                        Body(who).Held = Time.frameCount % 8 < 4 ? Act.Light : Act.None;
                    }
                },
            };
            yield return Walk("Round the square", W(-37.4f, 13f, 54.6f), W(-27.2f, 13f, 54.6f), W(-21f, 55.4f), W(-14f, 54.8f), W(-8f, 53.4f), W(0f, 12f, 51.6f), W(9f, 52.4f), W(13.2f, 51.2f), W(19.8f, 50.6f), W(26.6f, 52.2f), W(32f, 55.6f), W(36.4f, 7.6f, 57f), W(39.4f, 63f), W(41f, 65.4f), W(43f, 68.9f), W(44.4f, 6.5f, 71f));
            foreach (Step step in Boss(new PairPlaythroughRunner(_skill, _seed, Party.Players), 40f, W(52f, 6.5f, 67.8f)))
            {
                yield return step;
            }

            yield return Riddle("The second root lets go", who => { }, () => _isle.Loose >= 2, _isle.LoosenNext, 10f);
            yield return Walk("To the well", W(43.4f, 6.5f, 88.2f), W(40.8f, 91.4f), W(38.4f, 94.6f), W(33.6f, 101f), W(28f, 107f), W(21.6f, 111.6f), W(16.6f, 0.1f, 114.3f), W(12f, 0.1f, 115.8f));
            Vector3 well = hand.Well;
            bool stepsOut = false;
            int aims = -1;
            float nearest = 0f, noNearer = 0f;
            yield return new Step
            {
                Name = "The hand in the well",
                Longest = 150f,
                Done = () => hand.Hand.IsOpen && _isle.IsDown,
                Skip = _isle.LoosenNext,
                Play = who =>
                {
                    int turn = Mathf.Min(hand.Hand.Turn, ClutchedHand.Fingers - 1);
                    Vector3 pillar = hand.PillarAt(turn), ring = hand.RingAt(turn);
                    if (who == 0)
                    {
                        Vector2 off = Flat(Player(0).transform.position - well), way = Flat(pillar - Player(0).transform.position);
                        bool above = hand.Turns.Below != Player(0).PlayerIndex;
                        stepsOut = above && off.magnitude < (stepsOut ? 2.4f : 1.3f);
                        if (stepsOut)
                        {
                            // Come up again by standing in it too long: out of it first, and in once more.
                            Body(0).Stick = Vector2.down;
                        }
                        else if (above)
                        {
                            aims = -1;
                            StandAt(0, well, 0.3f);
                        }
                        else if (!hand.Hand.IsBare(turn))
                        {
                            // From one pillar straight to the next: the fence between them goes with each finger.
                            if (aims != turn || way.magnitude < nearest - 0.3f)
                            {
                                (aims, nearest, noNearer) = (turn, way.magnitude, 0f);
                            }

                            noNearer += Tick;
                            if (way.magnitude < 1.75f)
                            {
                                noNearer = 0f;
                                StrikeAt(0, pillar, 1.75f);
                            }
                            else if (noNearer < 2.5f)
                            {
                                Body(0).Stick = way.normalized;
                            }
                            else
                            {
                                // Something stands between: once more from the middle.
                                Body(0).Stick = -off.normalized;
                                aims = off.magnitude < 0.6f || noNearer > 6f ? -1 : aims;
                            }
                        }
                    }
                    else if (hand.Hand.IsBare(turn))
                    {
                        StrikeAt(1, ring, 1.85f);
                    }
                    else
                    {
                        StandAt(1, ring + (well - ring).normalized * 1.8f + Vector3.right * 0.2f, 0.4f);
                    }
                },
            };
            yield return Walk("The night walk", W(2.6f, 0f, 125f), W(0f, 0f, 131f), W(-4f, 137.4f), W(-13f, 141.6f), W(-21.2f, 148f), W(-20.6f, 156f), W(-11.6f, 160.8f), W(0f, 161.4f), W(10.6f, 162.6f), W(16.4f, 168f), W(12f, 172.6f), W(5.4f, 172.6f), W(0f, 174f), W(0f, 178.8f), W(0f, 1f, 183f));
            foreach (Step step in Boss(new PairPlaythroughDouble(_skill, _seed, hall.Double, Party.Players), 40f, W(0f, 1f, 188f), W(0f, 1f, 196f)))
            {
                yield return step;
            }

            yield return Riddle("Until the Keeper comes", who => StandAt(who, W(who == 0 ? -1f : 1f, 1f, 190f)), () => hall.Reveal != null && hall.Reveal.IsDone, null, 30f);
            foreach (Step step in Boss(new PairPlaythroughKeeper(_skill, _seed, hall.Keeper, Party.Players), 40f, W(0f, 1f, 190f), W(0f, 1f, 194f)))
            {
                yield return step;
            }

            yield return Walk("Up to the crown", W(0f, 1f, 213f), W(0f, 220f), W(0f, 2.2f, 223.5f));

            // Only now can they choose: after its page and a look at both.
            var holds = new float[2];
            Side Wants(int who) => _skill.Plants && who == 0 ? Side.HoldOn : Side.LetGo;
            Step choose = Riddle("The choice", who =>
            {
                LastChoice open = choice.Choice;
                if (open == null || open.IsMade || open.Sign(who) == Wants(who))
                {
                    holds[who] = 0f;
                    return;
                }

                Vector3 place = choice.PlaceOf(Wants(who)) + Vector3.right * (_skill.Plants ? 0f : who == 0 ? -0.9f : 0.9f);
                if (holds[who] <= 0f && !StandAt(who, place, 0.6f))
                {
                    return;
                }

                // The button is let go first, and then held until the sign is set. A second press would take it back.
                holds[who] += Tick;
                Body(who).Held = holds[who] > 0.25f && holds[who] < 2.6f ? Act.Jump : Act.None;
                holds[who] = holds[who] > 3f ? 0f : holds[who];
            }, () => choice.Choice != null && choice.Choice.IsMade, null, 60f);
            choose.GoesOn = true;
            yield return choose;
            LastChoice made = choice.Choice;
            if (made != null && made.IsMade)
            {
                _chosen = $"{made.Sign(0)}, {made.Sign(1)}";
                // Two who both want the throne fight for the crown.
                if (made.Divides || made.Ending == Side.HoldOn)
                {
                    _dueled = true;
                    var duel = new PairPlaythroughDuel(_skill, _seed, choice.Duel, Party.Players);
                    yield return new Step { Name = duel.Name, Fight = duel, FoesFirst = false, Longest = 30f, Play = who => { }, Done = () => duel.Won };
                }
            }

            yield return Riddle("The ending", who =>
            {
                if (made != null && made.Ending != Side.None && !_arrived)
                {
                    _arrived = true;
                    _chosen += $": {made.Ending}";
                }
            }, () => StageTravel.IsTravelling, null, 40f);
        }
    }
}
