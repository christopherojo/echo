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
    /// <summary>He seems to be dead, his echo comes, and what it does in its two halves; and one alone against all of him.</summary>
    public class KeeperLastStageTests
    {
        const float Step = 1f / 60f, Radius = 18f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        float _high;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();
        readonly List<KeeperEvent> _events = new List<KeeperEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();
            _high = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Difficulty.Level = DifficultyLevel.AsMany;
            Object.DestroyImmediate(_config);
        }

        void Begin(KeeperPart part, int fewer, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, 5);
            _brain.SkipTo(part, fewer);
            _at = players;
            _hits.Clear();
            _events.Clear();
            Tick();
        }

        void Tick()
        {
            _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, _high, at.y), true)).ToList()));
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

            Assert.Fail($"Never: {what}. {_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}");
        }

        void Only(KeeperAct act, KeeperPart part, int fewer, params Vector2[] players)
        {
            Begin(part, fewer, players);
            _brain.Wanted = act;
            Until(() => _brain.Act == act, 70f, act.ToString());
            _hits.Clear();
            _events.Clear();
        }

        bool Said(KeeperEventKind kind) => _events.Any(one => one.Kind == kind);
        int Count(KeeperBlow blow, int who) => _hits.Count(hit => hit.Blow == blow && hit.Id == who);

        // ---- He seems to be dead --------------------------------------------------------------------------------------------

        [Test]
        public void AfterHisThirdPart_ItLooksLikeTheEnd_AndIsNot()
        {
            Begin(KeeperPart.Crown, 1, new Vector2(0f, -5f), new Vector2(3f, -5f));
            _events.Clear();
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Assert.That(_brain.Events.Any(one => one.Kind == KeeperEventKind.SeemsOver));
            Tick();
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.FalseEnd));
            Assert.That(_brain.Share, Is.Zero, "His bar is empty");
            Assert.That(_brain.CanBeStruck, Is.False);
            _hits.Clear();
            float quiet = 0f;
            Until(() => Said(KeeperEventKind.HeartBeats), 8f, "his heart beats", () => quiet += _brain.LooksDead && _brain.Time > KeeperMoves.FallenAt ? Step : 0f);
            Assert.That(quiet, Is.InRange(3f, 4f), "So long all of it is quiet");
            Until(() => _brain.Act == KeeperAct.Tear, 5f, "his echo tears itself out");
            Assert.That(_brain.Share, Is.LessThan(0.01f));
            float before = 0f;
            Until(() => _brain.Act != KeeperAct.Tear, 6f, "it stands there", () =>
            {
                Assert.That(_brain.Share, Is.GreaterThanOrEqualTo(before), "It only fills");
                before = _brain.Share;
            });
            Assert.That(_brain.Share, Is.EqualTo(1f).Within(0.001f), "Full again");
            Assert.That(_hits, Is.Empty, "And nobody is hurt in all that");

            // Nothing that the hall takes for the end.
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Fight));
            Assert.That(_brain.HasBurst, Is.False);
            foreach (KeeperEventKind end in new[] { KeeperEventKind.Falls, KeeperEventKind.Shattered, KeeperEventKind.ShowsHim, KeeperEventKind.LampDies, KeeperEventKind.Ended })
            {
                Assert.That(Said(end), Is.False, end.ToString());
            }
        }

        [Test]
        public void TheMarks_AreThoseOfThree_AndOfTwoHalvesOnlyOnceItStandsThere()
        {
            Begin(KeeperPart.Pole, 0, new Vector2(0f, -5f));
            Assert.That(_brain.Marks.Count, Is.EqualTo(2));
            Assert.That(_brain.Marks[0], Is.InRange(0.5f, 0.8f));
            Assert.That(_brain.Marks[1], Is.InRange(0.25f, 0.5f));
            Begin(KeeperPart.Echo, 0, new Vector2(0f, -5f));
            Assert.That(_brain.Marks, Is.EqualTo(new[] { 0.5f }));
        }

        [Test]
        public void HalfOfItGone_ItRoars_Once()
        {
            Begin(KeeperPart.Echo, 0, new Vector2(0f, -5f), new Vector2(3f, -5f));
            Assert.That(_brain.IsRoused, Is.False);
            _brain.Strike(0, _brain.Forward, false, 90000f, out _);
            Until(() => Said(KeeperEventKind.Roused), 8f, "it roars");
            Assert.That(_brain.IsRoused && _brain.IsLast);
            _events.Clear();
            Until(() => _brain.Act != KeeperAct.Rouse, 3f, "it goes on");
            Until(() => Said(KeeperEventKind.Winds), 6f, "and attacks");
            Assert.That(Said(KeeperEventKind.Roused), Is.False);
        }

        // ---- The foot and the leap ------------------------------------------------------------------------------------------

        [TestCase(KeeperPart.Crown, 0, 1)]
        [TestCase(KeeperPart.Echo, 0, 1)]
        [TestCase(KeeperPart.Echo, 1, 2)]
        public void Stomp_ARingRunsOut_AndGoesUnderWhoeverJumps(KeeperPart part, int fewer, int rings)
        {
            foreach (bool jumps in new[] { false, true })
            {
                Only(KeeperAct.Stomp, part, fewer, new Vector2(0f, -3f), new Vector2(3f, -4f));
                _high = jumps ? 1f : 0f;
                Until(() => _brain.Act != KeeperAct.Stomp && _brain.Rings.Count == 0, 9f, "over", () => _brain.Wanted = KeeperAct.Bind);
                Assert.That(_events.Count(one => one.Kind == KeeperEventKind.RingSent), Is.EqualTo(rings));
                Assert.That(Count(KeeperBlow.Ring, 0), Is.EqualTo(jumps ? 0 : rings));
                _high = 0f;
            }
        }

        [Test]
        public void HisLeap_LandsWhereTheyWere_AStepAsideIsEnough_AndOpensHim_AndNoBladeHoldsIt()
        {
            Only(KeeperAct.Pounce, KeeperPart.Crown, 0, new Vector2(0f, -4f), new Vector2(9f, 9f));
            int who = _brain.TargetId;
            Until(() => _brain.Act != KeeperAct.Pounce, 4f, "over");
            Assert.That(Count(KeeperBlow.Pounce, who), Is.EqualTo(1), "Whoever stands is hit");
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Stalk), "And he goes on");
            Only(KeeperAct.Pounce, KeeperPart.Crown, 0, new Vector2(0f, -4f), new Vector2(9f, 9f));
            who = _brain.TargetId;
            Until(() => _brain.Act != KeeperAct.Pounce, 4f, "over", () =>
            {
                Vector2 way = _at[who] - _brain.Position;
                _at[who] += _brain.Time > KeeperMoves.PounceAims ? new Vector2(way.y, -way.x).normalized * (9f * Step) : Vector2.zero;
            });
            Assert.That(Count(KeeperBlow.Pounce, who), Is.Zero);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open), "All his weight went into the empty floor");
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Missed));

            // Rolled through: he landed on them, and yet has hit nobody.
            Only(KeeperAct.Pounce, KeeperPart.Crown, 0, new Vector2(0f, -4f), new Vector2(9f, 9f));
            who = _brain.TargetId;
            Until(() => Count(KeeperBlow.Pounce, who) > 0, 4f, "he lands on them");
            _brain.Parried(KeeperBlow.Pounce, who);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Pounce));
            _brain.Evaded(KeeperBlow.Pounce, who);
            Until(() => _brain.Act != KeeperAct.Pounce, 1f, "over");
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Missed));
        }

        /// <summary>Up there nobody can tell where or when it comes down; then it is there in a third of a second.</summary>
        [TestCase(0, 1)]
        [TestCase(1, 2)]
        public void TheLeap_NoShadowWhileItHangsThere_ThenItGrowsFromAPoint_WhereSomebodyWas(int fewer, int leaps)
        {
            Only(KeeperAct.Leap, KeeperPart.Echo, fewer, new Vector2(-3f, -4f), new Vector2(5f, 2f));
            int landed = 0, dived = 0;
            float falls = 0f, wide = 0f;
            Vector2 spot = Vector2.zero;
            Until(() => _brain.Act != KeeperAct.Leap, 9f, "over", () =>
            {
                int now = _brain.LeapNow;
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Dives))
                {
                    dived++;
                    falls = wide = 0f;
                    spot = _brain.ShadowAt;
                    Assert.That(_at.Min(at => (at - spot).magnitude), Is.LessThan(0.1f), "Under it stands whoever it is after");
                    Assert.That(_brain.ShadowWide, Is.LessThan(0.3f * _config.Leap.Reach), "First it is only a point");
                }

                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Lands))
                {
                    landed++;
                    Assert.That(falls, Is.InRange(0.25f, 0.36f), "So fast");
                    Assert.That(wide, Is.GreaterThan(0.95f * _config.Leap.Reach), "All of it is there before it lands");
                    Assert.That((_brain.Position - spot).magnitude, Is.LessThan(0.01f));
                }
                else if (_brain.Time > _brain.LeapUp(now) + KeeperMoves.LeapRises && _brain.Time < _brain.LeapDives(now))
                {
                    Assert.That(_brain.ShadowDark, Is.Zero, "None while it hangs up there");
                    Assert.That(_brain.Lift, Is.GreaterThan(20f), "Out of the picture");
                }
                else if (_brain.ShadowDark > 0f)
                {
                    Assert.That(_brain.ShadowWide, Is.GreaterThanOrEqualTo(wide));
                    Assert.That((_brain.ShadowAt - spot).magnitude, Is.LessThan(0.01f), "It stays where it is");
                    wide = _brain.ShadowWide;
                }

                falls += Step;
            });
            Assert.That(landed, Is.EqualTo(leaps));
            Assert.That(dived, Is.EqualTo(leaps));
            Assert.That(_hits.Count(hit => hit.Blow == KeeperBlow.Leap), Is.GreaterThanOrEqualTo(leaps), "Whoever stands there is under it");
        }

        [Test]
        public void TheLeap_WhoeverJumpsAsTheShadowComes_IsOverIt([Values(0.12f, 0.25f)] float later)
        {
            Only(KeeperAct.Leap, KeeperPart.Echo, 1, new Vector2(-3f, -4f), new Vector2(5f, 2f));
            float seen = 0f;
            Until(() => _brain.Act != KeeperAct.Leap, 9f, "over", () =>
            {
                seen = _brain.ShadowDark > 0f ? seen + Step : 0f;
                _high = seen > later ? 0.6f : 0f;
            });
            Assert.That(_hits.Count(hit => hit.Blow == KeeperBlow.Leap), Is.Zero);
        }

        [Test]
        public void TheLeap_ItNeverHangsThereAsLongAsTheLastTime([Values(0, 1)] int fewer)
        {
            Begin(KeeperPart.Echo, fewer, new Vector2(0f, -5f), new Vector2(4f, -6f));
            var hangs = new List<float>();
            for (float t = 0f; t < 240f; t += Step)
            {
                _brain.Wanted = KeeperAct.Leap;
                Tick();
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Dives))
                {
                    int now = _brain.LeapNow;
                    hangs.Add(_brain.LeapDives(now) - _brain.LeapUp(now) - KeeperMoves.LeapRises);
                }
            }

            Assert.That(hangs.Count, Is.GreaterThan(6));
            Assert.That(hangs, Is.All.InRange(_config.LeapHangs.x - 0.01f, _config.LeapHangs.y + 0.01f));
            for (int i = 1; i < hangs.Count; i++)
            {
                Assert.That(Mathf.Abs(hangs[i] - hangs[i - 1]), Is.GreaterThan(0.2f), "Nobody can count it");
            }
        }

        // ---- On its knee ----------------------------------------------------------------------------------------------------

        [Test]
        public void AParryPutsItOnItsKnee_AndThenItWalksWearily_ButAPieceWornAwayDoesNot()
        {
            Only(KeeperAct.Reap, KeeperPart.Echo, 1, new Vector2(0f, -4f), new Vector2(3f, -5f));
            Until(() => _brain.Time > KeeperMoves.ReapFrom + KeeperMoves.ReapTakes, 6f, "the last round");
            _brain.Parried(KeeperBlow.Reap, 0);
            Assert.That(_brain.FallsDown);
            Until(() => _brain.Act == KeeperAct.Stalk, 12f, "up again");
            Assert.That(_brain.IsWeary, "It has to get its breath back");
            Until(() => !_brain.IsWeary, _config.WearyTime + 0.1f, "and then it has", () => Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Stalk)));
            Begin(KeeperPart.Echo, 0, new Vector2(0f, -5f), new Vector2(3f, -5f));
            for (int i = 0; i < 400 && _brain.Act != KeeperAct.Open; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 40f, out _);
            }

            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Worn));
            Assert.That(_brain.FallsDown, Is.False, "Nobody would see why");
        }

        // ---- Echoes of beaten bosses ----------------------------------------------------------------------------------------

        [Test]
        public void HowManyItCalls_GrowsWithWhatItHasLost()
        {
            Assert.That(new[] { 1f, 0.8f, 0.6f, 0.4f, 0.2f, 0.01f }.Select(left => _config.Calls(left, true)), Is.EqualTo(new[] { 1, 1, 2, 2, 3, 3 }));
            Assert.That(new[] { 1f, 0.8f, 0.6f, 0.4f, 0.2f, 0.01f }.Select(left => _config.Calls(left, false)), Is.EqualTo(new[] { 1, 1, 1, 1, 2, 2 }));
            _config.CallsMost = 2;
            Assert.That(_config.Calls(0f, true), Is.EqualTo(2));
        }

        [TestCase(1f, true, 1)]
        [TestCase(0.5f, true, 2)]
        [TestCase(0.2f, true, 3)]
        [TestCase(0.5f, false, 1)]
        [TestCase(0.2f, false, 2)]
        public void ItCallsThem_OneAfterAnother_NeverTheSameTwiceInARow_AndTheyNeverStrikeTogether(float left, bool two, int inARow)
        {
            Begin(KeeperPart.Echo, left > 0.5f ? 0 : 1, two ? new[] { new Vector2(0f, -5f), new Vector2(4f, -6f) } : new[] { new Vector2(0f, -5f) });
            for (int i = 0; i < 5000 && _brain.Share > left; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 2f, out _);
            }

            var kinds = new List<KeeperPastKind>();
            HashSet<int> seen = new HashSet<int>(), there = new HashSet<int>();
            var gaps = new List<float>();
            int most = 0;
            float met = -9f;
            KeeperPast before = null;
            for (float t = 0f; t < 400f; t += Step)
            {
                for (int i = 0; i < _at.Length; i++)
                {
                    _at[i] = new Vector2(7f * Mathf.Sin(t + 2f * i), 7f * Mathf.Cos(t + 2f * i));
                }

                _brain.Wanted = _brain.Pasts.Count == 0 ? KeeperAct.Call : KeeperAct.Bind;
                Tick();
                most = Mathf.Max(most, _brain.Pasts.Count(past => !past.IsSpent));
                foreach (KeeperPast past in _brain.Pasts.Where(past => !past.Broken && past.Time >= past.MeetsAt && there.Add(past.Number)))
                {
                    Assert.That(t - met, Is.GreaterThan(_config.CallApart - 0.15f), $"One after the other: {past.Kind}");
                    met = t;
                }

                foreach (KeeperPast past in _brain.Pasts.Where(past => seen.Add(past.Number)).OrderBy(past => past.Number))
                {
                    kinds.Add(past.Kind);
                    Assert.That(past.Damage, Is.EqualTo(inARow > 2 ? _config.ThreeStrike : 1f), "Three of them are weaker");
                    if (before != null && (past.Number % inARow) != 0)
                    {
                        // As the one before comes to them, or while they still get out of its way.
                        gaps.Add(before.Time - before.MeetsAt);
                        Assert.That(gaps[gaps.Count - 1], Is.InRange(_config.CallNext.x - 0.1f, _config.CallNext.y + 0.1f), $"{past.Kind} after {before.Kind}");
                        Assert.That((past.At - _at[past.TargetId]).magnitude, Is.GreaterThan(4f), "And not on top of them");
                    }

                    if (inARow > 1 && past.Number % inARow == inARow - 1)
                    {
                        Assert.That(past.CanBeParried, "The last one is the one to parry");
                    }

                    before = past;
                    foreach (KeeperPast other in _brain.Pasts.Where(other => other.Number < past.Number))
                    {
                        Assert.That(other.Kind, Is.Not.EqualTo(past.Kind));
                        Assert.That((other.At - past.At).magnitude, Is.GreaterThan(2f), "Each from its own side");
                    }
                }
            }

            Assert.That(kinds.Count, Is.GreaterThan(12));
            Assert.That(most, Is.LessThanOrEqualTo(2), "Never a crowd (D62)");
            Assert.That(gaps.Count == 0, Is.EqualTo(inARow == 1));
            if (gaps.Count > 0)
            {
                Assert.That(gaps.Max() - gaps.Min(), Is.GreaterThan(0.35f), "Nobody can count it");
            }

            Assert.That(kinds.Distinct().Count(), Is.GreaterThanOrEqualTo(6), "All sorts of them");
            for (int i = 1; i < kinds.Count; i++)
            {
                Assert.That(kinds[i], Is.Not.EqualTo(kinds[i - 1]));
            }
        }

        /// <summary>Whoever rolls out of the way of one runs toward the next: it stands there, and heads for where they will be.</summary>
        [Test]
        public void TheNextOne_ComesWhereTheyAreGoing()
        {
            int ahead = 0, all = 0;
            for (int i = 0; i < 24; i++)
            {
                float turn = i / 24f;
                foreach (Vector2 going in new[] { new Vector2(7f, 0f), new Vector2(-7f, 0f), new Vector2(0f, 7f) })
                {
                    var past = new KeeperPast(1, KeeperPastKind.Ram, 0, Vector2.zero, turn, Radius, follows: true, going: going, leads: _config.CallLead);
                    ahead += Vector2.Dot(past.At.normalized, going.normalized) > 0.3f ? 1 : 0;
                    all++;
                    Assert.That(past.MeetsAt, Is.GreaterThan(1f), "They still have time to see it");
                    Vector2 at = Vector2.zero;
                    for (float t = 0f; past.Time < past.BlowAt - 0.5f; t += Step)
                    {
                        at += going * Step;
                        past.Tick(Step, new[] { new BossTarget(0, new Vector3(at.x, 0f, at.y), true) }, (_, __) => { });
                    }

                    Vector2 way = new Vector2(Mathf.Sin(past.Heading * Mathf.Deg2Rad), Mathf.Cos(past.Heading * Mathf.Deg2Rad)), off = at + going * (_config.CallLead + 0.16f) - past.At;
                    Assert.That(Vector2.Angle(way, off), Is.LessThan(12f), "It heads for where they will be");
                }
            }

            Assert.That(ahead / (float)all, Is.GreaterThan(0.8f));
        }

        /// <summary>Each parry breaks one of them, but the opening has to be earned: only the last one takes it down.</summary>
        [Test]
        public void AParryOfOneInARow_BreaksIt_AndOnlyTheLastOpensIt()
        {
            Begin(KeeperPart.Echo, 1, new Vector2(0f, -5f), new Vector2(4f, -6f));
            for (int i = 0; i < 5000 && _brain.Share > 0.2f; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 2f, out _);
            }

            _brain.WantedPast = KeeperPastKind.GuardLord;
            _brain.Wanted = KeeperAct.Call;
            int parried = 0, seen = _hits.Count;
            Until(() => _brain.Act == KeeperAct.Open, 60f, "opened", () =>
            {
                for (; seen < _hits.Count; seen++)
                {
                    if (_hits[seen].Blow != KeeperBlow.Past || _brain.Act == KeeperAct.Open)
                    {
                        continue;
                    }

                    _brain.Parried(KeeperBlow.Past, _hits[seen].Id, _hits[seen].Past);
                    parried++;
                }
            });
            Assert.That(parried, Is.EqualTo(3));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.HalfMirrored));
        }

        // ---- Outside --------------------------------------------------------------------------------------------------------

        [Test]
        public void ItGoesOutside_OnlyInItsSecondHalf_StrikesInMeanwhile_AndComesBackWithALeap()
        {
            Begin(KeeperPart.Echo, 0, new Vector2(0f, -5f), new Vector2(4f, -6f));
            _brain.Wanted = KeeperAct.Away;
            for (float t = 0f; t < 40f; t += Step)
            {
                Tick();
                Assert.That(_brain.Act, Is.Not.EqualTo(KeeperAct.Away));
            }

            Only(KeeperAct.Away, KeeperPart.Echo, 1, new Vector2(0f, -5f), new Vector2(4f, -6f));
            float wanted = 0f, time = 0f;
            Until(() => _brain.Act == KeeperAct.Leap, 25f, "it comes back", () =>
            {
                time += Step;
                wanted += _brain.WantsFoes ? Step : 0f;
                if (_brain.IsOutside && _brain.Time > KeeperMoves.AwayGoes)
                {
                    Assert.That(_brain.CanBeStruck, Is.False);
                    Assert.That(_brain.Position.magnitude, Is.GreaterThan(Radius));
                }
            });
            Assert.That(time, Is.InRange(13f, 18f));
            Assert.That(wanted, Is.GreaterThan(8f));
            int strikes = _events.Count(one => one.Kind == KeeperEventKind.StrikesIn);
            Assert.That(strikes, Is.InRange(2, 4), "Now and then");
            Assert.That(Count(KeeperBlow.StrikeIn, 0) + Count(KeeperBlow.StrikeIn, 1), Is.GreaterThanOrEqualTo(strikes), "Whoever stands is hit");
            Until(() => Said(KeeperEventKind.Lands), 4f, "it lands");
            Assert.That(_brain.Position.magnitude, Is.LessThan(Radius));
            Assert.That(_brain.IsOutside, Is.False);

            Only(KeeperAct.Away, KeeperPart.Echo, 1, new Vector2(0f, -5f), new Vector2(4f, -6f));
            time = 0f;
            Until(() => _brain.Act == KeeperAct.Leap, 25f, "it comes back", () =>
            {
                time += Step;
                if (time > 5f)
                {
                    _brain.FoesAreGone();
                }
            });
            Assert.That(time, Is.LessThan(9f), "Sooner when they have beaten all who came");
        }

        // ---- One alone ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// "As for two" makes him stronger, but gives one alone no second player: every opening that takes two of them must be there for one. This
        /// one does all of it right and is never hurt; what counts is that nothing waits for somebody who isn't there.
        /// What a blow is worth: three light ones do 10 + 12 + 20 = 42 in 1.48 s. By then they have chosen about 14 times, twice more damage
        /// (1.3 times) and twice more speed (1.24 times): 54.6 in 1.37 s, the moments of each hit included, or 24 in the 0.6 s between two blows
        /// here. Three such rounds earn an echo, which does one of them again and counts twice against a boss: two thirds more, 40.
        /// </summary>
        [Test]
        public void OneAlone_CanBeatAllOfHim([Values] DifficultyLevel level)
        {
            Difficulty.Level = level;
            Begin(KeeperPart.Pole, 0, new Vector2(0f, -4f));
            float next = 0f, time = 0f, still = 0f;
            int seen = 0;
            var opened = new HashSet<KeeperOpening>();
            for (; time < 1500f && _brain.Stage != KeeperStage.Over; time += Step)
            {
                next -= Step;
                Vector2 off = _at[0] - _brain.Position;
                KeeperLampFor lamp = _brain.Lamps.FirstOrDefault();
                Vector2 to = lamp != null ? lamp.At : _brain.Position + (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down) * (0.9f + 0.5f * _brain.Size);
                _at[0] = Vector2.ClampMagnitude(Vector2.MoveTowards(_at[0], to, 7f * Step), Radius - 0.5f);
                if (next <= 0f && (to - _at[0]).magnitude < 0.6f)
                {
                    next = 0.6f;
                    if (lamp != null)
                    {
                        _brain.StrikeLamp(lamp.Number, heavy: false);
                    }
                    else if (_brain.IsStuck)
                    {
                        _brain.StrikeLantern(0, 40f, false, out _);
                    }
                    else
                    {
                        _brain.Strike(0, _brain.Position - _at[0], false, 40f, out _);
                    }
                }

                if (_brain.WantsFoes && _brain.Time > 6f)
                {
                    _brain.FoesAreGone();
                }

                Tick();
                still = _brain.Act == KeeperAct.Stalk ? still + Step : 0f;
                Assert.That(still, Is.LessThan(9f), $"He waits for nobody: {_brain.Part}");
                for (; seen < _hits.Count; seen++)
                {
                    _brain.Parried(_hits[seen].Blow, 0, _hits[seen].Past);
                }

                if (_brain.Act == KeeperAct.Open)
                {
                    opened.Add(_brain.Opening);
                }
            }

            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Over), $"After {time:F0} s: {_brain.Part} {_brain.Act}, {_brain.Pieces} pieces left");
            Assert.That(opened, Is.SupersetOf(new[] { KeeperOpening.Lantern, KeeperOpening.Dance }));
            TestContext.WriteLine($"{level}: {time:F0} s");
        }

        [TestCase(KeeperAct.Both, KeeperPart.Hooks)]
        [TestCase(KeeperAct.Bind, KeeperPart.Hooks)]
        [TestCase(KeeperAct.Mirror, KeeperPart.Echo)]
        public void OneAlone_AsForTwo_WhateverTakesTwoCountsWhoIsThere(KeeperAct act, KeeperPart part)
        {
            Difficulty.Level = DifficultyLevel.ForTwo;
            Only(act, part, 0, new Vector2(0f, -4f));
            Assert.That(_brain.Together, Is.True, "He is as strong as against two");
            Assert.That(_brain.Pair, Is.False);
            if (act == KeeperAct.Bind)
            {
                Until(() => _brain.IsTied, 4f, "tied");
                Assert.That(_brain.TiedToEcho, "To their own echo: they can run it round him alone");
                return;
            }

            int seen = 0;
            Until(() => _brain.Act == KeeperAct.Open, 8f, "both parried by one", () =>
            {
                for (; seen < _hits.Count; seen++)
                {
                    _brain.Parried(_hits[seen].Blow, 0);
                }
            });
            Assert.That(seen, Is.EqualTo(2), "Both come to the only one, one after the other");
            Assert.That(_brain.Opening, Is.EqualTo(act == KeeperAct.Both ? KeeperOpening.Both : KeeperOpening.Mirrored));
        }
    }
}
