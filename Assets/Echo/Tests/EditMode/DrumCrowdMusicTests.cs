using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The march of the Muster Ground stays on the Drum Captain's beat.</summary>
    public class DrumCrowdMusicTests
    {
        const string Folder = "Assets/Echo/Audio/DrumCaptain";

        DrumMusicFollow _follow;

        [SetUp]
        public void SetUp() => _follow = new DrumMusicFollow(3);

        DrumMusicTurn Fight(double beats, int stage = 0) => _follow.Tick(DrumPhase.Marching, stage, true, beats);

        [Test]
        public void ItComesInOneBeatBeforeHerFirstStroke()
        {
            Assert.That(_follow.Tick(DrumPhase.Waiting, 0, true, 3d), Is.EqualTo(DrumMusicTurn.GoesOn), "her tired drum has no music");
            Assert.That(_follow.Tick(DrumPhase.Halting, 0, false, 0d), Is.EqualTo(DrumMusicTurn.GoesOn));
            Assert.That(_follow.Tick(DrumPhase.Moving, 0, true, -1.5d), Is.EqualTo(DrumMusicTurn.GoesOn));
            Assert.That(_follow.Tick(DrumPhase.Moving, 0, true, -1d), Is.EqualTo(DrumMusicTurn.Begins));
            Assert.That(_follow.At(-1d), Is.EqualTo(63d).Within(1e-6), "the beat that leads in");
            Assert.That(_follow.At(0d), Is.Zero.Within(1e-6), "the first beat of the first bar");
            Assert.That(Fight(0.1d), Is.EqualTo(DrumMusicTurn.GoesOn));
        }

        [Test]
        public void ItGoesRoundWithoutEnd()
        {
            Fight(0d);
            Assert.That(_follow.At(64d), Is.Zero.Within(1e-6));
            Assert.That(_follow.At(130.5d), Is.EqualTo(2.5d).Within(1e-6));
        }

        [Test]
        public void ItBreaksOffWithTheBeatAndGoesOnFromTheNextSection([Values(DrumPhase.OutOfStep, DrumPhase.OnKnee)] DrumPhase open)
        {
            Fight(0d);
            Fight(20.3d);
            Assert.That(_follow.Tick(open, 0, false, 20.3d), Is.EqualTo(DrumMusicTurn.Breaks));
            Assert.That(_follow.Part, Is.EqualTo(-1));
            Assert.That(_follow.Tick(open, 0, false, 20.3d), Is.EqualTo(DrumMusicTurn.GoesOn), "once");
            Assert.That(Fight(-1d), Is.EqualTo(DrumMusicTurn.Begins));
            Assert.That(_follow.At(0d), Is.EqualTo(32d).Within(1e-6), "the third section, for it broke off in the second");
        }

        [Test]
        public void EachPartOfTheFightHasItsOwnAndRemembersWhereItWas()
        {
            Fight(0d);
            Fight(5d);
            Assert.That(Fight(0d, 1), Is.EqualTo(DrumMusicTurn.Begins));
            Assert.That(_follow.Part, Is.EqualTo(1));
            Assert.That(_follow.At(0d), Is.Zero.Within(1e-6));
            Fight(50d, 1);
            _follow.Tick(DrumPhase.OutOfStep, 1, false, 50d);
            Fight(-0.5d, 1);
            Assert.That(_follow.At(0d), Is.Zero.Within(1e-6), "after the last section the first one");
        }

        [Test]
        public void ANewCountBeginsItAnew()
        {
            Fight(0d);
            Fight(9d);
            Assert.That(Fight(0d), Is.EqualTo(DrumMusicTurn.Begins));
            Assert.That(_follow.At(0d), Is.EqualTo(16d).Within(1e-6));
        }

        [Test]
        public void ThereIsOneLastChordEvenIfSheFallsWhileItIsSilent()
        {
            Fight(0d);
            _follow.Tick(DrumPhase.OutOfStep, 0, false, 0d);
            Assert.That(_follow.Tick(DrumPhase.Beaten, 0, false, 0d), Is.EqualTo(DrumMusicTurn.LastChord));
            Assert.That(_follow.Tick(DrumPhase.Beaten, 0, false, 0d), Is.EqualTo(DrumMusicTurn.GoesOn));
        }

        [Test]
        public void NoChordForAFightThatWasWonLongAgo()
        {
            _follow.Tick(DrumPhase.Waiting, 0, true, 0d);
            Assert.That(_follow.Tick(DrumPhase.Beaten, 0, false, 0d), Is.EqualTo(DrumMusicTurn.GoesOn));
        }

        [Test]
        public void AfterAWipeItFadesAndBeginsFromTheFirstBar()
        {
            Fight(0d);
            Fight(20d);
            Assert.That(_follow.Tick(DrumPhase.Waiting, 0, true, 0d), Is.EqualTo(DrumMusicTurn.Fades));
            Fight(0d);
            Assert.That(_follow.At(0d), Is.Zero.Within(1e-6));
        }

        [Test]
        public void SmallDriftIsMadeUpUnheardAndABigOneAtOnce()
        {
            const double Length = 51.2d;
            Fight(0d);
            Assert.That(Settled(10d, 10.01d), Is.EqualTo(1f), "near enough");
            Assert.That(Settled(10d, 9.95d), Is.GreaterThan(1.003f).And.LessThan(1.01f), "it hurries, but not so that one hears it");
            Assert.That(Settled(10d, 10.05d), Is.LessThan(0.997f).And.GreaterThan(0.99f));
            Assert.That(Settled(0.02d, Length - 0.03d), Is.GreaterThan(1.003f), "over the seam too");
            bool tooFar = false;
            for (int i = 0; i < 120 && !tooFar; i++)
            {
                _follow.Steer(10d, 9.7d, Length, 1f / 60f, out tooFar);
            }

            Assert.That(tooFar);

            float Settled(double wanted, double heard)
            {
                float rate = 1f;
                for (int i = 0; i < 240; i++)
                {
                    rate = _follow.Steer(wanted, heard, Length, 1f / 60f, out bool far);
                    Assert.That(far, Is.False);
                }

                return rate;
            }
        }

        [Test]
        public void EveryMarchIsSixtyFourOfHerBeatsToTheSample()
        {
            var config = ScriptableObject.CreateInstance<DrumCaptainConfig>();
            for (int i = 0; i < config.BeatLengths.Length; i++)
            {
                (int samples, int rate) = Length($"{Folder}/DrumMusic_{i + 1}.wav");
                Assert.That(samples, Is.EqualTo(Mathf.RoundToInt(config.BeatLengths[i] * rate) * DrumMusicFollow.Beats), $"part {i + 1}: run make_drum.py again after changing BeatLengths");
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void EverySoundOfTheStandsHasItsFilesAndNoneTakesAnothersTakes()
        {
            string[] files = Directory.GetFiles(Folder, "Drum*.wav").Select(Path.GetFileNameWithoutExtension).ToArray();
            var taken = new Dictionary<string, DrumSound>();
            foreach (DrumSound sound in System.Enum.GetValues(typeof(DrumSound)))
            {
                string[] own = files.Where(file => file.StartsWith($"Drum{sound}")).ToArray();
                Assert.That(own, Is.Not.Empty, sound.ToString());
                foreach (string file in own)
                {
                    Assert.That(taken.ContainsKey(file), Is.False, $"{file} would play for {sound} too");
                    taken[file] = sound;
                }
            }
        }

        /// <summary>From the file itself: 16 bit, both sides.</summary>
        static (int samples, int rate) Length(string path)
        {
            using var file = new BinaryReader(File.OpenRead(path));
            file.BaseStream.Position = 24;
            int rate = file.ReadInt32();
            file.BaseStream.Position = 40;
            return (file.ReadInt32() / 4, rate);
        }
    }
}
