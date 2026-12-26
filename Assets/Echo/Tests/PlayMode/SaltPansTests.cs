using System.Collections;
using System.Linq;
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
    /// The salt pans on their own sculpted ground, played with the players' devices: the tide, the three seals and the gate, the
    /// ropeway, the deep water and the ways between them. The guards are sent away except where a test is about them.
    /// </summary>
    public class SaltPansTests : HandsOnTests
    {
        static readonly Vector3 OnTheStore = new Vector3(37f, 5f, 65f);

        PansTide Tide => Object.FindAnyObjectByType<PansTide>();
        SealedGate Gate => Object.FindAnyObjectByType<SealedGate>();
        BellSeal Bell => Object.FindAnyObjectByType<BellSeal>();
        ValveSeal Valves => Object.FindAnyObjectByType<ValveSeal>();
        LeverSeal Lever => Object.FindAnyObjectByType<LeverSeal>();
        float Hurt => One.Life.Health.Max - One.Life.Health.Current;

        IEnumerator Begin(bool guards = false, bool tide = false)
        {
            yield return Load(SceneNames.SaltPans);
            MoveDoorsInTheWay.Open();
            if (!guards)
            {
                foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
                {
                    foreach (Enemy guard in post.Alive)
                    {
                        Object.Destroy(guard.gameObject);
                    }
                }
            }

            Tide.enabled = tide;
            yield return For(0.3f);
        }

        /// <summary>A place on the ground, found from above.</summary>
        static Vector3 On(float x, float z, float from = 9f)
        {
            Assert.That(Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground at ({x}, {z})");
            return hit.point;
        }

        /// <summary>Open ground the tide runs over, as near as there is to a place.</summary>
        static Vector3 Low(float x, float z)
        {
            for (int i = 0; i < 400; i++)
            {
                float away = 0.12f * i, angle = 2.4f * i;
                Vector3 place = On(x + 0.2f * away * Mathf.Cos(angle), z + 0.2f * away * Mathf.Sin(angle));
                bool open = place.y < 0.3f;
                for (int side = 0; side < 8 && open; side++)
                {
                    Vector3 beside = place + Quaternion.Euler(0f, side * 45f, 0f) * Vector3.forward * 1.2f;
                    open = On(beside.x, beside.z).y < 0.5f;
                }

                if (open)
                {
                    return place;
                }
            }

            Assert.Fail($"No low ground near ({x}, {z})");
            return default;
        }

        IEnumerator Walk(params (float x, float y, float z)[] way)
        {
            foreach ((float x, float y, float z) in way)
            {
                yield return WalkTo(Pad, One, new Vector3(x, y, z), 6f);
                Assert.That(One.transform.position.y, Is.EqualTo(y).Within(0.5f), $"The ground at ({x}, {z})");
            }
        }

        void SendAway(GuardPost post)
        {
            foreach (Enemy guard in post.Alive.ToArray())
            {
                Object.Destroy(guard.gameObject);
            }
        }

        // ---- the ways ----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheCauseways_LeadFromTheLandingToTheGate_WhichIsShut()
        {
            yield return Begin();
            yield return Walk((3.4f, 6f, 1.6f), (8.6f, 5.3f, 3.6f), (13.6f, 3.8f, 7.4f), (14.6f, 2.4f, 12.4f), (11.4f, 1.3f, 16.4f), (5.6f, 1.3f, 20f), (3.4f, 1.3f, 25f), (-0.6f, 1.3f, 29.4f), (-2.2f, 1.3f, 31.4f));
            // The causeway has fallen in here: over the low ground, and up again with a jump.
            yield return Climb(new Vector3(-2.4f, 1.3f, 37.6f));
            yield return Walk((-1.4f, 1.3f, 40f), (-3.6f, 1.3f, 43.4f), (-3.4f, 1.3f, 50f), (1.4f, 1.3f, 52.6f), (3.6f, 1.3f, 57f), (7.2f, 1.3f, 60.2f));
            yield return Climb(new Vector3(10.4f, 1.3f, 67.6f));
            yield return Walk((10f, 1.3f, 71f), (7.4f, 1.3f, 75.6f), (6f, 1.3f, 80.5f));
            Pad.Stick = Vector2.up;
            yield return For(1.5f);
            Pad.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(84.3f), "Nobody walks through the shut gate.");
            Assert.That(Gate.IsOpen, Is.False);
        }

        /// <summary>Runs there and jumps at whatever stands in the way.</summary>
        IEnumerator Climb(Vector3 to, float maxSeconds = 8f)
        {
            float held = 0f;
            for (float t = 0f; t < maxSeconds; t += Time.deltaTime)
            {
                Vector3 away = to - One.transform.position;
                away.y = 0f;
                if (away.magnitude < 0.5f && One.IsGrounded && One.transform.position.y > to.y - 0.5f)
                {
                    break;
                }

                bool wall = Physics.Raycast(One.transform.position + Vector3.up * 0.7f, away.normalized, 1f, ~0, QueryTriggerInteraction.Ignore);
                held = One.IsGrounded && wall ? 0.25f : held - Time.deltaTime;
                Pad.Stick = new Vector2(away.x, away.z).normalized;
                Pad.Held = held > 0f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            yield return For(0.2f);
            Assert.That(Vector3.Distance(One.transform.position, to), Is.LessThan(1.6f), () => $"Up to {to}: {State(One)}");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheWreck_IsReachedOverItsMast_AndTheCraneUpItsStairs()
        {
            yield return Begin();
            Put(One, On(-19f, 34f));
            yield return Climb(new Vector3(-21.4f, 1.3f, 35.2f));
            yield return Walk((-24f, 1.9f, 37.6f), (-27.2f, 3.2f, 40.6f), (-30f, 3.6f, 42.2f));
            Put(One, On(14.6f, 21.8f));
            yield return Walk((17.4f, 1.3f, 21f), (21f, 2.7f, 21.2f), (24.6f, 4.4f, 23.2f), (27f, 5f, 26f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheStore_IsLeftOverTheBrokenAqueduct()
        {
            yield return Begin();
            Put(One, On(34f, 69.4f));
            yield return For(0.2f);
            foreach (Vector3 to in new[] { new Vector3(28f, 5f, 72.5f), new Vector3(20.2f, 5f, 76f), new Vector3(12.4f, 5f, 78.6f) })
            {
                yield return Leap(to);
                Assert.That(One.transform.position.y, Is.EqualTo(5f).Within(0.4f), $"Still on top at {One.transform.position}");
            }
        }

        /// <summary>Runs along a line and jumps wherever the floor ahead is missing.</summary>
        IEnumerator Leap(Vector3 to)
        {
            float held = 0f;
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                Vector3 away = to - One.transform.position;
                away.y = 0f;
                if (away.magnitude < 0.5f)
                {
                    break;
                }

                bool floor = Physics.Raycast(One.transform.position + away.normalized * 0.5f + Vector3.up, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                held = One.IsGrounded && !floor ? 0.25f : held - Time.deltaTime;
                Pad.Stick = new Vector2(away.x, away.z).normalized;
                Pad.Held = held > 0f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            yield return For(0.2f);
            Assert.That(Vector3.Distance(One.transform.position, to), Is.LessThan(1.2f), () => $"Over to {to}: {State(One)}");
        }

        // ---- the tide ----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheTide_ThrowsWhoeverStandsLow_NotWhoeverStandsHigh()
        {
            yield return Begin(tide: true);
            yield return Join();
            Put(One, Low(-9f, 31f));
            Put(Two, On(-11.6f, 24.4f));
            Assert.That(Two.transform.position.y, Is.GreaterThan(1f), "On a floe.");
            yield return Until(() => Tide.Caught > 0, 25f, "A wave comes over the flats");
            Assert.That(Hurt, Is.EqualTo(12f).Within(0.01f));
            Assert.That(One.Life.IsThrown, Is.True);
            float x = One.transform.position.x;
            yield return For(0.7f);
            Assert.That(One.transform.position.x, Is.GreaterThan(x + 1f), "It carries them east.");
            Assert.That(Two.Life.Health.Current, Is.EqualTo(Two.Life.Health.Max));
            Assert.That(Tide.Caught, Is.EqualTo(1));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheTide_IsJumped()
        {
            yield return Begin(tide: true);
            Put(One, Low(-9f, 31f));
            for (int wave = 0; wave < 2; wave++)
            {
                yield return Until(() =>
                {
                    float gap = 99f;
                    for (int i = 0; i < Tide.Tide.Count; i++)
                    {
                        float ahead = One.transform.position.x - Tide.Tide.Crest(i, One.transform.position.z);
                        gap = ahead > 0f ? Mathf.Min(gap, ahead) : gap;
                    }

                    return gap < 2.4f;
                }, 25f, "A wave comes");
                Pad.Held = Act.Jump;
                yield return For(0.25f);
                Pad.Held = Act.None;
                yield return For(1.2f);
            }

            Assert.That(Hurt, Is.Zero, "Jumped at the right moment, twice.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheTide_WashesOverARousedEnemy_ButDoesNothingToASkate()
        {
            yield return Begin(tide: true);
            Put(One, On(-11.6f, 24.4f));
            Enemy raker = Spawn("Raker", Low(-9f, 31f)), skate = Spawn("PanSkate", Low(-8f, 36f));
            yield return Until(() => Tide.Washed > 0, 40f, "A wave goes over them");
            yield return For(1f);
            Assert.That(raker.Health.Current, Is.LessThan(raker.Health.Max));
            Assert.That(skate.Health.Current, Is.EqualTo(skate.Health.Max));
        }

        Enemy Spawn(string name, Vector3 at)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Echo/Prefabs/{name}.prefab").GetComponent<Enemy>();
            Enemy enemy = Object.Instantiate(prefab, at + Vector3.up * 0.05f, Quaternion.identity);
            enemy.Initialize(Party.Players, alert: true);
            return enemy;
        }

        // ---- deep water and the ropeway --------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator DeepWater_PutsPlayersBack_AndDrownsEnemies()
        {
            yield return Begin();
            var water = Object.FindAnyObjectByType<DeepWater>();
            Vector3 firm = On(16f, 47f);
            Put(One, firm);
            yield return For(0.4f);
            Enemy crab = Spawn("QuayCrab", On(24f, 47f, 3f));
            Pad.Stick = Vector2.right;
            yield return Until(() => water.Falls == 1, 5f, "Runs off into the deep");
            Pad.Stick = Vector2.zero;
            yield return For(0.4f);
            Assert.That(One.transform.position.y, Is.GreaterThan(-0.4f), $"Back on firm ground, at {One.transform.position}");
            Assert.That(Hurt, Is.EqualTo(40f).Within(0.01f), "Alone a fall costs a big share.");
            yield return Until(() => crab == null || crab.IsDead, 3f, "An enemy in deep water is gone");
            yield return For(0.8f);
            Assert.That(water.Falls, Is.EqualTo(1), "They aren't put down where they fall in again.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheRopeway_CarriesAPlayerToTheStore_WhoseLeverIsASeal()
        {
            yield return Begin();
            var ropeway = Object.FindAnyObjectByType<Ropeway>();
            Transform Nearest(Vector3 at) => ropeway.Baskets.OrderBy(basket => Vector3.Distance(basket.position, at)).First();
            Put(One, Nearest(ropeway.Loop.At(0)).position);
            yield return For(0.2f);
            Assert.That(ropeway.Rides(One), Is.True);
            int teleports = One.TeleportCount;
            yield return Until(() => One.transform.position.z > 58.4f, 40f, "It carries them over the deep water, and never stops");
            Assert.That(One.TeleportCount, Is.EqualTo(teleports), "Carried, not placed.");
            yield return WalkTo(Pad, One, OnTheStore);
            Assert.That(One.transform.position.y, Is.EqualTo(5f).Within(0.3f));

            Put(One, Lever.transform.position + new Vector3(0f, 0f, -1.5f) + Vector3.down * (Lever.transform.position.y - 5f));
            yield return For(0.2f);
            Assert.That(Lever.Calls, Is.True, "It shines while it wants to be struck.");
            yield return Tap(Pad, Act.Light, () => Lever.IsDone, 3f, "A blow throws the lever");
            yield return Frame();
            Assert.That(Lever.Calls, Is.False);
            Assert.That(Gate.Broken, Is.EqualTo(1));
            yield return Until(() => Gate.Lit == 1, 3f, "Its light arrives at the gate");
        }

        // ---- the seals and the gate --------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheBell_IsRungOut_AndEveryTollCallsABoardingParty()
        {
            yield return Begin();
            GuardPost Party_(string name) => Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Single(post => post.name == name + " Guard");
            Vector3 bell = Bell.transform.position;
            Vector3 stand = On(bell.x, bell.z - 1.6f, bell.y - 0.5f);
            string[] parties = { "First Boarders", "Second Boarders" };
            for (int toll = 1; toll <= 3; toll++)
            {
                Put(One, stand);
                yield return For(0.1f);
                int before = Bell.Work.Tolls;
                Assert.That(Bell.Calls, Is.True, "It glows while it hangs still.");
                yield return Tap(Pad, Act.Light, () => Bell.Work.Tolls > before, 3f, $"Toll {toll}");
                yield return Frame();
                if (toll < 3)
                {
                    Assert.That(Bell.IsDone, Is.False);
                    GuardPost party = Party_(parties[toll - 1]);
                    Assert.That(party.Alive.Count, Is.GreaterThan(0), "Somebody boards.");
                    SendAway(party);
                    Assert.That(Bell.Work.IsStill, Is.False);
                    Assert.That(Bell.Calls, Is.False, "Nothing to do while it swings.");
                    yield return Until(() => Bell.Work.IsStill, 9f, "It swings out");
                }
            }

            Assert.That(Bell.IsDone, Is.True);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheValves_AreHeldOneAfterTheOtherByOne_AndBothAtOnceByTwo()
        {
            yield return Begin();
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                Object.Destroy(post);
            }

            yield return null;
            Vector3 first = On(-31f, 70f, 2f), second = On(-18f, 74f, 2f);
            Valves.GetType().GetField("_roused", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(Valves, new GuardPost[0]);
            Put(One, first);
            yield return For(7f);
            Assert.That(Valves.Work.Share(0, false), Is.EqualTo(1f).Within(0.01f), () => State(One));
            Assert.That(Valves.IsDone, Is.False);
            yield return Join();
            Put(One, first);
            Put(Two, first + Vector3.right);
            yield return For(2f);
            Assert.That(Valves.Calls(0), Is.False, "Somebody holds it.");
            Assert.That(Valves.Calls(1), Is.True, "The other wheel calls for the partner.");
            Assert.That(Valves.Work.Share(true), Is.Zero.Within(0.01f), "Two have to hold one each.");
            Put(Two, second);
            yield return Until(() => Valves.IsDone, 23f, "Both held long enough");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheGate_OpensWhenAllThreeAreBroken_AndTheTideStops()
        {
            yield return Begin(tide: true);
            Bell.Work.Strike(false);
            Break(Lever);
            yield return For(0.2f);
            Assert.That(Gate.Broken, Is.EqualTo(1));
            for (int i = 0; i < 4 && !Bell.IsDone; i++)
            {
                Bell.Work.Tick(20f);
                Bell.Work.Strike(false);
            }

            yield return For(0.2f);
            Assert.That(Gate.Broken, Is.EqualTo(2));
            Assert.That(Gate.IsOpen, Is.False);
            Valves.Work.Tick(60f, true, true, false);
            yield return For(0.2f);
            Assert.That(Gate.IsOpen, Is.True);
            Put(One, On(6f, 79f, 4f));
            yield return For(5f);
            yield return Walk((6f, 1.3f, 84f), (6f, 1.3f, 89.4f));
            yield return Until(() => Tide.Tide.Count == 0, 20f, "The last wave runs out");
        }

        static void Break(LeverSeal lever)
        {
            var hit = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);
            lever.GetComponent<WinchLever>().ReceiveHit(hit);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWipe_BringsThePartyBackToTheLastCheckpointItPassed()
        {
            yield return Begin();
            foreach (Vector3 place in new[] { On(0f, 43f, 4f), On(6f, 89.4f, 4f) })
            {
                Put(One, place);
                yield return For(0.5f);
                yield return Until(() =>
                {
                    One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                    return One.IsDead;
                }, 4f, "Dies");
                Put(One, On(6.6f, 18f, 4f));
                yield return Until(() => !One.IsDead, 9f, "Comes back");
                yield return For(0.2f);
                Assert.That(Vector3.Distance(One.transform.position, place), Is.LessThan(3f), $"At the last one, at {One.transform.position}");
            }
        }
    }
}
