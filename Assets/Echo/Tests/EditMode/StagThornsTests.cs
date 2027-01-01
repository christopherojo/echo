using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The brambles the Belfry Stag calls out of the earth (N409).</summary>
    public partial class StagBrainTests
    {
        IEnumerable<StagThorns.Bramble> Brambles(ThornKind kind) => Enumerable.Range(0, StagThorns.Most).Select(i => _brain.Thorns[i]).Where(one => one.Used && one.Kind == kind);

        /// <summary>Only the thorns go on. Whom they tore, and when.</summary>
        List<(float At, int Id)> Torn(float seconds, System.Func<float, List<BossTarget>> players)
        {
            var torn = new List<(float, int)>();
            for (float t = 0f; t < seconds; t += Step)
            {
                torn.AddRange(_brain.Thorns.Tick(Step, players(t), null).Where(hit => hit.Blow == StagBlow.Thorn).Select(hit => (t, hit.Id)));
            }

            return torn;
        }

        [Test]
        public void AFurrow_RunsAfterWhoeverItIsFor_AndAJumpIsAnAnswer([Values(false, true)] bool inTheAir)
        {
            Build(posts: false);
            _brain.Thorns.Sow(new Vector2(0f, -4f), Vector2.up, 0);
            var players = new List<BossTarget> { new BossTarget(0, new Vector3(3f, inTheAir ? _config.FurrowTall + 0.1f : 0f, 4f), true) };
            List<(float At, int Id)> torn = Torn(1.6f, _ => players);
            Assert.AreEqual(inTheAir ? 0 : 1, torn.Count);
        }

        [Test]
        public void AFurrow_StopsAtAPost()
        {
            Vector2 post = Posts[0];
            _brain.Thorns.Sow(new Vector2(post.x, -2f), Vector2.up, 0);
            List<BossTarget> behind = Players(post + Vector2.up * 4f);
            for (float t = 0f; t < 2f; t += Step)
            {
                Assert.IsEmpty(_brain.Thorns.Tick(Step, behind, null));
                Assert.IsTrue(Brambles(ThornKind.Furrow).All(one => one.At.y < post.y));
            }

            Assert.AreEqual(0, _brain.Thorns.Running);
        }

        [Test]
        public void TheRing_LeavesAWayOut_AndFillsUpOnlyAfterAWhile()
        {
            Build(posts: false);
            float fills = _config.SnareWarning + _config.SnareCloses + _config.SnareFills;
            _brain.Thorns.Close(Vector2.zero, Vector2.up);
            List<(float At, int Id)> torn = Torn(4f, t => Players(Vector2.zero, Vector2.up * Mathf.Max(0f, (t - 0.8f) * 7f), Vector2.down * _config.SnareRadius));
            Assert.That(torn.First(one => one.Id == 0).At, Is.EqualTo(fills).Within(0.05f), "Whoever stays in it is torn in the end.");
            Assert.IsFalse(torn.Any(one => one.Id == 1), "Whoever takes the gap gets away.");
            Assert.That(torn.First(one => one.Id == 2).At, Is.EqualTo(_config.SnareWarning).Within(0.05f), "The earth heaves first.");
            Assert.AreEqual(0, _brain.Thorns.CountOf(ThornKind.Ring), "It doesn't stand for ever.");
        }

        [Test]
        public void AHeavyBlow_CutsTheRingOpen()
        {
            Build(posts: false);
            _brain.Thorns.Close(Vector2.zero, Vector2.up);
            Torn(_config.SnareWarning + _config.SnareCloses + 0.05f, _ => Players(Vector2.zero));
            Assert.Greater(_brain.Thorns.Cut(Vector2.down * _config.SnareRadius), 1);
            Assert.IsEmpty(Torn(0.6f, _ => Players(Vector2.down * _config.SnareRadius)));
        }

        [Test]
        public void TheSnare_AlwaysHasAWayOut([Values(0, 1, 2)] int place)
        {
            var at = new[] { new Vector2(0f, -12.5f), new Vector2(5.4f, 8.6f), new Vector2(-9f, 3f) }[place];
            After(1, () => Players(at));
            Until(() => _brain.Events.Any(one => one.Kind == StagEventKind.Dug), Players(at), 90f);
            List<StagThorns.Bramble> ring = Brambles(ThornKind.Ring).ToList();
            Assert.Greater(ring.Count, 6);
            Vector2 centre = _court.Inside(at, _config.SnareRadius * 0.75f);
            bool IsFree(Vector2 way) => Enumerable.Range(0, 21).Select(i => centre + way * (i * 0.2f)).All(on => on.magnitude < Radius - 0.4f
                && ring.All(one => (one.At - on).magnitude > one.Radius) && Enumerable.Range(0, Posts.Length).All(i => !_court.IsStanding(i) || (Posts[i] - on).magnitude > 0.56f + 0.35f));
            Assert.IsTrue(Enumerable.Range(0, 72).Any(i => IsFree(new Vector2(Mathf.Sin(i * 0.0873f), Mathf.Cos(i * 0.0873f)))), $"No way out from {centre}.");
        }

        [Test]
        public void OnlyInItsLastPart_ARunLeavesAHedge_AndThereIsAWayRoundItEverywhere([Values(1, 2)] int peals)
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(-9f, -7f), new Vector2(9f, -7f));
            After(peals, () => players);
            int most = 0;
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(players);
                most = Mathf.Max(most, _brain.Thorns.Hedges);
                foreach (StagThorns.Bramble one in Brambles(ThornKind.Hedge))
                {
                    Assert.LessOrEqual(one.At.magnitude, Radius - _config.HedgeKeep + 0.01f);
                    Assert.GreaterOrEqual(one.Warning, 0.6f);
                }
            }

            Assert.LessOrEqual(most, _config.Hedges[peals]);
            Assert.AreEqual(_config.Hedges[peals] > 0, most > 0);
        }

        [Test]
        public void ARunThroughAHedge_TearsAHoleIntoIt()
        {
            Build(posts: false);
            _brain.Thorns.Plant(2);
            for (float x = -5f; x < 5f; x += 0.5f)
            {
                _brain.Thorns.Trail(new Vector2(x, 0f), Vector2.right, 0.5f);
            }

            Torn(_config.HedgeWarning + 0.1f, _ => Players(new Vector2(0f, 12f)));
            int stood = _brain.Thorns.CountOf(ThornKind.Hedge);
            Assert.Greater(stood, 8);
            _brain.Thorns.Trample(new Vector2(0f, -4f), Vector2.up, _config.RunHalfWidth, _config.RunReach);
            int stands = _brain.Thorns.CountOf(ThornKind.Hedge);
            Assert.That(stands, Is.InRange(stood - 6, stood - 3));
            Assert.IsFalse(Brambles(ThornKind.Hedge).Any(one => one.IsUp && Mathf.Abs(one.At.x) < _config.RunHalfWidth - 0.01f));
        }

        [Test]
        public void WhoeverClingsToItsSide_IsTornAsItsHoovesComeDown()
        {
            Build(posts: false);
            _brain.Begin();
            System.Func<List<BossTarget>> beside = () => Players(_court.Inside(_brain.Position + Vector2.Perpendicular(_brain.Forward) * 2.5f, 0.4f));
            Until(() => _brain.Thorns.CountOf(ThornKind.Guard) > 0, beside, 20f);
            Assert.AreEqual(StagPhase.Slam, _brain.Phase);
            foreach (StagThorns.Bramble one in Brambles(ThornKind.Guard))
            {
                Assert.GreaterOrEqual(one.Warning, 0.6f);
                Assert.Greater(Vector2.Angle(_brain.Forward, one.At - _brain.Position), _config.GuardFrom - 1f, "Before it only its hooves come down.");
            }

            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Thorn), beside, 1f);
            Assert.That(_brain.PhaseTime, Is.EqualTo(StagBrain.SlamAt).Within(0.05f));
        }

        [Test]
        public void ItSowsOnlyForSomebodyFarOff_AndItsRackIsSeenToComeFirst()
        {
            Build(posts: false);
            _brain.Begin();
            System.Func<List<BossTarget>> players = Wanderer();
            int sown = 0;
            for (float t = 0f; t < 120f; t += Step)
            {
                Tick(players());
                foreach (StagEvent one in _brain.Events.Where(one => one.Kind == StagEventKind.Sown))
                {
                    sown++;
                    Assert.AreEqual(StagAttack.Sow, _brain.Attack);
                    Assert.Greater(_brain.PhaseTime, 0.6f);
                }
            }

            Assert.Greater(sown, 0);
        }
    }
}
