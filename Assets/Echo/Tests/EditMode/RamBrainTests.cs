using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Clockhorn Ram in a round court round the origin, as large as in the scene, with walls like the scene's.</summary>
    public class RamBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 16.7f;

        RamConfig _config;
        RamCourt _court;
        RamBrain _brain;
        readonly List<RamHit> _hits = new List<RamHit>();
        readonly List<RamEvent> _events = new List<RamEvent>();
        int _snowed;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<RamConfig>();
            _court = new RamCourt(Vector2.zero, Radius, new[] { new Vector2(-9f, -4.6f), new Vector2(9.6f, -5.8f), new Vector2(0.6f, 8f) }, new[] { 2.7f, 2.7f, 2.7f }, new[] { 12f, -14f, 3f });
            _brain = new RamBrain(_config, _court, new Vector2(0f, 22.4f), 9f);
            _hits.Clear();
            _events.Clear();
            _snowed = 0;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
            _snowed += _brain.TickSlides(Step, players).Count;
        }

        void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 40f)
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

        void Until(System.Func<bool> so, List<BossTarget> players, float longest = 40f) => Until(so, () => players, longest);

        void Started(bool together = false)
        {
            _brain.Together = together;
            _brain.HealthLeft = 1f;
            _brain.Begin();
        }

        // ---- the court --------------------------------------------------------------------------------------------------

        [Test]
        public void AWall_StopsWhatRunsIntoIt_AndSheltersOnlyBehindIt()
        {
            Assert.That(_court.Ahead(new Vector2(0.6f, -6f), Vector2.up, 1f, 30f, out float distance), Is.EqualTo(2));
            Assert.That(distance, Is.EqualTo(14f).Within(0.1f));
            Assert.That(_court.Ahead(new Vector2(0.6f, 10f), Vector2.up, 1f, 30f, out _), Is.EqualTo(-1), "It is behind.");
            Assert.That(_court.Shelter(new Vector2(0.6f, 6.5f), 3.2f, 0.25f), Is.EqualTo(2));
            Assert.That(_court.Shelter(new Vector2(0.6f, 9.5f), 3.2f, 0.25f), Is.EqualTo(-1), "On the side the avalanche comes from.");
            Assert.That(_court.Shelter(new Vector2(0.6f, 4.0f), 3.2f, 0.25f), Is.EqualTo(-1), "Too far behind.");
            Assert.That(_court.Shelter(new Vector2(3.4f, 6.5f), 3.2f, 0.25f), Is.EqualTo(-1), "Beside it.");
            Assert.That(_court.Between(new Vector2(0f, 6f), new Vector2(1f, 10f)), Is.True);
            _court.Break(2);
            Assert.That(_court.Between(new Vector2(0f, 6f), new Vector2(1f, 10f)), Is.False);
            Assert.That(_court.Shelter(new Vector2(0.6f, 6.5f), 3.2f, 0.25f), Is.EqualTo(-1));
        }

        [Test]
        public void TheEdge_IsAsFarAsItLooks()
        {
            Assert.That(_court.ToEdge(new Vector2(0f, 5f), Vector2.up, 3f), Is.EqualTo(Radius - 8f).Within(0.001f));
            Assert.That(_court.ToEdge(new Vector2(0f, 5f), Vector2.down, 3f), Is.EqualTo(Radius + 2f).Within(0.001f));
            Assert.That(_court.Inside(new Vector2(40f, 0f), 3f).x, Is.EqualTo(Radius - 3f).Within(0.001f));
        }

        // ---- running ----------------------------------------------------------------------------------------------------

        [Test]
        public void ItRuns_AsOftenAsItsHornsClicked()
        {
            Started();
            List<BossTarget> far = Players(new Vector2(-6f, 9f));
            foreach (int stage in new[] { 0, 1, 2 })
            {
                _brain.HealthLeft = new[] { 1f, 0.5f, 0.2f }[stage];
                Until(() => _brain.Avalanches == stage && _brain.Phase == RamPhase.Stalk, far, 60f);
                _events.Clear();
                Until(() => _brain.Phase == RamPhase.Drive, far, 60f);
                int clicks = _events.Count(one => one.Kind == RamEventKind.Click);
                Until(() => _brain.IsOpen, far, 20f);
                Assert.That(clicks, Is.EqualTo(stage + 1));
                Assert.That(_events.Count(one => one.Kind == RamEventKind.Launch), Is.EqualTo(_brain.Jams > 0 && _brain.Phase == RamPhase.Jam ? Mathf.Min(clicks, _events.Count(one => one.Kind == RamEventKind.Launch)) : clicks));
                Until(() => !_brain.IsOpen, far);
            }
        }

        [Test]
        public void AgainstTwo_ItRunsAtOneAfterTheOther()
        {
            Started(together: true);
            List<BossTarget> two = Players(new Vector2(-11f, 6f), new Vector2(11f, 6f));
            Until(() => _brain.Phase == RamPhase.Drive, two);
            int first = _brain.TargetId;
            Assert.That(_brain.Runs, Is.EqualTo(2));
            Until(() => _brain.Phase == RamPhase.Wheel, two);
            Assert.That(_brain.TargetId, Is.Not.EqualTo(first));
        }

        [Test]
        public void WhoStandsStill_IsRunOver_AndWhoStepsAside_IsNot()
        {
            Started();
            Vector2 at = new Vector2(-2f, -9f);
            Until(() => _brain.Phase == RamPhase.Drive, () => Players(at));
            Until(() => _brain.IsOpen, () => Players(at));
            Assert.That(_hits.Count(hit => hit.Blow == RamBlow.Run), Is.EqualTo(1));

            _brain.Reset();
            _hits.Clear();
            Started();
            at = new Vector2(-2f, -9f);
            Until(() => _brain.Phase == RamPhase.Wind && _brain.PhaseTime > _brain.WindTime - _config.AimLock, () => Players(at));
            Vector2 aside = new Vector2(_brain.Forward.y, -_brain.Forward.x);
            Until(() => _brain.IsOpen, () => Players(at += aside * (7f * Step)));
            Assert.That(_hits, Is.Empty, "Seven metres a second is enough once it no longer aims.");
        }

        [Test]
        public void AWallInItsWay_HoldsItsHorns_AndBreaks()
        {
            Started();
            var behind = new Vector2(0.6f, 11f);
            Until(() => _brain.Phase == RamPhase.Jam, Players(behind), 90f);
            Assert.That(_court.IsStanding(2), Is.False);
            Assert.That(_events.Any(one => one.Kind == RamEventKind.WallBroken && one.Index == 2), Is.True);
            Assert.That(_hits.Any(hit => hit.Blow == RamBlow.Run), Is.False, "The wall took it.");
            Assert.That(_brain.Share(_brain.Forward, false), Is.EqualTo(_config.JamShare), "Stuck, it is open on every side.");
            float open = 0f;
            Until(() =>
            {
                open += Step;
                return !_brain.IsOpen;
            }, Players(behind));
            Assert.That(open, Is.EqualTo(_config.JamOpen).Within(0.05f));
        }

        // ---- swords -------------------------------------------------------------------------------------------------------

        [Test]
        public void BlowsFromTheFront_AndSmashesFromAbove_OnlyRing()
        {
            Started();
            List<BossTarget> far = Players(new Vector2(-6f, 9f));
            Until(() => _brain.Phase == RamPhase.Stalk, far);
            Vector2 ahead = _brain.Forward, right = new Vector2(ahead.y, -ahead.x);
            Assert.That(_brain.Share(ahead, false), Is.Zero);
            Assert.That(_brain.Share(right, false), Is.EqualTo(_config.FlankShare));
            Assert.That(_brain.Share(-ahead, false), Is.EqualTo(_config.FlankShare));
            Assert.That(_brain.Share(right, true), Is.Zero, "The jumping smash is no answer to it.");
            Until(() => _brain.Phase == RamPhase.Skid && _brain.IsOpen, far);
            Assert.That(_brain.Share(ahead, true), Is.EqualTo(1f));
        }

        [Test]
        public void ItAnswers_WhoeverCutsAtItTooLong()
        {
            Started();
            Until(() => _brain.Phase == RamPhase.Stalk, Players(new Vector2(-6f, 9f)));
            List<BossTarget> Behind() => Players(_brain.Position - _brain.Forward * 3f);
            _brain.Hurt(_config.Temper);
            Tick(Behind());
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Kick));
            Until(() => _hits.Any(hit => hit.Blow == RamBlow.Kick), Behind, 2f);

            Until(() => _brain.Phase == RamPhase.Stalk, Players(new Vector2(-6f, 9f)));
            List<BossTarget> Beside() => Players(_brain.Position + new Vector2(_brain.Forward.y, -_brain.Forward.x) * 1.6f);
            _brain.Hurt(_config.Temper);
            Tick(Beside());
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stamp));
            Until(() => _hits.Any(hit => hit.Blow == RamBlow.Stamp), Beside, 2f);
            Assert.That(_events.Any(one => one.Kind == RamEventKind.Hooves), Is.True);
        }

        [Test]
        public void ItsHorns_ReachWhoIsBeforeIt_WhenItSaidSo_AndAParryFellsIt()
        {
            Started();
            Vector2 At() => _brain.Position + _brain.Forward * 3.2f;
            Until(() => _brain.Phase == RamPhase.Sweep, () => Players(At()), 90f);
            _hits.Clear();
            Vector2 stands = At();
            float said = -1f, waited = 0f;
            Until(() =>
            {
                if (said < 0f && _brain.PhaseTime > 0.45f)
                {
                    said = _brain.TimeToHorns(new Vector3(stands.x, 0f, stands.y));
                }

                waited += said >= 0f ? Step : 0f;
                return _hits.Count > 0;
            }, () => Players(stands), 3f);
            Assert.That(_hits[0].Blow, Is.EqualTo(RamBlow.Sweep));
            Assert.That(said, Is.GreaterThan(0f));
            Assert.That(waited, Is.EqualTo(said).Within(0.1f));
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Sweep), "The first only holds it off (N305).");
            Assert.That(_brain.IsOpen, Is.False);
            Assert.That(_brain.Stops, Is.EqualTo(1));
            _hits.Clear();
            Until(() => _hits.Count > 0, () => Players(stands), 2f);
            Assert.That(_hits[0].Blow, Is.EqualTo(RamBlow.Sweep));
            _brain.Parried();
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Reel));
            Assert.That(_brain.IsOpen, Is.True);
        }

        [Test]
        public void ItSaysWhenItsRunAndItsHoovesArrive_AsBlowsNoParryHolds()
        {
            Started();
            var seen = new Dictionary<RamPhase, float>();
            var at = new Vector2(0f, -9f);
            float left = -1f;
            for (int i = 0; i < 60 * 60 && seen.Count < 2; i++)
            {
                _hits.Clear();
                Tick(Players(at));
                Vector3 place = new Vector3(at.x, 0f, at.y);
                Assert.That(_brain.TimeToHeavy(place) > 0f && _brain.TimeToHorns(place) > 0f, Is.False);
                RamHit hit = _hits.FirstOrDefault(one => one.Blow == RamBlow.Run || one.Blow == RamBlow.Stamp);
                if (_hits.Any(one => one.Blow == RamBlow.Run || one.Blow == RamBlow.Stamp))
                {
                    seen[hit.Blow == RamBlow.Run ? RamPhase.Drive : RamPhase.Stamp] = left;
                }

                left = _brain.TimeToHeavy(place);
            }

            Assert.That(seen.Keys, Is.EquivalentTo(new[] { RamPhase.Drive, RamPhase.Stamp }));
            Assert.That(seen.Values, Is.All.InRange(0f, 0.06f), "The sign runs out as the blow lands.");
        }

        // ---- the avalanche --------------------------------------------------------------------------------------------------

        [Test]
        public void AtTwoThirds_ItClimbsTheSlope_TheWallsStandAgain_AndTheSnowComes()
        {
            Started(together: true);
            // Avalanche sweeps downhill (north -> south), so shelter lies on the south side of wall 2 at y = 8.
            List<BossTarget> one = Players(new Vector2(0.6f, 6.4f));
            Until(() => _brain.Phase == RamPhase.Stalk, one);
            _court.Break(0);
            _brain.HealthLeft = 0.6f;
            Until(() => _brain.Phase == RamPhase.Above, one, 60f);
            Assert.That(_brain.Height, Is.EqualTo(9f).Within(0.01f));
            Assert.That(_brain.IsThere, Is.False);
            Until(() => _court.StandingWalls == 3, one, 4f);
            Assert.That(_events.Count(what => what.Kind == RamEventKind.SlideSent), Is.Zero, "The boulders are down before the snow comes.");
            Assert.That(_court.IsBoulder(0), Is.True, "What it broke comes back as a boulder.");
            _hits.Clear();
            Until(() => _brain.Phase == RamPhase.Return, one, 30f);
            Assert.That(_events.Count(what => what.Kind == RamEventKind.SlideSent), Is.EqualTo(_config.Slides[0]));
            Assert.That(_snowed, Is.GreaterThan(0), "One shelter does not last: whoever stays there is caught.");
            Until(() => _brain.Phase == RamPhase.Stalk, one, 5f);
            Assert.That(_brain.Avalanches, Is.EqualTo(1));
            Assert.That(_brain.Height, Is.Zero);
        }

        [Test]
        public void TheSnow_CatchesEachPlayerOnce_AndSparesWhoeverIsBehindAWall()
        {
            var slides = new SnowSlides(_config, _court);
            // Shelter lies downhill (south) of wall 2 (y = 8) and wall 0 (y = -4.6).
            List<BossTarget> players = Players(new Vector2(5f, 0f), new Vector2(0.6f, 6.4f), new Vector2(-9f, -6.6f));
            var struck = new List<int>();
            var fallen = new List<int>();
            slides.Send();
            for (float t = 0f; t < 8f; t += Step)
            {
                struck.AddRange(slides.Tick(Step, players));
                fallen.AddRange(slides.Broken);
            }

            Assert.That(struck, Is.EqualTo(new[] { 0 }));
            Assert.That(fallen, Is.EquivalentTo(new[] { 0, 2 }), "Two walls were used, so two fall: better to share one.");
            Assert.That(slides.Count, Is.Zero);
        }

        // ---- nobody is safe ---------------------------------------------------------------------------------------------------

        [Test]
        public void NoPlaceInTheCourt_IsSafeToStandIn([Values(false, true)] bool behindWalls)
        {
            var places = new List<Vector2>();
            if (behindWalls)
            {
                places.AddRange(new[] { new Vector2(0.6f, 9.4f), new Vector2(0.6f, 6.6f), new Vector2(-9f, -3.2f), new Vector2(-9f, -6f), new Vector2(9.6f, -4.4f), new Vector2(9.6f, -7.2f) });
            }
            else
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6f;
                    places.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Radius - 0.6f));
                    places.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 8f);
                }
            }

            foreach (Vector2 place in places)
            {
                _brain.Reset();
                Started();
                _hits.Clear();
                for (float t = 0f; t < 32f; t += Step)
                {
                    Tick(Players(place));
                }

                Assert.That(_hits.Count, Is.GreaterThanOrEqualTo(2), $"Standing at {place}");
            }
        }

        [Test]
        public void StayingRightBesideIt_IsNotSafeEither([Values(-1f, 1f)] float side)
        {
            Started();
            Until(() => _brain.Phase == RamPhase.Stalk, Players(new Vector2(-6f, 9f)));
            _hits.Clear();
            for (float t = 0f; t < 20f; t += Step)
            {
                Tick(Players(_brain.Position + new Vector2(_brain.Forward.y, -_brain.Forward.x) * (1.7f * side) - _brain.Forward * 0.6f));
            }

            Assert.That(_hits.Count, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void ItNeverStandsStill_NorLeavesTheCourt()
        {
            Started(together: true);
            float angle = 0f, still = 0f, longest = 0f;
            for (float t = 0f; t < 90f; t += Step)
            {
                angle += Step * 0.7f;
                Vector2 before = _brain.Position;
                float faced = _brain.Heading;
                Tick(Players(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 10f, new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * 6f));
                bool waits = _brain.Phase == RamPhase.Stalk && (_brain.Position - before).magnitude < 0.2f * Step && Mathf.Abs(Mathf.DeltaAngle(faced, _brain.Heading)) < 1f * Step;
                still = waits ? still + Step : 0f;
                longest = Mathf.Max(longest, still);
                Assert.That(_brain.Position.magnitude, Is.LessThan(Radius - _config.EdgeKeep + 0.01f));
            }

            Assert.That(longest, Is.LessThan(0.4f));
        }

        [Test]
        public void GoingOnInItsLastForm_ItGoesUpTheSlopeOnlyOnceMore()
        {
            _brain.GoOnFrom(1f);
            Assert.That(_brain.Avalanches, Is.Zero);
            _brain.GoOnFrom(_config.Stages[1]);
            Assert.That(_brain.Stage, Is.EqualTo(2));
            Assert.That(_brain.Avalanches, Is.EqualTo(1), "The one that ends the first form isn't played again.");
            _brain.Begin();
            List<BossTarget> far = Players(new Vector2(11f, -11f));
            Until(() => _brain.Phase == RamPhase.Above, far, 20f);
            Until(() => _brain.Avalanches == 2, far, 40f);
        }

        [Test]
        public void AfterAReset_ItLiesUnderTheSnowAgain()
        {
            Started(together: true);
            List<BossTarget> two = Players(new Vector2(-11f, 6f), new Vector2(11f, 6f));
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Avalanches == 1, two, 60f);
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Buried));
            Assert.That(_brain.Position, Is.EqualTo(Vector2.zero));
            Assert.That(_court.StandingWalls, Is.EqualTo(3));
            Assert.That(_brain.Slides.Count, Is.Zero);
            Assert.That(_brain.Avalanches, Is.Zero);
            _brain.Begin();
            _brain.Fold();
            _hits.Clear();
            for (float t = 0f; t < 5f; t += Step)
            {
                Tick(two);
            }

            Assert.That(_hits, Is.Empty);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Folded));
        }
    }
}
