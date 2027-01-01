using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the Kiln Pangolin makes of how it is fought (N412), and what opens it and how far (N427), in a round court round the origin.</summary>
    public class PangolinAnswersTests
    {
        const float Step = 1f / 60f;
        const float Radius = 16.7f;

        PangolinConfig _config;
        PangolinBrain _brain;
        readonly List<PangolinHit> _hits = new List<PangolinHit>();
        readonly List<PangolinEvent> _events = new List<PangolinEvent>();

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<PangolinConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Started(float health = 1f, int seed = 1, bool together = false, float tricks = 1f)
        {
            _hits.Clear();
            _events.Clear();
            var court = new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]);
            _brain = new PangolinBrain(_config, court, seed) { Together = together, HealthLeft = health, Tricks = tricks };
            _brain.Begin();
        }

        /// <summary>Its claws come plainly, or always end in this share of the cases in something more.</summary>
        void Plain(float ends = 0f)
        {
            _config.HeldShare = 0f;
            _config.RakeEnds = new[] { ends };
        }

        static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();
        static List<BossTarget> Drinks(Vector2 at) => new List<BossTarget> { new BossTarget(0, new Vector3(at.x, 0f, at.y), true, drinking: true) };
        static readonly Vector2 Far = new Vector2(0f, -12f);
        static readonly Vector2 Left = new Vector2(-9f, -9f), Right = new Vector2(9f, -9f);

        /// <summary>Somebody who always stands right before it, or behind it.</summary>
        List<BossTarget> InFront() => Players(_brain.Position + _brain.Forward * 3f);
        List<BossTarget> Behind() => Players(_brain.Position - _brain.Forward * 3.4f);

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
        }

        /// <summary>Returns how long it took (s).</summary>
        float Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 60f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return t;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
            return longest;
        }

        int Count(PangolinEventKind kind) => _events.Count(one => one.Kind == kind);
        int Blows(PangolinBlow blow) => _hits.Count(hit => hit.Blow == blow);

        // ---- it wakes ---------------------------------------------------------------------------------------------------------

        [Test]
        public void Waking_ItTurnsToTheNearest([Values(-4f, 0f, 9f)] float x, [Values(-9f, 12f)] float y)
        {
            Started();
            List<BossTarget> players = Players(new Vector2(x * 1.5f, y * 1.5f), new Vector2(x, y));
            float before = _brain.Heading, turned = 0f;
            for (; _brain.Phase == PangolinPhase.Rise; before = _brain.Heading)
            {
                Tick(players);
                turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle(before, _brain.Heading)) / Step);
                Assert.That(_brain.PhaseTime > PangolinBrain.RiseTime / 3f || _brain.Phase != PangolinPhase.Rise || turned < 0.01f, Is.True, "First it only opens its eyes.");
            }

            Assert.That(Vector2.Angle(_brain.Forward, new Vector2(x, y) - _brain.Position), Is.LessThan(1f));
            Assert.That(turned, Is.LessThan(200f), "Softly.");
        }

        // ---- its claws --------------------------------------------------------------------------------------------------------

        /// <summary>A paw held back can't be parried by heart, but its sign starts later, never too short, and is true to the moment.</summary>
        [Test]
        public void APawHeldBack_StrikesLater_AndItsSignIsTrue([Values(1, 2, 3)] int seed)
        {
            _config.HeldShare = 1f;
            _config.RakeEnds = new[] { 0f };
            Started(0.5f, seed);
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
            float held = 0f, took = 0f, due = _brain.TimeToBlow(new Vector3(InFront()[0].Position.x, 0f, InFront()[0].Position.z));
            _hits.Clear();
            Until(() => _brain.Phase != PangolinPhase.Rake, () =>
            {
                held += _brain.HoldsBack ? Step : 0f;
                took += Blows(PangolinBlow.Rake) == 0 ? Step : 0f;
                return InFront();
            });
            Assert.That(held, Is.InRange(_config.HeldLeast - Step * 2f, _config.HeldMost + Step * 2f));
            Assert.That(due, Is.GreaterThan(0.6f));
            Assert.That(took, Is.EqualTo(due).Within(0.08f));
            Assert.That(Blows(PangolinBlow.Rake), Is.EqualTo(2));
        }

        [Test]
        public void WholeOrPlain_ItHoldsNoPawBack()
        {
            _config.HeldShare = 1f;
            _config.RakeEnds = new[] { 0f };
            Started();
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
            Until(() => _brain.Phase != PangolinPhase.Rake, () =>
            {
                Assert.That(_brain.HoldsBack, Is.False);
                return InFront();
            });
        }

        /// <summary>One string with two endings: the left paw once more, or its tail. Both have their whole sign.</summary>
        [Test]
        public void ItsClaws_EndInTwoWays()
        {
            Plain(1f);
            Started();
            int clawed = 0, lashed = 0;
            float sign = 0f;
            for (int i = 0; i < 8; i++)
            {
                Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
                _hits.Clear();
                while (_brain.Phase == PangolinPhase.Rake || _brain.Phase == PangolinPhase.Whip)
                {
                    List<BossTarget> players = InFront();
                    sign = Mathf.Max(_brain.TimeToBlow(players[0].Position), _brain.TimeToHeavy(players[0].Position)) > 0f ? sign + Step : 0f;
                    int before = _hits.Count;
                    Tick(players);
                    Assert.That(_hits.Count == before || _hits.Last().Blow == PangolinBlow.Blade || sign > BossNumbers.ShortestTell, Is.True, $"{_brain.Phase}, a sign of {sign:F2} s");
                }

                clawed += Blows(PangolinBlow.Rake) == 3 && Blows(PangolinBlow.Whip) == 0 ? 1 : 0;
                lashed += Blows(PangolinBlow.Rake) == 2 && Blows(PangolinBlow.Whip) == 1 ? 1 : 0;
            }

            Assert.That(clawed + lashed, Is.EqualTo(8));
            Assert.That(clawed, Is.GreaterThan(0));
            Assert.That(lashed, Is.GreaterThan(0));
        }

        [Test]
        public void OnlyAParryOfTheLastClaw_FellsIt()
        {
            Plain(1f);
            Started();
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
            Until(() => _brain.Swipe == 1, InFront);
            Assert.That(_brain.Parried(), Is.False, "One more comes.");
            Until(() => _brain.Swipe == -1, InFront);
            Until(() => _brain.Swipe == 1, InFront, 2f);
            Assert.That(_brain.Parried(), Is.True);
            Assert.That(_brain.IsOpen, Is.True);
        }

        /// <summary>N406: they reach as far as they are seen to. Whoever steps back in time, or is behind it, is clear of them.</summary>
        [Test]
        public void ItsClaws_MissWhoeverStepsBack_AndWhoeverIsBehindIt([Values(false, true)] bool behind)
        {
            Plain();
            Started();
            Until(() => _brain.Phase == PangolinPhase.Rake, () => Players(_brain.Position + _brain.Forward * 3.9f));
            _hits.Clear();
            Vector2 at = _brain.Position + _brain.Forward * 3.9f;
            Until(() => _brain.Phase != PangolinPhase.Rake, () =>
            {
                // It still turns to its target between the blows, so that somebody else is asked behind it.
                at += (at - _brain.Position).normalized * (4f * Step);
                return behind ? new List<BossTarget> { Players(at)[0], new BossTarget(1, Behind()[0].Position, true) } : Players(at);
            });
            Assert.That(Blows(PangolinBlow.Rake), Is.Zero);
        }

        /// <summary>
        /// N406, measured in the clip: each paw comes from its own side as far as straight ahead, and strikes when it is seen to arrive there.
        /// Somebody else stands before it, so that it doesn't turn to whoever is asked.
        /// </summary>
        /// <param name="angle">To its right (degrees).</param>
        /// <param name="right">When its right paw strikes there (s of the clip); below 0 for not at all.</param>
        [TestCase(0f, 3.2f, 0.76f, 1.49f)]
        [TestCase(20f, 3f, 0.68f, -1f)]
        [TestCase(-20f, 3f, -1f, 1.41f)]
        [TestCase(10f, 3f, 0.71f, -1f)]
        [TestCase(-10f, 3f, -1f, 1.45f)]
        [TestCase(52f, 2.3f, 0.68f, -1f)]
        [TestCase(-52f, 2.3f, -1f, 1.41f)]
        [TestCase(0f, 3.6f, -1f, -1f)]
        [TestCase(50f, 3.3f, -1f, -1f)]
        [TestCase(-50f, 3.3f, -1f, -1f)]
        [TestCase(180f, 2.5f, -1f, -1f)]
        public void ItsClaws_StrikeWhereAndWhenTheyAreSeen(float angle, float away, float right, float left)
        {
            Plain();
            Started();
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
            var struck = new List<float>();
            while (_brain.Phase == PangolinPhase.Rake)
            {
                float heading = (_brain.Heading + angle) * Mathf.Deg2Rad;
                List<BossTarget> players = Players(_brain.Position + _brain.Forward * 3f, _brain.Position + new Vector2(Mathf.Sin(heading), Mathf.Cos(heading)) * away);
                float sign = _brain.TimeToBlow(players[1].Position);
                int before = _hits.Count;
                Tick(players);
                if (_hits.Skip(before).Any(hit => hit.Id == 1 && hit.Blow == PangolinBlow.Rake))
                {
                    struck.Add(_brain.ClawTime);
                    Assert.That(sign, Is.InRange(0f, Step * 2.5f), "Its sign is true to the moment.");
                }
            }

            float[] seen = new[] { right, left }.Where(time => time >= 0f).ToArray();
            Assert.That(struck.Count, Is.EqualTo(seen.Length));
            for (int i = 0; i < seen.Length; i++)
            {
                Assert.That(struck[i], Is.EqualTo(seen[i]).Within(Step * 1.5f));
            }
        }

        [Test]
        public void WhoeverAlwaysGoesToTheSameSide_MeetsItsTail([Values(-1, 1)] int side)
        {
            Plain();
            Started();
            Assert.That(Dodged(2, _ => side), Is.EqualTo(PangolinPhase.Stalk));
            Assert.That(Dodged(1, _ => side), Is.EqualTo(PangolinPhase.Whip), "By the third time it knows.");

            Started();
            Assert.That(Dodged(4, i => i % 2 == 0 ? side : -side), Is.EqualTo(PangolinPhase.Stalk), "Now this way, now that.");
        }

        /// <summary>Gets out of the way of so many of its rakes, to its right (above 0) or left. Returns what the last of them led to.</summary>
        PangolinPhase Dodged(int rakes, System.Func<int, int> side)
        {
            for (int i = 0; i < rakes; i++)
            {
                Until(() => _brain.Phase == PangolinPhase.Rake, InFront);
                Vector2 at = _brain.Position + _brain.Forward * 3f;
                Until(() => _brain.Phase != PangolinPhase.Rake, () =>
                {
                    at += _brain.ClawTime > 0.4f && _brain.ClawTime < 0.8f ? new Vector2(_brain.Forward.y, -_brain.Forward.x) * (side(i) * 8f * Step) : Vector2.zero;
                    return Players(at);
                });
            }

            return _brain.Phase;
        }

        // ---- bare ---------------------------------------------------------------------------------------------------------------

        /// <summary>Breaks everything that stands there.</summary>
        void BreakBlades()
        {
            for (int i = 0; i < _brain.Blades.Count; i++)
            {
                if (_brain.Blades.State(i) == BladeState.Stands)
                {
                    _brain.BreakBlade(i);
                }
            }
        }

        [Test]
        public void Bare_ItTurnsOnThemAtOnce_AndClawsOnceMore()
        {
            Plain();
            Started();
            Until(() => _brain.IsWild, () =>
            {
                BreakBlades();
                return InFront();
            });
            int rolled = _brain.Attacks(PangolinAttack.Roll);
            Until(() => _brain.Phase == PangolinPhase.Rake, InFront, 5f);
            Assert.That(_brain.Attacks(PangolinAttack.Roll), Is.EqualTo(rolled));
            _hits.Clear();
            Until(() => _brain.Phase != PangolinPhase.Rake, InFront, 5f);
            Assert.That(Blows(PangolinBlow.Rake), Is.EqualTo(3));
        }

        // ---- a drink, and far off ----------------------------------------------------------------------------------------------

        [Test]
        public void ADrink_IsAnsweredAboutEveryOtherTime()
        {
            int answered = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                Started(seed: seed);
                Until(() => _brain.Phase == PangolinPhase.Stalk && _brain.PhaseTime > 0.05f, () => Players(Far));
                Tick(Drinks(_brain.Position + _brain.Forward * 3f));
                answered += _brain.Phase == PangolinPhase.Rake ? 1 : 0;
            }

            Assert.That(answered, Is.InRange(12, 28));
        }

        /// <summary>With what reaches them from where it is; far away somebody may drink in peace.</summary>
        [TestCase(3f, PangolinPhase.Rake)]
        [TestCase(9f, PangolinPhase.Throw)]
        [TestCase(16f, PangolinPhase.Stalk)]
        public void ADrink_IsAnsweredWithWhatReaches(float away, PangolinPhase with)
        {
            _config.DrinkAnswer = 1f;
            Started();
            Until(() => _brain.Phase == PangolinPhase.Stalk && _brain.PhaseTime > 0.05f, () => Players(Far));
            Tick(Drinks(_brain.Position + _brain.Forward * away));
            Assert.That(_brain.Phase, Is.EqualTo(with));
        }

        /// <summary>From its first mark on it leaps at them from where it is: it rolls up, and the whole red sign comes with the leap.</summary>
        [Test]
        public void Later_ItLeapsAtWhoeverDrinks()
        {
            _config.DrinkAnswer = 1f;
            Started(0.5f);
            Until(() => Count(PangolinEventKind.StepsOut) > 0, () => Players(Far));
            Until(() => _brain.Phase == PangolinPhase.Stalk && _brain.PhaseTime > 0.05f, () => Players(Far));
            Vector2 at = _brain.Position - _brain.Position.normalized * 9f;
            Tick(Drinks(at));
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Curl));
            Assert.That(_brain.TimeToBlow(new Vector3(at.x, 0f, at.y)), Is.LessThan(0f), "It doesn't come over the floor.");
            Until(() => _brain.IsInAir, () => Players(at), PangolinBrain.CurlTime + 0.1f);
            Assert.That(_brain.TimeToHeavy(new Vector3(at.x, 0f, at.y)), Is.GreaterThan(0.6f));
            _hits.Clear();
            Until(() => !_brain.IsInAir, () => Players(at), 2f);
            Assert.That(Blows(PangolinBlow.Land), Is.EqualTo(1));
        }

        [Test]
        public void ItDoesNotRunAfterWhoeverKeepsFarOff()
        {
            Started();
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(Players(_brain.Position.magnitude > 2f ? -_brain.Position.normalized * 13f : new Vector2(0f, -15.5f)));
            }

            Assert.That(_brain.Attacks(PangolinAttack.Rake), Is.Zero);
            Assert.That(_brain.Attacks(PangolinAttack.Throw), Is.GreaterThan(2));
        }

        // ---- what opens it, and how far --------------------------------------------------------------------------------------------

        /// <summary>N427: the echoes of the players wear it down until it gives way, whatever it does on its feet, and as a ball too.</summary>
        [Test]
        public void Strain_OpensIt_FromWhateverItUsuallyDoes(
            [Values(PangolinPhase.Stalk, PangolinPhase.Rake, PangolinPhase.Whip, PangolinPhase.Throw, PangolinPhase.Regrow, PangolinPhase.Curl, PangolinPhase.Roll)] PangolinPhase phase,
            [Values(1f, 0.5f)] float health)
        {
            Started(health, 3, together: true);
            int launched = 0;
            Until(() =>
            {
                // Right after it has set off it is no slow ball that only rolls out.
                bool setsOff = Count(PangolinEventKind.Launch) > launched;
                launched = Count(PangolinEventKind.Launch);
                bool ready = phase == PangolinPhase.Roll ? setsOff && !_brain.Digs && !_brain.IsInAir : _brain.PhaseTime > 0.1f;
                return _brain.Phase == phase && ready && (health == 1f || Count(PangolinEventKind.StepsOut) > 0);
            }, () =>
            {
                if (phase == PangolinPhase.Regrow)
                {
                    BreakBlades();
                }

                if (phase == PangolinPhase.Rake)
                {
                    // It takes turns between them, and only rakes whoever is near: so both are.
                    Vector2 before = _brain.Position + _brain.Forward * 3f, aside = new Vector2(_brain.Forward.y, -_brain.Forward.x) * 0.6f;
                    return Players(before - aside, before + aside);
                }

                return Players(phase == PangolinPhase.Whip ? _brain.Position - _brain.Forward * 3.4f : Left, Right);
            }, 90f);
            Assert.That(_brain.GiveWay(), Is.True);
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(phase == PangolinPhase.Roll ? PangolinPhase.Back : PangolinPhase.Reel));
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Tick(Players(Left, Right));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.GiveWay(), Is.False, "Not while it is open.");
        }

        [Test]
        public void Strain_IsRefused_WhereItCouldNotBeShown()
        {
            Started(0.5f);
            _brain.Reset();
            _brain.HealthLeft = 0.5f;
            Refused("asleep");
            _brain.Begin();
            List<BossTarget> players = Players(new Vector2(-3f, -6f), new Vector2(6f, 5f));
            var seen = new HashSet<string>();
            for (float t = 0f; t < 120f; t += Step)
            {
                Tick(players);
                string state = _brain.Phase == PangolinPhase.Rise || _brain.Phase == PangolinPhase.Split || _brain.Phase == PangolinPhase.Uncurl ? _brain.Phase.ToString()
                    : _brain.Digs ? "on the spot" : _brain.IsInAir ? "in the air" : null;
                if (state != null)
                {
                    Refused(state);
                    seen.Add(state);
                }
            }

            Assert.That(seen.Count, Is.EqualTo(5), string.Join(", ", seen));
            _brain.Fold();
            Refused("beaten");
        }

        void Refused(string state)
        {
            (PangolinPhase, float) before = (_brain.Phase, _brain.PhaseTime);
            Assert.That(_brain.GiveWay(), Is.False, state);
            Assert.That((_brain.Phase, _brain.PhaseTime), Is.EqualTo(before), state);
        }

        /// <summary>One opening costs it three tenths at most. Then it tears itself loose, where everybody sees it, and answers.</summary>
        [Test]
        public void AnOpening_CostsItOnlySoMuch([Values(false, true)] bool onItsBack)
        {
            Started();
            Until(() => onItsBack ? Count(PangolinEventKind.Launch) > 0 : _brain.Phase == PangolinPhase.Stalk, () => Players(Far));
            Assert.That(_brain.GiveWay(), Is.True);
            PangolinPhase open = _brain.Phase;
            Assert.That(_brain.Takes(200f, 1000f, 1000f), Is.EqualTo(200f));
            Assert.That(_brain.Takes(200f, 800f, 1000f), Is.EqualTo(_config.OpeningMost * 1000f - 200f).Within(0.01f));
            Tick(InFront());
            Assert.That(Count(PangolinEventKind.TornLoose), Is.EqualTo(1));
            Assert.That(_brain.IsOpen, Is.False);
            Until(() => _brain.Phase != open, InFront, 1f);
            Until(() => _brain.Phase == PangolinPhase.Whip || _brain.Phase == PangolinPhase.Curl, InFront, 0.2f);
        }

        [Test]
        public void ItsHealth_StopsAtEachMark_UntilItsNextPartHasBegun()
        {
            Started();
            Until(() => _brain.Phase == PangolinPhase.Stalk, () => Players(Far));
            float left = 1000f - _brain.Takes(900f, 1000f, 1000f);
            Assert.That(left, Is.EqualTo(_config.Stages[0] * 1000f).Within(1f));
            _brain.HealthLeft = left / 1000f;
            Assert.That(_brain.Stage, Is.EqualTo(1), "The mark is passed all the same.");
            Assert.That(_brain.Takes(100f, left, 1000f), Is.LessThan(0.01f), "Two blows in one moment don't get past it either.");
            Assert.That(_brain.Takes(100f, 20f, 1000f), Is.EqualTo(20f), "Set lower by somebody else it can still be beaten.");
            Tick(Players(Far));
            Assert.That(_brain.Takes(100f, left, 1000f), Is.EqualTo(100f).Within(0.01f));
        }

        // ---- the metal ----------------------------------------------------------------------------------------------------------

        /// <summary>In its last part the thread goes after the party, and then stays long enough to get away from it.</summary>
        [Test]
        public void TheThreadOfMetal_GoesAfterThem_AndThenStays()
        {
            Started(0.2f, together: true);
            List<BossTarget> players = Players(new Vector2(8f, 4f), new Vector2(6f, 8f));
            Until(() => Count(PangolinEventKind.PourWarns) > 0, () => players);
            var been = new List<Vector2>();
            System.Func<List<BossTarget>> watched = () =>
            {
                been.Add(_brain.PourAt);
                return players;
            };
            Until(() => _brain.Pours, watched, 5f);
            Vector2 last = been[been.Count - 1];
            Assert.That((last - new Vector2(7f, 6f)).magnitude, Is.LessThan(0.5f));
            Assert.That(been.Count(at => (at - last).magnitude < 0.001f) * Step, Is.GreaterThan(0.6f), "Time to get away.");
            Until(() => !_brain.Pours, watched, 20f);
            Assert.That((been[been.Count - 1] - last).magnitude, Is.LessThan(0.001f), "It runs where it was announced.");
        }

        // ---- without tricks ---------------------------------------------------------------------------------------------------------

        [Test]
        public void WithoutTricks_ItAnswersNothing()
        {
            _config.HeldShare = _config.DrinkAnswer = 1f;
            _config.RakeEnds = new[] { 1f };
            Started(0.5f, tricks: 0f);
            Until(() => _brain.Phase == PangolinPhase.Rake, () =>
            {
                BreakBlades();
                Assert.That(_brain.IsWild, Is.False);
                return InFront();
            });
            _hits.Clear();
            Until(() => _brain.Phase != PangolinPhase.Rake, InFront);
            Assert.That(Blows(PangolinBlow.Rake), Is.EqualTo(2));
            Until(() => _brain.Phase == PangolinPhase.Stalk, InFront);
            Tick(Drinks(_brain.Position + _brain.Forward * 9f));
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Stalk));
        }
    }
}
