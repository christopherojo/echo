using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Session;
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

        /// <summary>How high above the ground the first one is.</summary>
        float _up;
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
            _up = 0f;
            _hits.Clear();
            _events.Clear();
            _brain.Begin(again);
        }

        void Tick(float dt = Step)
        {
            _hits.AddRange(_brain.Tick(dt, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, i == 0 ? _up : 0f, at.y), true)).ToList()));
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
        public void Crossing_CatchesWhoeverStands_AndRunsUnderWhoeverJumps()
        {
            Only(HoundsFigure.Cross, new Vector2(1f, 0f));
            Until(() => _hits.Any(hit => hit.Blow == HoundBlow.Bite), 6f, "both bite");
            Assert.That(_hits.Select(hit => hit.Dog).Distinct().Count(), Is.EqualTo(2), "From both sides");

            Only(HoundsFigure.Cross, new Vector2(1f, 0f));
            Until(() => Dawn.Act == HoundAct.Skid && Dusk.Act == HoundAct.Skid, 6f, "both miss and skid",
                () => _up = Dawn.Act == HoundAct.Bite && Mathf.Abs(Dawn.Time - Hound.BiteAt) < 0.15f ? 1.4f : 0f);
            Assert.That(_hits, Is.Empty);
            Assert.That(Dawn.IsOpen && Dusk.IsOpen);
        }

        // ---- Walking is not enough ------------------------------------------------------------------------------------------

        /// <summary>Somebody walks out of the way of all they do, and turns round so long before each blow (s), if at all.</summary>
        float WalkedInto(HoundsFigure figure, HoundBlow blow, float turnsAt = -1f)
        {
            int came = 0, hit = 0;
            foreach (Vector2 from in new[] { new Vector2(0f, 0f), new Vector2(5f, 3f), new Vector2(-6f, 2f), new Vector2(2f, -7f) })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Only(figure, from);
                    Vector2 speed = Vector2.zero, way = Vector2.zero;
                    var was = new[] { HoundAct.Go, HoundAct.Go };
                    bool turned = false, caught = false;
                    for (float t = 0f; t < 7f && _brain.Figure == figure && !caught; t += Step)
                    {
                        foreach (Hound dog in new[] { Dawn, Dusk })
                        {
                            HoundAct act = blow == HoundBlow.Bite ? HoundAct.Bite : HoundAct.Pounce;
                            came += dog.Act == act && was[dog.Index] != act ? 1 : 0;
                            was[dog.Index] = dog.Act;
                            float left = _brain.TimeToBlow(dog.Index, new Vector3(_at[0].x, 0f, _at[0].y));
                            Vector2 off = (_at[0] - dog.Position).normalized;
                            way = dog.IsDangerous && way == Vector2.zero ? new Vector2(off.y, -off.x) * side : way;
                            if (!turned && turnsAt > 0f && left > 0f && left < turnsAt)
                            {
                                turned = true;
                                way = -way;
                            }
                        }

                        speed = Vector2.MoveTowards(speed, way * 7f, 60f * Step);
                        _at[0] = Vector2.ClampMagnitude(_at[0] + speed * Step, Radius - 1f);
                        Tick();
                        caught = _hits.Any(one => one.Blow == blow);
                        hit += caught ? 1 : 0;
                        _hits.Clear();
                    }
                }
            }

            Assert.That(came, Is.GreaterThan(0));
            Debug.Log($"[Hounds] {figure}, turning at {turnsAt}: {hit} of {came}");
            return hit / (float)came;
        }

        [Test]
        public void WhoeverOnlyWalksOutOfTheWay_IsCaught([Values(HoundsFigure.Cross, HoundsFigure.Drive)] HoundsFigure figure) =>
            Assert.That(WalkedInto(figure, HoundBlow.Bite), Is.GreaterThan(0.4f), "It comes where they are going");

        [Test]
        public void WhoeverTurnsBackAtTheLastMoment_IsOutOfIt() =>
            Assert.That(WalkedInto(HoundsFigure.Drive, HoundBlow.Bite, turnsAt: 0.26f), Is.LessThan(0.3f), "Too near to follow them any more");

        [Test]
        public void ItsSign_CountsDownEvenly_ForWhomeverItIsAfter()
        {
            Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            var last = new float[2, 2];
            var goal = new Vector2(-8f, 6f);
            for (int i = 0; i < 60 * 60; i++)
            {
                if (_brain.Held >= 0)
                {
                    _brain.Shake(_brain.Held);
                }

                goal = i % 90 == 0 ? new Vector2(-goal.y, goal.x) : goal;
                Run(0, goal, 5f);
                Tick();
                foreach (HoundHit hit in _hits)
                {
                    if (hit.Id == _brain.PreyOf(hit.Dog) && (hit.Blow == HoundBlow.Bite || hit.Blow == HoundBlow.Snap || hit.Blow == HoundBlow.Pounce))
                    {
                        Assert.That(last[hit.Dog, hit.Id], Is.LessThan(0.07f), $"{hit.Blow} of {hit.Dog} on {hit.Id}, {_brain.Dog(hit.Dog).Time:F2} into it, prey {_brain.PreyOf(hit.Dog)}: the sign had come to its end. {Now()}");
                    }
                }

                _hits.Clear();
                for (int dog = 0; dog < 2; dog++)
                {
                    for (int who = 0; who < 2; who++)
                    {
                        last[dog, who] = _brain.TimeToBlow(dog, new Vector3(_at[who].x, 0f, _at[who].y));
                    }
                }
            }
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

        // ---- The hunt -------------------------------------------------------------------------------------------------------

        [Test]
        public void AgainstOne_OneHoldsTheirEyes_AndTheOtherComesFromTheSide()
        {
            Only(HoundsFigure.Hunt, new Vector2(0f, 0f));
            int attacks = 0, aside = 0;
            var was = new[] { HoundAct.Go, HoundAct.Go };
            for (int i = 0; i < 60 * 90; i++)
            {
                Tick();
                for (int dog = 0; dog < 2; dog++)
                {
                    Hound one = _brain.Dog(dog), other = _brain.Other(one);
                    bool begins = was[dog] == HoundAct.Stare && one.Act != HoundAct.Stare && one.IsDangerous && _brain.Figure == HoundsFigure.Hunt;
                    was[dog] = one.Act;
                    if (begins)
                    {
                        attacks++;
                        aside += Vector2.Angle(one.Position - _at[0], other.Position - _at[0]) > 60f ? 1 : 0;
                        Assert.That(other.IsDangerous, Is.False, $"Never both at once at one player. {Now()}");
                    }
                }
            }

            Assert.That(attacks, Is.GreaterThan(15));
            Assert.That(aside, Is.GreaterThan(attacks * 0.8f), "Not from where the other one stands");
        }

        [Test]
        public void AgainstTwo_EachHasItsOwn_AndTheySwap()
        {
            Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            Tick();
            int first = _brain.Quarry(HoundsBrain.Dawn);
            Assert.That(_brain.Quarry(HoundsBrain.Dusk), Is.EqualTo(1 - first));
            Until(() => _brain.Quarry(HoundsBrain.Dawn) == 1 - first, 15f, "they swap");
            Assert.That(_brain.Quarry(HoundsBrain.Dusk), Is.EqualTo(first));
        }

        [Test]
        public void InTheHunt_TheyLeap_SnapInChains_GiveWayAndCharge_AndTakeHold()
        {
            Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            var seen = new HashSet<HoundAct>();
            for (int i = 0; i < 60 * 90; i++)
            {
                Tick();
                seen.Add(Dawn.Act);
                seen.Add(Dusk.Act);
                if (_brain.Held >= 0)
                {
                    _at[_brain.Held] = _brain.Mouth(_brain.Holder);
                }
            }

            Assert.That(seen, Is.SupersetOf(new[] { HoundAct.Pounce, HoundAct.Snap, HoundAct.Back, HoundAct.Charge, HoundAct.Grab, HoundAct.Tug }));
            Assert.That(_hits.Select(hit => hit.Blow), Is.SupersetOf(new[] { HoundBlow.Pounce, HoundBlow.Snap, HoundBlow.Bite, HoundBlow.Grab }));
        }

        [Test]
        public void HoweverFastTheyAre_NoSnapOrGrabComesSoonerThanTheShortestWarning()
        {
            const float Fine = 1f / 240f;
            DifficultyLevel before = Difficulty.Level;
            Difficulty.Level = DifficultyLevel.Impossible;
            try
            {
                Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
                float shuts = _config.SnapTime * Hound.SnapShare, now = 0f;
                var act = new HoundAct[2];
                var time = new float[2];
                var warned = new float?[2];
                int snaps = 0;
                for (int i = 0; i < 240 * 90; i++)
                {
                    float tell = ValleyHounds.Tell(_config, _brain);
                    if (Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go)
                    {
                        Assert.That(tell, Is.Zero, "Neither is about to strike.");
                    }

                    Tick(BossNumbers.Clock(Fine, tell));
                    now += Fine;
                    for (int d = 0; d < 2; d++)
                    {
                        Hound dog = _brain.Dog(d);
                        bool snapping = dog.Act == HoundAct.Snap;
                        float strikes = snapping ? shuts : Hound.GrabAt;
                        if (dog.Act != act[d] || dog.Time < time[d])
                        {
                            // The next snap of a chain has been on its way since the last one.
                            bool goesOn = snapping && act[d] == HoundAct.Snap;
                            warned[d] = (snapping || dog.Act == HoundAct.Grab) && dog.Holds > 0f ? now : goesOn ? warned[d] : null;
                        }
                        else if (warned[d].HasValue && time[d] < strikes && dog.Time >= strikes)
                        {
                            Assert.That(now - warned[d].Value, Is.GreaterThan(BossNumbers.ShortestTell - 2.5f * Fine), $"{dog.Act} at {now:F1} s");
                            snaps += snapping ? 1 : 0;
                            warned[d] = snapping && dog.Snaps > 0 ? now : (float?)null;
                        }

                        act[d] = dog.Act;
                        time[d] = dog.Time;
                    }

                    if (_brain.Held >= 0)
                    {
                        _at[_brain.Held] = _brain.Mouth(_brain.Holder);
                    }
                }

                Assert.That(snaps, Is.GreaterThan(2));
            }
            finally
            {
                Difficulty.Level = before;
            }
        }

        [Test]
        public void AChainOfSnaps_MissesWhoeverGetsBesideIt_AndLeavesItOpen()
        {
            Only(HoundsFigure.Hunt, new Vector2(0f, 0f));
            int snaps = 0;
            Until(() => Dusk.Act == HoundAct.Snap && Dusk.Snaps == _config.SnapCount - 1 && Dusk.Time > 0.1f, 20f, "a chain begins");
            _at[0] = Dusk.Position + Dusk.Right * 2f;
            _hits.Clear();
            Until(() => Dusk.Act != HoundAct.Snap, 3f, "it ends", () =>
            {
                Vector2 off = _at[0] - Dusk.Position;
                Vector2 beside = Dusk.Right * (Vector2.Dot(off, Dusk.Right) >= 0f ? 1f : -1f);
                Run(0, Dusk.Position + beside * 2f - Dusk.Forward * 0.6f, 9f);
                snaps += _brain.Events.Count(one => one.Kind == HoundEventKind.Snapped && one.Dog == HoundsBrain.Dusk);
            });
            Assert.That(snaps, Is.EqualTo(_config.SnapCount));
            Assert.That(_hits.Any(hit => hit.Dog == HoundsBrain.Dusk), Is.False);
            Assert.That(Dusk.IsOpen, "Now it pants");
        }

        // ---- Two against one ------------------------------------------------------------------------------------------------

        [Test]
        public void OneDrives_AndTheOtherComesDownOnWhoeverGotOverTheFirst()
        {
            Only(HoundsFigure.Drive, new Vector2(0f, 0f));
            _brain.Together = true;
            Hound drives = null;
            Until(() => _hits.Count > 0, 9f, "whoever jumps over the first one is caught by the second", () =>
            {
                drives ??= Dawn.Act == HoundAct.Charge ? Dawn : Dusk.Act == HoundAct.Charge ? Dusk : null;
                _up = drives != null && drives.Act == HoundAct.Bite && Mathf.Abs(drives.Time - Hound.BiteAt) < 0.15f ? 1.4f : 0f;
            });
            HoundHit hit = _hits[0];
            Assert.That((hit.Dog, hit.Blow, hit.Id), Is.EqualTo((1 - drives.Index, HoundBlow.Landing, _brain.TargetId)));
            Assert.That(_events.Count(one => one.Kind == HoundEventKind.Snapped), Is.EqualTo(1), "Before it");
        }

        [Test]
        public void OnePretends_StopsBeforeItBites_AndTheOtherSprings()
        {
            Only(HoundsFigure.Feint, new Vector2(0f, 0f));
            Until(() => Dawn.Act == HoundAct.Charge || Dusk.Act == HoundAct.Charge, 6f, "one runs");
            Hound pretends = Dawn.Act == HoundAct.Charge ? Dawn : Dusk;
            Until(() => pretends.Act == HoundAct.Guard, 1f, "it stops");
            Assert.That((pretends.Position - _at[0]).magnitude, Is.GreaterThan(_config.SnapReach), "Out of reach");
            Until(() => _hits.Count > 0, 1.2f, "the other comes");
            Assert.That((_hits[0].Dog, _hits[0].Blow), Is.EqualTo((1 - pretends.Index, HoundBlow.Pounce)));
        }

        [Test]
        public void AParry_TurnsAsideWhatIsNotTheLastBlow_AndOnlyTheLastOneThrowsItBack()
        {
            Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            Until(() => Dusk.Act == HoundAct.Snap && Dusk.Snaps > 0, 20f, "a chain");
            _brain.Parried(HoundsBrain.Dusk);
            Assert.That(Dusk.Act, Is.EqualTo(HoundAct.Snap), "The next one comes");
            Tick();
            Assert.That(_events.Any(one => one.Kind == HoundEventKind.TurnedAside));
            Until(() => Dusk.Act == HoundAct.Snap && !_brain.IsMidChain(HoundsBrain.Dusk), 20f, "the last one");
            _brain.Parried(HoundsBrain.Dusk);
            Assert.That(Dusk.IsOpen);

            Only(HoundsFigure.Hunt, new Vector2(0f, 0f));
            Until(() => Dusk.Act == HoundAct.Snap && Dusk.Snaps > 0, 20f, "a chain against one");
            _brain.Parried(HoundsBrain.Dusk);
            Assert.That(Dusk.IsOpen, "Alone one parry is enough, until they have howled");
        }

        [Test]
        public void AgainstTwo_ASecondBlowFollows_ThatWantsAnotherAnswer()
        {
            Only(HoundsFigure.Hunt, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            bool leaps = false, snaps = false, comesBack = false;
            HoundAct[] was = { HoundAct.Go, HoundAct.Go };
            for (int i = 0; i < 60 * 90; i++)
            {
                Tick();
                if (_brain.Held >= 0)
                {
                    _brain.Shake(_brain.Held);
                }

                for (int dog = 0; dog < 2; dog++)
                {
                    Hound one = _brain.Dog(dog);
                    if (one.High && one.Act == HoundAct.Pounce && was[dog] == HoundAct.Snap)
                    {
                        leaps = true;
                        Assert.That(_brain.TimeToBlow(dog, new Vector3(one.To.x, 0f, one.To.y)), Is.EqualTo(-1f), "No glint: it can't be parried");
                    }

                    snaps |= one.High && one.Act == HoundAct.Snap && was[dog] == HoundAct.Pounce;
                    comesBack |= one.RunsOn && one.Act == HoundAct.Bite;
                    was[dog] = one.Act;
                }
            }

            Assert.That((leaps, snaps, comesBack), Is.EqualTo((true, true, true)));
        }

        // ---- One figure after another ---------------------------------------------------------------------------------------

        static readonly HoundsFigure[] Attacks = { HoundsFigure.Hunt, HoundsFigure.Cross, HoundsFigure.Vault, HoundsFigure.Herd, HoundsFigure.Tug, HoundsFigure.Drive, HoundsFigure.Feint };

        /// <summary>How many figures have begun.</summary>
        int Begun => Attacks.Sum(figure => _brain.Times(figure));

        /// <summary>They are there, and always do so many figures in a row.</summary>
        void BeginRows(int length, params Vector2[] players)
        {
            Begin(again: true, players);
            _brain.Chain.Set(Enumerable.Range(1, length).Select(i => i == length ? 1f : 0f).ToArray(), beat: 0.2f, openMore: 0.2f);
        }

        [Test]
        public void ThreeFiguresInARow_ThenTheyAreOpenForLonger_AndRestForLonger()
        {
            BeginRows(3, Vector2.zero);
            _up = 3f; // over everything: they only miss
            var seen = new List<HoundsFigure>();
            Until(() => _brain.Times(HoundsFigure.Cross) > 0 && Dawn.Act == HoundAct.Skid, 40f, "it misses with the last blow of the row", () =>
            {
                if (seen.Count == 0 || _brain.Figure != seen[seen.Count - 1])
                {
                    seen.Add(_brain.Figure);
                }

                if (_brain.Chain.GoesOn && Attacks.Contains(_brain.Figure) && _brain.Figure != HoundsFigure.Hunt)
                {
                    Assert.That(Dawn.Act == HoundAct.Skid || Dusk.Act == HoundAct.Skid, Is.False, $"No opening before the row is over. {Now()}");
                }
            });
            Assert.That(seen.Where(figure => figure != HoundsFigure.After), Is.EqualTo(new[] { HoundsFigure.Prowl, HoundsFigure.Hunt, HoundsFigure.Drive, HoundsFigure.Cross }), "No rest between them");
            Assert.That(Dawn.OpenTime, Is.EqualTo(_config.SkidOpen * 1.4f).Within(0.001f));
            Until(() => _brain.Figure == HoundsFigure.Prowl, 10f, "they rest");
            float rest = 0f;
            Until(() => _brain.Figure != HoundsFigure.Prowl, 10f, "and go on", () => rest += Step);
            Assert.That(rest, Is.GreaterThan(_config.ProwlTime + _config.RowRest * 2f - Step * 2f));
        }

        [Test]
        public void WhoeverThrowsOneOfThemBack_EndsTheirRow()
        {
            BeginRows(5, Vector2.zero);
            _up = 3f;
            Until(() => _brain.Figure == HoundsFigure.Drive && (Dawn.Act == HoundAct.Charge || Dusk.Act == HoundAct.Charge), 40f, "one drives");
            Assert.That(_brain.Chain.GoesOn);
            Hound runs = Dawn.Act == HoundAct.Charge ? Dawn : Dusk;
            int begun = Begun;
            _brain.Parried(runs.Index);
            Assert.That(runs.Act, Is.EqualTo(HoundAct.Reel));
            Assert.That(runs.OpenTime, Is.EqualTo(_config.ReelOpen), "As long as always");
            Until(() => _brain.Figure == HoundsFigure.Prowl, 12f, "they rest");
            Assert.That(Begun, Is.EqualTo(begun));
        }

        [Test]
        public void HurtEnoughToHowl_TheyBeginNothingElseBefore()
        {
            BeginRows(5, Vector2.zero);
            _up = 3f;
            Until(() => _brain.Figure == HoundsFigure.Drive, 40f, "in the middle of a row");
            int begun = Begun;
            _brain.Hurt(HoundsBrain.Dawn, Dawn.Strength * 0.4f);
            _brain.Hurt(HoundsBrain.Dusk, Dusk.Strength * 0.4f);
            Until(() => _brain.Figure == HoundsFigure.Howl, 20f, "they howl");
            Assert.That(Begun, Is.EqualTo(begun));
        }

        [Test]
        public void ARow_HasOneHuntAtMost_OnlyEndsWithARingOrATug_AndNoFigureBeginsInTheMiddleOfABlow()
        {
            BeginRows(5, new Vector2(0f, -6f), new Vector2(3f, -6f));
            var random = new System.Random(5);
            var goal = new Vector2[2];
            var row = new List<HoundsFigure>();
            HoundsFigure was = _brain.Figure;
            int longest = 0;
            for (int i = 0; i < 60 * 300; i++)
            {
                for (int who = 0; who < 2; who++)
                {
                    if ((_at[who] - goal[who]).magnitude < 0.3f || i % 200 == 0)
                    {
                        goal[who] = Hound.Way2((float)random.NextDouble() * 360f) * (float)random.NextDouble() * 10f;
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
                HoundsFigure now = _brain.Figure;
                if (now == was)
                {
                    continue;
                }

                if (now == HoundsFigure.Prowl)
                {
                    row.Clear();
                }
                else if (was == HoundsFigure.Hunt && now == HoundsFigure.Tug)
                {
                    row[row.Count - 1] = now; // in the hunt it has got hold of somebody
                }
                else if (Attacks.Contains(now))
                {
                    row.Add(now);
                    string all = string.Join(", ", row);
                    Assert.That(row.Count, Is.LessThanOrEqualTo(5), all);
                    Assert.That(row.Count(one => one == HoundsFigure.Hunt), Is.LessThanOrEqualTo(1), all);
                    Assert.That(row.Take(row.Count - 1).Any(one => one == HoundsFigure.Herd || one == HoundsFigure.Tug), Is.False, all);
                    Assert.That(Dawn.IsDangerous || Dusk.IsDangerous, Is.False, $"One after the other. {Now()}");
                }

                longest = Mathf.Max(longest, row.Count);
                was = now;
            }

            Assert.That(longest, Is.EqualTo(5));
            Assert.That(_brain.Times(HoundsFigure.Herd), Is.GreaterThan(0));
            Assert.That(_brain.Times(HoundsFigure.Tug), Is.GreaterThan(0));
        }

        [Test]
        public void ARowOfOne_IsAsWithoutAny()
        {
            BeginRows(1, new Vector2(-4f, 0f), new Vector2(4f, 0f));
            var alone = new HoundsBrain(_config, Vector2.zero, Radius) { Home = _brain.Home, HomeHeading = _brain.HomeHeading, Together = true };
            alone.Begin(again: true);
            List<BossTarget> players = _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();
            for (int i = 0; i < 60 * 90; i++)
            {
                Tick();
                alone.Tick(Step, players);
                Assert.That((_brain.Figure, Dawn.Act, Dawn.Position, Dusk.Act, Dusk.Position), Is.EqualTo((alone.Figure, alone.Dog(0).Act, alone.Dog(0).Position, alone.Dog(1).Act, alone.Dog(1).Position)), $"At {i * Step:F2} s");
            }
        }

        [Test]
        public void IfTheRunnerIsThrownBack_TheOneThatLayFlatGetsUp()
        {
            Only(HoundsFigure.Vault, new Vector2(0f, -2f));
            Until(() => Dawn.Act == HoundAct.Charge || Dusk.Act == HoundAct.Charge, 8f, "one runs up to leap");
            Hound runs = Dawn.Act == HoundAct.Charge ? Dawn : Dusk, flat = _brain.Other(runs);
            Assert.That(flat.Act, Is.EqualTo(HoundAct.Flat));
            _brain.Parried(runs.Index);
            Until(() => flat.IsFree, 2f, "it gets up");
        }

        // ---- Where a blade gets in ------------------------------------------------------------------------------------------

        [Test]
        public void ABladeCountsOnlyOnAnOpenOne_AndMostFromTheSide()
        {
            Begin(again: true, new Vector2(0f, -5f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.Zero, "On its guard everything rings");
            Assert.That(_brain.ShareOf(0, Dawn.Right, true), Is.Zero, "From above too");
            _brain.Parried(HoundsBrain.Dawn);
            Assert.That(_brain.ShareOf(0, Dawn.Right, false), Is.EqualTo(_config.OpenShare));
            Assert.That(_brain.ShareOf(0, -Dawn.Right, false), Is.EqualTo(_config.OpenShare), "From either side");
            Assert.That(_brain.ShareOf(0, Dawn.Forward, false), Is.EqualTo(_config.ElsewhereShare), "Less anywhere else");
            Assert.That(_brain.ShareOf(0, Dawn.Right, true), Is.EqualTo(_config.AboveShare), "And hardly anything from above");
        }

        [Test]
        public void AnOpenOne_TakesOnlySoMuch_ThenItIsOff()
        {
            Begin(again: true, new Vector2(0f, -5f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            _brain.Parried(HoundsBrain.Dawn);
            _brain.Hurt(HoundsBrain.Dawn, _config.Limit(false) * 0.6f);
            Assert.That(Dawn.IsOpen);
            _brain.Hurt(HoundsBrain.Dawn, _config.Limit(false) * 0.6f);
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
        public void TheOther_GetsAFallenOneUp_AndNeverWithoutIt()
        {
            bool nudged = false;
            float together = Sleep(true, () => nudged |= _brain.Rescuer == Dusk);
            Assert.That(nudged);
            Assert.That(together, Is.InRange(_config.WakeTime, _config.WakeTime * 1.8f));
            Assert.That(_brain.Wakes, Is.EqualTo(1));
            float struck = Sleep(true, () => { if (_brain.Waking > 0.5f) _brain.Hurt(HoundsBrain.Dawn, 20f); });
            Assert.That(struck, Is.InRange(together + 0.8f, together + _config.SetBackMost + 1f), "Blows on the fallen one set it back, but only so far");

            Begin(again: true, new Vector2(0f, -14f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            for (int i = 0; i < 60 * 40; i++)
            {
                if (Dusk.IsFree)
                {
                    _brain.Parried(HoundsBrain.Dusk);
                }

                Tick();
            }

            Assert.That(Dawn.IsDown, "Not while the other is kept away from it");
        }

        [Test]
        public void WhoeverStrikesTheOneThatHelps_BreaksItOff()
        {
            Begin(again: true, new Vector2(0f, -14f), new Vector2(2f, -14f));
            Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => _brain.Waking > 0.4f && _brain.Rescuer == Dusk, 12f, "its light flows across");
            Assert.That(_events.Any(one => one.Kind == HoundEventKind.Rescues));
            Assert.That(_brain.ShareOf(1, Dusk.Right, false), Is.EqualTo(_config.OpenShare));
            float before = _brain.Waking;
            _brain.Hurt(HoundsBrain.Dusk, _config.BreakDamageTogether * 0.6f);
            Assert.That(_brain.Rescuer, Is.EqualTo(Dusk), "Once is not enough");
            _brain.Hurt(HoundsBrain.Dusk, _config.BreakDamageTogether * 0.6f);
            Assert.That(Dusk.Act, Is.EqualTo(HoundAct.Reel));
            Assert.That(_brain.Waking, Is.LessThan(before));
            _events.Clear();
            Tick();
            Assert.That(_events.Any(one => one.Kind == HoundEventKind.Broken), "What a blade does is told with the next step");
        }

        [Test]
        public void TheFirstTime_TheOtherCantGoDownToo_BeforeItHasHelped()
        {
            Begin(again: true, new Vector2(0f, -14f), new Vector2(2f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            _brain.Hurt(HoundsBrain.Dusk, 9999f);
            Assert.That(_brain.IsWon, Is.False);
            Assert.That(Dusk.Share, Is.EqualTo(_config.RescueShare).Within(0.001f));
            Until(() => !Dawn.IsDown, 30f, "it gets the other up");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            _brain.Hurt(HoundsBrain.Dusk, 9999f);
            Assert.That(_brain.IsWon, "The second time both can be down");
        }

        [Test]
        public void WhereverOneFalls_TheOtherGetsToItsSide()
        {
            for (int i = 0; i < 24; i++)
            {
                Begin(again: true, new Vector2(0f, 0f));
                Until(() => Dawn.Act == HoundAct.Go, 3f, "it stands");
                Dawn.Position = Hound.Way2(i * 15f) * (Radius - 0.95f);
                Dawn.Heading = i * 70f;
                _brain.Hurt(HoundsBrain.Dawn, 9999f);
                Until(() => _brain.Rescuer == Dusk, 8f, $"beside it at {Dawn.Position}");
            }
        }

        [Test]
        public void TheOneOnGuard_ComesForSomebody_EvenWithOneOnEitherSide()
        {
            Begin(again: true, new Vector2(0f, -5f), new Vector2(2f, -5f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => Dusk.Act == HoundAct.Guard, 8f, "it guards", () => { _at[0] = Dusk.Position + Dusk.Right * 1.6f; _at[1] = Dusk.Position - Dusk.Right * 1.61f; });
            bool other = false;
            Until(() => Dusk.Act == HoundAct.Snap, _config.GuardTime + 0.7f, "it snaps", () =>
            {
                // Now this one is nearer, now that one.
                other = !other;
                _at[0] = Dusk.Position + Dusk.Right * (other ? 1.5f : 1.7f);
                _at[1] = Dusk.Position - Dusk.Right * 1.6f;
            });
        }

        [Test]
        public void ASpring_LandsShortOfTheOther_AndStillCatchesWhoeverIsBesideIt()
        {
            // From one place alone it comes to too few springs to say anything.
            var landed = new List<int>();
            foreach (Vector2 from in new[] { new Vector2(0f, -5f), new Vector2(2.7f, 3.4f), new Vector2(4.6f, -1f), new Vector2(-5.5f, -1.8f), new Vector2(-4f, 4.8f) })
            {
                Begin(again: true, from, from * 1.6f);
                _brain.Wanted = HoundsFigure.Tug;
                landed.Add(0);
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
                            landed[landed.Count - 1]++;
                            Assert.That((_brain.Dog(one.Dog).Position - other.Position).magnitude, Is.GreaterThan(1.2f), Now());
                        }
                    }
                }

                Assert.That(_hits.Any(hit => hit.Blow == HoundBlow.Pounce && hit.Id == 1), "Whoever frees the other has to look round");
            }

            Assert.That(landed.Sum(), Is.GreaterThan(5), $"Springs from each place: {string.Join(", ", landed)}");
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
            Until(() => !Dawn.IsDown, 30f, "the other gets it up once");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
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
            Until(() => Dawn.Solid && !Dusk.Solid, 40f, "morning: the other way round", () =>
            {
                Assert.That(_hits.All(hit => _brain.Dog(hit.Dog).Solid), "A memory hurts nobody");
                if (_brain.Night > 0.9f && _brain.Light == HoundLight.Night && _brain.Figure != HoundsFigure.Howl)
                {
                    Assert.That(Dawn.Act == HoundAct.Go || Dawn.IsOpen || Dawn.Act == HoundAct.GetUp, $"And it shows no attacks. {Now()}");
                }
            });
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => Dusk.Solid, 3f, "the other is called back");
            Assert.That(_brain.Figure, Is.EqualTo(HoundsFigure.Watch));
        }

        [Test]
        public void GoingOnFromTheirSecondHowl_TheFirstIsntPlayedAgain()
        {
            Begin(again: true, new Vector2(0f, 0f), new Vector2(2f, 0f));
            _brain.GoOnFrom(1f);
            Assert.That(_brain.Howls, Is.Zero);
            Assert.That(_brain.Share, Is.EqualTo(1f));
            _brain.GoOnFrom(_config.Howls[1]);
            Assert.That(_brain.Share, Is.EqualTo(_config.Howls[1]).Within(0.0001f));
            Assert.That(_brain.Howls, Is.EqualTo(1));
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

            foreach (HoundsFigure figure in new[] { HoundsFigure.Hunt, HoundsFigure.Cross, HoundsFigure.Vault, HoundsFigure.Herd, HoundsFigure.Tug, HoundsFigure.Drive, HoundsFigure.Feint })
            {
                // The tug needs somebody whom a leap has caught.
                Assert.That(_brain.Times(figure), Is.GreaterThan(figure == HoundsFigure.Tug ? 1 : 3), figure.ToString());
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

        // ---- A planted echo -------------------------------------------------------------------------------------------------

        /// <summary>An echo stands there until one of them has it in its teeth.</summary>
        Hound Lure(Vector2 at)
        {
            Until(() => _brain.Figure == HoundsFigure.Bait, 12f, "one goes for it", () => _brain.Planted = at);
            Hound fooled = _brain.Fooled;
            Until(() => _events.Any(one => one.Kind == HoundEventKind.Fooled), 3f, "it bites", () => _brain.Planted = at);
            return fooled;
        }

        [Test]
        public void OneGoesForAnEcho_AndIsHeld_WhileTheOtherStandsAlone()
        {
            Begin(again: true, new Vector2(0f, -14f), new Vector2(2f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            var at = new Vector2(0f, 3f);
            Hound held = Lure(at), other = _brain.Other(held);
            Assert.That((held.Position - at).magnitude, Is.LessThan(2.6f), "Its teeth are there");
            float open = 0f, alone = 0f;
            Until(() => held.Act != HoundAct.Worry, 4f, "it lets go", () =>
            {
                open += held.IsOpen ? Step : 0f;
                alone += other.Act == HoundAct.Guard ? Step : 0f;
            });
            Assert.That(open, Is.InRange(1.5f, 2.5f));
            Assert.That(alone, Is.GreaterThan(_config.BaitAlarm * 0.6f));
            Assert.That(_hits.Any(hit => hit.Dog == held.Index), Is.False);
            Until(() => _brain.Figure != HoundsFigure.Bait, 1f, "and they go on");
        }

        [Test]
        public void HeldByAnEcho_ItTakesOnlySoMuch_ThenItIsOff()
        {
            Begin(again: true, new Vector2(0f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            Hound held = Lure(new Vector2(0f, 3f));
            Until(() => held.IsOpen, 1f, "it is open");
            Assert.That(_brain.ShareOf(held.Index, held.Right, false), Is.EqualTo(_config.OpenShare));
            for (int i = 0; i < 10 && held.Act == HoundAct.Worry; i++)
            {
                _brain.Hurt(held.Index, 30f);
                Tick();
            }

            Assert.That(held.Act, Is.Not.EqualTo(HoundAct.Worry));
        }

        [Test]
        public void AnEcho_LeadsItAwayFromTheFallenOne_ButNotForLong()
        {
            Begin(again: true, new Vector2(0f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            _brain.Hurt(HoundsBrain.Dawn, 9999f);
            Until(() => Dawn.IsDown && Dusk.IsFree, 6f, "one is down");
            Hound held = Lure(Dusk.Position + new Vector2(-Dusk.Position.x, -Dusk.Position.y).normalized * 5f);
            Assert.That(held, Is.EqualTo(Dusk));
            Until(() => _brain.Figure == HoundsFigure.Watch, 5f, "it minds the fallen one again");
            Until(() => !Dawn.IsDown, 40f, "and gets it up");
        }

        [Test]
        public void OnceFooled_NeitherGoesForAnEchoForAWhile()
        {
            Begin(again: true, new Vector2(0f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            Lure(new Vector2(0f, 3f));
            float since = 0f;
            Until(() => _brain.Lures == 2, 60f, "a second time", () =>
            {
                since += Step;
                _brain.Planted = Dusk.Position * 0.5f;
            });
            Assert.That(since, Is.GreaterThan(_config.BaitRest - 3f));
        }

        [Test]
        public void AnEchoThatIsGoneBeforeTheBite_HoldsNobody()
        {
            Begin(again: true, new Vector2(0f, -14f));
            Until(() => Dawn.Act == HoundAct.Go && Dusk.Act == HoundAct.Go, 3f, "they stand");
            Until(() => _brain.Figure == HoundsFigure.Bait, 12f, "one goes for it", () => _brain.Planted = new Vector2(0f, 3f));
            _brain.Planted = null;
            for (int i = 0; i < 60 * 8; i++)
            {
                Tick();
            }

            Assert.That(_brain.Figure, Is.Not.EqualTo(HoundsFigure.Bait), "They go on by themselves");
        }
    }
}
