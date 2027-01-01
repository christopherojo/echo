using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Combat;
using Echo.Echoes;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Mile;
using Echo.Player;
using Echo.Progression;
using Echo.Training;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Tangled Mile, played with the players' devices: each lesson alone, with its move and without it, the court, and the race for the
    /// medals. Most tests put them from place to place; a <see cref="MileRunner"/> runs the whole course for its time, and two of them the
    /// whole stage.
    /// </summary>
    public sealed class TangledMilePlayTests : PartyHands
    {
        static readonly EchoHelpKind[] Moves = { EchoHelpKind.Push, EchoHelpKind.Dodge, EchoHelpKind.Strike, EchoHelpKind.Guard };

        string _records;

        /// <summary>What the fights in the court came to: the most foes at once, the most lights at once, and whether the way back was barred.</summary>
        int _most, _lit;
        bool _shut;

        static MileCourse Course => Object.FindAnyObjectByType<MileCourse>();
        static SealGate Gate => Object.FindAnyObjectByType<SealGate>();

        /// <summary>The records belong to the game and not to a test.</summary>
        public override void Setup()
        {
            base.Setup();
            _records = PlayerPrefs.GetString(CourseRecords.MileKey, string.Empty);
            PlayerPrefs.DeleteKey(CourseRecords.MileKey);
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_records.Length > 0)
            {
                PlayerPrefs.SetString(CourseRecords.MileKey, _records);
            }
            else
            {
                PlayerPrefs.DeleteKey(CourseRecords.MileKey);
            }

            base.TearDown();
        }

        IEnumerator Begin(int players = 1)
        {
            yield return LoadFor(SceneNames.TangledMile, players);
            yield return AllFor(0.5f);
        }

        static EchoLesson Lesson(EchoHelpKind move) => Object.FindObjectsByType<EchoLesson>(FindObjectsSortMode.None).Single(one => one.Move == move);

        static Vector3 Ground(Vector3 at) =>
            Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : at;

        /// <summary>Moved by the game, as the slide and a fall do it, and not fallen from where they stood: the mountain's edges would fetch them back.</summary>
        static new void Put(PlayerController player, Vector3 position)
        {
            player.PlaceAt(position);
            player.transform.rotation = Quaternion.identity;
        }

        static void Whole(PlayerController player)
        {
            player.FullHeal();
            Echoes(player).Charges.Fill();
        }

        // ---- The stage ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStage_Loads_WithNoneOfTheMovesOpen([Values(1, 4)] int players)
        {
            yield return Begin(players);
            foreach (EchoHelpKind move in Moves)
            {
                Assert.That(EchoHelpLock.IsOpen(move), Is.False, move.ToString());
                Assert.That(Lesson(move).Phase, Is.EqualTo(LessonPhase.Closed), move.ToString());
            }

            Assert.That(Gate.IsOpen, Is.False);
            Assert.That(Object.FindAnyObjectByType<PostCourt>().IsOpen, Is.False);
            Assert.That(Party.Players.All(player => player.IsGrounded && !player.IsDead), Is.True, "Everybody stands on the road.");
            Assert.That(Object.FindAnyObjectByType<StageExit>().NextScene, Is.EqualTo(SceneNames.Ashforge));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ThePass_LeadsHere()
        {
            yield return Load(SceneNames.BuriedPass);
            Assert.That(Object.FindAnyObjectByType<StageExit>(FindObjectsInactive.Include).NextScene, Is.EqualTo(SceneNames.TangledMile));
        }

        /// <summary>Whoever comes to a lesson's spring gets its move, and no other.</summary>
        IEnumerator Learn(EchoHelpKind move)
        {
            EchoLesson lesson = Lesson(move);
            Assert.That(EchoHelpLock.IsOpen(move), Is.False, $"{move} is closed until its spring.");
            Put(One, Ground(lesson.SpringAt + Vector3.back * 1.2f));
            yield return Until(() => lesson.Phase == LessonPhase.Taught, 2f, $"{move} is taught at the spring");
            foreach (EchoHelpKind one in Moves)
            {
                Assert.That(EchoHelpLock.IsOpen(one), Is.EqualTo(one == move), one.ToString());
            }

            yield return For(0.5f);
        }

        // ---- The lessons -------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheGap_IsCrossedWithAPush_AndNotWithout()
        {
            yield return Begin();
            var gap = (EchoGap)Lesson(EchoHelpKind.Push).Way;
            yield return Learn(EchoHelpKind.Push);
            yield return Leap(gap, pushed: false);
            Assert.That(gap.Crossing.Crossed, Is.Zero, "Too wide for a jump.");
            Assert.That(One.IsDead, Is.False);
            for (int i = 0; i < 5 && !gap.IsOpen; i++)
            {
                yield return Leap(gap, pushed: true);
            }

            Assert.That(gap.IsOpen, Is.True, () => $"Over it with a push ({State(One)})");
            Assert.That(Lesson(EchoHelpKind.Push).Phase, Is.EqualTo(LessonPhase.Solved));
        }

        IEnumerator Leap(EchoGap gap, bool pushed)
        {
            Whole(One);
            Put(One, Ground(gap.Place + Vector3.left * 4f));
            yield return For(0.3f);
            Keys.Stick = Vector2.right;
            yield return Until(() => One.transform.position.x > gap.Place.x - 0.45f, 2f, "To the edge");
            for (float t = 0f; t < 1.6f && !gap.IsOpen; t += Time.deltaTime)
            {
                Keys.Held = t < 0.3f || !pushed ? Act.Jump : t < 0.4f ? Act.Jump | Act.Echo : Act.Jump;
                yield return Frame();
            }

            LetGo();
            yield return Until(() => One.IsGrounded || One.IsDead, 4f, "Stands again");
            yield return For(0.3f);
        }

        void LetGo()
        {
            Keys.Stick = Pad.Stick = Vector2.zero;
            Keys.Held = Pad.Held = Act.None;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheSnatchers_LetThemThrough_WhenTheyHoldAnEcho_AndNotBefore()
        {
            yield return Begin();
            var roots = (RootSnatchers)Lesson(EchoHelpKind.Dodge).Way;
            Vector3 before = roots.Place + new Vector3(-0.24f, 0f, -2.5f);
            yield return Learn(EchoHelpKind.Dodge);

            // Running and rolling alone.
            Whole(One);
            Put(One, Ground(before));
            yield return For(0.2f);
            Keys.Stick = Vector2.up;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                // One roll after the other, with a few steps between them: on a fast machine a press every few frames would be a single endless one.
                Keys.Held = Mathf.Repeat(t, 0.9f) < 0.08f ? Act.Roll : Act.None;
                yield return Frame();
            }

            LetGo();
            Assert.That(roots.IsOpen, Is.False);
            Assert.That(roots.State.IsBarred, Is.True);
            Assert.That(roots.Bitten, Is.GreaterThan(0), "They snapped at them.");
            Assert.That(One.IsDead, Is.False, "It never takes the last of somebody's life.");

            for (int i = 0; i < 5 && !roots.IsOpen; i++)
            {
                Whole(One);
                Put(One, Ground(before));
                yield return Until(() => roots.State.Phase == SnatcherPhase.Open, 6f, "They lurk again");
                yield return For(0.2f);
                int helps = Echoes(One).Helps;
                Keys.Stick = Vector2.up;
                yield return Do(Keys, Act.Roll, () => One.IsRolling, "Rolls in");
                yield return Do(Keys, Act.Echo, () => Echoes(One).Helps > helps, "Leaves their echo behind");
                for (float t = 0f; t < 3.5f && !roots.IsOpen; t += Time.deltaTime)
                {
                    // North through the lane, and then up to the landing behind it.
                    Keys.Stick = One.transform.position.z > roots.Place.z + 7f ? new Vector2(1f, 1f) : Vector2.up;
                    yield return Frame();
                }

                LetGo();
            }

            Assert.That(roots.IsOpen, Is.True, () => $"Through behind an echo ({State(One)}, {roots.State.Phase})");
            Assert.That(roots.State.IsBarred, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheKnot_BreaksUnderABladeAnEchoStruck_AndNotUnderAnyOther()
        {
            yield return Begin();
            var knot = (RootKnot)Lesson(EchoHelpKind.Strike).Way;
            yield return Learn(EchoHelpKind.Strike);
            for (int i = 0; i < 4; i++)
            {
                yield return StrikeKnot(knot, struck: false);
            }

            Assert.That(knot.State.Cut, Is.Zero, "Nothing of it is cut.");
            Assert.That(knot.IsOpen, Is.False);
            for (int i = 0; i < 5 && !knot.IsOpen; i++)
            {
                yield return StrikeKnot(knot, struck: true);
            }

            Assert.That(knot.IsOpen, Is.True, () => $"It breaks ({State(One)})");
            Assert.That(Lesson(EchoHelpKind.Strike).Phase, Is.EqualTo(LessonPhase.Solved));
        }

        IEnumerator StrikeKnot(RootKnot knot, bool struck)
        {
            Whole(One);
            Vector3 way = knot.transform.forward;
            Put(One, Ground(knot.Place - way * 2.2f));
            yield return For(0.15f);
            Keys.Stick = new Vector2(way.x, way.z);
            yield return For(0.12f);
            Keys.Held = Act.Heavy;
            yield return For(0.08f);
            Keys.Held = struck ? Act.Heavy | Act.Echo : Act.Heavy;
            yield return For(0.05f);
            LetGo();
            yield return For(1.1f);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator BothHammers_AreHeldByOneAndTheirEcho_AndNotByOneAlone()
        {
            yield return Begin();
            var hammers = (TwoHammers)Lesson(EchoHelpKind.Guard).Way;
            yield return Learn(EchoHelpKind.Guard);
            int parried = One.ParriesLanded;
            for (int i = 0; i < 4 && One.ParriesLanded == parried; i++)
            {
                yield return StandUnder(hammers, withEcho: false);
            }

            Assert.That(One.ParriesLanded, Is.GreaterThan(parried), "They held one of them.");
            Assert.That(hammers.IsOpen, Is.False, "But not the other.");
            for (int i = 0; i < 6 && !hammers.IsOpen; i++)
            {
                yield return StandUnder(hammers, withEcho: true);
            }

            Assert.That(hammers.IsOpen, Is.True, () => $"Both are held ({State(One)})");
            Assert.That(hammers.State.Phase, Is.EqualTo(HammerPhase.Held));
        }

        /// <summary>On the plate until the hammers have struck once.</summary>
        IEnumerator StandUnder(TwoHammers hammers, bool withEcho)
        {
            Whole(One);
            yield return Until(() => hammers.State.Phase == HammerPhase.Hanging, 4f, "They hang");
            Put(One, Ground(hammers.Place));
            yield return Until(() => hammers.State.Phase == HammerPhase.Raising, 2f, "They swing back");
            for (float t = 0f; t < 3f && hammers.State.Phase == HammerPhase.Raising; t += Time.deltaTime)
            {
                float left = hammers.State.TimeToBlow;
                bool early = withEcho && left > 0.85f && left <= 1f, calls = withEcho && left > 0.6f && left <= 0.72f, late = left > 0.02f && left <= 0.17f;
                Keys.Held = early || late ? Act.Parry : calls ? Act.Echo : Act.None;
                yield return Frame();
            }

            LetGo();
            yield return For(0.7f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverBeginsBeyondThem_HasLearnedThemAll()
        {
            yield return Begin();
            var court = Object.FindAnyObjectByType<PostCourt>();
            court.SetDone(1);
            Put(One, Ground(Course.StartAt));
            yield return Until(() => Party.CheckpointOrder >= 3, 2f, "The checkpoint before the race");
            yield return For(0.2f);
            foreach (EchoHelpKind move in Moves)
            {
                Assert.That(Lesson(move).Phase, Is.EqualTo(LessonPhase.Solved), move.ToString());
                Assert.That(Lesson(move).Way.IsOpen, Is.True, move.ToString());
                Assert.That(EchoHelpLock.IsOpen(move), Is.True, move.ToString());
            }

            Assert.That(court.IsOpen, Is.True);
        }

        // ---- The court ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCourt_CallsNeverMoreThanFive_AndOpensAfterTheSecondFight()
        {
            yield return Begin(2);
            var court = Object.FindAnyObjectByType<PostCourt>();
            Vector3 stands = Ground(court.Middle);
            Put(One, stands);
            Put(Two, stands + Vector3.right);
            yield return Win(court);
            Assert.That(court.IsOpen, Is.True, $"{court.Standing} still stand, {court.Lamps.Count(lamp => lamp.Burns)} lights burn");
            Assert.That(_most, Is.InRange(3, 5));
            Assert.That(_lit, Is.GreaterThan(0), "Somebody carried a light.");
            Assert.That(_shut, Is.True, "The way back was barred while they fought.");
            Assert.That(court.IsShut, Is.False, "And is free again.");
        }

        /// <summary>Both fights. The foes fall by themselves, but not before their light is out.</summary>
        IEnumerator Win(PostCourt court)
        {
            (_most, _lit, _shut) = (0, 0, false);
            var seen = new Dictionary<Enemy, float>();
            for (float t = 0f; t < 90f && !court.IsOpen; t += Time.deltaTime)
            {
                _most = Mathf.Max(_most, court.Standing);
                _lit = Mathf.Max(_lit, court.Lamps.Count(lamp => lamp.Burns));
                _shut |= court.IsShut;
                Whole(One);
                Whole(Two);
                foreach (GuardPost post in new[] { court.First, court.Second })
                {
                    foreach (Enemy foe in post.Alive.Where(foe => foe != null && !foe.IsDead).ToArray())
                    {
                        // Each of them gets a moment to rise and, if they carry one, to have their light put out.
                        seen.TryAdd(foe, t);
                        EchoLamp lamp = court.Lamps.FirstOrDefault(one => one.Burns);
                        if (lamp != null)
                        {
                            lamp.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, isEcho: true, attackerIndex: 0));
                        }
                        else if (t - seen[foe] > 1f)
                        {
                            foe.Drown();
                        }
                    }
                }

                yield return AllFrame();
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheCourt_ShutsBehindThem_AndNobodyStaysOutside()
        {
            yield return Begin(2);
            var court = Object.FindAnyObjectByType<PostCourt>();
            Assert.That(court.IsShut, Is.False);
            Put(Two, Ground(new Vector3(34f, 7.1f, 15f)));
            Put(One, Ground(court.Middle));
            yield return AllUntil(() => court.IsShut, 3f, "It shuts once somebody is in the middle");
            yield return AllFor(0.1f);
            Assert.That(Vector3.Distance(One.transform.position, Two.transform.position), Is.LessThan(6f), () => $"Player 2 is brought in ({State(Two)})");

            // Back the way they came: as far as the mist.
            Put(Two, Ground(new Vector3(34.3f, 8f, 22f)));
            Pad.Stick = Vector2.down;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Whole(One);
                Whole(Two);
                yield return AllFrame();
            }

            LetGo();
            Assert.That(Two.transform.position.z, Is.GreaterThan(20.2f), "Nobody walks out.");

            // Both down: they come back to the checkpoint and can go wherever they like.
            yield return Fell(Two);
            yield return Fell(One);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(2), "The court's own.");
            PartyReturn.Here.TryAgain();
            yield return AllUntil(() => !One.IsDead && !Two.IsDead, 2f, "They try again");
            yield return AllFor(1f);
            Assert.That(court.IsShut, Is.False, () => $"Open until they begin again ({State(One)}; {State(Two)})");
            Assert.That(court.IsOpen, Is.False);
            Assert.That(court.Standing, Is.Zero, "Nobody waits for them at the checkpoint.");
            Put(One, Ground(court.Middle));
            yield return AllUntil(() => court.IsShut, 3f, "And shut again");
            yield return AllUntil(() => court.Standing > 0, 4f, "And the first of them rise again");
            court.SetDone(1);
            Assert.That(court.IsShut, Is.False);
        }

        // ---- The course --------------------------------------------------------------------------------------------------

        /// <summary>All of them wait in the start gate until it drops.</summary>
        IEnumerator Start(params PlayerController[] runners)
        {
            for (int i = 0; i < runners.Length; i++)
            {
                Put(runners[i], Ground(Course.StartAt + new Vector3(i % 2 == 0 ? -0.9f : 0.9f, 0f, i < 2 ? -1.1f : 1.1f)));
            }

            yield return AllUntil(() => Course.LampsLit == 3, 6f, "Three lamps burn");
            Assert.That(Course.IsOn, Is.False);
            yield return AllUntil(() => Course.IsOn, 2f, "The gate drops");
            foreach (PlayerController runner in runners)
            {
                Assert.That(Course.IsRunning(runner.PlayerIndex), Is.True, $"Player {runner.PlayerIndex + 1} runs.");
            }
        }

        /// <summary>From one place to the next, up to the bell's ground or to another one.</summary>
        IEnumerator Run(PlayerController runner, int from = 1, int to = int.MaxValue)
        {
            for (int i = from; i <= to && i < Course.Places.Count; i++)
            {
                Put(runner, Course.Places[i]);
                yield return AllUntil(() => Course.RunOf(runner.PlayerIndex).Reached == i, 2f, $"Place {i} of {Course.Places.Count - 1}, at {Course.Places[i]}");
            }
        }

        /// <summary>Their blade meets the bell.</summary>
        static void Ring(PlayerController runner)
        {
            StrikePlate bell = Object.FindObjectsByType<StrikePlate>(FindObjectsSortMode.None).OrderBy(one => (one.transform.position - Course.BellAt).sqrMagnitude).First();
            bell.ReceiveHit(new HitInfo(10f, AttackKind.Light, 0, Vector3.forward, 0f, attackerIndex: runner.PlayerIndex));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ARunFromPlaceToPlace_IsARecord_AndOpensTheGate()
        {
            yield return Begin();
            yield return Start(One);
            Assert.That(Course.Courier, Is.Not.Null);
            Assert.That(Course.CourierTime, Is.EqualTo(Course.Medals.Bronze).Within(0.01f), "The courier runs for the next medal.");
            Ring(One);
            Assert.That(Gate.IsOpen, Is.False, "Nobody rings from the start.");
            yield return Run(One);

            // By hand, as it is meant.
            Vector3 bell = Course.BellAt;
            for (float t = 0f; t < 6f && Course.IsRunning(0); t += Time.deltaTime)
            {
                Vector3 to = bell - One.transform.position;
                Keys.Stick = new Vector2(to.x, to.z).normalized * (new Vector2(to.x, to.z).magnitude > 1.1f ? 1f : 0f);
                Keys.Held = Mathf.Repeat(t, 0.4f) < 0.1f ? Act.Light : Act.None;
                yield return Frame();
            }

            LetGo();
            CourseRun run = Course.RunOf(0);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Done), () => $"The bell rang ({State(One)})");
            Assert.That(Course.Records.Best[0], Is.EqualTo(run.Time).Within(0.001f));
            Assert.That(CourseRecords.Load(CourseRecords.MileKey).Has(0), Is.True, "It is kept at once.");
            Assert.That(Gate.IsOpen, Is.True);
            Assert.That(Course.Ledger.First, Is.EqualTo(-1), "Alone nobody wins a race.");
            yield return Until(() => !Course.IsOn, 1f, "It is over");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TooSlow_OpensNothing_AndCountsAsAMiss()
        {
            yield return Begin();
            yield return Start(One);
            yield return Run(One);
            Time.timeScale = 6f;
            yield return Until(() => Course.RunOf(0).Time > Course.Medals.Bronze + 1f, 80f, "The time for bronze runs out");
            Time.timeScale = 1f;
            Assert.That(Course.IsRunning(0), Is.True, "They may still finish.");
            Ring(One);
            yield return Until(() => !Course.IsOn, 1f, "It is over");
            Assert.That(Course.RunOf(0).Phase, Is.EqualTo(CoursePhase.Done));
            Assert.That(Gate.IsOpen, Is.False);
            Assert.That(Course.Medals.Missed, Is.EqualTo(1));
            Assert.That(Course.Records.Has(0), Is.True, "A time is a time.");
        }

        /// <summary>Over the edge of the first gap, low over the basin, and over the one before the headland, eight metres higher.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator WhoeverFalls_StandsAtTheirLastPlace_AndTheClockGoesOn([Values(1, 2)] int players)
        {
            yield return Begin(players);
            yield return Start(Party.Players.ToArray());
            var falls = Object.FindAnyObjectByType<MileFalls>();
            foreach ((Vector3 near, Vector3 before) in new[] { (new Vector3(2.2f, 8.68f, 34f), new Vector3(2.2f, 8.7f, 34.2f)), (new Vector3(-20f, 16.98f, 53.6f), new Vector3(-11.5f, 17.5f, 52.5f)) })
            {
                int place = Enumerable.Range(0, Course.Places.Count).OrderBy(i => (Course.Places[i] - near).sqrMagnitude).First();
                yield return Run(One, Course.RunOf(0).Reached + 1, place);
                Put(One, Ground(before));
                yield return AllFor(0.3f);
                float time = Course.RunOf(0).Time, health = One.Life.Health.Current;
                int fell = falls.Falls;
                Keys.Stick = Vector2.right;
                yield return AllUntil(() => falls.Falls > fell || One.IsDead, 4f, $"They fell at {near}");
                LetGo();
                Assert.That(One.IsDead, Is.False, "Nobody lies down for a fall on the course.");
                yield return AllUntil(() => One.IsGrounded, 1f, "They stand again");
                Assert.That(Vector3.Distance(One.transform.position, Course.Places[place]), Is.LessThan(1.5f), () => State(One));
                Assert.That(Course.IsRunning(0), Is.True);
                Assert.That(Course.RunOf(0).Reached, Is.EqualTo(place));
                Assert.That(Course.RunOf(0).Time, Is.GreaterThan(time));
                Assert.That(One.Life.Health.Current, Is.EqualTo(health), "It costs time and nothing else.");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FromTheBell_TheSlideBringsThemDown_AndTheyGoAgain()
        {
            yield return Begin();
            yield return Start(One);
            yield return Run(One);
            Ring(One);
            yield return AllUntil(() => !Course.IsOn, 2f, "It is over");
            var slide = Object.FindAnyObjectByType<RootSlide>();
            float health = One.Life.Health.Current;
            Put(One, Ground(slide.Top));
            yield return AllUntil(() => slide.IsRiding(0), 2f, "The roots take them");
            yield return AllUntil(() => !slide.IsRiding(0), 6f, "and let them go");
            yield return AllFor(1.5f);
            Assert.That(Vector3.Distance(One.transform.position, slide.Foot), Is.LessThan(2f), () => $"At the foot ({State(One)})");
            Assert.That(One.Life.Health.Current, Is.EqualTo(health), "That was no fall.");
            yield return Start(One);
            Assert.That(Course.RunOf(0).Reached, Is.Zero, "From the beginning.");
        }

        /// <summary>A blow too heavy for anybody, as soon as it can reach them.</summary>
        IEnumerator Fell(PlayerController player)
        {
            yield return AllUntil(() =>
            {
                player.ReceiveHit(new IncomingHit(999f, Vector3.back, 0f));
                return player.IsDead;
            }, 4f, $"Player {player.PlayerIndex + 1} is down");
            yield return AllFrame();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator APartnerWhoIsDown_StopsNobody_AndTheGateStaysOpen()
        {
            yield return Begin(2);
            yield return Start(One, Two);
            Put(Two, Course.Places[1]);
            yield return AllUntil(() => Course.RunOf(1).Reached == 1, 2f, "Player 2 is on the way");
            yield return Fell(Two);
            Assert.That(Course.IsRunning(1), Is.False, "Out of this run.");
            Assert.That(Course.IsRunning(0), Is.True, "Player 1 runs on.");
            yield return Run(One);
            Ring(One);
            Assert.That(Gate.IsOpen, Is.True);

            yield return Fell(One);
            yield return AllUntil(() => !One.IsDead && !Two.IsDead, 20f, "They try again");
            Assert.That(Gate.IsOpen, Is.True, "Once open it stays open.");
            Assert.That(Course.IsOn, Is.False);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator APartnerWhoLeaves_StopsNobody_AndNobodyWaitsForThem()
        {
            yield return Begin(2);
            yield return Start(One, Two);
            InputSystem.RemoveDevice(Devices[1]);
            Hands.RemoveAt(1);
            yield return null;
            Party.GoOnWithoutPad();
            yield return AllFor(0.5f);
            Assert.That(Party.Players.Count, Is.EqualTo(1));
            Assert.That(Course.IsRunning(0), Is.True, "Player 1 runs on.");
            Assert.That(Course.IsRunning(1), Is.False);
            yield return Run(One);
            Ring(One);
            Assert.That(Gate.IsOpen, Is.True);
            yield return AllUntil(() => !Course.IsOn, 2f, "It is over");
            yield return Start(One);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheFirstOfTwo_WearsTheWreath_AndBothGetThroughOneGate()
        {
            yield return Begin(2);
            yield return Start(One, Two);
            yield return Run(Two);
            yield return Run(One);
            Ring(Two);
            Ring(One);
            Assert.That(Course.Ledger.First, Is.EqualTo(1));
            Assert.That(Gate.Board.WinnerOf(Gate.Board.Best), Is.EqualTo(1));
            var marks = Object.FindAnyObjectByType<RaceMarks>();
            Assert.That(marks.Wearer, Is.EqualTo(1));
            yield return AllUntil(() => !Course.IsOn, 2f, "The race is over");

            // Whoever can't run it is carried up.
            var slide = Object.FindAnyObjectByType<RootSlide>();
            Assert.That(slide.CarriesUp, Is.True);
            Put(One, Ground(slide.Foot));
            yield return AllUntil(() => slide.IsRiding(0), 4f, "The roots take them");
            yield return AllUntil(() => !slide.IsRiding(0), 6f, "and let them go");
            Assert.That(One.transform.position.y, Is.GreaterThan(slide.Foot.y + 6f), "On the headland.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator LeavingInTheMiddleOfARun_BreaksNothing()
        {
            yield return Begin();
            yield return Start(One);
            Put(One, Course.Places[1]);
            yield return For(0.3f);
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            yield return Begin();
            Assert.That(Course.IsOn, Is.False);
            Assert.That(Gate.IsOpen, Is.False);
            Assert.That(EchoHelpLock.IsOpen(EchoHelpKind.Push), Is.False, "A new try begins without them.");
        }

        // ---- From one end to the other -----------------------------------------------------------------------------------

        /// <summary>For the medals: how long somebody takes who knows the course. Each way writes its time into the log, after "[Mile]".</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ARunnerRunsTheCourse_AndTheirTimeIsWrittenDown([Values] MileWay way)
        {
            yield return Begin();
            Time.captureFramerate = 60;
            Object.FindAnyObjectByType<PostCourt>().SetDone(1);
            Put(One, Ground(Course.StartAt));
            yield return Until(() => Party.CheckpointOrder >= 3, 2f, "The checkpoint before the race");
            yield return Start(One);
            CourseRun run = Course.RunOf(0);
            var runner = new MileRunner(Pad, One, pushes: way != MileWay.Careful);
            runner.Take(MileWays.Course(way));
            for (float t = 0f; t < 160f && Course.IsRunning(0); t += Time.deltaTime)
            {
                runner.Tick(Time.deltaTime);
                yield return Frame();
            }

            LetGo();
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Done), () => $"{way}: the bell rang ({runner.Told}; after{runner.Splits} s)");
            Debug.Log($"[Mile] {way}: {run.Time:F1} s, {Course.Medals.For(run.Time)}; {runner.Falls} falls, {runner.Stuck} times stuck, {runner.Helps} echoes called; each part done after{runner.Splits} s");
        }

        /// <summary>All of them along this way, until everybody is at its end.</summary>
        IEnumerator Along(MileRunner[] runners, float most, string what, params MileLeg[] way)
        {
            foreach (MileRunner runner in runners)
            {
                runner.Take(way);
            }

            yield return AllAtOnce(runners, most, what);
        }

        /// <summary>Until everybody is there, or until something else ends their way.</summary>
        IEnumerator AllAtOnce(MileRunner[] runners, float most, string what, System.Func<bool> ends = null)
        {
            bool Over() => runners.All(runner => runner.IsThere) || ends != null && ends();
            for (float t = 0f; t < most && !Over(); t += Time.deltaTime)
            {
                foreach (MileRunner runner in runners)
                {
                    runner.Tick(Time.deltaTime);
                }

                yield return AllFrame();
            }

            LetGo();
            Assert.That(Over(), Is.True, () => $"{what}: {string.Join("; ", runners.Select(runner => runner.Told))}");
        }

        IEnumerator Solved(EchoHelpKind move)
        {
            yield return AllUntil(() => Lesson(move).Phase == LessonPhase.Solved, 2f, $"The lesson of {move} is solved");
            Assert.That(EchoHelpLock.IsOpen(move), Is.True, move.ToString());
        }

        /// <summary>Two walk in at the cave and out at the gate, through their devices all the way; only the foes in the court fall by themselves.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator APartyOfTwo_GoesFromTheCaveToAshforge()
        {
            yield return Begin(2);
            Time.captureFramerate = 60;
            var court = Object.FindAnyObjectByType<PostCourt>();
            MileRunner[] both = { new MileRunner(Keys, One), new MileRunner(Pad, Two) };
            yield return Along(both, 90f, "Over the gap", MileWays.OverTheGap);
            yield return Solved(EchoHelpKind.Push);
            yield return Along(both, 60f, "Through the snatchers", MileWays.ThroughTheSnatchers);
            yield return Solved(EchoHelpKind.Dodge);
            yield return Along(both, 60f, "Past the knot", MileWays.PastTheKnot);
            yield return Solved(EchoHelpKind.Strike);
            yield return Along(both, 60f, "Under the hammers", MileWays.UnderTheHammers);
            yield return Solved(EchoHelpKind.Guard);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(1), "The hollow's.");

            // The first one in begins the fight, and whoever is still outside is brought in: nobody has to walk on.
            foreach (MileRunner runner in both)
            {
                runner.Take(MileWays.IntoTheCourt);
            }

            yield return AllAtOnce(both, 30f, "Into the court", () => court.IsShut);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(2), "Nobody gets past the court's.");
            yield return Win(court);
            Assert.That(court.IsOpen, Is.True, "Both fights are won.");

            yield return Along(both, 30f, "To the start", MileWays.ToTheStart);
            Assert.That(Party.CheckpointOrder, Is.EqualTo(3), "Nor past the last one.");
            for (int i = 0; i < 3 && !Gate.IsOpen; i++)
            {
                if (i > 0)
                {
                    // Not fast enough, either of them: down with the roots, and once more.
                    var slide = Object.FindAnyObjectByType<RootSlide>();
                    yield return Along(both, 20f, "To the slide", MileWays.ToTheSlide);
                    yield return AllUntil(() => !slide.IsRiding(0) && !slide.IsRiding(1) && One.transform.position.y < 12f && Two.transform.position.y < 12f, 8f, "Down with the roots");
                    yield return Along(both, 20f, "To the start", MileWays.FromTheSlideToTheStart);
                }

                yield return AllUntil(() => Course.IsOn, 12f, "The gate drops");
                both[0].Take(MileWays.Course(MileWay.Long));
                both[1].Take(MileWays.Course(MileWay.Short));
                yield return AllAtOnce(both, 220f, "To the bell");
                Debug.Log($"[Mile] race {i + 1} of two: {string.Join(" and ", Enumerable.Range(0, 2).Select(who => $"{Course.RunOf(who).Time:F1} s ({Course.RunOf(who).Phase}, {both[who].Falls} falls so far)"))}");
            }

            Assert.That(Gate.IsOpen, Is.True, "One of them made bronze.");
            foreach (MileRunner runner in both)
            {
                runner.Take(MileWays.ToAshforge);
            }

            // They leave before both have stopped.
            for (float t = 0f; t < 40f && !StageTravel.IsTravelling; t += Time.deltaTime)
            {
                foreach (MileRunner runner in both)
                {
                    runner.Tick(Time.deltaTime);
                }

                yield return AllFrame();
            }

            Assert.That(StageTravel.IsTravelling, Is.True, () => $"They walk out: {string.Join("; ", both.Select(runner => runner.Told))}");
            yield return ToTheNextStage();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator BehindTheGate_LiesAshforge([Values(1, 2)] int players)
        {
            yield return Begin(players);
            var exit = Object.FindAnyObjectByType<StageExit>();
            Gate.Win(CourseMedal.Bronze, 0);
            yield return AllUntil(() => Gate.IsOpen, 1f, "Bronze opens it");
            Vector3 way = Ground(new Vector3(28f, 20f, 73.4f));
            for (int i = 0; i < players; i++)
            {
                Put(Player(i), way + Vector3.right * (i * 0.8f));
            }

            Assert.That(exit.Gate.Contains(One.transform.position), Is.True, "In the way out.");
            yield return AllUntil(() => StageTravel.IsTravelling, 6f, "They walk out");
            yield return ToTheNextStage();
        }

        /// <summary>What they did is compared, and Ashforge's story told: each page waits for everybody's button.</summary>
        IEnumerator ToTheNextStage()
        {
            Time.captureFramerate = 0;
            LetGo();
            yield return AllFrame();
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == SceneNames.Ashforge && !StageTravel.IsTravelling, 60f, "To Ashforge", Devices.ToArray());
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Ashforge));
        }
    }
}
