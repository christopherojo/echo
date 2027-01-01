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
    /// <summary>The Lantern Keeper's attacks in a row (N351): how they follow each other, what ends a row, and his rest after it.</summary>
    public class KeeperRowTests
    {
        const float Step = 1f / 60f, Radius = 18f, Beat = 0.2f, OpenMore = 0.2f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();

        /// <summary>Attacks that followed each other, and how long he had rested before the first (s).</summary>
        sealed class Row
        {
            public readonly List<KeeperAct> Acts = new List<KeeperAct>();

            /// <summary>And also what some of them turned into at the end.</summary>
            public readonly List<KeeperAct> All = new List<KeeperAct>();
            public float Rested;
        }

        [SetUp]
        public void SetUp()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <param name="length">So many attacks each row has; 0 if nobody sets it.</param>
        void Begin(KeeperPart part, int length, int fewer, int seed, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, seed);
            if (length > 0)
            {
                _brain.Chain.Set(Enumerable.Range(1, BossChain.Longest).Select(i => i == length ? 1f : 0f).ToArray(), Beat, OpenMore);
            }

            _brain.SkipTo(part, fewer);
            _at = players;
            _hits.Clear();
        }

        static Vector2[] Near(int players) => players == 1 ? new[] { new Vector2(0f, -5f) } : new[] { new Vector2(0f, -5f), new Vector2(3f, -5f) };

        void Tick() => _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList()));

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

            Assert.Fail($"Never: {what}. {_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}, {_brain.Chain.Begun} of {_brain.Chain.Length}");
        }

        /// <summary>What outlasts the attack it came from, or isn't a blow.</summary>
        static bool IsItsOwn(KeeperBlow blow) => blow != KeeperBlow.Ring && blow != KeeperBlow.Arc && blow != KeeperBlow.Lamp && blow != KeeperBlow.Beam && blow != KeeperBlow.Pull && blow != KeeperBlow.Mirror && blow != KeeperBlow.Past;

        /// <summary>He fights those who only stand there. Between two attacks of a row there is never more than the beat and his way to them, and each blow is seen coming.</summary>
        List<Row> Watch(float time)
        {
            var rows = new List<Row>();
            float winds = 0f;
            for (float t = 0f; t < time; t += Step)
            {
                bool goesOn = _brain.Chain.IsRunning;
                float stood = _brain.Act == KeeperAct.Stalk ? _brain.Time : 0f;

                // From one act straight into another: that is still the same attack, which ends in another way. Only back from outside it leaps by itself.
                bool turnsInto = _brain.Act != KeeperAct.Stalk && _brain.Act != KeeperAct.Away;
                _hits.Clear();
                Tick();
                winds += Step;
                foreach (KeeperEvent one in _brain.Events.Where(one => one.Kind == KeeperEventKind.Winds))
                {
                    winds = 0f;
                    var act = (KeeperAct)one.Index;
                    if (act == KeeperAct.SwingBack || act == KeeperAct.Hop)
                    {
                        continue;
                    }

                    if (turnsInto)
                    {
                        rows[rows.Count - 1].All.Add(act);
                        continue;
                    }

                    if (goesOn)
                    {
                        Assert.That(stood, Is.InRange(Beat - 2f * Step, Beat + _config.RowWaits + 2f * Step), $"To {act}: he goes straight on");
                    }
                    else
                    {
                        rows.Add(new Row { Rested = stood });
                    }

                    rows[rows.Count - 1].Acts.Add(act);
                    rows[rows.Count - 1].All.Add(act);
                }

                if (_brain.Act != KeeperAct.SwingBack && _hits.Any(hit => IsItsOwn(hit.Blow)))
                {
                    Assert.That(winds, Is.GreaterThan(BossNumbers.ShortestTell - 0.001f), $"{_brain.Act}: its whole warning");
                }
            }

            return rows;
        }

        [Test]
        public void ThreeInARow_ThenHeRests_AndEachIsSeenComing([Values] KeeperPart part, [Values(1, 2)] int players)
        {
            Begin(part, 3, 0, 5, Near(players));
            List<Row> rows = Watch(120f);
            Assert.That(rows.Max(row => row.Acts.Count), Is.EqualTo(3));
            Assert.That(rows.Count(row => row.Acts.Count == 3), Is.GreaterThan(1), string.Join(" | ", rows.Select(row => string.Join(" ", row.Acts))));
        }

        [Test]
        public void WithoutTheDifficulty_EachStandsAlone([Values] KeeperPart part, [Values(1, 2)] int players)
        {
            Begin(part, 0, 0, 5, Near(players));
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick();
                Assert.That(_brain.Chain.GoesOn, Is.False);
                Assert.That(_brain.Chain.OpenShare, Is.EqualTo(1f));
            }
        }

        [Test]
        public void TheLongerARow_TheLongerHeRests([Values(KeeperPart.Pole, KeeperPart.Hooks)] KeeperPart part, [Values(1, 2)] int players)
        {
            _config.PolePause = _config.HooksPause = Vector2.one;
            Begin(part, 5, 0, 5, Near(players));
            List<Row> rows = Watch(120f);
            float pause = 1f + (players == 1 ? _config.AlonePause : 0f);
            for (int i = 1; i < rows.Count; i++)
            {
                if (rows[i - 1].Acts.Last() == KeeperAct.Bind)
                {
                    // Tied together they have him at them at once.
                    continue;
                }

                Assert.That(rows[i].Rested, Is.GreaterThan(pause * (1f + OpenMore * (rows[i - 1].Acts.Count - 1)) - 3f * Step), $"After {string.Join(" ", rows[i - 1].Acts)}");
            }
        }

        /// <summary>Whatever they have to answer in a way of its own is alone or last, nothing comes three times, and five are the most, also where the echo does it twice.</summary>
        [TestCase(KeeperPart.Pole, 0)]
        [TestCase(KeeperPart.Hooks, 0)]
        [TestCase(KeeperPart.Crown, 0)]
        [TestCase(KeeperPart.Echo, 0)]
        [TestCase(KeeperPart.Echo, 1)]
        public void WhatHasAWayOfItsOwn_OnlyEndsARow(KeeperPart part, int fewer)
        {
            var alone = new[] { KeeperAct.Shut, KeeperAct.Bind, KeeperAct.Rake, KeeperAct.BeamStart, KeeperAct.LightLamp, KeeperAct.Grasp, KeeperAct.Stamp, KeeperAct.Mirror, KeeperAct.Call, KeeperAct.Away };
            var twice = new[] { KeeperAct.Palm, KeeperAct.Stomp, KeeperAct.Leap };
            int longest = 0;
            foreach (int seed in new[] { 3, 8 })
            {
                Begin(part, 5, fewer, seed, Near(2));
                foreach (Row one in Watch(120f))
                {
                    List<KeeperAct> acts = one.Acts, all = one.All;
                    string row = string.Join(" ", all);
                    Assert.That(acts.Take(acts.Count - 1).Intersect(alone), Is.Empty, row);
                    int strikes = acts.Sum(act => fewer == 1 && twice.Contains(act) ? 2 : 1);
                    longest = Mathf.Max(longest, strikes);
                    Assert.That(strikes, Is.LessThanOrEqualTo(BossChain.Longest), row);
                    for (int i = 2; i < all.Count; i++)
                    {
                        Assert.That(all[i] == all[i - 1] && all[i] == all[i - 2], Is.False, row);
                    }
                }
            }

            Assert.That(longest, Is.GreaterThan(2));
        }

        [Test]
        public void AParryThatOpensHim_EndsTheRow_AndTheOpeningIsAsLongAsEver()
        {
            Begin(KeeperPart.Pole, 3, 0, 5, new Vector2(0f, 2.4f), new Vector2(3f, 2.4f));
            Until(() => _brain.Act == KeeperAct.SwingBack && _brain.Chain.GoesOn, 60f, "a swing that isn't the last");
            _brain.Parried(KeeperBlow.Lantern, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
            Assert.That(_brain.Chain.GoesOn, Is.False);
            Until(() => _brain.IsOpen, 1f, "open");
            Assert.That(_brain.OpenLeft, Is.InRange(_config.OpenLantern - 2f * Step, _config.OpenLantern + 0.001f));
        }

        [TestCase(KeeperPart.Pole, KeeperAct.Break)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Rise)]
        [TestCase(KeeperPart.Crown, KeeperAct.FalseEnd)]
        public void WithHisNextPart_TheRowIsOver(KeeperPart part, KeeperAct change)
        {
            Begin(part, 5, 1, 5, Near(2));
            Until(() => _brain.Chain.IsRunning && _brain.Act != KeeperAct.Stalk, 90f, "in the middle of a row");
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Until(() => _brain.Act == change, 4f, change.ToString());
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void WhoeverTriesAgain_IsNotInTheMiddleOfARow()
        {
            Begin(KeeperPart.Pole, 5, 0, 5, Near(2));
            Until(() => _brain.Chain.IsRunning, 20f, "a row");
            _brain.Reset();
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        /// <summary>A leap into the empty floor: in the middle of a row he is up again at once, and as its last blow it costs him the more.</summary>
        [TestCase(1, false)]
        [TestCase(3, true)]
        [TestCase(3, false)]
        public void HisLeapMissesThem(int length, bool goesOn)
        {
            float share = 1f + OpenMore * (length - 1);
            Begin(KeeperPart.Crown, length, 0, 5, Near(1));
            Until(() => _brain.Act == KeeperAct.Pounce && _brain.Chain.GoesOn == goesOn && (goesOn || _brain.Chain.OpenShare > share - 0.01f), 400f, "he leaps");
            int missed = _brain.Times(KeeperOpening.Missed);
            _hits.Clear();
            Until(() => _brain.Act != KeeperAct.Pounce, 4f, "it is over", () =>
            {
                Vector2 way = _at[0] - _brain.Position;
                _at[0] += _brain.Time > KeeperMoves.PounceAims ? new Vector2(way.y, -way.x).normalized * (9f * Step) : Vector2.zero;
            });
            Assert.That(_hits.Any(hit => hit.Blow == KeeperBlow.Pounce), Is.False);
            Assert.That(_brain.Act, Is.EqualTo(goesOn ? KeeperAct.Stalk : KeeperAct.Open));
            Assert.That(_brain.Times(KeeperOpening.Missed), Is.EqualTo(goesOn ? missed : missed + 1));
            if (!goesOn)
            {
                Until(() => _brain.IsOpen, 1f, "open");
                Assert.That(_brain.OpenLeft, Is.InRange(_config.OpenMissed * share - 2f * Step, _config.OpenMissed * share + 0.001f));
            }
        }
    }
}
