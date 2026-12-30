using System.Collections;
using Echo.Combat;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>The bridge in Awakening whose floor is missing: nobody gets over it until the lever that glows yellow has been struck often enough.</summary>
    public class BridgeWinchTests : PartyHands
    {
        BridgeWinch _bridge;

        IEnumerator Begin(int players)
        {
            yield return LoadFor(SceneNames.Awakening, players);
            _bridge = Object.FindAnyObjectByType<BridgeWinch>();
            Assert.That(_bridge, Is.Not.Null, "Built into the scene.");
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), At(0.4f + 1.1f * i, -3.4f));
            }

            yield return AllFor(0.3f);
        }

        /// <summary>From the near edge: so far to the right, and so far along the bridge.</summary>
        Vector3 At(float across, float along) => _bridge.transform.TransformPoint(new Vector3(across, 0f, along));

        Vector3 Local(PlayerController player) => _bridge.transform.InverseTransformPoint(player.transform.position);

        /// <summary>One of them strikes the lever with their own sword until it counts.</summary>
        IEnumerator Strike(int who)
        {
            int before = _bridge.Done;
            Assert.That(_bridge.Lever.Glows, Is.True, $"Before blow {before + 1} it glows.");
            Put(Player(who), At(-2.75f, -3.2f));
            Hands[who].Stick = Vector2.up;
            yield return AllFor(0.12f);
            Hands[who].Stick = Vector2.zero;
            yield return AllFrame();
            int frame = 0;
            yield return AllUntil(() =>
            {
                Hands[who].Held = _bridge.Done == before && frame++ % 8 < 4 ? Act.Light : Act.None;
                return _bridge.Done > before;
            }, 3f, $"Blow {before + 1} (at {Local(Player(who))} from the edge)");
            Hands[who].Held = Act.None;
            Assert.That(_bridge.Done, Is.EqualTo(before + 1));
            Assert.That(_bridge.Lever.Glows, Is.False, "It goes out at the very blow.");
            yield return AllFor(0.1f);
            Put(Player(who), At(0.4f + 1.1f * who, -3.4f));
        }

        /// <summary>With the stick along the bridge, rolling and jumping; that is as far as they get.</summary>
        IEnumerator Push(float across, float edge)
        {
            Put(One, At(across, edge - 1.4f));
            Vector3 way = _bridge.transform.forward;
            float furthest = float.NegativeInfinity;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                Hands[0].Stick = new Vector2(way.x, way.z).normalized;
                Hands[0].Held = t % 1.2f < 0.1f ? Act.Jump : t % 1.2f > 0.6f && t % 1.2f < 0.7f ? Act.Roll : Act.None;
                yield return AllFrame();
                furthest = Mathf.Max(furthest, Local(One).z);
                Assert.That(Local(One).y, Is.GreaterThan(-0.5f), "And nobody falls in.");
            }

            Hands[0].Stick = Vector2.zero;
            Hands[0].Held = Act.None;
            yield return AllFrame();
            Assert.That(furthest, Is.LessThan(edge + 0.1f), $"At {across} m from the middle nobody gets past the edge at {edge:F1}.");
            Assert.That(furthest, Is.GreaterThan(edge - 1.2f), $"At {across} m from the middle they do get up to it.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Before_NobodyGetsPastTheEdge()
        {
            yield return Begin(1);
            foreach (float across in new[] { -1.2f, 0f, 1.6f, 2.9f })
            {
                yield return Push(across, 0f);
            }

            Assert.That(_bridge.Done, Is.Zero);
            Assert.That(_bridge.Out, Is.Zero);
            Assert.That(_bridge.Lever.Glows, Is.True, "It waits all the time.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ThreeBlows_BringItOut_AndTheWayIsOpen([Values(1, 2, 4)] int players)
        {
            yield return Begin(players);
            for (int blow = 1; blow <= 3; blow++)
            {
                yield return Strike((blow - 1) % players);
                yield return AllUntil(() => _bridge.Out >= blow / 3f - 0.0001f, 3f, $"What blow {blow} brings");
                yield return AllFrame();
                Assert.That(_bridge.IsOut, Is.EqualTo(blow == 3));
                Assert.That(_bridge.Lever.Glows, Is.EqualTo(blow < 3), $"After blow {blow}");
                if (blow == 2 && players == 1)
                {
                    yield return Push(0.6f, 3.5f * 2f / 3f);
                    Put(One, At(0.4f, -3.4f));
                }
            }

            Assert.That(((IRiddle)_bridge).IsSolved, Is.True);
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), At(0f, -1.5f));
                yield return AllFrame();
                float lowest = 0f;
                Vector3 there = At(0f, 5f);
                Vector2 Away(PlayerController player) => new Vector2(there.x - player.transform.position.x, there.z - player.transform.position.z);
                yield return AllUntil(() =>
                {
                    Hands[i].Stick = Away(Player(i)).normalized;
                    lowest = Mathf.Min(lowest, Local(Player(i)).y);
                    return Away(Player(i)).magnitude < 0.6f;
                }, 5f, $"Player {i + 1} walks over it (at {Local(Player(i))} from the edge)");
                Hands[i].Stick = Vector2.zero;
                Assert.That(lowest, Is.GreaterThan(-0.3f), "On the planks.");
                Put(Player(i), At(-2f + 1.2f * i, 7f));
                yield return AllFrame();
            }
        }

        /// <summary>A blow that comes while the planks still run is no blow.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator WhileItMoves_TheLeverIsDown()
        {
            yield return Begin(1);
            var blow = new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f);
            _bridge.Lever.ReceiveHit(blow);
            Assert.That(_bridge.Done, Is.EqualTo(1));
            Assert.That(_bridge.Lever.IsDown, Is.True);
            yield return AllFor(0.3f);
            _bridge.Lever.ReceiveHit(blow);
            Assert.That(_bridge.Done, Is.EqualTo(1));
            yield return AllUntil(() => _bridge.Lever.Glows, 3f, "Then it glows again");
            Assert.That(_bridge.Lever.IsDown, Is.False);
        }

        /// <summary>The testing page's way past it (<see cref="IRiddle"/>): nobody is moved, and all of it comes.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator ItCanBeSolved()
        {
            yield return Begin(2);
            Vector3 stood = One.transform.position;
            IRiddle riddle = _bridge;
            Assert.That(riddle.IsSolved, Is.False);
            riddle.Solve();
            Assert.That(riddle.IsSolved, Is.True);
            Assert.That(_bridge.Lever.Glows, Is.False);
            Assert.That(_bridge.IsOut, Is.False, "One sees it come.");
            yield return AllUntil(() => _bridge.IsOut, 6f, "All of it comes");
            Assert.That(Vector3.Distance(One.transform.position, stood), Is.LessThan(0.5f));
            yield return WalkTo(Keys, One, At(0f, -1f));
            yield return WalkTo(Keys, One, At(0f, 5f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AfterAWipe_ItIsStillThere()
        {
            yield return Begin(1);
            _bridge.Lever.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f));
            yield return AllUntil(() => _bridge.Lever.Glows, 3f, "A third of it is there");
            yield return AllUntil(() =>
            {
                One.ReceiveHit(new IncomingHit(5000f, Vector3.back, 0f));
                return One.IsDead;
            }, 6f, "They fall");
            yield return AllUntil(() => !One.IsDead, 12f, "Back on their feet");
            Assert.That(_bridge.Done, Is.EqualTo(1));
            Assert.That(_bridge.Out, Is.EqualTo(1f / 3f).Within(0.001f));
            Assert.That(_bridge.Lever.Glows, Is.True, "And the rest still wants to be struck.");
        }

        /// <summary>From an old save, that knows nothing of it, somebody may stand behind it.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverIsAcrossAlready_FindsItOut()
        {
            yield return Begin(1);
            Put(One, At(0f, 7.6f));
            yield return AllFor(0.2f);
            Assert.That(_bridge.IsOut, Is.True);
            yield return WalkTo(Keys, One, At(0f, -1f), 6f);
        }
    }
}
