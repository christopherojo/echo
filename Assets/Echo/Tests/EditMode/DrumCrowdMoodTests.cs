using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the stands of the Muster Ground do, most of it before a real Drum Captain's brain.</summary>
    public class DrumCrowdMoodTests
    {
        const float Dt = 1f / 60f;

        DrumCaptainConfig _config;
        DrumCaptainBrain _brain;
        DrumCrowdMood _mood;
        DrumCrowdView _calm;
        float _time;
        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly List<(float at, DrumCrowdCall call)> _heard = new List<(float, DrumCrowdCall)>();
        readonly List<float> _strokes = new List<float>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DrumCaptainConfig>();
            _brain = new DrumCaptainBrain(_config, Vector2.zero, 15.5f, new Vector2(0f, 9f), Vector2.up);
            _mood = new DrumCrowdMood();
            _calm = new DrumCrowdView { Phase = DrumPhase.Marching, Runs = true, BeatLength = 0.8f, Struck = true };
            _targets.Clear();
            _targets.Add(new BossTarget(0, new Vector3(0f, 0f, -12f), true));
            _heard.Clear();
            _strokes.Clear();
            _time = 0f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        /// <summary>As the scene does it: first she, then the stands.</summary>
        void Step()
        {
            _time += Dt;
            _brain.Tick(Dt, _targets);
            foreach (DrumEvent one in _brain.Events)
            {
                _mood.Hear(one);
                if (one == DrumEvent.Stroke)
                {
                    _strokes.Add(_time);
                }
            }

            _mood.Tick(Dt, DrumCrowdView.Of(_brain, _config));
            _heard.AddRange(_mood.Calls.Select(call => (_time, call)));
        }

        void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                Step();
            }
        }

        /// <summary>She marches, and nothing happens but what a test wants.</summary>
        void March(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _calm.Beats += Dt / _calm.BeatLength;
                _calm.Stroke = System.Math.Ceiling(_calm.Beats);
                _calm.UntilStroke = (float)(_calm.Stroke - _calm.Beats) * _calm.BeatLength;
                _time += Dt;
                _mood.Tick(Dt, _calm);
                _heard.AddRange(_mood.Calls.Select(call => (_time, call)));
            }
        }

        void StartFight()
        {
            _brain.Begin();
            for (int i = 0; i < 1200 && !(_brain.Fighting && _brain.Clock.Runs && _brain.Clock.Beats >= 0d); i++)
            {
                Step();
            }
        }

        /// <summary>Struck on one skin and then the other until she has lost the beat.</summary>
        void TakeTheBeat()
        {
            for (int i = 0; i < 6000 && _brain.Phase != DrumPhase.OutOfStep; i++)
            {
                foreach (bool left in new[] { true, false })
                {
                    if (_brain.IsLoose(left) && !_brain.IsTight && _brain.Phase != DrumPhase.OutOfStep)
                    {
                        Vector2 side = new Vector2(_brain.Facing.y, -_brain.Facing.x) * (left ? -1f : 1f);
                        _brain.Struck(_brain.Position + side, out _);
                    }
                }

                Step();
            }

            Assert.That(_brain.Phase, Is.EqualTo(DrumPhase.OutOfStep));
        }

        IEnumerable<float> When(params DrumSound[] sounds) => _heard.Where(one => sounds.Contains(one.call.Sound)).Select(one => one.at);

        [Test]
        public void BeforeTheFightOnlyAFewAreThereAndSit()
        {
            Run(4f);
            Assert.That(_mood.Shown, Is.EqualTo(DrumCrowdMood.AFew).Within(0.001f));
            Assert.That(_mood.All.w, Is.GreaterThan(0.9f), "they sit");
            Assert.That(_heard, Is.Empty);
        }

        [Test]
        public void AllAreThereWhenHerFirstStrokeFalls()
        {
            Run(1f);
            StartFight();
            Assert.That(_mood.Shown, Is.EqualTo(1f));
            Assert.That(When(DrumSound.CrowdRoar), Is.Not.Empty, "they greet her");
            Assert.That(When(DrumSound.CrowdCheer), Is.Not.Empty, "and her first stroke");
        }

        [Test]
        public void TheyClapWithHerStrokesAndNeverWithoutOne()
        {
            StartFight();
            float began = _time;
            Run(60f);
            List<float> claps = When(DrumSound.CrowdClap).Where(at => at > began + 0.1f && at < _time - 0.2f).ToList();
            Assert.That(claps.Count, Is.GreaterThan(12));
            foreach (float clap in claps)
            {
                float middle = clap + DrumCrowdMood.ClapAhead;
                Assert.That(_strokes.Min(stroke => Mathf.Abs(stroke - middle)), Is.LessThan(0.04f), $"the clap at {clap:0.00} s has no stroke");
            }
        }

        [Test]
        public void TheyHoldTheirBreathWhileSheLifts()
        {
            March(2f);
            Assert.That(_mood.Hers.x, Is.GreaterThan(0.4f));
            Assert.That(When(DrumSound.CrowdClap), Is.Not.Empty);
            _calm.Struck = false;
            _heard.Clear();
            March(2f);
            Assert.That(When(DrumSound.CrowdClap), Is.Empty);
            Assert.That(_mood.Hers.x, Is.LessThan(0.05f));
            Assert.That(_mood.Murmur, Is.LessThan(0.15f));
        }

        [Test]
        public void WhenTheBeatIsLostItIsSilentAndThenASlowClapFindsItAgain()
        {
            StartFight();
            TakeTheBeat();
            float lost = _time;
            _heard.RemoveAll(one => one.at < lost);
            for (int i = 0; i < 1200 && !(_brain.Clock.Runs && _brain.Clock.Beats >= 0d); i++)
            {
                Step();
            }

            float back = _time, beat = _config.BeatLengths[0];
            Assert.That(_heard.Where(one => one.at > lost + 0.05f && one.at < lost + DrumCrowdMood.Hush - 0.05f), Is.Empty, "silence");
            float[] slow = When(DrumSound.CrowdHands, DrumSound.CrowdClap).Select(at => (back - at - DrumCrowdMood.ClapAhead) / beat).ToArray();
            Assert.That(slow.Length, Is.GreaterThanOrEqualTo(3));
            foreach (float before in slow)
            {
                Assert.That(Mathf.Abs(before - Mathf.Round(before)), Is.LessThan(0.08f), "each on a beat that is still to come");
            }

            Assert.That(slow.Last(), Is.EqualTo(1f).Within(0.08f), "the last one right before the first stroke");
            Assert.That(When(DrumSound.CrowdCheer), Is.Not.Empty);
        }

        [Test]
        public void HoldingOutBringsHalfTheStandsOver()
        {
            float last = 0f;
            foreach (int stage in new[] { 0, 1, 2 })
            {
                _calm.Stage = stage;
                for (int i = 0; i < 65; i++)
                {
                    March(1f);
                    Assert.That(_mood.Support, Is.GreaterThanOrEqualTo(last), "nobody goes back");
                    last = _mood.Support;
                }

                if (stage == 0)
                {
                    Assert.That(_mood.Support, Is.LessThan(0.2f), "most came to see her");
                }
            }

            Assert.That(_mood.Support, Is.EqualTo(0.5f).Within(0.02f));
        }

        [Test]
        public void ASideCheersWhereTheOtherOneGasps()
        {
            March(3f);
            _mood.Hear(DrumEvent.PlayerHit);
            March(0.3f);
            Assert.That(_mood.Hers.z, Is.GreaterThan(0.6f));
            Assert.That(_mood.Theirs.w, Is.GreaterThan(0.6f));
            March(3f);
            _heard.Clear();
            _mood.Hear(DrumEvent.Parried);
            March(0.3f);
            Assert.That(_mood.Hers.w, Is.GreaterThan(0.6f));
            Assert.That(_mood.Theirs.z, Is.GreaterThan(0.6f));
            Assert.That(When(DrumSound.CrowdGasp), Is.Not.Empty);
            Assert.That(When(DrumSound.CrowdAnswer), Is.Not.Empty);
        }

        [Test]
        public void ArmsGoUpWhereTheSnowballsComeFrom()
        {
            _mood.Throw(-0.2f);
            March(Dt);
            Assert.That(_mood.Throwing.x, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(_mood.Throwing.z, Is.GreaterThan(0.9f));
            Assert.That(_heard.Last(one => one.call.Sound == DrumSound.CrowdThrow).call.Ring, Is.EqualTo(0.8f).Within(0.001f));
            March(1f);
            Assert.That(_mood.Throwing.z, Is.Zero);
        }

        [Test]
        public void TheWaveGoesFromOneEndOfTheStandsOverTheNorthToTheOther()
        {
            March(2f);
            _mood.Hear(DrumEvent.Bow);
            var way = new List<float>();
            for (int i = 0; i < 240; i++)
            {
                March(Dt);
                if (_mood.Wave.z > 0.5f)
                {
                    way.Add(Mathf.DeltaAngle(0f, _mood.Wave.x * 360f));
                }
            }

            Assert.That(way.First(), Is.LessThan(-120f));
            Assert.That(way.Last(), Is.GreaterThan(120f));
            Assert.That(way, Is.Ordered);
        }

        [Test]
        public void WhenSheIsBeatenTheyBowAndAreGone()
        {
            StartFight();
            Run(5f);
            _brain.Beat();
            Run(3f);
            Assert.That(_mood.All.z, Is.GreaterThan(0.9f), "they bow");
            Assert.That(_mood.Shown, Is.EqualTo(1f));
            Assert.That(_mood.InAnyOrder);
            Run(5f);
            Assert.That(_mood.Shown, Is.InRange(0.2f, 0.9f));
            Run(8f);
            Assert.That(_mood.Shown, Is.Zero);
            Assert.That(_mood.Murmur, Is.LessThan(0.01f));
        }

        [Test]
        public void NobodyComesForAFightThatWasWonLongAgo([Values] bool seen)
        {
            if (seen)
            {
                Step();
            }

            _brain.Beat();
            Run(0.1f);
            Assert.That(_mood.Shown, Is.Zero);
        }

        [Test]
        public void AfterAWipeTheyAreTheSameAsBefore()
        {
            StartFight();
            Run(20f);
            _brain.Reset();
            Run(3f);
            Assert.That(_mood.Shown, Is.EqualTo(DrumCrowdMood.AFew).Within(0.001f));
            Assert.That(_mood.Support, Is.Zero);
            _heard.Clear();
            StartFight();
            Assert.That(_mood.Shown, Is.EqualTo(1f));
            Assert.That(When(DrumSound.CrowdRoar), Is.Not.Empty);
        }
    }
}
