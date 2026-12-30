using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The Lantern Keeper against three and four: each is gone for, each has something to do, and what is meant for all of them still comes.</summary>
    public class KeeperFourTests
    {
        const float Step = 1f / 60f;
        const float Radius = 18f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        bool[] _alive;
        DifficultyLevel _before;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();
        readonly List<KeeperEvent> _events = new List<KeeperEvent>();

        [SetUp]
        public void SetUp()
        {
            _before = Difficulty.Level;
            Difficulty.Level = DifficultyLevel.AsMany;
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
            _config.SizeHooks = _config.SizeCrown = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Difficulty.Level = _before;
            Object.DestroyImmediate(_config);
        }

        void Begin(KeeperPart part, int seed, int fewer, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, seed);
            _brain.SkipTo(part, fewer);
            _at = players.ToArray();
            _alive = players.Select(_ => true).ToArray();
            _hits.Clear();
            _events.Clear();
        }

        void Tick()
        {
            _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), _alive[i])).ToList()));
            _events.AddRange(_brain.Events);
            for (int i = 0; i < _at.Length; i++)
            {
                _at[i] += _brain.PullOn(i);
            }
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

        string Now() => $"{_brain.Stage} {_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}, heading {_brain.Heading:F0}, after {_brain.TargetId}, party {string.Join(" ", _at)}";

        void Only(KeeperAct act, KeeperPart part, int fewer, params Vector2[] players)
        {
            Begin(part, 1, fewer, players);
            _brain.Wanted = act;
            Until(() => _brain.Act == act, 25f, act.ToString());
            _hits.Clear();
            _events.Clear();
        }

        /// <summary>All of them about the place where he begins, each within reach of a hook.</summary>
        static Vector2[] About(int players) => new[] { new Vector2(-2f, 3.2f), new Vector2(2f, 3.2f), new Vector2(-2f, 7.6f), new Vector2(2f, 7.6f) }.Take(players).ToArray();

        /// <summary>Round the middle, each a few steps from the next, and all of them on their way.</summary>
        void Walk(float time)
        {
            for (int i = 0; i < _at.Length; i++)
            {
                float turn = time * 0.4f + i * 0.5f;
                _at[i] = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * 8f;
            }
        }

        // ---- Hooks ----------------------------------------------------------------------------------------------------------

        [Test]
        public void Hooks_ComeForTwo_AndThenForTheOthers_AndTheSignTellsEachInTime([Values(3, 4)] int players)
        {
            Assert.That(_config.BothAgain - KeeperMoves.BothBack, Is.GreaterThanOrEqualTo(ParryCue.Lead), "He has them back before the sign begins");
            Only(KeeperAct.Both, KeeperPart.Hooks, 0, About(players));
            var hit = new Dictionary<int, float>();
            var said = new Dictionary<int, float>();
            Until(() => _brain.Act != KeeperAct.Both, 5f, "over", () =>
            {
                for (int i = 0; i < players; i++)
                {
                    float left = _brain.TimeToBlow(i, _at[i]);
                    if (left > 0f && left <= ParryCue.Lead && !said.ContainsKey(i))
                    {
                        said[i] = _brain.Time + left;
                    }
                }

                foreach (KeeperHit one in _hits.Where(one => !hit.ContainsKey(one.Id)))
                {
                    hit[one.Id] = _brain.Time;
                }
            });
            Assert.That(_hits.Count, Is.EqualTo(players));
            Assert.That(_hits.Select(one => one.Id).Distinct().Count(), Is.EqualTo(players), "One for each");
            Assert.That(_hits.All(one => one.Blow == KeeperBlow.Hook));
            Assert.That(hit.Values.Count(time => time < KeeperMoves.BothLands + 0.1f), Is.EqualTo(2), "He has only two");
            foreach (KeyValuePair<int, float> one in hit)
            {
                Assert.That(said[one.Key], Is.EqualTo(one.Value).Within(2.5f * Step), $"The sign of {one.Key}");
            }
        }

        [Test]
        public void Hooks_TheMoreOfThemHoldTheirs_TheLongerHeIsOpen([Values(3, 4)] int players)
        {
            var open = new List<float>();
            for (int hold = 1; hold <= players; hold++)
            {
                Only(KeeperAct.Both, KeeperPart.Hooks, 0, About(players));
                int seen = 0;
                for (float t = 0f; t < 5f && _brain.Act != KeeperAct.Open; t += Step)
                {
                    Tick();
                    for (; seen < _hits.Count; seen++)
                    {
                        if (seen < hold)
                        {
                            _brain.Parried(KeeperBlow.Hook, _hits[seen].Id);
                        }
                    }
                }

                Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
                Assert.That(_brain.Opening, Is.EqualTo(hold == players ? KeeperOpening.Both : KeeperOpening.One));
                open.Add(_brain.OpenLeft);
            }

            Assert.That(open, Is.Ordered.Ascending);
            Assert.That(open[0], Is.EqualTo(KeeperMoves.ReelOpens + _config.OpenOne).Within(0.03f), "As if one of two had held it");
            Assert.That(open[players - 1], Is.EqualTo(KeeperMoves.ReelOpens + _config.OpenBoth).Within(0.03f), "As if both had");
        }

        [Test]
        public void Hooks_WhoeverGoesDownBeforeTheirTurn_IsLeftInPeace()
        {
            Only(KeeperAct.Both, KeeperPart.Hooks, 0, About(4));
            Until(() => _hits.Count == 2, 2f, "the first two");
            int[] others = { 0, 1, 2, 3 };
            others = others.Where(one => _hits.All(hit => hit.Id != one)).ToArray();
            _alive[others[0]] = false;
            _hits.Clear();
            Until(() => _brain.Act != KeeperAct.Both, 4f, "over", () =>
            {
                Assert.That(_brain.Time < 1.2f || _brain.HookAt(0).Id != others[0] && _brain.HookAt(1).Id != others[0], Now());
            });
            Assert.That(_hits.Select(one => one.Id), Is.EqualTo(new[] { others[1] }));
        }

        // ---- Chains ---------------------------------------------------------------------------------------------------------

        [Test]
        public void Four_HangTwoByTwo_WithWhoeverIsNearest()
        {
            Only(KeeperAct.Bind, KeeperPart.Hooks, 0, new Vector2(-8f, 0f), new Vector2(8f, 0f), new Vector2(-8f, 3f), new Vector2(8f, 3f));
            Until(() => _brain.IsTied, 2f, "tied");
            Assert.That(_brain.Ties.Count, Is.EqualTo(2));
            Assert.That(_brain.Ties.Select(one => Mathf.Min(one.A, one.B)), Is.EquivalentTo(new[] { 0, 1 }));
            Assert.That(_brain.Ties.All(one => Mathf.Abs(one.A - one.B) == 2), "Left with left, right with right");
            Assert.That(_events.Count(one => one.Kind == KeeperEventKind.Tied), Is.EqualTo(2));
            _alive[2] = false;
            Tick();
            Assert.That(_brain.Ties.Count, Is.EqualTo(1), "The other two still hang together");
            Assert.That(_brain.Ties[0].A + _brain.Ties[0].B, Is.EqualTo(4));
        }

        [Test]
        public void Three_TwoHangTogether_AndOneOnTheirOwnEcho_NotTheSameOneTwice()
        {
            Only(KeeperAct.Bind, KeeperPart.Hooks, 0, new Vector2(-3f, 0f), new Vector2(3f, 0f), new Vector2(0f, -9f));
            Until(() => _brain.IsTied, 2f, "tied");
            Assert.That(_brain.Ties.Count, Is.EqualTo(2));
            Assert.That(_brain.Ties[0].ToEcho, Is.False);
            Assert.That(_brain.Ties[1].ToEcho);
            Assert.That(new[] { _brain.Ties[0].A, _brain.Ties[0].B, _brain.Ties[1].A }, Is.EquivalentTo(new[] { 0, 1, 2 }), "Nobody only looks on");
            int first = _brain.Ties[1].A;
            Assert.That(first, Is.EqualTo(2), "Those two stand nearer to each other");
            Until(() => !_brain.IsTied, _config.TieTime + 1f, "free");
            Until(() => _brain.IsTied, 30f, "once more");
            Assert.That(_brain.Ties[1].A, Is.Not.EqualTo(first));
        }

        [Test]
        public void EitherOfTwoChains_TakesHisLegsAway([Values(0, 1)] int which)
        {
            Only(KeeperAct.Bind, KeeperPart.Hooks, 0, new Vector2(-2.2f, -4f), new Vector2(2.2f, -4f), new Vector2(-2.2f, -15f), new Vector2(2.2f, -15f));
            Until(() => _brain.IsTied, 2f, "tied");
            KeeperTie tie = _brain.Ties[which];
            int a = tie.A, b = tie.B, c = _brain.Ties[1 - which].A, d = _brain.Ties[1 - which].B;
            Vector2 Off(float ahead, float right) => _brain.Position + _brain.Forward * ahead + _brain.Right * right;
            void Aside()
            {
                _at[c] = Off(7f, 1.5f);
                _at[d] = Off(7f, -1.5f);
            }

            _brain.Wanted = KeeperAct.Snatch;
            Until(() => _brain.Act == KeeperAct.Snatch && _brain.Time > 0.75f, 9f, "he is busy", () =>
            {
                _at[a] = Off(1f, 1.7f);
                _at[b] = Off(1f, -1.7f);
                Aside();
            });
            Until(() => _brain.Act == KeeperAct.Open, 1f, "he falls", () =>
            {
                _at[a] = Vector2.MoveTowards(_at[a], Off(-6f, 1.9f), 7f * Step);
                _at[b] = Vector2.MoveTowards(_at[b], Off(-6f, -1.9f), 7f * Step);
                Aside();
            });
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Trip));
            Assert.That(_brain.Ties, Is.Empty, "He lets go of all of them");
        }

        // ---- As many as there are hands -------------------------------------------------------------------------------------

        [Test]
        public void TheLight_BurnsForAsManyHands_AndNeverLightsUpOnAnybody([Values(3, 4)] int players)
        {
            for (int seed = 0; seed < 6; seed++)
            {
                Vector2[] party = Enumerable.Range(0, players).Select(i => new Vector2(Mathf.Sin(seed + i * 1.7f), Mathf.Cos(seed + i * 1.7f)) * 7f).ToArray();
                Only(KeeperAct.BeamStart, KeeperPart.Crown, 0, party);
                Assert.That(_brain.FlamesLit, Is.EqualTo(players == 3 ? 14 : 18));
                Assert.That(_brain.FlamesLit / (float)players, Is.EqualTo(_config.BeamFlames / 2f).Within(0.6f), "About as many blows for each as with two");
                foreach (Vector2 at in _at)
                {
                    float off = Mathf.Abs(Mathf.DeltaAngle(_brain.BeamHeading, Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg));
                    Assert.That(Mathf.Min(off, 180f - off), Is.GreaterThan(15f));
                }
            }
        }

        [Test]
        public void HisHands_TakeHold_EvenIfOneOfThemStaysAway([Values(3, 4)] int players)
        {
            Vector2[] party = About(players);
            party[players - 1] = new Vector2(0f, -16f);
            Only(KeeperAct.Grasp, KeeperPart.Crown, 0, party);
            Assert.That(_brain.FlamesLit, Is.EqualTo(players == 3 ? 7 : 9));
        }

        [Test]
        public void Lamps_TheFirstTimeTwo_ThenOneForEach_AndTogetherTheyFeedHimNoMoreThanTwoWould([Values(3, 4)] int players)
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, 0, About(players));
            Until(() => _brain.Lamps.Count > 0, 2f, "lamps");
            _brain.Wanted = KeeperAct.Bind; // no others for now
            Assert.That(_brain.Lamps.Select(lamp => lamp.Owner).Distinct().Count(), Is.EqualTo(2));
            while (_brain.Lamps.Count > 0)
            {
                Assert.That(_brain.StrikeLamp(_brain.Lamps[0].Number, heavy: true));
            }

            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Lamp));
            _brain.Wanted = KeeperAct.LightLamp;
            Until(() => _brain.Lamps.Count > 0, 60f, "lamps again");
            _brain.Wanted = KeeperAct.Bind;
            Assert.That(_brain.Lamps.Select(lamp => lamp.Owner), Is.EquivalentTo(Enumerable.Range(0, players)), "One for each");
            float strength = _config.PieceStrength(true, KeeperPart.Crown) * (1f + BossNumbers.MoreForEach * (players - 2));
            _brain.Strike(0, _brain.Forward, false, strength * 0.95f / _config.ShutShare, out _);
            float left = _brain.PieceLeft;
            Until(() => _brain.Lamps.Count == 0, 10f, "they burn down");
            Assert.That(_events.Count(one => one.Kind == KeeperEventKind.LampBurnt), Is.EqualTo(players));
            Assert.That(_brain.PieceLeft - left, Is.EqualTo(2f * _config.LampFeedsHim).Within(0.01f));
        }

        [Test]
        public void Mirrors_NeverMoreAtOnceThanThereArePlayers_AndInItsSecondHalfEachHasTwo([Values(3, 4)] int players, [Values(0, 1)] int fewer)
        {
            Only(KeeperAct.Mirror, KeeperPart.Echo, fewer, Enumerable.Range(0, players).Select(i => new Vector2(i * 4f - 6f, -7f)).ToArray());
            int most = 0;
            Until(() => _brain.Act != KeeperAct.Mirror, 9f, "over", () =>
            {
                most = Mathf.Max(most, _brain.Mirrors.Count(mirror => !mirror.Struck));
                foreach (KeeperMirror mirror in _brain.Mirrors.Where(mirror => !mirror.Struck))
                {
                    Assert.That(_brain.Mirrors.Count(other => !other.Struck && other.Player == mirror.Player), Is.EqualTo(1), "One after the other");
                }
            });
            Assert.That(most, Is.EqualTo(players));
            for (int i = 0; i < players; i++)
            {
                Assert.That(_hits.Count(hit => hit.Id == i && hit.Blow == KeeperBlow.Mirror), Is.EqualTo(1 + fewer));
            }
        }

        [Test]
        public void Mirrors_TheMoreOfThemHoldTheirs_TheLongerItIsOpen()
        {
            var open = new List<float>();
            for (int hold = 1; hold <= 4; hold++)
            {
                Only(KeeperAct.Mirror, KeeperPart.Echo, 0, Enumerable.Range(0, 4).Select(i => new Vector2(i * 4f - 6f, -7f)).ToArray());
                int seen = 0;
                for (float t = 0f; t < 6f && _brain.Act != KeeperAct.Open; t += Step)
                {
                    Tick();
                    for (; seen < _hits.Count; seen++)
                    {
                        if (seen < hold)
                        {
                            _brain.Parried(KeeperBlow.Mirror, _hits[seen].Id);
                        }
                    }
                }

                Assert.That(_brain.Opening, Is.EqualTo(hold == 4 ? KeeperOpening.Mirrored : KeeperOpening.HalfMirrored));
                open.Add(_brain.OpenLeft);
            }

            Assert.That(open, Is.Ordered.Ascending);
            Assert.That(open[3] - open[0], Is.EqualTo(_config.OpenMirrored - _config.OpenHalfMirrored).Within(0.03f), "From what one of two gets to what both get");
        }

        [Test]
        public void ItCalls_OneForEach_BeforeAnybodyHasASecond([Values(3, 4)] int players)
        {
            Only(KeeperAct.Call, KeeperPart.Echo, 1, Enumerable.Range(0, players).Select(i => new Vector2(i * 4f - 6f, -7f)).ToArray());
            var meant = new List<int>();
            Until(() => _brain.Act != KeeperAct.Call, 20f, "over", () =>
            {
                foreach (KeeperEvent one in _brain.Events.Where(one => one.Kind == KeeperEventKind.PastCame))
                {
                    meant.Add(_brain.Pasts.First(past => past.Number == one.Index).TargetId);
                }
            });
            Assert.That(meant.Count, Is.GreaterThanOrEqualTo(players));
            Assert.That(meant.Take(players).Distinct().Count(), Is.EqualTo(players), string.Join(" ", meant));
        }

        [Test]
        public void TheNumbers_ForOneAndTwo_StayAsTheyWere()
        {
            Assert.That(_config.Calls(1f, true), Is.EqualTo(1));
            Assert.That(_config.Calls(1f, true, 1), Is.EqualTo(2));
            Assert.That(_config.Calls(1f, true, 2), Is.EqualTo(3));
            Assert.That(_config.Calls(0f, true, 2), Is.EqualTo(_config.CallsMostMany), "Still one after another");
            Assert.That(_config.CutsToBurst(true), Is.EqualTo(_config.CutsForBurst));
            Assert.That(_config.CutsToBurst(true, 2), Is.InRange(_config.CutsForBurst + 1, _config.ArcsForShut), "And never more than he lets hang");
            foreach (KeeperAct act in new[] { KeeperAct.BeamStart, KeeperAct.Grasp })
            {
                Only(act, KeeperPart.Crown, 0, About(2));
                Assert.That(_brain.FlamesLit, Is.EqualTo(act == KeeperAct.Grasp ? _config.GraspFlames : _config.BeamFlames));
            }
        }

        // ---- What he puts up with -------------------------------------------------------------------------------------------

        [Test]
        public void HisPatience_IsNotUsedUpTwiceAsFastByFour_AndHeAnswersWhoeverHasDoneMost()
        {
            Vector2[] party = { new Vector2(0f, 1f), new Vector2(3f, 1f), new Vector2(-3f, 1f), new Vector2(0f, -14f) };
            Begin(KeeperPart.Pole, 1, 0, party);
            Tick();
            for (int i = 0; i < 2 * (_config.Patience - 1); i++)
            {
                _brain.Strike(i % 4, _brain.Forward, false, 0.1f, out _);
            }

            Tick();
            Assert.That(_brain.Act, Is.Not.EqualTo(KeeperAct.Ward), "None of them has done more than one of two could");
            Begin(KeeperPart.Pole, 1, 0, party);
            Tick();
            for (int i = 0; i < _config.Patience; i++)
            {
                _brain.Strike(2, _brain.Forward, false, 0.1f, out _);
            }

            _brain.Strike(0, _brain.Forward, false, 0.1f, out _);
            Until(() => _brain.Act == KeeperAct.Ward, 0.1f, "at once");
            Assert.That(_brain.TargetId, Is.EqualTo(2));
        }

        // ---- Whose turn it is -----------------------------------------------------------------------------------------------

        [Test]
        public void EachIsGoneFor_InEveryPart([Values] KeeperPart part, [Values(3, 4)] int players, [Values(0, 1)] int fewer)
        {
            Begin(part, 5, fewer, About(players));
            var turns = new int[players];
            for (float t = 0f; t < 150f; t += Step)
            {
                Walk(t);
                Tick();
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Winds) && _brain.TargetId >= 0)
                {
                    turns[_brain.TargetId]++;
                }
            }

            Assert.That(turns.Sum(), Is.GreaterThan(12));
            Assert.That(turns.Min(), Is.GreaterThanOrEqualTo(turns.Sum() / (3 * players)), string.Join(" ", turns));
        }

        /// <summary>With four somebody is always waiting for their turn: that alone must not keep him from everything that is meant for all of them.</summary>
        [Test]
        public void WhatIsMeantForAll_ComesAboutAsOftenAsWithTwo([Values(KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part, [Values(3, 4)] int players)
        {
            int Great(int count)
            {
                int great = 0;
                for (int seed = 1; seed <= 4; seed++)
                {
                    Begin(part, seed, 0, About(count));
                    for (float t = 0f; t < 180f; t += Step)
                    {
                        Walk(t);
                        Tick();
                    }

                    great += part == KeeperPart.Hooks ? _brain.Times(KeeperAct.Both) + _brain.Times(KeeperAct.Bind)
                        : _brain.Times(KeeperAct.BeamStart) + _brain.Times(KeeperAct.LightLamp) + _brain.Times(KeeperAct.Grasp);
                }

                return great;
            }

            int two = Great(2), more = Great(players);
            Assert.That(more, Is.GreaterThanOrEqualTo(two * 0.6f), $"{more} against {players}, {two} against two");
        }

        // ---- Somebody is down -----------------------------------------------------------------------------------------------

        [Test]
        public void WhoeverIsDown_IsNobodysTarget_InAnyPart([Values] KeeperPart part, [Values(3, 4)] int players, [Values(0, 1)] int fewer)
        {
            int falls = players - 2;
            Begin(part, 7, fewer, About(players));
            float since = 0f;
            int times = 0;
            for (float t = 0f; t < 200f; t += Step)
            {
                Walk(t);
                since += Step;
                if (_alive[falls] && since > 3f && _brain.Act != KeeperAct.Stalk && _brain.Time > 0.3f + 0.4f * (times % 4))
                {
                    _alive[falls] = false;
                    times++;
                    since = 0f;
                }
                else if (!_alive[falls] && since > 6f)
                {
                    _alive[falls] = true;
                    since = 0f;
                }

                _hits.Clear();
                Tick();
                if (_alive[falls])
                {
                    continue;
                }

                Assert.That(_brain.TargetId, Is.Not.EqualTo(falls), Now());
                Assert.That(_hits.All(hit => hit.Id != falls), Now());
                Assert.That(_brain.Lamps.All(lamp => lamp.Owner != falls), Now());
                Assert.That(_brain.Ties.All(tie => tie.A != falls && tie.B != falls), Now());
                Assert.That(_brain.Mirrors.All(mirror => mirror.Player != falls || mirror.Struck), Now());
                Assert.That(_brain.Pasts.All(past => past.TargetId != falls || past.Broken || past.Strikes || past.IsSpent), Now());
                Assert.That(_brain.Act != KeeperAct.Both || Enumerable.Range(0, 2).All(i => _brain.HookAt(i).Id != falls || _brain.HookAt(i).Landed), Now());
            }

            Assert.That(times, Is.GreaterThan(5));
        }

        [Test]
        public void WhoeverHelpsSomebodyUp_HasHimAfterThem_AsTheOnlyOneOfTwoHas([Values] KeeperPart part)
        {
            Begin(part, 3, 0, new Vector2(-2f, 0f), new Vector2(2f, 0f), new Vector2(0f, -6f), new Vector2(1.5f, -6f));
            _alive[2] = false;
            int helper = 0, all = 0;
            for (float t = 0f; t < 60f; t += Step)
            {
                // Two keep near him, behind his back; the third stands over the one who lies there.
                _at[0] = _brain.Position - _brain.Forward * 3f - _brain.Right;
                _at[1] = _brain.Position - _brain.Forward * 3f + _brain.Right;
                _at[2] = new Vector2(0f, -6f);
                _at[3] = new Vector2(1.5f, -6f);
                Tick();
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Winds))
                {
                    all++;
                    helper += _brain.TargetId == 3 ? 1 : 0;
                }
            }

            Assert.That(all, Is.GreaterThan(5));
            Assert.That(helper, Is.GreaterThanOrEqualTo(all * 0.7f), $"{helper} of {all}");
        }
    }
}
