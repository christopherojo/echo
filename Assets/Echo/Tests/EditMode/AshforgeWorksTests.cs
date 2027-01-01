using System.Collections.Generic;
using System.Linq;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Ashforge's works: the slag and its valves, the casting ladle, the presses, the gear's way and the hoist.</summary>
    public class AshforgeWorksTests
    {
        const float Step = 1f / 60f;
        const float Tap = 90f;
        static readonly float[] Moulds = { 20f, 170f, 225f, 320f };
        const int Right = 2;

        AshforgeConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<AshforgeConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // ---- slag ---------------------------------------------------------------------------------------------------------

        [Test]
        public void AValve_KeepsTheChannelsBesideItHard_AndAWhileLonger()
        {
            var slag = new SlagWork(new[] { new Vector2Int(0, 1), new Vector2Int(1, 2) }, 0.5f) { Hold = 1f };
            slag.Tick(Step, new[] { true, false, false });
            Assert.That(slag.IsSolid(0), Is.True);
            Assert.That(slag.IsSolid(1), Is.False, "Only what lies beside the valve.");
            Assert.That(slag.Cooled, Is.EqualTo(new[] { 0 }));

            var nobody = new[] { false, false, false };
            slag.Tick(0.4f, nobody);
            Assert.That(slag.Glow(0), Is.Zero, "Still cold.");
            slag.Tick(0.4f, nobody);
            Assert.That(slag.Glow(0), Is.GreaterThan(0.5f), "It shows that it is about to give.");
            slag.Tick(0.3f, nobody);
            Assert.That(slag.IsSolid(0), Is.False);
            Assert.That(slag.Melted, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AColumn_DropsItsFirstDrops_WellBeforeTheRestComesDown()
        {
            var column = new LavaColumn(_config, 0f) { Together = true };
            float t = 0f, climbed = -1f, spat = -1f, thrown = -1f, landed = -1f, highest = 0f;
            for (; t < 20f && landed < 0f; t += Step)
            {
                column.Tick(Step, true, false);
                climbed = column.Climbs ? t : climbed;
                spat = column.Spits ? t : spat;
                thrown = column.Throws ? t : thrown;
                landed = column.Lands ? t : landed;
                highest = Mathf.Max(highest, column.Height);
            }

            Assert.That(climbed, Is.GreaterThan(0f));
            Assert.That(spat - climbed, Is.EqualTo(_config.ColumnSwell).Within(0.05f), "It climbs first,");
            Assert.That(highest, Is.GreaterThanOrEqualTo(1f), "all the way,");
            Assert.That(landed - spat - _config.ColumnDropFlight, Is.EqualTo(_config.ColumnWarning).Within(0.1f), "and its drops lie there this long.");
            Assert.That(landed - thrown, Is.EqualTo(_config.ColumnFlight).Within(0.05f));
        }

        [Test]
        public void AColumn_RestsWithNobodyNear_AndOnceTheLakeIsTamed([Values(false, true)] bool tamed)
        {
            var column = new LavaColumn(_config, 0f);
            for (float t = 0f; t < 30f; t += Step)
            {
                column.Tick(Step, tamed, tamed);
                Assert.That(column.Phase, Is.EqualTo(LavaPhase.Rest));
            }

            Assert.That(column.Height, Is.LessThan(0.3f));
        }

        [Test]
        public void TheFieldsMain_KeepsItAllHardForGood()
        {
            var slag = new SlagWork(new[] { new Vector2Int(0, 1), new Vector2Int(1, 2) }, 0.5f) { Hold = 1f };
            slag.Seal();
            for (int i = 0; i < 600; i++)
            {
                slag.Tick(Step, new[] { false, false, false });
            }

            Assert.That(slag.IsSolid(0) && slag.IsSolid(1), Is.True);
        }

        /// <summary>A channel is at least 8.6 m long, a player runs 7 m/s and flies 4 m in a jump.</summary>
        [Test]
        public void WithoutTheQuaysWater_NoChannelStaysHardLongEnoughToCross_HoweverLongItIsHeld()
        {
            var slag = new SlagWork(new[] { new Vector2Int(0, 1) }, _config.ThawTime) { Pressed = false, Hold = _config.HoldAlone, Spit = _config.SpitTime, SpitRest = _config.SpitRest };
            float hard = 0f, longest = 0f, soft = 0f, shortest = float.PositiveInfinity;
            int spits = 0;
            for (float t = 0f; t < 12f; t += Step)
            {
                slag.Tick(Step, new[] { true, false });
                spits += slag.Cooled.Count;
                if (slag.Cooled.Count > 0 && spits > 1)
                {
                    shortest = Mathf.Min(shortest, soft);
                }

                hard = slag.IsSolid(0) ? hard + Step : 0f;
                soft = slag.IsSolid(0) ? 0f : soft + Step;
                longest = Mathf.Max(longest, hard);
            }

            Assert.That(spits, Is.GreaterThan(4), "The valve does something, again and again.");
            Assert.That(longest * 7f + 4f, Is.LessThan(8.6f));
            Assert.That(shortest, Is.GreaterThan(0.8f), "Nobody jumps from one to the next.");
        }

        [Test]
        public void SteppingOnAndOffAValve_BringsNoWaterSooner()
        {
            var slag = new SlagWork(new[] { new Vector2Int(0, 1) }, 0.5f) { Pressed = false, Spit = 0.4f, SpitRest = 1.3f };
            int hard = 0, steps = 0;
            for (float t = 0f; t < 10f; t += Step)
            {
                slag.Tick(Step, new[] { steps++ % 10 < 5, steps % 14 < 5 });
                hard += slag.IsSolid(0) ? 1 : 0;
            }

            Assert.That((float)hard / steps, Is.LessThan(0.3f));
        }

        [Test]
        public void WhenTheWaterComes_EveryChannelTurnsHardOnce_AndTheValvesHoldFromThenOn()
        {
            var slag = new SlagWork(new[] { new Vector2Int(0, 1), new Vector2Int(1, 2) }, 0.5f) { Pressed = false, Hold = 2f };
            var nobody = new[] { false, false, false };
            slag.Tick(Step, nobody);
            slag.Flush();
            slag.Tick(Step, nobody);
            Assert.That(slag.Cooled, Is.EqualTo(new[] { 0, 1 }));
            slag.Tick(2.1f, nobody);
            Assert.That(slag.Melted, Is.EqualTo(new[] { 0, 1 }));
            for (int i = 0; i < 300; i++)
            {
                slag.Tick(Step, new[] { true, false, false });
                Assert.That(slag.IsSolid(0), Is.True);
            }
        }

        // ---- the lamps on pipes and chains --------------------------------------------------------------------------------------

        [Test]
        public void ALineOfLamps_LightsFromItsSourceToItsEnd_AndGoesOnRunningThatWay()
        {
            var wave = new LampWave(12, 10f);
            wave.Tick(1f);
            Assert.That(wave.Glow(0), Is.Zero, "Dark until something drives it.");
            wave.Start();
            wave.Tick(0.5f);
            Assert.That(wave.Glow(4), Is.GreaterThan(0f));
            Assert.That(wave.Glow(8), Is.Zero, "Not there yet.");
            Assert.That(wave.HasArrived, Is.False);
            wave.Tick(0.7f);
            Assert.That(wave.HasArrived, Is.True);
            int Brightest() => System.Linq.Enumerable.Range(0, 8).OrderByDescending(wave.Glow).First();
            wave.Tick(0.05f);
            int was = Brightest();
            wave.Tick(0.1f);
            Assert.That(Mathf.Repeat(Brightest() - was, 8f), Is.EqualTo(1f), "One lamp on, away from the source.");
            Assert.That(wave.Glow(3), Is.GreaterThanOrEqualTo(LampWave.Rest));
        }

        [Test]
        public void ACall_RunsBackToTheSource_AndLeavesItDark()
        {
            var wave = new LampWave(12, 10f);
            wave.Call();
            wave.Tick(0.3f);
            Assert.That(wave.Glow(8), Is.GreaterThan(0.9f));
            Assert.That(wave.Glow(2), Is.Zero);
            wave.Tick(0.6f);
            Assert.That(wave.Glow(2), Is.GreaterThan(0.9f));
            wave.Tick(1f);
            Assert.That(wave.IsCalling, Is.False);
            Assert.That(wave.Glow(0), Is.Zero);
        }

        // ---- the ladle ------------------------------------------------------------------------------------------------------

        LadleRing Ring(bool together = true) => new LadleRing(_config, Tap, Moulds, Right) { Together = together };

        /// <summary>Until it hangs still, or something happens.</summary>
        static LadleEvent Rest(LadleRing ring, float most = 20f)
        {
            for (float t = 0f; t < most; t += Step)
            {
                LadleEvent one = ring.Tick(Step);
                if (one != LadleEvent.None)
                {
                    return one;
                }

                if (ring.Spin == 0f && !ring.IsFilling && ring.PouringInto < 0 && t > 6f)
                {
                    return LadleEvent.None;
                }
            }

            return LadleEvent.None;
        }

        /// <summary>Strikes it toward a place whenever it has nearly stopped short of it, softly when it is close, as anybody would.</summary>
        static LadleEvent DriveTo(LadleRing ring, float place, float near)
        {
            for (float t = 0f; t < 60f; t += Step)
            {
                float left = Mathf.DeltaAngle(ring.Bearing, place), off = Mathf.Abs(left);
                if (off > near && Mathf.Abs(ring.Spin) < 4f)
                {
                    ring.Strike(Mathf.Sign(left) * (off < near + 11f ? 0.02f : 1f), off > 95f);
                }

                LadleEvent one = ring.Tick(Step);
                if (one != LadleEvent.None)
                {
                    return one;
                }
            }

            return LadleEvent.None;
        }

        LadleEvent Fill(LadleRing ring) => DriveTo(ring, Tap, _config.SettleAngle);

        [Test]
        public void TwoLadlesIntoTheRightMould_AreACast([Values(false, true)] bool together)
        {
            LadleRing ring = Ring(together);
            for (int i = 1; i <= ring.Needed; i++)
            {
                Assert.That(Fill(ring), Is.EqualTo(LadleEvent.Filled));
                Assert.That(DriveTo(ring, Moulds[Right], _config.SettleAngle), Is.EqualTo(LadleEvent.Tips));
                Assert.That(ring.Strike(1f, true), Is.False, "It can't be struck away while it pours.");
                Assert.That(Rest(ring), Is.EqualTo(i < ring.Needed ? LadleEvent.Poured : LadleEvent.Cast));
            }

            Assert.That(ring.IsCast, Is.True);
        }

        [Test]
        public void TheWrongMould_SpoilsWhatIsInTheLadle()
        {
            LadleRing ring = Ring();
            Fill(ring);
            Assert.That(DriveTo(ring, Moulds[1], _config.WrongAngle), Is.EqualTo(LadleEvent.Tips));
            Assert.That(Rest(ring), Is.EqualTo(LadleEvent.Spoiled));
            Assert.That(ring.Metal, Is.Zero);
            Assert.That(ring.Poured, Is.Zero);
        }

        [Test]
        public void AFastLadle_GoesPastTheTap()
        {
            LadleRing ring = Ring();
            ring.Strike(-1f, true);
            ring.Strike(-1f, true);
            Rest(ring, 3f);
            Assert.That(ring.Metal, Is.Zero);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(ring.Bearing, Tap)), Is.GreaterThan(30f));
        }

        /// <summary>One light blow must not carry it over a place without a softer one being able to put it there.</summary>
        [Test]
        public void LightBlows_LeaveNoGapsBetweenPlaces()
        {
            float Travels(float along)
            {
                LadleRing ring = Ring();
                float from = ring.Bearing;
                ring.Strike(along, false);
                Rest(ring, 8f);
                return Mathf.Abs(Mathf.DeltaAngle(from, ring.Bearing));
            }

            Assert.That(Travels(1f) - 2f * _config.SettleAngle, Is.LessThan(Travels(0.02f)));
        }

        // ---- presses ----------------------------------------------------------------------------------------------------------

        [Test]
        public void APress_ShiversBeforeEveryBlow_AndBlowsOnceARound()
        {
            var press = new PressCycle(_config, 0f);
            int blows = 0;
            float shivered = 0f;
            for (float t = 0f; t < _config.PressPeriod * 3f; t += Step)
            {
                bool blow = press.Tick(Step);
                shivered = press.Phase == PressPhase.Shiver ? shivered + Step : press.Phase == PressPhase.Up ? 0f : shivered;
                if (blow)
                {
                    blows++;
                    Assert.That(shivered, Is.EqualTo(_config.PressShiver).Within(2.5f * Step));
                }
            }

            Assert.That(blows, Is.EqualTo(3));
        }

        [Test]
        public void PressesInARow_FallOneAfterAnother()
        {
            var one = new PressCycle(_config, 0f);
            var two = new PressCycle(_config, 0.25f);
            Assert.That(Mathf.Repeat(one.TimeToBlow - two.TimeToBlow, _config.PressPeriod), Is.EqualTo(_config.PressPeriod * 0.25f).Within(0.01f));
        }

        // ---- the gear ------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheGear_WaitsForTheParty_AndAtEachStop()
        {
            var run = new GearRun(10f, 5f, new[] { 4f });
            Assert.That(run.Tick(1f, false, _ => true), Is.Zero, "Nobody follows.");
            run.Tick(2f, true, _ => false);
            Assert.That(run.Distance, Is.EqualTo(4f));
            Assert.That(run.IsAtStop, Is.True);
            run.Tick(1f, true, _ => false);
            Assert.That(run.Distance, Is.EqualTo(4f), "The press is still down.");
            run.Tick(1f, true, _ => true);
            run.Tick(1f, true, _ => true);
            Assert.That(run.IsDone, Is.True);
            Assert.That(run.Passed, Is.EqualTo(1));
        }

        [Test]
        public void TheGear_NeverWaitsUnderAPress()
        {
            var run = new GearRun(40f, 5f, new[] { 4f, 20f }, presses: 1, under: 7f);
            run.Tick(1f, true, _ => false);
            Assert.That(run.Distance, Is.EqualTo(4f));

            // The press is up, but nobody is there: it stays, and asks again when somebody comes.
            Assert.That(run.Tick(0.2f, false, _ => true), Is.Zero);
            Assert.That(run.IsAtStop, Is.True);
            Assert.That(run.Passed, Is.Zero);
            Assert.That(run.Tick(0.2f, true, _ => false), Is.Zero, "By now it is down again.");

            // Off it goes, and they stay behind: it rolls on until it is out from under it.
            run.Tick(0.2f, true, _ => true);
            Assert.That(run.Distance, Is.EqualTo(5f).Within(0.001f));
            for (int i = 0; i < 20; i++)
            {
                run.Tick(0.2f, false, _ => true);
            }

            Assert.That(run.Distance, Is.InRange(11f, 12.01f));
            run.Tick(10f, true, _ => true);
            Assert.That(run.Distance, Is.EqualTo(20f));

            // No press at the bath: it leaves that by itself.
            run.Tick(0.2f, false, _ => true);
            Assert.That(run.IsAtStop, Is.False);
        }

        // ---- the hoist -------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheHoist_NeedsItsGear_AndEverybodyLiving()
        {
            var ride = new HoistRide(20f, 4f, 0.5f);
            ride.Tick(2, 2, 0, false, 1f);
            Assert.That(ride.Phase, Is.EqualTo(HoistPhase.Idle));
            ride.Start();
            ride.Tick(1, 2, 0, false, 1f);
            Assert.That(ride.Phase, Is.EqualTo(HoistPhase.Below), "One is missing.");
            ride.Tick(2, 2, 0, false, 0.6f);
            Assert.That(ride.Phase, Is.EqualTo(HoistPhase.Climbing));
        }

        [Test]
        public void EnemiesOnIt_Drag_AndEmptyItGoesBack()
        {
            var ride = new HoistRide(20f, 4f, 0f) { CrowdedShare = 0.25f };
            ride.Start();
            ride.Tick(1, 1, 0, false, 0.1f);
            Assert.That(ride.Tick(1, 1, 0, false, 1f), Is.EqualTo(4f).Within(0.001f));
            Assert.That(ride.Tick(1, 1, 3, false, 1f), Is.EqualTo(1f).Within(0.001f));
            for (int i = 0; i < 40 && ride.Phase != HoistPhase.Sinking; i++)
            {
                ride.Tick(0, 1, 0, false, 0.1f);
            }

            Assert.That(ride.Phase, Is.EqualTo(HoistPhase.Sinking));
            for (int i = 0; i < 100 && ride.Phase != HoistPhase.Below; i++)
            {
                ride.Tick(0, 1, 0, true, 0.1f);
            }

            Assert.That(ride.Distance, Is.Zero);
        }
    }
}
