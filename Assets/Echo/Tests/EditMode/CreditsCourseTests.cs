using System;
using Echo.Audio;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>How the credits pass, with a shoot in their middle and without.</summary>
    public class CreditsCourseTests
    {
        const float Tick = 1f / 60f;

        static CreditsConfig Config => Resources.Load<CreditsConfig>("Credits");

        static CreditsCourse Course(bool shoot) => new CreditsCourse(shoot ? Config.ShootAt : (float?)null, Config.ThanksAt, Config.Length);

        /// <returns>How long it took (s).</returns>
        static float Until(CreditsCourse course, Func<bool> there, float most, Action<float> meanwhile = null)
        {
            float time = 0f;
            for (; !there() && time < most; time += Tick)
            {
                meanwhile?.Invoke(time);
                course.Tick(Tick);
            }

            Assert.That(there(), Is.True, $"After {time:0.0} s the page is at {course.Clock:0.0}, the shoot at {course.Shoot:0.0}.");
            return time;
        }

        [Test]
        public void WithoutAShoot_PageAndMusicAreOne_AsTheyAlwaysWere()
        {
            CreditsCourse course = Course(false);
            int began = 0;
            float took = Until(course, () => course.AtEnd, 200f, _ =>
            {
                began += course.MusicBegins ? 1 : 0;
                Assert.That(course.IsBeforeShoot || course.Waits, Is.False);
                Assert.That(course.Music, Is.EqualTo(course.Clock).Within(0.1f));
            });
            Assert.That(began, Is.EqualTo(1));
            Assert.That(took, Is.EqualTo(Config.Length + CreditsCourse.Before).Within(0.5f));
            Assert.That(course.Shoot, Is.Zero);
        }

        [Test]
        public void WithoutAShoot_PressingMakesThemFaster_AndTheThanksStillStand()
        {
            CreditsCourse course = Course(false);
            float took = Until(course, () => course.Clock >= Config.ThanksAt, 60f, _ => course.Hurry());
            Assert.That(took, Is.LessThan(35f));
            Assert.That(Until(course, () => course.AtEnd, 20f, _ => course.Hurry()), Is.EqualTo(5f).Within(0.3f));
        }

        [Test]
        public void TheFirstHalf_IsSilent_AndRestsAtTheShoot_WithWhichTheMusicBegins()
        {
            CreditsCourse course = Course(true);
            float before = Until(course, () => course.MusicBegins, 70f, _ =>
            {
                Assert.That(course.Music, Is.LessThan(0f));
                Assert.That(course.MusicBegins, Is.False);
                Assert.That(course.IsBeforeShoot, Is.True);
            });
            Assert.That(before, Is.InRange(Config.ShootAt, Config.ShootAt + 4f));
            Assert.That(course.Music, Is.InRange(0f, 0.1f), "From its first note.");
            Assert.That(course.Clock, Is.EqualTo(Config.ShootAt));
            Assert.That(Config.ShootAt / Config.ThanksAt, Is.InRange(0.4f, 0.6f), "About half way through the names.");
            Until(course, () => course.Waits, 12f, _ => Assert.That(course.Clock, Is.EqualTo(Config.ShootAt)));
            Assert.That(course.Shoot, Is.GreaterThan(ShootDrawing.Grown), "All of it is open.");
            for (int i = 0; i < 6000; i++)
            {
                course.Tick(Tick);
            }

            Assert.That(course.Clock, Is.EqualTo(Config.ShootAt), "However long it is told.");
            Assert.That(course.AtEnd, Is.False);
        }

        [Test]
        public void Pressing_NeverGoesPastTheShoot_AndTheShootTakesItsTime()
        {
            CreditsCourse course = Course(true);
            float before = Until(course, () => course.Shoot > 0f, 70f, _ => course.Hurry());
            Assert.That(before, Is.InRange(10f, 20f));
            float grown = Until(course, () => course.Waits, 12f, _ =>
            {
                course.Hurry();
                Assert.That(course.Clock, Is.EqualTo(Config.ShootAt));
            });
            Assert.That(grown, Is.GreaterThan(ShootDrawing.Grown));
        }

        [Test]
        public void Holding_LeadsToTheShoot_Quickly_ButItComesToRestSoftly()
        {
            CreditsCourse course = Course(true);
            float clock = course.Clock, fastest = 0f, last = 0f;
            float before = Until(course, () => course.Shoot > 0f, 70f, time =>
            {
                if (time > 1.5f)
                {
                    course.ToShoot();
                }

                last = course.Clock - clock;
                fastest = Mathf.Max(fastest, last);
                clock = course.Clock;
            });
            Assert.That(before, Is.InRange(4f, 12f));
            Assert.That(last, Is.LessThan(fastest * 0.1f));
            Assert.That(course.AtEnd, Is.False);
            course.ToShoot();
            Until(course, () => course.Waits, 12f);
        }

        [TestCase(0f)]
        [TestCase(12f)]
        [TestCase(30f)]
        [TestCase(45f)]
        public void TheSecondHalf_ReachesTheThanks_WithTheMusic(float told)
        {
            CreditsCourse course = AtSecondHalf(told);
            int began = 0;
            Until(course, () => course.Clock >= Config.ThanksAt, 120f, _ => began += course.MusicBegins ? 1 : 0);
            float music = course.Music;
            Assert.That(began, Is.Zero, "It only goes on.");
            // Whoever leaves the page in the middle at once is there a little early.
            Assert.That(music, Is.InRange(Config.ThanksAt - 25f, Config.ThanksAt + 3f));
            if (told >= 20f)
            {
                Assert.That(music, Is.EqualTo(Config.ThanksAt).Within(5f));
            }

            Until(course, () => course.AtEnd, 30f);
            Assert.That(course.Music, Is.LessThan(Config.Length + 6f));
        }

        [Test]
        public void IfTheyStayedLong_TheMusicBeginsAnew()
        {
            CreditsCourse course = AtSecondHalf(300f);
            Assert.That(course.Music, Is.LessThan(0f));
            int began = 0;
            Until(course, () => course.AtEnd, 200f, _ => began += course.MusicBegins ? 1 : 0);
            Assert.That(began, Is.EqualTo(1));
            Assert.That(course.Music, Is.LessThan(Config.Length));
        }

        [Test]
        public void TheSecondHalf_GathersWay_AndPressingMakesItFaster()
        {
            CreditsCourse course = AtSecondHalf(20f);
            float clock = course.Clock;
            course.Tick(Tick);
            Assert.That(course.Clock - clock, Is.LessThan(Tick * 0.1f));
            Assert.That(Until(course, () => course.Clock >= Config.ThanksAt, 60f, _ => course.Hurry()), Is.LessThan(25f));
            course.ToShoot();
            Until(course, () => course.AtEnd, 30f);
        }

        static CreditsCourse AtSecondHalf(float told)
        {
            CreditsCourse course = Course(true);
            course.GoOn();
            Assert.That(course.IsPastShoot, Is.True);
            course = Course(true);
            Until(course, () => course.Waits, 80f);
            for (float t = 0f; t < told; t += Tick)
            {
                course.Tick(Tick);
            }

            course.GoOn();
            return course;
        }

        [Test]
        public void TheMusicBeforeTheThanks_IsLongEnoughForTheSecondHalf()
        {
            AudioClip music = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath).MusicCredits;
            Assert.That(music.length, Is.GreaterThan(Config.ThanksAt));
            Assert.That(Config.ThanksAt - Config.ShootAt, Is.InRange(40f, 80f));
        }
    }
}
