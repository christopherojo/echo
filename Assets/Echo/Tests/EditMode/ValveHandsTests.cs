using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Two valves and more than two pairs of hands: they tire, slip off and are relieved.</summary>
    public class ValveHandsTests
    {
        const float Step = 0.02f;

        SaltPansConfig _config;
        ValveHands _hands;

        /// <summary>At which wheel each of them stands; -1 for none.</summary>
        int[] _at;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SaltPansConfig>();
            _config.ValveGrip = 6f;
            _config.ValveGripBack = 3f;
            _hands = new ValveHands(_config, 4);
            _at = new[] { -1, -1, -1, -1 };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Tick(float deltaTime) => _hands.Tick(deltaTime, _at.Length, (one, valve) => _at[one] == valve);

        void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                Tick(Step);
            }
        }

        [Test]
        public void TurningBoth_TiresThoseWhoHold_UntilTheirHandsSlip_AndTheyMayOnlyComeBackRested()
        {
            _at[0] = 0;
            _at[1] = 1;
            Run(5f);
            Assert.That(_hands.IsHeld(0) && _hands.IsHeld(1), Is.True);
            Assert.That(_hands.IsFailing(0), Is.True, "One sees it coming.");
            Assert.That(_hands.Strength(2), Is.EqualTo(1f));
            int slips = 0;
            for (float t = 0f; t < 1.2f; t += Step)
            {
                Tick(Step);
                slips += (_hands.Slipped(0) ? 1 : 0) + (_hands.Slipped(1) ? 1 : 0);
            }

            Assert.That(slips, Is.EqualTo(2), "Each once.");
            Assert.That(_hands.IsHeld(0) || _hands.IsHeld(1), Is.False, "Standing there is not enough.");
            Assert.That(_hands.IsSpent(0), Is.True);
            Run(3.1f);
            Assert.That(_hands.HolderOf(0), Is.EqualTo(0), "Rested, they hold again.");
        }

        [Test]
        public void OneWheelAlone_DoesNotTurn_AndTiresNobody()
        {
            _at[3] = 1;
            Run(30f);
            Assert.That(_hands.HolderOf(1), Is.EqualTo(3));
            Assert.That(_hands.Strength(3), Is.EqualTo(1f));
        }

        [Test]
        public void SomebodyBesideThem_TakesOverAtOnce_AndTheOtherRests()
        {
            _at[0] = _at[2] = 0;
            _at[1] = 1;
            Run(2f);
            Assert.That(_hands.HolderOf(0), Is.EqualTo(0), "Whoever has it keeps it.");
            Assert.That(_hands.IsFree(2), Is.True);
            _at[0] = -1;
            Tick(Step);
            Assert.That(_hands.HolderOf(0), Is.EqualTo(2));
            Run(1.5f);
            Assert.That(_hands.Strength(0), Is.EqualTo(1f), "Relieved in time, they are soon fresh again.");
            Run(3.5f);
            Assert.That(_hands.IsSpent(1), Is.True, "Nobody relieved this one.");
            Assert.That(_hands.HolderOf(0), Is.EqualTo(2));
        }

        [Test]
        public void FourWhoRelieveEachOther_NeverLetTheWheelsStand()
        {
            float turned = 0f;
            for (float t = 0f; t < 24f; t += Step)
            {
                bool first = Mathf.Repeat(t, 8f) < 4f;
                _at[0] = first ? 0 : -1;
                _at[1] = first ? 1 : -1;
                _at[2] = first ? -1 : 0;
                _at[3] = first ? -1 : 1;
                Tick(Step);
                turned += _hands.IsHeld(0) && _hands.IsHeld(1) ? Step : 0f;
            }

            Assert.That(turned, Is.EqualTo(24f).Within(0.1f));
        }

        [Test]
        public void AfterARest_EverybodyIsFresh()
        {
            _at[0] = 0;
            _at[1] = 1;
            Run(6.2f);
            Assert.That(_hands.IsSpent(1), Is.True);
            _hands.Rest();
            Assert.That(_hands.IsSpent(1), Is.False);
            Assert.That(_hands.Strength(0), Is.EqualTo(1f));
            Assert.That(_hands.IsHeld(0), Is.False);
        }
    }
}
