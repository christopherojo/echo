using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The pictures beside the credits: which, when and where, and the music they come to.</summary>
    public class CreditsReelTests
    {
        const string HoldOn = "EndHoldOn", LetGo = "EndLetGo";

        static CreditsConfig Config => Resources.Load<CreditsConfig>("Credits");

        static CreditsReel Reel(string ending) => new CreditsReel(Config.Reel, ending, Config.ThanksAt);

        struct Seen
        {
            public int Index;
            public float From;
            public float To;
            public int Side;
        }

        /// <summary>Lets the whole page go by, and writes down what comes.</summary>
        /// <param name="pace">How fast the page goes at a time (real s).</param>
        static List<Seen> Watch(CreditsReel reel, Func<float, float> pace, Func<int, bool> isThere = null)
        {
            var seen = new List<Seen>();
            float clock = 0f;
            for (int tick = 0; clock < Config.Length; tick++)
            {
                float now = tick / 60f;
                int came = reel.Tick(1f / 60f, clock, isThere ?? (_ => true));
                if (came >= 0)
                {
                    seen.Add(new Seen { Index = came, From = now, To = now + reel.Stay(came), Side = reel.Side });
                }

                clock += pace(now) / 60f;
            }

            return seen;
        }

        static void AssertCalm(List<Seen> seen)
        {
            for (int i = 1; i < seen.Count; i++)
            {
                Assert.That(seen[i].From - seen[i - 1].From, Is.GreaterThanOrEqualTo(CreditsReel.FlareGap - 0.02f), "One light in two seconds at most.");
                Assert.That(seen[i].Side, Is.EqualTo(-seen[i - 1].Side), "Left and right in turn.");
                Assert.That(seen[i].Index, Is.GreaterThan(seen[i - 1].Index), "In the story's order.");
            }

            for (int i = 2; i < seen.Count; i++)
            {
                Assert.That(seen[i].From, Is.GreaterThanOrEqualTo(seen[i - 2].To - 0.02f), "Never more than two at a time, never two on one side.");
            }
        }

        [TestCase(HoldOn)]
        [TestCase(LetGo)]
        [TestCase("EndStone")]
        [TestCase(null)]
        public void LeftAlone_EveryPictureComes_AtItsTime_LeftAndRightInTurn_NeverMoreThanTwo(string ending)
        {
            CreditsReel reel = Reel(ending);
            List<Seen> seen = Watch(reel, _ => 1f);
            Assert.That(seen.Count, Is.EqualTo(reel.Pictures.Count));
            Assert.That(seen[0].Side, Is.EqualTo(-1));
            AssertCalm(seen);
            foreach (Seen one in seen)
            {
                Assert.That(one.From, Is.EqualTo(reel.Pictures[one.Index].At).Within(0.1f), reel.Pictures[one.Index].Picture);
                Assert.That(one.To - one.From, Is.GreaterThan(3f), "Long enough to be looked at.");
                Assert.That(one.To, Is.LessThan(Config.ThanksAt), "Gone before the thanks.");
            }
        }

        [TestCase(LetGo)]
        [TestCase("EndStone")]
        public void InTheSecondHalfOnly_TheWayIsToldInFewer_FromItsBeginningToItsEnd(string ending)
        {
            float from = Config.ShootAt + 2f;
            var reel = new CreditsReel(Config.Reel, ending, Config.ThanksAt, from);
            string[] all = Reel(ending).Pictures.Select(picture => picture.Picture).ToArray();
            string[] some = reel.Pictures.Select(picture => picture.Picture).ToArray();
            Assert.That(some.Length, Is.InRange(10, all.Length - 5));
            Assert.That(some, Is.Unique);
            Assert.That(some, Is.EqualTo(all.Where(some.Contains)), "In the story's order.");
            Assert.That(some[0], Is.EqualTo(all[0]));
            Assert.That(reel.Pictures[0].At, Is.EqualTo(from).Within(0.01f));
            Assert.That(some.Skip(some.Length - 2).All(picture => picture.StartsWith(ending == LetGo ? "let_" : "stone_")), Is.True, "The ending's own come last.");
            List<Seen> seen = Watch(reel, _ => 1f);
            Assert.That(seen.Count, Is.EqualTo(some.Length));
            AssertCalm(seen);
            Assert.That(seen.All(one => one.To < Config.ThanksAt), Is.True, "Gone before the thanks.");
        }

        [Test]
        public void MadeToGoFaster_TheLightsKeepTheirDistance_AndPicturesAreLeftOut()
        {
            CreditsReel reel = Reel(HoldOn);
            List<Seen> seen = Watch(reel, _ => 4f);
            Assert.That(seen.Count, Is.InRange(8, reel.Pictures.Count - 1));
            AssertCalm(seen);
            AssertCalm(Watch(Reel(LetGo), now => now % 7f < 2.5f ? 4f : 1f));
        }

        [Test]
        public void APictureThatIsNotInMemoryYet_IsWaitedFor()
        {
            CreditsReel reel = Reel(HoldOn);
            Assert.That(reel.Tick(1f, reel.Pictures[0].At + 1f, _ => false), Is.EqualTo(-1));
            Assert.That(reel.Tick(1f, reel.Pictures[0].At + 1f, i => i == 0), Is.EqualTo(0));
            Assert.That(reel.Next, Is.EqualTo(1));
            int asked = 0;
            AssertCalm(Watch(Reel(HoldOn), _ => 1f, i => i % 5 != 4 || ++asked > 60 * (i / 5 + 1)));
        }

        [Test]
        public void EveryBossIsMet_InTheOrderOfTheJourney_AndTheLanternManIsThere()
        {
            string[] names = Reel(null).Pictures.Select(picture => picture.Picture).ToArray();
            string[] met = { "hare", "machine", "guardlord", "ray", "stag", "wayguards", "ram", "pangolin", "keeper", "heron", "hounds", "double", "lanternkeeper" };
            Assert.That(names.Where(met.Contains), Is.EqualTo(met));
            Assert.That(names, Is.Unique);
        }

        [Test]
        public void TheEndingTheyChose_ComesLast_AndTheOtherNever()
        {
            CollectionAssert.AreEqual(new[] { "hold_back", "hold_bound" }, Reel(HoldOn).Pictures.Skip(Reel(null).Pictures.Count).Select(picture => picture.Picture));
            CollectionAssert.AreEqual(new[] { "let_goes", "let_morning" }, Reel(LetGo).Pictures.Skip(Reel(null).Pictures.Count).Select(picture => picture.Picture));
            CollectionAssert.AreEqual(new[] { "stone_still", "stone_square" }, Reel("EndStone").Pictures.Skip(Reel(null).Pictures.Count).Select(picture => picture.Picture));
            Assert.That(Reel(HoldOn).Pictures.Any(picture => picture.Ending == LetGo), Is.False);
            Assert.That(Reel(null).Pictures.All(picture => string.IsNullOrEmpty(picture.Ending)), Is.True, "Without an ending none is shown.");
        }

        [Test]
        public void EveryPicture_IsInTheGame_AtASensibleSize_WithItsCloth()
        {
            CreditsConfig config = Config;
            Assert.That(config.Paint, Is.Not.Null);
            foreach ((string name, bool cloaks) in config.Reel.Select(picture => (picture.Picture, picture.Cloaks)).Append((config.Two, true)))
            {
                var paint = Resources.Load<Texture2D>("CreditsReel/" + name);
                Assert.That(paint, Is.Not.Null, name);
                Assert.That(Mathf.Max(paint.width, paint.height), Is.InRange(512, 1024), name);
                Assert.That((paint.width % 4, paint.height % 4), Is.EqualTo((0, 0)), $"{name} can be compressed.");
                for (int player = 1; player <= 2; player++)
                {
                    var cloth = Resources.Load<Texture2D>($"CreditsReel/{name}_{player}");
                    Assert.That(cloth != null, Is.EqualTo(cloaks), $"{name}, player {player}");
                    Assert.That(cloth == null || (cloth.width == paint.width && cloth.height == paint.height), Is.True, name);
                }
            }
        }

        [Test]
        public void WhoIsLeftAlone_HasPicturesOfTheirOwn_AtTheirEnding([Values(1, 2)] int left)
        {
            ReelPicture[] alone = Config.Reel.Where(picture => picture.Alone).ToArray();
            CollectionAssert.AreEquivalent(new[] { "hold_back", "hold_bound", "let_morning", "stone_still", "stone_square" }, alone.Select(picture => picture.Picture));
            foreach (ReelPicture picture in alone)
            {
                string name = $"{picture.Picture}_alone{left}";
                Assert.That(Resources.Load<Texture2D>("CreditsReel/" + name), Is.Not.Null, name);
                Assert.That(Resources.Load<Texture2D>($"CreditsReel/{name}_{left}") != null, Is.EqualTo(picture.Cloaks), $"{name}: their own cloth");
                Assert.That(Resources.Load<Texture2D>($"CreditsReel/{name}_{3 - left}"), Is.Null, $"{name}: nobody else's");
            }
        }

        [Test]
        public void ThePage_GathersWay_ComesToRest_AndNeverGoesBack()
        {
            Assert.That(CreditsReel.Way(-1f), Is.EqualTo(0f));
            Assert.That(CreditsReel.Way(0.5f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(CreditsReel.Way(1f), Is.EqualTo(1f).Within(0.0001f));
            for (float t = 0f; t < 1f; t += 0.005f)
            {
                float step = CreditsReel.Way(t + 0.005f) - CreditsReel.Way(t);
                Assert.That(step, Is.InRange(0f, 0.0053f), $"at {t}");
            }
        }

        [Test]
        public void TheMusic_IsAsLongAsThePage_AndTheThanksStandToItsEnd()
        {
            AudioClip music = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath).MusicCredits;
            Assert.That(music, Is.Not.Null);
            Assert.That(music.length, Is.InRange(100f, 130f));
            Assert.That(Config.Length, Is.EqualTo(music.length).Within(2f));
            Assert.That(Config.Length - Config.ThanksAt, Is.GreaterThan(8f));
        }

        [Test]
        public void UnderTheCredits_NothingElsePlays_AndNoFightPressesThem()
        {
            var state = new MusicState { Tension = 1f };
            state.SetBiomeTrack(MusicTrack.Dusk, immediate: true);
            state.SetBiomeTrack(MusicTrack.None, fade: 0.9f);
            state.Tick(1f);
            state.SetBiomeTrack(MusicTrack.Credits, immediate: true);
            Assert.That(state.FromVolume, Is.EqualTo(0f));
            Assert.That(state.ToVolume, Is.EqualTo(MusicState.DefaultBaseVolume * MusicState.DefaultMusicVolume).Within(0.0001f), "From its first note.");
            Assert.That(Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath).TenseClip(MusicTrack.Credits), Is.Null);

            var bed = new AmbientBedLogic(BiomeAmbienceKind.MarshNight);
            bed.Tick(2f, false);
            Assert.That(bed.ComputeVolume(1f), Is.GreaterThan(0f));
            bed.IsOver = true;
            bed.Tick(1f, false);
            Assert.That(bed.ComputeVolume(1f), Is.EqualTo(0f));
        }
    }
}
