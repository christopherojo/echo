using System.Collections;
using System.Linq;
using System.Reflection;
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
    /// The riddles of the journey's first half with three and four players: everybody has a part in each, one sees whose is still
    /// missing, and nobody's absence locks the others in.
    /// </summary>
    public class RiddlesForManyTests : PartyHands
    {
        /// <summary>A blow on a bell by this player, or by their echo.</summary>
        static void Strike(StrikeBell bell, PlayerController by, bool echo = false) =>
            bell.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: by.PlayerIndex, isEcho: echo));

        static Vector3 On(float x, float z, float from)
        {
            Assert.That(Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground at ({x}, {z})");
            return hit.point;
        }

        /// <summary>The pans with so many, and with nobody and nothing in their way.</summary>
        IEnumerator QuietPans(int players)
        {
            yield return LoadFor(SceneNames.SaltPans, players);
            MoveDoorsInTheWay.Open();
            Object.FindAnyObjectByType<PansTide>().enabled = false;
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Enemy guard in post.Alive.ToArray())
                {
                    Object.Destroy(guard.gameObject);
                }

                Object.Destroy(post);
            }

            yield return AllFor(0.2f);
        }

        /// <summary>Nobody comes for it: this is about hands.</summary>
        static void CallNobody(Component seal, string posts) =>
            seal.GetType().GetField(posts, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(seal, new GuardPost[0]);

        [UnityTest, Timeout(240000)]
        public IEnumerator TheTideLock_HasABellForEach_AndOpensOnlyOnceAllHaveBroughtBladeAndEcho([Values(3, 4)] int players)
        {
            yield return LoadFor(SceneNames.TideLock, players);
            var tideLock = Object.FindAnyObjectByType<TideLock>();
            yield return AllFor(1.6f);
            Assert.That(tideLock.Bells.Needed, Is.EqualTo(players * 2));
            StrikeBell[] own = Party.Players.Select(tideLock.BellOf).ToArray();
            Assert.That(own.Distinct().Count(), Is.EqualTo(players), "One for each.");
            Assert.That(own.All(bell => bell != null && bell.isActiveAndEnabled), Is.True, "They have come up.");
            Assert.That(Object.FindObjectsByType<StrikeBell>(FindObjectsSortMode.None).Length, Is.EqualTo(players), "And no more than that.");

            // Each beside their own, all in the picture.
            for (int i = 0; i < players; i++)
            {
                Vector3 bell = own[i].transform.position;
                bell.y = 0f;
                Put(Player(i), bell + Vector3.right * (bell.x > 12.1f ? -1.8f : 1.8f));
            }

            yield return AllFor(2f);
            for (int i = 0; i < players; i++)
            {
                Vector3 seen = Camera.main.WorldToViewportPoint(own[i].transform.position);
                Assert.That(seen.x, Is.InRange(0.02f, 0.98f), $"Bell {i + 1}");
                Assert.That(seen.y, Is.InRange(0.02f, 0.98f), $"Bell {i + 1}");
                Assert.That(Player(i).IsGrounded, Is.True, State(Player(i)));
            }

            Strike(own[1], Player(0));
            Assert.That(tideLock.Bells.Lit, Is.Zero, "Nobody rings another's.");
            for (int i = 0; i < players; i++)
            {
                Strike(own[i], Player(i));
            }

            Assert.That(tideLock.Bells.Share, Is.EqualTo(0.5f));
            for (int i = 0; i < players - 1; i++)
            {
                Strike(own[i], Player(i), echo: true);
            }

            Assert.That(tideLock.Bells.IsOpen, Is.False, "Not without the last one's echo.");
            Strike(own[players - 1], Player(players - 1), echo: true);
            Assert.That(tideLock.Bells.IsOpen, Is.True);
            yield return AllUntil(() => tideLock.WayClear, 3f, "The gate sinks");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheWrecksBell_TakesATollFromEach_ButNeverWaitsForWhoeverIsDown()
        {
            yield return QuietPans(3);
            var seal = Object.FindAnyObjectByType<BellSeal>();
            CallNobody(seal, "_boarders");
            var bell = seal.GetComponent<StrikeBell>();

            IEnumerator Still()
            {
                seal.Work.Tick(60f);
                yield return AllFor(0.1f);
            }

            Strike(bell, Player(0));
            Assert.That(seal.Work.Tolls, Is.EqualTo(1));
            yield return Still();
            Strike(bell, Player(0));
            Assert.That(seal.Work.Tolls, Is.EqualTo(1), "They had their turn.");
            Strike(bell, Player(2), echo: true);
            Assert.That(seal.Work.Tolls, Is.EqualTo(2), "An echo rings for whose it is.");
            yield return Still();

            // The one whose turn it would be goes down: the others are not held up.
            Player(1).ReceiveHit(new IncomingHit(100000f, Vector3.forward, 0f, parryable: false));
            yield return AllUntil(() => Player(1).IsDead, 1f, "Player 2 falls");
            yield return AllFor(0.1f);
            Strike(bell, Player(0));
            Assert.That(seal.Work.Tolls, Is.EqualTo(3));
            yield return Still();
            Strike(bell, Player(2));
            Assert.That(seal.IsDone, Is.True);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheValves_TireWhoeverHoldsThem_AndAThirdTakesOver()
        {
            yield return QuietPans(3);
            var seal = Object.FindAnyObjectByType<ValveSeal>();
            CallNobody(seal, "_roused");
            Vector3 first = On(-31f, 70f, 2f), second = On(-18f, 74f, 2f), aside = On(-24.5f, 68f, 2f);
            Put(Player(0), first);
            Put(Player(1), second);
            Put(Player(2), aside);
            yield return AllFor(1f);
            Assert.That(seal.TakesTurns, Is.True);
            Assert.That(seal.Hands.HolderOf(0), Is.EqualTo(0));
            Assert.That(seal.Hands.HolderOf(1), Is.EqualTo(1));
            Assert.That(seal.Work.Share(true), Is.GreaterThan(0f));
            yield return AllUntil(() => seal.Hands.IsFailing(0), 12f, "The first one's hands are about to slip");

            // Somebody takes over the one in time; the other holds on until they can't.
            Put(Player(0), aside);
            Put(Player(2), first);
            yield return AllFor(0.1f);
            Assert.That(seal.Hands.HolderOf(0), Is.EqualTo(2));
            yield return AllUntil(() => seal.Hands.IsSpent(1), 6f, "Nobody relieved the second");
            yield return AllFor(0.1f);
            Assert.That(seal.Hands.IsHeld(1), Is.False);
            Assert.That(seal.Calls(1), Is.True, "It calls for somebody.");
            float share = seal.Work.Share(true);
            Assert.That(seal.Hands.IsFree(0), Is.True, "The first one is rested by now.");
            Put(Player(0), second);
            Put(Player(1), aside);
            yield return AllFor(1f);
            Assert.That(seal.Work.Share(true), Is.GreaterThan(share), "On it goes.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FourComeOutOfACaveDoor_InTwoRows_EachOnTheirFeet()
        {
            yield return LoadFor(SceneNames.Highmarch, 4);
            MoveDoorsInTheWay.Open();
            var cave = Object.FindAnyObjectByType<CavePassage>();
            for (int i = 0; i < 4; i++)
            {
                Put(Player(i), new Vector3(-5f + 1.2f * i, 14.5f, 70f));
            }

            yield return AllUntil(() => cave.InCave && !cave.IsPassing, 6f, "All go in");
            yield return AllFor(0.5f);
            Assert.That(cave.InCave, Is.True, "They don't come straight out again.");
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Player(i).IsGrounded, Is.True, State(Player(i)));
                for (int k = 0; k < i; k++)
                {
                    Assert.That(Vector3.Distance(Player(i).transform.position, Player(k).transform.position), Is.InRange(0.7f, 2.6f), $"{k + 1} and {i + 1}");
                }
            }
        }
    }
}
