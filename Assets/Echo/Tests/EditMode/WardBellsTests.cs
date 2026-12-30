using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class WardBellsTests
    {
        const int West = 0, East = 1, SouthEast = 2, SouthWest = 3;
        const int One = 0, Two = 1, Three = 2, Four = 3;
        const int Down = -1;

        /// <summary>As in the court.</summary>
        static readonly Vector2[] Places = { new Vector2(14.3f, 440.2f), new Vector2(34.7f, 440.2f), new Vector2(30f, 423.9f), new Vector2(19f, 423.9f) };

        GuardLordConfig _config;
        WardBells _bells;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GuardLordConfig>();
            _bells = new WardBells(_config, Places);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>One bell for each player, beside which they stand; or that they are down.</summary>
        void Stand(params int[] beside)
        {
            Stand(beside.Select(bell => bell == Down ? Places[West] : Places[bell]).ToArray(), beside.Select(bell => bell != Down).ToArray());
        }

        void Stand(Vector2[] at, bool[] standing = null)
        {
            var players = new List<BossTarget>();
            for (int i = 0; i < at.Length; i++)
            {
                players.Add(new BossTarget(i, new Vector3(at[i].x, 6.5f, at[i].y), standing == null || standing[i]));
            }

            _bells.Stand(players);
        }

        int[] Owners() => Enumerable.Range(0, _bells.Count).Select(_bells.Whose).ToArray();

        // ---- One ----------------------------------------------------------------------------------------------------

        [Test]
        public void Alone_BothSilentAtOnceBreakIt()
        {
            Stand(West);
            Assert.That(_bells.Count, Is.EqualTo(2));
            Assert.That(Owners(), Is.EqualTo(new[] { One, One }));
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Silenced));
            Assert.That(_bells.Tick(_config.BellQuietTime * 0.9f), Is.False);
            Stand(East);
            Assert.That(_bells.IsSilent(West), Is.True, "However far they run.");
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void Alone_TooLateIsTooLate_AndTheLightHasCome()
        {
            Stand(West);
            _bells.Strike(West, One);
            _bells.Tick(_config.BellQuietTime * 0.5f);
            Assert.That(_bells.Gone, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(_bells.First, Is.EqualTo(West));
            Assert.That(_bells.Tick(_config.BellQuietTime * 0.6f), Is.True);
            Assert.That(_bells.WasLate(East), Is.True);
            Assert.That(_bells.WasLate(West), Is.False);
            Assert.That(_bells.IsSilent(West), Is.False);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Silenced));
        }

        [Test]
        public void StrikingASilentBellKeepsItSilentNoLonger()
        {
            Stand(West);
            _bells.Strike(West, One);
            _bells.Tick(_config.BellQuietTime * 0.7f);
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Nothing));
            _bells.Tick(_config.BellQuietTime * 0.4f);
            Assert.That(_bells.IsSilent(West), Is.False);
        }

        // ---- Two ----------------------------------------------------------------------------------------------------

        [Test]
        public void Together_EachHasTheBellTheyAreNearestTo_AndTheOtherOneDoesNotAnswerThem()
        {
            Stand(East, West);
            Assert.That(_bells.BellOf(One), Is.EqualTo(East));
            Assert.That(_bells.BellOf(Two), Is.EqualTo(West));
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.NotTheirs));
            Assert.That(_bells.IsRunning, Is.False);
            Assert.That(_bells.Feeding, Is.EqualTo(2));
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Silenced));
            Assert.That(_bells.IsStruck(East), Is.True);
            Assert.That(_bells.BellOf(One), Is.EqualTo(-1), "They have done their part.");
            Assert.That(_bells.BellOf(Two), Is.EqualTo(West));
        }

        [Test]
        public void Together_BeforeTheFirstJointStrokeTheBellsFollowThem_ButNotForAStepOrTwo_AndNotWhileTheTimeRuns()
        {
            Stand(West, East);
            Assert.That(Owners(), Is.EqualTo(new[] { One, Two }));

            // In the middle of the court, a little nearer to the other's: nothing changes.
            var middle = new Vector2(24.5f, 432f);
            Stand(new[] { middle + Vector2.right * 0.5f, middle + Vector2.left * 0.5f });
            Assert.That(Owners(), Is.EqualTo(new[] { One, Two }));
            Stand(East, West);
            Assert.That(Owners(), Is.EqualTo(new[] { Two, One }), "They have changed places.");

            _bells.Strike(East, One);
            Stand(West, East);
            Assert.That(Owners(), Is.EqualTo(new[] { Two, One }));
        }

        [Test]
        public void Together_AtNearlyTheSameMoment_ThenAcross_AndAgain()
        {
            Stand(West, East);
            _bells.Strike(West, One);
            Assert.That(_bells.Tick(_config.TogetherQuietTime + 0.01f), Is.True);
            Assert.That(_bells.WasLate(East), Is.True);
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Silenced), "Too late: this is only a new try.");
            _bells.Tick(_config.TogetherQuietTime * 0.8f);
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.Cracked));
            Assert.That(_bells.Cracks, Is.EqualTo(1));

            // They don't answer for a moment: a wave has to be jumped in between. Now each has the other's.
            Assert.That(Owners(), Is.EqualTo(new[] { Two, One }));
            Assert.That(_bells.Feeding, Is.Zero);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Nothing));
            _bells.Tick(_config.TogetherRest + 0.01f);
            Stand(West, East);
            Assert.That(Owners(), Is.EqualTo(new[] { Two, One }), "It stays that way, wherever they stand.");
            Assert.That(_bells.Strike(West, One), Is.EqualTo(WardStroke.NotTheirs));
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Silenced));
            _bells.Tick(0.2f);
            Assert.That(_bells.Strike(West, Two), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void WithAPartnerDownTheRuleForOneHolds_AndWhatHasCrackedStaysCracked()
        {
            Stand(West, East);
            _bells.Strike(West, One);
            _bells.Strike(East, Two);
            Stand(West, Down);
            _bells.Tick(_config.TogetherRest + 0.01f);
            Assert.That(_bells.Together, Is.False);
            Assert.That(Owners(), Is.EqualTo(new[] { One, One }));
            _bells.Strike(West, One);
            _bells.Tick(1.8f);
            Assert.That(_bells.Strike(East, One), Is.EqualTo(WardStroke.Broken));

            _bells.Reset();
            Stand(West, East);
            _bells.Strike(West, One);
            _bells.Strike(East, Two);
            _bells.Tick(_config.TogetherRest + 0.01f);
            Stand(West, Down);
            Stand(West, East);
            Assert.That(_bells.Cracks, Is.EqualTo(1), "Helped up again.");
            Assert.That(Owners(), Is.EqualTo(new[] { One, Two }), "Each has the nearest again.");
            _bells.Strike(West, One);
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void SomebodyGoesDownWhileTheTimeRuns_AndTheTryIsForgotten()
        {
            Stand(West, East);
            _bells.Strike(West, One);
            Stand(West, Down);
            Assert.That(_bells.IsRunning, Is.False);
            Assert.That(_bells.IsSilent(West), Is.False);
            Assert.That(_bells.Tick(5f), Is.False, "Nobody was late.");
        }

        [Test]
        public void ANewWardStartsWhole()
        {
            Stand(West, East);
            _bells.Strike(West, One);
            _bells.Strike(East, Two);
            _bells.Reset();
            Assert.That(_bells.Cracks, Is.Zero);
            Assert.That(_bells.IsSilent(West) || _bells.IsSilent(East), Is.False);
        }

        // ---- Three and four --------------------------------------------------------------------------------------------

        [TestCase(3)]
        [TestCase(4)]
        public void ThreeAndFour_EverybodyHasABell_AndTheNextOneRoundAfterIt(int players)
        {
            int[] all = Enumerable.Range(0, players).ToArray();
            Stand(all);
            Assert.That(_bells.Count, Is.EqualTo(players));
            Assert.That(Owners(), Is.EqualTo(all));
            for (int i = 0; i < players - 1; i++)
            {
                Assert.That(_bells.Strike(i, i), Is.EqualTo(WardStroke.Silenced));
                Assert.That(_bells.Feeding, Is.EqualTo(players - 1 - i));
            }

            Assert.That(_bells.Strike(players - 1, players - 1), Is.EqualTo(WardStroke.Cracked));
            Assert.That(all.Select(_bells.BellOf), Is.EqualTo(all.Select(one => (one + 1) % players)));

            _bells.Tick(_config.TogetherRest + 0.01f);
            foreach (int one in all.Take(players - 1))
            {
                Assert.That(_bells.Strike(_bells.BellOf(one), one), Is.EqualTo(WardStroke.Silenced));
            }

            Assert.That(_bells.Strike(_bells.BellOf(players - 1), players - 1), Is.EqualTo(WardStroke.Broken));
        }

        [Test]
        public void ThreeAndFour_HaveALittleLongerFromTheFirstStroke_ButOneMissingIsEnoughToFail()
        {
            Stand(West, East, SouthEast, SouthWest);
            _bells.Strike(SouthEast, Three);
            Assert.That(_bells.Tick(_config.TogetherQuietTime + 0.1f), Is.False);
            _bells.Strike(West, One);
            _bells.Strike(SouthWest, Four);
            Assert.That(_bells.First, Is.EqualTo(SouthEast), "The time runs from the first stroke.");
            Assert.That(_bells.Tick(_config.QuietTimeEach * 2f), Is.True);
            Assert.That(Enumerable.Range(0, 4).Where(_bells.WasLate), Is.EqualTo(new[] { East }));
            Assert.That(_bells.Feeding, Is.EqualTo(4));
            Assert.That(_bells.Cracks, Is.Zero);
        }

        [Test]
        public void OfFourOneIsDown_AndTheOthersShareThreeBells()
        {
            Stand(West, Down, SouthEast, SouthWest);
            Assert.That(_bells.Count, Is.EqualTo(3));
            Assert.That(Owners(), Is.EquivalentTo(new[] { One, Three, Four }));
            Assert.That(_bells.BellOf(One), Is.EqualTo(West), "Whoever has the shortest way.");
            Assert.That(_bells.IsSilent(SouthWest), Is.True, "Nobody's: it feeds nothing.");
            Assert.That(_bells.Whose(SouthWest), Is.EqualTo(-1));
            Assert.That(_bells.Strike(SouthWest, Four), Is.EqualTo(WardStroke.Nothing));
            Assert.That(_bells.BellOf(Two), Is.EqualTo(-1));

            Stand(West, Down, Down, SouthWest);
            Assert.That(_bells.Count, Is.EqualTo(2));
            _bells.Strike(_bells.BellOf(One), One);
            Assert.That(_bells.Strike(_bells.BellOf(Four), Four), Is.EqualTo(WardStroke.Cracked));
        }

        [Test]
        public void WithTwoBellsOnly_AThirdPlayerDoesNotBreakAnything()
        {
            _bells = new WardBells(_config, Places.Take(2).ToArray());
            Stand(West, East, SouthEast);
            Assert.That(_bells.Count, Is.EqualTo(2));
            Assert.That(_bells.BellOf(Three), Is.EqualTo(-1));
            _bells.Strike(West, One);
            Assert.That(_bells.Strike(East, Two), Is.EqualTo(WardStroke.Cracked));
        }
    }
}
