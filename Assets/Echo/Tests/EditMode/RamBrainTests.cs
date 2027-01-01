using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Clockhorn Ram: where it goes, what it does and when it is open.</summary>
    public class RamBrainTests : RamFightTests
    {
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
            Vector2 at = new Vector2(-6f, 9f);
            System.Func<List<BossTarget>> far = () =>
            {
                // Whoever lets it come near gets its hooves instead.
                at = _brain.Phase == RamPhase.Stalk && (at - _brain.Position).magnitude < 7f ? new Vector2(-6f, _brain.Position.y > 0f ? -9f : 9f) : at;
                return Players(at);
            };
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

        [Test]
        public void OnItsPerch_ItStompsQuickerAndQuicker_AndThenTheSlopeBreaks()
        {
            List<BossTarget> two = Players(new Vector2(-6f, 2f), new Vector2(6f, 2f));
            Started(together: true);
            _brain.HealthLeft = 0.6f;
            Until(() => _brain.Phase == RamPhase.Above, two, 60f);
            _events.Clear();
            var stomps = new List<float>();
            var slides = new List<float>();
            for (float t = 0f; _brain.Phase == RamPhase.Above && t < 30f; t += Step)
            {
                Tick(two);
                stomps.AddRange(_brain.Events.Where(one => one.Kind == RamEventKind.PerchStomp).Select(_ => t));
                slides.AddRange(_brain.Events.Where(one => one.Kind == RamEventKind.SlideSent).Select(_ => t));
            }

            Assert.That(_events.Where(one => one.Kind == RamEventKind.PerchStomp).Select(one => one.Index), Is.EqualTo(Enumerable.Range(0, stomps.Count)));
            float[] first = stomps.Where(at => at < slides[0]).ToArray();
            Assert.That(first.Length, Is.InRange(5, 6));
            Assert.That(first[first.Length - 1] - first[0], Is.InRange(2.9f, 4f));
            for (int i = 2; i < first.Length; i++)
            {
                Assert.That(first[i] - first[i - 1], Is.LessThan(first[i - 1] - first[i - 2]), $"Stomp {i + 1}");
            }

            Assert.That(slides[0] - first[first.Length - 1], Is.InRange(0.3f, 0.7f));
            Assert.That(slides[0], Is.GreaterThan(_config.BoulderFall + _config.BoulderEvery * 2f + 1.4f), "Time to reach the lee of what came down.");
            Assert.That(slides.Count, Is.EqualTo(_config.Slides[0]));
            Assert.That(stomps.Count(at => at > slides[0] && at < slides[1]), Is.EqualTo(3), "Three more announce the next.");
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

        // ---- several attacks in a row (N351) ----------------------------------------------------------------------------------

        /// <summary>
        /// What it did between one opening and the next, each run by itself. None of it may come sooner than it always does, and it
        /// may run neither more nor less often than its horns clicked.
        /// </summary>
        List<List<string>> Rows(float seconds, System.Func<List<BossTarget>> players)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            RamPhase was = _brain.Phase;
            float since = 0f;
            int clicks = 0, runs = 0;
            bool open = _brain.IsOpen;
            for (float t = 0f; t < seconds; t += Step)
            {
                int before = _hits.Count;
                Tick(players());
                since += Step;
                foreach (RamEvent one in _brain.Events)
                {
                    switch (one.Kind)
                    {
                        case RamEventKind.Click:
                            clicks++;
                            break;
                        case RamEventKind.Launch:
                            Assert.That(since, Is.GreaterThan((was == RamPhase.Wind ? _brain.WindTime : _config.WheelTime) - 0.02f), $"{was}");
                            runs++;
                            row.Add("Run");
                            break;
                        case RamEventKind.Hooves:
                            Assert.That(since, Is.GreaterThan(24 / 30f - 0.02f));
                            break;
                    }
                }

                foreach (RamHit hit in _hits.Skip(before).Where(hit => hit.Blow == RamBlow.Sweep || hit.Blow == RamBlow.Kick))
                {
                    Assert.That(since, Is.GreaterThan((hit.Blow == RamBlow.Sweep ? 17 / 30f : 16 / 30f) - 0.02f), $"{hit.Blow}");
                }

                if (_brain.Phase != was)
                {
                    if (was == RamPhase.Drive && (_brain.Phase == RamPhase.Shift || _brain.Phase == RamPhase.Skid))
                    {
                        Assert.That(runs, Is.EqualTo(clicks), "Its horns say how many runs are to come.");
                    }

                    was = _brain.Phase;
                    since = 0f;
                    if (was == RamPhase.Wind)
                    {
                        Assert.That(row.LastOrDefault(), Is.Not.EqualTo("Run"), "No more runs follow those its horns have told.");
                        clicks = runs = 0;
                    }
                    else if (was == RamPhase.Stamp || was == RamPhase.Sweep || was == RamPhase.Kick || was == RamPhase.Gale)
                    {
                        row.Add(was.ToString());
                    }
                }

                if (_brain.IsOpen && !open)
                {
                    rows.Add(row);
                    row = new List<string>();
                }

                open = _brain.IsOpen;
            }

            return rows;
        }

        static string Told(IEnumerable<List<string>> rows) => string.Join(" | ", rows.Select(row => string.Join(" ", row)));

        [Test]
        public void InRowsOfThree_ItAttacksThreeTimes_BeforeItStandsOpen()
        {
            Started();
            InRows(of: 3);
            List<List<string>> rows = Rows(90f, () => Before());
            Assert.That(rows.Count, Is.GreaterThan(5));
            Assert.That(rows.All(row => row.Count == 3), Is.True, Told(rows));
            Assert.That(rows.All(row => row[0] != row[1] && row[1] != row[2]), Is.True, "Its horns and its hooves take turns. " + Told(rows));
        }

        [Test]
        public void AfterARow_ItIsOpenForLonger_AndNotBefore()
        {
            Started();
            InRows(of: 3);
            Until(() => _brain.IsOpen, () => Before());
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Pant), "Neither its horns nor its hooves leave an opening of their own.");
            float held = _brain.PhaseTime;
            Until(() => _brain.Phase != RamPhase.Pant, () => { held += Step; return Before(); });
            Assert.That(held, Is.EqualTo(_config.SkidOpen * 1.4f).Within(0.05f));
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stalk));
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void InARow_ItsHornsStayTrue_AndItNeverGetsLongerThanFive()
        {
            Started(together: true);
            InRows(of: 5);
            List<BossTarget> two = Players(new Vector2(-11f, 6f), new Vector2(11f, 6f));
            List<List<string>> rows = Rows(150f, () => two);
            Assert.That(rows.Max(row => row.Count), Is.EqualTo(5), Told(rows));
            Assert.That(rows.Any(row => row.Contains("Run") && row.Distinct().Count() > 1), Is.True, "Something else follows its runs. " + Told(rows));
        }

        [Test]
        public void AParryThatFellsIt_EndsTheRow_AndItKneelsAsLongAsEver()
        {
            Started();
            InRows(of: 5);
            Until(() => _brain.Phase == RamPhase.Sweep && _brain.PhaseTime > 1.3f, () => Before());
            Assert.That(_brain.Chain.GoesOn, Is.True);
            _brain.Parried();
            Assert.That(_brain.IsOpen, Is.True);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            float held = 0f;
            Until(() => _brain.Phase != RamPhase.Reel, () => { held += Step; return Before(); });
            Assert.That(held, Is.EqualTo(_config.ReelOpen).Within(0.05f));
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stalk));
        }

        [Test]
        public void AWall_EndsTheRow_AndHoldsItAsLongAsEver()
        {
            Started();
            InRows(of: 5);
            List<BossTarget> Behind() => Players(_court.Centre(2) + (_court.Centre(2) - _brain.Position).normalized * 2.6f);
            Until(() => _brain.Phase == RamPhase.Jam, Behind);
            Assert.That(_brain.Chain.GoesOn, Is.False);
            float held = 0f;
            Until(() => _brain.Phase != RamPhase.Jam, () => { held += Step; return Behind(); });
            Assert.That(held, Is.EqualTo(_config.JamOpen).Within(0.05f));
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stalk));
        }

        [Test]
        public void ANewPart_EndsTheRow_AndItLeavesForTheSlope()
        {
            Started();
            InRows(of: 5);
            Until(() => _brain.Phase == RamPhase.Shift, () => Before());
            _brain.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() =>
            {
                Assert.That(_brain.IsOpen, Is.False, "No blow would count any more.");
                return _brain.Phase == RamPhase.Leave;
            }, () => Before(), 2f);
            Assert.That(_brain.Chain.GoesOn, Is.False);
        }

        [Test]
        public void WithoutRows_EveryAttackStandsAlone()
        {
            Started(together: true);
            List<BossTarget> two = Players(new Vector2(-11f, 6f), new Vector2(11f, 6f));
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(two);
                Assert.That(_brain.Phase == RamPhase.Shift || _brain.Phase == RamPhase.Pant || _brain.Chain.GoesOn, Is.False, $"{_brain.Phase}");
            }

            Assert.That(_brain.SkidFor, Is.EqualTo(_config.SkidOpen));
        }

        /// <summary>It sweeps within a row, and the row goes on after it.</summary>
        void SweepsInARow()
        {
            InRows(of: 5);
            Until(() => _brain.Phase == RamPhase.Sweep && _brain.Chain.GoesOn, () => Before(), 60f);
        }

        [Test]
        public void AfterItsHorns_WhoStaysGetsItsHooves_AndWhoLeavesIsRunOver()
        {
            Started();
            SweepsInARow();
            Until(() => _brain.Phase != RamPhase.Sweep && _brain.Phase != RamPhase.Shift, () => Before(), 5f);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stamp));

            Another(seed: 5);
            Started();
            SweepsInARow();
            Until(() => _brain.Phase == RamPhase.Shift, () => Before(), 5f);
            Vector2 away = _brain.Position.magnitude > 1f ? -_brain.Position.normalized : _brain.Forward, at = _brain.Position + away * 7f;
            Until(() => _brain.Phase != RamPhase.Shift, Players(at), 5f);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Wind));
        }

        // ---- it sees them (N408, N416) ------------------------------------------------------------------------------------------

        [Test]
        public void AsItRises_ItTurnsToWhoeverIsNearest()
        {
            List<BossTarget> two = Players(new Vector2(9f, -4f), new Vector2(-12f, 9f));
            Started(together: true);
            Until(() => _brain.PhaseTime >= RamBrain.RiseTime / 3f - 0.05f, two);
            Assert.That(_brain.Heading, Is.EqualTo(180f), "First it shakes off the snow.");
            float before = _brain.Heading, fastest = 0f;
            Until(() =>
            {
                fastest = Mathf.Max(fastest, Mathf.Abs(Mathf.DeltaAngle(before, _brain.Heading)) / Step);
                before = _brain.Heading;
                return _brain.PhaseTime >= RamBrain.RiseTime - 0.1f;
            }, two);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Rise));
            Assert.That(Vector2.Angle(_brain.Forward, new Vector2(9f, -4f)), Is.LessThan(2f));
            Assert.That(fastest, Is.LessThan(150f), "Softly.");
        }

        [Test]
        public void WhoDrinksNearIt_IsAnsweredAboutEveryOtherTime_AndWhoDrinksFarAwayIsNot()
        {
            int answered = 0, far = 0;
            const int Times = 60;
            for (int i = 0; i < Times * 2; i++)
            {
                bool near = i < Times;
                Vector2 at = near ? new Vector2(1f, -9f) : new Vector2(0f, -Radius + 0.4f);
                Another(seed: i + 1);
                Started();
                Until(() => _brain.Phase == RamPhase.Stalk, Players(at));
                var drinks = new List<BossTarget> { new BossTarget(0, At(at), alive: true, drinking: true) };
                for (int step = 0; step < 6; step++)
                {
                    Tick(drinks);
                }

                bool goes = _brain.Phase == RamPhase.Wind;
                answered += near && goes ? 1 : 0;
                far += !near && goes ? 1 : 0;
            }

            Assert.That(answered, Is.InRange(Times * 0.3f, Times * 0.7f));
            Assert.That(far, Is.Zero);
        }

        // ---- what it can't be done with -------------------------------------------------------------------------------------------

        [Test]
        public void OneOpening_CostsItOnlyAShare_ThenItTearsItselfLoose()
        {
            _config.Stages = new[] { 0.3f };
            Started();
            Until(() => _brain.Phase == RamPhase.Stalk, () => Before(8f));
            Assert.That(_brain.GivesWay(), Is.True);
            _brain.Lost(1f - _config.OpeningMost + 0.02f);
            Assert.That(_brain.IsOpen, Is.True);
            _brain.Lost(1f - _config.OpeningMost - 0.01f);
            Assert.That(_brain.IsOpen, Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Shrug));
            _events.Clear();
            Tick(Before(8f));
            Assert.That(_events.Count(one => one.Kind == RamEventKind.TornLoose), Is.EqualTo(1), "One sees it.");
            float held = 0f;
            Until(() => _brain.Phase != RamPhase.Shrug, () => { held += Step; return Before(8f); });
            Assert.That(held, Is.EqualTo(_config.ShrugTime).Within(0.05f));
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Stalk));
        }

        [Test]
        public void NoPartOfTheFight_CanBeSkipped()
        {
            List<BossTarget> one = Players(new Vector2(-6f, 9f));
            Started();
            float left = 0.8f - _brain.Allows(0.8f, 0.5f);
            Assert.That(left, Is.EqualTo(_config.Stages[0]).Within(0.002f));
            Assert.That(_brain.Allows(left, 0.5f), Is.Zero, "Not beyond it until the avalanche has been.");
            Assert.That(_brain.Allows(0.9f, 0.1f), Is.EqualTo(0.1f), "Otherwise all of it.");
            _brain.Lost(left);
            Until(() => _brain.Phase == RamPhase.Above, one, 60f);
            Until(() => _brain.Phase == RamPhase.Stalk, one);
            Assert.That(left - _brain.Allows(left, 0.5f), Is.EqualTo(_config.Stages[1]).Within(0.002f));
        }

        [Test]
        public void EnoughEchoes_BringItToItsKnees_ButNotWhileItRunsOrClimbs()
        {
            List<BossTarget> one = Players(new Vector2(-6f, 9f));
            foreach (RamPhase phase in new[] { RamPhase.Stalk, RamPhase.Wind, RamPhase.Sweep, RamPhase.Stamp, RamPhase.Gale })
            {
                Another(seed: 5);
                Started();
                Until(() => _brain.Phase == phase, one, 90f);
                Assert.That(_brain.GivesWay(), Is.True, $"{phase}");
                Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Reel));
                Assert.That(_brain.IsOpen, Is.True);
                Assert.That(_brain.GivesWay(), Is.False, "It is open already.");
            }

            Another(seed: 5);
            Assert.That(_brain.GivesWay(), Is.False);
            Started();
            _brain.HealthLeft = 0.6f;
            var refused = new HashSet<RamPhase> { RamPhase.Rise, RamPhase.Drive, RamPhase.Leave, RamPhase.Above, RamPhase.Return };
            var seen = new HashSet<RamPhase>();
            Until(() =>
            {
                if (refused.Contains(_brain.Phase))
                {
                    seen.Add(_brain.Phase);
                    Assert.That(_brain.GivesWay(), Is.False, $"{_brain.Phase}");
                }

                return _brain.Avalanches == 1 && _brain.Phase == RamPhase.Drive;
            }, one, 90f);
            Assert.That(seen, Is.EquivalentTo(refused));
        }

        [Test]
        public void AnEchoOfThePlayers_CountsWhereSwordsOnlyRing()
        {
            List<BossTarget> far = Players(new Vector2(-6f, 9f));
            Started();
            Until(() => _brain.Phase == RamPhase.Drive, far);
            Assert.That(_brain.Share(_brain.Forward, false), Is.Zero);
            Assert.That(_brain.Share(_brain.Forward, false, echo: true), Is.EqualTo(1f), "Even as it runs, and from the front.");
            Assert.That(_brain.Share(_brain.Forward, true, echo: true), Is.EqualTo(1f));
        }

        // ---- habits (N416) --------------------------------------------------------------------------------------------------------

        [Test]
        public void FromTheSecondPartOn_ItHoldsSomeSweepsBack_AndItsSignKnows([Values(true, false)] bool holds)
        {
            _config.HoldChance = holds ? 1f : 0f;
            _brain.Tricks = 1f;
            InPart(1, () => Before());
            Until(() => _brain.Phase == RamPhase.Sweep, () => Before(), 90f);
            _hits.Clear();
            float took = 0f, said = -1f;
            int blows = 0;
            Vector2 at = _brain.Position + _brain.Forward * 3f;
            Until(() =>
            {
                foreach (RamHit hit in _hits.Where(hit => hit.Blow == RamBlow.Sweep))
                {
                    blows++;
                    Assert.That(said, Is.InRange(0f, 0.06f), "The sign runs out as the blow lands.");
                }

                _hits.Clear();
                said = _brain.TimeToHorns(At(at));
                return _brain.Phase != RamPhase.Sweep;
            }, () => { took += Step; return Players(at); }, 5f);
            Assert.That(blows, Is.EqualTo(2));
            Assert.That(took, Is.EqualTo(64 / 30f + (holds ? _config.HoldTime : 0f)).Within(0.05f));
        }

        [Test]
        public void ItsWindUps_AreSaidForWhatMakesItFaster()
        {
            List<BossTarget> one = Players(new Vector2(-6f, 9f));
            Started();
            Until(() => _brain.Phase == RamPhase.Stalk, one);
            Assert.That(_brain.Tell, Is.Zero);
            Until(() => _brain.Phase == RamPhase.Wind, one);
            Assert.That(_brain.Tell, Is.EqualTo(_brain.WindTime));
            Until(() => _brain.Phase == RamPhase.Sweep, one, 90f);
            Assert.That(_brain.Tell, Is.EqualTo(17 / 30f));
        }

        // ---- the snow beside its line, in the last part ---------------------------------------------------------------------------------

        [Test]
        public void TheSnowItThrowsUp_ReachesWhoStandsCloseBesideItsLine_AndNobodyElse()
        {
            var furrow = new RamFurrow(_config, _court);
            var players = new List<BossTarget>
            {
                new BossTarget(0, new Vector3(-4f + 2.6f, 0f, 0f), true),
                new BossTarget(1, new Vector3(-4f - 2.6f, 1f, 0f), true), // in the air
                new BossTarget(2, new Vector3(-4f + 4.2f, 0f, -2f), true),
                new BossTarget(3, new Vector3(-4f - 2.2f, 0f, 2f), true), // its horns have had this one
                new BossTarget(4, new Vector3(-4f + 2.6f, 0f, 30f), true), // it never gets that far
            };
            var spared = new HashSet<int> { 3 };
            var hits = new List<RamHit>();
            furrow.Begin(new Vector2(-4f, -8f), Vector2.up);
            float passed = -1f, struck = -1f;
            for (float t = 0f; t < 2f; t += Step)
            {
                if (t < 0.8f)
                {
                    furrow.Grow(_config.RunSpeed * Step);
                    passed = passed < 0f && t * _config.RunSpeed > 8f ? t : passed;
                }
                else
                {
                    furrow.End();
                }

                furrow.Tick(Step, 0f, players, spared, hits);
                struck = struck < 0f && hits.Count > 0 ? t : struck;
            }

            Assert.That(hits.Select(hit => hit.Id), Is.EqualTo(new[] { 0 }));
            Assert.That(hits[0].Blow, Is.EqualTo(RamBlow.Furrow));
            Assert.That(struck, Is.GreaterThan(passed), "It comes after the ram.");
            Assert.That(furrow.Flies, Is.False);
        }

        [Test]
        public void OnlyInTheLastPart_ItsRunsThrowUpSnow([Values(1, 2)] int part)
        {
            List<BossTarget> one = Players(new Vector2(-6f, 9f));
            InPart(part, () => one);
            Until(() => _brain.Phase == RamPhase.Drive, one, 90f);
            Assert.That(_brain.Furrow.Flies, Is.EqualTo(part == 2));
        }
    }
}
