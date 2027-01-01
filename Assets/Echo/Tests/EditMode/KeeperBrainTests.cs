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
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<LanternKeeperConfig>();

            // Distances here are those of a man of his size; HeGrows_... looks at what growing changes.
            _config.SizeHooks = _config.SizeCrown = 1f;
        }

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

        /// <summary>The one blow of each attack whose parry opens him: the lantern as it comes back, the last cut, the last stroke, the last round.</summary>
        void ParryTheGreatOne(KeeperBlow blow, Action meanwhile = null)
        {
            if (blow == KeeperBlow.Lantern && _brain.Act == KeeperAct.Swing)
            {
                _brain.Parried(blow, 0);
                Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Swing), "The first one is only stopped");
                Until(() => _brain.Act == KeeperAct.SwingBack, 3f, "it comes back", meanwhile);
            }

            float at = blow == KeeperBlow.Flail ? KeeperMoves.Flail[KeeperMoves.Flail.Length - 1] : blow == KeeperBlow.Reap ? KeeperMoves.ReapFrom + KeeperMoves.ReapTakes * (KeeperMoves.ReapRounds - 1) : 0f;
            Until(() => _brain.Time > at, 5f, "the great one", meanwhile);
            _brain.Parried(blow, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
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
        public void EveryBlowCounts_TheSameFromEverySide_InEveryPart([Values] KeeperPart part)
        {
            Begin(part, new Vector2(0f, -6f), new Vector2(3f, -6f));
            Tick();
            foreach (Vector2 way in new[] { _brain.Forward, -_brain.Forward, _brain.Right, -_brain.Right })
            {
                float before = _brain.Share;
                Assert.That(_brain.Strike(0, way, false, 20f, out float counted), Is.EqualTo(KeeperAnswer.Grazed));
                Assert.That(counted, Is.EqualTo(20f * _config.ShutShare).Within(0.01f));
                Assert.That(_brain.Share, Is.LessThan(before));
            }

            Assert.That(_brain.Strike(0, _brain.Forward, true, 20f, out float above), Is.EqualTo(KeeperAnswer.Points));
            Assert.That(above, Is.EqualTo(20f * _config.ShutShare).Within(0.01f), "Into the points too, though it hurts");
            Assert.That(_config.OpenShare, Is.GreaterThan(3f * _config.ShutShare), "But the right way does much more");
        }

        [Test]
        public void OrdinaryBlows_WearAPieceAway_AndThenHeReelsAndGoesOnToTheNextPart()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, -6f), new Vector2(3f, -6f));
            _brain.Wanted = KeeperAct.Bind; // he can't do that here: he only walks
            for (int piece = KeeperBrain.AllPieces - 1; piece >= KeeperBrain.AllPieces - 2; piece--)
            {
                for (int i = 0; _brain.Pieces > piece; i++)
                {
                    Assert.That(i, Is.LessThan(200));
                    _brain.Strike(0, _brain.Forward, false, 20f, out _);
                }

                Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Worn));
                Until(() => _brain.Act != KeeperAct.Open, 1.5f, "he catches himself");
            }

            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Break));
            Assert.That(_brain.Strike(0, _brain.Forward, false, 20f, out float counted), Is.EqualTo(KeeperAnswer.Grazed), "Even now");
            Assert.That(counted, Is.GreaterThan(0f));
        }

        [TestCase(KeeperPart.Pole, KeeperAct.Ward)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Snatch)]
        [TestCase(KeeperPart.Crown, KeeperAct.Flail)]
        [TestCase(KeeperPart.Echo, KeeperAct.Stomp)]
        public void WhoeverOnlyKeepsStriking_GetsAnAnswer(KeeperPart part, KeeperAct answer)
        {
            Begin(part, new Vector2(0f, 1f), new Vector2(0f, -14f));
            for (int i = 0; i < _config.Patience; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 1f, out _);
            }

            Until(() => _brain.Act == answer, 0.1f, "at once", () => _at[0] = Off(-0.9f));
            Until(() => _hits.Any(hit => hit.Id == 0), 2.4f, "behind him too", () => _at[0] = Off(part == KeeperPart.Crown ? 0.9f : -0.9f));
        }

        [Test]
        public void OneOpening_GivesOnePiece_AndWhatIsLeftOfOneStays()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 2.4f), new Vector2(0f, -9f));
            ParryTheGreatOne(KeeperBlow.Lantern);
            Until(() => _brain.IsOpen, 1f, "open");
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 50f, out float counted), Is.EqualTo(KeeperAnswer.Cut));
            Assert.That(counted, Is.EqualTo(50f * _config.OpenShare).Within(0.01f), "More than all of it");
            Assert.That(_brain.Strike(0, _brain.Forward, true, 10f, out counted), Is.EqualTo(KeeperAnswer.Cut));
            Assert.That(counted, Is.EqualTo(10f * _config.OpenShare).Within(0.01f), "From above and from behind too");
            float left = _brain.PieceLeft;
            Until(() => !_brain.IsOpen, 3f, "shut again");
            Assert.That(_brain.PieceLeft, Is.EqualTo(left), "It stays for the next opening");
            Until(() => _brain.Act == KeeperAct.Swing, 9f, "again");
            ParryTheGreatOne(KeeperBlow.Lantern);
            Until(() => _brain.IsOpen, 1f, "open");
            for (int i = 0; i < 20; i++)
            {
                _brain.Strike(0, -_brain.Forward, false, _config.PieceHealth * 0.1f, out _);
            }

            Assert.That(_brain.Pieces, Is.EqualTo(KeeperBrain.AllPieces - 1), "One opening, one piece");
            Assert.That(_brain.PieceLeft, Is.InRange(0.01f, 1f));
            Assert.That(_brain.OpenLeft, Is.LessThanOrEqualTo(_config.AfterPiece + 0.01f), "Then he catches himself");
        }

        [Test]
        public void AfterTwoPieces_ThePoleBreaks_AfterFourHeRises_AfterSixHeSeemsToBeDead_AfterEightItBursts()
        {
            Begin(KeeperPart.Pole, new Vector2(0f, 2.4f), new Vector2(3f, 2.4f));
            void TakePiece(KeeperBlow by)
            {
                int before = _brain.Pieces;
                KeeperAct act = by == KeeperBlow.Lantern ? KeeperAct.Swing : by == KeeperBlow.LastCut ? KeeperAct.Dance : by == KeeperBlow.Flail ? KeeperAct.Flail : KeeperAct.Reap;
                _brain.Wanted = act;
                Until(() => _brain.Act == act, 20f, act.ToString());
                ParryTheGreatOne(by);
                Until(() => _brain.IsOpen, 1f, "open");
                _brain.Strike(0, -_brain.Forward, false, _config.PieceStrength(true, _brain.Part), out _);
                Assert.That(_brain.Pieces, Is.EqualTo(before - 1));
                Until(() => _brain.Act != KeeperAct.Open, 2f, "shut");
            }

            TakePiece(KeeperBlow.Lantern);
            Assert.That(_brain.Part, Is.EqualTo(KeeperPart.Pole));
            TakePiece(KeeperBlow.Lantern);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Break));
            Assert.That(_brain.Strike(0, -_brain.Forward, false, 50f, out _), Is.EqualTo(KeeperAnswer.Grazed));
            TakePiece(KeeperBlow.LastCut);
            TakePiece(KeeperBlow.LastCut);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Rise));
            TakePiece(KeeperBlow.Flail);
            TakePiece(KeeperBlow.Flail);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.FalseEnd));
            Until(() => _brain.Act == KeeperAct.Tear, 11f, "his echo tears itself out");
            TakePiece(KeeperBlow.Reap);
            Assert.That(_brain.IsLast);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Rouse), "And roars");
            TakePiece(KeeperBlow.Reap);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Fall));
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Falling));
        }

        // ---- First part -----------------------------------------------------------------------------------------------------

        [Test]
        public void Swing_ThePoleComesFirst_ThenTheLantern_AndTheLanternCanBeToldApart()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _at[0] = Off(2.2f);
            float pole = 0f, lantern = 0f, sign = 0f;
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () =>
            {
                _at[0] = Off(2.2f);
                if (pole == 0f && Count(KeeperBlow.Pole) > 0)
                {
                    pole = _brain.Time;
                    sign = _brain.OwnBlow(0, _at[0]);
                    Assert.That(_brain.PoleMet(0), Is.True);
                    Assert.That(_brain.PoleMet(1), Is.False);
                }

                lantern = lantern == 0f && Count(KeeperBlow.Lantern) > 0 ? _brain.Time : lantern;
            });
            Assert.That(pole, Is.InRange(0.7f, 1f));
            Assert.That(lantern - pole, Is.GreaterThan(0.09f), "The lantern hangs on a chain");
            Assert.That(pole + sign, Is.EqualTo(lantern).Within(0.04f), "And while the pole goes past them their sign still counts down to the lantern");
            Assert.That(_brain.Arcs.Count, Is.EqualTo(1), "Its light stays in the air");
            Assert.That(_brain.Arcs[0].Points.All(at => at.y > 0.7f && at.y < 1.7f), "At the height of a chest");
        }

        [Test]
        public void Swing_WithinAMetreOnlyThePoleHits_AndOnlyTheLanternReachesThreeMetres()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            Until(() => _brain.Act != KeeperAct.Swing, 3f, "over", () => _at[0] = Off(1f));
            Assert.That(Count(KeeperBlow.Lantern), Is.Zero);
            Assert.That(Count(KeeperBlow.Pole), Is.EqualTo(1), "No spot beside him is safe");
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
        public void ParryingTheLantern_StopsIt_ThenItAlwaysComesBack_AndParryingThatOpensHim()
        {
            Only(KeeperAct.Swing, KeeperPart.Pole, new Vector2(0f, 3f), new Vector2(0f, -12f));
            _brain.Parried(KeeperBlow.Pole, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Swing));
            Until(() => Count(KeeperBlow.Lantern) > 0, 3f, "the lantern", () => _at[0] = Off(2.8f));
            _brain.Parried(KeeperBlow.Lantern, 0);
            Assert.That(_brain.Events.Any(one => one.Kind == KeeperEventKind.Checked), "It jolts him");
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Swing), "And he goes on");
            Until(() => _brain.Act != KeeperAct.Swing, 2f, "over", () => _at[0] = Off(6f));
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.SwingBack), "Also when they have stepped away meanwhile");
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
            _config.TurnsOnOther = 0f; // he stays with one of them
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
        public void AgainstTwo_HeOftenTurnsOnTheOtherOneAtOnce_AloneNever([Values(1, 2)] int players)
        {
            _config.TurnsOnOther = 1f;
            Begin(KeeperPart.Pole, players == 2 ? new[] { new Vector2(0f, 3f), new Vector2(3f, 3f) } : new[] { new Vector2(0f, 3f) });
            Until(() => _brain.Act != KeeperAct.Stalk, 9f, "he strikes");
            int first = _brain.TargetId;
            Until(() => _brain.Act == KeeperAct.Stalk, 4f, "and is done");
            Assert.That(_brain.TargetId, Is.EqualTo(players == 2 ? 1 - first : first));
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

        /// <summary>
        /// He strikes out of his step: from as far as he begins it some cuts only come near enough while they already go round. Each that hits
        /// has its sign all the same, in time and to the moment, also for whoever keeps walking back from him.
        /// </summary>
        [TestCase(1.6f, false)]
        [TestCase(2.6f, false)]
        [TestCase(3.3f, false)]
        [TestCase(3.6f, false)]
        [TestCase(2.6f, true)]
        [TestCase(3.2f, true)]
        public void Dance_EveryCutThatHits_HasItsSign(float far, bool keepsSoFar)
        {
            Only(KeeperAct.Dance, KeeperPart.Hooks, new Vector2(0f, -3f), new Vector2(0f, -15f));
            _at[0] = Off(far);
            var signs = new List<(float Now, float Left)>();
            var came = new List<float>();
            float now = 0f;
            Until(() => _brain.Act != KeeperAct.Dance, 4f, "over", () =>
            {
                if (Count(KeeperBlow.Cut, 0) + Count(KeeperBlow.LastCut, 0) > came.Count)
                {
                    came.Add(now);
                }

                if (keepsSoFar)
                {
                    _at[0] = Vector2.MoveTowards(_at[0], _brain.Position + (_at[0] - _brain.Position).normalized * far, 3f * Step);
                }

                signs.Add((now, _brain.TimeToBlow(0, _at[0])));
                now += Step;
            });
            // Walking back at the edge of his reach one gets away from one of the three.
            Assert.That(came.Count, keepsSoFar && far > 3f ? Is.InRange(2, 3) : Is.EqualTo(3), "So slowly nobody gets away from it");
            foreach (float cut in came)
            {
                foreach ((float at, float left) in signs.Where(one => one.Now > cut - 0.3f && one.Now < cut - 0.05f))
                {
                    Assert.That(left, Is.GreaterThan(0f), $"A sign {cut - at:F2} s before the cut at {cut:F2} s");
                    Assert.That(at + left, Is.EqualTo(cut).Within(0.07f));
                }
            }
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
        public void Lighthouse_EveryBlowPutsOutAFlame_AHeavyOneTwo_AndWithTheLastHeIsOpen([Values(1, 2)] int players)
        {
            Only(KeeperAct.BeamStart, KeeperPart.Crown, players == 2 ? new[] { new Vector2(0f, -4f), new Vector2(0f, 4f) } : new[] { new Vector2(0f, -4f) });
            Until(() => _brain.Act == KeeperAct.Beam && _brain.Time > 0.5f, 4f, "it shines");
            Assert.That(_brain.BeamCount, Is.EqualTo(players));
            int all = players == 2 ? _config.BeamFlames : _config.BeamFlamesAlone;
            Assert.That(_brain.Flames, Is.EqualTo(all));
            Assert.That(_brain.Strike(0, _brain.Forward, false, 10f, out float counted), Is.EqualTo(KeeperAnswer.Touched));
            Assert.That(counted, Is.GreaterThan(0f), "It hurts him as well");
            Assert.That(_brain.Flames, Is.EqualTo(all - 1));
            _brain.Strike(players - 1, _brain.Right, false, 10f, out _, heavy: true);
            Assert.That(_brain.Flames, Is.EqualTo(all - 3), "From any side, by anybody");
            while (_brain.Flames > 0)
            {
                Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Beam));
                _brain.Strike(0, _brain.Forward, false, 1f, out _);
            }

            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Beam));
        }

        [Test]
        public void Lighthouse_WithHalfItsFlamesOut_ItTurnsBack_AndHisBodyShowsIt()
        {
            Only(KeeperAct.BeamStart, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(0f, 4f));
            Until(() => _brain.Act == KeeperAct.Beam && _brain.Time > 0.7f, 4f, "it shines");
            float way = Mathf.Sign(_brain.BeamSpeed), time = 0f;
            for (int i = 0; i < _config.BeamFlames / 2; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 1f, out _);
            }

            _events.Clear();
            Until(() => Said(KeeperEventKind.BeamTurned), 2f, "it turns", () => time += Step);
            Assert.That(time, Is.EqualTo(_config.BeamWarns).Within(0.05f), "Never without a warning");
            For(1f);
            Assert.That(Mathf.Sign(_brain.BeamSpeed), Is.EqualTo(-way));
        }

        [Test]
        public void LampForYou_HangsTwelveMetresAway_AnybodyStrikesItOut_TheDrainStopsAtOnce_AndTheLastOneOpensHim()
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(3f, 6f));
            Until(() => _brain.Lamps.Count > 0, 2f, "a lamp");
            Assert.That(_brain.Lamps.Count, Is.EqualTo(1), "The first time only one");
            KeeperLampFor lamp = _brain.Lamps[0];
            _brain.Wanted = KeeperAct.Bind; // he can't do that here: no second one for now
            int owner = lamp.Owner, partner = 1 - owner;
            Assert.That((lamp.At - _at[owner]).magnitude, Is.InRange(10f, 12.1f));
            For(2f);
            Assert.That(_brain.LightOf(owner), Is.LessThan(0.8f), "Their own light grows weaker");
            Assert.That(_brain.LightOf(partner), Is.EqualTo(1f));
            Assert.That(_brain.StrikeLamp(lamp.Number, heavy: false), "The one it burns for can do it as well");
            Assert.That(lamp.Flames, Is.EqualTo(_config.LampFlames - 1));
            _hits.Clear();
            For(_config.LampChokes - 0.05f);
            Assert.That(Count(KeeperBlow.Lamp), Is.Zero, "Struck, it chokes");
            _brain.StrikeLamp(lamp.Number, heavy: true);
            Assert.That(_brain.Lamps, Is.Empty);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Lamp));
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open), "His light went out with it");
            For(3f);
            Assert.That(Count(KeeperBlow.Lamp), Is.Zero);
            _brain.Wanted = KeeperAct.LightLamp;
            Until(() => _brain.Lamps.Count == 2, 60f, "the second time both");
            Assert.That((_brain.Lamps[0].At - _brain.Lamps[1].At).magnitude, Is.GreaterThan(8f), "On two sides");
        }

        [Test]
        public void TwoLamps_BurnForEachOther_AndHaveToGoOutTogether()
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(3f, 6f));
            Until(() => _brain.Lamps.Count > 0, 2f, "the first one");
            StrikeOut(_brain.Lamps[0]);
            Until(() => _brain.Lamps.Count == 2, 60f, "then both");
            _brain.Wanted = KeeperAct.Bind; // he can't do that here: no more of them for now
            KeeperLampFor one = _brain.Lamps[0], other = _brain.Lamps[1];
            StrikeOut(one);
            Assert.That(_brain.Lamps.Count, Is.EqualTo(2), "It only glimmers");
            Assert.That(one.Dark, Is.GreaterThan(0f));
            Assert.That(Said(KeeperEventKind.LampDims) || _brain.Events.Any(now => now.Kind == KeeperEventKind.LampDims));
            Assert.That(_brain.StrikeLamp(one.Number, heavy: true), Is.False, "There is nothing left to strike out");
            Assert.That(_brain.Act, Is.Not.EqualTo(KeeperAct.Open), "Not while the other one burns");
            int sips = one.Sips;
            For(_config.LampGlimmers - 0.2f);
            Assert.That(one.Dark, Is.GreaterThan(0f));
            Assert.That(one.Sips, Is.EqualTo(sips), "And drinks nothing");
            _events.Clear();
            For(0.4f);
            Assert.That(Said(KeeperEventKind.LampBurnsAgain), "Too late");
            Assert.That(one.Dark, Is.Zero);
            Assert.That(one.Flames, Is.InRange(1, _config.LampFlames - 1), "A little less than before");
            StrikeOut(one);
            StrikeOut(other);
            Assert.That(_brain.Lamps, Is.Empty);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Lamp));
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Open), "Both, one soon after the other");

            void StrikeOut(KeeperLampFor lamp)
            {
                while (lamp.Flames > 0)
                {
                    Assert.That(_brain.StrikeLamp(lamp.Number, heavy: true));
                }
            }
        }

        [Test]
        public void LampForYou_DrinksOfItsOwnerSipBySip_AndBurntDownFeedsHisCrown()
        {
            Only(KeeperAct.LightLamp, KeeperPart.Crown, new Vector2(0f, -4f), new Vector2(3f, 6f));
            Until(() => _brain.Lamps.Count > 0, 2f, "a lamp");
            int owner = _brain.Lamps[0].Owner;
            _brain.Wanted = KeeperAct.Bind;
            _brain.Strike(0, _brain.Forward, false, _config.PieceStrength(true, _brain.Part) * 0.7f / _config.ShutShare, out _);
            float time = 0f, left = _brain.PieceLeft;
            Assert.That(left, Is.EqualTo(0.3f).Within(0.01f));
            Until(() => Said(KeeperEventKind.LampBurnt), 10f, "it burns down", () => time += Step);
            Assert.That(time, Is.EqualTo(_config.LampTime).Within(0.1f));
            Assert.That(Hit(KeeperBlow.Lamp).Id, Is.EqualTo(owner));
            int sips = Mathf.RoundToInt(_config.LampTime / _config.LampSip);
            Assert.That(Count(KeeperBlow.Lamp), Is.InRange(sips - 1, sips), "Never everything in one blow");
            Assert.That(sips * _brain.SipShare, Is.EqualTo(_config.LampDrinks).Within(0.001f));
            Assert.That(_brain.PieceLeft, Is.EqualTo(Mathf.Min(1f, left + _config.LampFeedsHim)).Within(0.001f), "What it drank is his now");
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
        public void HoldsYou_StruckOutBeforeHisHandsClose_HeLetsGo_AndIsOpen([Values(1, 2)] int players)
        {
            Only(KeeperAct.Grasp, KeeperPart.Crown, players == 2 ? new[] { new Vector2(-3f, -4f), new Vector2(3f, -4f) } : new[] { new Vector2(-3f, -4f) });
            Until(() => _brain.Time > 2f, 3f, "they come in");
            int blows = 0;
            while (_brain.Act == KeeperAct.Grasp && blows < 20)
            {
                Assert.That(_brain.Strike(0, -_brain.Forward, false, 1f, out _), Is.EqualTo(KeeperAnswer.Touched));
                blows++;
            }

            Assert.That(blows, Is.EqualTo(players == 2 ? _config.GraspFlames : _config.GraspFlamesAlone));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Grasp));
        }

        [Test]
        public void Flail_FourStrokes_ComesAfterYou_AndOnlyTheLastOneOpensHim()
        {
            Only(KeeperAct.Flail, KeeperPart.Crown, new Vector2(0f, -5f), new Vector2(3f, 17f));
            Vector2 from = _brain.Position;
            Until(() => _brain.Act != KeeperAct.Flail, 4f, "over", () => Run(0, _at[0] + (_at[0] - _brain.Position), 2.5f));
            Assert.That((_brain.Position - from).magnitude, Is.GreaterThan(4f));
            Assert.That(Count(KeeperBlow.Flail, 0), Is.InRange(1, 4));
            Until(() => _brain.Act == KeeperAct.Flail, 20f, "again");
            int parried = 0;
            Until(() => _brain.Act != KeeperAct.Flail, 5f, "opened", () =>
            {
                _at[0] = Off(2f);
                if (_brain.Events.Any(one => one.Kind == KeeperEventKind.Came))
                {
                    _brain.Parried(KeeperBlow.Flail, 0);
                    parried++;
                }
            });
            Assert.That(parried, Is.EqualTo(KeeperMoves.Flail.Length), "He goes on after the first three");
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Flail));
        }

        [Test]
        public void WhileOneIsDown_NoLampAndNoHands_ButHeIsNotHarmless()
        {
            Begin(KeeperPart.Crown, new Vector2(0f, -12f), new Vector2(3f, -12f));
            Tick();
            _alive[1] = false;
            For(40f, () =>
            {
                Assert.That(_brain.Act, Is.Not.EqualTo(KeeperAct.LightLamp).And.Not.EqualTo(KeeperAct.Grasp));
                Assert.That(_brain.Lamps, Is.Empty);
            });
            Assert.That(_brain.Times(KeeperAct.Flail) + _brain.Times(KeeperAct.Pounce) + _brain.Times(KeeperAct.Stomp), Is.GreaterThanOrEqualTo(4));
        }

        /// <summary>N257: whoever lies there is nobody's target, in no part and in no move, from the very moment in which they go down.</summary>
        [Test]
        public void NobodyWhoIsDown_IsGoneFor_InAnyPart([Values] KeeperPart part, [Values(0, 1)] int falls, [Values(false, true)] bool second)
        {
            Begin(part, 3 + falls, new Vector2(-4f, -5f), new Vector2(5f, -5f));
            _brain.SkipTo(part, second ? 1 : 0);
            var down = new Dictionary<KeeperAct, int>();
            float since = 0f;
            for (float t = 0f; t < 260f; t += Step)
            {
                // They go down in the middle of whatever he does to them, lie there for six seconds, and get up again.
                since += Step;
                if (_alive[falls] && since > 2f && _brain.Act != KeeperAct.Stalk && _brain.TargetId == falls && _brain.Time > 0.3f + 0.9f * (down.Values.Sum() % 3) / 3f)
                {
                    _alive[falls] = false;
                    down[_brain.Act] = down.TryGetValue(_brain.Act, out int times) ? times + 1 : 1;
                    since = 0f;
                }
                else if (!_alive[falls] && since > 6f)
                {
                    _alive[falls] = true;
                    since = 0f;
                }

                _at[1 - falls] = new Vector2(8f * Mathf.Sin(t * 0.4f), 8f * Mathf.Cos(t * 0.4f));
                _hits.Clear();
                Tick();
                if (!_alive[falls])
                {
                    Assert.That(_brain.TargetId, Is.EqualTo(1 - falls), Now());
                    Assert.That(_hits.All(hit => hit.Id != falls), Now());
                    Assert.That(_brain.Lamps.All(lamp => lamp.Owner != falls), Now());
                    Assert.That(_brain.Pasts.All(past => past.TargetId != falls || past.Broken || past.Strikes || past.IsSpent), Now());
                    Assert.That(_brain.Mirrors.All(mirror => mirror.Player != falls || mirror.Struck), Now());
                }
            }

            Assert.That(down.Count, Is.GreaterThanOrEqualTo(2), "In the middle of several different moves: " + string.Join(" ", down.Keys));
        }

        /// <summary>N258: the gold sign counts down to a blow that really comes, to that player, at that moment.</summary>
        [Test]
        public void TheSign_ToldTheTruth_WhereverTheyStand([Values] KeeperPart part, [Values(1.2f, 2.6f, 4.5f)] float far)
        {
            Begin(part, 11, new Vector2(0f, -5f), new Vector2(6f, 9f));
            var due = new float[] { -1f, -1f };
            var came = new bool[2];
            int told = 0, kept = 0;
            var broken = new List<string>();
            float now = 0f;
            For(110f, () =>
            {
                now += Step;
                _at[0] = Vector2.MoveTowards(_at[0], _brain.Position + (_at[0] - _brain.Position).normalized * far, 3f * Step);
                for (int who = 0; who < 2; who++)
                {
                    // The splinters gather half a second before it: from there on they rely on it.
                    float left = _brain.TimeToBlow(who, _at[who]);
                    if (due[who] < 0f && left > 0.02f && left < 0.2f)
                    {
                        due[who] = now + left;
                        came[who] = false;
                        told++;
                    }

                    came[who] |= _hits.Any(hit => hit.Id == who && (IsParried(hit.Blow) || IsPastParried(hit)));

                    if (due[who] >= 0f && now > due[who] + 0.07f)
                    {
                        kept += came[who] ? 1 : 0;
                        if (!came[who])
                        {
                            broken.Add($"{_brain.Act} {_brain.Time:F2} to {who} at {(_at[who] - _brain.Position).magnitude:F1} m");
                        }

                        due[who] = -1f;
                    }
                }

                _hits.Clear();
            });
            if (told > 0)
            {
                Assert.That(kept / (float)told, Is.GreaterThan(0.94f), $"{told} times: " + string.Join(", ", broken));
            }

            // The sign also goes with the echo of a beaten boss, where that one can be parried.
            bool IsPastParried(KeeperHit hit) => hit.Blow == KeeperBlow.Past && _brain.Pasts.Any(past => past.Number == hit.Past && past.CanBeParried);
            bool IsParried(KeeperBlow blow) => blow == KeeperBlow.Lantern || blow == KeeperBlow.Prod || blow == KeeperBlow.Hook || blow == KeeperBlow.Cut || blow == KeeperBlow.LastCut || blow == KeeperBlow.Flail || blow == KeeperBlow.Reap || blow == KeeperBlow.Mirror;
        }

        /// <summary>N306: his foot, his leap, his hands: the other sign, until it comes down, and never together with the gold one.</summary>
        [TestCase(KeeperPart.Crown, KeeperAct.Stomp, KeeperBlow.Ring)]
        [TestCase(KeeperPart.Echo, KeeperAct.Stomp, KeeperBlow.Ring)]
        [TestCase(KeeperPart.Crown, KeeperAct.Pounce, KeeperBlow.Pounce)]
        [TestCase(KeeperPart.Crown, KeeperAct.Grasp, KeeperBlow.Hands)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Spin, KeeperBlow.Spin)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Rake, KeeperBlow.Rake)]
        [TestCase(KeeperPart.Echo, KeeperAct.Leap, KeeperBlow.Leap)]
        [TestCase(KeeperPart.Echo, KeeperAct.Stamp, KeeperBlow.Crush)]
        [TestCase(KeeperPart.Echo, KeeperAct.Palm, KeeperBlow.Palm)]
        [TestCase(KeeperPart.Pole, KeeperAct.Drop, KeeperBlow.Drop)]
        public void TooHeavy_ShowsTheOtherSign_AndNoParryHoldsIt(KeeperPart part, KeeperAct act, KeeperBlow blow)
        {
            Only(act, part, new Vector2(0f, -4f), new Vector2(act == KeeperAct.Rake ? 8f : 2f, -4f));
            float heavy = -1f, time = 0f, due = -1f, came = -1f;
            Until(() => _brain.Act != act, 9f, "over", () =>
            {
                time += Step;
                int who = _brain.TargetId;
                bool lands = blow == KeeperBlow.Ring ? _brain.Events.Any(one => one.Kind == KeeperEventKind.RingSent) : _hits.Any(hit => hit.Blow == blow && hit.Id == who);
                came = came < 0f && lands ? time : came;
                _at[who] = came < 0f && act != KeeperAct.Leap ? Off(act == KeeperAct.Spin ? 1.8f * _brain.Size : act == KeeperAct.Palm || act == KeeperAct.Stamp ? 7f : 2f) : _at[who];
                float left = _brain.TimeToHeavy(who, _at[who]);
                Assert.That(_brain.OwnBlow(who, _at[who]), Is.LessThanOrEqualTo(0f), "Never gold");
                heavy = Mathf.Max(heavy, left);
                due = came < 0f && left > 0f ? time + left : due;
            });
            Assert.That(came, Is.GreaterThan(0f), "It came");
            Assert.That(heavy, Is.GreaterThan(0.25f), "They see it in time");
            Assert.That(came, Is.EqualTo(due).Within(0.06f), "And it comes when the sign says so");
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
            ParryTheGreatOne(KeeperBlow.Flail);
            For(1f);
            Assert.That(_brain.ClearSteps, Is.Zero);
            Assert.That(_brain.Clearness, Is.LessThan(clear));
        }

        // ---- He draws from the crown and grows ------------------------------------------------------------------------------

        [Test]
        public void TheBar_FallsWithEveryBlow_AndIsAtItsMark_WhenAPartEnds()
        {
            foreach (KeeperPart part in Enum.GetValues(typeof(KeeperPart)))
            {
                Begin(part, new Vector2(0f, -6f), new Vector2(3f, -6f));
                float from = part == KeeperPart.Pole || part == KeeperPart.Echo ? 1f : _brain.ShareAfter(part - 1), mark = _brain.ShareAfter(part);
                Assert.That(_brain.Share, Is.EqualTo(from).Within(0.001f), "It begins where the last one ended");
                _brain.SkipTo(part, fewer: 1);
                Tick();
                float half = _brain.Share;
                Assert.That(half, Is.EqualTo((from + mark) * 0.5f).Within(0.001f));
                _brain.Strike(0, _brain.Forward, false, _config.PieceStrength(true, part) * 0.5f / _config.ShutShare, out _);
                Assert.That(_brain.Share, Is.EqualTo((half + mark) * 0.5f).Within(0.001f));
            }

            Assert.That(_brain.ShareAfter(KeeperPart.Crown), Is.Zero, "The third part looks like the last one");
            Assert.That(_brain.ShareAfter(KeeperPart.Echo), Is.Zero);
        }

        [TestCase(KeeperPart.Pole, KeeperAct.Break)]
        [TestCase(KeeperPart.Hooks, KeeperAct.Rise)]
        public void HeDrawsFromTheCrown_GrowsSlowly_AndHurtsNobodyInIt(KeeperPart part, KeeperAct change)
        {
            _config.SizeHooks = 1.25f;
            _config.SizeCrown = 1.55f;
            Begin(part, new Vector2(0f, 1f), new Vector2(3f, 1f));
            _brain.SkipTo(part, fewer: 1);
            Tick();
            Assert.That(_brain.PointsGone, Is.EqualTo(1));
            float size = _brain.Size;
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Until(() => _brain.Act == change, 3f, "he draws");
            Assert.That(_events.Last(one => one.Kind == KeeperEventKind.Draws).Index, Is.EqualTo((int)part + 1));
            Assert.That(_brain.Size, Is.EqualTo(size).Within(0.001f), "Never in one leap");
            Assert.That(_brain.PointsGone, Is.Zero, "They come back to him");
            _hits.Clear();
            Until(() => _brain.Act != change, 6f, "done", () =>
            {
                Assert.That(_brain.Size - size, Is.InRange(-0.0001f, 0.05f));
                size = _brain.Size;
                _at[0] = Off(0.8f);
            });
            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Size, Is.EqualTo(_config.SizeOf(part + 1)).Within(0.001f));
        }

        [Test]
        public void HeGrows_AndReachesFurther([Values(1f, 1.6f)] float size)
        {
            _config.SizeCrown = size;
            Only(KeeperAct.Flail, KeeperPart.Crown, new Vector2(0f, -5f), new Vector2(3f, 17f));
            Until(() => _brain.Act != KeeperAct.Flail, 4f, "over", () => _at[0] = Off(_config.Flail.Reach * 1.4f));
            Assert.That(Count(KeeperBlow.Flail, 0) > 0, Is.EqualTo(size > 1.5f));
        }

        // ---- Quicker, and all the way round -----------------------------------------------------------------------------------

        [Test]
        public void HisSweeps_GrowQuickerWithTheFight_ButNeverTooShortToBeSeen()
        {
            Assert.That(_config.Tempo(0f, 1f, 1f), Is.EqualTo(1f));
            Assert.That(_config.Tempo(1f, 2f, 1f), Is.EqualTo(_config.TempoMost));
            Assert.That(_config.Tempo(0.5f, 2f, 1f), Is.InRange(1.01f, _config.TempoMost - 0.01f));
            foreach (float faster in new[] { 1f, 1.15f, 1.3f })
            {
                for (float winds = 0.3f; winds < 1.6f; winds += 0.1f)
                {
                    float tempo = _config.Tempo(1f, winds, faster);
                    Assert.That(tempo, Is.InRange(1f, _config.TempoMost));
                    Assert.That(tempo == 1f || winds / (tempo * faster) >= _config.ShortestWindUp - 0.001f, $"{winds:F1} s, {faster} times as fast");
                }
            }
        }

        [TestCase(KeeperAct.Swing, KeeperPart.Pole, KeeperBlow.Lantern, 2.6f)]
        [TestCase(KeeperAct.Flail, KeeperPart.Crown, KeeperBlow.Flail, 2f)]
        [TestCase(KeeperAct.Reap, KeeperPart.Echo, KeeperBlow.Reap, 9f)]
        public void Quicker_TheSignStillSaysWhenTheBlowComes(KeeperAct act, KeeperPart part, KeeperBlow blow, float far)
        {
            var lasted = new float[2];
            for (int fewer = 0; fewer < 2; fewer++)
            {
                Begin(part, new Vector2(0f, -4f), new Vector2(0f, -15f));
                _brain.SkipTo(part, fewer);
                _brain.Wanted = act;
                Until(() => _brain.Act == act, 25f, act.ToString());
                _hits.Clear();
                Assert.That(_brain.Pace, fewer == 0 ? Is.EqualTo(1f) : Is.GreaterThan(1.05f));
                float time = 0f, due = -1f;
                Until(() => Count(blow, 0) > 0, 4f, "it lands", () =>
                {
                    _at[0] = Off(far);
                    float next = _brain.TimeToBlow(0, _at[0]);
                    due = next > 0f ? time + next : due;
                    time += Step;
                });
                Assert.That(due, Is.EqualTo(time).Within(act == KeeperAct.Reap ? 0.05f : 0.13f));
                lasted[fewer] = time;
            }

            Assert.That(lasted[1], Is.LessThan(lasted[0] - 0.05f));
        }

        [Test]
        public void Spin_GoesAllTheWayRound_BehindHimToo_AndWhoeverIsFarOrInTheAirIsSafe()
        {
            const KeeperPart part = KeeperPart.Hooks;
            Only(KeeperAct.Spin, part, new Vector2(0f, 2.4f), new Vector2(1f, 2.4f));
            float round = 0f, before = _brain.SpinHeading;
            Until(() => _brain.Time >= _brain.SpinEnds, 5f, "round", () =>
            {
                // While he winds up they stand before him: then one is behind his back, and the other one a little too far away.
                bool goes = _brain.Time >= KeeperMoves.SpinFrom - 0.2f;
                _at[0] = Off(goes ? -1.8f : 2.4f);
                _at[1] = Off(goes ? -_config.Spin.Reach - 1f : 2.4f);
                Assert.That(_hits.Count == 0 || _brain.Time >= KeeperMoves.SpinFrom, "He winds up first");
                Assert.That(_brain.TimeToBlow(0, _at[0]), Is.LessThan(0f), "No parry against that");
                round += !goes ? 0f : Mathf.Abs(Mathf.DeltaAngle(before, _brain.SpinHeading));
                before = _brain.SpinHeading;
            });
            Assert.That(round, Is.InRange(1.4f * 360f, 2.05f * 360f));
            Assert.That(Count(KeeperBlow.Spin, 0), Is.InRange(1, 2), "Once for each time round");
            Assert.That(Count(KeeperBlow.Spin, 1), Is.Zero);
            Only(KeeperAct.Spin, part, new Vector2(0f, 2.4f), new Vector2(1f, 2.4f));
            for (float t = 0f; _brain.Act == KeeperAct.Spin && t < 6f; t += Step)
            {
                _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, 1f, at.y), true)).ToList()));
            }

            Assert.That(Count(KeeperBlow.Spin), Is.Zero, "Over it");
        }

        [Test]
        public void Spin_OnlyWithBothHooks_NotAtTheBeginningOfThatPart_ThenNowAndThen_NeverTwiceInARow([Values(KeeperPart.Pole, KeeperPart.Hooks, KeeperPart.Crown)] KeeperPart part)
        {
            Assert.That(_config.SpinWeight(1f), Is.GreaterThan(2f * _config.SpinWeight(0.2f)), "More and more often");
            for (int fewer = 0; fewer < 2; fewer++)
            {
                Begin(part, new Vector2(0f, -4f), new Vector2(1f, -4f));
                _brain.SkipTo(part, fewer);
                var acts = new List<KeeperAct>();
                KeeperAct was = KeeperAct.Idle;
                For(200f, () =>
                {
                    // They keep near him, but on their own feet: whoever turned with him would never be before him.
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 off = _at[i] - _brain.Position;
                        Run(i, _brain.Position + (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down) * 2f);
                    }

                    if (_brain.Act != was)
                    {
                        was = _brain.Act;
                        if (was != KeeperAct.Stalk)
                        {
                            acts.Add(was);
                        }
                    }
                });
                int spins = acts.Count(act => act == KeeperAct.Spin);
                Assert.That(spins, fewer == 0 || part != KeeperPart.Hooks ? Is.Zero : Is.InRange(2, acts.Count / 2));
                for (int i = 1; i < acts.Count; i++)
                {
                    Assert.That(acts[i] != KeeperAct.Spin || acts[i - 1] != KeeperAct.Spin);
                }
            }
        }

        // ---- The great echo -------------------------------------------------------------------------------------------------

        [Test]
        public void TheEcho_ThrowsHimAside_AndHeCrawlsOut_SlowerAndSlower_AndNeverGetsUp()
        {
            Begin(KeeperPart.Crown, new Vector2(4f, 2f), new Vector2(-4f, 2f));
            _brain.SkipTo(KeeperPart.Crown, fewer: 1);
            Tick();
            Assert.That(_brain.HasMan, Is.False);
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Until(() => Said(KeeperEventKind.Torn), 11f, "torn");
            Assert.That(_brain.HasMan && _brain.IsStillHeld, "It holds him still");
            Until(() => Said(KeeperEventKind.Kicked), 3f, "and kicks him aside");
            Assert.That(_brain.IsStillHeld, Is.False);
            Until(() => _brain.Act == KeeperAct.Stalk, 6f, "it stands there");
            Vector2 man = _brain.Man;
            Assert.That(man, Is.EqualTo(_brain.LandsAt(man.normalized)), "First he lies where he fell");
            Assert.That(man.magnitude, Is.LessThan(Radius - 3f), "Inside: one sees him set out");
            Assert.That(_brain.ManSize, Is.EqualTo(1f));
            Assert.That(_at.Min(at => (at - man).magnitude), Is.GreaterThan(5f));
            Assert.That(Mathf.DeltaAngle(_brain.ManHeading, Mathf.Atan2(man.x, man.y) * Mathf.Rad2Deg), Is.EqualTo(0f).Within(0.01f), "Out, head first");
            Until(() => _brain.ManCrawled > 0.05f, 3f, "he sets out");
            float before = _brain.ManCrawled, early = 0f, late = 0f;
            For(KeeperMoves.CrawlTakes / 3f, () => (before, early) = Crawls(before, early));
            For(KeeperMoves.CrawlTakes / 3f, () => (before, _) = Crawls(before, 0f));
            For(KeeperMoves.CrawlTakes / 3f, () => (before, late) = Crawls(before, late));
            Assert.That(late, Is.LessThan(early * 0.3f));
            Until(() => _brain.ManTime > _brain.ManLies + KeeperMoves.LieDown, 9f, "he lies there");
            man = _brain.Man;
            Assert.That(man.magnitude, Is.GreaterThan(Radius + 1.5f), "Over the edge");
            For(10f);
            Assert.That(_brain.Man, Is.EqualTo(man));

            (float, float) Crawls(float was, float sum)
            {
                float now = _brain.ManCrawled;
                Assert.That(now, Is.GreaterThanOrEqualTo(was - 0.0001f), "Never back");
                return (now, sum + now - was);
            }
        }

        [Test]
        public void HeIsThrownOnlyWhereHeCanGetOut()
        {
            _brain = new KeeperBrain(_config, Radius) { WaysOut = new[] { -40f, 75f } };
            Come(new[] { new Vector2(4f, 2f) });
            _brain.SkipTo(KeeperPart.Echo);
            Assert.That(_brain.HasMan, "They come back to a fight he has left long ago");
            Assert.That(_brain.ManHeading, Is.EqualTo(75f).Within(0.01f), "Nearest to his last lamp");
            Assert.That(_brain.Man.magnitude, Is.GreaterThan(Radius + 1.5f));
            _brain.SkipTo(KeeperPart.Crown, fewer: 1);
            Tick();
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Until(() => Said(KeeperEventKind.Torn), 11f, "torn");
            Assert.That(_brain.ManHeading, Is.EqualTo(75f).Within(0.01f).Or.EqualTo(-40f).Within(0.01f));
        }

        [Test]
        public void TheGreatEcho_StaysWhereItIsSeenWhole_AndReachesEverybodyAllTheSame([Values(0f, 90f, 180f, 270f)] float heading)
        {
            float turn = heading * Mathf.Deg2Rad;
            Vector2 rim = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * (Radius - 0.5f);
            Begin(KeeperPart.Echo, rim, Vector2.zero);
            float strays = 0f;
            For(60f, () =>
            {
                _at[0] = rim;
                float off = (_brain.Position - new Vector2(0f, _config.EchoAhead)).magnitude;
                Assert.That(off, Is.LessThan(_config.LeapFar + 0.05f));
                strays = off > _config.EchoRoams + 0.35f && _brain.Act == KeeperAct.Stalk ? strays + Step : 0f;
                Assert.That(strays, Is.LessThan(2.5f), "After a leap it comes in again");
            });
            Assert.That(_hits.Count(hit => hit.Id == 0), Is.GreaterThan(3), "No safe spot at the rim");
            Assert.That(_hits.Where(hit => hit.Id == 0).Select(hit => hit.Blow).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "In more than one way");
        }

        [Test]
        public void Stamp_TheRingRunsOutward_AndTheLanternStruckOutOpensIt([Values(1, 2)] int players)
        {
            Only(KeeperAct.Stamp, KeeperPart.Echo, players == 2 ? new[] { new Vector2(0f, -12f), new Vector2(9f, 9f) } : new[] { new Vector2(0f, -12f) });
            Assert.That(_brain.StrikeLantern(0, 10f, false, out _), Is.False, "It is still in the air");
            Until(() => _brain.IsStuck, 3f, "it sticks");
            Assert.That(_brain.Rings.Count, Is.EqualTo(1));
            float share = _brain.Share;
            int blows = 0;
            while (_brain.Act == KeeperAct.Stamp && blows < 20)
            {
                Assert.That(_brain.StrikeLantern(0, 10f, false, out float counted));
                Assert.That(counted, Is.GreaterThan(0f), "It hurts the echo as well");
                blows++;
            }

            Assert.That(blows, Is.EqualTo(players == 2 ? _config.StuckFlames : _config.StuckFlamesAlone));
            Assert.That(_brain.Share, Is.LessThan(share));
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Stuck));
            For(2.5f);
            Assert.That(Count(KeeperBlow.Ring, 0), Is.EqualTo(1), "Whoever stands is hit once");
        }

        [Test]
        public void Rings_GoUnderWhoeverIsInTheAir()
        {
            Only(KeeperAct.Stamp, KeeperPart.Echo, new Vector2(0f, -12f));
            for (float t = 0f; t < 5f; t += Step)
            {
                _hits.AddRange(_brain.Tick(Step, new[] { new BossTarget(0, new Vector3(_at[0].x, 0.6f, _at[0].y), true) }));
            }

            Assert.That(Count(KeeperBlow.Ring), Is.Zero);
        }

        [Test]
        public void Palm_CrossesTheFloorBeforeIt_FarOut_AndNobodyInTheAirIsHit([Values] bool jumps)
        {
            Only(KeeperAct.Palm, KeeperPart.Echo, new Vector2(0f, -9f), new Vector2(4f, -11f));
            for (float t = 0f; t < 2.6f; t += Step)
            {
                _hits.AddRange(_brain.Tick(Step, _at.Select((at, i) => new BossTarget(i, new Vector3(at.x, jumps ? 1f : 0f, at.y), true)).ToList()));
            }

            Assert.That(Count(KeeperBlow.Palm), Is.EqualTo(jumps ? 0 : 2));
        }

        [Test]
        public void Reap_GoesAllTheWayRound_FarOutAndThenCloser_AndAParryOfTheLastRoundOpensIt()
        {
            foreach ((float behind, int round) in new[] { (10f, 0), (6.5f, 1), (3f, -1) })
            {
                Only(KeeperAct.Reap, KeeperPart.Echo, new Vector2(0f, -4f), new Vector2(0f, -14f));
                float came = -1f, last = KeeperMoves.ReapFrom + KeeperMoves.ReapTakes;
                Until(() => _brain.Act != KeeperAct.Reap, 5f, "over", () =>
                {
                    _at[0] = Off(-behind);
                    came = came < 0f && Count(KeeperBlow.Reap, 0) > 0 ? _brain.Time : came;
                });
                Assert.That(Count(KeeperBlow.Reap, 0), Is.EqualTo(round < 0 ? 0 : 1), $"{behind} m behind it");
                Assert.That(round < 0 ? came < 0f : round == 0 ? came < last : came >= last, $"{behind} m behind it: after {came:F2} s");
            }

            Only(KeeperAct.Reap, KeeperPart.Echo, new Vector2(0f, -4f), new Vector2(0f, -14f));
            float told = -1f;
            Until(() => Count(KeeperBlow.Reap, 0) > 0, 5f, "it comes", () =>
            {
                _at[0] = Off(-10f);
                float next = _brain.TimeToBlow(0, _at[0]);
                told = told >= 0f ? told + Step : next >= 0f && next < 0.2f ? 0f : told;
            });
            Assert.That(told, Is.InRange(0.08f, 0.25f), "One can see it coming");
            _brain.Parried(KeeperBlow.Reap, 0);
            Assert.That(_brain.Act, Is.EqualTo(KeeperAct.Reap), "The first time it only glances off");
            Until(() => Count(KeeperBlow.Reap, 0) > 1, 5f, "it comes round once more, closer", () => _at[0] = Off(-6.5f));
            _brain.Parried(KeeperBlow.Reap, 0);
            Assert.That(_brain.Opening, Is.EqualTo(KeeperOpening.Caught));
        }

        [TestCase(2, 2, KeeperOpening.Mirrored)]
        [TestCase(2, 1, KeeperOpening.HalfMirrored)]
        [TestCase(1, 2, KeeperOpening.Mirrored)]
        [TestCase(1, 1, KeeperOpening.HalfMirrored)]
        public void Mirrors_EachStrikesItsOwn_AndTheyOpenForEachOther(int players, int parries, KeeperOpening opening)
        {
            Only(KeeperAct.Mirror, KeeperPart.Echo, players == 2 ? new[] { new Vector2(0f, -8f), new Vector2(5f, -8f) } : new[] { new Vector2(0f, -8f) });
            int seen = 0, parried = 0;
            Until(() => _brain.Act == KeeperAct.Open, 6f, "it falls", () =>
            {
                for (; seen < _hits.Count; seen++)
                {
                    Assert.That(_hits[seen].Blow, Is.EqualTo(KeeperBlow.Mirror));
                    if (parried < parries)
                    {
                        parried++;
                        _brain.Parried(KeeperBlow.Mirror, _hits[seen].Id);
                    }
                }
            });
            Assert.That(seen, Is.EqualTo(2));
            Assert.That(_brain.Opening, Is.EqualTo(opening));
        }

        [Test]
        public void Mirrors_AStepAsideIsEnough()
        {
            Only(KeeperAct.Mirror, KeeperPart.Echo, new Vector2(0f, -8f), new Vector2(5f, -8f));
            Until(() => _brain.Act != KeeperAct.Mirror, 6f, "over", () =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float next = _brain.TimeToBlow(i, _at[i]);
                    if (next >= 0f && next < KeeperMoves.MirrorDash)
                    {
                        Run(i, _at[i] + Vector2.down, 11f);
                    }
                }
            });
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void ItBursts_HeLiesWhereHeWas_HisLanternGoesOut_AndTheLampsBurnWarm()
        {
            Begin(KeeperPart.Echo, new Vector2(0f, -5f), new Vector2(3f, -5f));
            _brain.SkipTo(KeeperPart.Echo, fewer: 1);
            Tick();
            Vector2 man = _brain.Man;
            _brain.Strike(0, _brain.Forward, false, 90000f, out _);
            Until(() => _brain.Stage == KeeperStage.Falling, 3f, "it has had enough");
            _hits.Clear();
            Assert.That(_brain.Share, Is.Zero);
            Assert.That(_brain.CanBeStruck, Is.False);
            Until(() => Said(KeeperEventKind.Shattered), 3f, "it bursts");
            Assert.That(_brain.HasBurst);
            Until(() => Said(KeeperEventKind.ShowsHim), 3f, "they see him");
            Assert.That(_brain.ManLamp, Is.EqualTo(1f), "It still burns");
            Until(() => Said(KeeperEventKind.Ended), 6f, "it is over");
            Assert.That(Said(KeeperEventKind.LampDies));
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Over));
            Assert.That(_brain.ManLamp, Is.Zero);
            Assert.That(_brain.LampsTurned, Is.Zero, "The hall is warm");
            For(5f);
            Assert.That(_brain.HasMan);
            Assert.That(_brain.Man, Is.EqualTo(man), "He doesn't get up");
            Assert.That(_brain.Strike(0, _brain.Forward, false, 50f, out _), Is.EqualTo(KeeperAnswer.Past));
            Assert.That(_hits, Is.Empty);
        }

        [Test]
        public void ItFallsWhileHeStillCrawls_AndHeLiesDownThere()
        {
            Begin(KeeperPart.Crown, new Vector2(0f, -5f), new Vector2(3f, -5f));
            _brain.SkipTo(KeeperPart.Crown, fewer: 1);
            Tick();
            _brain.Strike(0, _brain.Forward, false, 9000f, out _);
            Until(() => _brain.HasMan && _brain.ManCrawled > 1f, 26f, "he crawls");
            for (int i = 0; i < 2; i++)
            {
                _brain.Strike(0, _brain.Forward, false, 90000f, out _);
                Until(() => _brain.Act != KeeperAct.Open && _brain.Act != KeeperAct.Rouse, 9f, "on");
            }

            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Falling));
            Vector2 man = _brain.Man;
            Until(() => _brain.Stage == KeeperStage.Over, 9f, "over");
            Assert.That((_brain.Man - man).magnitude, Is.LessThan(0.05f));
            Assert.That(_brain.ManTime, Is.GreaterThan(_brain.ManLies + KeeperMoves.LieDown), "And lies on his face when they look");
        }

        [Test]
        public void BeatenLongAgo_HeLiesThere()
        {
            _brain = new KeeperBrain(_config, Radius);
            Come(new[] { new Vector2(0f, -10f) });
            _brain.StayBeaten();
            Tick();
            Assert.That(_brain.HasBurst && _brain.HasMan);
            Assert.That(_brain.ManLamp + _brain.LampsTurned, Is.Zero);
            Assert.That(_brain.ManTime, Is.GreaterThan(_brain.ManLies + KeeperMoves.LieDown));
        }

        [Test]
        public void TheyTryAgain_WhereTheyWere([Values] KeeperPart part)
        {
            _brain = new KeeperBrain(_config, Radius);
            Come(new[] { new Vector2(0f, -10f) });
            _brain.Begin(again: true, part);
            Tick();
            Assert.That(_brain.Stage, Is.EqualTo(KeeperStage.Fight));
            Assert.That(_brain.Part, Is.EqualTo(part));
            Assert.That(_brain.Pieces, Is.EqualTo(KeeperBrain.AllPieces - 2 * (int)part));
            Assert.That(_brain.HasMan, Is.EqualTo(part == KeeperPart.Echo));
        }

        // ---- What must never happen -----------------------------------------------------------------------------------------

        /// <summary>D48: whoever only jumps on his head, one dive every 1.6 s each, needs minutes for a piece and pays for every blow.</summary>
        [Test]
        public void JumpingHeavies_AreNoWayToBeatHim([Values] KeeperPart part)
        {
            Begin(part, new Vector2(0f, 1f), new Vector2(1f, 1f));
            float next = 0f, cost = 0f;
            For(30f, () =>
            {
                next -= Step;
                if (next <= 0f && !_brain.IsOpen)
                {
                    next = 0.8f;
                    cost += _brain.Strike(0, -_brain.Forward, true, 18f, out _) == KeeperAnswer.Points ? _config.Points.Damage : 0f;
                }
            });
            Assert.That(_brain.Pieces, Is.GreaterThanOrEqualTo(KeeperBrain.AllPieces - 2 * (int)part - 1));
            Assert.That(cost, Is.GreaterThan(300f), "All of their health and more");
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
