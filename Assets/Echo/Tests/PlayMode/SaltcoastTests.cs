using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Saltcoast past the salt gate (docs/production/tasks/006), played with the players' own devices: the customs machine,
    /// the coast's path, the quay crabs, the dry tide's two channels and the Guard-lord's duel, alone and together.
    /// </summary>
    public class SaltcoastTests : HandsOnTests
    {
        const float Floor = 0.75f;
        const float Terrace = 5.5f;
        const float CourtFloor = 6.5f;
        const int West = 0;
        const int East = 1;

        CustomsMachine _machine;
        CustomsYard _yard;
        DryTide[] _tides;
        WaveArena _ledge;
        WaveArena _island;
        GuardLord _lord;
        GuardLordCourt _court;
        StrikeBell[] _bells;

        static Vector3 At(float x, float z) => new Vector3(x, z > 423.4f ? CourtFloor : z > 415f ? Terrace : Floor, z);

        static readonly Vector3 AtTheDoor = At(24.5f, 425f);
        static readonly Vector3[] BesideBell = { At(20.4f, 435.8f), At(28.6f, 435.8f) };

        IEnumerator Load()
        {
            yield return Load(SceneNames.WarFront);
            _machine = Object.FindAnyObjectByType<CustomsMachine>();
            _yard = Object.FindAnyObjectByType<CustomsYard>();
            _tides = Object.FindObjectsByType<DryTide>(FindObjectsSortMode.None).OrderBy(tide => tide.transform.position.x).ToArray();
            _ledge = GameObject.Find("Ledge Crab").GetComponent<WaveArena>();
            _island = GameObject.Find("Island Crabs").GetComponent<WaveArena>();
            _lord = Object.FindAnyObjectByType<GuardLord>();
            _court = Object.FindAnyObjectByType<GuardLordCourt>();
            _bells = Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).Where(bell => bell.transform.position.z > 420f).OrderBy(bell => bell.transform.position.x).ToArray();
            yield return For(0.2f);
        }

        /// <summary>Turns a player toward a place without going there.</summary>
        IEnumerator Face(TestControls hands, PlayerController player, Vector3 place)
        {
            Vector3 way = place - player.transform.position;
            Vector3 flat = new Vector3(way.x, 0f, way.z);
            if (flat.sqrMagnitude > 0.0001f)
            {
                flat.Normalize();
                hands.Stick = new Vector2(flat.x, flat.z) * (ReferenceEquals(hands, Pad) ? 0.25f : 1f);
                for (float t = 0f; t < 0.35f; t += Time.deltaTime)
                {
                    yield return Frame();
                    if (t >= 0.06f && Vector3.Dot(player.transform.forward, flat) > 0.75f)
                    {
                        break;
                    }
                }
            }

            hands.Stick = Vector2.zero;
            yield return Frame();
        }

        IEnumerator Strike(TestControls hands, PlayerController player, int bell)
        {
            int before = _bells[bell].Strikes;
            for (int attempt = 0; attempt < 2 && _bells[bell].Strikes == before; attempt++)
            {
                if (attempt > 0)
                {
                    yield return Until(() => !player.IsStunned && !player.IsAttacking, 2f, "Recovers from wave");
                    Put(player, BesideBell[bell]);
                    yield return For(0.1f);
                }

                yield return Face(hands, player, _bells[bell].transform.position);
                yield return Do(hands, Act.Light, () => player.IsAttacking || player.IsStunned, "A cut");
                for (float t = 0f; t < 0.6f && _bells[bell].Strikes == before && !player.IsStunned; t += Time.deltaTime)
                {
                    yield return Frame();
                }
            }

            Assert.That(_bells[bell].Strikes, Is.EqualTo(before + 1), () => $"Strikes court bell {bell} (player 1: {State(player)})");
        }

        IEnumerator Fall(PlayerController player)
        {
            player.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            yield return For(0.1f);
            Assert.That(player.IsDead, Is.True);
        }

        // ---- The customs machine ----------------------------------------------------------------------------------

        Vector3 MachineOffset(float forwardMetres, float rightMetres = 0f)
        {
            Vector3 pos = _machine.transform.position
                + _machine.transform.forward * forwardMetres
                + _machine.transform.right * rightMetres;
            return At(Mathf.Clamp(pos.x, 5.4f, 18.6f), Mathf.Clamp(pos.z, 360.2f, 370.8f));
        }

        [UnityTest]
        public IEnumerator Machine_WakesWhenSomeoneWalksIn_AndKeepsTheGateShut()
        {
            yield return Load();
            Put(One, At(12f, 357.5f));
            yield return For(0.5f);
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            yield return WalkTo(Keys, One, At(12f, 361f));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Waking));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 2f, "On its feet");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(3), "The passage behind them.");

            // A light cut from the front does nothing.
            float whole = _machine.Health.Current;
            Put(One, MachineOffset(2.1f));
            yield return Face(Keys, One, _machine.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut");
            yield return For(0.4f);
            Assert.That(_machine.Health.Current, Is.EqualTo(whole));
            Assert.That(_yard.Gate.WayClear, Is.False);
        }

        [UnityTest]
        public IEnumerator Machine_Alone_StepRoundItsBash_AndTheBellOnItsBackOpensIt()
        {
            yield return Load();
            Put(One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            Put(One, MachineOffset(2.2f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Bashing, 3f, "It draws back");
            yield return For(0.2f); // a person needs a moment
            yield return WalkTo(Keys, One, MachineOffset(1.0f, 2.3f));
            yield return WalkTo(Keys, One, MachineOffset(-1.7f, 2.1f));
            yield return WalkTo(Keys, One, MachineOffset(-2.1f, 0.2f));
            Assert.That(_machine.HitsDealt, Is.Zero, "Stepped round the shove.");
            float whole = _machine.Health.Current;
            yield return Face(Keys, One, _machine.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut in its back");
            yield return Until(() => _machine.BellsRung == 1, 0.5f, "The bell rings");
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Open));
            Assert.That(_machine.Health.Current, Is.LessThan(whole));
        }

        [UnityTest]
        public IEnumerator Machine_ThreeHeavyBlowsFromTheFront_BreakItsShield()
        {
            yield return Load();
            Put(One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            for (int blow = 1; blow <= 3; blow++)
            {
                // As it goes back behind its shield after an attack: that leaves time for one blow.
                yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding && _machine.Brain.PhaseTime < 0.15f && !One.IsAttacking && !One.IsStunned, 8f, "Ready");
                Put(One, MachineOffset(2.1f));
                One.Life.Health.Restore();
                yield return Face(Keys, One, _machine.transform.position);
                int cracks = _machine.Guard.Cracks;
                yield return Do(Keys, Act.Heavy, () => One.IsAttacking, "A heavy blow");
                yield return Until(() => _machine.Guard.Cracks > cracks || _machine.Guard.IsBroken, 1f, $"Blow {blow} cracks it");
            }

            Assert.That(_machine.Guard.IsBroken, Is.True);
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Open));
            float before = _machine.Health.Current;
            yield return Until(() => !One.IsAttacking && !One.IsStunned, 2f, "Ready");
            Put(One, MachineOffset(2.0f));
            yield return Face(Keys, One, _machine.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut from the front");
            yield return For(0.4f);
            Assert.That(_machine.Health.Current, Is.LessThan(before), "Nothing in the way now.");
        }

        [UnityTest]
        public IEnumerator Machine_AParriedBash_OpensIt()
        {
            yield return Load();
            Put(One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            Put(One, MachineOffset(2.1f));
            yield return Face(Keys, One, _machine.transform.position);
            yield return Until(() => _machine.Brain.TimeToBash > 0f && _machine.Brain.TimeToBash < 0.12f, 4f, "About to land");
            Assert.That(_machine.Glint.gameObject.activeSelf, Is.True, "The gold glint says when.");
            float health = One.Life.Health.Current;
            Keys.Held = Act.Parry;
            yield return Until(() => _machine.HitsDealt == 1, 0.5f, "It lands");
            Keys.Held = Act.None;
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [UnityTest]
        public IEnumerator Machine_ChasesAndBullRushChargesAcrossYard_AndSkidExposesRearBell()
        {
            yield return Load();
            Vector3 startPos = _machine.transform.position;
            Put(One, At(12f, 360.2f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");

            // Stay south first so it actively pursues down the yard, then shift north for a bull-rush charge across the yard.
            float moved = 0f;
            bool shiftedNorth = false;
            for (float t = 0f; t < 6f && _machine.Brain.Phase != MachinePhase.ChargeWindup; t += Time.deltaTime)
            {
                if (!shiftedNorth && _machine.transform.position.z <= 363.5f)
                {
                    shiftedNorth = true;
                }

                Vector3 bait = shiftedNorth ? At(12f, 370.4f) : At(12f, 360.1f);
                Put(One, bait);
                One.Life.Health.Restore();
                moved = Mathf.Max(moved, Vector3.Distance(startPos, _machine.transform.position));
                yield return Frame();
            }

            Assert.That(moved, Is.GreaterThan(1.5f), "Actively pursues across the yard.");
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.ChargeWindup), "Telegraphs a bull-rush charge at medium range.");
            Assert.That(_machine.IsChargeTelegraphVisible, Is.True, "Ground charge lane telegraph displays during windup.");

            // Dodge sideways out of the lane and let it rush past into skid recovery.
            Put(One, MachineOffset(1.8f, 2.8f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Charging, 1.5f, "Bull-rush launches");
            yield return Until(() => _machine.Brain.Phase == MachinePhase.ChargeRecover, 2f, "Skids to a halt");
            Assert.That(_machine.IsChargeTelegraphVisible, Is.False, "Telegraph hides after charge.");
            Assert.That(_machine.transform.position.x, Is.InRange(5.0f, 19.0f), "Stays cleanly inside expanded yard X bounds.");
            Assert.That(_machine.transform.position.z, Is.InRange(360.2f, 371.2f), "Stays cleanly inside expanded yard Z bounds.");

            // Strike its exposed rear bell during skid recovery.
            Put(One, MachineOffset(-1.9f));
            yield return Face(Keys, One, _machine.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "Rear bell punish");
            yield return Until(() => _machine.BellsRung == 1, 0.6f, "Rear bell opens it");
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [UnityTest]
        public IEnumerator Machine_Together_OneHoldsItsEye_TheOtherRingsTheBell_AndTheGateOpensForGood()
        {
            yield return Load();
            yield return Join();
            Put(One, At(11f, 360.6f));
            Put(Two, At(13f, 360.6f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            Put(One, MachineOffset(2.5f));
            yield return WalkTo(Pad, Two, MachineOffset(0.5f, 2.4f));
            yield return WalkTo(Pad, Two, MachineOffset(-2.1f, 2.0f));
            yield return WalkTo(Pad, Two, MachineOffset(-2.0f, 0f));
            Assert.That(Vector2.Angle(_machine.Brain.Facing, Vector2.down), Is.LessThan(35f), "Still facing player 1.");
            yield return Face(Pad, Two, _machine.transform.position);
            yield return Do(Pad, Act.Light, () => Two.IsAttacking, "A cut in its back");
            yield return Until(() => _machine.BellsRung == 1, 0.5f, "The bell rings");

            _machine.ReceiveHit(new HitInfo(_machine.Health.Current - 1f, AttackKind.Light, 0, Vector3.back, 0f));
            yield return Until(() => !Two.IsAttacking, 1f, "Ready");
            yield return Do(Pad, Act.Light, () => Two.IsAttacking, "The last cut");
            yield return Until(() => _machine.IsDown, 0.6f, "Down");
            yield return Until(() => _yard.Gate.WayClear, 3f, "The gate opens");
            yield return For(1f);
            Assert.That(_yard.Gate.IsOpen, Is.True);
            yield return WalkTo(Pad, Two, At(11.3f, 373.5f));
            yield return WalkTo(Keys, One, At(14.6f, 364.6f));
            yield return WalkTo(Keys, One, At(13.0f, 369.6f));
            yield return WalkTo(Keys, One, At(12.8f, 373.5f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(4), "Post-Customs checkpoint activates right after defeating CustomsMachine (PT-23).");
        }

        [UnityTest]
        public IEnumerator Machine_AWipe_PutsItBackToSleepWhole_AndThePartyInThePassage()
        {
            yield return Load();
            Vector3 homePos = _machine.transform.position;
            Put(One, At(12f, 358f));
            yield return For(0.2f);
            yield return WalkTo(Keys, One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            yield return For(0.4f); // let it march away from home post
            _machine.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, Vector3.back, 0f));
            Assert.That(_machine.Health.Fraction, Is.LessThan(1f));
            yield return Fall(One);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(358.2f).Within(1f));
            Assert.That(_yard.Wipes, Is.EqualTo(1));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            Assert.That(_machine.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Vector3.Distance(_machine.transform.position, homePos), Is.LessThan(0.15f), "Returned to its starting post.");
            Assert.That(_yard.Gate.IsOpen, Is.False);
            yield return WalkTo(Keys, One, At(12f, 361f));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Waking), "And it can be tried again.");
        }

        // ---- Quay crabs -------------------------------------------------------------------------------------------

        IEnumerator MeetTheLedgeCrab()
        {
            Put(One, At(38.6f, 388f));
            yield return Until(() => _ledge.Alive.Count == 1, 3f, "A crab comes");
        }

        /// <summary>Holds a crab in front of player 1, who faces it.</summary>
        static void Place(Enemy enemy, Vector3 position)
        {
            var body = enemy.GetComponent<CharacterController>();
            body.enabled = false;
            enemy.transform.position = position + Vector3.up * 0.05f;
            body.enabled = true;
        }

        [UnityTest]
        public IEnumerator Crab_ItsShellTurnsBladesAndAPlungingSmash_AHeavyBlowFromTheGroundTipsIt()
        {
            yield return Load();
            yield return MeetTheLedgeCrab();
            Assert.That(_ledge.GatesClosed, Is.True, "The way over the channel is shut.");
            Enemy crab = _ledge.Alive[0];
            float whole = crab.Health.Current;

            // Out of the air: it only rings. The crab is alive and may get under a jump, so it is held off until the smash has begun.
            Put(One, At(39.6f, 387f));
            Place(crab, At(39.6f, 391.5f));
            yield return Face(Keys, One, crab.transform.position);
            Assert.That(One.transform.position.y, Is.EqualTo(Floor).Within(0.15f), "On the floor, not on somebody's baskets.");
            IEnumerator HeldOff(Act act, System.Func<bool> done, string what)
            {
                yield return Do(Keys, act, () =>
                {
                    Place(crab, At(39.6f, 391.5f));
                    return done();
                }, what);
            }

            yield return HeldOff(Act.Jump, () => !One.IsGrounded && One.transform.position.y > Floor + 0.9f, "Jumps");
            yield return HeldOff(Act.Heavy, () => One.CurrentAttack == AttackKind.AerialHeavy, "A plunging smash");
            Place(crab, One.transform.position + Vector3.forward * 1.1f + Vector3.down * (One.transform.position.y - Floor));
            yield return Until(() => crab.Health.Current < whole, 1.5f, "It lands on the lid");
            Assert.That(crab.Health.Current, Is.GreaterThan(whole * 0.8f));
            Assert.That(crab.IsTipped, Is.False);

            // With both feet on the ground: over it goes, and its belly is soft.
            for (int attempt = 0; attempt < 4 && !crab.IsTipped; attempt++)
            {
                // Its own blow may come first; then once more.
                Place(crab, At(39.6f, 391.5f));
                yield return Until(() => !One.IsAttacking && !One.IsStunned, 2f, "Ready");
                Put(One, At(39.6f, 387f));
                One.Life.Health.Restore();
                yield return Face(Keys, One, crab.transform.position);
                Place(crab, At(39.6f, 388.4f));
                yield return Tap(Keys, Act.Heavy, () => One.IsAttacking || One.IsStunned, 1f, "A heavy blow");
                for (float t = 0f; t < 1f && !crab.IsTipped; t += Time.deltaTime)
                {
                    yield return Frame();
                }
            }

            Assert.That(crab.IsTipped, Is.True, "It goes over");
            float tipped = crab.Health.Current;
            crab.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(tipped - crab.Health.Current, Is.EqualTo(15f).Within(0.1f));
            yield return Until(() => !crab.IsTipped, 4f, "And up again");

            crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => !_ledge.GatesClosed, 2f, "The way is open");
        }

        [UnityTest]
        public IEnumerator Crab_TheTideThrowsItOver()
        {
            yield return Load();
            yield return MeetTheLedgeCrab();
            Put(One, At(40.4f, 388f));
            Enemy crab = _ledge.Alive[0];
            float whole = crab.Health.Current;
            for (float t = 0f; t < 8f && _tides[West].Washed == 0; t += Time.deltaTime)
            {
                if (crab.transform.position.x < 44f)
                {
                    Place(crab, new Vector3(46f, 0.4f, 388f));
                }

                yield return Frame();
            }

            Assert.That(_tides[West].Washed, Is.EqualTo(1));
            Assert.That(crab.IsTipped, Is.True);
            Assert.That(crab.Health.Current, Is.LessThan(whole));
        }

        [UnityTest]
        public IEnumerator Crabs_HoldTheIslandInTwos_AndOnceBeatenTheyAreGone()
        {
            yield return Load();
            Put(One, At(54.6f, 388f));
            for (int wave = 0; wave < 2; wave++)
            {
                yield return Until(() => _island.Alive.Count == 2, 4f, $"Pair {wave + 1}");
                Assert.That(_island.GatesClosed, Is.True);
                foreach (Enemy crab in _island.Alive.ToArray())
                {
                    crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
                }

                yield return Until(() => _island.Alive.Count == 0, 1f, "Beaten");
            }

            yield return Until(() => !_island.GatesClosed, 3f, "The way on is open");
            yield return For(2f);
            Assert.That(_island.Alive, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Crabs_APairHoldsTheHeadlandsPath()
        {
            yield return Load();
            var headland = GameObject.Find("Headland Crabs").GetComponent<WaveArena>();
            Put(One, new Vector3(43.5f, 3.6f, 414f));
            yield return Until(() => headland.Alive.Count == 2, 3f, "Two come down");
            Assert.That(headland.GatesClosed, Is.True);
            yield return For(1f);
            foreach (Enemy crab in headland.Alive.ToArray())
            {
                Assert.That(crab.transform.position.y, Is.InRange(2f, 5.6f), "On the slope.");
                crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
            }

            yield return Until(() => !headland.GatesClosed, 3f, "The way up is open");
        }

        // ---- The coast ---------------------------------------------------------------------------------------------

        void NoFights()
        {
            foreach (WaveArena arena in Object.FindObjectsByType<WaveArena>(FindObjectsSortMode.None))
            {
                arena.gameObject.SetActive(false);
            }

            foreach (DryTide tide in _tides)
            {
                tide.gameObject.SetActive(false);
            }
        }

        /// <summary>The trail's middle line with its height, as in Art/Blender/Claude/SaltcoastLand/land.py.</summary>
        static readonly Vector3[] Trail =
        {
            new Vector3(12f, 0.75f, 374.6f), new Vector3(9.3f, 1.5f, 380f), new Vector3(8.3f, 2.9f, 385.6f), new Vector3(11.3f, 3.9f, 391.2f), new Vector3(17.6f, 4.2f, 395f),
            new Vector3(24.6f, 4f, 394f), new Vector3(30.1f, 2.7f, 391.4f), new Vector3(34.7f, 1.4f, 388.9f), new Vector3(39f, 0.75f, 388f), new Vector3(46f, 0.4f, 388f),
            new Vector3(56.5f, 0.75f, 388f), new Vector3(57f, 0.4f, 399f), new Vector3(57f, 0.75f, 407f), new Vector3(52.8f, 0.85f, 410.5f), new Vector3(45f, 3.05f, 413.8f),
            new Vector3(39.2f, 4.2f, 414.6f), new Vector3(32f, 5.2f, 416.4f), new Vector3(25f, 5.5f, 418f), new Vector3(24.5f, 6.5f, 424.2f),
        };

        [UnityTest]
        public IEnumerator Coast_ThePathIsSolidGround_FromTheYardToTheCourt()
        {
            yield return Load();
            NoFights();
            Put(One, new Vector3(12f, Floor, 373f));
            float health = One.Life.Health.Current;
            foreach (Vector3 place in Trail)
            {
                yield return WalkTo(Keys, One, place);
                Assert.That(One.transform.position.y, Is.EqualTo(place.y).Within(0.35f), $"The ground at {place}");
            }

            Assert.That(One.Life.Health.Current, Is.EqualTo(health), "Nobody fell.");
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
        }

        [UnityTest]
        public IEnumerator Coast_WalkingStaysGrounded_AndJumpingIntoDeepOceanKills()
        {
            yield return Load();
            NoFights();
            // Normal walking stays safely grounded along the coastal path and widened grass margins.
            foreach (Vector3 place in Trail.Take(Trail.Length - 1))
            {
                foreach (Vector2 way in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                {
                    Put(One, place + Vector3.up * 0.1f);
                    Keys.Stick = way;
                    yield return For(0.75f);
                    Keys.Stick = Vector2.zero;
                    yield return For(0.15f);
                    Assert.That(One.transform.position.y, Is.GreaterThan(0.3f), $"Walking from {place} toward {way} stays on land ({One.transform.position})");
                    Assert.That(One.IsGrounded, Is.True);
                }
            }

            // Deliberately plunging into the deep ocean below deals lethal drowning damage (PT-25).
            var hazard = Object.FindAnyObjectByType<OceanWaterHazard>();
            Assert.That(hazard, Is.Not.Null, "OceanWaterHazard must exist on Saltcoast.");
            Put(One, new Vector3(32f, -2.0f, 378f));
            yield return Until(() => One.IsDead && hazard.Drownings >= 1, 2f, "Deep ocean plunges kill cleanly");
        }

        [UnityTest]
        public IEnumerator TideAndCrabs_HaveNoBlueArrows_AndUseFlowingWaterBarriers()
        {
            yield return Load();
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(allObjects.Any(go => go.name == "Tide Arrow"), Is.False, "Ugly blue ground arrows removed (PT-27).");
            FlowingWaterBarrier[] waterBarriers = Object.FindObjectsByType<FlowingWaterBarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(waterBarriers.Length, Is.GreaterThanOrEqualTo(3), "Crab encounters use FlowingWaterBarrier instead of yellow lines (PT-28).");
        }

        [UnityTest]
        public IEnumerator FlowingWaterBarrier_WashesGroundedPlayerOffEdgeIntoOcean()
        {
            yield return Load();
            NoFights();
            var hazard = Object.FindAnyObjectByType<OceanWaterHazard>();
            Assert.That(hazard, Is.Not.Null);
            FlowingWaterBarrier barrier = Object.FindObjectsByType<FlowingWaterBarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(b => b.transform.parent != null && b.transform.parent.name == "Island Crabs");
            // Detach from disabled encounter root so only the active flowing water barrier runs for this physics test.
            barrier.transform.SetParent(null, true);
            barrier.gameObject.SetActive(true);
            // Place grounded player right inside the rushing EastChannel crossing torrent.
            Put(One, new Vector3(57.0f, Floor + 0.05f, 395.6f));
            yield return Until(() => barrier.PushesApplied > 0 && barrier.WashedOverEdge >= 1 && One.IsDead && hazard.Drownings >= 1, 5f,
                "Active FlowingWaterBarrier washes a grounded player over the seaward lip into OceanWaterHazard");
        }

        [UnityTest]
        public IEnumerator Coast_FromTheLookoutTheCourtIsSeen_ButOnlyOnceBothAreThere()
        {
            yield return Load();
            yield return Join();
            NoFights();
            // The stage has more than one: this is the one above the court.
            var overlook = GameObject.Find("Overlook").GetComponent<Echo.CameraRig.CameraOverlook>();
            Vector3 lookout = overlook.transform.position;
            float level = Camera.main.transform.eulerAngles.x;
            Put(One, lookout);
            Put(Two, new Vector3(9.3f, 1.5f, 380f));
            yield return For(1.5f);
            Assert.That(overlook.Blend, Is.EqualTo(0f).Within(0.01f), "Their partner still needs the ordinary view.");
            Put(Two, lookout + Vector3.right * 1.5f);
            yield return For(3f);
            Assert.That(overlook.Blend, Is.GreaterThan(0.95f));
            foreach (Vector3 seen in new[] { One.transform.position, One.transform.position + Vector3.up * 1.8f, Two.transform.position, _lord.transform.position + Vector3.up })
            {
                Vector3 view = Camera.main.WorldToViewportPoint(seen);
                Assert.That(view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {seen} at {view}");
            }

            Put(One, new Vector3(39f, Floor, 388f));
            Put(Two, new Vector3(38f, Floor, 387f));
            yield return For(4f);
            Assert.That(overlook.Blend, Is.EqualTo(0f));
            Assert.That(Camera.main.transform.eulerAngles.x, Is.EqualTo(level).Within(0.5f));
        }

        // ---- The dry tide -----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tide_CarriesOnlyWhoItCatches_BackToTheirOwnLedge()
        {
            yield return Load();
            yield return Join();
            DryTide tide = _tides[West];
            Put(Two, At(50.7f, 385.8f));
            Put(One, At(41.5f, 390.3f));
            yield return Until(() => tide.Cycle.Phase == TidePhase.Rising, 1f, "It starts when they come");
            float health = One.Life.Health.Current;
            Vector3 partner = Two.transform.position;
            Put(One, new Vector3(46f, 0.4f, 388f));
            yield return Until(() => tide.Caught == 1, 5f, "It catches them");
            yield return Frame();
            Assert.That(One.transform.position.x, Is.LessThan(42f), "The ledge they came from.");
            Assert.That(One.transform.position.y, Is.EqualTo(Floor).Within(0.15f));
            Assert.That(One.Life.Health.Current, Is.EqualTo(health - 10f).Within(0.1f));
            Assert.That(Vector3.Distance(Two.transform.position, partner), Is.LessThan(0.1f), "Their partner stays.");

            // From the island they go back to the island.
            Put(Two, new Vector3(46f, 0.4f, 388f));
            yield return Until(() => tide.Caught == 2, 6f, "Player 2, from the other side");
            yield return Frame();
            Assert.That(Two.transform.position.x, Is.GreaterThan(50f));
        }

        [UnityTest]
        public IEnumerator Tide_ARunInTheDryTime_OrAJumpOverTheCrest_GetsAcrossEither()
        {
            yield return Load();
            for (int channel = 0; channel < 2; channel++)
            {
                DryTide tide = _tides[channel];
                Vector3 middle = tide.transform.position;

                // The first is crossed eastward, the second northward; both beside the rail, short of the crabs.
                Vector3 Place(float along, float height) => channel == West ? new Vector3(middle.x + along, height, 385.7f) : new Vector3(54.7f, height, middle.z + along);
                Put(One, Place(-4.6f, Floor));
                int sweeps = tide.Cycle.Sweeps;
                yield return Until(() => tide.Cycle.Sweeps == sweeps + 1, 5f, "A wave passes");
                yield return WalkTo(Keys, One, Place(4.3f, Floor));
                Assert.That(tide.Caught, Is.Zero, "Straight across behind it.");

                Put(One, new Vector3(middle.x, 0.4f, middle.z));
                yield return Until(() => tide.Cycle.Phase == TidePhase.Sweeping && tide.Cycle.CrestX > -1.5f, 7f, "The next one comes");
                yield return Do(Keys, Act.Jump, () => One.transform.position.y > 0.4f + 1.4f, "Jumps");
                yield return Until(() => tide.Cycle.Phase == TidePhase.Falling, 3f, "It passes under them");
                Assert.That(tide.Caught, Is.Zero, "Over the crest.");
            }
        }

        [UnityTest]
        public IEnumerator Tide_NeverKills()
        {
            yield return Load();
            Put(One, At(41.5f, 390.3f));
            One.Life.TakeFallDamage(One.Life.Health.Current - 3f);
            Put(One, new Vector3(46f, 0.4f, 388f));
            yield return Until(() => _tides[West].Caught == 1, 7f, "Caught");
            yield return For(0.3f);
            Assert.That(One.IsDead, Is.False);
            Assert.That(One.Life.Health.Current, Is.EqualTo(1f).Within(0.01f));
        }

        // ---- The Guard-lord ---------------------------------------------------------------------------------------

        IEnumerator BeginDuel()
        {
            Put(One, AtTheDoor);
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
        }

        /// <summary>Where someone stands who is this far from her, on the side where there is most room.</summary>
        Vector3 FromHer(float metres)
        {
            Vector3 her = _lord.transform.position;
            Vector3 way = At(24.5f, 429.6f) - her;
            way.y = 0f;
            way = way.magnitude > 0.5f ? way.normalized : Vector3.back;
            Vector3 place = her + way * metres;
            place.y = CourtFloor;
            return place;
        }

        /// <summary>Keeps player 1 this far from her until she makes this attack; then they are on their own.</summary>
        IEnumerator Bait(LordPhase attack, float metres)
        {
            for (float t = 0f; t < 25f && _lord.Brain.Phase != attack; t += Time.deltaTime)
            {
                if (_lord.Brain.Phase == LordPhase.Stalk)
                {
                    Put(One, FromHer(metres));
                }

                One.Life.Health.Restore();
                yield return Frame();
            }

            Assert.That(_lord.Brain.Phase, Is.EqualTo(attack));
        }

        [UnityTest]
        public IEnumerator Duel_WalkingUpTheStepsStartsIt_ShutsTheWayBack_AndBringsThePartnerIn()
        {
            yield return Load();
            yield return Join();
            Put(One, At(24.5f, 419.2f));
            Put(Two, At(26.5f, 418f));
            yield return For(0.5f);
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
            yield return WalkTo(Keys, One, AtTheDoor);
            yield return Frame();
            Assert.That(One.transform.position.y, Is.EqualTo(CourtFloor).Within(0.1f), "Up the steps.");
            Assert.That(_court.State, Is.EqualTo(CourtState.Fighting));
            Assert.That(_court.Closed, Is.True);
            Assert.That(_court.Words, Is.Not.Empty);
            Assert.That(Two.transform.position.z, Is.GreaterThan(423.7f), "Not shut out.");
            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.GreaterThan(0.7f));
            foreach (PlayerController player in Party.Players)
            {
                Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
                Assert.That(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {view}");
            }
        }

        [UnityTest]
        public IEnumerator Duel_NobodyIsLeftInPeace_InTheMiddleOrAnywhereElse()
        {
            yield return Load();
            yield return BeginDuel();
            foreach (Vector3 place in new[] { At(24.5f, 430.6f), At(18.5f, 424.3f), At(30.5f, 424.3f), BesideBell[West], At(24.5f, 437.1f), At(30.8f, 431.1f) })
            {
                Put(One, place);
                One.Life.Health.Restore();
                int dealt = _lord.HitsDealt;
                yield return Until(() => _lord.HitsDealt > dealt, 10f, $"She comes to {place}");
                yield return Until(() => !One.IsStunned, 3f, "Up again");
            }
        }

        [UnityTest]
        public IEnumerator Duel_AParriedLunge_LeavesHerOpen()
        {
            yield return Load();
            yield return BeginDuel();
            yield return Bait(LordPhase.Lunge, 4.3f);
            yield return Until(() => _lord.Brain.TimeToLunge < 0.1f, 1f, "About to land");
            yield return Face(Keys, One, _lord.transform.position);
            float health = One.Life.Health.Current;
            int dealt = _lord.HitsDealt;
            Keys.Held = Act.Parry;
            yield return Until(() => _lord.HitsDealt == dealt + 1, 0.5f, "It lands");
            Keys.Held = Act.None;
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));

            float resolve = _lord.Resolve.Current;
            yield return For(0.5f);
            Put(One, FromHer(1.5f));
            yield return Face(Keys, One, _lord.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut");
            yield return For(0.4f);
            Assert.That(_lord.Resolve.Current, Is.LessThan(resolve));
        }

        [UnityTest]
        public IEnumerator Duel_TheHookPassesUnderAJump()
        {
            yield return Load();
            yield return BeginDuel();
            yield return Bait(LordPhase.Reap, 2f);
            float health = One.Life.Health.Current;
            int dealt = _lord.HitsDealt;
            yield return Until(() => _lord.Brain.PhaseTime > _lord.Config.Reap.HitFrom - 0.1f, 1f, "It starts round");
            yield return Do(Keys, Act.Jump, () => One.transform.position.y > CourtFloor + 1.4f, "Jumps");
            yield return Until(() => _lord.Brain.Phase != LordPhase.Reap, 2f, "It is over");
            Assert.That(_lord.HitsDealt, Is.EqualTo(dealt), "It passed under them.");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
        }

        IEnumerator ToTheWard()
        {
            yield return BeginDuel();
            Put(One, BesideBell[West]);
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current * 0.4f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 6f, "The ward goes up");
            One.Life.Health.Restore();
            yield return Until(() => !One.IsStunned && !One.IsAttacking, 2f, "On their feet");
            Put(One, BesideBell[West]);
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(50f, AttackKind.Heavy, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.EqualTo(resolve), "No blow lands.");
        }

        [UnityTest]
        public IEnumerator Duel_BehindTheWard_HerRingsOfWaterMustBeJumped()
        {
            yield return Load();
            yield return ToTheWard();
            var place = At(24.5f, 426.3f);
            Put(One, place);
            int dealt = _lord.HitsDealt;
            yield return Until(() => _lord.HitsDealt == dealt + 1, 5f, "Whoever stands is caught");
            yield return Until(() => !One.IsStunned, 2f, "Up again");
            Put(One, place);
            dealt = _lord.HitsDealt;
            RingWaves waves = _lord.Waves;
            bool Coming() => Enumerable.Range(0, waves.Count).Any(i => waves.Radius(i) > 2.7f && waves.Radius(i) < 3.3f);
            yield return Until(Coming, 5f, "The next one");
            Keys.Held = Act.Jump; // held: as high and long as it goes
            yield return For(0.5f);
            Keys.Held = Act.None;
            Assert.That(_lord.HitsDealt, Is.EqualTo(dealt), "It runs through under them.");
        }

        [UnityTest]
        public IEnumerator Duel_Together_BothBellsSilencedBreakTheWard()
        {
            yield return Load();
            yield return Join();
            yield return ToTheWard();
            Put(Two, BesideBell[East]);
            yield return For(0.1f);
            Assert.That(_court.Feeds(West) && _court.Feeds(East), Is.True);
            Assert.That(_court.Words, Does.Contain("both"));
            yield return Strike(Keys, One, West);
            yield return Frame();
            Assert.That(_court.Feeds(West), Is.False, "It has gone quiet.");
            Assert.That(_court.Words, Does.Contain("other bell"));
            Assert.That(_lord.IsWarded, Is.True, "One is not enough.");
            yield return Strike(Pad, Two, East);
            Assert.That(_lord.IsWarded, Is.False);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.EqualTo(resolve - 10f));
        }

        [UnityTest]
        public IEnumerator Duel_Alone_ARunFromBellToBell_OrAnEchoAtTheOther()
        {
            yield return Load();
            yield return ToTheWard();
            yield return Strike(Keys, One, West);
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(Keys, One, BesideBell[East]);
            // One of her rings may come just then and break off the cut: then they cut again.
            yield return Face(Keys, One, _bells[East].transform.position);
            yield return Tap(Keys, Act.Light, () => _lord.Brain.Phase == LordPhase.Open, 2.5f, "Run.");

            _lord.ReceiveHit(new HitInfo(_lord.Config.MaxResolve * 0.3f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 8f, "Again");
            One.Life.Health.Restore();
            yield return Until(() => !One.IsStunned, 2f, "On their feet");
            Put(One, BesideBell[West]);
            yield return For(0.15f);
            yield return Until(() => One.IsGrounded && !One.IsStunned, 2f, "Grounded beside west bell");
            int before = _bells[West].Strikes;
            yield return Do(Keys, Act.Echo, () => Echoes(One).Phase == EchoPhase.Armed, "Ready to record");
            yield return Strike(Keys, One, West);
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            Put(One, BesideBell[East]);
            yield return Until(() => _bells[West].Strikes == before + 2, 4f, "The echo rings it again");
            Assert.That(_lord.IsWarded, Is.True, "In time.");
            yield return Until(() => !One.IsStunned, 2f, "On their feet at east bell for echo");
            Put(One, BesideBell[East]);
            yield return Strike(Keys, One, East);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open), "Echo.");
        }

        [UnityTest]
        public IEnumerator Duel_TheWardSinksByItself()
        {
            yield return Load();
            yield return ToTheWard();
            for (float t = 0f; t < _lord.Config.WardTime + 0.5f && _lord.IsWarded; t += Time.deltaTime)
            {
                One.Life.Health.Restore();
                yield return Frame();
            }

            Assert.That(_lord.IsWarded, Is.False, "Nobody has to know about the bells.");
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.LessThan(resolve));
        }

        [UnityTest]
        public IEnumerator Duel_AWipe_StartsHerOver_AndThePartyAtTheFootOfTheSteps()
        {
            yield return Load();
            Put(One, At(24.5f, 418f));
            yield return For(0.3f);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(7));
            yield return WalkTo(Keys, One, AtTheDoor);
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            _lord.ReceiveHit(new HitInfo(60f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Fall(One);
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
            Assert.That(_court.Closed, Is.False);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(418f).Within(1f));
            Assert.That(_lord.Resolve.Fraction, Is.EqualTo(1f));
            Assert.That(_lord.transform.position.z, Is.EqualTo(430.6f).Within(0.1f), "Back in the middle.");
            Assert.That(_court.Wipes, Is.EqualTo(1));
            yield return WalkTo(Keys, One, AtTheDoor);
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "And it can be tried again");
        }

        [UnityTest]
        public IEnumerator Duel_WithoutResolve_SheIsDisarmed_AndTheWayOnIsOpen()
        {
            yield return Load();
            Assert.That(Object.FindAnyObjectByType<StageExit>(), Is.Null);
            yield return ToTheWard();
            _lord.SilenceBells();
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current - 1f, AttackKind.Light, 0, Vector3.forward, 0f));
            Put(One, FromHer(1.5f));
            yield return Face(Keys, One, _lord.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "The last cut");
            yield return Until(() => _lord.IsDisarmed, 0.6f, "Disarmed");
            yield return For(0.1f);
            Assert.That(_court.State, Is.EqualTo(CourtState.Won));
            Assert.That(_court.Closed, Is.False);
            float health = One.Life.Health.Current;
            yield return For(3f);
            Assert.That(One.Life.Health.Current, Is.EqualTo(health), "She is done.");
            Assert.That(_lord.gameObject.activeInHierarchy, Is.True, "And still there.");
            Assert.That(_court.CrownDrop, Is.Not.Null, "Guard-lord drops a Crown Piece (PT-29).");
            Assert.That(_court.CrownDrop.IsDropped || _court.CrownDrop.IsCollected, Is.True, "Crown Piece drops on disarm.");
            if (!_court.CrownDrop.IsCollected)
            {
                Put(One, _court.CrownDrop.transform.position);
                yield return Until(() => _court.CrownDrop.IsCollected, 2f, "Player collects Guard-lord's Crown Piece");
            }

            Put(One, At(26.5f, 431.6f));
            yield return WalkTo(Keys, One, At(25f, 435.7f));
            yield return Until(() => StageTravel.IsTravelling, 2f, "The party goes on");
            yield return OnTheWay.GoOn(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Echo.Menus.SceneNames.SaltPans && !StageTravel.IsTravelling, 40f, "To the salt pans", UnityEngine.InputSystem.Keyboard.current);
            yield return For(0.3f);
            PlayerController there = Object.FindAnyObjectByType<Echo.Session.PlayerJoinManager>().Players.Single();
            Assert.That(there.transform.position.y, Is.EqualTo(6f).Within(0.6f), "On the landing.");
        }
    }
}
