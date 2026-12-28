using System.Linq;
using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How the players' moves are counted (docs/design/enemies/old-capital.md).</summary>
    public class MoveLedgerTests
    {
        MoveLedger _ledger;
        int _swing;

        [SetUp]
        public void SetUp()
        {
            _ledger = new MoveLedger();
            _swing = 0;
        }

        static HitInfo Blow(AttackKind kind, int step = -1, int charge = 0, bool echo = false) =>
            new HitInfo(10f, kind, step, Vector3.forward, 0f, chargeLevel: charge, isEcho: echo);

        void Land(int player, AttackKind kind, int times = 1, int charge = 0)
        {
            for (int i = 0; i < times; i++)
            {
                _ledger.CountBlow(player, Blow(kind, kind == AttackKind.Light ? 0 : -1, charge), ++_swing);
            }
        }

        [TestCase(AttackKind.Light, 0, GuardMove.LightCombo)]
        [TestCase(AttackKind.Heavy, 0, GuardMove.Heavy)]
        [TestCase(AttackKind.Heavy, 1, GuardMove.ChargedHeavy)]
        [TestCase(AttackKind.Heavy, 2, GuardMove.ChargedHeavy)]
        [TestCase(AttackKind.AerialHeavy, 0, GuardMove.JumpingHeavy)]
        [TestCase(AttackKind.DashHeavy, 0, GuardMove.RollingLunge)]
        [TestCase(AttackKind.Dash, 0, GuardMove.DashSlash)]
        [TestCase(AttackKind.Aerial, 0, GuardMove.Aerial)]
        public void EveryAttackHasItsOwnEntry(AttackKind kind, int charge, GuardMove expected)
        {
            Land(1, kind, charge: charge);

            foreach (GuardMove move in System.Enum.GetValues(typeof(GuardMove)))
            {
                Assert.That(_ledger.Times(1, move), Is.EqualTo(move == expected ? 1 : 0), move.ToString());
                Assert.That(_ledger.Times(0, move), Is.Zero, "The other player did nothing.");
            }
        }

        [Test]
        public void ASwingCountsOnce_HoweverManyItHitsAndHoweverLongItIsLive()
        {
            for (int i = 0; i < 5; i++)
            {
                _ledger.CountBlow(0, Blow(AttackKind.Heavy), 7);
                _ledger.CountBlow(1, Blow(AttackKind.Heavy), 7);
            }

            Assert.That(_ledger.Times(0, GuardMove.Heavy), Is.EqualTo(1));
            Assert.That(_ledger.Times(1, GuardMove.Heavy), Is.EqualTo(1));
        }

        [Test]
        public void AWholeComboIsOneMove_AlsoIfOnlyItsLastCutLands()
        {
            for (int step = 0; step < 3; step++)
            {
                _ledger.CountBlow(0, Blow(AttackKind.Light, step), 10 + step);
            }

            _ledger.CountBlow(0, Blow(AttackKind.Light, 2), 15);

            Assert.That(_ledger.Times(0, GuardMove.LightCombo), Is.EqualTo(2));
        }

        [Test]
        public void EchoesHazardsAndStrangersDontCountAsBlows()
        {
            _ledger.CountBlow(0, Blow(AttackKind.Heavy, echo: true), 1);
            _ledger.CountBlow(-1, Blow(AttackKind.Heavy), 2);
            _ledger.CountBlow(MoveLedger.Players, Blow(AttackKind.Heavy), 3);
            _ledger.CountBlow(0, Blow(AttackKind.None), 4);

            Assert.That(_ledger.Total(0) + _ledger.Total(1), Is.Zero);
        }

        [Test]
        public void HabitsHaveTheirOwnEntries()
        {
            _ledger.CountParry(0);
            _ledger.CountRoll(0);
            _ledger.CountRoll(0);
            _ledger.CountEcho(1);

            Assert.That(_ledger.Times(0, GuardMove.Parry), Is.EqualTo(1));
            Assert.That(_ledger.Times(0, GuardMove.Roll), Is.EqualTo(2));
            Assert.That(_ledger.Times(1, GuardMove.Echo), Is.EqualTo(1));
        }

        [Test]
        public void ALongStageWeighsNoMoreThanAShortOne()
        {
            _ledger.BeginStage("Long");
            Land(0, AttackKind.Heavy, 300);
            _ledger.BeginStage("Short");
            Land(0, AttackKind.Aerial, 20);

            float[] shares = _ledger.Shares(0);
            Assert.That(shares[(int)GuardMove.Heavy], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(shares[(int)GuardMove.Aerial], Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void AStageBegunAgainGoesOnWhereItWas_AndOneSomebodyMissedDoesntCountForThem()
        {
            _ledger.BeginStage("A");
            Land(0, AttackKind.Heavy, 30);
            _ledger.BeginStage("B");
            Land(1, AttackKind.Heavy, 60);
            _ledger.BeginStage("A");
            Land(0, AttackKind.Aerial, 30);

            float[] shares = _ledger.Shares(0);
            Assert.That(shares[(int)GuardMove.Heavy], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(_ledger.Shares(1)[(int)GuardMove.Heavy], Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ANewSceneNumbersItsSwingsAnew_AndTheFirstOneStillCounts()
        {
            _ledger.BeginStage("A");
            _ledger.CountBlow(0, Blow(AttackKind.Heavy), 1);
            _ledger.BeginStage("B");
            _ledger.CountBlow(0, Blow(AttackKind.Heavy), 1);

            Assert.That(_ledger.Times(0, GuardMove.Heavy), Is.EqualTo(2));
        }

        [Test]
        public void SharesAddUpToAll_AlsoWithTooLittleToGoBy()
        {
            Assert.That(_ledger.Shares(0).Sum(), Is.EqualTo(1f).Within(0.001f));
            Land(0, AttackKind.Aerial, 13);
            Assert.That(_ledger.Shares(0).Sum(), Is.EqualTo(1f).Within(0.001f));
            Land(0, AttackKind.DashHeavy, 200);
            Assert.That(_ledger.Shares(0).Sum(), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void WhoDidTooLittle_IsFilledUpWithTheGuardsSchool()
        {
            float[] nobody = _ledger.Shares(0);
            foreach (GuardMove move in new[] { GuardMove.LightCombo, GuardMove.Heavy, GuardMove.DashSlash, GuardMove.Parry })
            {
                Assert.That(nobody[(int)move], Is.EqualTo(0.25f).Within(0.001f));
            }

            Land(0, AttackKind.Aerial, 30);
            float[] half = _ledger.Shares(0);
            Assert.That(half[(int)GuardMove.Aerial], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(half[(int)GuardMove.Parry], Is.EqualTo(0.125f).Within(0.001f));

            Land(0, AttackKind.Aerial, 30);
            Assert.That(_ledger.Shares(0)[(int)GuardMove.Parry], Is.Zero, "Sixty moves are enough to go by.");
        }

        [Test]
        public void TheCampaignsOwnLedgerStartsAfreshWhenCleared()
        {
            MoveLedger.Current.Count(0, GuardMove.Heavy, 5);
            Assert.That(MoveLedger.Current.Times(0, GuardMove.Heavy), Is.GreaterThanOrEqualTo(5));
            MoveLedger.Clear();
            Assert.That(MoveLedger.Current.Total(0), Is.Zero);
        }
    }
}
