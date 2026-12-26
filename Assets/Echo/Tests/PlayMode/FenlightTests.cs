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
    /// Fenlight on its own sculpted ground, played with the players' devices: the one flame and what puts it out, the beacons and what
    /// they open, the sluice and the floats, and the Lantern Heron's court. The guards are sent away except where a test is about them.
    /// </summary>
    public class FenlightTests : HandsOnTests
    {
        const float Deck = 1f, Bed = -2.2f;

        HeronArena Arena => Object.FindAnyObjectByType<HeronArena>();
        LanternHeron Heron => Object.FindAnyObjectByType<LanternHeron>();
        Flame Light => Object.FindAnyObjectByType<Flame>();
        Lagoon Lagoon => Object.FindAnyObjectByType<Lagoon>();
        LanternTown Town => Object.FindAnyObjectByType<LanternTown>();
        static Enemy[] Foes => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None);

        /// <param name="but">These may stay.</param>
        static void SendAway(params Enemy[] but) => SendGuardsAway(but);

        IEnumerator Begin(bool guards = false, bool two = false)
        {
            yield return Load(SceneNames.Fenlight);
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

        static Vector3 On(float x, float z, float from = 6f)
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
            foreach (PlayerController player in Party.Players)
            {
                player.Life.Health.Set(player.Life.Health.Max);
            }
        }

        static Vector3 Spot(string name) => GameObject.Find(name).transform.position;

        /// <summary>From the fire where the stage begins.</summary>
        IEnumerator Take(PlayerController player)
        {
            Vector3 shrine = Spot("Shrine");
            Put(player, On(shrine.x, shrine.z - 2.2f));
            yield return Until(() => Light.Bearer == player, 2f, "Whoever stands at the fire takes it");
        }

        /// <summary>To a place that is far off, with the light if they carry it.</summary>
        IEnumerator Bring(PlayerController player, float x, float z)
        {
            Put(player, On(x, z));
            yield return For(0.3f);
        }

        // ---- the way -----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheWay_CanBeWalked_WhereverNothingBarsIt()
        {
            yield return Begin();
            yield return Walk(6f, (0f, Deck, 0f), (1.6f, Deck, 6.4f), (6.4f, Deck, 11.4f), (8.6f, Deck, 17f), (9.6f, Deck, 21.6f), (12f, Deck, 27.6f), (7f, Deck, 32f), (0f, Deck, 36.2f), (-8f, Deck, 38.3f));
            yield return Walk(6f, (0f, Deck, 0f), (-6f, Deck, 2.4f), (-12f, Deck, 4.6f), (-18f, Deck, 10f), (-22f, Deck, 14f), (-27f, Deck, 21f), (-28.4f, Deck, 23.6f));
            yield return Walk(6f, (-31.8f, Deck, 30f), (-33.4f, Deck, 35.4f), (-36f, Deck, 42f), (-37f, Deck, 52.4f), (-37.4f, 0.1f, 57f), (-36f, -1.5f, 62f), (-32.6f, Bed, 66.6f), (-25f, Bed, 70f), (-16f, Bed, 69.4f),
                (-8f, Bed, 64f), (0f, Bed, 63f), (6f, Bed, 68f), (8f, Bed, 74f), (9.4f, -1.1f, 79f), (11.4f, 0.9f, 85f), (13f, Deck, 91f), (6f, Deck, 97f), (0f, Deck, 99.6f), (-6.6f, Deck, 100.2f));
            yield return Walk(6f, (16f, Deck, 94f), (22f, Deck, 95.4f), (28f, Deck, 97.6f), (34f, Deck, 98f));
            yield return Walk(6f, (19.6f, Deck, 37f), (26f, Deck, 45f), (29f, Deck, 57f), (27.8f, Deck, 64f));
            yield return Walk(6f, (2f, 0f, 160f), (-6f, 0f, 168f), (2f, 0f, 178f));
        }

        // ---- the flame -----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheFlame_IsTaken_Thrown_AndCaughtByTheOther()
        {
            yield return Begin(two: true);
            yield return Take(One);
            Put(Two, On(4f, 34f));
            Put(One, On(11f, 28f));
            yield return For(0.2f);
            Keys.Stick = new Vector2(-1f, 0.85f).normalized;
            yield return Frame();
            Keys.Held = Act.Light;
            yield return For(0.06f);
            Keys.Held = Act.None;
            Keys.Stick = Vector2.zero;
            yield return Until(() => Light.Bearer == Two, 2f, "The other catches it");
            Assert.That(One.IsAttacking, Is.False, "It was no blow.");
            Assert.That(Light.Work.Catches, Is.EqualTo(1));
        }

        /// <summary>It stands on the ground beside the fire for all to see, and grows for whoever stays with it (N242).</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheLantern_StandsBesideTheFire_AndGrowsForWhoeverStaysThere()
        {
            yield return Begin();
            FireSpot shrine = GameObject.Find("Shrine").GetComponent<FireSpot>();
            Put(One, On(shrine.LanternAt.x - 3.5f, shrine.LanternAt.z - 0.5f));
            yield return For(0.6f);
            Assert.That(Light.By, Is.EqualTo(shrine));
            Transform lantern = Light.transform.Find("Lantern");
            Assert.That(lantern.gameObject.activeInHierarchy, Is.True, "It is there to be seen.");
            Assert.That(Physics.Raycast(lantern.position, Vector3.down, out RaycastHit ground, 3f, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(lantern.position.y - ground.point.y, Is.EqualTo(0.8f).Within(0.12f), "On the ground.");
            Put(One, On(shrine.LanternAt.x, shrine.LanternAt.z));
            yield return Until(() => Light.Work.Taking > 0.4f, 1f, "The ring closes");
            Put(One, On(shrine.LanternAt.x - 5f, shrine.LanternAt.z - 0.5f));
            yield return Until(() => Light.Work.Taking <= 0f, 1.5f, "And opens again");
            Assert.That(Light.Bearer, Is.Null);
            Put(One, On(shrine.LanternAt.x, shrine.LanternAt.z));
            yield return Until(() => Light.Bearer == One, 1.5f, "Whoever stays has it");
        }

        /// <summary>Upright before them, not hanging down out of sight behind the edge (N244).</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheFootbridge_StandsBeforeThem_UntilTheSluicesBeaconBurns()
        {
            yield return Begin();
            Transform leaf = GameObject.Find("Footbridge").transform.Find("Leaf");
            Assert.That(leaf.TransformPoint(new Vector3(0f, 0f, -4.6f)).y, Is.GreaterThan(Deck + 3.5f), "Its free end is in the air.");
            Put(One, On(27.8f, 62f));
            var lights = Object.FindAnyObjectByType<WayLights>();
            yield return Until(() => lights.ToBridge.Wave.IsCalling, 2f, "A light leaves it");
            yield return Until(() => lights.ToSluice.Wave.IsCalling, 8f, "And runs on from the beacon");
            Pad.Stick = new Vector2(-0.29f, 0.96f);
            Pad.Held = Act.Jump;
            yield return For(1.2f);
            Pad.Held = Act.None;
            Pad.Stick = Vector2.zero;
            Assert.That(Lagoon.Falls(One), Is.Zero, "Nobody gets past it into the gap.");
            Assert.That(One.transform.position.z, Is.LessThan(67.2f));
        }

        /// <summary>Once it is high the water is deep right from the edge: no ledge under it is a floor (N243).</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NothingUnderTheHighWater_CarriesAnybody()
        {
            yield return Begin();
            Lagoon.Flood();
            yield return For(0.3f);
            var ledges = new System.Collections.Generic.List<Vector3>();
            for (float x = -20f; x <= 42f; x += 1f)
            {
                for (float z = 92f; z <= 140f; z += 1f)
                {
                    if (Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore)
                        && hit.point.y < Lagoon.Surface - 0.3f && hit.point.y > Lagoon.Surface - 0.7f && hit.normal.y > 0.75f
                        && ledges.All(other => (other - hit.point).magnitude > 6f))
                    {
                        ledges.Add(hit.point);
                    }
                }
            }

            foreach (Vector3 ledge in ledges.Take(5))
            {
                Heal();
                int fell = Lagoon.Falls(One);
                Put(One, ledge + Vector3.up * 0.05f);
                yield return Until(() => Lagoon.Falls(One) > fell, 1f, $"The water takes them at {ledge}");
                yield return Until(() => One.IsGrounded && One.transform.position.y > Lagoon.Surface, 4f, "And they stand on dry ground again");
            }

            // Whatever the search found: out there half a metre down is deep, and the floats are not.
            Assert.That(Lagoon.IsUnder(new Vector3(24f, Lagoon.Surface - 0.4f, 110f)), Is.True);
            Assert.That(Lagoon.Floats.All(one => !Lagoon.IsUnder(one.position)), Is.True);

            // On the old road down into the bed one still gets one's feet wet first.
            Assert.That(Lagoon.IsUnder(new Vector3(-37.2f, Lagoon.Surface - 0.4f, 56f)), Is.False);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheGapInTheBoards_IsJumpedWithFreeHands_AndNotWithTheLight([Values(false, true)] bool light)
        {
            yield return Begin();
            if (light)
            {
                yield return Take(One);
            }

            Put(One, On(-3f, 37.6f));
            yield return For(0.2f);
            int fell = Lagoon.Falls(One);
            Pad.Stick = new Vector2(-1f, 0.06f).normalized;
            for (float t = 0f; t < 4f && One.transform.position.x > -14.4f && Lagoon.Falls(One) == fell; t += Time.deltaTime)
            {
                Pad.Held = One.transform.position.x < -9.3f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            Assert.That(Lagoon.Falls(One) - fell, Is.EqualTo(light ? 1 : 0), State(One));
            if (light)
            {
                yield return For(0.2f);
                Assert.That(Light.Work.Phase, Is.EqualTo(FlamePhase.Out), "The water put it out.");
                Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
                yield return Until(() => Light.Work.Phase == FlamePhase.Home, 4f, "It burns again at the last fire");
                Assert.That(One.transform.position.y, Is.EqualTo(Deck).Within(0.3f), "Back on the boards.");
            }
            else
            {
                Assert.That(One.transform.position.x, Is.LessThan(-13f), State(One));
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ASecondLantern_KeepsTheLightDry_Once()
        {
            yield return Begin();
            yield return Take(One);
            Vector3 spare = Spot("Spare Lantern");
            Put(One, On(spare.x + 0.6f, spare.z, spare.y + 3f));
            yield return Until(() => Light.Work.Spare, 2f, "Whoever carries the light finds a second lantern");
            for (int i = 0; i < 2; i++)
            {
                int fell = Lagoon.Falls(One);
                Put(One, On(-8f, 38.3f));
                Pad.Stick = Vector2.left;
                yield return Until(() => Lagoon.Falls(One) > fell, 3f, "They step into the gap");
                Pad.Stick = Vector2.zero;
                yield return For(0.2f);
                Assert.That(Light.Bearer == One, Is.EqualTo(i == 0));
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator DryReeds_BarTheWay_AndBurnFromTheLight()
        {
            yield return Begin();
            DryReeds reeds = Object.FindObjectsByType<DryReeds>(FindObjectsSortMode.None).OrderBy(one => one.transform.position.z).First();
            Put(One, On(-28.2f, 23f));
            Pad.Stick = new Vector2(-0.5f, 0.87f);
            yield return For(2f);
            Pad.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(27.4f), "They are thick.");
            Assert.That(reeds.IsBurning || reeds.IsGone, Is.False);
            yield return Take(One);
            yield return Bring(One, -28.8f, 24.4f);
            yield return Until(() => reeds.IsGone, 6f, "They burn away");
            yield return WalkTo(Pad, One, new Vector3(-33.4f, Deck, 35.4f), 6f);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ASnuffwing_GoesForTheLight_AndPutsItOut()
        {
            yield return Begin(guards: true);
            yield return Take(One);
            Enemy moth = Foes.Where(foe => foe.Flies && foe.isActiveAndEnabled).OrderBy(foe => (foe.transform.position - One.transform.position).sqrMagnitude).First();
            SendAway(moth);
            // Beside it on the same deck, and not down in the bed.
            Vector3 at = moth.transform.position;
            Put(One, new[] { new Vector2(4f, -2f), new Vector2(-4f, -2f), new Vector2(0f, -4.5f), new Vector2(-4f, 2f), new Vector2(4f, 2f) }
                .Select(off => On(at.x + off.x, at.z + off.y)).First(place => Mathf.Abs(place.y - at.y) < 0.3f));
            yield return Until(() => { Heal(); return moth.SeeksLight; }, 6f, "It sees the light");
            yield return Until(() => { Heal(); return Light.Work.Losses > 0; }, 40f, "It eats it");
            Assert.That(Light.Bearer, Is.Null);
        }

        // ---- the beacons ---------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator EachBeacon_OpensTheWayToTheNext()
        {
            yield return Begin(two: true);
            Vector3[] beacons = { new Vector3(-39.6f, Deck, 47.6f), new Vector3(14f, Deck, 97.6f), new Vector3(2f, Deck, 136.2f) };
            yield return Take(One);

            // The net yard's.
            Put(Two, On(-34f, 42f));
            yield return Bring(One, beacons[0].x + 0.4f, beacons[0].z - 2.6f);
            yield return Until(() => Party.CheckpointOrder == 1, 3f, "The first is lit");
            yield return For(0.5f);
            Assert.That(Foes.Any(foe => foe.isActiveAndEnabled), Is.True, "It draws a crowd.");
            SendAway();
            Assert.That(Town.IsBridged, Is.False);

            // The sluice's: the footbridge comes down.
            Put(Two, On(11f, 91f));
            yield return Bring(One, beacons[1].x, beacons[1].z - 2.6f);
            yield return Until(() => Party.CheckpointOrder == 2, 3f, "The second is lit");
            yield return Until(() => Town.IsBridged, 6f, "The bridge comes down");
            SendAway();
            Put(Two, On(27.8f, 64f));
            yield return For(0.2f);
            yield return WalkTo(Pad, Two, new Vector3(25f, Deck, 74.4f), 5f);
            Assert.That(Two.transform.position.y, Is.EqualTo(Deck).Within(0.5f));

            // They can't be at both wheels: the camera keeps them together. The first holds while they run to the second.
            Assert.That(Lagoon.Work.IsOpen, Is.False);
            Put(Two, On(4f, 99f));
            Put(One, On(-8.2f, 100f));
            yield return For(4f);
            Assert.That(Lagoon.Work.IsOpen, Is.False, "One wheel is not enough.");
            Put(One, On(16f, 97f));
            yield return WalkTo(Pad, Two, new Vector3(36.2f, Deck, 98f), 7f);
            yield return Until(() => Lagoon.Work.IsOpen, 5f, "Both are home");
            SendAway();
            yield return Until(() => Lagoon.Work.IsHigh, 14f, "The water is up");
            Assert.That(Lagoon.Surface, Is.GreaterThan(0f));

            // Over the floats.
            Put(One, On(30f, 98f));
            Put(Two, On(35.4f, 101f));
            yield return For(0.2f);
            Transform last = null;
            foreach (Transform one in Lagoon.Floats)
            {
                yield return JumpTo(Two, one.position);
                Assert.That(Lagoon.Falls(Two), Is.Zero, $"On to the float at {one.position}");

                // The other comes along, a float behind.
                if (last != null)
                {
                    Put(One, last.position + Vector3.up * 0.2f);
                }

                last = one;
            }

            yield return JumpTo(Two, new Vector3(6.4f, Deck, 129f));
            Assert.That(Two.transform.position.y, Is.EqualTo(Deck).Within(0.3f));

            // The gate's.
            if (Light.Bearer != One)
            {
                yield return Bring(One, beacons[1].x, beacons[1].z - 2.6f);
                yield return Until(() => Light.Bearer == One, 4f, "The light, again");
            }

            Assert.That(Town.IsOpen, Is.False);
            yield return Bring(One, beacons[2].x, beacons[2].z - 2.4f);
            yield return Until(() => Party.CheckpointOrder == 3, 3f, "The third is lit");
            yield return Until(() => Town.IsOpen, 8f, "The gate opens");
            yield return WalkTo(Pad, Two, new Vector3(4.4f, Deck, 137f), 4f);
            yield return WalkTo(Pad, Two, new Vector3(2.6f, Deck, 143f), 4f);
            yield return WalkTo(Pad, Two, new Vector3(2f, 0.4f, 147f), 4f);
        }

        /// <summary>Runs there, and jumps where the boards end.</summary>
        IEnumerator JumpTo(PlayerController player, Vector3 place)
        {
            Vector2 Away() => new Vector2(place.x - player.transform.position.x, place.z - player.transform.position.z);
            for (float t = 0f; t < 4f && (Away().magnitude > 0.5f || !player.IsGrounded); t += Time.deltaTime)
            {
                Vector2 way = Away();
                Pad.Stick = way.magnitude > 0.3f ? way.normalized : Vector2.zero;
                Vector3 ahead = player.transform.position + new Vector3(way.x, 0f, way.y).normalized * 0.7f + Vector3.up * 0.5f;
                bool ends = !Physics.Raycast(ahead, Vector3.down, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore) || hit.point.y < player.transform.position.y - 0.7f;
                Pad.Held = ends ? Act.Jump : Act.None; // held: a tap is only a hop
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            yield return For(0.1f);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Alone_AWheelHoldsLongEnough_ToReachTheOther()
        {
            yield return Begin();
            Put(One, On(-8f, 99.8f));
            yield return Until(() => Lagoon.Work.Turned(0) >= 1f, 5f, "It turns");
            foreach (Vector3 place in new[] { new Vector3(0f, Deck, 99.4f), new Vector3(6f, Deck, 96.6f), new Vector3(10f, Deck, 93f), new Vector3(18f, Deck, 93.4f), new Vector3(22f, Deck, 95.4f), new Vector3(28f, Deck, 97.6f), new Vector3(35.6f, Deck, 98.2f) })
            {
                yield return WalkTo(Pad, One, place, 5f);
            }

            yield return Until(() => Lagoon.Work.IsOpen, 5f, "And so does the other, in time");
        }

        // ---- who lives here --------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWakeblade_StrikesOnceMore_FromTheWater()
        {
            yield return Begin(guards: true);
            Enemy blade = Foes.Where(foe => foe.GetComponent<EnemyWake>() != null && foe.transform.position.y < -1f && foe.isActiveAndEnabled).First();
            SendAway(blade);
            Put(One, On(blade.transform.position.x - 3f, blade.transform.position.z - 0.5f, 0.5f));
            var wake = blade.GetComponent<EnemyWake>();
            yield return Until(() => { Heal(); return wake.Left > 0; }, 20f, "It cuts, and the water remembers");
            Assert.That(Object.FindAnyObjectByType<WakeCut>(), Is.Not.Null);
            yield return For(3f);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AFalselight_HangsStill_UntilSomebodyComesClose()
        {
            yield return Begin(guards: true);
            Enemy lamp = Foes.Where(foe => foe.Config is MeleeEnemyConfig melee && melee.Lurks && foe.isActiveAndEnabled).First();
            SendAway(lamp);
            Vector3 hangs = lamp.transform.position;
            Put(One, On(hangs.x + 7f, hangs.z, 0.5f));
            yield return For(2f);
            Assert.That(lamp.IsRoused, Is.False);
            Assert.That((lamp.transform.position - hangs).magnitude, Is.LessThan(0.1f));
            Put(One, On(hangs.x + 1.6f, hangs.z - 0.4f, 0.5f));
            yield return Until(() => lamp.IsRoused, 3f, "It wakes");
            yield return Until(() => One.Life.Health.Fraction < 1f, 8f, "And bites");
        }

        // ---- the court -----------------------------------------------------------------------------------------------------

        IEnumerator BeginFight(bool two = false)
        {
            yield return Begin(two: two);
            Put(One, On(2f, 152.6f));
            if (two)
            {
                Put(Two, On(3f, 146f));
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
        public IEnumerator TheHeron_ComesWhenSomeoneWalksIn_AndBringsTheOtherAlong()
        {
            yield return BeginFight(two: true);
            yield return For(0.4f);
            Assert.That(Arena.Closed, Is.True);
            Assert.That(Two.transform.position.z, Is.GreaterThan(151f), "Nobody is left outside.");
            Assert.That(Heron.Health.Max, Is.EqualTo(Heron.Config.MaxHealth + Heron.Config.PartnerHealth));
            Assert.That(Heron.Brain.Phase, Is.EqualTo(HeronPhase.Arrive));
            Assert.That(Heron.Brain.Height, Is.GreaterThan(10f), "Its shadow comes first.");
            yield return Until(() => { Heal(); return Heron.Brain.Phase == HeronPhase.Stalk; }, 8f, "It lands, and the fight is on");
            Assert.That(Heron.transform.position.y, Is.EqualTo(Heron.Floor).Within(0.1f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ItsBill_ComesDownWhereItAims_AndAParryHoldsItThere()
        {
            yield return BeginFight();
            HeronBrain brain = Heron.Brain;
            float rest = 0f, far = 9f;
            Vector2 light = Vector2.zero;
            for (float t = 0f; t < 60f && brain.Catches == 0; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                float blow = brain.TimeToBlow(One.transform.position);
                if (blow > 0f)
                {
                    light = brain.Marks[0].At;
                    Assert.That(Heron.Seen > 0.6f || Heron.OnWater.Trembling > 0, Is.True, "It is seen itself, or the water shows where.");
                }

                if (blow > 0f && blow < 0.1f && rest <= 0f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.5f;
                }

                yield return Frame();
                if (brain.SinceStrike >= 0f && brain.SinceStrike < Hold)
                {
                    Vector3 tip = Heron.BillTip;
                    far = Mathf.Min(far, new Vector3(tip.x - light.x, tip.y - Heron.Floor, tip.z - light.y).magnitude);
                }
            }

            Pad.Held = Act.None;
            Assert.That(brain.Catches, Is.EqualTo(1), $"{One.ParriesLanded} parries, {brain.Attacks(HeronAttack.Spear)} rounds");
            Assert.That(brain.IsOpen, Is.True);
            Assert.That(far, Is.LessThan(0.6f), "The drawn bill meets the floor where it aimed.");
            float before = Heron.Health.Current;
            Heron.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, Vector3.forward, 0f));
            Assert.That(before - Heron.Health.Current, Is.EqualTo(20f * Heron.Config.StuckShare).Within(0.01f));
        }

        const float Hold = 0.13f;

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ARoll_AtTheLastMoment_HoldsItToo()
        {
            yield return BeginFight();
            HeronBrain brain = Heron.Brain;
            float rest = 0f;
            for (float t = 0f; t < 60f && brain.Catches == 0; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                Pad.Stick = Vector2.zero;
                float blow = brain.TimeToBlow(One.transform.position);
                if (blow > 0f && blow < 0.16f && rest <= 0f)
                {
                    Pad.Stick = Vector2.right;
                    Pad.Held = Act.Roll;
                    rest = 0.8f;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Pad.Stick = Vector2.zero;
            Assert.That(brain.Catches, Is.EqualTo(1), $"{brain.Attacks(HeronAttack.Spear)} rounds");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ItsWing_PutsOutALantern_AndALightCarriedOver_KindlesIt()
        {
            yield return BeginFight();
            yield return Until(() => { Heal(); return Heron.Brain.Burning < 4 - Heron.Config.WakeBlows; }, 60f, "Its wing puts one out");
            FireSpot burning = Heron.Lanterns.FirstOrDefault(lantern => lantern.Burns) ?? Heron.Lanterns[0];
            Vector3 middle = new Vector3(Heron.Middle.x, 0f, Heron.Middle.y);
            Vector3 Beside(FireSpot spot) => new Vector3(spot.transform.position.x, 0f, spot.transform.position.z) + (middle - new Vector3(spot.transform.position.x, 0f, spot.transform.position.z)).normalized * 1.3f;
            yield return Until(() =>
            {
                Heal();
                if (Light.Bearer == null)
                {
                    burning = Heron.Lanterns.FirstOrDefault(lantern => lantern.Burns) ?? burning;
                    Vector3 off = One.transform.position - Beside(burning);
                    if (new Vector2(off.x, off.z).magnitude > 0.5f)
                    {
                        Put(One, On(Beside(burning).x, Beside(burning).z, 2f));
                    }
                }

                return Light.Bearer == One;
            }, 30f, "They take the light from one that burns");
            FireSpot dark = Heron.Lanterns.OrderBy(lantern => lantern.Burns).First();
            dark.PutOut();
            Put(One, On(Beside(dark).x, Beside(dark).z, 2f));
            yield return Until(() => dark.Burns, 1f, "It burns again");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AParry_StopsItsWing()
        {
            yield return BeginFight();
            HeronBrain brain = Heron.Brain;
            bool stopped = false;
            float rest = 0f;
            Heron.Happened += one => stopped |= one.Kind == HeronEventKind.WingStopped;
            for (float t = 0f; t < 90f && !stopped; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                float wing = brain.TimeToWing(One.transform.position);
                if (wing > 0f && wing < 0.4f && !One.Parry.IsBusy)
                {
                    // It comes from any side, and only a blow from in front can be parried: they look at it, as anybody would.
                    One.transform.rotation = Quaternion.LookRotation(new Vector3(-brain.Forward.x, 0f, -brain.Forward.y));
                }

                if (wing > 0f && wing < 0.1f && rest <= 0f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.5f;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Assert.That(stopped, Is.True, $"{brain.Attacks(HeronAttack.Skim)} flights, {One.ParriesLanded} blows parried; {State(One)}");
            Assert.That(brain.Phase, Is.EqualTo(HeronPhase.Reel));
            yield return Until(() => { Heal(); return brain.Phase == HeronPhase.Stalk; }, 3f, "It finds its feet");
        }

        /// <summary>Open mud in the bed east of the first islet, with nothing overhead.</summary>
        static Vector3 BesideTheFirstBoardwalk()
        {
            float lowest = float.PositiveInfinity;
            for (float x = 14.5f; x <= 25f; x += 0.5f)
            {
                for (float z = 17.5f; z <= 41.5f; z += 1f)
                {
                    if (Physics.Raycast(new Vector3(x, 6f, z), Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        lowest = Mathf.Min(lowest, hit.point.y);
                        if (hit.point.y < -1.5f && hit.normal.y > 0.8f)
                        {
                            return hit.point + Vector3.up * 0.05f;
                        }
                    }
                }
            }

            Assert.Fail($"No open bed there; the lowest ground is at {lowest}");
            return default;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ABedNobodyClimbsOutOf_GivesThemBack_WithTheWaterLow([Values(0, 1)] int bed)
        {
            yield return Begin();
            Assert.That(Lagoon.Work.IsHigh, Is.False);
            Vector3 dry = One.transform.position;
            yield return For(0.3f);
            Assert.That(Lagoon.Falls(One), Is.Zero, "Above it they are safe.");
            Put(One, bed == 0 ? new Vector3(0f, -2.8f, 8f) : BesideTheFirstBoardwalk());
            yield return Until(() => Lagoon.Falls(One) == 1, 2f, "The water takes them");
            yield return Until(() => One.IsGrounded && One.transform.position.y > dry.y - 1f, 4f, "And they stand on dry ground again");
            yield return For(0.5f);
            Assert.That(Lagoon.Falls(One), Is.EqualTo(1), "Once.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheLight_GoesOut_OnceItIsUnderWater()
        {
            yield return Begin();
            yield return Take(One);
            One.LetGo(Light);
            yield return Until(() => Light.Work.Phase == FlamePhase.Lying, 1f, "It lies where they stood");
            Lagoon.Flood();
            Vector3 low = On(-16f, 69.4f, 0.5f);
            Assert.That(Lagoon.IsWet(low), Is.True, "The bed is under water now.");
            Light.transform.Find("Lantern").position = low + Vector3.up * 0.8f;
            yield return For(0.1f);
            Assert.That(Light.Work.Phase, Is.EqualTo(FlamePhase.Out));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AgainstTwo_MothsComeForTheLight()
        {
            yield return BeginFight(two: true);
            yield return Until(() => { Heal(); return Arena.Herd.Count > 0; }, 60f, "They come once a lantern is out");
            Assert.That(Arena.Herd.All(foe => foe.Flies), Is.True);
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator Beaten_ItFolds_TheLanternsBurn_AndTheWayOnOpens()
        {
            yield return BeginFight();
            HeronBrain brain = Heron.Brain;
            bool dark = false, repeated = false, echo = false, eyes = false;
            float rest = 0f, parry = 0f;
            for (float t = 0f; t < 300f && !Heron.IsFolded; t += Time.deltaTime)
            {
                Heal();
                dark |= brain.Attack == HeronAttack.Dark && brain.Phase == HeronPhase.Spear;
                repeated |= brain.Repeats.Count > 0;
                echo |= brain.Repeats.Count > 0 && Heron.Echoes.Shown > 0;
                eyes |= brain.Burning == 0 && Heron.Seen <= 0f && Heron.DarkEyes.Glow >= 1f;
                parry -= Time.deltaTime;
                Pad.Held = Act.None;
                float blow = brain.TimeToBlow(One.transform.position);
                if (blow > 0f && blow < 0.1f && parry <= 0f)
                {
                    Pad.Held = Act.Parry;
                    parry = 0.4f;
                }

                if (brain.IsOpen && (dark && repeated || Heron.Health.Fraction > 0.35f) && (rest -= Time.deltaTime) <= 0f)
                {
                    Heron.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, Vector3.forward, 0f));
                    rest = 0.3f;
                }

                yield return Frame();
            }

            Pad.Held = Act.None;
            Assert.That(Heron.IsFolded, Is.True, $"{Heron.Health.Fraction:P0} left");
            Assert.That(dark, Is.True, "Once every lantern was out.");
            Assert.That(repeated, Is.True, "Its echo repeated a strike.");
            Assert.That(echo, Is.True, "And that could be seen.");
            Assert.That(eyes, Is.True, "In the dark there was nothing of it but its eyes.");
            Assert.That(Heron.Lanterns.All(lantern => lantern.Burns), Is.True);
            yield return Until(() => Object.FindAnyObjectByType<BossShatter>() is BossShatter body && body.IsGone, 5f, "It lies down, and bursts");
            Assert.That(Arena.WayOnOpen, Is.False, "Way on stays shut until Crown Piece is collected.");
            BossCrownDrop heronDrop = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(heronDrop, Is.Not.Null);
            Put(One, heronDrop.transform.position + Vector3.up * 0.1f);
            yield return Until(() => Arena.WayOnOpen, 8f, "The way on opens");
            Assert.That(Arena.Closed, Is.False);
            yield return Walk(6f, (2f, 0f, 182f), (2f, 0f, 185f), (0.6f, 1.1f, 189.6f), (-0.6f, 2.2f, 194f));
            Pad.Stick = Vector2.up;
            yield return Until(() => StageTravel.IsTravelling, 3f, "The end of the road leads out");
            Pad.Stick = Vector2.zero;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWipe_PutsItBackToSleep_WithEveryLanternLit()
        {
            yield return BeginFight();
            yield return Until(() => { Heal(); return Heron.Brain.Burning < 4; }, 60f, "A lantern is out");
            yield return Until(() => { Heal(); return Heron.Seen < 0.6f; }, 20f, "And it is harder to see");
            Heron.Health.Damage(100f);
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Arena.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Heron.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Heron.Brain.Phase, Is.EqualTo(HeronPhase.Asleep));
            Assert.That(Heron.Lanterns.All(lantern => lantern.Burns), Is.True);
            Assert.That(Heron.OnWater.Trembling + Heron.Echoes.Shown, Is.Zero);
            Assert.That(Heron.DarkEyes.Glow, Is.Zero);
            Assert.That(Heron.Seen, Is.EqualTo(1f));
        }
    }
}
