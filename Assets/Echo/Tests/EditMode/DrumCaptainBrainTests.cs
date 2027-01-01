using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Drum Captain's fight without a scene: that everything falls on the beat, and how the beat is taken from her.</summary>
    public class DrumCaptainBrainTests
    {
        const float Dt = 1f / 60f;
        const float Radius = 15.5f;

        DrumCaptainConfig _config;
        DrumCaptainBrain _brain;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<DrumStrike> _strikes = new List<DrumStrike>();
        readonly List<DrumEvent> _events = new List<DrumEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DrumCaptainConfig>();
            Make(7);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        void Make(int seed)
        {
            // What came to her later is in DrumCaptainTricksTests and DrumCaptainEchoTests.
            _brain = new DrumCaptainBrain(_config, Vector2.zero, Radius, new Vector2(0f, 9f), Vector2.up, seed) { Plain = true };
            _targets.Clear();
            _strikes.Clear();
            _events.Clear();
        }

        void Stand(params Vector3[] at)
        {
            _targets.Clear();
            for (int i = 0; i < at.Length; i++)
            {
                _targets.Add(new BossTarget(i, at[i], true));
            }
        }

        void Step()
        {
            _strikes.AddRange(_brain.Tick(Dt, _targets));
            _events.AddRange(_brain.Events);
        }

        void Run(float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                each?.Invoke();
                Step();
            }
        }

        void Until(Func<bool> done, float most, string what, Action each = null)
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

        void ToStage(int stage)
        {
            _brain.HealthLeft = stage == 0 ? 1f : _config.Stages[stage - 1] - 0.01f;
            _brain.Begin();
            Until(() => _brain.Phase == DrumPhase.Marching, 8f, "The first bar");
        }

        /// <summary>A place beside her: her right or her left, so far out.</summary>
        Vector2 Beside(bool left, float far = 2f)
        {
            Vector2 right = new Vector2(_brain.Facing.y, -_brain.Facing.x);
            return _brain.Position + right * (left ? -far : far);
        }

        static Vector3 On(Vector2 at, float high = 0f) => new Vector3(at.x, high, at.y);

        /// <summary>Between two strokes, and nothing slack: strike now.</summary>
        bool CanNote(bool left) => _brain.IsLoose(left) && !_brain.IsTight;

        void Note(bool left)
        {
            Assert.That(_brain.Struck(Beside(left), out bool side), Is.EqualTo(DrumAnswer.WrongNote));
            Assert.That(side, Is.EqualTo(left));
        }

        void TakeBeat()
        {
            bool left = false;
            Until(() => _brain.IsOpen, 60f, "She loses the beat", () =>
            {
                if (CanNote(left))
                {
                    Note(left);
                    left = !left;
                }
            });
        }

        // ---- on the beat ------------------------------------------------------------------------------------------------------

        [Test]
        public void BeforeTheFight_SheDrumsForNobody_AndHurtsNobody()
        {
            Stand(new Vector3(0f, 0f, 8f));
            Run(5f);
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.Waiting));
            Assert.That(_brain.Facing.y, Is.GreaterThan(0.99f), "Her back is to the ground.");
            Assert.That(_events.Count(one => one == DrumEvent.Stroke), Is.InRange(4, 5));
            Assert.That(_strikes, Is.Empty);
        }

        [Test]
        public void WhenTheyCome_TheBeatStops_AndBeginsAnewWithHerFaceToThem()
        {
            Stand(new Vector3(0f, 0f, 0f));
            Run(3f);
            _brain.Begin();
            _events.Clear();
            Run(_config.HaltTime + 1.4f);
            Assert.That(_events, Has.No.Member(DrumEvent.Stroke), "It is quiet.");
            Until(() => _brain.Phase == DrumPhase.Marching, 3f, "She marches");
            Assert.That(_events, Has.Member(DrumEvent.FoundBeat));
            Assert.That(_brain.Facing.y, Is.LessThan(-0.9f));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void EveryBlow_FallsOnAStrokeOfHerDrum(int stage)
        {
            Stand(new Vector3(2f, 0f, 3f), new Vector3(-3f, 0f, 1f));
            ToStage(stage);
            var kinds = new HashSet<DrumBlow>();
            var moves = new HashSet<DrumMove>();
            var off = new List<string>();
            float late = (_config.Active + Dt * 2f) / _brain.Clock.BeatLength;
            Run(110f, () =>
            {
                moves.Add(_brain.Move);

                // They walk round her, near and far, so that she has use for everything.
                float t = Time(_events.Count) + (float)_brain.Clock.Beats * 0.21f, far = 2.6f + 2.4f * Mathf.Sin(t * 0.37f);
                _targets[0] = new BossTarget(0, On(_brain.Position + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * far), true);
                _targets[1] = new BossTarget(1, On(_brain.Position - new Vector2(Mathf.Sin(t * 0.7f), Mathf.Cos(t * 0.7f)) * (far + 1f)), true);
                foreach (DrumStrike strike in _strikes)
                {
                    if (strike.Blow == DrumBlow.Wave || strike.Blow == DrumBlow.Company)
                    {
                        continue;
                    }

                    kinds.Add(strike.Blow);
                    double since = _brain.Clock.Beats - _brain.Clock.StrokeBefore(_brain.Clock.Beats);
                    if (since > late)
                    {
                        off.Add($"{strike.Blow} {since:0.00} beats after a stroke");
                    }
                }

                _strikes.Clear();
            });
            Assert.That(off, Is.Empty);
            Assert.That(kinds, Is.SupersetOf(new[] { DrumBlow.Stroke, DrumBlow.Ground }));

            // The big one is slow, and somebody who walks on may never be hit by it.
            Assert.That(moves, Does.Contain(DrumMove.Downbeat));

            static float Time(int _) => 0f;
        }

        [Test]
        public void SheMovesAndTurns_OnlyWithHerStep()
        {
            Stand(new Vector3(9f, 0f, -9f));
            ToStage(0);
            float early = 0f, moved = 0f;
            Run(20f, () =>
            {
                Vector2 at = _brain.Position, facing = _brain.Facing;
                float in_ = _brain.Clock.InBeat;
                bool marches = _brain.Phase == DrumPhase.Marching;
                _strikes.AddRange(_brain.Tick(Dt, _targets));
                float by = (_brain.Position - at).magnitude + Vector2.Angle(facing, _brain.Facing) * 0.01f;
                if (marches && _brain.Phase == DrumPhase.Marching && in_ > 0.03f && in_ < _config.Stands - 0.03f)
                {
                    early += by;
                }

                moved += marches ? by : 0f;
            });
            Assert.That(moved, Is.GreaterThan(2f));
            Assert.That(early, Is.LessThan(0.001f), "Between two beats she stands.");
        }

        [Test]
        public void InTheSecondStage_ThereIsAHoleInHerRowOfBlows()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            var lands = new List<double>();
            Until(() => lands.Count >= _config.Strokes[1], 40f, "Three blows", () =>
            {
                _targets[0] = new BossTarget(0, On(_brain.Position + _brain.Facing * 2.6f), true);
                if (_brain.Move != DrumMove.Strokes)
                {
                    lands.Clear();
                }
                else if (_brain.Events.Contains(DrumEvent.Landed))
                {
                    lands.Add(Math.Round(_brain.Clock.Beats, 1));
                }
            });
            Assert.That(lands[1] - lands[0], Is.EqualTo(1d).Within(0.11d));
            Assert.That(lands[2] - lands[1], Is.EqualTo(2d).Within(0.11d), "The missing beat lies between them.");
        }

        // ---- the counter-beat ---------------------------------------------------------------------------------------------------

        [Test]
        public void BetweenTwoBeats_ASkinIsAWrongNote_AndOnTheBeatItThrowsBack()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => CanNote(false) && _brain.Clock.InBeat > 0.45f, 12f, "A gap");
            Assert.That(_brain.Struck(Beside(false), out bool left), Is.EqualTo(DrumAnswer.WrongNote));
            Assert.That(left, Is.False);
            Assert.That(_brain.Notes, Is.EqualTo(1));
            Until(() => _brain.IsTight, 2f, "The next stroke");
            Assert.That(_brain.Struck(Beside(true), out _), Is.EqualTo(DrumAnswer.Tight));
            Assert.That(_brain.Notes, Is.EqualTo(1));
            Assert.That(_brain.Share(DrumAnswer.Tight), Is.LessThan(0.2f));
        }

        [Test]
        public void BeforeAGreatBlow_TheDrumIsSilent()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Downbeat, 90f, "The Downbeat", () => _targets[0] = new BossTarget(0, On(_brain.Position + _brain.Facing * 6f), true));
            _events.Clear();
            Until(() => _brain.Clock.Until(_brain.Cue.Land) < 0.02f, 3f, "It falls");
            Assert.That(_events, Has.No.Member(DrumEvent.Stroke));
            Step();
            Step();
            Assert.That(_events, Has.Member(DrumEvent.Stroke));
        }

        [Test]
        public void TheSameSkin_HangsSlack_AndTheOtherOneDoesNot()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => CanNote(false), 12f, "A gap");
            Note(false);
            Assert.That(_brain.Struck(Beside(false), out _), Is.EqualTo(DrumAnswer.Iron), "Struck twice, it says nothing.");
            Assert.That(_brain.Notes, Is.EqualTo(1));
            Until(() => CanNote(true), 2f, "The other one is still loose");
            Note(true);
            Assert.That(_brain.Notes, Is.EqualTo(2));
        }

        [Test]
        public void TheFirstNote_LeavesTheOtherSkinToThePartner()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => CanNote(false) && CanNote(true), 6f, "Both hang loose");
            Note(false);
            Note(true);
            Assert.That(_brain.Notes, Is.EqualTo(2));
            Assert.That(_brain.Struck(Beside(false), out _), Is.EqualTo(DrumAnswer.Iron), "But that one needs its half beat.");
        }

        [Test]
        public void BeforeHerAndBehindHer_ThereIsOnlyIron()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => CanNote(false) && CanNote(true), 12f, "A gap");
            Assert.That(_brain.Struck(_brain.Position + _brain.Facing * 2f, out _), Is.EqualTo(DrumAnswer.Iron));
            Assert.That(_brain.Struck(_brain.Position - _brain.Facing * 2f, out _), Is.EqualTo(DrumAnswer.Iron));
            Assert.That(_brain.Notes, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EnoughWrongNotes_AndSheIsOutOfStep_WideOpen_UntilSheFindsTheBeat(bool together)
        {
            Stand(new Vector3(0f, 0f, 0f));
            _brain.Together = together;
            ToStage(0);
            int needed = _brain.NotesNeeded;
            Assert.That(needed, Is.EqualTo(together ? _config.NotesTogether[0] : _config.NotesAlone[0]));
            TakeBeat();
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.OutOfStep));
            Assert.That(_brain.Struck(_brain.Position - _brain.Facing * 2f, out _), Is.EqualTo(DrumAnswer.Open), "All of her.");
            Assert.That(_brain.Share(DrumAnswer.Open), Is.GreaterThan(1f));
            _events.Clear();
            _strikes.Clear();
            Run(_config.LostTime - 0.2f);
            Assert.That(_events, Has.No.Member(DrumEvent.Stroke), "The drum is silent.");
            Assert.That(_strikes, Is.Empty);
            Until(() => _brain.Phase == DrumPhase.Marching, 5f, "She has found it");
            Assert.That(_events, Has.Member(DrumEvent.FoundBeat));
            Assert.That(CanNote(false) || CanNote(true), Is.False, "And for a bar she takes care of it.");
        }

        [Test]
        public void WrongNotes_AreForgotten()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => CanNote(false), 12f, "A gap");
            Note(false);
            Run((_config.NotesKept + 0.5f) * _config.BeatLengths[0]);
            Assert.That(_brain.Notes, Is.Zero);
        }

        [Test]
        public void WhoeverOnlyStrikesOn_DoesNotTakeTheBeatFromHer_AndIsThrownBack()
        {
            Stand(new Vector3(0f, 0f, 0f));
            _brain.Together = true;
            ToStage(0);
            int tight = 0, notes = 0;
            float next = 0f;
            for (float t = 0f; t < 40f; t += Dt)
            {
                Step();
                next -= Dt;
                if (next <= 0f)
                {
                    // Always the same side, as fast as a blade goes.
                    next = 0.38f;
                    DrumAnswer answer = _brain.Struck(Beside(false), out _);
                    tight += answer == DrumAnswer.Tight ? 1 : 0;
                    notes += answer == DrumAnswer.WrongNote ? 1 : 0;
                    Assert.That(_brain.IsOpen, Is.False, $"After {t:0.0} s, {notes} notes.");
                }
            }

            Assert.That(tight, Is.GreaterThan(12));
        }

        [Test]
        public void AParry_OpensHerOnlyOutOfTheDownbeat()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _strikes.Any(one => one.Blow == DrumBlow.Stroke), 60f, "A stroke", Before);
            Assert.That(_brain.Parried(DrumBlow.Stroke), Is.False);
            Assert.That(_brain.IsOpen, Is.False);
            Until(() => _strikes.Any(one => one.Blow == DrumBlow.Downbeat), 60f, "The Downbeat", Before);
            Assert.That(_brain.Parried(DrumBlow.Downbeat), Is.True);
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.OnKnee));
            Assert.That(_brain.OpenLength, Is.LessThan(_config.LostTime));
            Until(() => _brain.Phase == DrumPhase.Marching, 6f, "On her feet again");

            void Before() => _targets[0] = new BossTarget(0, On(_brain.Position + _brain.Facing * 2f), true);
        }

        // ---- answers --------------------------------------------------------------------------------------------------------------

        [Test]
        public void EverybodyUp_SparesWhoeverIsInTheAirOnThatBeat()
        {
            Stand(new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, -8f));
            ToStage(0);
            Until(() => _strikes.Any(one => one.Blow == DrumBlow.Ground), 240f, "The ground jumps", () =>
            {
                // The first leaves the ground a little before each stroke, as a player would; the second never does.
                bool up = _brain.Clock.Until(_brain.Clock.StrokeAfter(_brain.Clock.Beats)) < 0.2f || _brain.Clock.InBeat < 0.25f;
                _targets[0] = new BossTarget(0, new Vector3(0f, up ? 0.8f : 0f, 0f), true);
                _strikes.Clear();
            });
            Assert.That(_strikes.Where(one => one.Blow == DrumBlow.Ground).Select(one => one.Id), Is.EqualTo(new[] { 1 }), "However far away.");
        }

        [Test]
        public void Broadside_MissesWhoeverIsBeforeHerOrBehindHer()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Broadside && _brain.Clock.Until(_brain.Cue.Land) < 0.1f, 90f, "Broadside", () => _targets[0] = new BossTarget(0, On(Beside(false, 2.2f)), true));
            Vector2 at = _brain.Position, facing = _brain.Facing, right = new Vector2(facing.y, -facing.x);
            Stand(On(at + facing * 2.2f), On(at + right * 2.2f), On(at - facing * 2.2f), On(at - right * 2.2f));
            _strikes.Clear();
            Run(0.6f);
            Assert.That(_strikes.Select(one => one.Id).OrderBy(id => id), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(_strikes.All(one => one.Blow == DrumBlow.Blast), Is.True, "And each of them once.");
        }

        [Test]
        public void Broadside_IsForWhoeverStaysAtASkin_NotForThePartnerBeforeHer()
        {
            Stand(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f));
            ToStage(0);
            Until(() => _brain.Move == DrumMove.Broadside, 60f, "She has had enough of it", () =>
            {
                _targets[0] = new BossTarget(0, On(_brain.Position + _brain.Facing * 2f), true);
                _targets[1] = new BossTarget(1, On(Beside(false, 2.5f)), true);
            });
            _strikes.Clear();
            Until(() => _brain.Move != DrumMove.Broadside, 6f, "It lands");
            Assert.That(_strikes.Select(one => one.Id), Has.Member(1));
            Assert.That(_strikes.Select(one => one.Id), Has.No.Member(0));
        }

        [Test]
        public void SomebodyLeavesInTheMiddleOfABlow_AndSheGoesOn()
        {
            Stand(new Vector3(0f, 0f, -9f), new Vector3(0f, 0f, 0f));
            ToStage(2);
            for (int i = 0; i < 4; i++)
            {
                Stand(new Vector3(0f, 0f, -9f), On(_brain.Position + _brain.Facing * 2f));
                Until(() => _brain.Move == DrumMove.Strokes, 90f, "A row of blows", () => _targets[1] = new BossTarget(1, On(_brain.Position + _brain.Facing * 2f), true));
                Stand(On(_brain.Position - _brain.Position.normalized * 9f));
                Assert.DoesNotThrow(() => Run(4f));
            }
        }

        [Test]
        public void TheSecondTry_BeginsLikeTheFirst()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Run(40f);
            _brain.Reset();
            Assert.That(_brain.TimeToParry, Is.Zero);
            ToStage(0);
            Run(7f, () => Assert.That(_brain.Move, Is.Not.EqualTo(DrumMove.EverybodyUp), "Not before anybody could have struck her."));
        }

        [Test]
        public void TheCompany_ComesFromTheSecondStageOn_StandsBetweenBeats_AndOneBlowBreaksOne()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Run(40f, () => Assert.That(_brain.Ranks, Is.Empty));
            Make(7);
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            Until(() => _brain.Ranks.Count > 0, 40f, "They march");
            DrumRank rank = _brain.Ranks[0];
            Assert.That(rank.Count, Is.EqualTo(_config.CompanySize));
            Until(() => rank.Gone > _config.CompanyStride, 8f, "The first step");
            Until(() => !rank.Steps, 2f, "They stand");
            float gone = rank.Gone;
            _strikes.Clear();
            Vector2 at = rank.At(2);
            for (int i = 0; i < 6; i++)
            {
                Stand(On(at + rank.Way * 0.5f));
                Step();
            }

            Assert.That(rank.Gone, Is.EqualTo(gone));
            Assert.That(_strikes.Where(one => one.Blow == DrumBlow.Company), Is.Empty, "Between two beats they hurt nobody.");
            Assert.That(_brain.BreakOne(rank, 2), Is.True);
            Assert.That(_brain.BreakOne(rank, 2), Is.False);
            Assert.That(rank.Stands(2), Is.False);
        }

        [Test]
        public void ALance_IsAnnounced_ToWhoeverStandsInItsWay()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            Until(() => _brain.Ranks.Count > 0, 40f, "They march");
            DrumRank rank = _brain.Ranks[0];
            Stand(On(rank.From + rank.Way * 9f + (rank.At(2) - rank.From)));
            _strikes.Clear();
            float told = -1f, since = 0f;
            Until(() => _strikes.Any(one => one.Blow == DrumBlow.Company), 12f, "It meets them", () =>
            {
                float left = _brain.TimeToHeavy(_targets[0], out Vector2? comes);
                if (left > 0f && left < 0.5f && comes.HasValue && told < 0f)
                {
                    told = left;
                    since = 0f;
                }

                since += Dt;
            });
            Assert.That(told, Is.GreaterThan(0.4f));
            Assert.That(since, Is.EqualTo(told).Within(0.06f), "When the sign says so.");
        }

        [Test]
        public void ALance_IsAnnounced_ToWhoeverWalksUpToItBetweenTwoSteps()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            Until(() => _brain.Ranks.Count > 0 && _brain.Ranks[0].Gone > 5f && !_brain.Ranks[0].Steps && _brain.Clock.InBeat < 0.1f, 60f, "They stand in the middle");
            DrumRank rank = _brain.Ranks[0];
            Stand(On(rank.At(2) + rank.Way * 1.5f));
            _strikes.Clear();
            float left = _brain.TimeToHeavy(_targets[0], out Vector2? comes);
            Assert.That(comes.HasValue, Is.True);
            Assert.That(left, Is.GreaterThan(0.15f), "The red sign");
            Run(left + 0.06f);
            Assert.That(_strikes.Any(one => one.Blow == DrumBlow.Company), Is.True, "When the sign says so.");
        }

        [Test]
        public void OutOfStep_TheCompanyFallsApart()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            Until(() => _brain.Ranks.Count > 0, 40f, "They march");
            TakeBeat();
            Assert.That(_brain.Ranks, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void NowhereIsSafe_ForWhoeverStaysThere(int stage)
        {
            // Always before her, always at one side, always behind her, far away at the edge.
            var places = new Func<Vector2>[]
            {
                () => _brain.Position + _brain.Facing * 2.4f,
                () => Beside(false),
                () => Beside(true),
                () => _brain.Position - _brain.Facing * 2f,
                () => _brain.Position.sqrMagnitude > 0.1f ? -_brain.Position.normalized * (Radius - 0.8f) : Vector2.down * (Radius - 0.8f),
            };
            for (int i = 0; i < places.Length; i++)
            {
                Make(11 + i);
                Stand(Vector3.zero);
                ToStage(stage);
                _strikes.Clear();
                Func<Vector2> place = places[i];
                // As fast as one can run, no faster: she can be quicker with a turn.
                Vector2 at = place();
                Until(() => _strikes.Count >= 2, 45f, $"Place {i} in stage {stage}", () =>
                {
                    at = Vector2.MoveTowards(at, place(), 7f * Dt);
                    _targets[0] = new BossTarget(0, On(at), true);
                });
            }
        }

        // ---- stages ----------------------------------------------------------------------------------------------------------------

        [Test]
        public void ANewStage_BeginsWithABarOfItsOwnBeat_AndNoBlow()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(0);
            Assert.That(_brain.Clock.BeatLength, Is.EqualTo(_config.BeatLengths[0]));
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Move == DrumMove.Gather, 12f, "She gathers");
            Assert.That(_brain.Stage, Is.EqualTo(1));
            Assert.That(_brain.Clock.BeatLength, Is.EqualTo(_config.BeatLengths[1]));
            Assert.That(_brain.Share(_brain.Struck(Beside(false), out _)), Is.EqualTo(1f));
            _strikes.Clear();
            _events.Clear();
            Until(() => _brain.Phase == DrumPhase.Marching, 5f, "And marches on");
            Assert.That(_strikes, Is.Empty);
            Assert.That(_events.Count(one => one == DrumEvent.Stroke), Is.InRange(3, 4), "One two, nothing, four.");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void ANewStage_StrikesItsFirstBeatOnce(int stage)
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(stage - 1);
            _brain.HealthLeft = _config.Stages[stage - 1] - 0.01f;
            float time = 0f, stroke = -9f, foot = -9f;
            bool began = false;
            Run(20f, () =>
            {
                time += Dt;
                began |= _brain.Events.Contains(DrumEvent.NewStage);
                if (_brain.Events.Contains(DrumEvent.Stroke))
                {
                    Assert.That(time - stroke, Is.GreaterThan(0.2f), "One stroke");
                    stroke = time;
                }

                if (_brain.Events.Contains(DrumEvent.Foot))
                {
                    Assert.That(time - foot, Is.GreaterThan(0.2f), "One step");
                    foot = time;
                }
            });
            Assert.That(began, Is.True);
        }

        [Test]
        public void SheStaysOnHerGround()
        {
            Stand(new Vector3(0f, 0f, -Radius));
            ToStage(2);
            Run(40f, () => Assert.That(_brain.Position.magnitude, Is.LessThanOrEqualTo(Radius - _config.Edge + 0.01f)));
        }

        [Test]
        public void Beaten_SheDoesNothingMore()
        {
            Stand(new Vector3(0f, 0f, 0f));
            ToStage(1);
            _brain.Beat();
            _strikes.Clear();
            _events.Clear();
            Run(5f);
            Assert.That(_strikes, Is.Empty);
            Assert.That(_events, Has.No.Member(DrumEvent.Stroke));
            _brain.Reset();
            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.Waiting));
            Assert.That(_brain.Position, Is.EqualTo(new Vector2(0f, 9f)));
        }
    }
}
