using System.Collections;
using System.Linq;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Valley;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Lost Valley on its own sculpted ground, played with the players' devices: the way and its edges, the three homes that lack
    /// something, and the bridge that comes back with them. The guards are sent away.
    /// </summary>
    public class LostValleyTests : HandsOnTests
    {
        static readonly Vector3 CrankHome = new Vector3(-57.9f, 6.1f, 59.4f);

        static readonly Vector2[] Entry = { P(0f, -20f), P(-1f, -16f), P(-7f, -8f), P(-13f, 0f), P(-12f, 9f), P(-5f, 16f), P(0f, 24f), P(0f, 32f) };
        static readonly Vector2[] ToTheMill = { P(-9f, 35f), P(-19f, 37f), P(-29f, 41f), P(-37f, 48f), P(-43f, 56f), P(-46f, 65f) };
        static readonly Vector2[] Under = { P(-46f, 74f), P(-44f, 84f), P(-37f, 94f), P(-26f, 100f), P(-13f, 103f), P(0f, 103.5f), P(12f, 103f), P(22f, 101f) };
        static readonly Vector2[] ToTheWashing = { P(35f, 103f), P(46f, 103f), P(57f, 100f), P(65f, 92f), P(66f, 83f), P(61f, 77.5f), P(54f, 72f), P(49f, 64f) };
        static readonly Vector2[] Back = { P(44f, 58f), P(36f, 50f), P(27f, 44f), P(17f, 39f), P(8f, 35f) };
        static readonly Vector2[] Hill = { P(0f, 160f), P(-8f, 167f), P(-15f, 174f), P(-13f, 183f), P(-5f, 189f), P(2f, 194f), P(4f, 204f) };
        static readonly Vector2[] Onward = { P(8f, 220f), P(11f, 226f), P(9f, 234f) };

        ValleyMorning Valley => Object.FindAnyObjectByType<ValleyMorning>();
        ValleyDeep Deep => Object.FindAnyObjectByType<ValleyDeep>();
        MillHome Mill => Object.FindAnyObjectByType<MillHome>();
        WashingHome Washing => Object.FindAnyObjectByType<WashingHome>();
        MarketHome Market => Object.FindAnyObjectByType<MarketHome>();

        static Vector2 P(float x, float z) => new Vector2(x, z);

        /// <summary>The highest ground there below this height that isn't somebody.</summary>
        static Vector3 On(float x, float z, float from = 40f)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, from, z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore)
                .Where(hit => !(hit.collider is CharacterController) && hit.normal.y > 0.5f).ToArray();
            Assert.That(hits, Is.Not.Empty, $"Ground at ({x}, {z})");
            return hits.OrderByDescending(hit => hit.point.y).First().point + Vector3.up * 0.05f;
        }

        IEnumerator Begin(bool two = false, bool guards = false)
        {
            yield return Load(SceneNames.LostValley);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            if (guards)
            {
                yield break;
            }

            SendGuardsAway();
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            // The Hounds have their own tests: here the hill is only ground.
            Object.FindAnyObjectByType<Echo.Bosses.HoundsCourt>().enabled = false;
            yield return For(0.2f);
        }

        IEnumerator Walk(params Vector2[] way)
        {
            foreach (Vector2 place in way)
            {
                yield return WalkTo(Party.Players.Count > 1 ? Keys : Pad, One, new Vector3(place.x, 0f, place.y), 7f);
            }

            Assert.That(Deep.Falls, Is.Zero, "Nobody fell.");
        }

        // ---- the way -------------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheRoundWay_CanBeWalked_PastAllThreeHomes()
        {
            yield return Begin();
            yield return Walk(Entry);
            yield return Walk(ToTheMill);
            yield return Walk(Under);
            yield return Walk(ToTheWashing);
            yield return Walk(Back);
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheBridge_ComesBackWithTheHomes_AndLeadsToTheHill()
        {
            yield return Begin();
            Collider[] decks = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(box => box.name.StartsWith("Deck "))
                .OrderBy(box => box.transform.position.z).ToArray();
            Assert.That(decks.Length, Is.EqualTo(12));
            Assert.That(decks.Any(deck => deck.enabled), Is.False, "Only remembered.");

            Valley.Rest(1, null);
            yield return Until(() => decks.Take(4).All(deck => deck.enabled), 12f, "The nearest stretch");
            Assert.That(decks.Skip(4).Any(deck => deck.enabled), Is.False);
            Valley.Rest(2, null);
            Valley.Rest(0, null);
            yield return Until(() => decks.All(deck => deck.enabled), 12f, "All of it");
            yield return For(1f);
            Put(One, On(0f, 40f));
            yield return For(0.2f);
            yield return Walk(P(0f, 58f), P(0f, 76f), P(0f, 94f), P(0f, 112f), P(0f, 130f), P(0f, 148f));
            yield return Walk(Hill);
            // On from there once the Hounds lie by the pear tree: ValleyHoundsTests.
        }

        /// <summary>Runs, then jumps, at the edge on both sides of the whole way.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator NoEdgeLetsAnybodyOut()
        {
            yield return Begin();
            foreach (Vector2[] way in new[] { Entry, ToTheMill, Under, ToTheWashing, Back, Hill, Onward })
            {
                for (int i = 0; i < way.Length; i++)
                {
                    Vector2 along = (way[Mathf.Min(i + 1, way.Length - 1)] - way[Mathf.Max(i - 1, 0)]).normalized;
                    // Under the great arch there is something above.
                    Vector3 place = On(way[i].x, way[i].y, way == Under && i > 3 ? 6f : 40f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Put(One, place);
                        Pad.Stick = new Vector2(along.y, -along.x) * side;
                        yield return For(0.35f);
                        Pad.Held = Act.Jump;
                        yield return For(0.2f);
                        Pad.Held = Act.None;
                        yield return For(0.8f);
                        Pad.Stick = Vector2.zero;
                        yield return Frame();
                        Vector3 now = One.transform.position;
                        Assert.That(Deep.Falls, Is.Zero, $"Out over the edge from {place}, side {side}");
                        Assert.That(now.y, Is.GreaterThan(place.y - 3f), $"Fell from {place}, side {side}: {now}");
                    }
                }
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WhoeverRunsOutWhereTheBridgeWas_IsBackOnTheBank_Hurt()
        {
            yield return Begin();
            Put(One, On(0f, 40f));
            yield return For(0.3f);
            float before = One.Life.Health.Current;
            Pad.Stick = Vector2.up;
            yield return Until(() => Deep.Falls == 1, 6f, "They fall");
            Pad.Stick = Vector2.zero;
            yield return For(0.3f);
            Assert.That(One.transform.position.y, Is.GreaterThan(11f));
            Assert.That(One.Life.Health.Current, Is.LessThan(before));
            Assert.That(One.IsDead, Is.False);
        }

        // ---- whoever is in the way ----

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheGuards_AreNeverACrowd_AndStandOnFirmGround()
        {
            yield return Begin(two: true, guards: true);
            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
            Assert.That(posts.Length, Is.EqualTo(25), "Fifteen groups, and ten beds of flowers");
            foreach (GuardPost post in posts)
            {
                Vector3 there = post.transform.position;
                foreach (GuardPost other in posts)
                {
                    other.enabled = other == post;
                }

                post.Call();
                Put(One, there + Vector3.up * 0.2f);
                Put(Two, there + new Vector3(1.2f, 0.2f, 0f));
                yield return Until(() => post.Arrived, 2f, $"{post.name} comes");
                yield return For(2.5f);
                Assert.That(post.PlannedCount, Is.InRange(2, 5), post.name);
                Assert.That(post.Alive.Count, Is.InRange(1, 4), $"{post.name}, at once");
                foreach (Enemy guard in post.Alive)
                {
                    // The flowers dig and come up elsewhere, on the steps a good way further up or down.
                    float slope = post.name.Contains("Flowers") ? 6f : 3.5f;
                    Assert.That(guard.transform.position.y, Is.EqualTo(there.y).Within(slope), $"{guard.name} of {post.name} at {guard.transform.position}");
                }

                Heal();
                foreach (Enemy guard in post.Alive.ToArray())
                {
                    Object.Destroy(guard.gameObject);
                }
            }
        }

        void Heal()
        {
            foreach (PlayerController player in new[] { One, Two })
            {
                player.Life.Health.Restore();
            }
        }

        // ---- the person with the kite --------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheKite_FliesFromItsMakersHands_ToTheBell()
        {
            yield return Begin(two: true);
            KiteMaker maker = Object.FindObjectsByType<KiteMaker>(FindObjectsSortMode.None).OrderBy(one => one.transform.position.z).First();
            GameObject atTheBell = GameObject.Find("Valley").transform.Find("Kite").gameObject;
            Assert.That(atTheBell.activeSelf, Is.False, "Not yet.");
            Assert.That(maker.HasBegun, Is.False);
            yield return Walk(P(0f, -20f), P(-1f, -16f), P(-6f, -10f));
            yield return Until(() => maker.HasBegun, 1f, "They look up");

            // Nobody has to wait for it.
            Put(Two, On(-9.6f, -4f));
            yield return Walk(P(-13f, 0f), P(-12f, 9f));
            yield return Until(() => maker.KiteFlies, 10f, "It flies");
            yield return Until(() => atTheBell.activeSelf, 8f, "The bell has caught it");
            Assert.That(maker.GetComponentsInChildren<Renderer>().Any(part => part.enabled), Is.False, "They are gone.");
        }

        // ---- the mill ------------------------------------------------------------------------------------------------------

        /// <summary>Waits beside the wheel until a seat comes by at this height, and gets on.</summary>
        IEnumerator Board(PlayerController player, float from, float to, bool left)
        {
            int seat = -1;
            yield return Until(() =>
            {
                seat = Enumerable.Range(0, Mill.Seats).Where(i => Mill.Seat(i).y > from && Mill.Seat(i).y < to && Mill.Seat(i).x < -53f == left).DefaultIfEmpty(-1).First();
                return seat >= 0 && !Mill.Wheel.Throws;
            }, 30f, "A seat comes by");
            Put(player, Mill.Seat(seat));
            yield return Until(() => Mill.Rides(player), 1f, "They stand on it");
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheMill_OneBrakes_TheOtherRidesDown_AndBringsTheCrankHome()
        {
            yield return Begin(two: true);
            Assert.That(Mill.Wheel.Throws, Is.True, "Far too fast to ride.");
            Put(One, Mill.BrakePlace + new Vector3(0f, 0.2f, -1f));
            Put(Two, On(-51f, 56f));
            yield return Until(() => !Mill.Wheel.Throws, 4f, "It slows down");

            yield return Board(Two, 3.5f, 5.6f, left: true);
            yield return Until(() => Two.transform.position.y < -4f, 20f, "Down");
            Assert.That(Deep.Falls, Is.Zero);
            Put(Two, Mill.Crank.Position + new Vector3(0.7f, 0.3f, 0f));
            yield return Until(() => Mill.Crank.Bearer == Two, 2f, "They take it up");

            yield return Board(Two, -4.6f, -2f, left: false);
            yield return Until(() => Two.transform.position.y > 4.8f, 20f, "Up again");
            Assert.That(Mill.Crank.Bearer, Is.EqualTo(Two), "Still in their hands.");
            yield return WalkTo(Pad, Two, new Vector3(-52f, 0f, 52f), 4f);
            yield return WalkTo(Pad, Two, new Vector3(-52f, 0f, 60f), 4f);
            yield return WalkTo(Pad, Two, new Vector3(-56.6f, 0f, 60f), 4f);
            yield return Until(() => Mill.Crank.IsHome, 1f, "It is home");
            Assert.That(Valley.Morning.IsAtRest(0), Is.True);
        }

        /// <summary>On their own feet: from the jetty onto the wheel, off it onto the shoal, and back up the same way.</summary>
        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheWheel_IsBoardedOnFoot_AboveAndBelow()
        {
            yield return Begin();
            Put(One, Mill.BrakePlace + new Vector3(0f, 0.2f, -1f));
            yield return Until(() => !Mill.Wheel.Throws, 4f, "It slows down");
            Put(One, On(-54.2f, 49.7f, 7.5f));
            yield return StepOn(seat => seat.x < -54f && seat.y > 4.9f && seat.y < 5.3f, Vector2.down);
            yield return Until(() => One.transform.position.y < -5.3f && One.transform.position.x > -52.6f, 20f, "Down");
            yield return WalkTo(Pad, One, new Vector3(-51.4f, 0f, 44.2f), 2f);
            Assert.That(One.transform.position.y, Is.EqualTo(-5.3f).Within(0.25f), "On the shoal.");
            yield return WalkTo(Pad, One, new Vector3(-51.6f, 0f, 45.6f), 2f);
            yield return StepOn(seat => seat.x > -51.6f && seat.x < -51f && seat.y < -5.2f, Vector2.up); // it comes along from the right
            yield return Until(() => One.transform.position.y > 4.85f, 20f, "Up again");
            yield return WalkTo(Pad, One, new Vector3(-52f, 0f, 52f), 3f);
            Assert.That(One.transform.position.y, Is.EqualTo(5f).Within(0.2f), "On the jetty.");
            Assert.That(Deep.Falls, Is.Zero);
        }

        IEnumerator StepOn(System.Func<Vector3, bool> comes, Vector2 way)
        {
            yield return Until(() => Enumerable.Range(0, Mill.Seats).Any(i => comes(Mill.Seat(i))), 20f, "A seat comes by");
            Pad.Stick = way;
            yield return Until(() => Mill.Rides(One) && Mathf.Abs(One.transform.position.z - 47.6f) < 0.7f, 1.5f, "They step onto it");
            Pad.Stick = Vector2.zero;
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheMill_Alone_TheBrakeHoldsAWhile_AndNobodyIsStuckBelow()
        {
            yield return Begin();
            Put(One, Mill.BrakePlace + new Vector3(0f, 0.2f, -1f));
            yield return Until(() => !Mill.Wheel.Throws, 4f, "It slows down");
            Put(One, On(-51f, 56f));
            yield return Board(One, 3.5f, 5.6f, left: true);
            yield return Until(() => One.transform.position.y < -4f, 20f, "Down");
            Put(One, Mill.Crank.Position + new Vector3(0.7f, 0.3f, 0f));
            yield return Until(() => Mill.Crank.Bearer == One, 2f, "They take it up");
            yield return For(25f);
            Assert.That(Mill.Wheel.Throws, Is.False, "However long they stay below, the wheel takes them up.");
            yield return Board(One, -4.6f, -2f, left: false);
            yield return Until(() => One.transform.position.y > 4f, 20f, "Up again");
            Put(One, On(-56.6f, 60f, 7.5f));
            yield return Until(() => Mill.Crank.IsHome, 1f, "It is home");
        }

        /// <summary>The owner threw the crank away and couldn't find it again (N247).</summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheCrank_LeftSomewhere_GoesBackToWhereItWasFound_ButNotUnderTheirNose()
        {
            yield return Begin();
            MissingThing crank = Mill.Crank;
            Put(One, crank.Position + new Vector3(0.7f, 0.3f, 0f));
            yield return Until(() => crank.Bearer == One, 2f, "They take it up");
            Put(One, On(-46f, 65f));
            yield return For(0.5f);
            yield return Do(Pad, Act.Light, () => crank.Bearer == null, "Down with it");
            Vector3 lay = crank.Position;
            Assert.That((lay - crank.First).magnitude, Is.GreaterThan(10f));
            yield return For(8f);
            Assert.That((crank.Position - lay).magnitude, Is.LessThan(0.1f), "They stand beside it: it stays.");

            Put(One, On(-46f, 76f));
            yield return For(3f);
            Assert.That((crank.Position - lay).magnitude, Is.LessThan(0.1f), "Not yet");
            yield return Until(() => (crank.Position - crank.First).magnitude < 0.1f, 5f, "It goes back");
            yield return Until(() => !crank.GoesBack && crank.Model.localScale.x > 0.9f, 2f, "It is all there again");
            Put(One, crank.Position + new Vector3(0.7f, 0.3f, 0f));
            yield return Until(() => crank.Bearer == One, 2f, "And can be taken up again");
        }

        // ---- the washing ---------------------------------------------------------------------------------------------------

        static readonly Vector2[] UpWithThePole = { P(66f, 83f), P(61f, 77.5f), P(54f, 73f), P(49f, 72.6f) };

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator ThePole_IsCarriedByTwo_AndTheLineHangsAgain()
        {
            yield return Begin(two: true);
            WashingHome washing = Washing;
            Put(One, washing.HandAt(0));
            Put(Two, washing.HandAt(1));
            yield return Until(() => washing.Bearers == 2, 2f, "Both take it up");
            PlayerController front = (One.transform.position.z < Two.transform.position.z) ? One : Two;
            TestControls lead = front == One ? Keys : Pad, follow = front == One ? Pad : Keys;
            PlayerController rear = front == One ? Two : One;
            int at = 0;
            float began = Time.time;
            for (float t = 0f; t < 30f && washing.Bearers > 0 && at < UpWithThePole.Length; t += Time.deltaTime)
            {
                Vector2 now = P(front.transform.position.x, front.transform.position.z), to = UpWithThePole[at] - now;
                if (to.magnitude < 1.2f)
                {
                    at++;
                    continue;
                }

                // Whoever is behind keeps their end.
                Vector2 behind = now - P(rear.transform.position.x, rear.transform.position.z);
                Vector2 keep = now - behind.normalized * 4.2f - P(rear.transform.position.x, rear.transform.position.z);
                lead.Stick = to.normalized;
                follow.Stick = keep.magnitude > 0.2f ? keep.normalized : Vector2.zero;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            yield return Until(() => washing.Stands, 3f, "It stands");
            Debug.Log($"[Valley] the pole took {Time.time - began:F1} s");
            Assert.That(Valley.Morning.IsAtRest(1), Is.True);
            Assert.That(One.Load, Is.Null);
            Assert.That(Two.Load, Is.Null);
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator ThePole_Alone_IsDraggedUpTheSteps()
        {
            yield return Begin();
            WashingHome washing = Washing;
            // The end nearer to the washing.
            Put(One, washing.HandAt(washing.HandAt(0).z < washing.HandAt(1).z ? 0 : 1));
            yield return Until(() => washing.Bearers == 1, 2f, "They take an end");
            foreach (Vector2 place in UpWithThePole)
            {
                if (washing.Bearers > 0)
                {
                    yield return WalkTo(Pad, One, new Vector3(place.x, 0f, place.y), 9f);
                }
            }

            yield return Until(() => washing.Stands, 3f, "It stands");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ThePole_LeftOnTheWay_GoesBack_AndTheLineLiesInTheGrassUntilItStands()
        {
            yield return Begin();
            WashingHome washing = Washing;
            Assert.That(washing.Broken, Is.EqualTo(1f));
            Put(One, washing.HandAt(1));
            yield return Until(() => washing.Bearers == 1, 2f, "They take an end");
            Vector3 first = washing.HandAt(1);
            yield return WalkTo(Pad, One, new Vector3(66f, 0f, 81f), 6f);
            yield return Do(Pad, Act.Light, () => washing.Bearers == 0, "Down with it");
            Assert.That((washing.HandAt(1) - first).magnitude, Is.GreaterThan(1.5f), "It has come some way");
            Put(One, On(54f, 73f));
            yield return Until(() => washing.GoesBack, 8f, "It goes back");
            yield return Until(() => !washing.GoesBack, 2f, "It is all there again");
            Assert.That((washing.HandAt(1) - first).magnitude, Is.LessThan(1f));
            Assert.That(washing.Broken, Is.EqualTo(1f));
        }

        // ---- the market ----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator SomebodyStandsInTheQueue_WhileTheOtherWatchesOut()
        {
            yield return Begin(two: true);
            Put(One, Market.GuestPlace + Vector3.up * 0.1f);
            Put(Two, On(26f, 101f, 6f));
            yield return For(4f);
            float share = Market.Work.Share;
            Assert.That(share, Is.InRange(0.2f, 0.4f));

            // A blow of their own: nobody queues like that.
            yield return Do(Keys, Act.Light, () => One.IsAttacking, "A cut");
            Assert.That(Market.Work.Share, Is.EqualTo(share).Within(0.03f));
            yield return Until(() => !One.IsAttacking, 1.5f, "It ends");
            Put(One, Market.GuestPlace + Vector3.up * 0.1f);
            yield return Until(() => Market.Work.Done, 14f, "The bread is given");
            Assert.That(Valley.Morning.IsAtRest(2), Is.True);
        }
    }
}
