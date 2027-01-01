using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Clockhorn Ram's echo: from the second part on, in every fight, and never at the same moment as the ram.</summary>
    public class RamEchoTests : RamFightTests
    {
        readonly List<BossTarget> _two = Players(new Vector2(-8f, 3f), new Vector2(8f, 1f));

        [Test]
        public void ItStepsOutAfterTheFirstAvalanche_AndRunsWithTheRamAtOnce()
        {
            _brain.Tricks = 1f;
            Started(together: true);
            Until(() => _brain.Phase == RamPhase.Stalk, _two);
            Assert.That(_brain.HasEcho, Is.False);
            _brain.HealthLeft = 0.5f;
            Until(() => _events.Any(one => one.Kind == RamEventKind.Landed), _two, 60f);
            Assert.That(_events.Any(one => one.Kind == RamEventKind.EchoRuns), Is.False);
            Assert.That(_brain.Phase, Is.EqualTo(RamPhase.Part), "The first thing it does down there.");
            Until(() => _events.Any(one => one.Kind == RamEventKind.EchoParted), _two, 1f);
            Assert.That(_brain.Echo.State, Is.EqualTo(RamEchoState.Stands));
            float stood = 0f, after = -1f;
            Until(() => _events.Any(one => one.Kind == RamEventKind.EchoRuns), () =>
            {
                stood += Step;
                after = _brain.Phase == RamPhase.Wind ? 0f : after >= 0f ? after + Step : after;
                return _two;
            }, 6f);
            Assert.That(stood, Is.GreaterThan(1.5f), "Everybody sees it before it does anything.");
            Assert.That(after, Is.InRange(_config.EchoLag - 0.05f, _config.EchoLag + 1.3f));
        }

        [Test]
        public void WithoutTricks_ThereIsNone()
        {
            InPart(2, () => _two, together: true);
            for (float t = 0f; t < 30f; t += Step)
            {
                Tick(_two);
            }

            Assert.That(_events.Any(one => one.Kind == RamEventKind.EchoParted || one.Kind == RamEventKind.EchoRuns), Is.False);
            Assert.That(_brain.Echo.State, Is.EqualTo(RamEchoState.Away));
        }

        [Test]
        public void ItComesAgainAndAgain_IsSeenBeforeItRuns_AndOnlyRunsWhatWasRun()
        {
            _brain.Tricks = 1f;
            InPart(1, () => _two, together: true);
            float seen = 0f;
            int runs = 0;
            var began = _events.Where(one => one.Kind == RamEventKind.Launch).Select(one => one.At).ToList();
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(_two);
                began.AddRange(_brain.Events.Where(one => one.Kind == RamEventKind.Launch).Select(one => one.At));
                seen = _brain.Echo.State == RamEchoState.Stands ? seen + Step : seen;
                if (_brain.Echo.State == RamEchoState.Stands && _brain.Echo.StateTime < Step * 1.5f)
                {
                    seen = 0f;
                    bool stepsOut = (_brain.Echo.Position - _brain.Position).magnitude < 2f;
                    Assert.That(stepsOut || began.Any(at => (at - _brain.Echo.Position).magnitude < 0.01f), Is.True, "It steps out of the ram, or stands where a run began.");
                }

                if (_brain.Events.Any(one => one.Kind == RamEventKind.EchoRuns))
                {
                    runs++;
                    Assert.That(seen, Is.GreaterThan(0.58f));
                }
            }

            Assert.That(runs, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void TheRamAndItsEcho_NeverStrikeTheSameOneAtTheSameMoment([Values(1, 2)] int players)
        {
            _brain.Tricks = 1f;
            List<BossTarget> party = players == 1 ? Players(new Vector2(-6f, 2f)) : _two;
            InPart(2, () => party, together: players > 1);
            var ram = new List<(int Id, float At)>();
            var echo = new List<(int Id, float At)>();
            for (float t = 0f; t < 120f; t += Step)
            {
                _hits.Clear();
                Tick(party);
                foreach (RamHit hit in _hits)
                {
                    switch (hit.Blow)
                    {
                        case RamBlow.Echo:
                            echo.Add((hit.Id, t));
                            break;
                        case RamBlow.Run:
                        case RamBlow.Stamp:
                        case RamBlow.Sweep:
                        case RamBlow.Kick:
                        case RamBlow.Blast:
                        case RamBlow.TollHorns:
                        case RamBlow.TollHooves:
                            ram.Add((hit.Id, t));
                            break;
                    }
                }
            }

            Assert.That(echo, Is.Not.Empty);
            foreach ((int Id, float At) one in echo)
            {
                Assert.That(ram.Any(blow => blow.Id == one.Id && Mathf.Abs(blow.At - one.At) < 0.25f), Is.False, $"{one.At:0.0} s");
            }
        }

        [Test]
        public void AWall_HoldsIt_AndStays()
        {
            var echo = new RamEcho(_config, _court);
            var hits = new List<RamHit>();
            var events = new List<RamEvent>();
            List<BossTarget> players = Players(new Vector2(0.6f, 3f), new Vector2(0.6f, 11f));
            echo.Stand(new Vector2(0.6f, -8f), new Vector2(0.6f, -8f), 0f, 0.7f);
            float waited = 0f;
            for (float t = 0f; t < 4f; t += Step)
            {
                echo.Tick(Step, players, null, hits, events);
                waited += echo.State == RamEchoState.Stands ? Step : 0f;
                Assert.That(echo.State == RamEchoState.Stands && hits.Count > 0, Is.False);
            }

            Assert.That(waited, Is.EqualTo(0.7f).Within(0.03f));
            Assert.That(hits.Select(hit => hit.Id), Is.EqualTo(new[] { 0 }), "Whoever is behind the wall is safe.");
            Assert.That(events.Single(one => one.Kind == RamEventKind.EchoBroke).Index, Is.EqualTo(2));
            Assert.That(_court.IsStanding(2), Is.True);
            Assert.That(echo.State, Is.EqualTo(RamEchoState.Away));
        }

        [Test]
        public void ItSaysWhenItArrives()
        {
            var echo = new RamEcho(_config, _court);
            var hits = new List<RamHit>();
            var events = new List<RamEvent>();
            Vector2 at = new Vector2(-4f, 2f);
            echo.Stand(new Vector2(-4f, -8f), new Vector2(-4f, -8f), 0f, 0.7f);
            float said = echo.TimeTo(at), waited = 0f;
            Assert.That(echo.TimeTo(at + Vector2.right * 3f), Is.LessThan(0f));
            while (hits.Count == 0 && waited < 4f)
            {
                echo.Tick(Step, Players(at), null, hits, events);
                waited += Step;
            }

            Assert.That(waited, Is.EqualTo(said).Within(0.05f));
        }

        [Test]
        public void WhatFellsTheRam_BreaksItsEcho_AndSoDoesAnEchoOfThePlayers()
        {
            _brain.Tricks = 1f;
            InPart(1, () => _two, together: true);
            Until(() => _brain.Phase == RamPhase.Wind && _brain.Echo.IsThere, _two);
            Assert.That(_brain.GivesWay(), Is.True);
            Assert.That(_brain.Echo.IsThere, Is.False);
            Tick(_two);
            Assert.That(_brain.Events.Any(one => one.Kind == RamEventKind.EchoBroke), Is.True);

            Until(() => _brain.Echo.IsThere, _two, 60f);
            _brain.EchoStruck();
            _hits.Clear();
            for (float t = 0f; t < 1.5f; t += Step)
            {
                Tick(_two);
            }

            Assert.That(_brain.Echo.IsThere, Is.False, "It takes a while until the next.");
            Assert.That(_hits.Any(hit => hit.Blow == RamBlow.Echo), Is.False);
        }

        [Test]
        public void ItIsGone_WhileTheRamClimbs_StrikesTwelve_OrIsReset()
        {
            _brain.Tricks = 1f;
            InPart(1, () => _two, together: true);
            for (float t = 0f; t < 60f; t += Step)
            {
                Tick(_two);
                bool alone = (_brain.Phase == RamPhase.Toll || _brain.Phase == RamPhase.Leave || _brain.Phase == RamPhase.Above) && _brain.PhaseTime > RamEcho.FadeTime + 0.05f;
                Assert.That(alone && _brain.Echo.State != RamEchoState.Away, Is.False, $"{_brain.Phase}");
            }

            Until(() => _brain.Echo.IsThere, _two, 60f);
            _brain.Reset();
            Assert.That(_brain.Echo.State, Is.EqualTo(RamEchoState.Away));
            Assert.That(_brain.HasEcho, Is.False);
        }
    }
}
