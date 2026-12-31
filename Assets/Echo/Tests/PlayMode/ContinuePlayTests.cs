using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using Echo.Capital;
using Echo.Combat;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Progression;
using Echo.Session;
using Echo.Tutorial;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Continue at every checkpoint of every stage (N208): two play the stage, have done what lies before the checkpoint, light it and
    /// leave the game. Then they stand there again, on the ground, and everything that was done is still done.
    /// </summary>
    public class ContinuePlayTests : HandsOnTests
    {
        const int Level = 6;

        string _save;

        public override void Setup()
        {
            base.Setup();
            _save = Path.Combine(Path.GetTempPath(), $"echo-continue-play-{Guid.NewGuid():N}.json");
            JourneySave.CustomPath = _save;
            JourneySave.DisableDiskIO = false;
            JourneySave.ResetCache();
        }

        public override void TearDown()
        {
            GamePause.Resume();
            JourneyProgression.Clear();
            JourneySave.CustomPath = null;
            JourneySave.ResetCache();
            JourneyTally.Current = new JourneyTally();
            if (File.Exists(_save))
            {
                File.Delete(_save);
            }

            base.TearDown();
        }

        /// <summary>A checkpoint, and what is done by then: the kind of thing, or the kind and a part of its name after a bar.</summary>
        sealed class At
        {
            public At(int order, params string[] done)
            {
                Order = order;
                Done = done;
            }

            public int Order { get; }
            public string[] Done { get; }

            /// <summary>What it says of itself when it is done, where that isn't 1.</summary>
            public Dictionary<string, int> How { get; } = new Dictionary<string, int>();

            public At With(string kind, int done)
            {
                How[kind] = done;
                return this;
            }
        }

        /// <summary>Beaten bosses whose crown piece is taken, wound winches and the like: how far each kind is when all of it is done.</summary>
        static readonly Dictionary<string, int> Whole = new Dictionary<string, int>
        {
            ["StagArena"] = 2, ["RamArena"] = 2, ["KilnArena"] = 2, ["HeronArena"] = 2, ["RayPool"] = 2, ["HoundsCourt"] = 2, ["GuardLordCourt"] = 2, ["MillHareArena"] = 2,
            ["ExpandedMechanicsTrials"] = 3, ["PartyLift"] = 2, ["Winch"] = 2, ["HighmarchInnerDoor"] = 2, ["SlagField"] = 2, ["Hoist"] = 7, ["SealedGate"] = 7,
            ["BellSeal"] = 104, ["Timber"] = 1 << 8 | 1 << 9 | 3, ["ValleyMorning"] = 0x321, ["BridgeWinch"] = 3,
        };

        /// <summary>These go on by themselves where the party stands: what was done must still be, and more may be.</summary>
        static readonly string[] GoOn = { "TutorialDirector", "FirstUpgrade", "CapitalIsle", "StageGrowth" };

        static string KindOf(string id) => id.Substring(0, id.IndexOf(':'));

        static bool Fits(string id, string what)
        {
            string[] parts = what.Split('|');
            return KindOf(id) == parts[0] && (parts.Length == 1 || id.Contains(parts[1]));
        }

        /// <summary>Where that checkpoint is: one that stands in the stage, or one that a script sets.</summary>
        static Vector3 PlaceOf(string scene, int order)
        {
            foreach (Checkpoint checkpoint in Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            {
                if (checkpoint.Order == order)
                {
                    return checkpoint.transform.position;
                }
            }

            foreach (FireSpot fire in Object.FindObjectsByType<FireSpot>(FindObjectsSortMode.None))
            {
                var spot = new SerializedObject(fire);
                if (order > 0 && spot.FindProperty("_checkpoint").intValue == order)
                {
                    return spot.FindProperty("_comeBackAt").vector3Value;
                }
            }

            Assert.That(scene, Is.EqualTo(SceneNames.Awakening), $"No checkpoint {order} in {scene}.");
            return order == 0
                ? AssetDatabase.LoadAssetAtPath<Echo.Awakening.AwakeningConfig>("Assets/Echo/Config/Awakening.asset").LandingCheckpoint
                : AssetDatabase.LoadAssetAtPath<TutorialConfig>("Assets/Echo/Config/Tutorial.asset").Checkpoints[order - 1];
        }

        static IReadOnlyList<KeyValuePair<string, IStageWork>> Works => Object.FindAnyObjectByType<StageWorks>().All;

        /// <summary>The party of the stage that is there now.</summary>
        static PlayerJoinManager Now => Object.FindAnyObjectByType<PlayerJoinManager>();

        /// <summary>The two of them, as the title sends them out.</summary>
        static void SendOut(string scene)
        {
            JourneySave.ContinueJourney(JourneyProgression.Current);
            PartyHandoff.SetOut(scene, new IReadOnlyList<InputDevice>[] { new InputDevice[] { InputSystem.GetDevice<Keyboard>() }, new InputDevice[] { InputSystem.GetDevice<Gamepad>() } });
        }

        static IEnumerator Enter(string scene)
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene);
            yield return null;
        }

        /// <summary>The first time the hands are plugged in as well.</summary>
        IEnumerator Go(string scene, params At[] checkpoints)
        {
            yield return Load(SceneNames.TideLock);
            foreach (At at in checkpoints)
            {
                yield return PlayTo(scene, at);
                List<SavedWork> saved = JourneySave.Current.Checkpoint.Copy().Works;
                Vector3 place = JourneySave.Current.Checkpoint.Position;
                yield return ComeBack(scene, at, place, saved);
            }
        }

        IEnumerator PlayTo(string scene, At at)
        {
            JourneySave.StartNewJourney();
            JourneySave.RecordStageReached(scene, Level, 0);
            SendOut(scene);
            yield return Enter(scene);
            var party = Object.FindAnyObjectByType<PlayerJoinManager>();
            Assert.That(party.CameBackTo, Is.Null, $"{scene}: no checkpoint yet.");
            Vector3 place = PlaceOf(scene, at.Order);
            foreach (string what in at.Done)
            {
                bool any = false;
                foreach (KeyValuePair<string, IStageWork> work in Works.Where(work => Fits(work.Key, what)))
                {
                    any = true;
                    string kind = KindOf(work.Key);
                    work.Value.SetDone(at.How.TryGetValue(kind, out int how) || Whole.TryGetValue(kind, out how) ? how : 1);
                }

                Assert.That(any, Is.True, $"{scene} has no {what}.");
            }

            foreach (KeyValuePair<string, IStageWork> find in Works.Where(work => work.Value is LostParcels))
            {
                find.Value.SetDone(1 | 2 << 2); // the first by one of them, the second by the other
            }

            foreach (PlayerController player in party.Players)
            {
                player.Life.Health.Set(player.Life.Health.Max * 0.7f);
                player.Flask.SetCharges(2);
            }

            party.SetCheckpoint(place, at.Order);
            yield return null;
            yield return null;
            Assert.That(JourneySave.Current.Checkpoint.IsWhole, Is.True, $"{scene} {at.Order}: it is saved.");
            Assert.That(JourneySave.Current.Checkpoint.Order, Is.EqualTo(at.Order));
            foreach (string what in at.Done)
            {
                Assert.That(JourneySave.Current.Checkpoint.Works.Any(work => Fits(work.Id, what)), Is.True, $"{scene} {at.Order}: {what} is in the save.");
            }

            // Quit, and started again.
            JourneySave.ResetCache();
            JourneyProgression.Clear();
            PartyHandoff.Clear();
        }

        IEnumerator ComeBack(string scene, At at, Vector3 place, List<SavedWork> saved)
        {
            string here = $"{scene}, checkpoint {at.Order}";
            SendOut(scene);
            Assert.That(JourneySave.GoesToCheckpoint, Is.True, here);
            yield return Enter(scene);
            Assert.That(Now.CameBackTo, Is.Not.Null, here);
            Assert.That(Now.CheckpointOrder, Is.EqualTo(at.Order), here);
            Assert.That(Now.Players.Count, Is.EqualTo(2), here);
            yield return For(1.5f);

            float reach = EchoFlaskLink.Load().WellRadius;
            bool well = Now.Players.Any(player =>
            {
                BossWell one = BossWell.Nearest(player.transform.position);
                return one != null && Vector3.Distance(one.transform.position, player.transform.position) < reach;
            });
            foreach (PlayerController player in Now.Players)
            {
                Vector3 off = player.transform.position - place;
                Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(4f), $"{here}: {State(player)}");
                Assert.That(Mathf.Abs(off.y), Is.LessThan(1.5f), $"{here}: {State(player)}");
                Assert.That(player.IsDead, Is.False, here);
                // Where the lantern friend stands beside the checkpoint, his lamp heals them at once (N281).
                var friend = Object.FindAnyObjectByType<Lamplighter>();
                float lamp = friend != null && friend.Phase != VisitPhase.Waits ? friend.Config.Gift / player.Life.Health.Max : 0f;
                // Where the well before a boss stands beside it, that makes them whole at once (N392).
                Assert.That(player.Life.Health.Fraction, well ? Is.EqualTo(1f) : Is.InRange(0.68f, 0.72f + lamp), $"{here}: {(well ? "the well has healed them" : "what they had there (N219)")}.");
                Assert.That(player.Flask.Charges, Is.EqualTo(2), $"{here}: the flasks they had there, no more and no less (N221).");
                Assert.That(player.IsGrounded, Is.True, $"{here}: {State(player)}");
            }

            Assert.That(JourneyProgression.Current.Level, Is.EqualTo(Level), $"{here}: nothing is given a second time.");
            Assert.That(JourneyProgression.Current.Memory, Is.Zero, here);
            Assert.That(GamePause.IsPaused, Is.False, $"{here}: nothing is told.");

            Dictionary<string, IStageWork> works = Works.ToDictionary(work => work.Key, work => work.Value);
            foreach (SavedWork was in saved)
            {
                Assert.That(works.ContainsKey(was.Id), Is.True, $"{here}: {was.Id} is still there.");
                int now = works[was.Id].Done;
                if (GoOn.Contains(KindOf(was.Id)))
                {
                    Assert.That(now & was.Done, Is.EqualTo(was.Done), $"{here}: {was.Id}");
                }
                else
                {
                    Assert.That(now, Is.EqualTo(was.Done), $"{here}: {was.Id}");
                }

                LooksDone(here, was, works[was.Id]);
            }
        }

        static void LooksDone(string here, SavedWork was, IStageWork work)
        {
            switch (work)
            {
                case GuardPost post when was.Done == 1:
                    Assert.That(post.Alive.Count(guard => guard != null && !guard.IsDead), Is.Zero, $"{here}: nobody stands at {post.name}.");
                    break;
                case BossGround ground when was.Done == 2:
                    Assert.That(ground.State, Is.EqualTo(CourtState.Won), $"{here}: {ground.name} is beaten.");
                    Assert.That(ground.Closed, Is.False, $"{here}: the way back from {ground.name}");
                    Assert.That(ground.WayOnOpen, Is.True, $"{here}: the way on from {ground.name}");
                    break;
                case CapitalHall hall:
                    LooksDone(here, was.Done, hall);
                    break;
                case MoveDoor door:
                    IsFree(here, door.transform);
                    break;
                case EchoGate gate:
                    IsFree(here, gate.transform);
                    break;
                case WayBarrier barrier:
                    IsFree(here, barrier.transform);
                    break;
                case BridgeWinch bridge:
                    Assert.That(bridge.IsOut, Is.True, $"{here}: the planks lie there.");
                    Assert.That(bridge.Lever.Glows, Is.False, $"{here}: nothing is left to strike.");
                    IsFree(here, bridge.transform);
                    break;
            }
        }

        /// <summary>The last hall: who still waits in it, and what is open.</summary>
        static void LooksDone(string here, int done, CapitalHall hall)
        {
            here = $"{here}, the hall at {done}";
            Transform crown = GameObject.Find("Capital").transform.Find("Isle/Crown");
            var choice = Object.FindAnyObjectByType<CapitalChoice>();
            Assert.That(hall.Double.Stage, Is.EqualTo(DoubleStage.Over), here);
            Assert.That(hall.IsFighting, Is.False, here);
            Assert.That(hall.IsShut, Is.False, here);
            Assert.That(hall.Reveal.IsOn, Is.False, here);
            Assert.That(hall.Keeper.gameObject.activeSelf, Is.EqualTo(done >= 2), here);
            Assert.That(hall.IsOpen, Is.EqualTo(done == 3), here);
            Assert.That(crown.gameObject.activeSelf, Is.EqualTo(done == 3), here);
            Assert.That(choice.Choice != null, Is.EqualTo(done == 3), here);
            if (done >= 2)
            {
                Assert.That(hall.Keeper.Brain.Stage, Is.EqualTo(done == 2 ? KeeperStage.Away : KeeperStage.Over), here);
                Assert.That(hall.Keeper.transform.Find("Hat"), Is.Not.Null, $"{here}: his hat lies there");
            }

            if (done == 3)
            {
                Assert.That(crown.localScale.x, Is.EqualTo(1f).Within(0.01f), here);
                Assert.That(hall.Keeper.Brain.HasBurst && hall.Keeper.Keeper.Man.IsShown, Is.True, $"{here}: he lies there");
            }
        }

        /// <summary>Nothing of it stands in the way any more, right through its middle.</summary>
        static void IsFree(string here, Transform door)
        {
            Vector3 from = door.position + Vector3.up - door.forward * 1.5f;
            foreach (RaycastHit hit in Physics.RaycastAll(from, door.forward, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                Assert.That(hit.collider.transform.IsChildOf(door), Is.False, $"{here}: {hit.collider.name} still shuts {door.name}.");
            }
        }

        // ---- The ten stages -------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator Awakening()
        {
            const int Pursuit = 1 << (int)Lesson.Pursuit, Combo = 1 << (int)Lesson.Combo, All = (1 << 5) - 1, Reached = 1 << 8;
            yield return Go(SceneNames.Awakening,
                new At(0, "AwakeningDirector"),
                new At(1, "AwakeningDirector", "TutorialDirector", "WayBarrier|Thorns").With("TutorialDirector", Pursuit | Combo | Reached),
                new At(2, "AwakeningDirector", "TutorialDirector", "WayBarrier|Thorns", "BridgeWinch").With("TutorialDirector", All | 2 * Reached),
                new At(3, "AwakeningDirector", "TutorialDirector", "WayBarrier", "BridgeWinch", "EchoGate", "BridgeRelicPickup", "ExpandedMechanicsTrials", "Lamplighter").With("TutorialDirector", All | 3 * Reached),
                new At(4, "AwakeningDirector", "TutorialDirector", "WayBarrier", "BridgeWinch", "EchoGate", "FirstUpgrade", "WaveArena", "Lamplighter").With("TutorialDirector", All | 4 * Reached),
                new At(5, "AwakeningDirector", "TutorialDirector", "WayBarrier", "BridgeWinch", "EchoGate", "FirstUpgrade", "WaveArena", "MillHareArena", "Lamplighter").With("TutorialDirector", All | 5 * Reached));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WarFrontAndSaltcoast()
        {
            yield return Go(SceneNames.WarFront,
                new At(0),
                new At(1, "WarFront", "GuardPost"),
                new At(4, "WarFront", "GuardPost", "TideLock", "CustomsYard", "Lamplighter"),
                new At(7, "WarFront", "GuardPost", "TideLock", "CustomsYard", "WaveArena", "FlowingWaterBarrier", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SaltPans()
        {
            yield return Go(SceneNames.SaltPans,
                new At(2, "GuardPost|Causeway", "GuardPost|Apron", "MoveDoor"),
                new At(3, "GuardPost", "MoveDoor", "BellSeal", "LeverSeal", "ValveSeal", "SealedGate", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Greenwood()
        {
            yield return Go(SceneNames.Greenwood,
                new At(1, "GuardPost|Log Court", "GuardPost|Mill Road", "MoveDoor"),
                new At(3, "GuardPost|Yard", "GuardPost|Lift Wheel", "Timber|Hall Gate", "TimberGate", "LiftSnag", "PartyLift", "Lamplighter"),
                new At(5, "GuardPost", "Timber|Hall Gate", "TimberGate", "LiftSnag", "PartyLift", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Highmarch()
        {
            yield return Go(SceneNames.Highmarch,
                new At(1, "GuardPost|Camp", "GuardPost|Shelf", "GuardPost|Tarn", "MoveDoor"),
                new At(2, "GuardPost|Winch Hall", "GuardPost|Gallery", "GuardPost|Forecourt", "Winch", "BarredGate", "HeavyGate", "PartyLift", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BuriedPass()
        {
            yield return Go(SceneNames.BuriedPass,
                new At(1, "GuardPost|Hollow", "GuardPost|Shoulder"),
                new At(2, "GuardPost", "GaleWagon", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Ashforge()
        {
            yield return Go(SceneNames.Ashforge,
                new At(1, "GuardPost|Stone", "GuardPost|Bend", "HandWheel|Quay Main", "HandWheel|Valve", "SlagField"),
                new At(2, "GuardPost", "HandWheel", "SlagField", "CastingYard", "CastGear", "Hoist", "Lamplighter"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Fenlight()
        {
            yield return Go(SceneNames.Fenlight,
                new At(1, "FireSpot|Beacon 0", "LanternTown", "GuardPost|Net Yard", "GuardPost|First Beacon", "DryReeds").With("LanternTown", 1),
                new At(2, "FireSpot|Beacon 0", "FireSpot|Beacon 1", "LanternTown", "GuardPost|Sluice", "GuardPost|Second Beacon", "Lamplighter").With("LanternTown", 3),
                new At(3, "FireSpot|Beacon", "LanternTown", "Lagoon", "GuardPost", "Lamplighter").With("LanternTown", 7));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LostValley()
        {
            yield return Go(SceneNames.LostValley,
                new At(0, "KiteMaker|First", "HoundsRun|Pear Road", "GuardPost|Orchard"),
                new At(1, "KiteMaker|First", "HoundsRun|Pear Road", "HoundsRun|Mill", "MillHome", "MarketHome", "WashingHome", "ValleyMorning", "GuardPost|Mill", "GuardPost|Washing", "GuardPost|North Bank"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator OldCapital()
        {
            const int LookedAt = 4;
            yield return Go(SceneNames.OldCapital,
                new At(1, "CapitalScales", "CapitalIsle", "GuardPost|Forecourt", "GuardPost|Way Down", "GuardPost|King's Square").With("CapitalIsle", LookedAt | 1),
                new At(3, "CapitalScales", "BridgeRunner", "CapitalHand", "CapitalIsle", "SecondWave", "GuardPost|King's Square", "GuardPost|Shore", "GuardPost|Lake").With("CapitalIsle", LookedAt | 3));
        }

        /// <summary>1: the double is beaten; 2: the friend has changed as well; 3: the Keeper has let go.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheLastHall([Values(1, 2, 3)] int done)
        {
            const int LookedAt = 4;
            yield return Go(SceneNames.OldCapital,
                new At(3, "CapitalScales", "BridgeRunner", "CapitalHand", "CapitalIsle", "SecondWave", "GuardPost|King's Square", "GuardPost|Shore", "GuardPost|Lake", "CapitalHall")
                    .With("CapitalIsle", LookedAt | 3).With("CapitalHall", done));
            var hall = Object.FindAnyObjectByType<CapitalHall>();
            yield return WalkIn(hall.Keeper.Middle + new Vector3(0f, 0.1f, -12f));
            if (done == 1)
            {
                yield return While(() => hall.Reveal.IsOn, 14f, "The friend comes in");
                yield break;
            }

            if (done == 2)
            {
                yield return While(() => hall.Keeper.Brain.Stage == KeeperStage.Fight, 2f, "He fights at once");
                Assert.That(hall.Keeper.Brain.Part, Is.EqualTo(KeeperPart.Pole));
                yield return For(0.5f);
            }
            else
            {
                yield return For(3f);
                Assert.That(hall.IsFighting, Is.False, "Nobody is left to fight");
            }

            Assert.That(Echo.Story.StoryInterlude.IsShown, Is.False, "Nothing is told again");
            Assert.That(hall.Reveal.IsOn, Is.False, "Nor does he come again");
        }

        static IEnumerator WalkIn(Vector3 inside)
        {
            for (int i = 0; i < Now.Players.Count; i++)
            {
                Put(Now.Players[i], inside + new Vector3(2f * i - 1f, 0f, 0f));
            }

            yield return null;
        }

        static IEnumerator While(Func<bool> until, float longest, string what)
        {
            for (float t = 0f; t < longest && !until(); t += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(until(), Is.True, what);
        }

        /// <summary>Whom they beat before the checkpoint stands there again (N230), and has no memory left to give.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BeatenGuards_StandThereAgain_AndGiveNoMemoryTwice()
        {
            yield return Load(SceneNames.TideLock);
            const int FirstTwoGave = 3 << 2;
            yield return PlayTo(SceneNames.BuriedPass, new At(1, "GuardPost|Hollow").With("GuardPost", FirstTwoGave));
            List<SavedWork> saved = JourneySave.Current.Checkpoint.Copy().Works;
            yield return ComeBack(SceneNames.BuriedPass, new At(1), JourneySave.Current.Checkpoint.Position, saved);
            GuardPost hollow = Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).First(post => post.name.Contains("Hollow"));
            Assert.That(hollow.Cleared, Is.False);
            Assert.That(hollow.Alive.Count, Is.GreaterThan(0));
            Assert.That(hollow.Alive.Count(guard => !guard.GivesMemory), Is.InRange(1, 2));
        }

        // ---- And what isn't Continue ----------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator ARestart_AndTheLevelList_BeginAtTheBeginning()
        {
            yield return Load(SceneNames.TideLock);
            yield return PlayTo(SceneNames.SaltPans, new At(2, "GuardPost|Causeway"));
            JourneySave.PlayStage(JourneyProgression.Current);
            yield return Enter(SceneNames.SaltPans);
            Assert.That(Now.CameBackTo, Is.Null);
            Assert.That(Now.CheckpointOrder, Is.LessThan(0));
            Assert.That(JourneySave.Current.Checkpoint.Order, Is.EqualTo(2), "It is still the journey's.");

            SendOut(SceneNames.SaltPans);
            yield return Enter(SceneNames.SaltPans);
            yield return Enter(SceneNames.SaltPans);
            Assert.That(Now.CameBackTo, Is.Null, "The pause menu's restart loads the scene again.");
            Assert.That(Works.Any(work => work.Value is GuardPost && work.Value.Done != 0), Is.False);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BrokenIds_DoNothingBad()
        {
            yield return Load(SceneNames.TideLock);
            yield return PlayTo(SceneNames.BuriedPass, new At(1, "GuardPost|Hollow"));
            JourneySave.Current.Checkpoint.Works.Add(new SavedWork { Id = "Nothing:Like/This", Done = 5 });
            JourneySave.Current.Checkpoint.Works.Add(new SavedWork { Id = "GuardPost:", Done = -1 });
            JourneySave.Save();
            JourneySave.ResetCache();
            SavedCheckpoint checkpoint = JourneySave.Current.Checkpoint.Copy();
            checkpoint.Works.RemoveAll(work => work.Id.StartsWith("Nothing") || work.Id == "GuardPost:");
            yield return ComeBack(SceneNames.BuriedPass, new At(1), checkpoint.Position, checkpoint.Works);
        }
    }
}
