using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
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
    /// Ashforge on its own sculpted ground, played with the players' devices: the slag and its valves, the casting of the gear and
    /// its way to the hoist, and the Kiln Pangolin's court. The guards are sent away except where a test is about them.
    /// </summary>
    public class AshforgeTests : HandsOnTests
    {
        KilnArena Arena => Object.FindAnyObjectByType<KilnArena>();
        KilnPangolin Pangolin => Object.FindAnyObjectByType<KilnPangolin>();
        SlagField Slag => Object.FindAnyObjectByType<SlagField>();
        LavaColumns Lava => Object.FindAnyObjectByType<LavaColumns>();
        static Enemy[] Foes => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None);

        static void SendAway() => SendGuardsAway();

        IEnumerator Begin(bool guards = false, bool two = false)
        {
            yield return Load(SceneNames.Ashforge);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            if (!guards)
            {
                SendAway();
            }

            yield return For(0.2f);
        }

        static Vector3 On(float x, float z, float from = 30f)
        {
            Assert.That(Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground at ({x}, {z})");
            return hit.point + Vector3.up * 0.05f;
        }

        /// <summary>From place to place on foot; the first is where they start.</summary>
        IEnumerator Walk(float from, params (float x, float y, float z)[] way)
        {
            Put(One, On(way[0].x, way[0].z, from));
            yield return For(0.2f);
            foreach ((float x, float y, float z) in way)
            {
                yield return WalkTo(Pad, One, new Vector3(x, y, z), 7f);
                Assert.That(One.transform.position.y, Is.EqualTo(y).Within(0.7f), $"The ground at ({x}, {z})");
            }
        }

        void Heal()
        {
            // Never the dead: only getting up gives them their body back.
            foreach (PlayerController player in Party.Players)
            {
                if (!player.IsDead)
                {
                    player.Life.Health.Set(player.Life.Health.Max);
                }
            }
        }

        // ---- the way -----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheWay_CanBeWalked_WhereverNothingBarsIt()
        {
            yield return Begin();
            yield return Walk(3f, (-1f, 0f, 0f), (1f, 0f, 6f), (5.4f, 0.9f, 13f), (5f, 1.9f, 21f), (1f, 3f, 29f), (0f, 3f, 36f), (9f, 3f, 43f), (14.4f, 2.5f, 45.4f), (23f, 1.4f, 45f));
            yield return Walk(2f, (-5.6f, 0f, 0.6f), (-10.6f, -1.4f, 3.6f), (-14.6f, -3.2f, 8f), (-15.6f, -3.2f, 17f), (-16.4f, -1.4f, 24f), (-12.4f, 1.2f, 30.4f), (-8f, 3f, 36f));
            yield return Walk(6f, (62f, 1.4f, 61f), (66f, 3.2f, 66.4f), (66.4f, 5.9f, 73f), (62.4f, 8.2f, 78.6f), (59f, 9f, 82f), (46f, 9f, 98f));
            yield return Walk(14f, (5f, 7.6f, 101.6f), (0f, 7.6f, 95f), (2.6f, 6.9f, 86f), (0.6f, 5.9f, 77f), (-3f, 4.7f, 68f), (-3f, 3.5f, 59f));
            yield return Walk(12f, (4f, 6.6f, 83.6f), (10.6f, 7.1f, 82.6f), (16f, 7.4f, 82f));
            yield return Walk(28f, (-38f, 22f, 88f), (-39.4f, 22f, 96f), (-40f, 22f, 100f));
        }

        /// <summary>The first thing the owner met here was a wall nobody could see, right before the hoist.</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheHoist_IsBoardedOnFoot_FromAllOverTheExchange()
        {
            yield return Begin();
            var hoist = Object.FindAnyObjectByType<Hoist>();
            foreach ((float x, float z) in new[] { (0f, 42f), (2f, 40f), (-5f, 43f), (-5f, 44.5f) })
            {
                Put(One, On(x, z, 8f));
                yield return For(0.2f);
                yield return WalkTo(Pad, One, hoist.SledAt, 6f);
                Assert.That(One.transform.position.y, Is.EqualTo(hoist.SledAt.y).Within(0.35f), $"From ({x}, {z})");
            }

            Object.FindAnyObjectByType<CastGear>().Skip();
            yield return Until(() => hoist.Ride.Phase == HoistPhase.Climbing, 4f, "It takes them up");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Nothing_IsExplainedInWords()
        {
            yield return Begin();
            Assert.That(Object.FindObjectsByType<StageNotes>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator OnTheHoist_EnemiesMindTheEdge()
        {
            yield return Begin();
            var hoist = Object.FindAnyObjectByType<Hoist>();
            Object.FindAnyObjectByType<CastGear>().Skip();
            var corner = new Vector3(3f, 0.1f, -2.4f);
            Put(One, hoist.SledAt + corner);
            var aboard = new System.Collections.Generic.Dictionary<Enemy, string>();
            for (float t = 0f; t < 16f; t += Time.deltaTime)
            {
                Heal();
                // Their blows throw the player over near its foot, and an empty sled goes back down and takes them all away.
                if (Vector3.Distance(One.transform.position, hoist.SledAt) > 4.2f)
                {
                    Put(One, hoist.SledAt + corner);
                }

                foreach (Enemy foe in hoist.Boarders)
                {
                    aboard[foe] = $"{foe.name} at {foe.transform.position - hoist.SledAt} from the sled's middle, {foe.Health.Current:F0} health, after {t:F1} s";
                }

                yield return Frame();
            }

            Assert.That(hoist.Ride.Phase, Is.EqualTo(HoistPhase.Climbing), "It never went back down.");
            Assert.That(aboard, Is.Not.Empty);
            Assert.That(aboard.Where(foe => foe.Key == null || foe.Key.IsDead).Select(foe => foe.Value), Is.Empty,
                "Nobody struck them, so none of them went over. Last seen: ");
        }

        // ---- the slag ------------------------------------------------------------------------------------------------------

        /// <summary>Somebody turns the quay's main; the water runs up to the valves.</summary>
        IEnumerator OpenTheQuay()
        {
            HandWheel main = Object.FindObjectsByType<HandWheel>(FindObjectsSortMode.None).First(wheel => wheel.name == "Quay Main");
            Put(One, On(main.transform.position.x - 1f, main.transform.position.z - 0.8f, 2f));
            yield return Until(() => main.IsDone, 6f, "The quay's main is turned");
            yield return For(0.1f);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WithoutTheQuaysWater_NobodyCrosses_AndTheLampsLeadBackToIt()
        {
            yield return Begin(two: true);
            var pipe = Object.FindObjectsByType<LampRun>(FindObjectsSortMode.None).First(run => run.name == "Water Pipe");
            Vector3 valve = Slag.Valve(0);
            Put(One, On(valve.x - 1f, valve.z - 0.6f, 4f));
            Put(Two, On(26f, 43.2f, 4f));
            yield return Until(() => Slag.Work.IsSolid(0), 2f, "The valve spits");
            Assert.That(pipe.Wave.IsCalling, Is.True);
            yield return Until(() => !Slag.Work.IsSolid(0), 2f, "It runs dry though somebody holds it");
            yield return Until(() => Slag.Work.IsSolid(0), 3f, "It spits again");
            Pad.Stick = new Vector2(35.6f - 26f, 38.6f - 43.2f).normalized;
            yield return Until(() => Slag.Falls > 0, 4f, "They run for it and fall in");
            Pad.Stick = Vector2.zero;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheQuaysMain_BringsTheWater_ForAllToSee()
        {
            yield return Begin();
            Assert.That(Slag.Work.Pressed, Is.False);
            yield return OpenTheQuay();
            Assert.That(Slag.Work.Pressed, Is.True);
            Assert.That(Enumerable.Range(0, Slag.Work.Channels).All(Slag.Work.IsSolid), Is.True, "Every channel turns hard once.");
            var pipe = Object.FindObjectsByType<LampRun>(FindObjectsSortMode.None).First(run => run.name == "Water Pipe");
            yield return Until(() => pipe.Wave.HasArrived, 6f, "The light runs along the pipe to the slag");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WhileOneStandsAtAValve_TheOtherCrosses()
        {
            yield return Begin(two: true);
            Lava.enabled = false; // this is about the channel alone
            yield return OpenTheQuay();
            Vector3 valve = Slag.Valve(0);
            Put(One, On(valve.x - 1f, valve.z - 0.6f, 4f));
            Put(Two, On(25f, 42.8f, 4f));
            yield return Until(() => Slag.Work.IsSolid(0), 2f, "The channel turns hard");
            yield return WalkTo(Pad, Two, new Vector3(35.6f, 1.4f, 38.6f), 5f);
            Assert.That(Two.transform.position.y, Is.EqualTo(1.4f).Within(0.5f));
            Assert.That(Slag.Falls, Is.Zero);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WhoeverFallsIn_IsCarriedOut_AndPaysForIt()
        {
            yield return Begin();
            Put(One, On(25f, 42.8f, 4f));
            Pad.Stick = new Vector2(0.92f, -0.39f);
            yield return Until(() => Slag.Falls > 0, 4f, "They walk into the slag");
            Pad.Stick = Vector2.zero;
            yield return For(1f);
            Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
            Assert.That(One.transform.position.y, Is.EqualTo(1.4f).Within(0.4f), "Back on firm ground.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Alone_AChannelHoldsLongEnoughToRunAcross()
        {
            yield return Begin();
            Lava.enabled = false; // this is about the channel alone
            yield return OpenTheQuay();
            Vector3 valve = Slag.Valve(0);
            Put(One, On(valve.x - 1f, valve.z - 0.6f, 4f));
            yield return Until(() => Slag.Work.IsSolid(0), 2f, "The channel turns hard");
            yield return WalkTo(Pad, One, new Vector3(27.4f, 1.4f, 42.4f), 3f);
            yield return WalkTo(Pad, One, new Vector3(35.6f, 1.4f, 38.6f), 4f);
            Assert.That(Slag.Falls, Is.Zero);
            Assert.That(One.transform.position.y, Is.EqualTo(1.4f).Within(0.5f));
        }

        /// <summary>The drops come down on the stone ahead of the rest: whoever stands there is hurt then, and not before.</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AColumn_Climbs_SpitsItsFirstDrops_AndComesDownThere()
        {
            yield return Begin();
            const int column = 3;
            Vector3 mouth = Lava.Spots.Last();
            Put(One, mouth + Vector3.up * 0.1f);
            float low = Lava.Work[column].Height;
            yield return Until(() => Lava.Work[column].Phase == LavaPhase.Spit && (Lava.Spots[Lava.AimOf(column)] - mouth).magnitude < 0.1f, 40f, "It climbs for whoever stands there");
            Assert.That(Lava.Work[column].Height, Is.GreaterThan(low + 0.5f));
            Heal();
            Put(One, mouth + Vector3.up * 0.1f);
            int before = Lava.Struck;
            yield return Until(() => Lava.Work[column].Phase == LavaPhase.Throw, 4f, "Then it throws the rest");
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f), "The drops only warn.");
            yield return Until(() => Lava.Struck > before, 2f, "That comes down on them");
            yield return For(0.1f);
            Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
        }

        // ---- the gear ------------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ASword_SendsTheLadleRound()
        {
            yield return Begin();
            var yard = Object.FindAnyObjectByType<CastingYard>();
            SendAway();
            float from = yard.Ring.Bearing;
            Put(One, On(yard.LadleAt.x, yard.LadleAt.z - 2.4f, 14f));
            yield return For(0.1f);
            Pad.Stick = Vector2.up * 0.3f;
            yield return For(0.1f);
            Pad.Stick = Vector2.zero;
            Pad.Held = Act.Light;
            yield return For(0.1f);
            Pad.Held = Act.None;
            yield return For(1.5f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(from, yard.Ring.Bearing)), Is.GreaterThan(5f));
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheCastGear_RollsUnderThePresses_ThroughTheBath_AndStartsTheHoist()
        {
            yield return Begin(two: true);
            var yard = Object.FindAnyObjectByType<CastingYard>();
            var gear = Object.FindAnyObjectByType<CastGear>();
            var hoist = Object.FindAnyObjectByType<Hoist>();
            Assert.That(hoist.Ride.Phase, Is.EqualTo(HoistPhase.Idle));
            Put(One, On(54f, 92f, 14f));
            Put(Two, On(55f, 91f, 14f));
            for (float t = 0f; t < 90f && !yard.Ring.IsCast; t += Time.deltaTime)
            {
                Heal();
                SendAway();
                LadleRing ring = yard.Ring;
                float left = Mathf.DeltaAngle(ring.Bearing, ring.Metal < 1f ? 90f : ring.RightBearing), off = Mathf.Abs(left);
                if (Mathf.Abs(ring.Spin) < 4f && off > 15f && ring.PouringInto < 0)
                {
                    ring.Strike(Mathf.Sign(left) * (off < 26f ? 0.02f : 1f), off > 95f);
                }

                yield return Frame();
            }

            Assert.That(yard.Ring.IsCast, Is.True);
            float next = 0f;
            for (float t = 0f; t < 90f && !gear.IsSeated; t += Time.deltaTime)
            {
                Heal();
                SendAway();
                if ((next -= Time.deltaTime) <= 0f && Physics.Raycast(gear.Position + new Vector3(gear.Position.z > 100f ? 4f : 0f, 3f, gear.Position.z > 100f ? -3f : 3f), Vector3.down, out RaycastHit under, 9f, ~0, QueryTriggerInteraction.Ignore))
                {
                    next = 0.3f;
                    Put(One, under.point + Vector3.up * 0.05f);
                    Put(Two, under.point + Vector3.up * 0.05f + Vector3.right * 0.8f);
                }

                yield return Frame();
            }

            Assert.That(gear.IsSeated, Is.True, $"At {gear.Position}");
            Assert.That(gear.BarsOpen, Is.True);

            // This test sets them down behind the gear without looking: one may lie under a press, and comes back at the start.
            yield return Until(() => !One.IsDead && !Two.IsDead, 12f, "Both are up");
            yield return For(0.2f);
            Put(One, hoist.SledAt + new Vector3(-1f, 0.1f, 0f));
            Put(Two, hoist.SledAt + new Vector3(1f, 0.1f, 0.4f));
            int boarded = 0;
            for (float t = 0f; t < 70f && hoist.Ride.Phase != HoistPhase.Above; t += Time.deltaTime)
            {
                Heal();
                boarded = Mathf.Max(boarded, hoist.Boarders.Count);
                yield return Frame();
            }

            Assert.That(hoist.Ride.Phase, Is.EqualTo(HoistPhase.Above));
            Assert.That(boarded, Is.GreaterThan(0), "Somebody jumps on, on the way.");
            Assert.That(boarded, Is.LessThanOrEqualTo(4), "Never more than there is room for.");
            SendAway();
            yield return For(0.6f);

            // A blow may have thrown them over the edge just as it came to the top.
            yield return Until(() => One.IsDead || One.IsGrounded, 6f, "They stand or lie");
            Assert.That(One.transform.position.y, Is.EqualTo(22f).Within(0.3f), State(One));
            if (One.IsDead)
            {
                // Over the edge on the way, and lying on the sled: the other one helps.
                Put(Two, One.transform.position + new Vector3(0.9f, 0.1f, 0f));
                yield return Until(() => !One.IsDead, 6f, "Helped up");
            }

            yield return WalkTo(Keys, One, new Vector3(-38f, 22f, 90f), 5f); // the other one may have fallen off on the way
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhoeverFallsOffTheHoist_LiesOnIt_AndGoesUpWithIt()
        {
            yield return Begin(two: true);
            var hoist = Object.FindAnyObjectByType<Hoist>();
            hoist.StandReady();
            Put(One, hoist.SledAt + new Vector3(-1f, 0.1f, 0f));
            Put(Two, hoist.SledAt + new Vector3(1f, 0.1f, 0.4f));
            void Safe()
            {
                SendAway();
                Two.Life.Health.Restore();
            }

            for (float t = 0f; t < 40f && hoist.Ride.Share < 0.6f; t += Time.deltaTime)
            {
                Safe();
                One.Life.Health.Restore();
                yield return Frame();
            }

            Assert.That(hoist.Ride.Share, Is.GreaterThanOrEqualTo(0.6f), "It climbs.");
            Put(One, hoist.SledAt + new Vector3(7f, -4f, 0f));
            for (float t = 0f; t < 2f && !One.IsDead; t += Time.deltaTime)
            {
                Safe();
                yield return Frame();
            }

            Assert.That(One.IsDead, Is.True, "Over the edge.");
            float share = hoist.Ride.Share;
            for (float t = 0f; t < 20f && One.IsDead && hoist.Ride.Share < Mathf.Min(1f, share + 0.15f); t += Time.deltaTime)
            {
                Safe();
                yield return Frame();
            }

            Vector3 off = One.transform.position - hoist.SledAt;
            Assert.That(One.LiesAtCheckpoint, Is.False);
            Assert.That(Mathf.Abs(off.y), Is.LessThan(0.6f), "The floor takes along whoever lies on it.");
            Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(1f));
        }

        // ---- the pangolin ---------------------------------------------------------------------------------------------------

        IEnumerator BeginFight(bool two = false)
        {
            yield return Begin(two: two);
            Put(One, On(-40f, 99.6f));
            if (two)
            {
                Put(Two, On(-38f, 91f));
            }

            yield return For(0.2f);
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting));
            Pad.Stick = two ? Vector2.zero : Vector2.up;
            Keys.Stick = Vector2.up;
            yield return Until(() => Arena.State == CourtState.Fighting, 4f, "Someone walks into the court");
            Pad.Stick = Keys.Stick = Vector2.zero;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ThePangolin_WakesWhenSomeoneWalksIn_AndBringsTheOtherAlong()
        {
            yield return BeginFight(two: true);
            yield return For(0.4f);
            Assert.That(Arena.Closed, Is.True);
            Assert.That(Two.transform.position.z, Is.GreaterThan(97.3f), "Nobody is left outside.");
            Assert.That(Pangolin.Health.Max, Is.EqualTo(Pangolin.Config.MaxHealth + Pangolin.Config.PartnerHealth));
            Assert.That(Pangolin.Brain.Phase, Is.EqualTo(PangolinPhase.Rise));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheBall_IsParriedAside_UntilTheLastRollBurstsIt()
        {
            yield return BeginFight();
            PangolinBrain brain = Pangolin.Brain;
            float rest = 0f;
            for (float t = 0f; t < 90f && brain.Cracks == 0; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                Pad.Stick = Vector2.zero;
                float blow = brain.Phase == PangolinPhase.Roll ? brain.TimeToBlow(One.transform.position) : -1f;
                if (blow > 0f && blow < 0.6f)
                {
                    // Sent aside, it comes from another side each time: whoever parries has to turn to it.
                    Vector3 off = Pangolin.transform.position - One.transform.position;
                    Pad.Stick = new Vector2(off.x, off.z).normalized * 0.2f;
                }

                if (blow > 0f && blow < 0.1f && rest <= 0f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.5f;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Assert.That(brain.Cracks, Is.EqualTo(1), $"{One.ParriesLanded} parries, {brain.Returns} returns");
            Assert.That(brain.IsOpen, Is.True);
            Assert.That(One.ParriesLanded, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AHeavyBlow_SendsTheBallBack_AndALightOneRings()
        {
            yield return BeginFight();
            PangolinBrain brain = Pangolin.Brain;
            yield return Until(() =>
            {
                Heal();
                return brain.Phase == PangolinPhase.Roll && brain.Speed > 5f;
            }, 20f, "It rolls");
            float before = Pangolin.Health.Current;
            Pangolin.ReceiveHit(new HitInfo(30f, AttackKind.Light, 2, Vector3.forward, 0f, true));
            Pangolin.ReceiveHit(new HitInfo(40f, AttackKind.AerialHeavy, -1, Vector3.forward, 0f));
            Assert.That(brain.Returns, Is.Zero);
            Pangolin.ReceiveHit(new HitInfo(30f, AttackKind.Heavy, -1, Vector3.forward, 0f));
            Assert.That(brain.Returns, Is.EqualTo(1));
            Assert.That(brain.Forward.y, Is.GreaterThan(0.9f), "The way the blow went.");
            Assert.That(Pangolin.Health.Current, Is.EqualTo(before), "None of them hurts it.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator BladesInTheFloor_BreakUnderASword()
        {
            yield return BeginFight();
            PangolinBrain brain = Pangolin.Brain;
            PangolinBlade Standing() => Object.FindObjectsByType<PangolinBlade>(FindObjectsSortMode.None).FirstOrDefault(blade => blade.GetComponent<Collider>().enabled);
            yield return Until(() =>
            {
                Heal();
                return Standing() != null;
            }, 60f, "It throws its blades");
            for (float t = 0f; t < 40f && brain.Blades.Broken == 0; t += Time.deltaTime)
            {
                Heal();
                Pad.Stick = Vector2.zero;
                Pad.Held = Act.None;
                PangolinBlade blade = Standing();
                if (blade != null)
                {
                    Vector3 off = blade.transform.position - One.transform.position;
                    var way = new Vector2(off.x, off.z);
                    Pad.Stick = way.normalized * (way.magnitude > 1.5f ? 1f : 0.3f);
                    Pad.Held = way.magnitude < 1.7f && Mathf.Repeat(t, 0.4f) < 0.1f ? Act.Light : Act.None;
                }

                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            Assert.That(brain.Blades.Broken, Is.GreaterThan(0));
            Assert.That(brain.Coat, Is.GreaterThan(Pangolin.Config.CoatShare));
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator Beaten_ItFolds_TheFireGoesOut_AndTheWayOnOpens()
        {
            yield return BeginFight();
            PangolinBrain brain = Pangolin.Brain;
            bool poured = false;
            float rest = 0f;
            for (float t = 0f; t < 240f && !Pangolin.IsFolded; t += Time.deltaTime)
            {
                Heal();
                poured |= Pangolin.IsPouring;
                bool may = brain.IsOpen && (poured || Pangolin.Health.Fraction > 0.5f);
                if (may && (rest -= Time.deltaTime) <= 0f)
                {
                    Pangolin.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, Vector3.forward, 0f));
                    rest = 0.3f;
                }

                yield return Frame();
            }

            Assert.That(Pangolin.IsFolded, Is.True, $"{Pangolin.Health.Fraction:P0} left");
            Assert.That(poured, Is.True, "The furnace poured.");
            Assert.That(Pangolin.IsPouring, Is.False);
            yield return For(1f);
            Assert.That(Object.FindObjectsByType<MoltenPool>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Arena.WayOnOpen, Is.False, "Way on stays shut until Crown Piece is collected.");
            BossCrownDrop kilnDrop = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(kilnDrop, Is.Not.Null);
            Assert.That(kilnDrop.IsRevealed, Is.False, "First it falls over.");
            BossShatter body = Object.FindAnyObjectByType<BossShatter>();
            yield return Until(() => body.IsGone, 4f, "It bursts");

            // N312: one can stand where its hips lay. The crown's piece comes only later.
            Vector2 lay = brain.Position - brain.Forward * 0.8f;
            Put(One, new Vector3(lay.x, Pangolin.Floor + 0.05f, lay.y));
            yield return For(0.25f);
            Assert.That((new Vector2(One.transform.position.x, One.transform.position.z) - lay).magnitude, Is.LessThan(0.15f), "Something of it is still in the way.");
            Vector2 away = lay + (lay.x > Pangolin.Middle.x ? Vector2.left : Vector2.right) * 7f;
            Put(One, new Vector3(away.x, Pangolin.Floor + 0.05f, away.y));
            yield return Until(() => kilnDrop.IsRevealed, 5f, "The crown's piece shows");
            Assert.That(Pangolin.GetComponentsInChildren<SkinnedMeshRenderer>().Any(part => part.enabled), Is.False, "It has burst; nothing of it hides the piece.");
            Put(One, kilnDrop.transform.position + Vector3.up * 0.1f);
            yield return Until(() => Arena.WayOnOpen, 6f, "The way on opens");
            Assert.That(Arena.Closed, Is.False);
            yield return Walk(30f, (-42f, 22f, 127f), (-42f, 22f, 131f), (-43.6f, 22.6f, 134.6f), (-42f, 23.6f, 140f), (-42f, 23.6f, 144f));
            Assert.That(Object.FindAnyObjectByType<StageExit>().NextScene, Is.EqualTo(SceneNames.Fenlight), "The arch leads on.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWipe_PutsItBackToSleep_WithEveryBlade()
        {
            yield return BeginFight();
            PangolinBrain brain = Pangolin.Brain;
            yield return Until(() =>
            {
                Heal();
                return brain.Blades.Out > 0;
            }, 60f, "Its blades are out");
            brain.BreakBlade(0);
            Pangolin.Health.Damage(100f);
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Arena.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Pangolin.Health.Fraction, Is.EqualTo(1f));
            Assert.That(brain.Phase, Is.EqualTo(PangolinPhase.Asleep));
            Assert.That(brain.Missing, Is.Zero);
            Assert.That(One.transform.position.z, Is.LessThan(98f), "Back at the landing.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AgainstTwo_CinderfinsClimbOutOfTheMetal()
        {
            yield return BeginFight(two: true);
            yield return Until(() => Pangolin.Brain.Phase == PangolinPhase.Stalk, 8f, "It is up");
            Pangolin.Health.Damage(Pangolin.Health.Max * 0.4f);
            Pangolin.Brain.HealthLeft = Pangolin.Health.Fraction;
            yield return Until(() =>
            {
                Heal();
                return Arena.Herd.Count > 0;
            }, 10f, "They come with the metal");
            Assert.That(Pangolin.IsPouring, Is.True);
            Assert.That(Arena.Herd.Count, Is.EqualTo(2));
            Pangolin.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, Vector3.forward, 0f));
            Pangolin.Health.Damage(Pangolin.Health.Current - 1f);
            yield return Until(() =>
            {
                Heal();
                if (Pangolin.Brain.IsOpen)
                {
                    Pangolin.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, Vector3.forward, 0f));
                }

                return Pangolin.IsFolded;
            }, 60f, "The last blow");
            yield return For(0.3f);
            Assert.That(Foes.Where(foe => !foe.IsDead), Is.Empty);
        }

        // ---- its foes -------------------------------------------------------------------------------------------------------

        Enemy Spawn(string name, Vector3 at)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab");
            Enemy foe = Object.Instantiate(prefab, at, Quaternion.Euler(0f, 180f, 0f)).GetComponent<Enemy>();
            foe.Initialize(Party.Players.ToList(), true);
            return foe;
#else
            return null;
#endif
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AParryOfTheHook_YanksItsThrowerAcross()
        {
            yield return Begin();
            Put(One, On(0f, 40f, 8f));
            yield return For(0.3f);
            Enemy hookhand = Spawn("Hookhand", On(0f, 46f, 8f));
            float rest = 0f;
            for (float t = 0f; t < 40f && One.ParriesLanded == 0; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                if (hookhand.IsHookOut && rest <= 0f && (hookhand.HookPosition - One.transform.position).magnitude < 3.4f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.6f;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Assert.That(One.ParriesLanded, Is.EqualTo(1));
            yield return For(0.5f);
            Assert.That((hookhand.transform.position - One.transform.position).magnitude, Is.LessThan(2.6f), "It lies at their feet.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheHook_DragsWhoeverItCatches()
        {
            yield return Begin();
            Put(One, On(0f, 40f, 8f));
            yield return For(0.3f);
            Enemy hookhand = Spawn("Hookhand", On(0f, 46f, 8f));
            float before = One.Life.Health.Current;
            yield return Until(() => One.Life.Health.Current < before, 12f, "The hook catches them");
            yield return For(0.7f);
            Assert.That((hookhand.transform.position - One.transform.position).magnitude, Is.LessThan(2.6f), "They are pulled to it.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ASlagtoad_LobsAtBothPlayers_AndItsMetalBurnsOnTheFloor()
        {
            yield return Begin(two: true);
            // Keep Exchange's arrival-triggered GuardPost (e.g. Cinderfins) from dropping wake pools during this isolated Slagtoad test.
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            Put(One, On(-3f, 40f, 8f));
            Put(Two, On(3f, 40f, 8f));
            yield return For(0.3f);
            SendAway();
            Spawn("Slagtoad", On(0f, 46f, 8f));
            yield return Until(() => Object.FindObjectsByType<MoltenPool>(FindObjectsSortMode.None).Count(p => p.Radius >= 1.2f) == 2, 12f, "A pool for each");
            Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
            Assert.That(Two.Life.Health.Fraction, Is.LessThan(1f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ACinderfin_RunsAgain_AndLeavesFireBehind()
        {
            yield return Begin();
            Put(One, On(0f, 40f, 8f));
            yield return For(0.3f);
            Enemy cinderfin = Spawn("Cinderfin", On(0f, 45f, 8f));
            int most = 0;
            for (float t = 0f; t < 12f && most < 4; t += Time.deltaTime)
            {
                Heal();
                // Step out of its way whenever it runs.
                Vector3 off = One.transform.position - cinderfin.transform.position;
                Pad.Stick = off.magnitude < 5f ? new Vector2(cinderfin.transform.forward.z, -cinderfin.transform.forward.x) : Vector2.zero;
                most = Mathf.Max(most, Object.FindObjectsByType<MoltenPool>(FindObjectsSortMode.None).Length);
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Assert.That(most, Is.GreaterThanOrEqualTo(4));
        }
    }
}
