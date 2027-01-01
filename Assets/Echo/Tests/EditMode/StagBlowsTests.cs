using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Belfry Stag's own blows: whom they reach (N406), and when.</summary>
    public partial class StagBrainTests
    {
        Vector2 Right => new Vector2(_brain.Forward.y, -_brain.Forward.x);

        /// <summary>So far ahead of its middle and so far to its right.</summary>
        Vector3 From(float ahead, float right)
        {
            Vector2 at = _brain.Position + _brain.Forward * ahead + Right * right;
            return new Vector3(at.x, 0f, at.y);
        }

        [Test]
        public void GettingUp_ItComesRoundToWhoeverIsNearest_AndFacesThemAtTheEnd()
        {
            _brain.Begin();
            var nearest = new Vector2(-3f, -7f);
            List<BossTarget> players = Players(new Vector2(2f, -12f), nearest);
            float took = 0f, was = _brain.Heading, quickest = 0f;
            Until(() => _brain.Phase != StagPhase.Rise, () =>
            {
                if (_brain.PhaseTime < StagBrain.RiseTime / 3f - Step)
                {
                    Assert.AreEqual(StagBrain.RestHeading, _brain.Heading, "First it only wakes.");
                }

                quickest = Mathf.Max(quickest, Mathf.Abs(Mathf.DeltaAngle(was, _brain.Heading)));
                was = _brain.Heading;
                took += Step;
                return players;
            });
            Assert.Less(Vector2.Angle(_brain.Forward, nearest - _brain.Position), 1f);
            Assert.Less(quickest / Step, 100f, "It comes round softly.");
            Assert.That(took, Is.EqualTo(StagBrain.RiseTime).Within(0.05f), "The opening takes as long as ever.");
        }

        [Test]
        public void ItsRack_StrikesOneAfterTheOther_AsItGoesAcross()
        {
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Rake, () => Before());
            float first = _brain.TimeToRack(From(1.5f, 2.6f)), last = _brain.TimeToRack(From(1.5f, -2.6f));
            Assert.Greater(first, 0f);
            Assert.Greater(last - first, 0.2f);
            Assert.AreEqual(-1f, _brain.TimeToRack(From(-2f, 0f)));
        }

        [Test]
        public void ItsRisingRack_LeavesItsSideAndItsBackFree()
        {
            Wake(Players(new Vector2(0f, -10f)));
            Until(() => _brain.Phase == StagPhase.Toss, () => new List<BossTarget> { new BossTarget(0, From(1.5f, 0f) + Vector3.up * 1.5f, true, plunging: true) }, 3f);
            Assert.Greater(_brain.TimeToHeavy(From(5f, 0f)), 0f);
            Assert.Greater(_brain.TimeToHeavy(From(-1f, 0f)), 0f, "Its neck comes up too.");
            Assert.AreEqual(-1f, _brain.TimeToHeavy(From(0f, 2.6f)));
            Assert.AreEqual(-1f, _brain.TimeToHeavy(From(-2.5f, 0f)));
        }

        [Test]
        public void ItsKick_ReachesOnlyStraightBehindIt()
        {
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Kick, () => Before(-3f), 30f);
            Assert.Greater(_brain.TimeToHeavy(From(-_config.KickReach + 0.1f, 0f)), 0f);
            Assert.AreEqual(-1f, _brain.TimeToHeavy(From(-_config.KickReach - 0.1f, 0f)));
            Assert.AreEqual(-1f, _brain.TimeToHeavy(From(-3f, 1.6f)));
        }

        [Test]
        public void AHeldBackRake_ComesThatMuchLater_AndSaysSo()
        {
            _config.HoldChance = 1f;
            _config.DigChance = 0f;
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Rake, () => Before());
            Assert.AreEqual(0f, _brain.Holds, "Never in its first part.");
            Build();
            After(1, () => Before());
            Until(() => _brain.Phase == StagPhase.Rake && _brain.Attack == StagAttack.Rake, () => Before());
            Assert.AreEqual(_config.HoldTime, _brain.Holds);
            List<BossTarget> stands = Before();
            float said = _brain.TimeToRack(stands[0].Position), waited = 0f;
            Assert.That(said, Is.EqualTo(StagSwing.When(0, 0f) + _config.HoldTime - _brain.PhaseTime).Within(0.03f));
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Rake), () => { waited += Step; return stands; }, 3f);
            Assert.That(waited, Is.EqualTo(said).Within(0.06f));
        }

        [Test]
        public void AfterItsFirstSwing_EitherTheSecondComes_OrItsRackGoesIntoTheEarth()
        {
            _config.HoldChance = 0f;
            _config.DigChance = 1f;
            After(1, () => Before());
            var dug = new List<bool>();
            StagPhase was = _brain.Phase;
            bool raked = false;
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(Before());
                if (_brain.Phase != was && was == StagPhase.Rake && raked)
                {
                    dug.Add(_brain.Phase == StagPhase.Snare);
                }

                was = _brain.Phase;
                raked = _brain.Phase == StagPhase.Rake && _brain.Attack == StagAttack.Rake;
            }

            Assert.IsFalse(dug[0], "The first is as it was.");
            CollectionAssert.Contains(dug, true);
            Assert.IsFalse(Enumerable.Range(1, dug.Count - 1).Any(i => dug[i] && dug[i - 1]), "Never twice running.");
        }

        [Test]
        public void WhoeverDrinksWithinItsReach_IsAnswered_ButNotEveryTime([Values(0f, 1f)] float chance)
        {
            Build(posts: false);
            _config.DrinkChance = chance;
            var at = new Vector3(0f, 0f, -9f);
            Wake(new List<BossTarget> { new BossTarget(0, at, true) });
            Until(() => _brain.Phase != StagPhase.Stalk, new List<BossTarget> { new BossTarget(0, at, true, drinking: true) });
            Assert.AreEqual(chance > 0f ? StagPhase.Leap : StagPhase.Scrape, _brain.Phase);
        }

        [Test]
        public void WhoeverIsDoneDrinkingBeforeItIsFree_GetsAwayWithIt()
        {
            Build(posts: false);
            _config.DrinkChance = 1f;
            var at = new Vector3(0f, 0f, -9f);
            List<BossTarget> stands = Players(new Vector2(0f, -9f));
            Wake(stands);
            Until(() => _brain.Phase == StagPhase.Scrape, stands);
            Until(() => _brain.PhaseTime > 0.6f, new List<BossTarget> { new BossTarget(0, at, true, drinking: true) });
            Until(() => _brain.Phase == StagPhase.Stalk, stands);
            Tick(stands);
            Assert.AreEqual(StagPhase.Stalk, _brain.Phase);
            Assert.AreEqual(0, _brain.Attacks(StagAttack.Leap));
        }
    }
}
