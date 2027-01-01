using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Drum Captain's echo, which strikes her blows once more on the beats she leaves free, and what the players' own echoes do to her.</summary>
    public class DrumCaptainEchoTests : DrumCaptainWhole
    {
        [Test]
        public void ASecondStage_BringsHerEchoOutOfHer_ForAllToSee()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Run(20f, () =>
            {
                Before();
                Assert.That(_brain.EchoIsThere, Is.False, "Not in the first one.");
            });
            _brain.HealthLeft = _config.Stages[0] - 0.001f;
            Until(() => _brain.EchoIsThere, 20f, "It steps out", Before);
            Assert.That(_brain.Move, Is.EqualTo(DrumMove.Gather));
            Assert.That(_events, Has.Member(DrumEvent.EchoComes));
            Assert.That(Vector2.Distance(_brain.EchoPosition, _brain.Position), Is.LessThan(0.3f), "Out of her.");
            Until(() => _brain.Phase == DrumPhase.Marching, 6f, "She marches on", Before);
            Assert.That(Vector2.Distance(_brain.EchoPosition, _brain.Position), Is.GreaterThan(1.8f), "It stands beside her.");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void TheFirstMoveOfALaterStage_IsStruckAgain_FromWhereSheStruckIt(int stage)
        {
            Stand(Vector2.zero);
            ToStage(stage);
            Vector2 at = Vector2.zero, facing = Vector2.zero;
            double landed = 0d;
            bool first = true;
            int moves = 0;
            DrumMove move = DrumMove.None;
            Until(() => _brain.Events.Contains(DrumEvent.EchoStrikes), 40f, "It strikes", () =>
            {
                Before();
                moves += _brain.Move != move && _brain.Move != DrumMove.None ? 1 : 0;
                move = _brain.Move;
                if (first && _brain.Events.Contains(DrumEvent.Landed))
                {
                    first = false;
                    at = _brain.Position;
                    facing = _brain.Facing;
                    landed = Math.Floor(_brain.Clock.Beats);
                }
            });
            Assert.That(moves, Is.LessThanOrEqualTo(3));
            Assert.That(Vector2.Distance(_brain.EchoPosition, at), Is.LessThan(0.3f));
            Assert.That(Vector2.Angle(_brain.EchoFacing, facing), Is.LessThan(12f));
            Assert.That(_brain.Clock.Beats - landed, Is.GreaterThanOrEqualTo(_config.EchoAfter - 0.01d));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void HerEcho_StrikesOnBeats_ButNeverTogetherWithHer(int stage)
        {
            Stand(Vector2.zero, Vector2.one);
            ToStage(stage);
            float time = 0f, late = (_config.Active + Dt * 2f) / _brain.Clock.BeatLength;
            float[] hers = { -9f, -9f }, its = { -9f, -9f };
            int echoes = 0;
            var wrong = new List<string>();
            Run(300f, () =>
            {
                // One of them always stands before the echo, so that it has somebody to strike.
                WalkAbout();
                if (_brain.EchoIsThere)
                {
                    _targets[1] = new BossTarget(1, On(Inside(_brain.EchoPosition + _brain.EchoFacing * 2.1f)), true);
                }

                time += Dt;
                foreach (DrumStrike strike in _strikes)
                {
                    if (strike.Blow == DrumBlow.Wave || strike.Blow == DrumBlow.Company || strike.Blow == DrumBlow.Snowball || strike.Blow == DrumBlow.Drum || strike.Blow == DrumBlow.Rush)
                    {
                        continue;
                    }

                    (strike.ByEcho ? its : hers)[strike.Id] = time;
                    echoes += strike.ByEcho ? 1 : 0;
                    if (strike.ByEcho && _brain.Clock.InBeat > late)
                    {
                        wrong.Add($"{strike.Blow} of the echo at beat {_brain.Clock.Beats:0.00}");
                    }

                    if (Mathf.Abs(hers[strike.Id] - its[strike.Id]) < 0.15f)
                    {
                        wrong.Add($"{strike.Blow}, both at beat {_brain.Clock.Beats:0.00} in {_brain.Move}");
                    }
                }

                _strikes.Clear();
            });
            Assert.That(wrong, Is.Empty);
            Assert.That(echoes, Is.GreaterThan(8));
        }

        [Test]
        public void ItsBlow_IsSeenComing_ForAsLongAsHers()
        {
            Stand(Vector2.zero);
            ToStage(2);
            float sign = 0f, there = 0f;
            Until(() => _brain.Events.Contains(DrumEvent.EchoStrikes), 40f, "It strikes", () =>
            {
                Before();
                there = _brain.EchoIsThere ? there + Dt : 0f;
                sign = Mathf.Max(sign, _brain.EchoTimeToParry, _brain.EchoTimeToHeavy(new BossTarget(0, On(_brain.EchoPosition + new Vector2(_brain.EchoFacing.y, -_brain.EchoFacing.x) * 2f), true)));
            });
            Assert.That(there, Is.GreaterThan(0.6f));
            Assert.That(sign, Is.GreaterThan(0.55f));
        }

        [Test]
        public void InADuet_TheyStrikeOnePlayerInTurns_FromBothSides()
        {
            Stand(Vector2.zero);
            ToStage(1);
            Until(() => _brain.Move == DrumMove.Duet, 200f, "The duet", Before);
            Vector2 at = _brain.Position + _brain.Facing * 2.4f;
            var turns = new List<bool>();
            Until(() => _brain.Move != DrumMove.Duet, 8f, "It is over", () =>
            {
                Stand(at);
                if (_brain.Events.Contains(DrumEvent.Landed))
                {
                    turns.Add(false);
                }

                if (_brain.Events.Contains(DrumEvent.EchoStrikes))
                {
                    turns.Add(true);
                    Assert.That(Vector2.Dot((at - _brain.Position).normalized, (_brain.EchoPosition - at).normalized), Is.GreaterThan(0.3f), "From behind them.");
                }
            });
            Assert.That(turns, Is.EqualTo(new[] { false, true, false, true }));
        }

        [Test]
        public void Broken_ItIsGoneWithAllItOwed()
        {
            Stand(Vector2.zero);
            ToStage(1);
            Until(() => _brain.EchoActs, 40f, "It winds up", Before);
            _brain.BreakEcho();
            Assert.That(_brain.EchoIsThere, Is.False);
            _strikes.Clear();
            _events.Clear();
            Run(_config.EchoPauses[1] * 0.5f * _config.BeatLengths[1], Before);
            Assert.That(_events, Has.Member(DrumEvent.EchoBroken));
            Assert.That(_strikes.Any(one => one.ByEcho), Is.False);
        }

        [Test]
        public void TheCompanyStillComes_ButNeverWithTheEcho()
        {
            Stand(Vector2.zero, Vector2.one);
            ToStage(1);
            int marched = 0;
            Run(200f, () =>
            {
                WalkAbout();
                marched += _brain.Ranks.Count > 0 ? 1 : 0;
                Assert.That(_brain.Ranks.Count > 0 && _brain.EchoIsThere, Is.False);
            });
            Assert.That(marched, Is.GreaterThan(60));
        }

        // ---- the players' echoes ----------------------------------------------------------------------------------------------------

        [Test]
        public void AnEchoOfAPlayer_GoesThroughIronAndTightSkins()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Vector2 front = _brain.Position + _brain.Facing * 2f;
            Assert.That(_brain.Struck(front, out _), Is.EqualTo(DrumAnswer.Iron));
            Assert.That(_brain.Struck(front, out _, echo: true), Is.EqualTo(DrumAnswer.Open));
            Until(() => _brain.IsTight, 4f, "A stroke", Before);
            Assert.That(_brain.Struck(Beside(false), out _), Is.EqualTo(DrumAnswer.Tight));
            Assert.That(_brain.Struck(Beside(false), out _, echo: true), Is.EqualTo(DrumAnswer.Open));
        }

        [Test]
        public void InTheRoll_OnlyAnEchoIsAWrongNote()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.IsRolling && _brain.Clock.Beats > _brain.Cue.Start + 0.5d, 120f, "The roll", Before);
            int notes = _brain.Notes;
            Assert.That(_brain.Struck(Beside(true), out _), Is.EqualTo(DrumAnswer.Tight));
            Assert.That(_brain.Notes, Is.EqualTo(notes));
            Assert.That(_brain.Struck(Beside(true), out _, echo: true), Is.EqualTo(DrumAnswer.WrongNote));
            Assert.That(_brain.Notes, Is.EqualTo(notes + 1));
            Assert.That(_brain.Struck(Beside(true), out _, echo: true), Is.EqualTo(DrumAnswer.Open), "The same skin hangs slack for a while.");
        }

        [Test]
        public void WithEnoughSplintersOnHer_SheGivesWay_FromAnythingButANewBeat()
        {
            Assert.That(_brain.GiveWay(), Is.False, "Before the fight.");
            Stand(Vector2.zero);
            _brain.Begin();
            Step();
            Assert.That(_brain.GiveWay(), Is.False, "While she looks round.");
            Until(() => _brain.Move == DrumMove.Face, 5f, "She faces them");
            Assert.That(_brain.GiveWay(), Is.False, "Before the first beat.");
            Until(() => _brain.Phase == DrumPhase.Marching, 5f, "She marches");
            Assert.That(_brain.GiveWay(), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.OnKnee));
            Assert.That(_brain.GiveWay(), Is.False, "She is open already.");
            Until(() => _brain.Move == DrumMove.Strokes, 90f, "A row of blows", Before);
            Assert.That(_brain.GiveWay(), Is.True, "In the middle of one.");
            Until(() => _brain.Phase == DrumPhase.Marching, 9f, "On her feet again", Before);
            _brain.HealthLeft = _config.Stages[0] - 0.001f;
            Until(() => _brain.Move == DrumMove.Gather, 20f, "She gathers", Before);
            Assert.That(_brain.GiveWay(), Is.False, "Between two stages.");
        }
    }
}
