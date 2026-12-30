using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Enemies;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Highmarch's road can be walked by every one of its ways on the sculpted ground itself: up to the barred gate, down to the
    /// carriers' camp and up again in their lift, over the watch rock, and through the ice cave whose winch opens the gate.
    /// The guards are sent away except where a test is about them.
    /// </summary>
    public class HighmarchTests : HandsOnTests
    {
        static readonly Vector3[] Ramp = { new Vector3(9f, 1.1f, 12.5f), new Vector3(16.5f, 3.2f, 18f), new Vector3(24f, 5.4f, 23.5f), new Vector3(31f, 7.8f, 30f), new Vector3(38f, 10f, 41f) };

        static readonly Vector3[] ToTheTarn =
        {
            new Vector3(33.5f, 10.7f, 47.5f), new Vector3(26f, 12f, 50.6f), new Vector3(18f, 13.2f, 51.6f), new Vector3(11f, 14.2f, 53.6f), new Vector3(4.6f, 14.5f, 62f),
        };

        static readonly Vector3[] OverTheHighBridge =
        {
            new Vector3(7.4f, 15.4f, 70.5f), new Vector3(9f, 16.9f, 76f), new Vector3(13.4f, 18f, 82.6f), new Vector3(22f, 18f, 82.8f), new Vector3(31f, 18f, 83.4f),
        };

        static readonly Vector3[] UpTheStair = { new Vector3(32f, 21.6f, 95f), new Vector3(32f, 25.5f, 107f), new Vector3(32f, 25.5f, 115f) };
        static readonly Vector3[] ThroughTheGate = { new Vector3(32f, 25.5f, 122f), new Vector3(32f, 25.5f, 132f), new Vector3(32f, 25.5f, 141f), new Vector3(32f, 27.6f, 150f) };

        static readonly Vector3[] BeforeTheLevers = { new Vector3(-28.9f, 10f, 100.4f), new Vector3(-21.1f, 10f, 100.4f) };

        CavePassage Cave => Object.FindAnyObjectByType<CavePassage>();
        Winch Winch => Object.FindAnyObjectByType<Winch>();

        static WeakBridge Bridge(string name) => Object.FindObjectsByType<WeakBridge>(FindObjectsSortMode.None).Single(bridge => bridge.name == name);

        IEnumerator Walk(params Vector3[] way)
        {
            foreach (Vector3 place in way)
            {
                yield return WalkTo(Pad, One, place, 6f);
                Assert.That(One.transform.position.y, Is.EqualTo(place.y).Within(0.5f), $"The ground at {place}");
            }
        }

        /// <summary>Runs along a line and jumps wherever the floor ahead is missing.</summary>
        IEnumerator Hop(Vector3 to)
        {
            float held = 0f;
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                Vector3 away = to - One.transform.position;
                away.y = 0f;
                if (away.magnitude < 0.4f)
                {
                    break;
                }

                Vector3 ahead = One.transform.position + away.normalized * 0.55f + Vector3.up;
                bool floor = Physics.Raycast(ahead, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                Pad.Stick = new Vector2(away.x, away.z).normalized;
                held = One.IsGrounded && !floor ? 0.25f : held - Time.deltaTime;
                Pad.Held = held > 0f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            yield return Frame();
            Assert.That(Vector3.Distance(One.transform.position, to), Is.LessThan(1.2f), $"Over the bridge to {to}, at {One.transform.position}");
        }

        IEnumerator Begin(bool guards = false)
        {
            yield return Load("Highmarch");
            MoveDoorsInTheWay.Open();
            if (!guards)
            {
                foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
                {
                    foreach (Enemy guard in post.Alive)
                    {
                        Object.Destroy(guard.gameObject);
                    }

                    Object.Destroy(post);
                }
            }

            yield return For(0.3f);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheHighRoad_LeadsToABarredGate()
        {
            yield return Begin();
            yield return Walk(Ramp);
            yield return Walk(ToTheTarn);
            yield return Walk(OverTheHighBridge);
            yield return Walk(UpTheStair);
            Pad.Stick = Vector2.up;
            yield return For(1.5f);
            Pad.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(120f), "Nobody walks through the barred gate.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheKeepsDoor_IsBarredWhileTheYardIsGuarded_AndThenVisiblyOpens()
        {
            yield return Begin(guards: true);
            var door = Object.FindAnyObjectByType<HighmarchInnerDoor>();
            var back = Object.FindAnyObjectByType<YardDoor>();
            GuardPost yard = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Single(post => post.name == "Yard Guard");
            Assert.That(door.GetComponentsInChildren<MeshRenderer>(true).Concat(back.GetComponentsInChildren<MeshRenderer>(true)).Any(part => part.isPartOfStaticBatch), Is.False,
                "Baked into the still scene they would never be seen to turn.");
            Put(One, new Vector3(32f, 25.6f, 129.6f));
            yield return For(0.6f);
            Assert.That(back.IsShut, Is.True, "It slams behind them.");
            Assert.That(door.IsUnlocked, Is.False);
            Assert.That(door.Angle, Is.Zero);
            yield return Until(() =>
            {
                One.Life.Health.Set(One.Life.Health.Max);
                foreach (Enemy guard in yard.Alive.ToArray())
                {
                    guard.ReceiveHit(new Echo.Combat.HitInfo(9999f, Echo.Combat.AttackKind.Heavy, -1, Vector3.back, 0f));
                }

                return yard.Cleared;
            }, 20f, "The yard is free");
            yield return Until(() => door.IsAjar, 4f, "The front comes ajar");
            Assert.That(door.Angle, Is.GreaterThan(8f));
            yield return Until(() => back.WayClear, 4f, "The back opens");
            Put(One, new Vector3(32f, 27.7f, 149.5f));
            yield return Until(() => door.IsOpen, 5f, "It swings wide for whoever comes");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheCave_IsEnteredThroughTheDark_AndItsWinchOpensTheGate()
        {
            yield return Begin();
            Put(One, new Vector3(-2.4f, 14.5f, 66.5f));
            Color air = RenderSettings.fogColor;
            Pad.Stick = Vector2.up;
            yield return Until(() => Cave.InCave && !Cave.IsPassing, 5f, "The frozen fall's doorway leads in");
            Pad.Stick = Vector2.zero;
            Assert.That(RenderSettings.fogColor, Is.Not.EqualTo(air), "The cave has an air of its own.");
            yield return Walk(new Vector3(-7.6f, 12.8f, 78f), new Vector3(-9.4f, 12.4f, 82f), new Vector3(-15.6f, 11.6f, 87.6f), new Vector3(-19.6f, 10.6f, 91f), new Vector3(-25f, 10f, 97f));
            var show = Object.FindAnyObjectByType<WinchShow>();
            WinchLever[] levers = Object.FindObjectsByType<WinchLever>(FindObjectsSortMode.None).OrderBy(lever => lever.transform.position.x).ToArray();
            for (int stroke = 0; !Winch.IsTurned; stroke++)
            {
                Assert.That(stroke, Is.LessThan(6), "A few strokes are enough for one player.");
                yield return Walk(BeforeTheLevers[stroke % 2]);
                Assert.That(levers[stroke % 2].Glows, Is.True, "The lever that is next glows yellow.");
                Assert.That(levers[1 - stroke % 2].Glows, Is.False, "Never both.");
                Assert.That(show.LoadsDown, Is.EqualTo(Winch.Share >= 0.5f ? 1 : 0), "Half the snow comes down half way.");
                Pad.Stick = Vector2.up;
                yield return For(0.1f);
                Pad.Stick = Vector2.zero;
                float before = Winch.Share;
                float shown = show.Shown;
                yield return Do(Pad, Act.Light, () => Winch.Share > before, "A blow throws the lever");
                yield return For(0.4f);
                Assert.That(show.Shown, Is.GreaterThan(shown), "The weights go up with it.");
            }

            Assert.That(show.LoadsDown, Is.EqualTo(2));

            // The gate takes its time, and the camera with it.
            yield return For(7f);

            yield return Walk(new Vector3(-20.6f, 10f, 100f), new Vector3(-18f, 10f, 103f), new Vector3(-14.4f, 10.9f, 106.2f));
            Pad.Stick = Vector2.right;
            yield return Until(() => !Cave.InCave && !Cave.IsPassing, 6f, "The back door leads out");
            Pad.Stick = Vector2.zero;
            Assert.That(RenderSettings.fogColor, Is.EqualTo(air), "The mountain's air is back.");
            yield return Walk(new Vector3(1.4f, 15.2f, 100.4f), new Vector3(4.6f, 16.3f, 95f), new Vector3(8f, 17.4f, 89.6f), new Vector3(12.4f, 18f, 83.4f), new Vector3(22f, 18f, 82.8f), new Vector3(31f, 18f, 83.4f));
            yield return Walk(UpTheStair);
            yield return Walk(ThroughTheGate);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheCave_WaitsForBothPlayers_AndTakesThemTogether()
        {
            yield return Begin();
            yield return Join();
            Put(One, new Vector3(-2.4f, 14.5f, 70.1f));
            Put(Two, new Vector3(4f, 14.5f, 61f));
            yield return For(1.5f);
            Assert.That(Cave.InCave, Is.False, "One of two waits at the door.");
            Put(Two, new Vector3(-3.6f, 14.5f, 70.1f));
            yield return Until(() => Cave.InCave && !Cave.IsPassing, 4f, "Both go in");
            Assert.That(One.transform.position.z, Is.GreaterThan(72f));
            Assert.That(Two.transform.position.z, Is.GreaterThan(72f));
            yield return For(1f);
            Assert.That(Cave.InCave, Is.True, "They don't come straight out again.");

            // Carried back to a checkpoint out on the road, the air goes with them, and so does the partner.
            Put(One, new Vector3(1.6f, 14.5f, 60f));
            yield return For(0.6f);
            Assert.That(Cave.InCave, Is.False);
            Assert.That(Two.transform.position.z, Is.LessThan(70f), "The camera is shared, so nobody is left in the cave.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheLowRoad_IsHoppedOverItsHoles_AndMeetsTheHighOneAtTheTurn()
        {
            yield return Begin();
            yield return Walk(new Vector3(5f, 0f, 1.6f), new Vector3(10.6f, -1.3f, -1.6f), new Vector3(14.6f, -2.6f, -2.5f));
            yield return Hop(new Vector3(30.4f, -2.6f, 7.7f));
            yield return Walk(new Vector3(36f, -1.2f, 12.5f), new Vector3(41f, 1.8f, 19f), new Vector3(44.2f, 4.8f, 26f), new Vector3(44.6f, 7.9f, 33f), new Vector3(42.4f, 10f, 38.6f), new Vector3(38f, 10f, 41f));
            Assert.That(Bridge("Gorge Bridge").Falls, Is.Zero);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheCamp_IsReachedOverTheWorstBridge_AndLeftInTheLift()
        {
            yield return Begin();
            Put(One, new Vector3(30f, -2.6f, 7f));
            yield return Walk(new Vector3(34.5f, -3.2f, 4.6f), new Vector3(38.6f, -4.6f, -1f), new Vector3(39f, -6f, -7.5f), new Vector3(35.2f, -7.5f, -14.5f));
            yield return Hop(new Vector3(20.6f, -7.5f, -18.4f));
            yield return Walk(new Vector3(17f, -7.5f, -17.4f), new Vector3(8.4f, -7.5f, -16.4f), new Vector3(5f, -7.5f, -13.8f), new Vector3(5f, -7.5f, -11f));
            yield return Until(() => One.transform.position.y > -0.1f, 12f, "The lift goes up");
            yield return For(0.4f);
            yield return Walk(new Vector3(5f, 0f, -6f), new Vector3(3f, 0f, 1f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheWatchRock_IsAShortcutOverWeakBridges()
        {
            yield return Begin();
            Put(One, new Vector3(41.6f, 10f, 43.7f));
            yield return Hop(new Vector3(48.8f, 12.5f, 57.6f));
            yield return Walk(new Vector3(47.8f, 12.5f, 62.6f));
            yield return Hop(new Vector3(34.8f, 18f, 85.4f));
            Assert.That(Bridge("Watch Bridge").Falls + Bridge("Long Bridge").Falls, Is.Zero, "At a run the weak boards hold.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWeakBoard_BreaksUnderWhoeverStandsOnIt_AndTheyAreSetDownOnTheBank()
        {
            yield return Begin();
            WeakBridge bridge = Bridge("High Bridge");
            Put(One, new Vector3(12.6f, 18f, 82.8f));
            yield return For(0.2f);
            yield return Walk(new Vector3(17.8f, 18f, 82.8f));
            float health = One.Life.Health.Current;
            yield return Until(() => bridge.IsBroken(0), 3f, "It gives way");
            yield return Until(() => bridge.Falls == 1, 4f, "They fall");
            yield return For(0.3f);
            Assert.That(One.transform.position.y, Is.EqualTo(18f).Within(0.5f));
            Assert.That(One.transform.position.x, Is.LessThan(14f), "On the side they came from.");
            Assert.That(One.Life.Health.Current, Is.LessThan(health).And.GreaterThan(0f));
            yield return Hop(new Vector3(32f, 18f, 83.2f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator EveryParcel_LiesWhereSomeoneCanStand()
        {
            yield return Begin();
            var parcels = Object.FindAnyObjectByType<LostParcels>();
            Transform[] places = parcels.transform.Cast<Transform>().ToArray();
            Assert.That(places.Length, Is.EqualTo(6));
            int found = 0;
            foreach (Transform place in places)
            {
                Vector3 at = place.position;
                Put(One, at + Vector3.up * 0.2f);
                yield return Until(() => parcels.Found == found + 1, 1.5f, $"The parcel at {at}");
                found++;
                yield return For(0.9f);
                Assert.That(One.IsGrounded, Is.True, $"Solid ground at {at}, now at {One.transform.position}");
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Together_ThePairWindsTheWinch_WhileItsNoiseCallsGuards()
        {
            yield return Begin(guards: true);
            yield return Join();
            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
            GuardPost[] relief = posts.Where(post => post.name.Contains("Relief")).OrderBy(post => post.name).ToArray();
            foreach (GuardPost post in posts.Where(post => !post.name.Contains("Relief")))
            {
                foreach (Enemy guard in post.Alive)
                {
                    Object.Destroy(guard.gameObject);
                }

                Object.Destroy(post);
            }

            Put(One, BeforeTheLevers[0]);
            Put(Two, BeforeTheLevers[1]);
            yield return Until(() => !Winch.IsFrozen, 4f, "The ice melts with the hall free");
            Assert.That(relief.Length, Is.EqualTo(2));
            Assert.That(relief.Sum(post => post.Alive.Count), Is.Zero);
            var called = new List<string>();
            for (int stroke = 0; stroke < 60 && !Winch.IsTurned; stroke++)
            {
                float before = Winch.Share;
                yield return Tap(stroke % 2 == 0 ? Keys : Pad, Act.Light, () => Winch.Share > before, 2f, $"Stroke {stroke + 1}");
                foreach (Enemy guard in relief.SelectMany(post => post.Alive).Where(guard => guard != null))
                {
                    // They do come; here they are only counted.
                    called.Add(guard.name);
                    Object.Destroy(guard.gameObject);
                }

                yield return For(0.25f);
            }

            Assert.That(Winch.IsTurned, Is.True);
            Assert.That(called.Count, Is.EqualTo(8), "Both reliefs came.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Guards_StandInTheirPlaces_AndLeaveTheLandingInPeace()
        {
            yield return GuardsStand(1, 25);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Together_MoreGuardsStandInTheirPlaces()
        {
            yield return GuardsStand(2, 30, minPlanned: 48, maxPerPost: 5);
        }

        IEnumerator GuardsStand(int players, int atLeast, int minPlanned = 0, int maxPerPost = 99)
        {
            yield return Begin(guards: true);
            if (players == 2)
            {
                yield return Join();
            }

            GuardPost[] posts = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None);
            Assert.That(posts.Sum(post => post.Alive.Count), Is.GreaterThanOrEqualTo(atLeast));
            if (minPlanned > 0)
            {
                Assert.That(posts.Sum(post => post.PlannedCount), Is.GreaterThanOrEqualTo(minPlanned), "Two players still face more total guards across staggered waves.");
            }

            foreach (GuardPost post in posts)
            {
                Assert.That(post.Alive.Count, Is.LessThanOrEqualTo(maxPerPost), $"{post.name} must not swarm players simultaneously.");
            }
            foreach (Enemy guard in posts.SelectMany(post => post.Alive))
            {
                bool clear = Physics.OverlapSphere(guard.transform.position + Vector3.up, 0.4f, ~0, QueryTriggerInteraction.Ignore).All(thing => thing.GetComponentInParent<Enemy>() != null);
                Assert.That(clear, Is.True, $"{guard.name} at {guard.transform.position} stands free of walls and goods");
            }

            foreach (GuardPost post in posts)
            {
                foreach (Enemy guard in post.Alive)
                {
                    float step = Mathf.Abs(guard.transform.position.y - post.transform.position.y);
                    float away = Vector3.Distance(guard.transform.position, post.transform.position);
                    Assert.That(step, Is.LessThan(0.6f + away * 0.3f), $"{post.name}: the {guard.name} at {guard.transform.position} can be walked up to");
                }
            }

            Vector3[] before = posts.SelectMany(post => post.Alive).Select(guard => guard.transform.position).ToArray();
            yield return For(3f);
            Vector3[] after = posts.SelectMany(post => post.Alive).Select(guard => guard.transform.position).ToArray();
            Assert.That(after.Length, Is.EqualTo(before.Length), "None of them fell off the mountain.");
            for (int i = 0; i < before.Length; i++)
            {
                Assert.That(Vector3.Distance(before[i], after[i]), Is.LessThan(1.5f), $"The guard at {before[i]} stays there");
                Assert.That(Vector3.Distance(after[i], One.transform.position), Is.GreaterThan(14f), "The landing is safe.");
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WhoeverLeapsOffTheRoad_StandsOnItAgain()
        {
            yield return Begin();
            CliffEdge edge = Object.FindAnyObjectByType<CliffEdge>();
            Assert.That(edge.Pieces, Is.GreaterThan(100), "There are open edges.");
            Vector3 start = One.transform.position;
            foreach ((Vector3 from, Vector2 way) in new[]
            {
                (new Vector3(0f, 0f, 3f), new Vector2(0f, -1f)), (new Vector3(0f, 0f, 3f), new Vector2(-1f, 0f)), (new Vector3(20f, 4.3f, 20.6f), new Vector2(0.6f, -0.8f)), (new Vector3(20f, 4.3f, 20.6f), new Vector2(-0.6f, 0.8f)),
                (new Vector3(18f, -2.6f, -0.5f), new Vector2(0.55f, -0.83f)), (new Vector3(38.4f, 10f, 41f), new Vector2(0f, 1f)), (new Vector3(22f, 12.6f, 51f), new Vector2(0f, 1f)), (new Vector3(22f, 12.6f, 51f), new Vector2(0f, -1f)),
                (new Vector3(1.6f, 14.5f, 60f), new Vector2(-1f, 0f)), (new Vector3(16f, 18f, 82.8f), new Vector2(0f, -1f)), (new Vector3(16f, 18f, 82.8f), new Vector2(0f, 1f)), (new Vector3(32f, 25.5f, 112f), new Vector2(-1f, 0f)),
                (new Vector3(14f, -7.5f, -22f), new Vector2(0f, -1f)), (new Vector3(14f, -7.5f, -22f), new Vector2(-1f, -0.3f)), (new Vector3(39f, -6f, -7.5f), new Vector2(-1f, 0f)), (new Vector3(50f, 12.5f, 58f), new Vector2(0f, -1f)),
                (new Vector3(50f, 12.5f, 58f), new Vector2(1f, 0f)), (new Vector3(1.4f, 15.2f, 100.4f), new Vector2(0.8f, 0.6f)), (new Vector3(32f, 25.5f, 134f), new Vector2(-1f, 0f)), (new Vector3(5f, 0f, -7f), new Vector2(0f, -1f)),
            })
            {
                Put(One, from);
                yield return For(0.2f);
                for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                {
                    Pad.Stick = way;
                    Pad.Held = Mathf.Repeat(t, 0.8f) > 0.4f ? Act.Jump : Act.None;
                    yield return Frame();
                }

                Pad.Stick = Vector2.zero;
                Pad.Held = Act.None;
                yield return Until(() => One.IsGrounded && (One.transform.position.y > from.y - 8f || One.Life.Health.Current < One.Life.Health.Max
                    || (One.transform.position - start).magnitude < 8f), 4f, // fell until nothing was left: whole again, at the beginning
                     $"From {from} toward {way} to {One.transform.position}");
                Assert.That(One.IsDead, Is.False);
                One.Life.Health.Set(One.Life.Health.Max);
            }
        }
    }
}
