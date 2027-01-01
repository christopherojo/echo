using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Kiln Pangolin and its echoes (N412), in a round court round the origin, as large as in the scene.</summary>
    public class PangolinEchoTests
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

        void Started(bool together, float health, int seed = 1, float tricks = 1f)
        {
            _hits.Clear();
            _events.Clear();
            var court = new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]);
            _brain = new PangolinBrain(_config, court, seed) { Together = together, HealthLeft = health, Tricks = tricks };
            _brain.Begin();
        }

        static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();

        /// <summary>One who stands still, and two who do.</summary>
        static List<BossTarget> One => Players(new Vector2(-3f, -6f));
        static List<BossTarget> Two => Players(new Vector2(-3f, -6f), new Vector2(6f, 5f));

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
        }

        /// <summary>Returns how long it took (s).</summary>
        float Until(System.Func<bool> so, List<BossTarget> players, float longest)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return t;
                }

                Tick(players);
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Pair}).");
            return longest;
        }

        int Count(PangolinEventKind kind) => _events.Count(one => one.Kind == kind);

        // ---- the ways it remembers ------------------------------------------------------------------------------------------

        [Test]
        public void AWay_TellsWhenItTouchesSomebody()
        {
            var path = new PangolinPath(new Vector2(0f, -10f));
            for (float y = -9.9f; y < 10f; y += 0.1f)
            {
                path.Add(new Vector2(0f, y));
            }

            Assert.That(path.Length, Is.EqualTo(20f).Within(0.6f));
            Assert.That(path.Meets(new Vector2(1f, 0f), 2f), Is.EqualTo(10f - Mathf.Sqrt(3f)).Within(0.01f));
            Assert.That(path.Meets(new Vector2(1f, 0f), 2f, 14f), Is.LessThan(0f), "It is past them.");
            Assert.That(path.Meets(new Vector2(1f, 0f), 2f, 9f), Is.EqualTo(9f), "It is upon them already.");
            Assert.That(path.Meets(new Vector2(5f, 0f), 2f), Is.LessThan(0f));
            Assert.That(path.Near(new Vector2(5f, 0f), out float along), Is.EqualTo(5f).Within(0.01f));
            Assert.That(along, Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void AWayRoundTheEdge_StaysThere([Values(-200f, 230f)] float degrees)
        {
            PangolinPath path = PangolinPath.Round(Vector2.zero, 15f, 90f, degrees);
            Assert.That(path.Length, Is.EqualTo(Mathf.Abs(degrees) * Mathf.Deg2Rad * 15f).Within(0.1f));
            Assert.That(Vector2.Distance(path.Start, new Vector2(15f, 0f)), Is.LessThan(0.01f));
            Assert.That(Mathf.Sign(path.Way(0f).y), Is.EqualTo(-Mathf.Sign(degrees)), "With the clock, or against it.");
            for (float along = 0f; along < path.Length; along += 0.7f)
            {
                Assert.That(path.At(along).magnitude, Is.EqualTo(15f).Within(0.05f));
            }
        }

        // ---- its violet balls ------------------------------------------------------------------------------------------------

        /// <summary>N412: "No echoes showed up." After each of its marks they step out of it where everybody sees it, and one rolls with it at once.</summary>
        [Test]
        public void AfterEachMark_EchoesStepOutOfIt_AndRollWithItAtOnce([Values(false, true)] bool together, [Values(1, 2, 3)] int seed)
        {
            Started(together, 1f, seed);
            List<BossTarget> players = together ? Two : One;
            for (float t = 0f; t < 22f; t += Step)
            {
                Tick(players);
            }

            Assert.That(Count(PangolinEventKind.StepsOut) + Count(PangolinEventKind.EchoForms), Is.Zero, "Not while it is whole.");
            for (int stage = 0; stage < 2; stage++)
            {
                _brain.HealthLeft = _config.Stages[stage];
                int stepped = Count(PangolinEventKind.StepsOut);
                Until(() => Count(PangolinEventKind.StepsOut) > stepped, players, 25f);
                Assert.That(_brain.Doubles, Is.EqualTo(stage + 1));
                int rolled = Count(PangolinEventKind.EchoSetsOff);
                Until(() => Count(PangolinEventKind.EchoSetsOff) > rolled, players, 6f);
            }
        }

        /// <summary>D68: an echo is what was. None rolls where it hasn't rolled itself.</summary>
        [Test]
        public void AnEcho_RollsOnlyWhereItHasRolledItself()
        {
            Started(true, 0.2f);
            List<BossTarget> players = Two;
            var been = new List<Vector2>();
            int seen = 0;
            for (int i = 0; i < 90 * 60; i++)
            {
                Tick(players);
                if (_brain.Phase == PangolinPhase.Roll)
                {
                    been.Add(_brain.Position);
                }

                for (int echo = 0; i % 6 == 0 && echo < PangolinEchoes.Most; echo++)
                {
                    if (_brain.Echoes.State(echo) == PangolinEchoState.Rolls)
                    {
                        seen++;
                        Vector2 at = _brain.Echoes.At(echo);
                        Assert.That(been.Min(one => (one - at).sqrMagnitude), Is.LessThan(0.36f));
                    }
                }
            }

            Assert.That(seen, Is.GreaterThan(100));
        }

        /// <summary>Whoever stands still sees each of them coming in time, and never has it and the real one at the same moment.</summary>
        [Test]
        public void AnEcho_IsAnnounced_AndNeverStrikesAlongWithTheRealOne([Values(0.5f, 0.2f)] float health, [Values(1, 2, 3, 4)] int seed)
        {
            Started(true, health, seed);
            List<BossTarget> players = Two;
            var sign = new float[PangolinEchoes.Most, 2];
            var struck = new Dictionary<(int, bool), float>();
            int echoes = 0;
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(players);
                foreach (PangolinHit hit in _hits)
                {
                    bool echo = hit.Blow == PangolinBlow.Echo || hit.Blow == PangolinBlow.EchoBlade;
                    if (hit.Blow == PangolinBlow.Echo)
                    {
                        echoes++;
                        Assert.That(sign[hit.Blade, hit.Id], Is.GreaterThan(0.6f), $"Too short a sign at {t:F2} s");
                    }

                    Assert.That(!struck.TryGetValue((hit.Id, !echo), out float other) || t - other > _config.EchoApart - Step, Is.True, $"{hit.Blow} at {t:F2} s together with another");
                    struck[(hit.Id, echo)] = t;
                }

                _hits.Clear();
                foreach (BossTarget player in players)
                {
                    for (int i = 0; i < PangolinEchoes.Most; i++)
                    {
                        sign[i, player.Id] = _brain.TimeToEcho(player.Position, i) > 0f ? sign[i, player.Id] + Step : 0f;
                    }
                }
            }

            Assert.That(echoes, Is.GreaterThan(1));
        }

        /// <summary>It comes through, and one beat later its echo crosses the same place.</summary>
        [Test]
        public void TheEcho_ComesOneBeatAfterIt([Values(2, 3)] int seed)
        {
            Started(false, 0.5f, seed);
            Until(() => _brain.Pair == PangolinPair.Cross && _brain.Phase == PangolinPhase.Roll && _brain.Echoes.Out > 0, One, 80f);
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == PangolinBlow.Roll), One, 3f);
            float beat = Until(() => _hits.Any(hit => hit.Blow == PangolinBlow.Echo), One, 3f);
            Assert.That(beat, Is.EqualTo(_config.EchoBeat).Within(0.08f));
        }

        [Test]
        public void WithSmallFoesAbout_ThereAreNeverMoreThanTwoExtraBodies([Values(1, 2)] int foes)
        {
            Started(true, 0.2f, seed: 2);
            _brain.Crowd = foes;
            int most = 0;
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(Two);
                most = Mathf.Max(most, _brain.Echoes.Out);
            }

            Assert.That(most, Is.EqualTo(PangolinEchoes.Most - foes));
        }

        /// <summary>In its last part it runs round the court along the edge; from the next time on its echo does that, and it comes straight.</summary>
        [Test]
        public void ItRunsRoundTheEdge_AndLaterItsEchoDoes([Values(1, 2)] int seed)
        {
            Started(true, 0.2f, seed);
            List<BossTarget> players = Two;
            float edge = Radius - _config.BallRadius;
            Until(() => _brain.Trick == PangolinTrick.Round && _brain.Phase == PangolinPhase.Roll && !_brain.Digs, players, 60f);
            for (float t = 0f; _brain.Trick == PangolinTrick.Round && t < 8f; t += Step)
            {
                Assert.That(_brain.Position.magnitude, Is.EqualTo(edge).Within(0.1f));
                Tick(players);
            }

            int ring = -1;
            Until(() =>
            {
                for (int i = 0; i < PangolinEchoes.Most; i++)
                {
                    ring = _brain.Pair == PangolinPair.Ring && _brain.Echoes.State(i) == PangolinEchoState.Rolls && _brain.Echoes.At(i).magnitude > edge - 0.1f ? i : ring;
                }

                return ring >= 0;
            }, players, 90f);
            for (float t = 0f; t < 1.5f; t += Step)
            {
                Assert.That(_brain.Echoes.State(ring), Is.EqualTo(PangolinEchoState.Rolls));
                Assert.That(_brain.Echoes.At(ring).magnitude, Is.EqualTo(edge).Within(0.1f));
                Tick(players);
            }
        }

        // ---- against it --------------------------------------------------------------------------------------------------------

        /// <summary>An echo that is there and near enough for its pieces to reach the real one; -1 for none.</summary>
        int Near()
        {
            for (int i = 0; i < PangolinEchoes.Most; i++)
            {
                if (_brain.Echoes.IsSeen(i) && (_brain.Echoes.At(i) - _brain.Position).magnitude < _config.PiecesReach)
                {
                    return i;
                }
            }

            return -1;
        }

        [Test]
        public void PiecesOfAnEcho_FellItOnItsFeet([Values(1, 2, 3)] int seed)
        {
            Started(true, 0.2f, seed);
            Until(() => _brain.Phase == PangolinPhase.Curl && Near() >= 0, Two, 120f);
            int echo = Near();
            _brain.BreakEcho(echo, _brain.Position - _brain.Echoes.At(echo));
            Assert.That(_brain.Echoes.IsOut(echo), Is.False);
            Assert.That(_brain.PiecesFly, Is.True);
            Until(() => Count(PangolinEventKind.PiecesStrike) > 0, Two, 1f);
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Reel));
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Echoes.Out, Is.Zero, "What opens it breaks the others too.");
        }

        [Test]
        public void PiecesOfAnEcho_CountAsOneBlow_AgainstTheBall_IfTheyFlyItsWay([Values(1, 2)] int seed)
        {
            System.Func<bool> rolls = () => _brain.Phase == PangolinPhase.Roll && !_brain.Digs && !_brain.IsInAir && !_brain.IsLast && _brain.Trick == PangolinTrick.None && Near() >= 0;
            Started(true, 0.5f, seed);
            Until(rolls, Two, 120f);
            int echo = Near(), returns = _brain.Returns;
            _brain.BreakEcho(echo, _brain.Echoes.At(echo) - _brain.Position);
            Assert.That(_brain.Echoes.IsOut(echo), Is.False);
            Assert.That(_brain.PiecesFly, Is.False, "The player looked away from it.");

            Until(rolls, Two, 120f);
            returns = _brain.Returns;
            _brain.BreakEcho(Near());
            Until(() => Count(PangolinEventKind.PiecesStrike) > 0, Two, 1f);
            Assert.That(_brain.Returns, Is.EqualTo(returns + 1));
            Assert.That(_brain.Phase, Is.EqualTo(PangolinPhase.Roll), "It rolls on.");
        }

        [Test]
        public void BurstOpen_ItLosesItsEchoes()
        {
            Started(true, 0.5f);
            Until(() => _brain.Phase == PangolinPhase.Roll && !_brain.Digs && !_brain.IsInAir && _brain.Echoes.Out > 0, Two, 90f);
            Assert.That(_brain.GiveWay(), Is.True);
            Assert.That(_brain.Echoes.Out, Is.Zero);
        }

        // ---- its violet blades ---------------------------------------------------------------------------------------------------

        [Test]
        public void VioletBlades_StandWhereRealOnesLay_AndRattleBeforeTheyComeHome([Values(1, 2)] int seed)
        {
            Started(true, 0.5f, seed);
            Until(() => Count(PangolinEventKind.EchoBlades) > 0, Two, 120f);
            List<Vector2> landed = _events.Where(one => one.Kind == PangolinEventKind.BladeLanded).Select(one => one.At).ToList();
            int[] out_ = Enumerable.Range(0, _brain.EchoBlades.Count).Where(i => _brain.EchoBlades.State(i) != BladeState.Gone).ToArray();
            Assert.That(out_.Length, Is.InRange(1, _config.EchoBlades));
            foreach (int blade in out_)
            {
                Assert.That(landed.Min(one => (one - _brain.EchoBlades.At(blade)).magnitude), Is.LessThan(0.01f));
            }

            float rattled = Until(() => out_.Any(i => _brain.EchoBlades.State(i) == BladeState.Homes), Two, 3f);
            Assert.That(rattled, Is.GreaterThan(0.6f));
        }

        // ---- without them ----------------------------------------------------------------------------------------------------------

        [Test]
        public void WithoutTricks_NoEchoEverComes()
        {
            Started(true, 0.2f, tricks: 0f);
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(Two);
                Assert.That(_brain.Pair, Is.EqualTo(PangolinPair.None));
                Assert.That(_brain.Trick, Is.Not.EqualTo(PangolinTrick.Round));
            }

            Assert.That(Count(PangolinEventKind.StepsOut) + Count(PangolinEventKind.EchoForms) + Count(PangolinEventKind.EchoBlades), Is.Zero);
        }

        [Test]
        public void Reset_ForgetsItsEchoes()
        {
            Started(true, 0.2f);
            Until(() => _brain.Echoes.Out > 0, Two, 60f);
            _brain.Reset();
            Assert.That(_brain.Echoes.Out + _brain.EchoBlades.Out, Is.Zero);
            Assert.That(_brain.Pair, Is.EqualTo(PangolinPair.None));
            Assert.That(_brain.PiecesFly, Is.False);
        }
    }
}
