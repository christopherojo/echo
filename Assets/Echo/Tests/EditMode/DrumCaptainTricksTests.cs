using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Drum Captain with everything she has, and people round her who walk where a test wants them.</summary>
    public abstract class DrumCaptainWhole
    {
        protected const float Dt = 1f / 60f, Radius = 15.5f;

        protected DrumCaptainConfig _config;
        protected DrumCaptainBrain _brain;
        protected readonly List<BossTarget> _targets = new List<BossTarget>();
        protected readonly List<DrumStrike> _strikes = new List<DrumStrike>();
        protected readonly List<DrumEvent> _events = new List<DrumEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DrumCaptainConfig>();
            Make(7);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        protected void Make(int seed)
        {
            _brain = new DrumCaptainBrain(_config, Vector2.zero, Radius, new Vector2(0f, 9f), Vector2.up, seed);
            _targets.Clear();
            _strikes.Clear();
            _events.Clear();
        }

        protected static Vector3 On(Vector2 at) => new Vector3(at.x, 0f, at.y);
        protected static Vector2 Inside(Vector2 at) => Vector2.ClampMagnitude(at, Radius - 0.8f);

        protected void Stand(params Vector2[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, On(at[i]), true));
            }
        }

        /// <summary>One right before her.</summary>
        protected void Before() => Stand(Inside(_brain.Position + _brain.Facing * 2.4f));

        /// <summary>One before her and one who walks round her, near and far.</summary>
        protected void WalkAbout()
        {
            float t = (float)_brain.Clock.Beats * 0.21f;
            Stand(Inside(_brain.Position + _brain.Facing * 2.4f), Inside(_brain.Position + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * (5f + 4f * Mathf.Sin(t * 0.37f))));
        }

        protected Vector2 Beside(bool left) => _brain.Position + new Vector2(_brain.Facing.y, -_brain.Facing.x) * (left ? -2f : 2f);

        protected void Step()
        {
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            _events.AddRange(_brain.Events);
        }

        protected void Run(float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                each?.Invoke();
                Step();
            }
        }

        protected void Until(Func<bool> done, float most, string what, Action each = null)
        {
            for (float t = 0f; t < most; t += Dt)
            {
                if (done())
                {
                    return;
                }

                each?.Invoke();
                Step();
            }

            Assert.Fail($"{what}: not within {most} s (in {_brain.Phase}, {_brain.Move}, beat {_brain.Clock.Beats:0.00})");
        }

        /// <summary>The player goes on standing where they are.</summary>
        protected void Stay()
        {
        }

        protected void ToStage(int stage)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Begin();
            Until(() => _brain.Phase == DrumPhase.Marching, 9f, "The first bar");
        }

        protected void TakeBeat()
        {
            bool left = false;
            Until(() => _brain.IsOpen, 90f, "She loses the beat", () =>
            {
                WalkAbout();
                if (_brain.IsLoose(left) && !_brain.IsTight && _brain.Struck(Beside(left), out _) == DrumAnswer.WrongNote)
                {
                    left = !left;
                }
            });
        }
    }

    /// <summary>The Drum Captain's wind and snowballs, her feint, her broken roll and her leap, what she does for the stands, and what an opening may cost her.</summary>
    public class DrumCaptainTricksTests : DrumCaptainWhole
    {
        // ---- everything together --------------------------------------------------------------------------------------------------

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void WithAllSheHas_EveryBlowOfHersStillFallsOnAStroke_AndAllOfItComesRound(int stage)
        {
            Stand(Vector2.zero, Vector2.one);
            ToStage(stage);
            var moves = new HashSet<DrumMove>();
            var off = new List<string>();
            float late = (_config.Active + Dt * 2f) / _brain.Clock.BeatLength;
            Run(320f, () =>
            {
                WalkAbout();
                moves.Add(_brain.Move);
                foreach (DrumStrike strike in _strikes)
                {
                    bool hers = !strike.ByEcho && (strike.Blow == DrumBlow.Stroke || strike.Blow == DrumBlow.Downbeat || strike.Blow == DrumBlow.Blast || strike.Blow == DrumBlow.Ground || strike.Blow == DrumBlow.Turn || strike.Blow == DrumBlow.Landing);
                    double since = _brain.Clock.Beats - _brain.Clock.StrokeBefore(_brain.Clock.Beats);
                    if (hers && since > late)
                    {
                        off.Add($"{strike.Blow} in {_brain.Move}, {since:0.00} beats after a stroke");
                    }
                }

                _strikes.Clear();
                Assert.That(_brain.Position.magnitude, Is.LessThanOrEqualTo(Radius - _config.Edge + 0.01f), "On her ground.");
            });
            Assert.That(off, Is.Empty);
            var all = new List<DrumMove> { DrumMove.Strokes, DrumMove.Downbeat, DrumMove.EverybodyUp, DrumMove.Throw, DrumMove.Gale, DrumMove.Feint };
            if (stage > 0)
            {
                all.AddRange(new[] { DrumMove.Leap, DrumMove.Duet, DrumMove.Call });
            }

            Assert.That(moves, Is.SupersetOf(all));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void WithAllSheHas_NowhereIsSafe(int stage)
        {
            var places = new Func<Vector2>[]
            {
                () => _brain.Position + _brain.Facing * 2.4f,
                () => Beside(false),
                () => _brain.Position - _brain.Facing * 2f,
                () => _brain.Position.sqrMagnitude > 0.1f ? -_brain.Position.normalized * (Radius - 0.8f) : Vector2.down * (Radius - 0.8f),
            };
            for (int i = 0; i < places.Length; i++)
            {
                Make(21 + i);
                Stand(Vector2.zero);
                ToStage(stage);
                _strikes.Clear();
                Vector2 at = places[i]();
                Until(() => _strikes.Count >= 3, 45f, $"Place {i} in stage {stage}", () =>
                {
                    at = Vector2.MoveTowards(at, places[i](), 7f * Dt);
                    Stand(Inside(at));
                });
            }
        }

        // ---- snowballs --------------------------------------------------------------------------------------------------------------

        [Test]
        public void AtHerSign_OneSnowballLeavesWithEachBeat_AndIsInTheAirForWholeBeats()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Throw, 120f, "Her sign", Before);
            var seen = new List<DrumSnowball>();
            var left = new List<float>();
            Run((_config.Snowballs[0] + 4) * _config.BeatLengths[0], () =>
            {
                Stand(Vector2.zero);
                foreach (DrumSnowball ball in _brain.Snowballs)
                {
                    if (!seen.Contains(ball))
                    {
                        seen.Add(ball);
                        left.Add(_brain.Clock.InBeat);
                        Assert.That(ball.Flight, Is.EqualTo(_config.SnowballFlight * _config.BeatLengths[0]).Within(0.001f));
                        Assert.That(ball.Place.y, Is.GreaterThan(_config.StandsHeight - 0.5f), "From the stands.");
                    }
                }
            });
            Assert.That(seen.Count, Is.EqualTo(_config.Snowballs[0]));
            Assert.That(left, Is.All.LessThan(0.06f), "Each with a beat.");
        }

        [Test]
        public void ASnowball_IsAnnounced_AndStrikesWhoeverStays()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Snowballs.Count > 0, 120f, "The first ball", Before);
            _strikes.Clear();
            float told = 0f;
            Until(() => _strikes.Any(one => one.Blow == DrumBlow.Snowball), 9f, "It comes down", () =>
            {
                Assert.That(_targets.Count, Is.EqualTo(1));
                told = Mathf.Max(told, _brain.TimeToBall(_targets[0], out _));
            });
            Assert.That(told, Is.GreaterThan(0.6f));
            Assert.That(_strikes.First(one => one.Blow == DrumBlow.Snowball).Ball, Is.Not.Null);
        }

        [Test]
        public void ABallCutEarly_IsOnlySnow_AndOneStruckJustInTime_IsAWrongNoteForHer()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Snowballs.Count > 0, 120f, "The first ball", Before);
            DrumSnowball early = _brain.Snowballs[0];
            Assert.That(_brain.CutBall(early), Is.False);
            Assert.That(_brain.Snowballs, Has.No.Member(early));
            Until(() => _brain.Snowballs.Any(one => one.Left <= _config.SnowballBackWithin), 9f, "The next one is nearly there");
            DrumSnowball late = _brain.Snowballs.First(one => one.Left <= _config.SnowballBackWithin);
            int notes = _brain.Notes;
            Assert.That(_brain.CutBall(late), Is.True);
            _events.Clear();
            Until(() => _events.Contains(DrumEvent.SnowballBack), 2f, "It is back with her");
            Assert.That(_brain.Notes, Is.EqualTo(notes + 1));
            Assert.That(_brain.Snowballs, Has.No.Member(late));
        }

        [Test]
        public void WithoutStands_NobodyThrows()
        {
            _brain.Crowd = false;
            Stand(Vector2.zero);
            ToStage(0);
            Run(90f, () =>
            {
                WalkAbout();
                Assert.That(_brain.Snowballs, Is.Empty);
            });
        }

        // ---- the gale ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void HerGale_BeginsWithHerStroke_Pushes_AndLetsGoOfThemAtTheEdge()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Gale, 120f, "The gale", Before);
            Until(() => _events.Contains(DrumEvent.Gust), 3f, "Her stroke", () =>
            {
                Before();
                Assert.That(_brain.PushAt(Vector2.zero), Is.EqualTo(Vector2.zero), "Not before it.");
                _events.Clear();
            });
            Until(() => _brain.Gale > 0.99f, 2f, "It has grown", Before);
            Vector2 push = _brain.PushAt(Vector2.zero);
            Assert.That(Vector2.Angle(push, _brain.Wind), Is.LessThan(1f));
            Assert.That(push.magnitude, Is.InRange(_config.GalePush * (1f - _config.GaleSwells) - 0.01f, _config.GalePush + 0.01f));
            Assert.That(_brain.PushAt(_brain.Wind * (Radius - 0.5f)), Is.EqualTo(Vector2.zero), "Nobody is pinned to the edge.");
            Until(() => _brain.Gale <= 0f, (_config.GaleBeats[0] + 1) * _config.BeatLengths[0], "It is over", Before);
        }

        [Test]
        public void WithTheGaleBehindHer_SheRushesAlongIt_AndSaysSo()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Rush, 300f, "The rush", () =>
            {
                if (_brain.Gale > 0f)
                {
                    Stand(Inside(_brain.Position + _brain.Wind * 7f));
                }
                else
                {
                    Before();
                }
            });
            Assert.That(_brain.Gale, Is.GreaterThan(0f));
            Vector2 from = _brain.Position;
            float told = 0f;
            _strikes.Clear();
            Until(() => _brain.Move != DrumMove.Rush, 5f, "It is over", () => told = Mathf.Max(told, _brain.TimeToHeavy(_targets[0], out _)));
            Assert.That(told, Is.GreaterThan(0.6f), "The red sign.");
            Assert.That(_strikes.Count(one => one.Blow == DrumBlow.Rush), Is.EqualTo(1), "Whoever stays is run over, once.");
            Vector2 way = _brain.Position - from;
            Assert.That(way.magnitude, Is.GreaterThan(3.5f));
            Assert.That(Vector2.Angle(way, _brain.Wind), Is.LessThan(_config.RushOff + 12f));
        }

        // ---- what looks alike and isn't ------------------------------------------------------------------------------------------------

        [Test]
        public void TheFeint_IsSilent_AndHasTwoEnds()
        {
            Stand(Vector2.zero);
            ToStage(0);
            var ends = new HashSet<DrumTake>();
            DrumTake before = DrumTake.Rise;
            Run(420f, () =>
            {
                Before();
                DrumTake now = _brain.Phase == DrumPhase.Moving ? _brain.Cue.Take : DrumTake.Rise;
                if (now == DrumTake.Twirl && _brain.Clock.Beats > _brain.Cue.Start + 0.2d)
                {
                    Assert.That(_brain.Events, Has.No.Member(DrumEvent.Stroke));
                }

                if (before == DrumTake.Twirl && now != DrumTake.Twirl)
                {
                    ends.Add(now);
                }

                before = now;
            });
            Assert.That(ends, Is.EquivalentTo(new[] { DrumTake.Stroke, DrumTake.Slam }), "Her beaters, or the ground.");
        }

        [Test]
        public void ARollThatBreaksOff_BringsTheGroundABeatLater_AndTheFirstOneIsAlwaysTrue()
        {
            _config.BrokenRolls = new[] { 1f, 1f, 1f };
            Stand(Vector2.zero);
            ToStage(1);
            var beats = new List<double>();
            double began = 0d;
            DrumMove move = DrumMove.None;
            bool jumped = false;
            Until(() => beats.Count >= 2, 200f, "Two rolls", () =>
            {
                Before();
                if (_brain.Move != move)
                {
                    move = _brain.Move;
                    began = Math.Floor(_brain.Clock.Beats);
                    jumped = false;
                }

                if (move == DrumMove.EverybodyUp && !jumped && _brain.Events.Contains(DrumEvent.Landed))
                {
                    jumped = true;
                    beats.Add(Math.Floor(_brain.Clock.Beats) - began);
                }
            });
            Assert.That(beats[0], Is.EqualTo(_config.RollBeats + 1));
            Assert.That(beats[1], Is.EqualTo(_config.RollBeats + 2));
        }

        [Test]
        public void ABlowHeldBack_LetsOneBeatPassInSilence()
        {
            _config.HeldBack = new[] { 0f, 1f, 1f };
            Stand(Vector2.zero);
            ToStage(1);
            Until(() => _brain.Phase == DrumPhase.Moving && _brain.Cue.IsHeld, 90f, "An arm stays up", Before);
            double lands = _brain.Cue.Land;
            Assert.That(lands % BeatClock.BeatsInBar, Is.EqualTo(0d).Within(0.001d), "The first beat of the next bar.");
            _events.Clear();
            _strikes.Clear();
            Until(() => _brain.Clock.Until(lands) < 0.03f, 3f, "It comes", Before);
            Assert.That(_events, Has.No.Member(DrumEvent.Stroke));
            Assert.That(_strikes.Any(one => one.Blow == DrumBlow.Stroke && !one.ByEcho), Is.False);
            Run(0.12f, Before);
            Assert.That(_events, Has.Member(DrumEvent.Stroke));
            Assert.That(_strikes.Count(one => one.Blow == DrumBlow.Stroke && !one.ByEcho), Is.EqualTo(1));
        }

        // ---- the leap ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void SheLeapsFromHerDrum_IsBareUntilItIsBack_AndItRollsOverWhoeverIsInItsWay()
        {
            Stand(Vector2.zero);
            ToStage(1);
            void Far() => Stand(Inside(_brain.Position.sqrMagnitude > 1f ? -_brain.Position.normalized * 8f : Vector2.down * 8f));
            Until(() => _brain.Move == DrumMove.Leap, 200f, "The leap", Far);
            Until(() => _brain.IsBare, 2f, "Her drum is off her", Far);
            Assert.That(_brain.Struck(_brain.Position + _brain.Facing * 2f, out _), Is.EqualTo(DrumAnswer.Open), "No iron, no skin.");
            Assert.That(_brain.IsLoose(false) || _brain.IsTight, Is.False);
            Assert.That(_brain.GiveWay(), Is.False, "And nothing to trip her over.");
            Until(() => _brain.IsFlying, 3f, "She jumps", Far);
            float high = 0f;
            Until(() => _brain.DrumGone > 0f, 2f, "The drum rolls", () =>
            {
                Far();
                high = Mathf.Max(high, _brain.Height);
            });
            Assert.That(high, Is.GreaterThan(3f));
            _strikes.Clear();

            // Half way between the two.
            Vector2 at = Vector2.Lerp(_brain.DrumPlace, _brain.LeapsTo, 0.5f);
            Stand(at);
            Assert.That(_brain.TimeToHeavy(_targets[0], out Vector2? comes), Is.GreaterThan(0.3f));
            Assert.That(comes.HasValue, Is.True);
            Until(() => !_brain.IsBare, 5f, "She has it again", Stay);
            Assert.That(_strikes.Count(one => one.Blow == DrumBlow.Drum), Is.EqualTo(1));
            Assert.That(_brain.Height, Is.Zero);
            Assert.That(Vector2.Distance(_brain.Position, _brain.LeapsTo), Is.LessThan(0.01f));
        }

        // ---- for the stands ------------------------------------------------------------------------------------------------------------

        [Test]
        public void BeforeTheFirstBar_SheTurnsToWhoeverIsNearest_AndGreetsTheStands()
        {
            Stand(new Vector2(6f, 9f), new Vector2(0f, -9f));
            _brain.Begin();
            Until(() => _events.Contains(DrumEvent.Greet), _config.HaltTime, "A beater goes up");
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.Halting));
            Assert.That(_brain.Show, Is.EqualTo(DrumShow.Greet));
            Assert.That(Vector2.Angle(_brain.Facing, Vector2.right), Is.LessThan(2f));
        }

        [Test]
        public void WhenSheHasCaughtSomebody_SheShowsOff_OnlyNowAndThen_AndABlowEndsIt()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Until(() => _brain.Show == DrumShow.Taunt, 60f, "She shows off", () =>
            {
                Before();
                _brain.Caught();
            });
            int notes = _brain.Notes;
            Assert.That(_brain.Struck(_brain.Position + _brain.Facing * 2f, out _), Is.EqualTo(DrumAnswer.WrongNote), "Even from the front.");
            Assert.That(_brain.Notes, Is.EqualTo(notes + 1));
            Assert.That(_brain.Show, Is.EqualTo(DrumShow.None));
            _events.Clear();
            Run((_config.TauntEvery - 1) * _config.BeatLengths[0], () =>
            {
                Before();
                _brain.Caught();
            });
            Assert.That(_events, Has.No.Member(DrumEvent.Taunt));
            Assert.That(_events, Has.Member(DrumEvent.PlayerHit));
        }

        [Test]
        public void AfterAGreatRow_SheBows()
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Chain.Set(new[] { 0f, 0f, 1f }, 0.2f, 0.2f);
            ToStage(0);
            Until(() => _events.Contains(DrumEvent.Bow), 120f, "She bows", WalkAbout);
        }

        [Test]
        public void WhenSheHasFoundTheBeatAgain_SheIsFurious_AndPlaysTheLongestRow()
        {
            Stand(Vector2.zero, Vector2.one);
            _brain.Chain.Set(new[] { 0.5f, 0f, 0f, 0.5f }, 0.2f, 0.2f);
            ToStage(0);
            TakeBeat();
            _events.Clear();
            Until(() => _events.Contains(DrumEvent.Rage), 12f, "She stamps", WalkAbout);
            Until(() => _brain.Chain.Begun > 0, 9f, "The next row", WalkAbout);
            Assert.That(_brain.Chain.Length, Is.EqualTo(4));
        }

        // ---- what an opening costs ------------------------------------------------------------------------------------------------------

        [Test]
        public void HerHealth_StopsAtTheNextMark_UntilThatStageHasBegun()
        {
            Stand(Vector2.zero);
            ToStage(0);
            Assert.That(1f - _brain.MostTaken, Is.EqualTo(_config.Stages[0]).Within(0.001f));
            _brain.HealthLeft -= _brain.MostTaken;
            Assert.That(_brain.MostTaken, Is.LessThan(0.001f));
            Until(() => _brain.Move == DrumMove.Gather, 20f, "She gathers", Before);
            Assert.That(_brain.HealthLeft - _brain.MostTaken, Is.EqualTo(_config.Stages[1]).Within(0.001f));
        }

        [Test]
        public void OneOpening_CostsHerOnlySoMuch_AndThenSheTearsHerselfLoose()
        {
            Stand(Vector2.zero);
            ToStage(2);
            Assert.That(_brain.GiveWay(), Is.True);
            Assert.That(_brain.MostTaken, Is.EqualTo(_config.OpeningCosts).Within(0.001f));
            _brain.HealthLeft -= _brain.MostTaken;
            _events.Clear();
            Until(() => _brain.Move == DrumMove.Rise, _config.KneeTime * 0.5f, "She is up again");
            Assert.That(_events, Has.Member(DrumEvent.TornLoose));
        }

        // ---- when somebody drinks ---------------------------------------------------------------------------------------------------------

        [TestCase(1f, 1)]
        [TestCase(0f, 0)]
        public void WhoeverDrinksWithinHerReach_IsAnswered_NowAndThen(float often, int whom)
        {
            _config.DrinkAnswer = often;
            Stand(Vector2.zero, Vector2.one);
            ToStage(0);

            // One is always nearer; the other one drinks.
            void Both(bool drinks)
            {
                Stand(Inside(_brain.Position + _brain.Facing * 2f));
                _targets.Add(new BossTarget(1, On(Inside(_brain.Position + _brain.Facing * 4.2f)), true, drinking: drinks));
            }

            Until(() => _brain.Phase == DrumPhase.Marching, 9f, "She marches", () => Both(false));
            float waited = 0f;
            Until(() => _brain.Move == DrumMove.Strokes || _brain.Move == DrumMove.Downbeat, 60f, "Her blow", () =>
            {
                Both(true);
                waited += Dt;
            });
            Assert.That(_brain.Target, Is.EqualTo(whom));
            if (often > 0f)
            {
                Assert.That(waited, Is.LessThan((_config.DrinkWaits + 1.2f) * _config.BeatLengths[0]));
            }

            Assert.That(_brain.Clock.Until(_brain.Cue.Land), Is.GreaterThan(0.6f), "With all its warning.");
        }
    }
}
