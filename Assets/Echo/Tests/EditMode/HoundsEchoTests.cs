using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>What the splinters of echoes do to the two Hounds, and what they do about somebody who drinks. The court is as in <see cref="HoundsBrainTests"/>.</summary>
    public class HoundsEchoTests
    {
        const float Step = 1f / 60f;
        const float Radius = 17.5f;

        static readonly Vector2[] Two = { new Vector2(-4f, 0f), new Vector2(4f, 0f) };

        HoundsConfig _config;
        HoundsBrain _brain;
        Vector2[] _at;

        /// <summary>Which one of them has a flask at the lips; -1: nobody.</summary>
        int _drinks;
        readonly List<HoundEvent> _events = new List<HoundEvent>();

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<HoundsConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Begin(bool again, int seed, params Vector2[] players)
        {
            _brain = new HoundsBrain(_config, Vector2.zero, Radius, seed) { Home = new Vector2(-10f, 10f), HomeHeading = 128f, Together = players.Length > 1 };
            _at = players.ToArray();
            _drinks = -1;
            _events.Clear();
            _brain.Begin(again);
        }

        void Only(HoundsFigure figure, params Vector2[] players)
        {
            Begin(again: true, seed: 1, players);
            _brain.Wanted = figure;
        }

        void Tick()
        {
            _brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true, drinking: i == _drinks)).ToList());
            _events.AddRange(_brain.Events);
            if (_brain.Held >= 0)
            {
                _at[_brain.Held] = _brain.Mouth(_brain.Holder);
            }
        }

        void Until(Func<bool> so, float longest, string what)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick();
            }

            Assert.Fail($"Never: {what}. {_brain.Figure}, {_brain.Dog(0).Act}, {_brain.Dog(1).Act}");
        }

        /// <summary>Whichever of them is as wanted, or -1.</summary>
        int Which(Func<Hound, bool> so) => so(_brain.Dog(0)) ? 0 : so(_brain.Dog(1)) ? 1 : -1;

        void AssertThrownBack(int dog, string when)
        {
            _events.Clear();
            Assert.That(_brain.StrainOpens(dog), Is.True, when);
            Assert.That(_brain.Dog(dog).Act, Is.EqualTo(HoundAct.Reel), when);
            Assert.That(_brain.Dog(dog).IsOpen, Is.True, when);
            Assert.That(_brain.Dog(dog).OpenTime, Is.EqualTo(_brain.Together ? _config.ReelOpenTogether : _config.ReelOpen), when);
            Tick();
            Assert.That(_events.Any(one => one.Kind == HoundEventKind.Reeled && one.Dog == dog), Is.True, $"{when}: it is heard");
        }

        void AssertHolds(int dog, string when)
        {
            HoundAct act = _brain.Dog(dog).Act;
            Assert.That(_brain.StrainOpens(dog), Is.False, when);
            Assert.That(_brain.Dog(dog).Act, Is.EqualTo(act), when);
        }

        // ---- Splinters ------------------------------------------------------------------------------------------------------

        [TestCase(HoundAct.Go)]
        [TestCase(HoundAct.Stare)]
        [TestCase(HoundAct.Guard)]
        [TestCase(HoundAct.Back)]
        [TestCase(HoundAct.Charge)]
        [TestCase(HoundAct.Bite)]
        [TestCase(HoundAct.Snap)]
        public void EnoughSplinters_ThrowItBackAsAParryDoes(HoundAct act)
        {
            Only(HoundsFigure.Hunt, act == HoundAct.Guard ? new[] { Vector2.zero } : Two);
            Until(() => _brain.Figure == HoundsFigure.Hunt && Which(dog => dog.Act == act) >= 0, 60f, act.ToString());
            AssertThrownBack(Which(dog => dog.Act == act), act.ToString());
        }

        [Test]
        public void SplintersEndAChain_ThatAParryOnlyTurnsAside()
        {
            Only(HoundsFigure.Hunt, Two);
            Until(() => Which(dog => dog.Act == HoundAct.Snap && _brain.IsMidChain(dog.Index)) >= 0, 60f, "a chain of snaps");
            int snaps = Which(dog => dog.Act == HoundAct.Snap && _brain.IsMidChain(dog.Index));
            _brain.Parried(snaps);
            Assert.That(_brain.Dog(snaps).Act, Is.EqualTo(HoundAct.Snap), "It goes on.");
            AssertThrownBack(snaps, "In the middle of a chain");
            Assert.That(_brain.IsMidChain(snaps), Is.False);
        }

        [Test]
        public void SplintersWait_WhileItIsInTheAir()
        {
            Only(HoundsFigure.Hunt, Two);
            for (int i = 0; i < 3; i++)
            {
                Until(() => Which(dog => dog.Act == HoundAct.Pounce && dog.Time > Hound.PounceUp && dog.Time < Hound.PounceAt) >= 0, 60f, "a spring");
                int springs = Which(dog => dog.Act == HoundAct.Pounce && dog.Time > Hound.PounceUp && dog.Time < Hound.PounceAt);
                while (_brain.Dog(springs).Act == HoundAct.Pounce && _brain.Dog(springs).Time < Hound.PounceAt)
                {
                    AssertHolds(springs, "In the air");
                    Tick();
                }
            }

            Only(HoundsFigure.Vault, Vector2.zero);
            Until(() => Which(dog => dog.Act == HoundAct.Vault) >= 0, 20f, "over the back");
            int leaps = Which(dog => dog.Act == HoundAct.Vault);
            while (_brain.Dog(leaps).Act == HoundAct.Vault)
            {
                AssertHolds(leaps, "Over the other's back");
                Tick();
            }
        }

        [Test]
        public void Splinters_DoNothing_AsTheyCome_WhileItIsOpen_OrWhereItIsOnlyAMemory()
        {
            Begin(again: false, seed: 1, new Vector2(0f, -10f), new Vector2(1f, -10f));
            for (float t = 0f; t < 30f && _brain.Figure != HoundsFigure.Prowl; t += Step)
            {
                AssertHolds(0, "As they come");
                AssertHolds(1, "As they come");
                Tick();
            }

            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Prowl));
            AssertHolds(0, "It gets up");
            Until(() => _brain.Dog(0).IsFree, 10f, "on its feet");
            AssertThrownBack(0, "On its feet");
            AssertHolds(0, "Open already");

            foreach (int dog in new[] { 0, 1 })
            {
                _brain.Hurt(dog, _brain.Dog(dog).Strength * 0.4f);
            }

            Until(() => _brain.Figure == HoundsFigure.Howl, 60f, "they howl");
            while (_brain.Figure == HoundsFigure.Howl)
            {
                AssertHolds(0, "It howls");
                AssertHolds(1, "It howls");
                Tick();
            }

            Until(() => Which(dog => !dog.Solid) >= 0, 10f, "one is only a memory");
            AssertHolds(Which(dog => !dog.Solid), "A memory");

            _brain.RestAtHome();
            AssertHolds(0, "At home under their tree");
        }

        [Test]
        public void SplintersThrowTheRescuerOff_AndLeaveTheFallenOneAlone()
        {
            Begin(again: true, seed: 1, Two);
            Until(() => _brain.Dog(0).IsFree, 5f, "on its feet");
            _brain.Hurt(0, _brain.Dog(0).Strength);
            Assert.That(_brain.Dog(0).IsDown, Is.True);
            Until(() => _brain.Rescuer != null && _brain.Dog(0).Woken > _config.BreakBack, 20f, "the other one gives it of its light");
            AssertHolds(0, "Down");
            float woken = _brain.Dog(0).Woken;
            Assert.That(_brain.StrainOpens(1), Is.True);
            Assert.That(_brain.Dog(1).Act, Is.EqualTo(HoundAct.Reel));
            Assert.That(_brain.Dog(1).OpenTime, Is.EqualTo(_config.StopOpen), "As if swords had broken it off.");
            Assert.That(_brain.Breaks, Is.EqualTo(1));
            Assert.That(_brain.Dog(0).Woken, Is.EqualTo(woken - _config.BreakBack).Within(0.001f));
        }

        [Test]
        public void HoweverOftenOneIsThrownBack_TheFightGoesOn()
        {
            Begin(again: true, seed: 3, Two);
            var figures = new HashSet<HoundsFigure>();
            HoundsFigure last = _brain.Figure;
            float same = 0f, since = 0f;
            int thrown = 0;
            for (float t = 0f; t < 240f; t += Step)
            {
                Tick();
                figures.Add(_brain.Figure);
                same = _brain.Figure == last ? same + Step : 0f;
                last = _brain.Figure;
                Assert.That(same, Is.LessThan(30f), $"{last} at {t:F1} s");
                since += Step;
                if (since > 3.7f && _brain.StrainOpens(thrown % 2))
                {
                    thrown++;
                    since = 0f;
                }
            }

            Assert.That(thrown, Is.GreaterThan(20));
            Assert.That(figures, Is.SupersetOf(new[] { HoundsFigure.Hunt, HoundsFigure.Drive, HoundsFigure.Cross, HoundsFigure.Feint, HoundsFigure.Vault }));
        }

        // ---- Whoever drinks -------------------------------------------------------------------------------------------------

        /// <summary>Somebody drinks while they get to their feet. True if one of them springs at them as soon as it can.</summary>
        bool Answers(Vector2 at, int seed)
        {
            Begin(again: true, seed, at);
            _drinks = 0;
            Until(() => _brain.Dog(0).Act != HoundAct.Rise && _brain.Dog(1).Act != HoundAct.Rise, 3f, "on their feet");
            int springs = Which(dog => dog.Act == HoundAct.Pounce && dog.Time < 2f * Step);
            Assert.That(springs < 0 || _brain.PreyOf(springs) == 0 && _brain.Figure == HoundsFigure.Prowl, Is.True);
            return springs >= 0;
        }

        [Test]
        public void AboutEveryOtherTime_OneSpringsAtWhoeverDrinksBeforeThem_ButNotFarOff()
        {
            int near = 0, far = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                near += Answers(new Vector2(0f, -2.5f), seed) ? 1 : 0;
                far += Answers(new Vector2(0f, -8f), seed) ? 1 : 0;
            }

            Assert.That(near, Is.InRange(35, 65), "Of a hundred.");
            Assert.That(far, Is.Zero);
        }
    }
}
