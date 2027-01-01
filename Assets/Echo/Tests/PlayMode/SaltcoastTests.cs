using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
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
        static readonly Vector3[] BesideBell = { At(15.95f, 439.8f), At(33.05f, 439.8f) };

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
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                // They drift on while they turn, so the way there changes. The keyboard only knows eight ways: 22.5 degrees at most.
                Vector3 way = place - player.transform.position;
                way.y = 0f;
                if (way.sqrMagnitude < 0.0001f || t >= 0.06f && Vector3.Angle(player.transform.forward, way) < 24f)
                {
                    break;
                }

                way.Normalize();
                hands.Stick = new Vector2(way.x, way.z) * (ReferenceEquals(hands, Pad) ? 0.25f : 1f);
                yield return Frame();
            }

            hands.Stick = Vector2.zero;
            yield return Frame();
        }

        /// <summary>The wall of water that keeps the way on shut behind a crab fight.</summary>
        static FlowingWaterBarrier Water(WaveArena fight) => fight.GetComponentInChildren<FlowingWaterBarrier>(true);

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
            return At(Mathf.Clamp(pos.x, 3.4f, 20.6f), Mathf.Clamp(pos.z, 360.2f, 370.8f));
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
        public IEnumerator Machine_WithItsShieldOverhead_CanBeHurtFromTheFront_AndSlamsAllTheSame()
        {
            yield return Load();
            Put(One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            for (float t = 0f; t < 15f && !(_machine.Brain.Phase == MachinePhase.Slamming && _machine.Brain.IsShieldAside); t += Time.deltaTime)
            {
                One.Life.Health.Restore();
                if (_machine.Brain.Phase == MachinePhase.Guarding && !One.IsStunned && Vector3.Distance(One.transform.position, MachineOffset(2.2f)) > 0.8f)
                {
                    Put(One, MachineOffset(2.2f));
                }

                yield return null;
            }

            Assert.That(_machine.Brain.IsShieldAside, Is.True, "It holds its shield over its head.");
            float before = _machine.Health.Current;
            Assert.That(_machine.ReceiveHit(new HitInfo(10f, AttackKind.Heavy, 0, -_machine.transform.forward, 0f)), Is.False, "It isn't broken off.");
            Assert.That(_machine.Health.Current, Is.EqualTo(before - 10f).Within(0.01f));
            Assert.That(_machine.Guard.Cracks, Is.Zero, "The shield wasn't in the way.");
            Assert.That(_machine.BellsRung, Is.Zero, "The bell is on its back.");
            Assert.That(_machine.Brain.TimeToSlam, Is.GreaterThan(0f), "The slam comes all the same.");
            yield return Until(() => _machine.Brain.TimeToSlam <= 0f, 1f, "It lands");
            before = _machine.Health.Current;
            _machine.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, -_machine.transform.forward, 0f));
            Assert.That(_machine.Health.Current, Is.EqualTo(before), "The shield is down again.");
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

            // Dodge sideways out of the lane and let it rush past into skid recovery.
            Put(One, MachineOffset(1.8f, 2.8f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Charging, 1.5f, "Bull-rush launches");
            yield return Until(() => _machine.Brain.Phase == MachinePhase.ChargeRecover, 2f, "Skids to a halt");
            Assert.That(_machine.transform.position.x, Is.InRange(3.0f, 21.0f), "Stays cleanly inside the yard's X bounds.");
            Assert.That(_machine.transform.position.z, Is.InRange(360.2f, 371.2f), "Stays cleanly inside the yard's Z bounds.");

            // Strike its exposed rear bell during skid recovery.
            Put(One, MachineOffset(-1.9f));
            yield return Face(Keys, One, _machine.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "Rear bell punish");
            yield return Until(() => _machine.BellsRung == 1, 0.6f, "Rear bell opens it");
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Open));
        }

        [UnityTest]
        public IEnumerator Machine_SomebodyWhoOnlyWaitsWithARaisedSword_IsStruckByItsFlyingShieldOrAFurrow()
        {
            yield return Load();
            Put(One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            Put(One, MachineOffset(5f));
            float farthest = 0f;
            float held = 0f;
            for (float t = 0f; t < 14f && (_machine.HitsDealt == 0 || _machine.Brain.Throws == 0 || farthest < 2.5f); t += Time.deltaTime)
            {
                // Holds it, lets go when it can't be held any longer, and raises it again.
                held = One.IsStunned || held > 1.4f ? 0f : held + Time.deltaTime;
                Keys.Held = held > 0.05f ? Act.Heavy : Act.None;
                One.Life.Health.Restore();
                farthest = Mathf.Max(farthest, Vector3.Distance(_machine.ShieldPosition, _machine.transform.position));
                yield return Frame();
            }

            Keys.Held = Act.None;
            Assert.That(_machine.Brain.Throws, Is.GreaterThanOrEqualTo(1));
            Assert.That(farthest, Is.GreaterThan(2.5f), "The shield one sees is the shield that flies.");
            Assert.That(_machine.HitsDealt, Is.GreaterThanOrEqualTo(1));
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

            // While its shield is busy with player 1. Whoever lingers beside it otherwise meets its other arm.
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Bashing, 4f, "It shoves at player 1");
            Put(Two, MachineOffset(-0.6f, 2.4f));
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
            Assert.That(Party.CheckpointOrder, Is.LessThan(4), "Not yet at the gate (N229).");
            yield return WalkTo(Pad, Two, At(9.3f, 380.6f));
            yield return For(0.2f);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(4), "Up the path behind it.");
        }

        /// <summary>N229: it could be lit from inside the yard, so that a new try began behind a machine nobody had beaten.</summary>
        [UnityTest]
        public IEnumerator TheCheckpointBehindTheMachine_CountsOnlyOnceItIsBeaten()
        {
            yield return Load();
            Checkpoint behind = Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Single(one => one.Order == 4);
            Vector3 place = behind.transform.position;
            Assert.That(place.z, Is.GreaterThan(378f), "Well past the yard, which ends at 371.6.");
            Put(One, At(12f, 370.6f));
            yield return For(0.4f);
            Assert.That(behind.IsReached, Is.False, "Close to the shut gate.");
            Put(One, place);
            yield return For(0.4f);
            Assert.That(behind.IsReached, Is.False, "However they got there.");
            _yard.SetDone(1);
            yield return For(0.4f);
            Assert.That(behind.IsReached, Is.True);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator Machine_AWipe_PutsItBackToSleepWhole_AndThePartyAtTheMarket()
        {
            yield return Load();
            Vector3 homePos = _machine.transform.position;
            Put(One, new Vector3(12f, 0.1f, 330f));
            yield return Until(() => Party.CheckpointOrder == 1, 2f, "The market checkpoint");
            Put(One, At(12f, 358f));
            yield return For(0.2f);
            yield return WalkTo(Keys, One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            yield return For(0.4f); // let it march away from home post
            _machine.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, Vector3.back, 0f));
            Assert.That(_machine.Health.Fraction, Is.LessThan(1f));
            yield return Fall(One);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(330f).Within(1f));
            Assert.That(_yard.Wipes, Is.EqualTo(1));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            Assert.That(_machine.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Vector3.Distance(_machine.transform.position, homePos), Is.LessThan(0.15f), "Returned to its starting post.");
            Assert.That(_yard.Gate.IsOpen, Is.False);
            Put(One, At(12f, 358f));
            yield return For(0.2f);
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
            Assert.That(Water(_ledge).Closed, Is.True, "The way over the channel is shut.");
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
            yield return Until(() => !Water(_ledge).Closed, 5f, "The water runs off");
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
            Assert.That(Water(_island).isActiveAndEnabled && Water(_island).Closed, Is.True, "It stands there from the start.");
            Put(One, At(54.6f, 388f));
            for (int wave = 0; wave < 2; wave++)
            {
                yield return Until(() => _island.Alive.Count == 2, 4f, $"Pair {wave + 1}");
                Assert.That(Water(_island).Closed, Is.True);
                Assert.That(Water(_island).Drained, Is.Zero);
                foreach (Enemy crab in _island.Alive.ToArray())
                {
                    crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
                }

                yield return Until(() => _island.Alive.Count == 0, 1f, "Beaten");
            }

            yield return Until(() => !Water(_island).Closed, 5f, "The way on is open");
            yield return For(2f);
            Assert.That(Water(_island).Drained, Is.EqualTo(1f), "All of it.");
            Assert.That(_island.Alive, Is.Empty);
        }

        [UnityTest]
        public IEnumerator Crabs_Together_OneHeavesUpTheOther_AndASpitterComesWithTheSecondPair()
        {
            yield return Load();
            yield return Join();
            var pack = _island.GetComponent<CrabPack>();
            Put(One, At(54.6f, 388f));
            Put(Two, At(54.6f, 391f));
            yield return Until(() => _island.Alive.Count == 2, 4f, "The first pair");
            yield return Until(() => _island.Alive.All(crab => crab.IsFree), 4f, "On their feet");
            Enemy down = _island.Alive[0];
            Enemy other = _island.Alive[1];
            var way = new System.Text.StringBuilder();
            for (int fall = 0; fall < 4 && pack.Raised == 0; fall++)
            {
                // In the middle of a blow it can't come: that is when to tip its partner.
                yield return Until(() =>
                {
                    One.Life.Health.Restore();
                    Two.Life.Health.Restore();
                    return !down.IsTipped && other.IsFree;
                }, 8f, "The other one is free");
                down.ReceiveHit(new HitInfo(1f, AttackKind.Heavy, 0, Vector3.forward, 0f));
                Assert.That(down.IsTipped, Is.True);
                for (float t = 0f, next = 0f; down.IsTipped && pack.Raised == 0; t += Time.deltaTime)
                {
                    if (t >= next)
                    {
                        next += 0.3f;
                        way.Append($" {t:0.0}s: {(other.transform.position - down.transform.position).magnitude:0.0} m, free {other.IsFree}, down for {down.TippedLeft:0.0};");
                    }

                    One.Life.Health.Restore();
                    Two.Life.Health.Restore();
                    yield return Frame();
                }
            }

            Assert.That(pack.Raised, Is.EqualTo(1), $"The other comes over:{way}");
            yield return Until(() => !down.IsTipped, 0.8f, "Up again, sooner than by itself");

            foreach (Enemy crab in _island.Alive.ToArray())
            {
                crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
            }

            yield return Until(() => _island.Alive.Count == 3, 4f, "The second pair, and a spitter");
            Assert.That(_island.Alive.Count(enemy => enemy.IsShelled), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TheWarFront_IsHeardOnlyFromNearBy()
        {
            yield return Load();
            var front = Object.FindAnyObjectByType<WarFront>();
            Put(One, At(13f, 120f));
            yield return For(0.2f);
            Assert.That(front.Loudness, Is.Zero, "Far off.");
            Put(One, At(13f, 244f));
            yield return For(0.2f);
            Assert.That(front.Loudness, Is.EqualTo(1f), "In the middle of it.");
        }

        [UnityTest]
        public IEnumerator Crabs_APairHoldsTheHeadlandsPath()
        {
            yield return Load();
            var headland = GameObject.Find("Headland Crabs").GetComponent<WaveArena>();
            Put(One, new Vector3(43.5f, 3.6f, 414f));
            yield return Until(() => headland.Alive.Count == 2, 3f, "Two come down");
            Assert.That(Water(headland).Closed, Is.True);
            yield return For(1f);
            foreach (Enemy crab in headland.Alive.ToArray())
            {
                Assert.That(crab.transform.position.y, Is.InRange(2f, 5.6f), "On the slope.");
                crab.ReceiveHit(new HitInfo(1000f, AttackKind.Light, 0, Vector3.forward, 0f));
            }

            yield return Until(() => !Water(headland).Closed, 5f, "The way up is open");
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

        /// <summary>The trail's middle line with its height, as in Art/Blender/Claude/SaltcoastLand2/land.py.</summary>
        static readonly Vector3[] Trail =
        {
            new Vector3(12f, 0.75f, 374.6f), new Vector3(9.3f, 1.5f, 380f), new Vector3(8.3f, 2.9f, 385.6f), new Vector3(11.3f, 4.34f, 391.2f), new Vector3(17.6f, 4.4f, 395f),
            new Vector3(24.6f, 4.28f, 394f), new Vector3(30.1f, 2.7f, 391.4f), new Vector3(34.7f, 0.75f, 388.9f), new Vector3(39f, 0.75f, 388f), new Vector3(46f, 0.4f, 388f),
            new Vector3(56.5f, 0.75f, 388f), new Vector3(57f, 0.4f, 399f), new Vector3(57f, 0.75f, 407f), new Vector3(52.8f, 0.85f, 410.5f), new Vector3(45f, 3.05f, 413.8f),
            new Vector3(39.2f, 3.77f, 414.6f), new Vector3(32f, 5.48f, 416.4f), new Vector3(25f, 5.5f, 418f), new Vector3(24.5f, 6.5f, 424.2f),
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
        public IEnumerator Coast_WalkingStaysGrounded_AndTheDeepSeaGivesThemBack_BadlyHurt()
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

            // The deep sea takes a big share of somebody alone, and all of it once too little is left (N171).
            var hazard = Object.FindAnyObjectByType<OceanWaterHazard>();
            Assert.That(hazard, Is.Not.Null, "OceanWaterHazard must exist on Saltcoast.");
            One.Life.Health.Restore();
            Put(One, new Vector3(32f, -2.0f, 378f));
            yield return Until(() => hazard.Drownings == 1, 2f, "The sea takes them");
            yield return For(0.5f);
            Assert.That(One.transform.position.y, Is.GreaterThan(0.3f), "Back on land.");
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(0.6f).Within(0.01f));
            One.Life.Health.Set(20f);
            yield return For(3f);
            Put(One, new Vector3(32f, -2.0f, 378f));
            yield return Until(() => One.IsDead, 2f, "Too little left");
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
            foreach (DryTide tide in Object.FindObjectsByType<DryTide>(FindObjectsSortMode.None))
            {
                tide.enabled = false; // it carries people back to the ledge, out of this water
            }

            // Wherever it catches somebody in the east channel, it takes them over the edge and never only holds them there.
            foreach (float z in new[] { 396f, 396.6f, 397.2f })
            {
                yield return Until(() => !One.IsDead, 10f, "On their feet");
                One.Life.Health.Restore();
                int washed = barrier.WashedOverEdge, drowned = hazard.Drownings;
                Put(One, new Vector3(57f, Floor + 0.05f, z));
                yield return Until(() => barrier.WashedOverEdge > washed && hazard.Drownings > drowned, 5f,
                    $"Washed over the seaward edge into the ocean from Z {z}");
            }
        }

        [UnityTest]
        public IEnumerator HeadlandWater_ClosesTheWholeWay_AndNobodyJumpsOverIt()
        {
            yield return Load();
            NoFights();
            FlowingWaterBarrier water = Water(Object.FindObjectsByType<WaveArena>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(arena => arena.name == "Headland Crabs"));
            water.transform.SetParent(null, true); // the wall without its crabs
            water.gameObject.SetActive(true);
            foreach (float z in new[] { 411f, 413f, 415f, 417f, 418.5f })
            {
                yield return Until(() => !One.IsDead, 10f, "On their feet");
                One.Life.Health.Restore();
                Put(One, new Vector3(42f, 7f, z));
                yield return Until(() => One.IsGrounded, 2f, $"On the path at Z {z}");
                float farthest = float.MaxValue;
                for (float t = 0f; t < 1.6f && !One.IsDead; t += Time.deltaTime)
                {
                    Keys.Stick = Vector2.left;
                    Keys.Held = t % 0.7f < 0.35f ? Act.Jump : Act.None; // and again in the air
                    yield return Frame();
                    if (One.transform.position.z > 409.5f)
                    {
                        farthest = Mathf.Min(farthest, One.transform.position.x); // not once it has thrown them into the cove
                    }
                }

                Keys.Stick = Vector2.zero;
                Keys.Held = Act.None;
                Assert.That(farthest, Is.GreaterThan(35.5f), $"Held at Z {z}");
            }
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
            // The crabs' walls of water stand in both channels and wash off whoever comes close: beaten, they are gone.
            _ledge.gameObject.SetActive(false);
            _island.gameObject.SetActive(false);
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
            yield return Until(() => _lord.Brain.Phase == LordPhase.Stalk, 4f, "She is there");
        }

        /// <summary>Where someone stands who is this far from her, on the side where there is most room.</summary>
        Vector3 FromHer(float metres)
        {
            Vector3 her = _lord.transform.position;
            Vector3 way = At(24.5f, 431.5f) - her;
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
            Assert.That(Two.transform.position.z, Is.GreaterThan(423.7f), "Not shut out.");
            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.GreaterThan(0.7f));
            foreach (PlayerController player in Party.Players)
            {
                Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
                Assert.That(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {view}");
            }
        }

        [UnityTest]
        public IEnumerator Duel_SheWalksHerRounds_GoesInWhenSomebodyComes_AndBurstsOutOfHerDoor()
        {
            yield return Load();
            Vector3 was = _lord.transform.position;
            yield return For(1.5f);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Waiting));
            Assert.That(Vector3.Distance(_lord.transform.position, was), Is.GreaterThan(1f), "She doesn't stand and wait.");
            Put(One, At(24.5f, 418f));
            yield return Until(() => _lord.Brain.Phase == LordPhase.Within, 8f, "In through her door");
            yield return Until(() => _court.Door.Share <= 0f, 2f, "It shuts");
            yield return WalkTo(Keys, One, AtTheDoor);
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            Assert.That(_lord.Brain.Hidden, Is.True, "The bells first.");
            yield return Until(() => !_lord.Brain.Hidden, 2f, "Out she comes");
            yield return Frame();
            Assert.That(_court.Door.IsOpen, Is.True);
            yield return Until(() => _lord.Brain.Phase == LordPhase.Stalk, 2f, "And at once goes for them");
            Assert.That(_lord.transform.position.z, Is.LessThan(435f));
            yield return Until(() => _court.Door.Share <= 0f, 3f, "Shut behind her");
        }

        [UnityTest]
        public IEnumerator Duel_NobodyIsLeftInPeace_InTheMiddleOrAnywhereElse()
        {
            yield return Load();
            yield return BeginDuel();
            foreach (Vector3 place in new[] { At(24.5f, 432.5f), At(12.1f, 424.3f), At(36.9f, 424.3f), BesideBell[West], At(24.5f, 440.7f), At(37.9f, 433f) })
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
            // Turned towards her in good time: a few slow frames would otherwise take the whole moment.
            yield return Until(() => _lord.Brain.TimeToLunge < 0.3f, 1f, "On its way");
            yield return Face(Keys, One, _lord.transform.position);
            yield return Until(() => _lord.Brain.TimeToLunge < 0.12f, 1f, "About to land");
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
        public IEnumerator Duel_HerHookIsWhereItHurts_AsLargeAsSheIs()
        {
            yield return Load();
            yield return BeginDuel();
            yield return Bait(LordPhase.Lunge, 4.3f);
            Assert.That(_lord.HeavySign.gameObject.activeSelf, Is.False, "This one can be parried.");
            yield return Until(() => _lord.Brain.PhaseTime > _lord.Config.Lunge.HitTo + 0.05f, 2f, "The stab is out");
            Vector3 hook = _lord.Hook.position - _lord.transform.position;
            hook.y = 0f;
            Assert.That(hook.magnitude, Is.EqualTo(_lord.Config.LungeReach).Within(0.2f));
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
            var place = At(24.5f, 428.2f);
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

        /// <summary>Each at the bell that waits for them, and both cut at the same moment. A ring of water may break that off: then once more.</summary>
        IEnumerator StrikeTogether(System.Func<bool> done, string what)
        {
            for (int attempt = 0; attempt < 5 && !done(); attempt++)
            {
                yield return Until(() => _court.Feeds(West) && _court.Feeds(East) && !One.IsStunned && !Two.IsStunned && !One.IsAttacking && !Two.IsAttacking, 5f, "Both bells ring");
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
                int mine = _court.Bells.BellOf(0), theirs = _court.Bells.BellOf(1);
                Put(One, BesideBell[mine]);
                Put(Two, BesideBell[theirs]);
                yield return Face(Keys, One, _bells[mine].transform.position);
                yield return Face(Pad, Two, _bells[theirs].transform.position);
                Keys.Held = Pad.Held = Act.Light;
                yield return For(0.1f);
                Keys.Held = Pad.Held = Act.None;
                for (float t = 0f; t < 0.8f && !done(); t += Time.deltaTime)
                {
                    yield return Frame();
                }
            }

            Assert.That(done(), Is.True, what);
        }

        [UnityTest]
        public IEnumerator Duel_Together_EachMustStrikeABell_AtTheSameMoment_Twice()
        {
            yield return Load();
            yield return Join();
            yield return ToTheWard();
            Assert.That(_lord.Together, Is.True);
            Assert.That(_court.Feeds(West) && _court.Feeds(East), Is.True);

            // One player at both, however fast: the other bell waits for the other player.
            var cut = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: 0);
            int mine = _court.Bells.BellOf(0);
            _bells[mine].ReceiveHit(cut);
            Assert.That(_court.Feeds(mine), Is.False, "It has gone quiet.");
            _bells[1 - mine].ReceiveHit(cut);
            Assert.That(_court.Feeds(1 - mine), Is.True);
            Assert.That(_lord.IsWarded, Is.True);

            yield return StrikeTogether(() => _court.Bells.Cracks == 1, "It cracks");
            Assert.That(_lord.IsWarded, Is.True, "Not yet: now each has the other's bell.");
            yield return StrikeTogether(() => !_lord.IsWarded, "And breaks");
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.EqualTo(resolve - 10f));
        }

        [UnityTest]
        public IEnumerator Duel_WhileTheWardIsUp_BothBellsAndBothPlayersAreInThePicture()
        {
            yield return Load();
            yield return Join();
            yield return ToTheWard();
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                // At their bells, whatever her rings do.
                Put(One, BesideBell[West]);
                Put(Two, BesideBell[East]);
                One.Life.Health.Restore();
                Two.Life.Health.Restore();
                yield return Frame();
            }

            Assert.That(_lord.IsWarded, Is.True);
            foreach (Vector3 seen in Party.Players.Select(player => player.transform.position + Vector3.up).Concat(_bells.Select(bell => bell.transform.position)))
            {
                Vector3 view = Camera.main.WorldToViewportPoint(seen);
                Assert.That(view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {seen} at {view}");
            }
        }

        [UnityTest]
        public IEnumerator Duel_AWaveOnItsWayRollsOnToTheEdge_WhenTheWardBreaks()
        {
            yield return Load();
            yield return ToTheWard();
            yield return Until(() => _lord.Waves.Count > 0, 4f, "A ring of water");
            _lord.SilenceBells();
            int last = _lord.Waves.Count - 1;
            float radius = _lord.Waves.Radius(last);
            yield return For(0.3f);
            Assert.That(_lord.Waves.Count, Is.GreaterThan(0), "It is still there.");
            Assert.That(_lord.Waves.Radius(_lord.Waves.Count - 1), Is.GreaterThan(radius));
            yield return Until(() => _lord.Waves.Count == 0, 5f, "Over the edge and gone");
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

            // Down to the next stage, whatever the bells have given her back meanwhile.
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current - _lord.Resolve.Max * 0.3f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 8f, "Again");
            One.Life.Health.Restore();
            yield return Until(() => !One.IsStunned, 2f, "On their feet");
            Put(One, BesideBell[West]);
            yield return For(0.15f);
            yield return Until(() => One.IsGrounded && !One.IsStunned, 2f, "Grounded beside west bell");
            int before = _bells[West].Strikes;
            GiveEcho(One);
            yield return Do(Keys, Act.Echo, () => Echoes(One).Phase == EchoPhase.Recording, "Ready to record");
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
            yield return Until(() => _lord.Brain.Phase == LordPhase.Stalk, 4f, "She is there");
            _lord.ReceiveHit(new HitInfo(60f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Fall(One);
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
            Assert.That(_court.Closed, Is.False);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(418f).Within(1f));
            Assert.That(_lord.Resolve.Fraction, Is.EqualTo(1f));
            Assert.That(_lord.Brain.Dueling, Is.False, "On her rounds again, or behind her door.");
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
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 8f, "No blow skips her second ward");
            One.Life.Health.Restore();
            yield return Until(() => !One.IsStunned, 2f, "On their feet");
            _lord.Resolve.Set(1f);
            _lord.Brain.ResolveLeft = _lord.Resolve.Fraction;
            _lord.SilenceBells();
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
                yield return Until(() => _court.CrownDrop.IsCollected, 6f, "Player collects Guard-lord's Crown Piece");
            }

            Put(One, At(26.5f, 433.6f));
            yield return WalkTo(Keys, One, At(24.5f, 438f));
            yield return WalkTo(Keys, One, At(24.5f, 446f)); // through her door
            Keys.Stick = new Vector2(0.17f, 1f).normalized;
            yield return Until(() => StageTravel.IsTravelling, 4f, "The party goes on, along the path between the cliffs");
            Keys.Stick = Vector2.zero;
            float leftAt = One.transform.position.z;
            yield return Until(() => StageTravel.ShowingCard, 4f, "The picture goes dark");
            Assert.That(One.transform.position.z, Is.InRange(leftAt + 1f, 486f), "They walk on by themselves, and it is dark before the end of the path.");
            yield return OnTheWay.GoOn(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Echo.Menus.SceneNames.SaltPans && !StageTravel.IsTravelling, 40f, "To the salt pans", UnityEngine.InputSystem.Keyboard.current);
            yield return For(0.3f);
            PlayerController there = Object.FindAnyObjectByType<Echo.Session.PlayerJoinManager>().Players.Single();
            Assert.That(there.transform.position.y, Is.EqualTo(6f).Within(0.6f), "On the landing.");
        }
    }
}
