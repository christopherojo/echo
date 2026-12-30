using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Lantern Heron against three and four, in the same court as in <see cref="HeronBrainTests"/>.</summary>
    public class HeronPartyTests
    {
        const float Step = 1f / 60f;
        const float Radius = 16.8f;
        static readonly Vector2[] Lanterns = { new Vector2(8.9f, 7.5f), new Vector2(-8.9f, 7.5f), new Vector2(-8.9f, -7.5f), new Vector2(8.9f, -7.5f) };

        /// <summary>With only the first lantern burning all of these lie in the dark, and nobody there is near enough to help another up.</summary>
        static readonly Vector2[] Places = { new Vector2(0f, -10f), new Vector2(-10f, 2f), new Vector2(-7f, -7f), new Vector2(-4.5f, 8f) };

        static readonly float[] Five = { 0f, 0f, 0f, 0f, 1f };

        HeronConfig _config;
        HeronBrain _brain;
        readonly List<HeronHit> _hits = new List<HeronHit>();
        readonly List<HeronEvent> _events = new List<HeronEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<HeronConfig>();
            _config.WakeBlows = 0;
            _brain = Bird();
            _hits.Clear();
            _events.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        HeronBrain Bird(int seed = 1) => new HeronBrain(_config, new RamCourt(Vector2.zero, Radius, new Vector2[0], new float[0], new float[0]), Lanterns, seed);

        static BossTarget At(int id, Vector2 at, float up = 0f, bool alive = true) => new BossTarget(id, new Vector3(at.x, up, at.y), alive);
        static List<BossTarget> Players(int count, params int[] down) => Places.Take(count).Select((at, i) => At(i, at, alive: !down.Contains(i))).ToList();

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
        }

        void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 60f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        void Started(float health = 1f)
        {
            _brain.Together = true;
            _brain.HealthLeft = health;
            _brain.Begin();
        }

        /// <summary>Only the lantern in the far corner burns.</summary>
        void InTheDarkButForOne()
        {
            for (int i = 0; i < Lanterns.Length; i++)
            {
                _brain.Lit(i, i == 0);
            }
        }

        int Count(HeronEventKind kind) => _events.Count(one => one.Kind == kind);

        /// <summary>Whom its echo drew back for in the last step.</summary>
        List<int> StirredNow() => _brain.Events.Where(one => one.Kind == HeronEventKind.Stirred).Select(one => System.Array.FindIndex(Places, at => (at - one.At).magnitude < 0.5f)).ToList();

        // ---- Its bill ----------------------------------------------------------------------------------------------------------

        [Test]
        public void ItStrikesAtEverybody_AndOfManyOneMoreMayMissIt([Values(2, 3, 4)] int count)
        {
            Started();
            Until(() => _brain.Phase == HeronPhase.Spear, () => Players(count));
            Assert.That(_brain.Marks.Count, Is.EqualTo(count + _config.ExtraStrikes));
            Assert.That(_brain.Marks.Take(count).Select(mark => mark.Target).Distinct().Count(), Is.EqualTo(count));
            Assert.That(_brain.AnswersNeeded, Is.EqualTo(count + _config.ExtraStrikes - _config.Misses - (count > 2 ? _config.SpareMany : 0)));
        }

        [Test]
        public void InARow_ARoundIsForTwoOfThem_AndTheOthersComeFirstInTheNext([Values(1, 2, 3)] int seed)
        {
            _config.UnderRange = 0f;
            _config.RowSkim = _config.RowBuffet = 0f;
            _brain = Bird(seed);
            _brain.Chain.Set(Five, 0.2f, 0.2f);
            Started();
            List<BossTarget> InTheLight()
            {
                for (int i = 0; i < Lanterns.Length; i++)
                {
                    _brain.Lit(i, true);
                }

                return Players(4);
            }

            int rounds = 0, pairs = 0;
            List<int> last = null;
            HeronPhase was = _brain.Phase;
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(InTheLight());
                if (_brain.Phase == HeronPhase.Spear && was != HeronPhase.Spear)
                {
                    bool follows = _brain.Chain.Begun > 1;
                    List<int> now = follows ? _brain.Marks.Select(mark => mark.Target).ToList() : null;
                    if (follows)
                    {
                        rounds++;
                        Assert.That(now.Distinct().Count(), Is.EqualTo(2));
                        Assert.That(now.Count, Is.EqualTo(_config.RowStrikes));
                        Assert.That(_brain.AnswersNeeded, Is.EqualTo(_config.RowStrikes), "As many as two have to give.");
                        if (last != null)
                        {
                            pairs++;
                            Assert.That(now.Intersect(last), Is.Empty, "Whoever was left out comes first.");
                        }
                    }

                    last = now;
                }
                else if (_brain.Phase == HeronPhase.Fly || _brain.Phase == HeronPhase.Buffet)
                {
                    last = null;
                }

                was = _brain.Phase;
            }

            Assert.That(rounds, Is.GreaterThan(2));
            Assert.That(pairs, Is.GreaterThan(0));
        }

        // ---- Its echo ------------------------------------------------------------------------------------------------------------

        [Test]
        public void LaterOn_WhileItsBillGoesForOne_ItsEchoGoesForAnother_FromTheThirdOneOn([Values(2, 3, 4)] int count)
        {
            Started(health: 0.5f);
            InTheDarkButForOne();
            Until(() => _brain.Phase == HeronPhase.Spear, () => Players(count));
            int strikes = _brain.Marks.Count, beside = 0;
            for (int i = 0; i < strikes; i++)
            {
                // It has just begun to draw back for this strike.
                Assert.That(_brain.Strike, Is.EqualTo(i));
                List<int> stirred = StirredNow();
                Assert.That(stirred.Count, Is.EqualTo(count > 2 && i % 2 == 0 ? 1 : 0), $"Strike {i + 1}");
                if (stirred.Count > 0)
                {
                    beside++;
                    Assert.That(stirred[0], Is.Not.EqualTo(_brain.Marks[0].Target), "Not at whoever its bill goes for,");
                    Assert.That(_brain.Marks.Count < 2 || stirred[0] != _brain.Marks[1].Target, Is.True, "nor at whoever is next.");
                }

                int next = i + 1;
                Until(() => _brain.Strike == next || _brain.Phase != HeronPhase.Spear, () => Players(count));
            }

            Assert.That(beside > 0, Is.EqualTo(count > 2));
        }

        [Test]
        public void AtFirst_AndWhereLightLies_ItsEchoStaysAway([Values(true, false)] bool light)
        {
            Started(light ? 0.5f : 1f);
            for (float t = 0f; t < 20f; t += Step)
            {
                for (int i = 0; i < Lanterns.Length; i++)
                {
                    _brain.Lit(i, light || i == 0);
                }

                Tick(Players(4));
            }

            Assert.That(Count(HeronEventKind.Struck), Is.GreaterThan(3));
            Assert.That(Count(HeronEventKind.Stirred), Is.Zero);
        }

        /// <summary>One of four down was a storm for the other three: now as many strikes at a time as there are who are down.</summary>
        [Test]
        public void WhileSomebodyIsDown_ItsEchoGoesForAsManyAsAreDown_InTurn([Values(1, 2)] int down)
        {
            Started();
            InTheDarkButForOne();
            List<BossTarget> players = down == 1 ? Players(4, 3) : Players(4, 1, 3);
            Until(() => _brain.Phase == HeronPhase.Stalk, () => players);
            var struck = new List<int>();
            int beats = 0;
            for (float t = 0f; t < _config.WaterEvery * 6.5f; t += Step)
            {
                InTheDarkButForOne();
                Tick(players);
                List<int> now = StirredNow();
                beats += now.Count > 0 ? 1 : 0;
                Assert.That(now.Count, Is.EqualTo(0).Or.EqualTo(down));
                Assert.That(now.Distinct().Count(), Is.EqualTo(now.Count));
                struck.AddRange(now);
            }

            Assert.That(beats, Is.InRange(5, 7), "As it takes off the time begins anew, so one may be missing.");
            int living = 4 - down;
            Assert.That(struck.Distinct().Count(), Is.EqualTo(living));
            Assert.That(struck, Has.None.EqualTo(3), "Nobody who lies there.");
            int[] each = struck.GroupBy(id => id).Select(one => one.Count()).ToArray();
            Assert.That(each.Max() - each.Min(), Is.LessThanOrEqualTo(1), string.Join(" ", struck));
        }

        [Test]
        public void WhoeverHelpsThemUp_HasItAfterThem_EveryOtherTime()
        {
            Started();
            InTheDarkButForOne();
            List<BossTarget> players = Players(4, 3);
            players[0] = At(0, Places[3] + new Vector2(0f, -1.2f));
            Until(() => _brain.Phase == HeronPhase.Stalk, () => players);
            _events.Clear();
            for (float t = 0f; t < _config.WaterEvery * 6.5f; t += Step)
            {
                InTheDarkButForOne();
                Tick(players);
            }

            var helper = new Vector2(players[0].Position.x, players[0].Position.z);
            int all = Count(HeronEventKind.Stirred), there = _events.Count(one => one.Kind == HeronEventKind.Stirred && (one.At - helper).magnitude < 0.1f);
            Assert.That(all, Is.InRange(6, 7));
            Assert.That(there, Is.InRange(3, 4));
        }

        [Test]
        public void ThereAreNeverMoreStrikesOfItsEcho_ThanCanBeSeen([Values(0, 1, 2)] int down, [Values(0.5f, 0.2f)] float health)
        {
            Started(health);
            InTheDarkButForOne();
            List<BossTarget> players = down == 0 ? Players(4) : down == 1 ? Players(4, 3) : Players(4, 1, 3);
            int most = 0;
            for (float t = 0f; t < 120f; t += Step)
            {
                Tick(players);
                most = Mathf.Max(most, _brain.Repeats.Count);
            }

            Assert.That(most, Is.InRange(2, HeronEchoes.Most));
        }

        // ---- Its bill sits fast ----------------------------------------------------------------------------------------------------

        /// <summary>Whoever its next strike is meant for steps out of its way at the last moment; and while its bill sits fast they are all at its head.</summary>
        List<BossTarget> Answering(int count)
        {
            if (_brain.Phase == HeronPhase.Stuck)
            {
                Vector2 head = _brain.Position + _brain.Forward * _config.Reach;
                return Enumerable.Range(0, count).Select(i => At(i, head + new Vector2(i % 2 == 0 ? 1.2f : -1.2f, i < 2 ? 0.6f : -0.6f))).ToList();
            }

            List<BossTarget> players = Players(count);
            foreach (HeronMark mark in _brain.Marks.Where(mark => mark.Left < 0.1f && mark.Target >= 0))
            {
                players[mark.Target] = At(mark.Target, Places[mark.Target] + new Vector2(2f, 0f));
            }

            return players;
        }

        /// <summary>Somebody has to bring the lantern there, and guards those who strike.</summary>
        [Test]
        public void LaterOn_WhileItsBillSitsFast_ItsEchoComesForThoseAtItsHead_UnlessLightIsThere([Values(2, 4)] int count, [Values(true, false)] bool light)
        {
            Started(health: 0.5f);
            Until(() => _brain.Phase == HeronPhase.Stuck && _brain.StuckFor >= _config.StuckTime, () =>
            {
                InTheDarkButForOne();
                return Answering(count);
            }, 120f);
            _events.Clear();
            Until(() => _brain.Phase != HeronPhase.Stuck, () =>
            {
                InTheDarkButForOne();
                _brain.Carried(_brain.Position + _brain.Forward * _config.Reach, light ? _config.CarriedReach : 0f);
                return Answering(count);
            });

            int stirred = Count(HeronEventKind.Stirred);
            if (light)
            {
                Assert.That(stirred, Is.Zero);
            }
            else if (count == 2)
            {
                Assert.That(stirred, Is.EqualTo(1), "Only as it comes free.");
            }
            else
            {
                Assert.That(stirred, Is.InRange(2, 3), "At one of them after the other, and as it comes free.");
            }
        }

        // ---- What it puts up with ----------------------------------------------------------------------------------------------------

        [Test]
        public void ItPutsUpWithAsMuchFromEachOfFour_AsFromEachOfTwo()
        {
            _config.StalkTime = _config.StalkTimeLate = 5f;
            Started();
            Until(() => _brain.Phase == HeronPhase.Stalk, () => Players(4));
            for (int i = 0; i < 4; i++)
            {
                _brain.Hurt(_config.Temper * 0.45f, i);
            }

            Tick(Players(4));
            Tick(Players(4));
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Stalk), "None of them has done more to it than one of two.");
            _brain.Hurt(_config.Temper * 0.25f, 0);
            Tick(Players(4));
            Tick(Players(4));
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Buffet), "All together it is enough.");
        }

        [Test]
        public void ButNotWithMoreFromOneOfThem()
        {
            _config.StalkTime = _config.StalkTimeLate = 5f;
            Started();
            Until(() => _brain.Phase == HeronPhase.Stalk, () => Players(4));
            _brain.Hurt(_config.Temper + 1f, 2);
            Tick(Players(4));
            Tick(Players(4));
            Assert.That(_brain.Phase, Is.EqualTo(HeronPhase.Buffet));
        }

        [Test]
        public void ItsWing_MayCatchOneOfMany_AndItStillLandsOffBalance([Values(2, 4)] int count)
        {
            _config.PassesTogether = 1;
            Started();
            int caught = 0, once = 0;
            for (float t = 0f; t < 150f; t += Step)
            {
                HeronPhase was = _brain.Phase;
                int before = _hits.Count;

                // The first of them stands there, and all the others jump.
                Tick(Enumerable.Range(0, count).Select(i => At(i, Places[i], i > 0 && was == HeronPhase.Skim ? 1.2f : 0f)).ToList());
                caught = _brain.Phase == HeronPhase.TakeOff ? 0 : caught + _hits.Skip(before).Count(hit => hit.Blow == HeronBlow.Wing);
                if (was == HeronPhase.Land && _brain.Phase != HeronPhase.Land && caught == 1)
                {
                    once++;
                    Assert.That(_brain.Phase, Is.EqualTo(count > 2 ? HeronPhase.Reel : HeronPhase.Stalk));
                }

                caught = _brain.Phase == HeronPhase.Stalk || _brain.Phase == HeronPhase.Reel ? 0 : caught;
            }

            Assert.That(once, Is.GreaterThan(0));
        }
    }
}
