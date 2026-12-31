using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Echo.Arena;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// What a stage begins with, what a checkpoint keeps, whom a new try brings back (N221, N230), and guards who are called while
    /// somebody joins or stands in their way (N232). The posts stand on plain boxes far from anything else.
    /// </summary>
    public class TryAgainTests : HandsOnTests
    {
        static readonly Vector3 Site = new Vector3(400f, 5f, 400f);

        static Vector3 At(float x, float z) => Site + new Vector3(x, 0f, z);

        public override void TearDown()
        {
            GamePause.Resume();
            JourneyProgression.Clear();
            base.TearDown();
        }

        IEnumerator Begin()
        {
            yield return Load(SceneNames.TideLock);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Site + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(100f, 1f, 40f);
        }

        /// <summary>A post of Lungers, with its fields set before it wakes.</summary>
        GuardPost Post(int forTwo, bool onCall, params Vector3[] places)
        {
            var lunger = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Echo/Prefabs/Lunger.prefab").GetComponent<Enemy>();
            var holder = new GameObject("Post");
            holder.SetActive(false);
            var post = holder.AddComponent<GuardPost>();
            Set(post, "_joinManager", Party);
            Set(post, "_prefabs", Enumerable.Repeat(lunger, places.Length).ToArray());
            Set(post, "_places", places);
            Set(post, "_yaws", new float[places.Length]);
            Set(post, "_forTwo", forTwo);
            Set(post, "_onCall", onCall);
            holder.SetActive(true);
            return post;
        }

        static void Set(object target, string field, object value)
        {
            FieldInfo found = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(found, Is.Not.Null, $"{target.GetType().Name}.{field}");
            found.SetValue(target, value);
        }

        IEnumerator Beat(GuardPost post) =>
            Until(() =>
            {
                Heal();
                foreach (Enemy one in post.Alive.ToArray())
                {
                    one.ReceiveHit(new HitInfo(9999f, AttackKind.Heavy, -1, Vector3.back, 0f));
                }

                return post.Cleared;
            }, 8f, "All of them are beaten");

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
            {
                player.Life.Health.Restore();
            }
        }

        /// <summary>Everyone goes down, and they choose to try again.</summary>
        IEnumerator LoseAndTryAgain()
        {
            yield return Until(() =>
            {
                foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
                {
                    player.ReceiveHit(new IncomingHit(5000f, Vector3.back, 0f));
                }

                return Party.Players.All(player => player.IsDead);
            }, 4f, "Everyone is down");
            yield return Frame();
            PartyReturn.Here.TryAgain();
            yield return Until(() => Party.Players.All(player => !player.IsDead), 1f, "Everyone is back");
            yield return Frame();
            yield return Frame();
        }

        static int MemoryIn(Enemy enemy) => enemy.GivesMemory ? 1 : 0;

        // ---- Guards ---------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator ThoseBeatenBeforeTheCheckpoint_StandThereAgain_ButGiveNoMemoryTwice()
        {
            yield return Begin();
            GuardPost post = Post(0, false, At(0f, 0f), At(3f, 0f));
            Put(One, At(-12f, 0f));
            yield return Until(() => post.Arrived, 3f, "They come");
            Assert.That(post.Alive.Sum(MemoryIn), Is.EqualTo(2));
            yield return Beat(post);
            PartyReturn.Here.Save();

            yield return LoseAndTryAgain();
            Assert.That(post.Cleared, Is.False, "Nobody wears a stage down by dying (N230).");
            Assert.That(post.Alive.Count, Is.EqualTo(2));
            Assert.That(post.Arrived, Is.False, "They wait until somebody comes.");
            Assert.That(post.Alive.Sum(MemoryIn), Is.Zero);
            Put(One, At(-12f, 0f));
            yield return Until(() => post.Arrived, 3f, "And rise again");
            yield return Beat(post);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheyDontRiseAtTheCheckpoint_ButOnceThePartyIsOnItsWay_EvenIfSomebodyStandsInTheirPlace()
        {
            yield return Begin();
            GuardPost post = Post(0, false, At(0f, 0f), At(8f, 0f));
            Party.SetCheckpoint(At(-2f, 0f), 50);
            Put(One, At(-2f, 0f));
            yield return Until(() => post.Arrived, 3f, "The first time they come at once");
            yield return LoseAndTryAgain();
            Assert.That(Vector3.Distance(One.transform.position, At(-2f, 0f)), Is.LessThan(1.5f));
            yield return For(3.5f);
            Assert.That(post.Arrived, Is.False, "Nobody rises on top of whoever comes back.");
            Put(One, At(4f, 0f));
            yield return For(1f);
            Assert.That(post.Arrived, Is.False, "They leave a moment to make room.");
            yield return Until(() => post.Arrived, 3f, "But nobody keeps them away by standing there");
            foreach (Enemy one in post.Alive)
            {
                Assert.That(Vector3.Distance(one.transform.position, One.transform.position), Is.GreaterThan(2.5f));
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThoseAStoryCalled_StayBeaten_UnlessItWasSinceTheCheckpoint()
        {
            yield return Begin();
            GuardPost before = Post(0, true, At(0f, 0f)), since = Post(0, true, At(20f, 0f)), never = Post(0, true, At(30f, 0f));
            Put(One, At(-10f, 0f));
            before.Call();
            yield return Beat(before);
            PartyReturn.Here.Save();
            Put(One, At(10f, 0f));
            since.Call();
            yield return Beat(since);

            yield return LoseAndTryAgain();
            Put(One, At(10f, 0f));
            yield return Until(() => since.Arrived && since.Alive.Count == 1, 4f, "Beaten since: they come once more, though nobody calls them again");
            Assert.That(before.Cleared, Is.True, "Their part of the story is over.");
            Assert.That(before.Alive, Is.Empty);
            Assert.That(never.Alive, Is.Empty, "Nobody ever called these.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SomebodyJoinsInTheMiddleOfAFight_AndTheOthersComeToo()
        {
            yield return Begin();
            GuardPost post = Post(2, false, At(0f, 0f), At(4f, 5f), At(4f, -5f));
            Put(One, At(-8f, 0f));
            yield return Until(() => post.Arrived, 3f, "One comes for one");
            Assert.That(post.PlannedCount, Is.EqualTo(1));
            yield return Join();
            Put(Two, At(-9f, 1f));
            yield return Until(() => { Heal(); return post.PlannedCount == 3; }, 1f, "Now it is meant for two (N232)");
            yield return Until(() => { Heal(); return post.Alive.Count == 3; }, 5f, "They come, although the party stands there");
            yield return Beat(post);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SomebodyLeavesInTheMiddleOfAFight_AndItCanStillBeWon()
        {
            yield return Begin();
            yield return Join();
            GuardPost post = Post(2, false, At(0f, 0f), At(4f, 5f), At(4f, -5f));
            Put(One, At(-8f, 0f));
            Put(Two, At(-9f, 1f));
            yield return Until(() => post.Arrived, 3f, "They come");
            int there = post.Alive.Count;
            Leave();
            yield return For(0.5f);
            Assert.That(post.Alive.Count, Is.EqualTo(there), "Whoever is there stays.");
            Assert.That(post.ReserveCount, Is.Zero);
            yield return Beat(post);
        }

        /// <summary>N232: with two they wait while others fight, and then never came while somebody stood at one of their places.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator CalledWhileSomebodyStandsAtTheirPlace_TheyComeAllTheSame()
        {
            yield return Begin();
            yield return Join();
            GuardPost first = Post(0, true, At(0f, 0f), At(2f, 3f)), second = Post(0, true, At(-6f, 0f), At(8f, 0f));
            Put(One, At(-6f, 0f));
            Put(Two, At(-6f, 1.5f));
            first.Call();
            second.Call();
            yield return Beat(first);
            yield return Until(() => { Heal(); return second.Arrived && second.Alive.Count == 2; }, 5f, "They stand right where one of these should rise");
            foreach (Enemy one in second.Alive)
            {
                Assert.That(one.transform.position.y, Is.EqualTo(Site.y).Within(0.6f), "On the ground.");
            }

            yield return Beat(second);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheBell_RungOnceAlone_StillCallsBoarders_WhenASecondPlayerJoins()
        {
            yield return Load(SceneNames.SaltPans);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Enemy guard in post.Alive)
                {
                    Object.Destroy(guard.gameObject);
                }
            }

            GuardPost Boarders(string name) => Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Single(post => post.name == name + " Guard");
            var bell = Object.FindAnyObjectByType<BellSeal>();
            Vector3 stand = bell.transform.position + new Vector3(0f, 0f, -1.6f);
            Assert.That(Physics.Raycast(stand + Vector3.up * 0.5f, Vector3.down, out RaycastHit deck, 20f, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Put(One, deck.point);
            yield return Tap(Pad, Act.Light, () => bell.Work.Tolls == 1, 4f, "The first toll, alone");
            yield return Until(() => Boarders("First Boarders").Alive.Count > 0, 5f, "Somebody boards");
            yield return Join();
            GuardPost first = Boarders("First Boarders"), second = Boarders("Second Boarders");
            yield return Until(() => { Heal(); return first.PlannedCount == 4; }, 1f, "Now there are as many as for two");
            yield return Until(() => { Heal(); return bell.Work.IsStill; }, 12f, "It swings out");
            Put(One, deck.point);
            Put(Two, deck.point + Vector3.right);
            yield return Tap(Keys, Act.Light, () => bell.Work.Tolls == 2, 4f, "The second toll");
            yield return Beat(first);
            yield return Until(() => { Heal(); return second.Arrived && second.Alive.Count > 0; }, 6f, "And they board as well, with both at the bell");

            yield return LoseAndTryAgain();
            Assert.That(bell.Work.Tolls, Is.Zero, "From the first toll.");
            Assert.That(first.Alive, Is.Empty, "They come when it is rung.");
            bell.Work.Tick(20f);
            Put(One, deck.point);
            Put(Two, deck.point + Vector3.right);
            yield return Tap(Keys, Act.Light, () => bell.Work.Tolls == 1, 4f, "Rung again");
            yield return Until(() => { Heal(); return first.Alive.Count > 0; }, 6f, "The first boarders come again");
        }

        // ---- Ways that a fight opened ---------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator TheWaterBehindTheCrabs_RunsAgainAfterALostTry_UnlessACheckpointCameAfterIt()
        {
            yield return Load(SceneNames.WarFront);
            var crabs = GameObject.Find("Ledge Crab").GetComponent<WaveArena>();
            var water = crabs.GetComponentInChildren<FlowingWaterBarrier>(true);
            crabs.State.Complete();
            yield return Until(() => !water.Closed && water.Drained >= 1f, 6f, "It runs dry");
            yield return LoseAndTryAgain();
            Assert.That(crabs.State.Phase, Is.EqualTo(EncounterPhase.Waiting));
            Assert.That(water.Closed, Is.True);

            crabs.State.Complete();
            yield return Until(() => !water.Closed && water.Drained >= 1f, 6f, "Dry once more");
            PartyReturn.Here.Save();
            yield return LoseAndTryAgain();
            Assert.That(crabs.State.Phase, Is.EqualTo(EncounterPhase.Waiting), "The crabs are back,");
            Assert.That(water.Closed, Is.False, "but nobody is shut out.");
        }

        // ---- What they have -------------------------------------------------------------------------------------------------

        static void IsFresh(PlayerController player, string when)
        {
            Assert.That(player.Life.Health.Fraction, Is.EqualTo(1f), $"{when}: whole");
            Assert.That(player.Flask.Charges, Is.EqualTo(1), $"{when}: one flask");
            Assert.That(Echoes(player).Charges.Parts, Is.Zero, $"{when}: no echo");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AStage_AndARestart_BeginWhole_WithOneFlask_AndNoEcho()
        {
            yield return Load(SceneNames.SaltPans);
            IsFresh(One, "The first time");
            One.Life.Health.Set(20f);
            One.Flask.SetCharges(3);
            Echoes(One).Charges.Restore(2);
            yield return SceneManager.LoadSceneAsync(SceneNames.SaltPans, LoadSceneMode.Single);
            yield return null;
            IsFresh(Object.FindAnyObjectByType<PlayerJoinManager>().Players[0], "After a restart");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ACheckpoint_GivesNothing_AndANewTryGivesThatBack_ButNeverNextToNothing()
        {
            yield return Load("Arena");
            One.Life.Health.Set(40f);
            One.Flask.SetCharges(0);
            Echoes(One).Charges.Restore(1);
            int echo = Echoes(One).Charges.Parts;
            Party.SetCheckpoint(new Vector3(-2f, 0f, -2f), 5);
            yield return Frame();
            yield return Frame();
            Assert.That(One.Life.Health.Current, Is.EqualTo(40f));
            Assert.That(One.Flask.Charges, Is.Zero);
            Assert.That(Echoes(One).Charges.Parts, Is.EqualTo(echo));

            One.Life.Health.Set(90f);
            One.Flask.SetCharges(3);
            Echoes(One).Charges.Restore(0);
            yield return LoseAndTryAgain();
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(0.5f).Within(0.01f), "They came there with less than half (N393).");
            Assert.That(One.Flask.Charges, Is.EqualTo(1), "Nobody begins a try without a flask (N393).");
            Assert.That(Echoes(One).Charges.Parts, Is.EqualTo(echo));

            One.Life.Health.Set(80f);
            One.Flask.SetCharges(2);
            PartyReturn.Here.Save();
            One.Life.Health.Set(10f);
            One.Flask.SetCharges(0);
            yield return LoseAndTryAgain();
            Assert.That(One.Life.Health.Current, Is.EqualTo(80f).Within(0.5f), "Whoever had more has it again.");
            Assert.That(One.Flask.Charges, Is.EqualTo(2));
        }

        /// <summary>What a boss leaves lies there once: after a new try nobody could take it again (N393).</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator AFlaskThatLiesThereOnlyOnce_IsStillTheirsAfterANewTry_AnEnemysIsNot()
        {
            yield return Load("Arena");
            One.Flask.SetCharges(1);
            Party.SetCheckpoint(new Vector3(-2f, 0f, -2f), 5);
            yield return Frame();
            FlaskPickup.Spawn(One.transform.position + Vector3.forward * 0.5f, Party.Players, once: true);
            yield return Until(() => One.Flask.Charges == 2, 5f, "They have the boss's");
            FlaskPickup.Spawn(One.transform.position + Vector3.forward * 0.5f, Party.Players);
            yield return Until(() => One.Flask.Charges == 3, 5f, "And an enemy's");
            One.Flask.SetCharges(0);
            yield return LoseAndTryAgain();
            Assert.That(One.Flask.Charges, Is.EqualTo(2));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LeavingAndJoiningAgain_HealsNobody()
        {
            yield return Load("Arena");
            yield return Join();
            IsFresh(Two, "Whoever joins");
            Two.Life.Health.Set(30f);
            Two.Flask.SetCharges(0);
            Leave();
            yield return Frame();
            Assert.That(Party.Players.Count, Is.EqualTo(1));
            yield return Join();
            Assert.That(Two.Life.Health.Current, Is.EqualTo(30f).Within(0.5f));
            Assert.That(Two.Flask.Charges, Is.Zero);
        }

        /// <summary>Player 2 goes, as if they had held the button.</summary>
        void Leave() => typeof(PlayerJoinManager).GetMethod("Leave", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Party, new object[] { 1 });
    }
}
