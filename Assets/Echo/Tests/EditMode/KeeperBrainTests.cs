using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The Lantern Keeper on a round floor as large as the hall's.</summary>
    public class KeeperBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 18f;

        LanternKeeperConfig _config;
        KeeperBrain _brain;
        Vector2[] _at;
        bool[] _alive;
        readonly List<KeeperHit> _hits = new List<KeeperHit>();
        readonly List<KeeperEvent> _events = new List<KeeperEvent>();

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        void Begin(KeeperPart part, params Vector2[] players) => Begin(part, 1, players);

        void Begin(KeeperPart part, int seed, params Vector2[] players)
        {
            _brain = new KeeperBrain(_config, Radius, seed);
            _brain.SkipTo(part);
            Come(players);
        }

        void Come(Vector2[] players)
        {
            _at = players;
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

        void For(float time, Action before = null)
        {
            for (float t = 0f; t < time; t += Step)
            {
                before?.Invoke();
                Tick();
            }
        }

        string Now() => $"{_brain.Stage} {_brain.Part} {_brain.Act} {_brain.Time:F2} s at {_brain.Position}, heading {_brain.Heading:F0}, party {string.Join(" ", _at)}, tied {_brain.IsTied}";
        bool Said(KeeperEventKind kind) => _events.Any(one => one.Kind == kind);
        void Run(int who, Vector2 to, float speed = 7f) => _at[who] = Vector2.MoveTowards(_at[who], to, speed * Step);

        /// <summary>He does only this, against players who stay before him at that distance.</summary>
        void Only(KeeperAct act, KeeperPart part, params Vector2[] players)
        {
            Begin(part, players);
            _brain.Wanted = act;
            Until(() => _brain.Act == act, 25f, act.ToString());
            _hits.Clear();
            _events.Clear();
        }

        /// <summary>From his spot: so far ahead and to his right.</summary>
        Vector2 Off(float ahead, float right = 0f) => _brain.Position + _brain.Forward * ahead + _brain.Right * right;
        KeeperHit Hit(KeeperBlow blow) => _hits.First(hit => hit.Blow == blow);
        int Count(KeeperBlow blow, int who = -1) => _hits.Count(hit => hit.Blow == blow && (who < 0 || hit.Id == who));

        // ---- How he comes ---------------------------------------------------------------------------------------------------

        [Test]
        public void HeHangsUpALamp_Greets_AndTurnsTheLampsViolet_BeforeHeFights()
        {
            _brain = new KeeperBrain(_config, Radius);
            Come(new[] { new Vector2(-1f, -14f), new Vector2(1f, -14f) });
            Tick();
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Away));
            _brain.Begin(again: false);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.HangLamp));
            Until(() => _brain.Act == KeeperAct.Greet, 8f, "he greets them");
            Assert.That(Said(KeeperEventKind.LampHung));
            Assert.That(_brain.LampsTurned, Is.Zero, "It is still warm");
            Assert.That(_brain.Unveiled, Is.False);
            Until(() => _brain.LampsTurned > 0.4f, 8f, "half of the lamps are violet");
            Assert.That(_brain.Unveiled, Is.False, "His own lantern is the last");
            Until(() => _brain.Stage == KeeperStage.Fight, 8f, "he fights");
            Assert.That(_brain.LampsTurned, Is.EqualTo(1f));
            Assert.That(_brain.Unveiled);
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void TheSecondTime_HeWaitsForThem_AndFightsAtOnce()
        {
            _brain = new KeeperBrain(_config, Radius);
            Come(new[] { new Vector2(0f, -10f) });
            _brain.Begin(again: true);
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Fight));
            Assert.That(_brain.Unveiled);
        }

        // ---- Where to hit ---------------------------------------------------------------------------------------------------

        [Test]
        public void Shut_FromAboveNothing_FromTheFrontNothing_FromTheSideThirtyPercent()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, -6f), new Vector2(3f, -6f));
            Tick();
            Vector2 back = _brain.Forward;
            Assert.That(_brain.Strike(0, -back, true, 18f, out float counted), Is.EqualTo(KeeperAnswer.Points));
            Assert.That(counted, Is.Zero);
            Assert.That(_brain.Strike(0, -back, false, 20f, out counted), Is.EqualTo(KeeperAnswer.Rang));
            Assert.That(counted, Is.Zero);
            Assert.That(_brain.Strike(0, back, false, 20f, out counted), Is.EqualTo(KeeperAnswer.Grazed));
            Assert.That(counted, Is.EqualTo(6f).Within(0.01f));
            for (int i = 0; i < 100; i++)
            {
                _brain.Strike(0, back, false, 20f, out _);
            }

            Assert.That(_brain.Pieces, Is.EqualTo(6), "Blows from behind never take a piece by themselves");
            Assert.That(_brain.PieceLeft, Is.EqualTo(_config.SideLeaves).Within(0.001f));
        }

        [Test]
        public void OneOpening_GivesOnePiece_AndWhatIsLeftOfOneStays()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 2.4f), new Vector2(0f, -9f));
            _brain.Parried(KeeperBlow.Lantern, 0);
            Until(() => _brain.IsOpen, 1f, "open");
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 50f, out float counted), Is.EqualTo(KeeperAnswer.Cut));
            Assert.That(counted, Is.EqualTo(70f).Within(0.01f), "1.4 times on the breast");
            Assert.That(_brain.Strike(0, _brain.Forward, true, 10f, out counted), Is.EqualTo(KeeperAnswer.Cut));
            Assert.That(counted, Is.EqualTo(10f).Within(0.01f), "Everything goes through, from above too");
            float left = _brain.PieceLeft;
            Until(() => !_brain.IsOpen, 3f, "shut again");
            Assert.That(_brain.PieceLeft, Is.EqualTo(left), "It stays for the next opening");
            Until(() => _brain.Act == KeeperAct.Swing, 9f, "again");
            _brain.Parried(KeeperBlow.Lantern, 0);
            Until(() => _brain.IsOpen, 1f, "open");
            for (int i = 0; i < 20; i++)
            {
                _brain.Strike(0, -_brain.Forward, false, 60f, out _);
            }

            Assert.That(_brain.Pieces, Is.EqualTo(5));
            Assert.That(_brain.PieceLeft, Is.EqualTo(1f));
            Assert.That(_brain.OpenLeft, Is.LessThanOrEqualTo(_config.AfterPiece + 0.01f), "Then he catches himself");
        }

        [Test]
        public void AfterTwoPieces_ThePoleBreaks_AfterFourHeRises_AfterSixHeKneels()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, 2.4f), new Vector2(3f, 2.4f));
            void TakePiece(KeeperBlow by)
            {
                int before = _brain.Pieces;
                KeeperAct act = by == KeeperBlow.Lantern ? KeeperAct.Swing : by == KeeperBlow.LastCut ? KeeperAct.Dance : KeeperAct.Flail;
                _brain.Wanted = act;
                Until(() => _brain.Act == act, 20f, act.ToString());
                _brain.Parried(by, 0);
                Until(() => _brain.IsOpen, 1f, "open");
                _brain.Strike(0, -_brain.Forward, false, 500f, out _);
                Assert.That(_brain.Pieces, Is.EqualTo(before - 1));
                Until(() => _brain.Act != KeeperAct.Open, 2f, "shut");
            }

            TakePiece(KeeperBlow.Lantern);
            Assert.That(_brain.Part, Is.EqualTo(KeeperPart.Pole));
            TakePiece(KeeperBlow.Lantern);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Break));
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 50f, out _), Is.EqualTo(KeeperAnswer.Past), "No blow counts now");
            TakePiece(KeeperBlow.LastCut);
            TakePiece(KeeperBlow.LastCut);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Rise));
            TakePiece(KeeperBlow.Flail);
            TakePiece(KeeperBlow.Flail);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Kneel));
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Vigil));
        }

        // ---- First part -----------------------------------------------------------------------------------------------------

        [Test]
        public void Swing_ThePoleComesFirst_ThenTheLantern_AndTheLanternCanBeToldApart()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _at[0] = Off(2.2f);
            float pole = 0f, lantern = 0f;
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () =>
            {
                _at[0] = Off(2.2f);
                pole = pole == 0f && Count(KeeperBlow.Pole) > 0 ? _brain.Time : pole;
                lantern = lantern == 0f && Count(KeeperBlow.Lantern) > 0 ? _brain.Time : lantern;
            });
            Assert.That(pole, Is.InRange(0.7f, 1f));
            Assert.That(lantern - pole, Is.GreaterThan(0.09f), "The lantern hangs on a chain");
            Assert.That(_brain.Arcs.Count, Is.EqualTo(1), "Its light stays in the air");
            Assert.That(_brain.Arcs[0].Points.All(at => at.y > 0.7f && at.y < 1.7f), "At the height of a chest");
        }

        [Test]
        public void Swing_WithinAMetreNeitherHits_AndOnlyTheLanternReachesThreeMetres()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () => _at[0] = Off(1f));
            Assert.That(_hits, Is.Empty);
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () => _at[0] = Off(3.1f));
            Assert.That(Count(KeeperBlow.Pole), Is.Zero);
            Assert.That(Count(KeeperBlow.Lantern), Is.EqualTo(1));
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () => _at[0] = Off(4f));
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void Swing_GoesBackAtOnce_IfSomebodyIsStillThere()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _brain.Wanted = null;
            Until(() => _brain.Act == KeeperAct.SwingBack, 2f, "back");
            Assert.That(_brain.Times(KeeperAct.SwingBack), Is.EqualTo(1));
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _brain.Wanted = null;
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () => _at[0] = Off(6f));
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Stalk));
        }

        [Test]
        public void ParryingTheLantern_OpensHim_ThePoleDoesNot()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _brain.Parried(KeeperBlow.Pole, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Swing));
            _brain.Parried(KeeperBlow.Lantern, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
            float open = 0f;
            Until(() => _brain.Act != KeeperAct.Open, 4f, "shut", () => open += _brain.IsOpen ? Step : 0f);
            Assert.That(open, Is.EqualTo(_config.OpenLantern).Within(0.05f));
        }

        [Test]
        public void Drop_IsNarrow_AndLeavesAnArcThatStandsUpright()
        {
            Only(KeeperAct.Drop, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Drop, 3f, "over", () => _at[0] = Off(2.4f));
            Assert.That(Count(KeeperBlow.Drop), Is.EqualTo(1));
            Assert.That(_brain.Arcs[0].Upright);
            Assert.That(_brain.Arcs[0].Points.Max(at => at.y), Is.GreaterThan(2.4f));
            Only(KeeperAct.Drop, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Drop, 3f, "over", () => _at[0] = Off(2.4f, _brain.Time > 0.9f ? 1.2f : 0f));
            Assert.That(_hits, Is.Empty, "A step aside is enough");
        }

        [Test]
        public void FourArcs_AndHeShutsTheLantern_AndTheyCutInTheirOrder()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act == KeeperAct.Shut, 25f, "he shuts it");
            int[] order = _brain.Arcs.Select(arc => arc.Number).ToArray();
            Assert.That(order.Length, Is.EqualTo(_config.ArcsForShut));
            Vector2[] middles = _brain.Arcs.Select(arc => new Vector2(arc.Points[arc.Points.Length / 2].x, arc.Points[arc.Points.Length / 2].z)).ToArray();
            _hits.Clear();
            _events.Clear();
            _at[0] = middles[3];
            var times = new List<float>();
            Until(() => _brain.Act != KeeperAct.Shut, 4f, "over", () =>
            {
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.ArcCut))
                {
                    times.Add(_brain.Time);
                }

                foreach (KeeperArc arc in _brain.Arcs)
                {
                    int place = Array.IndexOf(order, arc.Number);
                    if (_brain.Time > KeeperMoves.ShutAt + place * _config.ArcEvery - 0.05f)
                    {
                        Assert.That(arc.Flare, Is.GreaterThan(0.8f), "Each one flares before it cuts");
                    }
                }
            });
            Assert.That(_events.Where(one => one.Kind == KeeperEventKind.ArcCut).Select(one => one.Index), Is.EqualTo(order));
            Assert.That(times[0], Is.EqualTo(KeeperMoves.ShutAt).Within(0.04f));
            Assert.That(times[3] - times[0], Is.EqualTo(3f * _config.ArcEvery).Within(0.04f));
            Assert.That(Count(KeeperBlow.Arc, 0), Is.GreaterThanOrEqualTo(1));
            Assert.That(Count(KeeperBlow.Arc, 1), Is.Zero, "Nobody is hurt who doesn't stand on one");
            Assert.That(_brain.Arcs, Is.Empty);
        }

        [Test]
        public void HeShutsIt_NineSecondsAfterTheFirst_EvenWithFewer()
        {
            Only(KeeperAct.Drop, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Arcs.Count == 1, 3f, "an arc");
            _brain.Wanted = KeeperAct.Shut;
            float waited = 0f;
            Until(() => _brain.Act == KeeperAct.Shut, 15f, "he shuts it", () => waited += Step);
            Assert.That(waited, Is.InRange(_config.ArcsTime - 0.1f, _config.ArcsTime + 1.5f));
        }

        [TestCase(true, 3)]
        [TestCase(false, 2)]
        public void ThreeArcsCutLoose_AloneTwo_AndTheLanternBursts(bool together, int needed)
        {
            Begin(KeeperPart.Pole, together ? new[] { new Vector2(0f, 3f), new Vector2(0f, -12f) } : new[] { new Vector2(0f, 3f) });
            int cut = 0;
            Until(() => _brain.Act == KeeperAct.Open, 60f, "it bursts", () =>
            {
                if (_brain.Arcs.Count > 0)
                {
                    int who = together ? 1 : 0;
                    Assert.That(_brain.CutLoose(_brain.Arcs[0].Number, who));
                    cut++;
                }
            });
            Assert.That(cut, Is.EqualTo(needed));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Burst));
        }

        [Test]
        public void HeTurnsToWhoeverCutLast()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(6f, 3f));
            Until(() => _brain.Arcs.Count == 1 && _brain.Act != KeeperAct.Stalk, 9f, "an arc");
            _brain.CutLoose(_brain.Arcs[0].Number, 1);
            Until(() => _brain.Act == KeeperAct.Stalk && _brain.Time < 0.1f, 5f, "the next thing");
            Assert.That(_brain.TargetId, Is.EqualTo(1));
        }

        // ---- Second part ----------------------------------------------------------------------------------------------------

        [Test]
        public void OneForEach_BothParry_AndHeHangsBetweenTheChains()
        {
            Only(KeeperAct.Both, KeeperPart.Hooks, new Vector2(-3f, 2f), new Vector2(3f, 2f));
            Until(() => Count(KeeperBlow.Hook) == 2, 2f, "both land");
            Assert.That(_hits.Select(hit => hit.Id).Distinct().Count(), Is.EqualTo(2));
            Assert.That(_brain.Time, Is.EqualTo(KeeperMoves.BothLands).Within(0.03f), "At the same moment");
            _brain.Parried(KeeperBlow.Hook, 0);
            _brain.Parried(KeeperBlow.Hook, 1);
            Until(() => _brain.Act == KeeperAct.Open, 0.5f, "open");
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Both));
            Assert.That(_brain.OpenLeft, Is.GreaterThan(_config.OpenBoth - 0.1f));
        }

        [Test]
        public void OneForEach_OnlyOneParries_AndHeIsOpenForASecond()
        {
            Only(KeeperAct.Both, KeeperPart.Hooks, new Vector2(-3f, 2f), new Vector2(3f, 2f));
            Until(() => Count(KeeperBlow.Hook) == 2, 2f, "both land");
            _brain.Parried(KeeperBlow.Hook, 1);
            Until(() => _brain.Act == KeeperAct.Open, 0.5f, "open");
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.One));
        }

        [Test]
        public void OneForEach_Alone_BothComeToYou_HalfASecondApart()
        {
            Only(KeeperAct.Both, KeeperPart.Hooks, new Vector2(0f, 1f));
            var times = new List<float>();
            Until(() => _brain.Act != KeeperAct.Both, 4f, "over", () =>
            {
                if (_hits.Count > times.Count)
                {
                    times.Add(_brain.Time);
                    _brain.Parried(KeeperBlow.Hook, 0);
                }
            });
            Assert.That(times.Count, Is.EqualTo(2));
            Assert.That(times[1] - times[0], Is.EqualTo(_config.BothApart).Within(0.03f));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Both));
        }

        [Test]
        public void Dance_TwoCuts_AWait_AndTheThird_WhichOpensHimWhenParried()
        {
            Only(KeeperAct.Dance, KeeperPart.Hooks, new Vector2(0f, 2f), new Vector2(0f, -14f));
            var times = new List<float>();
            Until(() => Count(KeeperBlow.LastCut) > 0, 3f, "the third", () =>
            {
                _at[0] = Off(1.5f);
                if (_hits.Count > times.Count)
                {
                    times.Add(_brain.Time);
                }
            });
            times.Add(_brain.Time);
            Assert.That(times.Count, Is.EqualTo(3));
            Assert.That(times[2] - times[1], Is.GreaterThan(1.7f * (times[1] - times[0])), "A moment too long");
            _brain.Parried(KeeperBlow.Cut, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Dance));
            _brain.Parried(KeeperBlow.LastCut, 0);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Dance));
        }

        [Test]
        public void Snatch_CatchesWhoeverStandsBesideHim_AndNobodyInTheAir()
        {
            Only(KeeperAct.Snatch, KeeperPart.Hooks, new Vector2(0f, 2f), new Vector2(0f, -14f));
            Until(() => _brain.Act != KeeperAct.Snatch, 3f, "over", () => _at[0] = Off(-1.8f));
            Assert.That(Count(KeeperBlow.Snatch), Is.EqualTo(1), "Behind him too");
            Only(KeeperAct.Snatch, KeeperPart.Hooks, new Vector2(0f, 2f), new Vector2(0f, -14f));
            for (float t = 0f; t < 1.2f; t += Step)
            {
                _hits.AddRange(_brain.Tick(Step, new[] { new BossTarget(0, new Vector3(_at[0].x, 0.5f, _at[0].y), true), new BossTarget(1, new Vector3(0f, 0f, -14f), true) }));
            }

            Assert.That(_hits, Is.Empty);
        }

        void TieThem(params Vector2[] players)
        {
            Only(KeeperAct.Bind, KeeperPart.Hooks, players);
            Until(() => _brain.IsTied, 2f, "tied");
        }

        [Test]
        public void Tied_TheChainTightens_AndStopsWhoeverPullsAway_NotWhoeverStands()
        {
            TieThem(new Vector2(-2f, -8f), new Vector2(2f, -8f));
            Assert.That(_hits, Is.Empty, "It hurts nobody");
            _brain.Wanted = KeeperAct.Bind;
            Vector2 stands = _at[0];
            float last = _at[1].x, slowest = 7f, farthest = 0f;
            bool slowed = false;
            For(2.5f, () =>
            {
                Run(1, new Vector2(16f, -8f));
                float speed = (_at[1].x - last) / Step;
                last = _at[1].x;
                float far = (_at[1] - _at[0]).magnitude;
                farthest = Mathf.Max(farthest, far);
                slowed |= far > 5f && far < 5.8f && _brain.TieTight > _config.TieTightens;
                slowest = Mathf.Min(slowest, speed);
            });
            Assert.That(slowed, "It tightens first");
            Assert.That(farthest, Is.LessThan(_config.TieLength + 0.35f));
            Assert.That((_at[0] - stands).magnitude, Is.LessThan(0.15f), "Nobody is dragged along");
        }

        [Test]
        public void Tied_FarApart_TheChainDrawsInSlowly_AndNeverOffTheFloor()
        {
            TieThem(new Vector2(-9f, -8f), new Vector2(9f, -8f));
            Assert.That(_brain.TieLength, Is.GreaterThan(17f));
            float fastest = 0f;
            Vector2 before = _at[0];
            For(4f, () =>
            {
                fastest = Mathf.Max(fastest, (_at[0] - before).magnitude / Step);
                before = _at[0];
            });
            Assert.That(fastest, Is.LessThan(3f), "No jerk");
            Assert.That((_at[0] - _at[1]).magnitude, Is.LessThan(9f));
            Assert.That(_at.All(at => at.magnitude < Radius));
        }

        [Test]
        public void Tied_BothRunPastHimWhileHeIsBusy_AndHeFalls()
        {
            TieThem(new Vector2(-2.2f, -4f), new Vector2(2.2f, -4f));
            _brain.Wanted = KeeperAct.Snatch;
            Until(() => _brain.Act == KeeperAct.Snatch && _brain.Time > 0.75f, 9f, "he is busy", () =>
            {
                _at[0] = Off(1f, 1.7f);
                _at[1] = Off(1f, -1.7f);
            });
            Until(() => _brain.Act == KeeperAct.Open, 1f, "he falls", () =>
            {
                Run(0, Off(-6f, 1.9f));
                Run(1, Off(-6f, -1.9f));
            });
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Trip));
            Assert.That(_brain.IsTied, Is.False);
        }

        [Test]
        public void Tied_OnlyOneComes_AndHeStepsOverIt()
        {
            TieThem(new Vector2(-2.2f, -4f), new Vector2(2.2f, -4f));
            _brain.Wanted = KeeperAct.Bind;
            Until(() => _brain.Act == KeeperAct.Stalk && _brain.Time > 0.5f, 9f, "he is free");
            _at[0] = Off(0.8f, 2f);
            _at[1] = Off(0.6f, -2f);
            Until(() => _brain.Act == KeeperAct.Hop, 2f, "he steps over it", () => Run(0, Off(-6f, 2f)));
            Assert.That(_brain.Times(KeeperOpening.Trip), Is.Zero);
        }

        [Test]
        public void Tied_ForNineSeconds()
        {
            TieThem(new Vector2(-2f, -14f), new Vector2(2f, -14f));
            float time = 0f;
            Until(() => !_brain.IsTied, 12f, "free", () => time += Step);
            Assert.That(time, Is.EqualTo(_config.TieTime).Within(0.1f));
        }

        [Test]
        public void Alone_HeTiesYouToYourEcho_AndRunningRoundHimBringsItAcross()
        {
            TieThem(new Vector2(0f, -8f));
            Assert.That(_brain.TiedToEcho);
            _brain.Wanted = KeeperAct.Dance;
            float angle = 0f;
            Until(() => _brain.Act == KeeperAct.Open, 9f, "he falls", () =>
            {
                angle += 7f / 2.4f * Step;
                Run(0, _brain.Position + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 2.4f);
            });
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Trip));
        }

        // ---- Third part -----------------------------------------------------------------------------------------------------

        [Test]
        public void Lighthouse_AtTheRimItCatchesARunner_AndWithinEightMetresTheyKeepUp()
        {
            Assert.That(_config.BeamTurn * Mathf.Deg2Rad * 18f, Is.InRange(13f, 15f), "At the rim twice as fast as a player");
            Assert.That(_config.BeamTurn * Mathf.Deg2Rad * 8f, Is.LessThan(7f));
            foreach (float far in new[] { 17f, 5f })
            {
                Only(KeeperAct.BeamStart, KeeperPart.Crown, new Vector2(0f, -far), new Vector2(0f, far));
                Until(() => _brain.Act == KeeperAct.BeamEnd, 12f, "over", () =>
                {
                    // They run round with it, midway between the two beams.
                    for (int i = 0; i < 2; i++)
                    {
                        float now = Mathf.Atan2(_at[i].x, _at[i].y) * Mathf.Rad2Deg;
                        float wanted = _brain.BeamHeading + (Mathf.Abs(Mathf.DeltaAngle(now, _brain.BeamHeading + 90f)) < 90f ? 90f : -90f);
                        float turn = Mathf.Clamp(Mathf.DeltaAngle(now, wanted), -7f / far * Mathf.Rad2Deg * Step, 7f / far * Mathf.Rad2Deg * Step);
                        now += turn;
                        _at[i] = new Vector2(Mathf.Sin(now * Mathf.Deg2Rad), Mathf.Cos(now * Mathf.Deg2Rad)) * far;
                    }
                });
                Assert.That(Count(KeeperBlow.Beam) > 0, Is.EqualTo(far > 8f), $"At {far} m: {_hits.Count} hits");
            }
        }

        [Test]
        public void Lighthouse_HisBodyTurnsBeforeTheLightDoes()
        {
            Only(KeeperAct.BeamStart, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(0f, 4f));
            Until(() => _brain.Act == KeeperAct.Beam && _brain.Time > 1f, 4f, "it shines");
            float way = Mathf.Sign(_brain.BeamSpeed), warned = 0f;
            Until(() => Said(KeeperEventKind.BeamTurned), 9f, "it turns", () => warned = Mathf.DeltaAngle(_brain.BeamHeading, _brain.Heading) * -way > 15f ? warned + Step : 0f);
            Assert.That(warned, Is.GreaterThan(0.3f));
        }

        [Test]
        public void Lighthouse_BothFromTheTwoDarkSides_PutItOut_OneOrTheSameSideDoesNot()
        {
            Only(KeeperAct.BeamStart, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(0f, 4f));
            Until(() => _brain.Act == KeeperAct.Beam && _brain.Time > 0.5f, 4f, "it shines");
            Vector2 side = Side(90f);
            Assert.That(_brain.Strike(0, -side, false, 10f, out float counted), Is.EqualTo(KeeperAnswer.Touched));
            Assert.That(counted, Is.Zero);
            _brain.Strike(1, -Side(80f), false, 10f, out _);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Beam), "The same side");
            For(_config.BeamWithin + 0.1f);
            _brain.Strike(1, -Side(-90f), false, 10f, out _);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Beam), "Too late");
            _brain.Strike(0, -Side(90f), false, 10f, out _);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Beam));
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));

            Vector2 Side(float off) => new Vector2(Mathf.Sin((_brain.BeamHeading + off) * Mathf.Deg2Rad), Mathf.Cos((_brain.BeamHeading + off) * Mathf.Deg2Rad));
        }

        [Test]
        public void Lighthouse_Alone_OneBeam_OneBlowFromBehind()
        {
            Only(KeeperAct.BeamStart, KeeperPart.Crown, new Vector2(0f, -4f));
            Until(() => _brain.Act == KeeperAct.Beam && _brain.Time > 0.5f, 4f, "it shines");
            Assert.That(_brain.BeamCount, Is.EqualTo(1));
            Vector2 beam = new Vector2(Mathf.Sin(_brain.BeamHeading * Mathf.Deg2Rad), Mathf.Cos(_brain.BeamHeading * Mathf.Deg2Rad));
            Assert.That(_brain.Strike(0, -beam, false, 10f, out _), Is.EqualTo(KeeperAnswer.Rang));
            _brain.Strike(0, beam, false, 10f, out _);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Beam));
        }

        [Test]
        public void LampForYou_HangsTwelveMetresAway_OnlyThePartnerPutsItOut_WithTwoBlowsOrOneHeavy()
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(3f, 6f));
            Until(() => _brain.Lamps.Count > 0, 2f, "a lamp");
            Assert.That(_brain.Lamps.Count, Is.EqualTo(1), "The first time only one");
            KeeperLampFor lamp = _brain.Lamps[0];
            int owner = lamp.Owner, partner = 1 - owner;
            Assert.That((lamp.At - _at[owner]).magnitude, Is.InRange(10f, 12.1f));
            For(2f);
            Assert.That(_brain.LightOf(owner), Is.LessThan(0.8f), "Their own light grows weaker");
            Assert.That(_brain.LightOf(partner), Is.EqualTo(1f));
            Assert.That(_brain.StrikeLamp(lamp.Number, owner, true), Is.False);
            Assert.That(_brain.StrikeLamp(lamp.Number, partner, false));
            Assert.That(_brain.Lamps.Count, Is.EqualTo(1));
            _brain.StrikeLamp(lamp.Number, partner, false);
            Assert.That(_brain.Lamps, Is.Empty);
            Until(() => _brain.Lamps.Count == 2, 60f, "the second time both");
            Assert.That((_brain.Lamps[0].At - _brain.Lamps[1].At).magnitude, Is.GreaterThan(8f), "On two sides");
            Assert.That(_brain.StrikeLamp(_brain.Lamps[0].Number, 1 - _brain.Lamps[0].Owner, true));
            Assert.That(_brain.Lamps.Count, Is.EqualTo(1), "One heavy blow is enough");
        }

        [Test]
        public void LampForYou_BurntDown_TakesWhoeverItBurnsFor()
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(3f, 6f));
            Until(() => _brain.Lamps.Count > 0, 2f, "a lamp");
            int owner = _brain.Lamps[0].Owner;
            _brain.Wanted = KeeperAct.Guide;
            float time = 0f;
            Until(() => Count(KeeperBlow.Lamp) > 0, 10f, "it burns down", () => time += Step);
            Assert.That(time, Is.EqualTo(_config.LampTime).Within(0.1f));
            Assert.That(Hit(KeeperBlow.Lamp).Id, Is.EqualTo(owner));
        }

        [Test]
        public void HoldsYouBoth_PullsYouIn_CostsWhoeverRunsAgainstIt_AndClosesHisHands()
        {
            Only(KeeperAct.Grasp, KeeperPart.Crown, new Vector2(-6f, -4f), new Vector2(6f, -4f));
            float before = (_at[0] - _brain.Position).magnitude;
            Until(() => _brain.Act != KeeperAct.Grasp, 5f, "over", () => Run(1, _brain.Time > 0.8f ? _at[1] + (_at[1] - _brain.Position) : _brain.Position + (_at[1] - _brain.Position).normalized * 5f, _brain.Time > 0.8f ? 7f : 99f));
            Assert.That((_at[0] - _brain.Position).magnitude, Is.LessThan(before - 4f));
            Assert.That(Count(KeeperBlow.Hands, 0), Is.EqualTo(1));
            Assert.That(Count(KeeperBlow.Hands, 1), Is.Zero);
            Assert.That(Count(KeeperBlow.Pull, 0), Is.Zero);
            Assert.That(Count(KeeperBlow.Pull, 1), Is.InRange(3, 4), "Every half second");
        }

        [Test]
        public void HoldsYouBoth_BothStrikeAtOnce_AndHeLetsGo()
        {
            Only(KeeperAct.Grasp, KeeperPart.Crown, new Vector2(-3f, -4f), new Vector2(3f, -4f));
            Until(() => _brain.Time > 2f, 3f, "they come in");
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 10f, out _), Is.EqualTo(KeeperAnswer.Touched));
            For(_config.GraspWithin + 0.1f);
            _brain.Strike(1, -_brain.Forward, false, 10f, out _);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Grasp), "Too far apart");
            For(0.2f);
            _brain.Strike(0, -_brain.Forward, false, 10f, out _);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Grasp));
        }

        [Test]
        public void HoldsYou_Alone_OneBlowJustBeforeHisHandsClose()
        {
            Only(KeeperAct.Grasp, KeeperPart.Crown, new Vector2(-3f, -4f));
            Until(() => _brain.Time > 2f, 3f, "they come in");
            _brain.Strike(0, -_brain.Forward, false, 10f, out _);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Grasp), "Too early");
            Until(() => _brain.Time > KeeperMoves.HandsClose - 0.4f, 3f, "just before");
            _brain.Strike(0, -_brain.Forward, false, 10f, out _);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Grasp));
        }

        [Test]
        public void Flail_FourStrokes_ComesAfterYou_AndAnyParryOpensHim()
        {
            Only(KeeperAct.Flail, KeeperPart.Crown, new Vector2(0f, -5f), new Vector2(3f, 17f));
            Vector2 from = _brain.Position;
            Until(() => _brain.Act != KeeperAct.Flail, 4f, "over", () => Run(0, _at[0] + (_at[0] - _brain.Position), 2.5f));
            Assert.That((_brain.Position - from).magnitude, Is.GreaterThan(4f));
            Assert.That(Count(KeeperBlow.Flail, 0), Is.InRange(1, 4));
            Until(() => _brain.Act == KeeperAct.Flail && _brain.Time > 0.9f, 20f, "again");
            _brain.Parried(KeeperBlow.Flail, 0);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Flail));
        }

        [Test]
        public void WhileOneIsDown_NoLampAndNoHands_HeLightsTheWay()
        {
            Begin(KeeperPart.Crown, new Vector2(0f, -12f), new Vector2(3f, -12f));
            Tick();
            _alive[1] = false;
            int guides = 0;
            For(40f, () =>
            {
                Assert.That(_brain.Act, Is.Not.EqualTo(KeeperAct.LightLamp).And.Not.EqualTo(KeeperAct.Grasp).And.Not.EqualTo(KeeperAct.BeamStart));
                guides = Mathf.Max(guides, _brain.Times(KeeperAct.Guide));
            });
            Assert.That(guides, Is.GreaterThanOrEqualTo(2));
            Assert.That(_brain.Times(KeeperAct.Flail), Is.GreaterThanOrEqualTo(1), "He isn't harmless");
        }

        [Test]
        public void TheOutline_GrowsClearer_FasterLight_AndPalesWhenHeIsOpened()
        {
            Begin(KeeperPart.Crown, new Vector2(0f, -15f), new Vector2(15f, 0f));
            float slow = _brain.BeamTurns;
            For(_config.OutlineTime + 1f);
            Assert.That(_brain.ClearSteps, Is.EqualTo(1));
            Assert.That(_brain.BeamTurns, Is.GreaterThan(slow * 1.1f));
            Until(() => _brain.Act == KeeperAct.Flail, 60f, "he swings");
            float clear = _brain.Clearness;
            _brain.Parried(KeeperBlow.Flail, 0);
            For(1f);
            Assert.That(_brain.ClearSteps, Is.Zero);
            Assert.That(_brain.Clearness, Is.LessThan(clear));
        }

        // ---- The end --------------------------------------------------------------------------------------------------------

        void Kneel(params Vector2[] players)
        {
            Begin(KeeperPart.Crown, players);
            _brain.SkipTo(KeeperPart.Crown, fewer: 1);
            _brain.Wanted = KeeperAct.Flail;
            Until(() => _brain.Act == KeeperAct.Flail, 20f, "he swings");
            _brain.Parried(KeeperBlow.Flail, 0);
            Until(() => _brain.IsOpen, 1f, "open");
            _brain.Strike(0, -_brain.Forward, false, 900f, out _);
            Until(() => _brain.Act == KeeperAct.KneelHold, 6f, "he kneels");
            _hits.Clear();
            _events.Clear();
        }

        [Test]
        public void OnHisKnees_NoBlowDoesAnything_AndOnlyBothBesideHimEaseHim()
        {
            Kneel(new Vector2(0f, -5f), new Vector2(3f, -5f));
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 50f, out _), Is.EqualTo(KeeperAnswer.Past));
            _at[0] = Off(0.2f, 1.5f);
            For(4f);
            Assert.That(_brain.Vigil, Is.Zero, "One is not enough");
            _at[1] = Off(0.6f, 1.4f);
            For(3f);
            Assert.That(_brain.Vigil, Is.Zero, "One on each side");
            _at[1] = Off(0.2f, -1.5f);
            float time = 0f;
            Until(() => _brain.Stage == KeeperStage.LettingGo, 4f, "eased", () => time += Step);
            Assert.That(time, Is.EqualTo(_config.VigilTime).Within(0.1f));
            Until(() => Said(KeeperEventKind.CrownDown), 9f, "the crown lies on the floor");
            Vector2 crown = _events.First(one => one.Kind == KeeperEventKind.CrownDown).At;
            Assert.That((crown - _at[0]).magnitude, Is.LessThan(2.4f));
            Assert.That((crown - _at[1]).magnitude, Is.LessThan(2.4f));
            Until(() => _brain.Stage == KeeperStage.Over && _brain.LampsTurned == 0f, 9f, "the lamps burn warm");
            Assert.That(_hits, Is.Empty, "Nothing more comes from him");
        }

        [Test]
        public void Alone_YouStandBesideHimAlone()
        {
            Kneel(new Vector2(0f, -5f));
            _at[0] = Off(0f, 1.6f);
            Until(() => _brain.Stage == KeeperStage.LettingGo, 4f, "eased");
        }

        // ---- What must never happen -----------------------------------------------------------------------------------------

        /// <summary>D48: whoever only jumps on his head never takes a piece while he is shut.</summary>
        [Test]
        public void JumpingHeavies_TakeNothing_WhileHeIsShut([Values] KeeperPart part)
        {
            Begin(part, new Vector2(0f, 1f), new Vector2(1f, 1f));
            float left = _brain.Share;
            For(60f, () =>
            {
                _at[0] = Off(0.9f);
                _at[1] = Off(-0.9f);
                if (!_brain.IsOpen)
                {
                    _brain.Strike(0, -_brain.Forward, true, 30f, out _);
                    _brain.Strike(1, _brain.Forward, true, 30f, out _);
                }
            });
            Assert.That(_brain.Share, Is.EqualTo(left));
        }

        /// <summary>Nobody can stand anywhere on the floor for twenty seconds and be left alone, wherever the other one stands.</summary>
        [Test]
        public void NobodyStandsAnywhereForTwentySeconds([Values] KeeperPart part, [Values(1, 2)] int players)
        {
            for (int ring = 0; ring < 4; ring++)
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector2 At(float turn, float far) => new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far;
                    Vector2 stands = At(i * Mathf.PI / 3f + ring * 0.3f, ring * 5.8f), other = At(i * Mathf.PI / 3f + 2.4f, 12f);
                    Begin(part, 1 + ring * 6 + i, players == 2 ? new[] { stands, other } : new[] { stands });
                    float quiet = 0f, longest = 0f;
                    string said = "";
                    var trace = new List<KeeperAct>();
                    int seen = 0;
                    For(70f, () =>
                    {
                        // They only ever stand, and go back when something has moved them.
                        for (int who = 0; who < players; who++)
                        {
                            if (_brain.PullOn(who) == Vector2.zero)
                            {
                                Run(who, who == 0 ? stands : other);
                            }
                        }

                        if (trace.Count == 0 || trace[trace.Count - 1] != _brain.Act)
                        {
                            trace.Add(_brain.Act);
                        }

                        quiet += Step;
                        for (; seen < _hits.Count; seen++)
                        {
                            if (_hits[seen].Id == 0)
                            {
                                quiet = 0f;
                                trace.Clear();
                            }
                        }

                        if (quiet > longest)
                        {
                            longest = quiet;
                            said = string.Join(" ", trace);
                        }
                    });
                    Assert.That(longest, Is.LessThan(20f), $"At {stands} with {players}: {said}");
                }
            }
        }

        [Test]
        public void HeNeverLeavesTheFloor_NorStandsAround([Values] KeeperPart part)
        {
            Begin(part, new Vector2(0f, -16f), new Vector2(16f, 0f));
            float still = 0f;
            For(90f, () =>
            {
                Assert.That(_brain.Position.magnitude, Is.LessThan(Radius));
                still = _brain.Act == KeeperAct.Stalk && _brain.Velocity.magnitude < 0.2f ? still + Step : 0f;
                Assert.That(still, Is.LessThan(1f), Now());
            });
        }
    }
}
