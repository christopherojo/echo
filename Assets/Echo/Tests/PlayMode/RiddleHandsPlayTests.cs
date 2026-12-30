using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Valley;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The riddles from the Buried Pass to the Old Capital with three and four: each of them is wanted somewhere, and it goes on once they are there.</summary>
    public class RiddleHandsPlayTests : PartyHands
    {
        static readonly Vector3 West = new Vector3(-59.4f, 13f, 55f), East = new Vector3(-37.4f, 13f, 55f);

        static T The<T>() where T : Object => Object.FindAnyObjectByType<T>();

        /// <summary>So many in a stage whose guards never come.</summary>
        IEnumerator Arrive(string scene, int players)
        {
            yield return LoadFor(scene, players);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            SendGuardsAway();
            yield return AllFor(0.2f);
        }

        /// <summary>The highest ground there below this height that isn't somebody.</summary>
        static Vector3 On(float x, float z, float from)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, from, z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore)
                .Where(hit => !(hit.collider is CharacterController) && hit.normal.y > 0.5f).ToArray();
            Assert.That(hits, Is.Not.Empty, $"Ground at ({x}, {z})");
            return hits.OrderByDescending(hit => hit.point.y).First().point + Vector3.up * 0.05f;
        }

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
            {
                player.Life.Health.Set(player.Life.Health.Max);
            }
        }

        string Everybody => string.Join("; ", Party.Players.Select(State));

        // ---- the Buried Pass -------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWagon_WantsTwoInItsLee()
        {
            yield return Arrive(SceneNames.BuriedPass, 3);
            var wagon = The<GaleWagon>();
            GaleRoad road = wagon.Gale;

            IEnumerator Stay(float seconds, float second)
            {
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    Heal();
                    Put(Player(0), road.At(road.Wagon - 3.6f, out _) + Vector3.up * 0.2f);
                    Put(Player(1), road.At(road.Wagon - second, out _) + Vector3.up * 0.2f);
                    Put(Player(2), road.At(road.Wagon - 10.5f, out _) + Vector3.up * 0.2f);
                    yield return AllFrame();
                }
            }

            // Some way up, and without anything that knocks it back.
            The<GaleSnowballs>().enabled = false;
            yield return Stay(5f, 5f);
            yield return Stay(0.2f, 9f);
            Assert.That(wagon.PushersWanted, Is.EqualTo(2));
            Assert.That(wagon.Pushers, Is.EqualTo(1));
            float stood = road.Wagon;
            yield return Stay(1.5f, 9f);
            Assert.That(road.Wagon, Is.EqualTo(stood).Within(0.01f), "One alone only keeps it there.");
            yield return Stay(1.5f, 5f);
            Assert.That(wagon.Pushers, Is.EqualTo(2));
            Assert.That(road.Wagon, Is.GreaterThan(stood + 1f), "Two push it.");
        }

        // ---- Ashforge --------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TwoValves_HardenTheWayToWhereBothChannelsMeet()
        {
            yield return Arrive(SceneNames.Ashforge, 3);
            The<LavaColumns>().enabled = false;
            var slag = The<SlagField>();
            slag.SetDone(1);
            Vector3 one = slag.Valve(1), two = slag.Valve(2);
            Put(Player(0), On(one.x - 1f, one.z - 0.6f, 4f));
            Put(Player(1), On(one.x + 0.4f, one.z - 1f, 4f));
            Put(Player(2), On(one.x - 0.4f, one.z - 1.4f, 4f));
            yield return AllUntil(() => slag.IsHeld(1), 1f, $"They are at the valve: {Everybody}");
            yield return AllFor(0.7f);
            float solid = 0f;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                yield return AllFrame();
                solid += slag.Work.IsSolid(2) ? Time.deltaTime : 0f;
            }

            Assert.That(solid, Is.InRange(0.2f, 1.7f), "It only spits.");
            Assert.That(slag.Work.IsSolid(0), Is.True, "They can go back.");

            Put(Player(1), On(two.x - 1f, two.z - 0.6f, 4f));
            yield return AllUntil(() => slag.IsHeld(2) && slag.Work.IsSolid(2) && slag.Work.IsSolid(3), 1f, "Both together");
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                yield return AllFrame();
                Assert.That(slag.Work.IsSolid(2) && slag.Work.IsSolid(3), Is.True, "and it stays");
            }
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator TheLadle_RunsOnlyWhileTheOthersHoldTheTap_AndThenTheMould()
        {
            yield return Arrive(SceneNames.Ashforge, 4);
            var yard = The<CastingYard>();
            LadleRing ring = yard.Ring;

            // Two at the ladle, sending it where it is wanted; the others where they are put.
            IEnumerator Drive(System.Func<float> to, System.Func<bool> done, float most, string what)
            {
                yield return AllUntil(() =>
                {
                    Heal();
                    SendGuardsAway();
                    float left = Mathf.DeltaAngle(ring.Bearing, to()), off = Mathf.Abs(left);
                    if (Mathf.Abs(ring.Spin) < 4f && off > 15f && ring.PouringInto < 0)
                    {
                        ring.Strike(Mathf.Sign(left) * (off < 26f ? 0.02f : 1f), off > 95f);
                    }

                    return done();
                }, most, $"{what}: {Everybody}");
            }

            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), On(53f + i, 92f - 0.5f * i, 14f));
            }

            const float tap = 90f;
            float waited = 0f;
            yield return Drive(() => tap, () => (waited += ring.Spin == 0f && Mathf.Abs(Mathf.DeltaAngle(ring.Bearing, tap)) < 1f ? Time.deltaTime : 0f) > 2f, 40f, "It hangs under the tap");
            Assert.That(yard.Hands.Wanted, Is.EqualTo(2));
            Assert.That(ring.Metal, Is.Zero, "Nobody opens it.");

            Put(Player(2), yard.HandsAt[0]);
            yield return AllFor(1f);
            Assert.That(yard.Hands.Held, Is.EqualTo(1), Everybody);
            Assert.That(ring.Metal, Is.Zero, "One isn't enough.");
            Put(Player(3), yard.HandsAt[1]);
            yield return AllUntil(() => ring.Metal >= 1f, 5f, $"It fills: {Everybody}");
            yield return AllFrame();
            yield return AllFrame();
            Assert.That(yard.Hands.Held, Is.Zero, "Now they are wanted over there.");

            waited = 0f;
            yield return Drive(() =>
            {
                // Should it spill on its way, they fill it once more.
                for (int i = 0; i < 2 && ring.Metal < 1f; i++)
                {
                    Put(Player(2 + i), yard.HandsAt[i]);
                }

                return ring.Metal < 1f ? tap : ring.RightBearing;
            }, () => (waited += ring.Spin == 0f && Mathf.Abs(Mathf.DeltaAngle(ring.Bearing, ring.RightBearing)) < 1f ? Time.deltaTime : 0f) > 2f, 40f, "It hangs over the mould");
            Assert.That(ring.PouringInto, Is.EqualTo(-1), "It waits for them.");
            Put(Player(2), yard.HandsAt[0]);
            Put(Player(3), yard.HandsAt[1]);
            yield return AllUntil(() => ring.Poured == 1, 6f, $"It pours: {Everybody}");
        }

        // ---- Fenlight --------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator AWheel_WantsTwo_AndOneKeepsIt()
        {
            yield return Arrive(SceneNames.Fenlight, 3);
            var lagoon = The<Lagoon>();
            Put(Player(0), On(-8.2f, 100f, 6f));
            Put(Player(1), On(0f, 99.6f, 6f));
            Put(Player(2), On(1.6f, 99.2f, 6f));
            yield return AllFor(2f);
            Assert.That(lagoon.HandsAt(0).Wanted, Is.EqualTo(2));
            Assert.That(lagoon.HandsAt(0).Held, Is.EqualTo(1), Everybody);
            Assert.That(lagoon.Work.Turned(0), Is.Zero, "Too heavy for one of them");
            Put(Player(1), On(-7.2f, 100.2f, 6f));
            yield return AllUntil(() => lagoon.Work.Turned(0) >= 1f, 6f, $"Two turn it: {Everybody}");
            Put(Player(1), On(0f, 99.6f, 6f));
            yield return AllFor(lagoon.Work.Hold + 2f);
            Assert.That(lagoon.Work.Turned(0), Is.EqualTo(1f), "One keeps it, and the others go ahead.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheLantern_GoesRound_OrItGoesOut()
        {
            yield return Arrive(SceneNames.Fenlight, 3);
            var light = The<Flame>();
            Vector3 shrine = GameObject.Find("Shrine").transform.position;
            Put(Player(1), On(6.4f, 11.4f, 6f));
            Put(Player(2), On(9.6f, 21.6f, 6f));
            Put(Player(0), On(shrine.x, shrine.z - 2.2f, 6f));
            yield return AllUntil(() => light.Bearer == Player(0), 4f, $"Whoever stands at the fire takes it: {Everybody}");
            Assert.That(light.Work.GoesRound, Is.True);

            // Away from the fire: beside it, it burns as well as ever.
            Put(Player(0), On(8.6f, 17f, 6f));
            yield return AllFor(3f);
            Assert.That(light.Work.Life, Is.LessThan(0.8f));
            Assert.That(light.Work.HasHadIt(0), Is.True);
            Assert.That(light.Work.HasHadIt(1), Is.False);
            float burnt = light.Work.Life;
            Hands[0].Stick = new Vector2(6.4f - 8.6f, 11.4f - 17f).normalized;
            yield return AllFrame();
            Hands[0].Held = Act.Light;
            yield return AllFor(0.06f);
            Hands[0].Held = Act.None;
            Hands[0].Stick = Vector2.zero;
            yield return AllUntil(() => light.Bearer == Player(1), 3f, $"The next one catches it: {Everybody}");
            Assert.That(light.Work.Life, Is.GreaterThan(burnt), "In fresh hands it burns well again.");

            yield return AllUntil(() => light.Work.Losses > 0, 14f, "Kept too long, it goes out");
            Assert.That(light.Bearer, Is.Null);
        }

        // ---- the Lost Valley -------------------------------------------------------------------------------------------------

        IEnumerator IntoTheValley(int players)
        {
            yield return Arrive(SceneNames.LostValley, players);
            // The Hounds have their own tests: here the hill is only ground.
            The<HoundsCourt>().enabled = false;
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator ThePole_WaitsUntilTheThirdHoldsTheLineUp()
        {
            yield return IntoTheValley(3);
            var washing = The<WashingHome>();
            Put(Player(0), washing.HandAt(0));
            Put(Player(1), washing.HandAt(1));
            Put(Player(2), washing.HandAt(1) + new Vector3(1.8f, 0.3f, 1.8f));
            yield return AllUntil(() => washing.Bearers == 2, 3f, $"Two take it up: {Everybody}");
            Assert.That(washing.Lifting.Wanted, Is.EqualTo(1));
            int lead = Player(0).transform.position.z < Player(1).transform.position.z ? 0 : 1;
            PlayerController front = Player(lead), rear = Player(1 - lead), third = Player(2);
            Vector2[] way = { new Vector2(66f, 83f), new Vector2(61f, 77.5f), new Vector2(54f, 73f), new Vector2(49f, 72.6f) };
            int at = 0;
            for (float t = 0f; t < 40f && washing.Bearers > 0 && at < way.Length; t += Time.deltaTime)
            {
                Vector2 now = new Vector2(front.transform.position.x, front.transform.position.z), to = way[at] - now;
                if (to.magnitude < 1.2f)
                {
                    at++;
                    continue;
                }

                Vector2 back = new Vector2(rear.transform.position.x, rear.transform.position.z), behind = (now - back).normalized;
                Vector2 keep = now - behind * 4.2f - back;
                Hands[lead].Stick = to.normalized;
                Hands[1 - lead].Stick = keep.magnitude > 0.2f ? keep.normalized : Vector2.zero;
                if ((third.transform.position - rear.transform.position).magnitude > 7f)
                {
                    // On the way they have just come.
                    Put(third, rear.transform.position - new Vector3(behind.x, 0f, behind.y) * 1.8f + Vector3.up * 0.3f);
                }

                yield return AllFrame();
            }

            Hands[0].Stick = Hands[1].Stick = Vector2.zero;
            yield return AllFor(1.5f);
            Assert.That(washing.Bearers, Is.EqualTo(2), Everybody);
            Assert.That(washing.Stands, Is.False, "The line lies in the grass, and nothing can be put under it.");
            Put(third, washing.LiftAt(0));
            yield return AllUntil(() => washing.Stands, 4f, $"It stands: {Everybody}");
            Assert.That(washing.Broken, Is.Zero.Within(0.01f));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCrank_IsStuckUntilSomebodyLiftsTheSeat()
        {
            yield return IntoTheValley(3);
            var mill = The<MillHome>();
            Put(Player(0), mill.BrakePlace + new Vector3(0f, 0.2f, -1f));
            Put(Player(1), mill.Crank.Position + new Vector3(0.7f, 0.3f, 0f));
            Put(Player(2), mill.BrakePlace + new Vector3(1.4f, 0.2f, -1f));
            yield return AllFor(2.5f);
            Assert.That(mill.Crank.Bearer, Is.Null);
            Assert.That(mill.Lifting.Wanted, Is.EqualTo(1));
            Assert.That(mill.Lifting.Held, Is.Zero, Everybody);
            Put(Player(2), mill.LiftAt + Vector3.up * 0.2f);
            yield return AllUntil(() => mill.Crank.Bearer != null, 4f, $"One lifts, another takes it: {Everybody}");
            Assert.That(mill.Crank.Bearer, Is.EqualTo(Player(1)));
            Put(Player(2), mill.BrakePlace + new Vector3(1.4f, 0.2f, -1f));
            yield return AllFor(1f);
            Assert.That(mill.Crank.Bearer, Is.EqualTo(Player(1)), "Once they have it nobody has to stay there.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EachOfThree_StandsForOneGuest()
        {
            yield return IntoTheValley(3);
            var market = The<MarketHome>();
            Put(Player(0), market.PlaceOf(0) + Vector3.up * 0.1f);
            Put(Player(1), On(26f, 101f, 6f));
            Put(Player(2), On(27.4f, 101f, 6f));
            yield return AllUntil(() => market.Queue.Served == 1, 11f, $"The first has their bread: {Everybody}");
            Assert.That(market.Work.Done, Is.False);
            Put(Player(0), market.PlaceOf(1) + Vector3.up * 0.1f);
            yield return AllFor(8f);
            Assert.That(market.Queue.Served, Is.EqualTo(1), "They have had their turn.");
            Put(Player(0), On(26f, 101f, 6f));
            Put(Player(1), market.PlaceOf(1) + Vector3.up * 0.1f);
            Put(Player(2), market.PlaceOf(2) + Vector3.up * 0.1f);
            yield return AllUntil(() => market.Work.Done, 11f, $"The others both at once: {Everybody}");
            Assert.That(The<ValleyMorning>().Morning.IsAtRest(2), Is.True);
        }

        // ---- the Old Capital -------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheKnot_GivesOnlyToTwoByTurns([Values(3, 4)] int players)
        {
            yield return Arrive("OldCapital", players);
            var scales = The<CapitalScales>();
            ScaleKnot knot = Object.FindObjectsByType<ScaleKnot>(FindObjectsSortMode.None).OrderBy(one => one.transform.position.x).First();

            // Three on one side are weight enough, and still nothing gives.
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), (i == 0 ? West : East) + new Vector3(i * 1.5f, i == 0 ? 0f : 0.1f, 0f));
            }

            yield return AllUntil(() => scales.Reaches(0), 8f, $"One rises: {Everybody}");
            bool Strike(int who)
            {
                int before = scales.Rules.Strands(0);
                knot.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: who));
                return scales.Rules.Strands(0) < before;
            }

            yield return AllFrame();
            Assert.That(scales.TakesTurns, Is.True);
            Assert.That(Strike(0), Is.True);
            yield return AllFrame();
            Assert.That(scales.LastAt(0), Is.EqualTo(Player(0).Color));
            Assert.That(Strike(0), Is.False, "It has drawn tight against them.");

            // Two up there, the others below among guests.
            Put(Player(1), West + new Vector3(1.5f, scales.Rules.Rise(0) + 0.1f, 0f));
            Enemy guard = Resources.FindObjectsOfTypeAll<Enemy>().First(one => one.name == "Wayguard" && !one.gameObject.scene.IsValid());
            var guests = new List<Enemy>();
            for (int i = 0; i < 2; i++)
            {
                guests.Add(Object.Instantiate(guard, East + new Vector3(i * 3f - 1.5f, scales.Rules.Rise(1) + 0.1f, -3f), Quaternion.identity));
            }

            yield return AllFor(1f);
            yield return AllUntil(() =>
            {
                Heal();
                return scales.Reaches(0);
            }, 8f, $"The guests are heavy enough: {Everybody}");
            for (int i = 0; scales.Rules.Strands(0) > 0; i++)
            {
                Heal();
                Assert.That(Strike((i + 1) % 2), Is.True, $"Strand {i}, rise {scales.Rules.Rise(0):F2}");
                yield return AllFrame();
            }

            guests.ForEach(guest => Object.Destroy(guest.gameObject));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheFinger_StaysUpOnlyWhileTheOthersHoldIt([Values(3, 4)] int players)
        {
            yield return Arrive("OldCapital", players);
            var hand = The<CapitalHand>();
            var isle = The<CapitalIsle>();
            isle.LoosenNext();
            isle.LoosenNext();
            yield return AllFor(7f);
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), hand.Well + new Vector3(4f + 1.2f * i, 0f, 0f));
            }

            yield return AllFor(0.2f);
            yield return AllUntil(() => !isle.Look.Holds, 16f, "The camera comes back");
            while (hand.Hand.PillarLeft > 0)
            {
                hand.Hand.StrikePillar(0);
            }

            yield return AllFor(3f);
            Assert.That(hand.Keepers.Wanted, Is.EqualTo(players - 2));
            Assert.That(hand.Hand.IsBare(0), Is.False, "It holds on.");

            // Whoever is in the water is no help up here.
            Put(Player(0), hand.Well);
            yield return AllUntil(() => hand.Turns.Below == 0, 3f, $"The first goes into the water: {Everybody}");
            Put(Player(0), hand.KeeperAt(0));
            yield return AllFor(0.3f);
            Assert.That(hand.Turns.Below, Is.Zero);
            Assert.That(hand.Keepers.Held, Is.Zero);
            Put(Player(0), hand.Well + Vector3.back * 4f);

            for (int i = 2; i < players; i++)
            {
                Put(Player(i), hand.KeeperAt(i - 2));
            }

            yield return AllUntil(() => hand.Hand.IsBare(0), 4f, $"They keep it up: {Everybody}");
            Assert.That(hand.Keepers.HolderOf(0), Is.EqualTo(Player(2)));
            Put(Player(2), hand.Well + new Vector3(5f, 0f, -2f));
            yield return AllFor(0.6f);
            Assert.That(hand.Hand.StrikeRing(0), Is.False, "It comes down again.");
            Put(Player(2), hand.KeeperAt(0));
            yield return AllUntil(() => hand.Hand.IsBare(0), 4f, "And up");
            while (hand.Hand.Turn == 0)
            {
                Assert.That(hand.Hand.StrikeRing(0), Is.True);
            }

            yield return AllFor(0.2f);
            Assert.That(hand.Keepers.Wanted, Is.Zero, "The next pillar first");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator OverTheLake_NoneOfFourSeesThemselves()
        {
            yield return Arrive("OldCapital", 4);
            var isle = The<CapitalIsle>();
            for (int i = 0; i < 3; i++)
            {
                isle.LoosenNext();
            }

            yield return AllUntil(() => isle.IsDown, 14f, "The isle is down");
            yield return AllFor(3f);
            var night = The<NightWalk>();
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), new Vector3(-20.6f + 1.4f * i, 0f, 146f));
            }

            yield return AllFor(1.5f);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(night.ShowsOther(i), Is.True, $"Player {i + 1}");
                Assert.That(Player(i).GetComponentsInChildren<SkinnedMeshRenderer>().All(part => part.gameObject.layer == CapitalLayers.NotMirrored), Is.True, $"Player {i + 1}");
            }

            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), new Vector3(1.4f * i, 1f, 192f));
            }

            yield return AllFor(1f);
            Assert.That(Enumerable.Range(0, 4).Any(night.ShowsOther), Is.False, "In the hall one's reflection is one's own again");
        }
    }
}
