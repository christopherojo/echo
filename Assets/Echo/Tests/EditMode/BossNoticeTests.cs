using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Echo.Bosses;
using Echo.Capital;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The scene in which a boss notices the party: its clock, its numbers for every boss, and where the camera stands.</summary>
    public class BossNoticeTests
    {
        const float Frame = 1f / 60f;

        static BossNotice Notice() => new BossNotice { Notices = 1.2f, Wakes = 1.4f, Over = 2f, Back = 3.2f };

        /// <summary>Lets it run to its end, and says at which times that moment came.</summary>
        static List<float> TimesOf(BossNoticeState state, float moment, float frame)
        {
            var times = new List<float>();
            while (!state.IsOver)
            {
                if (state.Passes(moment))
                {
                    times.Add(state.Elapsed);
                }

                state.Tick(frame);
            }

            return times;
        }

        // ---- The clock ------------------------------------------------------------------------------------------------------

        [Test]
        public void ItIsSeenClose_ThenFromBehind_ThenInTheFight()
        {
            var state = new BossNoticeState(Notice());
            Assert.That(state.Shot, Is.EqualTo(NoticeShot.Close));
            state.Tick(1.9f);
            Assert.That(state.Shot, Is.EqualTo(NoticeShot.Close));
            Assert.That(state.Share, Is.EqualTo(0.95f).Within(0.001f));
            state.Tick(0.2f);
            Assert.That(state.Shot, Is.EqualTo(NoticeShot.Over));
            state.Tick(1.2f);
            Assert.That(state.Shot, Is.EqualTo(NoticeShot.Fight));
            Assert.That(state.IsFree, Is.False, "The camera is only just with them again.");
            state.Tick(BossNoticeState.Returns);
            Assert.That(state.IsFree, Is.True);
            Assert.That(state.IsOver, Is.False, "Its name is still there when they can move.");
            state.Tick(1f);
            Assert.That(state.IsOver, Is.True);
        }

        [TestCase(1f / 144f)]
        [TestCase(1f / 60f)]
        [TestCase(0.1f)]
        [TestCase(0.75f)]
        public void EachMoment_ComesOnce(float frame)
        {
            foreach (float moment in new[] { 0f, 1.2f, 1.4f, 2f })
            {
                List<float> times = TimesOf(new BossNoticeState(Notice()), moment, frame);
                Assert.That(times.Count, Is.EqualTo(1), $"The moment at {moment} s.");
                Assert.That(times[0], Is.InRange(moment, moment + frame + 0.001f));
            }
        }

        [Test]
        public void LeavingItEarly_WakesTheBossThen_AndNotAgain()
        {
            var state = new BossNoticeState(Notice());
            state.Tick(0.7f);
            state.Tick(Frame);
            state.Skip();
            Assert.That(state.Shot, Is.EqualTo(NoticeShot.Fight));
            Assert.That(state.WasSkipped, Is.True);
            Assert.That(state.Passes(state.Notices) && state.Passes(state.Wakes), Is.True, "Otherwise its fight would never begin.");
            state.Tick(Frame);
            Assert.That(state.Passes(state.Wakes), Is.False);
            Assert.That(TimesOf(state, state.Wakes, Frame), Is.Empty);
        }

        [Test]
        public void LeavingItEarly_AfterItWoke_DoesNotWakeItTwice()
        {
            var state = new BossNoticeState(Notice());
            state.Tick(1.5f);
            Assert.That(state.Passes(state.Wakes), Is.True);
            state.Tick(Frame);
            state.Skip();
            Assert.That(state.Passes(state.Wakes), Is.False);
        }

        [Test]
        public void InTheFightsView_ThereIsNothingLeftToSkip()
        {
            var state = new BossNoticeState(Notice());
            state.Tick(3.6f);
            state.Skip();
            Assert.That(state.Elapsed, Is.EqualTo(3.6f).Within(0.0001f));
            Assert.That(state.WasSkipped, Is.False);
            state.Finish();
            Assert.That(state.IsOver, Is.True);
        }

        [Test]
        public void ItsName_StandsOnlyInTheFightsView()
        {
            var state = new BossNoticeState(Notice());
            float most = 0f;
            while (!state.IsOver)
            {
                if (state.Shot != NoticeShot.Fight)
                {
                    Assert.That(state.Name, Is.EqualTo(0f));
                }

                most = Mathf.Max(most, state.Name);
                state.Tick(Frame);
            }

            Assert.That(most, Is.EqualTo(1f).Within(0.001f));
            Assert.That(state.Name, Is.EqualTo(0f));
            Assert.That(state.Bars, Is.EqualTo(0f));
            Assert.That(state.Lean, Is.EqualTo(0f));
        }

        [Test]
        public void TheFightsView_LeansTowardTheBossBeforeItIsSeen_AndOnlyThen()
        {
            var state = new BossNoticeState(Notice());
            state.Tick(1.9f);
            Assert.That(state.Lean, Is.EqualTo(0f));
            state.Tick(1.3f);
            Assert.That(state.Lean, Is.EqualTo(1f).Within(0.001f), "At the cut it is where it belongs.");

            var skipped = new BossNoticeState(Notice());
            skipped.Tick(1f);
            skipped.Skip();
            while (!skipped.IsOver)
            {
                Assert.That(skipped.Lean, Is.EqualTo(0f), "It would start to lean with everybody looking on.");
                skipped.Tick(Frame);
            }
        }

        [Test]
        public void ABossWithItsOwnMoment_MovesEverythingAlong()
        {
            var state = new BossNoticeState(Notice(), 1.5f);
            Assert.That(state.Notices, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(state.Wakes, Is.EqualTo(1.7f).Within(0.001f));
            Assert.That(state.Over, Is.EqualTo(2.3f).Within(0.001f));
            Assert.That(state.Back, Is.EqualTo(3.5f).Within(0.001f));

            Assert.That(new BossNoticeState(Notice(), 20f).Notices, Is.LessThan(2f), "Nobody waits that long.");
            Assert.That(new BossNoticeState(Notice(), 0.1f).Notices, Is.GreaterThan(0.8f), "The camera isn't there yet.");
        }

        [Test]
        public void ItIsToldOnce_AndNeverOnARetry()
        {
            var state = new BossEntranceState();
            Assert.That(state.TryTell(), Is.True);
            Assert.That(state.IsActive, Is.False, "The short one doesn't run beside it.");
            Assert.That(state.HasPlayed, Is.True);
            Assert.That(state.TryTell(), Is.False);
            Assert.That(state.TryBegin(), Is.False);
        }

        [Test]
        public void ItCountsWithTheWayHomeOfTheToldScene()
        {
            FieldInfo home = typeof(ToldScene).GetField("Home", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(home, Is.Not.Null);
            Assert.That((float)home.GetRawConstantValue(), Is.EqualTo(BossNoticeState.Returns));
        }

        // ---- The numbers of each boss ---------------------------------------------------------------------------------------

        /// <summary>How long each is busy with its own opening before its first attack can come (s).</summary>
        [TestCase("BELFRY STAG", 3.3f)]
        [TestCase("CLOCKHORN RAM", 3.2f)]
        [TestCase("KILN PANGOLIN", 3.1f)]
        [TestCase("THE CABLEWRIGHT", 3.6f)]
        [TestCase("LANTERN HERON", 6f)] // round, down, and its cry
        [TestCase("THE FERRY WARDEN", 6.36f)]
        [TestCase("GUARD-LORD", 2.1f)]
        [TestCase("CUSTOMS MACHINE", 1.4f)]
        [TestCase("MILL HARE", 1.33f)]
        [TestCase("MIRROR RAY", 1.6f)]
        [TestCase("DRUM CAPTAIN", 3f)]
        public void ThePlayersCanMove_BeforeItsOpeningIsOver(string boss, float opening)
        {
            var state = new BossNoticeState(BossNoticeLink.Load().Of(boss));
            float free = state.Back + BossNoticeState.Returns;
            Assert.That(free, Is.LessThanOrEqualTo(state.Wakes + opening + 0.001f));
            Assert.That(free, Is.InRange(3.5f, 5f), "Long enough to be a scene, short enough to be no wait.");
            Assert.That(state.Over, Is.LessThan(state.Back));
            Assert.That(state.Wakes, Is.LessThanOrEqualTo(state.Back), "It is seen in the fight's view as it wakes, not asleep.");
            if (state.Over > 0f)
            {
                Assert.That(state.Notices, Is.InRange(1f, state.Over - 0.2f), "The camera is with it, and it stops before the picture changes.");
            }
        }

        [Test]
        public void EveryGroundWithAName_HasItsScene()
        {
            PropertyInfo title = typeof(BossGround).GetProperty("BossTitle", BindingFlags.NonPublic | BindingFlags.Instance);
            Type[] grounds = typeof(BossGround).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(BossGround)) && !type.IsAbstract).ToArray();
            Assert.That(grounds, Is.Not.Empty);
            var place = new GameObject("Ground");
            try
            {
                foreach (Type ground in grounds)
                {
                    string name = (string)title.GetValue(place.AddComponent(ground));
                    Assert.That(name == "" || BossNoticeLink.Load().Of(name) != null, Is.True, $"{ground.Name} is called {name}.");
                }
            }
            finally
            {
                Object.DestroyImmediate(place);
            }
        }

        // ---- The camera -----------------------------------------------------------------------------------------------------

        /// <summary>Where a point is in a picture: -1 to 1 across and up, and how far away.</summary>
        static Vector3 Seen(Vector3 point, Vector3 from, Vector3 aim, float wide)
        {
            Vector3 there = Quaternion.Inverse(Quaternion.LookRotation(aim - from)) * (point - from);
            float half = Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad);
            return new Vector3(there.x / there.z / half / (16f / 9f), there.y / there.z / half, there.z);
        }

        [TestCase("BELFRY STAG", 4f, 0.9f)]
        [TestCase("CLOCKHORN RAM", 2.6f, 1.3f)]
        [TestCase("KILN PANGOLIN", 2.4f, 0.8f)]
        [TestCase("DRUM CAPTAIN", 2.7f, 0.45f)]
        [TestCase("THE CABLEWRIGHT", 2.4f, 0.4f)]
        [TestCase("THE FERRY WARDEN", 2.6f, 0.45f)]
        [TestCase("CUSTOMS MACHINE", 2f, 1f)]
        [TestCase("MILL HARE", 2.2f, 0.7f)]
        [TestCase("MIRROR RAY", 2.7f, 1.2f)]
        public void FromBehindIt_ItsHeadIsAtTheSide_AndThePartyIsFree(string boss, float height, float headHalf)
        {
            BossNotice notice = BossNoticeLink.Load().Of(boss);
            foreach (float turned in new[] { 0f, 75f, 200f })
            {
                Vector3 toParty = Quaternion.Euler(0f, turned, 0f) * Vector3.forward, across = Vector3.Cross(Vector3.up, toParty);
                foreach (float away in new[] { 7f, 11f, 16f })
                {
                    var feet = new[] { toParty * away + across, toParty * away - across };
                    Vector3 eye = Vector3.up * height, aim = toParty * away + Vector3.up;
                    Vector3 from = BossNoticeView.Over(notice, eye, toParty, 0.5f);
                    float wide = BossNoticeView.Fit(from, aim, feet, notice.WideBehind, 16f / 9f);
                    string where = $"{boss}, {away} m away";
                    Assert.That(Vector3.Dot(from - eye, toParty), Is.LessThan(0f), where + ": the camera is on its far side.");

                    Vector3 head = Seen(eye, from, aim, wide);
                    Assert.That(head.z, Is.GreaterThan(headHalf), where + ": the camera is not in its head.");
                    Assert.That(Mathf.Abs(head.x), Is.InRange(0.2f, 0.85f), where);
                    Assert.That(Mathf.Abs(head.y), Is.LessThan(0.8f), where);
                    float covers = headHalf / head.z / Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) / (16f / 9f);
                    foreach (Vector3 foot in feet)
                    {
                        Vector3 player = Seen(foot + Vector3.up, from, aim, wide);
                        Assert.That(Mathf.Max(Mathf.Abs(player.x), Mathf.Abs(player.y)), Is.LessThan(0.4f), where + ": they are what it looks at.");
                        bool hidden = Mathf.Abs(player.x - head.x) < covers && Mathf.Abs(player.y - head.y) < covers * (16f / 9f);
                        Assert.That(hidden, Is.False, where + ": its head is before somebody.");
                    }
                }
            }
        }

        [Test]
        public void TheFirstPicture_IsTakenFromWhereItLooks_AndComesNearer()
        {
            var notice = new BossNotice { Round = 90f, Away = 4f, Up = 0.5f };
            Vector3 eye = new Vector3(3f, 2f, 1f);
            Vector3 from = BossNoticeView.Close(notice, eye, Vector3.forward, 0f);
            Assert.That(Vector3.Distance(from, eye + new Vector3(4f, 0.5f, 0f)), Is.LessThan(0.001f), "90 degrees round: at its right.");
            Assert.That(Vector3.Distance(BossNoticeView.Close(notice, eye, Vector3.forward, 1f), eye), Is.LessThan(Vector3.Distance(from, eye)));
        }

        [Test]
        public void ThePicture_GetsWiderOnlyForWhoWouldBeOutside()
        {
            Vector3 from = new Vector3(0f, 3f, 0f), aim = new Vector3(0f, 1f, 14f);
            var close = new[] { new Vector3(-1f, 0f, 14f), new Vector3(1f, 0f, 14f) };
            Assert.That(BossNoticeView.Fit(from, aim, close, 40f, 16f / 9f), Is.EqualTo(40f).Within(0.01f));

            var apart = new[] { new Vector3(-10.5f, 0f, 14f), new Vector3(10.5f, 0f, 14f), new Vector3(0f, 0f, 9f), new Vector3(2f, 0f, 16f) };
            float wide = BossNoticeView.Fit(from, aim, apart, 40f, 16f / 9f);
            Assert.That(wide, Is.GreaterThan(40f));
            foreach (Vector3 foot in apart)
            {
                foreach (Vector3 point in new[] { foot, foot + Vector3.up * 1.8f })
                {
                    Vector3 seen = Seen(point, from, aim, wide);
                    Assert.That(Mathf.Max(Mathf.Abs(seen.x), Mathf.Abs(seen.y)), Is.LessThan(1f), $"{foot} is in the picture.");
                }
            }

            var lost = new[] { new Vector3(-60f, 0f, 14f) };
            Assert.That(BossNoticeView.Fit(from, aim, lost, 40f, 16f / 9f), Is.EqualTo(BossNoticeView.Widest).Within(0.01f));
        }
    }
}
