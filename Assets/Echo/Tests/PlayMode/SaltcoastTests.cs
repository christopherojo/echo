using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Echoes;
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
    /// the dry tide and the Guard-lord's duel, alone and together.
    /// </summary>
    public class SaltcoastTests : HandsOnTests
    {
        const float Floor = 0.75f;
        const int West = 0;
        const int East = 1;

        CustomsMachine _machine;
        CustomsYard _yard;
        DryTide _tide;
        GuardLord _lord;
        GuardLordCourt _court;
        StrikeBell[] _bells;

        static Vector3 At(float x, float z) => new Vector3(x, Floor, z);

        static readonly Vector3 InFrontOfHer = At(12f, 390.8f);
        static readonly Vector3[] BesideBell = { At(9.3f, 396.8f), At(14.7f, 396.8f) };

        IEnumerator Load()
        {
            yield return Load(SceneNames.WarFront);
            _machine = Object.FindAnyObjectByType<CustomsMachine>();
            _yard = Object.FindAnyObjectByType<CustomsYard>();
            _tide = Object.FindAnyObjectByType<DryTide>();
            _lord = Object.FindAnyObjectByType<GuardLord>();
            _court = Object.FindAnyObjectByType<GuardLordCourt>();
            _bells = Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).Where(bell => bell.transform.position.z > 380f).OrderBy(bell => bell.transform.position.x).ToArray();
            yield return For(0.2f);
        }

        /// <summary>Turns a player toward a place without going there.</summary>
        IEnumerator Face(TestControls hands, PlayerController player, Vector3 place)
        {
            Vector3 way = place - player.transform.position;
            hands.Stick = new Vector2(way.x, way.z).normalized * (ReferenceEquals(hands, Pad) ? 0.25f : 1f);
            yield return For(0.08f);
            hands.Stick = Vector2.zero;
            yield return Frame();
        }

        IEnumerator Strike(TestControls hands, PlayerController player, int bell)
        {
            int before = _bells[bell].Strikes;
            hands.Stick = bell == West ? Vector2.left : Vector2.right;
            yield return Do(hands, Act.Light, () => player.IsAttacking, "A cut");
            hands.Stick = Vector2.zero;
            yield return Until(() => _bells[bell].Strikes == before + 1, 0.6f, $"Strikes court bell {bell}");
        }

        IEnumerator Fall(PlayerController player)
        {
            player.ReceiveHit(new IncomingHit(1000f, Vector3.back, 0f));
            yield return For(0.1f);
            Assert.That(player.IsDead, Is.True);
        }

        // ---- The customs machine ----------------------------------------------------------------------------------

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
            yield return WalkTo(Keys, One, At(12f, 363.4f));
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
            yield return WalkTo(Keys, One, At(12f, 363f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Bashing, 3f, "It draws back");
            yield return For(0.25f); // a person needs a moment
            yield return WalkTo(Keys, One, At(14.3f, 364.2f));
            yield return WalkTo(Keys, One, At(14.2f, 367.2f));
            yield return WalkTo(Keys, One, At(12.3f, 367.6f));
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
                // As it goes back behind its shield after a shove: that leaves time for one blow.
                yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding && _machine.Brain.PhaseTime < 0.1f && !One.IsAttacking && !One.IsStunned, 6f, "Ready");
                Put(One, At(12f, 363.4f));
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
            Put(One, At(12f, 363.6f));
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
            yield return WalkTo(Keys, One, At(12f, 363.3f));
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
        public IEnumerator Machine_Together_OneHoldsItsEye_TheOtherRingsTheBell_AndTheGateOpensForGood()
        {
            yield return Load();
            yield return Join();
            Put(One, At(11f, 360.6f));
            Put(Two, At(13f, 360.6f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            yield return WalkTo(Keys, One, At(12f, 362.4f));
            yield return WalkTo(Pad, Two, At(14.6f, 364.6f));
            yield return WalkTo(Pad, Two, At(14.2f, 368f));
            yield return WalkTo(Pad, Two, At(12f, 367.7f));
            Assert.That(Vector2.Angle(_machine.Brain.Facing, Vector2.down), Is.LessThan(30f), "Still facing player 1.");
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
            yield return WalkTo(Pad, Two, At(12f, 373.5f));
            yield return WalkTo(Keys, One, At(14.6f, 364.6f));
            yield return WalkTo(Keys, One, At(12.5f, 369.6f));
            yield return WalkTo(Keys, One, At(12.5f, 373.5f));
        }

        [UnityTest]
        public IEnumerator Machine_AWipe_PutsItBackToSleepWhole_AndThePartyInThePassage()
        {
            yield return Load();
            Put(One, At(12f, 358f));
            yield return For(0.2f);
            yield return WalkTo(Keys, One, At(12f, 361f));
            yield return Until(() => _machine.Brain.Phase == MachinePhase.Guarding, 3f, "Awake");
            _machine.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, Vector3.back, 0f));
            Assert.That(_machine.Health.Fraction, Is.LessThan(1f));
            yield return Fall(One);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(358.2f).Within(1f));
            Assert.That(_yard.Wipes, Is.EqualTo(1));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Asleep));
            Assert.That(_machine.Health.Fraction, Is.EqualTo(1f));
            Assert.That(_yard.Gate.IsOpen, Is.False);
            yield return WalkTo(Keys, One, At(12f, 361f));
            Assert.That(_machine.Brain.Phase, Is.EqualTo(MachinePhase.Waking), "And it can be tried again.");
        }

        // ---- The dry tide -----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tide_TheFirstWaveIsHarmless_TheSecondCarriesOnlyWhoItCatches_BackToTheirOwnLedge()
        {
            yield return Load();
            yield return Join();
            Put(One, At(12f, 373.5f));
            Put(Two, At(12f, 385.5f));
            yield return Until(() => _tide.Cycle.Phase == TidePhase.Rising, 1f, "It starts when they come");
            Put(One, At(12f, 379.5f));
            Put(Two, At(12f, 385.5f));
            float health = One.Life.Health.Current;
            yield return Until(() => _tide.Cycle.Sweeps == 1, 4f, "The first wave passes");
            Assert.That(_tide.Caught, Is.Zero);
            Assert.That(One.transform.position.z, Is.EqualTo(379.5f).Within(0.3f));

            Vector3 partner = Two.transform.position;
            yield return Until(() => _tide.Caught == 1, 6f, "The second one catches them");
            yield return Frame();
            Assert.That(One.transform.position.z, Is.EqualTo(373.9f).Within(0.3f), "The south ledge, where they came from.");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health - 10f).Within(0.1f));
            Assert.That(Vector3.Distance(Two.transform.position, partner), Is.LessThan(0.1f), "Their partner stays.");

            // From the north ledge they go back north.
            Put(Two, At(12f, 380f));
            yield return Until(() => _tide.Caught == 2, 8f, "Player 2, from the north");
            yield return Frame();
            Assert.That(Two.transform.position.z, Is.EqualTo(385.1f).Within(0.3f));
        }

        [UnityTest]
        public IEnumerator Tide_ARunInTheDryTime_OrAJumpOverTheCrest_GetsAcross()
        {
            yield return Load();
            Put(One, At(12f, 374f));
            yield return Until(() => _tide.Cycle.Sweeps == 1, 5f, "The first wave passes");
            yield return Until(() => _tide.Cycle.Sweeps == 2, 7f, "And one more");
            yield return WalkTo(Keys, One, At(12f, 385.6f));
            Assert.That(_tide.Caught, Is.Zero, "Straight across behind it.");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(4), "The refuge.");

            Put(One, At(12f, 379.5f));
            yield return Until(() => _tide.Cycle.Phase == TidePhase.Sweeping && _tide.Cycle.CrestX > 10.6f, 7f, "The next one comes");
            yield return Do(Keys, Act.Jump, () => One.transform.position.y > Floor + 1.4f, "Jumps");
            yield return Until(() => _tide.Cycle.Phase == TidePhase.Falling, 3f, "It passes under them");
            Assert.That(_tide.Caught, Is.Zero, "Over the crest.");
        }

        [UnityTest]
        public IEnumerator Tide_NeverKills()
        {
            yield return Load();
            Put(One, At(12f, 374f));
            yield return Until(() => _tide.Cycle.Sweeps == 1, 5f, "The first wave passes");
            One.Life.TakeFallDamage(One.Life.Health.Current - 3f);
            Put(One, At(12f, 379.5f));
            yield return Until(() => _tide.Caught == 1, 7f, "Caught");
            yield return For(0.3f);
            Assert.That(One.IsDead, Is.False);
            Assert.That(One.Life.Health.Current, Is.EqualTo(1f).Within(0.01f));
        }

        // ---- The Guard-lord ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Duel_WalkingInStartsIt_ShutsTheWayBack_AndBringsThePartnerIn()
        {
            yield return Load();
            yield return Join();
            Put(One, At(12f, 386f));
            Put(Two, At(10f, 385f));
            yield return For(0.5f);
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
            yield return WalkTo(Keys, One, At(12f, 389.8f));
            Assert.That(_court.State, Is.EqualTo(CourtState.Fighting));
            Assert.That(_court.Closed, Is.True);
            Assert.That(_court.Words, Does.StartWith("Clear the quay"));
            Assert.That(Two.transform.position.z, Is.GreaterThan(388f), "Not shut out.");
            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.GreaterThan(0.7f));
            foreach (PlayerController player in Party.Players)
            {
                Vector3 view = Camera.main.WorldToViewportPoint(player.transform.position + Vector3.up);
                Assert.That(view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f, Is.True, $"On screen: {view}");
            }
        }

        [UnityTest]
        public IEnumerator Duel_AParriedThrust_LeavesHerOpen_AndAStepAsideMissesIt()
        {
            yield return Load();
            Put(One, At(12f, 389.8f));
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            Put(One, InFrontOfHer);
            yield return Until(() => _lord.Brain.Phase == LordPhase.Thrust, 4f, "She raises the hook");
            yield return Face(Keys, One, _lord.transform.position);
            yield return Until(() => _lord.Brain.TimeToThrust < 0.1f, 1f, "About to land");
            float health = One.Life.Health.Current;
            Keys.Held = Act.Parry;
            yield return Until(() => _lord.HitsDealt == 1, 0.5f, "It lands");
            Keys.Held = Act.None;
            Assert.That(One.Life.Health.Current, Is.EqualTo(health));
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));

            float resolve = _lord.Resolve.Current;
            yield return Until(() => !One.IsAttacking, 1f, "Free");
            yield return WalkTo(Keys, One, At(12f, 391.9f));
            yield return Face(Keys, One, _lord.transform.position);
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut");
            yield return For(0.4f);
            Assert.That(_lord.Resolve.Current, Is.LessThan(resolve));

            for (int tries = 0; tries < 4 && _lord.Brain.Thrusts < 2; tries++)
            {
                Put(One, InFrontOfHer);
                LordPhase was = _lord.Brain.Phase;
                yield return Until(() => _lord.Brain.Phase == LordPhase.Guard, 5f, $"Guards again after {was}");
                yield return Until(() => _lord.Brain.Phase != LordPhase.Guard, 4f, "Her next attack");
            }

            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Thrust));
            int dealt = _lord.HitsDealt;
            yield return For(0.45f);
            yield return WalkTo(Keys, One, One.transform.position + Vector3.right * 1.6f);
            yield return Until(() => _lord.Brain.Phase == LordPhase.Guard, 3f, "It is over");
            Assert.That(_lord.HitsDealt, Is.EqualTo(dealt), "Stepped aside.");
        }

        [UnityTest]
        public IEnumerator Duel_TheSweepPassesUnderAJump_AndHitsWhoeverStands()
        {
            yield return Load();
            Put(One, At(12f, 389.8f));
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            Put(One, At(12f, 392.1f));
            yield return Until(() => _lord.Brain.Phase == LordPhase.Sweep, 6f, "The hook goes down");
            float health = One.Life.Health.Current;
            yield return Until(() => _lord.Brain.PhaseTime > _lord.Config.SweepFrom - 0.12f, 1f, "It starts round");
            yield return Do(Keys, Act.Jump, () => One.transform.position.y > Floor + 1.4f, "Jumps");
            yield return Until(() => _lord.Brain.Phase == LordPhase.Guard, 2f, "It is over");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health), "It passed under them.");

            One.Life.Health.Restore();
            for (int tries = 0; tries < 4 && _lord.Brain.Sweeps < 2; tries++)
            {
                Put(One, At(12f, 392.1f));
                yield return Until(() => _lord.Brain.Phase == LordPhase.Guard, 5f, "Guards again");
                yield return Until(() => _lord.Brain.Phase != LordPhase.Guard, 4f, "Her next attack");
                One.Life.Health.Restore();
            }

            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Sweep));
            yield return Until(() => _lord.Brain.PhaseTime > _lord.Config.SweepFrom + _lord.Config.SweepLength, 2f, "It has gone round");
            Assert.That(One.Life.Health.Current, Is.LessThan(100f));
        }

        IEnumerator ToTheWard()
        {
            Put(One, At(12f, 389.8f));
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            Put(One, BesideBell[West]);
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current * 0.55f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 5f, "The ward goes up");
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(50f, AttackKind.Heavy, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.EqualTo(resolve), "No blow lands.");
        }

        [UnityTest]
        public IEnumerator Duel_Together_BothBellsBreakTheWard()
        {
            yield return Load();
            yield return Join();
            yield return ToTheWard();
            Put(Two, BesideBell[East]);
            yield return For(0.3f);
            Assert.That(_court.Words, Does.Contain("both bells"));
            yield return Strike(Keys, One, West);
            Assert.That(_lord.IsWarded, Is.True, "One is not enough.");
            yield return For(0.15f);
            yield return Strike(Pad, Two, East);
            Assert.That(_lord.IsWarded, Is.False);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.EqualTo(resolve - 10f));
        }

        [UnityTest]
        public IEnumerator Duel_Alone_AnEchoRingsTheOtherBell()
        {
            yield return Load();
            yield return ToTheWard();
            yield return For(0.3f);
            yield return Do(Keys, Act.Echo, () => Echoes(One).Phase == EchoPhase.Armed, "Ready to record");
            yield return Strike(Keys, One, West);
            yield return Until(() => !One.IsAttacking, 1f, "The cut ends");
            yield return WalkTo(Keys, One, BesideBell[East]);
            yield return Until(() => _bells[West].Strikes == 2, 4f, "The echo rings it again");
            yield return For(0.2f);
            Assert.That(_lord.IsWarded, Is.True, "In time.");
            yield return Strike(Keys, One, East);
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Open));
        }

        [UnityTest]
        public IEnumerator Duel_TheWardEndsByItself()
        {
            yield return Load();
            yield return ToTheWard();
            yield return Until(() => !_lord.IsWarded, _lord.Config.WardTime + 0.5f, "Nobody has to know about the bells");
            Assert.That(_lord.Brain.Phase, Is.EqualTo(LordPhase.Guard));
            float resolve = _lord.Resolve.Current;
            _lord.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(_lord.Resolve.Current, Is.LessThan(resolve));
        }

        [UnityTest]
        public IEnumerator Duel_AWipe_StartsHerOver_AndThePartyInTheRefuge()
        {
            yield return Load();
            Put(One, At(12f, 385.6f));
            yield return For(0.3f);
            yield return WalkTo(Keys, One, At(12f, 389.8f));
            _lord.ReceiveHit(new HitInfo(60f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Fall(One);
            Assert.That(_court.State, Is.EqualTo(CourtState.Waiting));
            Assert.That(_court.Closed, Is.False);
            yield return Until(() => !One.IsDead, 8f, "Back on their feet");
            Assert.That(One.transform.position.z, Is.EqualTo(385.6f).Within(1f));
            Assert.That(_lord.Resolve.Fraction, Is.EqualTo(1f));
            Assert.That(_court.Wipes, Is.EqualTo(1));
            yield return WalkTo(Keys, One, At(12f, 389.8f));
            Assert.That(_court.State, Is.EqualTo(CourtState.Fighting), "And it can be tried again.");
        }

        [UnityTest]
        public IEnumerator Duel_WithoutResolve_SheIsDisarmed_AndTheWayOnIsOpen()
        {
            yield return Load();
            Assert.That(Object.FindAnyObjectByType<StageExit>(), Is.Null);
            Put(One, At(12f, 389.8f));
            yield return Until(() => _court.State == CourtState.Fighting, 1f, "It begins");
            _lord.ReceiveHit(new HitInfo(_lord.Resolve.Current - 1f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return Until(() => _lord.IsWarded, 5f, "The ward goes up");
            Assert.That(_lord.RingBells(), Is.True);
            Put(One, At(12f, 391.9f));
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
            yield return WalkTo(Keys, One, At(14f, 394f));
            yield return WalkTo(Keys, One, At(12.5f, 397.4f));
            Assert.That(Object.FindAnyObjectByType<StageExit>().Message, Does.Contain("end of the build"));
        }
    }
}
