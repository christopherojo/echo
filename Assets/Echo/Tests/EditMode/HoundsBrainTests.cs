using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The two Hounds in a round court round the origin, as large as in the scene.</summary>
    public class HoundsBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 17.5f;

        HoundsConfig _config;
        HoundsBrain _brain;
        Vector2[] _at;
        readonly List<HoundHit> _hits = new List<HoundHit>();
        readonly List<HoundEvent> _events = new List<HoundEvent>();

        Hound Dawn => _brain.Dog(HoundsBrain.Dawn);
        Hound Dusk => _brain.Dog(HoundsBrain.Dusk);

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<HoundsConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Begin(bool again, params Vector2[] players)
        {
            _brain = new HoundsBrain(_config, Vector2.zero, Radius) { Home = new Vector2(-10f, 10f), HomeHeading = 128f, Together = players.Length > 1 };
            _at = players;
            _hits.Clear();
            _events.Clear();
            _brain.Begin(again);
        }

        void Tick()
        {
            _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList()));
            _events.AddRange(_brain.Events);
        }

        void Until(Func<bool> so, float longest, string what, Action before = null)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                before?.Invoke();
                Tick();
            }

            Assert.Fail($"Never: {what}. {Now()}");
        }

        string Now() => $"{_brain.Figure} {_brain.FigureTime:F1} s, Dawn {Dawn.Act} at {Dawn.Position}, Dusk {Dusk.Act} at {Dusk.Position}, party {string.Join(" ", _at)}";

        /// <summary>One player moves toward a place as fast as they can run.</summary>
        void Run(int who, Vector2 to, float speed = 7f) => _at[who] = Vector2.MoveTowards(_at[who], to, speed * Step);

        void Only(HoundsFigure figure, params Vector2[] players)
        {
            Begin(again: true, players);
            _brain.Wanted = figure;
            Until(() => _brain.Figure == figure, 10f, figure.ToString());
            _hits.Clear();
        }

        Hound Open => Dawn.IsOpen ? Dawn : Dusk.IsOpen ? Dusk : null;

        // ---- Coming ---------------------------------------------------------------------------------------------------------

        [Test]
        public void TheyLeapIn_RunRoundTheParty_LieDown_AndRiseAtAStep()
        {
            Begin(again: false, new Vector2(-1f, -10f), new Vector2(1f, -10f));
            Until(() => Dawn.Act == HoundAct.Arrive, 2f, "the first leaps in");
            Assert.That(Dusk.Act, Is.EqualTo(HoundAct.Away), "One after the other");
            Until(() => _brain.Figure == HoundsFigure.Lie, 14f, "they lie before the party", () =>
            {
                if (Dawn.Act == HoundAct.LieDown || Dawn.Act == HoundAct.Lie)
                {
                    Assert.That((Dawn.Position - Dusk.Position).magnitude, Is.GreaterThan(1.7f), "The second doesn't run over the first");
                }
            });
            Assert.That((Dawn.Position - Dusk.Position).magnitude, Is.GreaterThan(2f));
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.Zero, "No light yet");
            for (int i = 0; i < 120; i++)
            {
                Tick();
            }

            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Lie), "They wait");
            _at[0] += new Vector2(0f, 0.7f);
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they get up");
        }

        [Test]
        public void WhoeverWalksOn_CutsItShort_AndTheSecondTimeTheyRiseAtOnce()
        {
            Begin(again: false, new Vector2(0f, -10f));
            Until(() => _brain.Figure == HoundsFigure.Prowl, 5f, "the fight begins", () => { if (Dusk.Act == HoundAct.Go) Run(0, Vector2.zero); });
            Begin(again: true, new Vector2(0f, -10f));
            Assert.That(Dawn.Act, Is.EqualTo(HoundAct.Rise));
            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Prowl));
        }

        // ---- What they do ---------------------------------------------------------------------------------------------------

        [Test]
        public void Crossing_CatchesWhoeverStands_AndMissesWhoeverStepsOutOfTheLine()
        {
            Only(HoundsFigure.Cross, new Vector2(1f, 0f));
            Until(() => _hits.Any(hit => hit.Blow == HoundBlow.Bite), 6f, "both bite");
            Assert.That(_hits.Select(hit => hit.Dog).Distinct().Count(), Is.EqualTo(2), "From both sides");

            Only(HoundsFigure.Cross, new Vector2(1f, 0f));
            Vector2 aside = Vector2.zero;
            Until(() => Dawn.Act == HoundAct.Skid && Dusk.Act == HoundAct.Skid, 6f, "both miss and skid", () =>
            {
                if (Dawn.Act == HoundAct.Charge && aside == Vector2.zero)
                {
                    aside = _at[0] + new Vector2(Dawn.Way.y, -Dawn.Way.x) * 2.6f;
                }

                if (aside != Vector2.zero)
                {
                    Run(0, aside);
                }
            });
            Assert.That(_hits, Is.Empty);
            Assert.That(Dawn.IsOpen && Dusk.IsOpen);
        }

        [Test]
        public void OverTheBack_LandsOnWhoeverStands_AndMissesWhoeverRunsInUnderIt()
        {
            Only(HoundsFigure.Vault, new Vector2(0f, -2f));
            Until(() => _hits.Any(hit => hit.Blow == HoundBlow.Landing), 8f, "it comes down on them");

            Only(HoundsFigure.Vault, new Vector2(0f, -2f));
            Hound flat = null;
            Until(() => _events.Any(one => one.Kind == HoundEventKind.Landed), 8f, "it comes down", () =>
            {
                flat = Dawn.Act == HoundAct.Flat ? Dawn : Dusk.Act == HoundAct.Flat ? Dusk : flat;
                if (Dawn.Act == HoundAct.Vault || Dusk.Act == HoundAct.Vault)
                {
                    Run(0, flat.Position + flat.Right * 1.3f);
                }
            });
            Assert.That(_hits, Is.Empty);
            Assert.That(flat.IsOpen, "Its back is still there to be struck");
        }

        [Test]
        public void TheRing_ClosesOnWhoeverStands_AndLetsWhoeverGoesThroughTheGapOut()
        {
            Only(HoundsFigure.Herd, new Vector2(0f, 0f));
            Until(() => _hits.Count > 0, 9f, "it closes");
            Assert.That(_hits.First().Blow, Is.EqualTo(HoundBlow.Pounce), "In the middle nothing touches them until it has closed");

            Only(HoundsFigure.Herd, new Vector2(0f, 0f));
            Vector2 way = Vector2.zero;
            float apart = 180f;
            Until(() => Dawn.IsOpen && Dusk.IsOpen, 9f, "they run into nothing", () =>
            {
                // Out where they have just passed each other.
                float now = Vector2.Angle(Dawn.Position - _at[0], Dusk.Position - _at[0]);
                if (way == Vector2.zero && _brain.FigureTime > 2f && apart < 25f && now > apart)
                {
                    way = (Dawn.Position + Dusk.Position - _at[0] * 2f).normalized;
                }

                apart = now;
                if (way != Vector2.zero)
                {
                    Run(0, way * 14f);
                }
            });
            Assert.That(_hits, Is.Empty, "Through the gap");
        }

        [Test]
        public void ItTakesHold_Drags_AndShakingOrAPartnersBladeMakesItLetGo()
        {
            Only(HoundsFigure.Tug, new Vector2(0f, 0f));
            Until(() => _brain.Held == 0, 9f, "it takes hold");
            Vector2 before = _brain.Holder.Position;
            for (int i = 0; i < 40; i++)
            {
                _at[0] = _brain.Mouth(_brain.Holder);
                Tick();
            }

            Assert.That((_brain.Holder.Position - before).magnitude, Is.GreaterThan(1f), "It drags them along");
            Hound dog = _brain.Holder;
            for (int i = 0; i < _config.Shakes; i++)
            {
                Assert.That(_brain.Held, Is.Zero);
                _brain.Shake(0);
            }

            Assert.That(_brain.Held, Is.EqualTo(-1));
            Assert.That(dog.IsOpen);

            Only(HoundsFigure.Tug, new Vector2(0f, 0f), new Vector2(6f, 0f));
            Until(() => _brain.Held >= 0, 14f, "it takes hold of one of two");
            dog = _brain.Holder;
            Assert.That(_brain.ShareOf(dog.Index, dog.Right, false), Is.GreaterThan(1f));
            _brain.Hurt(dog.Index, 10f);
            Assert.That(_brain.Held, Is.EqualTo(-1), "One cut into its ribs is enough");
            Assert.That(dog.Act, Is.EqualTo(HoundAct.Reel));
        }

        [Test]
        public void TheOther_ComesForWhoeverStaysWithAnOpenOne()
        {
            Only(HoundsFigure.Cross, new Vector2(1f, 0f));
            Until(() => Dawn.Act == HoundAct.Bite, 6f, "it bites");
            _brain.Parried(HoundsBrain.Dawn);
            Until(() => _brain.Figure == HoundsFigure.After && Dawn.IsOpen, 3f, "one is open", () => { });
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Dog == HoundsBrain.Dusk), 5f, "the other comes", () => _at[0] = Dawn.IsOpen ? Dawn.Position + Dawn.Right * 1.3f : _at[0]);
        }

        // ---- Where a blade gets in ------------------------------------------------------------------------------------------

        [Test]
        public void OnlyFromTheSide_ABladeGetsIn()
        {
            Begin(again: true, new Vector2(0f, -5f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.EqualTo(_config.RibsShare));
            Assert.That(_brain.ShareOf(0, -Dawn.Right, false), Is.EqualTo(_config.RibsShare), "From either side");
            Assert.That(_brain.ShareOf(0, Dawn.Forward, false), Is.Zero, "Not from behind");
            Assert.That(_brain.ShareOf(0, -Dawn.Forward, false), Is.Zero, "Nor from the front");
            Assert.That(_brain.ShareOf(0, Dawn.Right, true), Is.Zero, "Nor from above: the blades on its back");
            _brain.Parried(HoundsBrain.Dawn);
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.EqualTo(_config.OpenShare));
            Assert.That(_brain.ShareOf(0, Dawn.Right, true), Is.Zero);
        }

        [Test]
        public void AnOpenOne_TakesOnlySoMuch_ThenItIsOff()
        {
            Begin(again: true, new Vector2(0f, -5f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            _brain.Parried(HoundsBrain.Dawn);
            _brain.Hurt(HoundsBrain.Dawn, _config.OpenLimit * 0.6f);
            Assert.That(Dawn.IsOpen);
            _brain.Hurt(HoundsBrain.Dawn, _config.OpenLimit * 0.6f);
            Assert.That(Dawn.IsOpen, Is.False);
        }

        // ---- Down and up again ----------------------------------------------------------------------------------------------

        float Sleep(bool together, Action during = null)
        {
            Begin(again: true, together ? new[] { new Vector2(0f, -14f), new Vector2(2f, -14f) } : new[] { new Vector2(0f, -14f) });
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Assert.That(Dawn.IsDown);
            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Watch));
            float slept = 0f;
            Until(() => !Dawn.IsDown, 60f, "it wakes", () =>
            {
                slept += Step;
                during?.Invoke();
            });
            Assert.That(Dawn.Share, Is.EqualTo(_config.WakeStrength).Within(0.001f), "With a part of its strength");
            return slept;
        }

        [Test]
        public void TheOther_GetsAFallenOneUp_LaterAgainstOnePlayer_AndLaterWhileItIsKeptAwayOrStruck()
        {
            float together = Sleep(true), alone = Sleep(false);
            Assert.That(together, Is.InRange(_config.WakeTime, _config.WakeTime * 1.4f));
            Assert.That(alone, Is.GreaterThan(together + 3f));
            bool nudged = false;
            Sleep(true, () => nudged |= Dusk.Act == HoundAct.Nudge);
            Assert.That(nudged);
            float kept = Sleep(true, () => { if (Dusk.IsFree) _brain.Parried(HoundsBrain.Dusk); });
            Assert.That(kept, Is.GreaterThan(together + 2f), "Its pace drops while the other is off its feet");
            float struck = Sleep(true, () => { if (_brain.Waking > 0.5f) _brain.Hurt(HoundsBrain.Dawn, 20f); });
            Assert.That(struck, Is.InRange(together + 1f, together + _config.SetBackMost + 1f), "Blows set it back, but only so far");
        }

        [Test]
        public void TheOneOnGuard_SpringsAtSomebody_EvenWithOneOnEitherSide()
        {
            Begin(again: true, new Vector2(0f, -5f), new Vector2(2f, -5f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => Dusk.Act == HoundAct.Guard, 8f, "it guards", () => { _at[0] = Dusk.Position + Dusk.Right * 1.4f; _at[1] = Dusk.Position - Dusk.Right * 1.41f; });
            bool other = false;
            Until(() => Dusk.Act == HoundAct.Pounce, _config.GuardTime + 0.7f, "it springs", () =>
            {
                // Now this one is nearer, now that one.
                other = !other;
                _at[0] = Dusk.Position + Dusk.Right * (other ? 1.3f : 1.5f);
                _at[1] = Dusk.Position - Dusk.Right * 1.4f;
            });
        }

        [Test]
        public void ASpring_LandsShortOfTheOther_AndStillCatchesWhoeverIsBesideIt()
        {
            Begin(again: true, new Vector2(0f, -5f), new Vector2(0f, -8f));
            _brain.Wanted = HoundsFigure.Tug;
            int landed = 0;
            for (int i = 0; i < 60 * 120; i++)
            {
                // One always stands at the flank of whichever is open or holds the other.
                Hound beside = _brain.Holder ?? Open;
                _at[1] = beside != null ? beside.Position + beside.Right * 1.35f : _at[1];
                _at[0] = _brain.Held == 0 ? _brain.Mouth(_brain.Holder) : _at[0];
                Tick();
                foreach (HoundEvent one in _brain.Events)
                {
                    Hound other = _brain.Other(_brain.Dog(one.Dog));
                    if (one.Kind == HoundEventKind.Landed && other.Act == HoundAct.Tug)
                    {
                        landed++;
                        Assert.That((_brain.Dog(one.Dog).Position - other.Position).magnitude, Is.GreaterThan(1.2f), Now());
                    }
                }
            }

            Assert.That(landed, Is.GreaterThan(2));
            Assert.That(_hits.Any(hit => hit.Blow == HoundBlow.Pounce && hit.Id == 1), "Whoever frees the other has to look round");
        }

        [Test]
        public void ItIsWon_WhenBothAreDownAtOnce_AndTheyGoHome()
        {
            Begin(again: true, new Vector2(0f, -5f), new Vector2(2f, -5f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            for (int i = 0; i < 120; i++)
            {
                Tick();
            }

            Assert.That(_brain.IsWon, Is.False);
            _brain.Hurt(HoundsBrain.Dusk, 9999f);
            Assert.That(_brain.IsWon);
            _hits.Clear();
            Until(() => _brain.IsHome, _config.HomeMost + 1f, "they rest");
            Assert.That(_hits, Is.Empty);
            Assert.That(Dawn.Act == HoundAct.Rest && Dusk.Act == HoundAct.Rest);
            Assert.That((Dawn.Position - _brain.Home).magnitude, Is.LessThan(0.2f));
        }

        // ---- The light ------------------------------------------------------------------------------------------------------

        [Test]
        public void TheyHowl_ThenOnlyOneIsSolid_ThenTheOther_AndAFallCallsBothBack()
        {
            Begin(again: true, new Vector2(0f, 0f), new Vector2(2f, 0f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, Dawn.Strength * 0.4f);
            _brain.Hurt(HoundsBrain.Dusk, Dusk.Strength * 0.4f);
            Until(() => _brain.Howls == 1, 25f, "they howl");
            Until(() => !Dawn.Solid, 3f, "night: Dawn is a memory");
            Assert.That(Dusk.Solid);
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.Zero);
            _hits.Clear();
            Until(() => Dawn.Solid && !Dusk.Solid, 40f, "morning: the other way round", () => Assert.That(_hits.All(hit => _brain.Dog(hit.Dog).Solid), "A memory hurts nobody"));
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => Dusk.Solid, 3f, "the other is called back");
            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Watch));
        }

        // ---- All in all -----------------------------------------------------------------------------------------------------

        [Test]
        public void TheyDoEverything_StayInTheCourt_AndNeverJump()
        {
            Begin(again: true, new Vector2(0f, -6f), new Vector2(3f, -6f));
            var last = new[] { Dawn.Position, Dusk.Position };
            var random = new System.Random(5);
            var goal = new Vector2[2];
            int inside = 0;
            for (int i = 0; i < 60 * 300; i++)
            {
                for (int who = 0; who < 2; who++)
                {
                    if ((_at[who] - goal[who]).magnitude < 0.3f || i % 200 == 0)
                    {
                        float angle = (float)random.NextDouble() * 6.28f;
                        goal[who] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (float)random.NextDouble() * 16.5f;
                    }

                    if (_brain.Held == who)
                    {
                        _at[who] = _brain.Mouth(_brain.Holder);
                    }
                    else
                    {
                        Run(who, goal[who], 5f);
                    }
                }

                Tick();
                for (int dog = 0; dog < 2; dog++)
                {
                    Hound one = _brain.Dog(dog);
                    Assert.That(one.Position.magnitude, Is.LessThan(Radius), Now());
                    Assert.That((one.Position - last[dog]).magnitude, Is.LessThan(0.32f), $"No faster than 19 m/s: {one.Act} {one.Time:F2} at speed {one.Speed:F1}, from {last[dog]}. {Now()}");
                    last[dog] = one.Position;
                }

                if (_brain.Figure == HoundsFigure.Prowl || _brain.Figure == HoundsFigure.Herd)
                {
                    inside += (Dawn.Position - Dusk.Position).magnitude < 1.3f ? 1 : 0;
                }
            }

            foreach (HoundsFigure figure in new[] { HoundsFigure.Cross, HoundsFigure.Vault, HoundsFigure.Herd, HoundsFigure.Tug })
            {
                Assert.That(_brain.Times(figure), Is.GreaterThan(5), figure.ToString());
            }

            Assert.That(_hits, Is.Not.Empty);
            Assert.That(inside, Is.LessThan(60), "They pass each other, but never stop in one place");
        }

        [Test]
        public void NoPlaceIsSafe()
        {
            foreach (Vector2 place in new[] { Vector2.zero, new Vector2(0f, 9f), new Vector2(17f, 0f), new Vector2(0f, -17f), new Vector2(-12f, 12f) })
            {
                Begin(again: true, place);
                Until(() => _hits.Count > 2, 40f, $"whoever stands at {place} is caught");
            }
        }
    }
}
