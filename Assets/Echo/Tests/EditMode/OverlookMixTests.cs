using System.Collections.Generic;
using Echo.CameraRig;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Several views at once on the one shared camera. The numbers are the salt pans': the refuge looks out low over the sea, the pool
    /// behind it is seen from high above.
    /// </summary>
    public class OverlookMixTests
    {
        const float Step = 1f / 60f;
        static readonly OverlookPicture Usual = new OverlookPicture(38f, 18f, 0f, 0f);
        static readonly OverlookPicture Refuge = new OverlookPicture(4f, 21f, 0.56f, 90f);
        static readonly OverlookPicture Pool = new OverlookPicture(50f, 27f, 0f, 40f);

        /// <summary>One overlook as the scene runs it.</summary>
        sealed class Place
        {
            public readonly OverlookMix.View View;
            readonly OverlookMix _mix;
            readonly float _smoothing;
            float _speed;
            public float Wanted;

            public Place(OverlookMix mix, OverlookPicture picture, float smoothing, float share = 0f)
            {
                _mix = mix;
                _smoothing = smoothing;
                View = mix.Add();
                View.Picture = picture;
                View.Share = share;
                Wanted = share;
            }

            public void Run()
            {
                float wanted = View.Off ? 0f : Wanted;
                View.Wanted = wanted > 0f;
                float share = Mathf.SmoothDamp(View.Share, wanted, ref _speed, _smoothing, Mathf.Infinity, Step);
                View.Share = wanted <= 0f && share < 0.002f ? 0f : share;
                _mix.Tick(View, Step);
            }
        }

        static void Same(OverlookPicture is_, OverlookPicture wanted, float within = 0.001f)
        {
            Assert.That(is_.Pitch, Is.EqualTo(wanted.Pitch).Within(within));
            Assert.That(is_.Distance, Is.EqualTo(wanted.Distance).Within(within));
            Assert.That(is_.Below, Is.EqualTo(wanted.Below).Within(within));
            Assert.That(is_.ClearAir, Is.EqualTo(wanted.ClearAir).Within(within));
        }

        [Test]
        public void NobodyAsking_IsTheOrdinaryView() => Same(new OverlookMix().Over(Usual), Usual);

        [Test]
        public void OneAlone_IsItsShareOfTheWay_AsBefore_AlsoWhileItIsSwitchedOff()
        {
            var mix = new OverlookMix();
            var refuge = new Place(mix, Refuge, 0.55f);
            refuge.Wanted = 1f;
            for (int i = 0; i < 200; i++)
            {
                refuge.View.Off = i > 100;
                refuge.Run();
                float share = refuge.View.Share;
                Same(mix.Over(Usual), new OverlookPicture(Mathf.Lerp(38f, 4f, share), Mathf.Lerp(18f, 21f, share), 0.56f * share, 90f * share));
            }
        }

        /// <summary>The cause of N234: the party runs from the refuge onto the pool, whose view had to fight the refuge's for the camera.</summary>
        [TestCase(true, 1f)]
        [TestCase(false, 1f)]
        [TestCase(true, 0.6f)]
        [TestCase(false, 0.6f)]
        public void TheRefugeFadesOutWhileThePoolFadesIn_InWhicheverOrderTheyRun(bool refugeFirst, float left)
        {
            var mix = new OverlookMix();
            var refuge = new Place(mix, Refuge, 0.55f, left);
            var pool = new Place(mix, Pool, 0.7f);
            refuge.View.Off = true;
            pool.Wanted = 1f;
            OverlookPicture before = mix.Over(Usual);
            for (int i = 0; i < 240; i++)
            {
                (refugeFirst ? refuge : pool).Run();
                (refugeFirst ? pool : refuge).Run();
                OverlookPicture now = mix.Over(Usual);
                float time = (i + 1) * Step;
                Assert.That(Mathf.Abs(now.Pitch - before.Pitch), Is.LessThan(5f), $"No jump at {time:0.00} s.");
                Assert.That(Mathf.Abs(now.Distance - before.Distance), Is.LessThan(0.6f), $"No jump at {time:0.00} s.");
                if (time >= OverlookMix.GiveWayTime + 2f * Step)
                {
                    float share = pool.View.Share;
                    Same(now, new OverlookPicture(Mathf.Lerp(38f, 50f, share), Mathf.Lerp(18f, 27f, share), 0f, 40f * share), 0.01f);
                }

                before = now;
            }

            Same(before, Pool, 0.2f);
        }

        [Test]
        public void TheOrderChangesNothing()
        {
            var results = new List<OverlookPicture>();
            foreach (bool refugeFirst in new[] { true, false })
            {
                var mix = new OverlookMix();
                var refuge = new Place(mix, Refuge, 0.55f, 1f);
                var pool = new Place(mix, Pool, 0.7f);
                refuge.View.Off = true;
                pool.Wanted = 1f;
                for (int i = 0; i < 12; i++)
                {
                    (refugeFirst ? refuge : pool).Run();
                    (refugeFirst ? pool : refuge).Run();
                    results.Add(mix.Over(Usual));
                }
            }

            for (int i = 0; i < 12; i++)
            {
                // Whether the other one is wanted may be known one frame later.
                Assert.That(results[i].Pitch, Is.EqualTo(results[i + 12].Pitch).Within(4f), $"Frame {i}");
            }
        }

        [Test]
        public void TwoSwitchedOnAtOnce_ShareIt_AndNothingJumpsAsTheSecondComesAndGoes()
        {
            var mix = new OverlookMix();
            var refuge = new Place(mix, Refuge, 0.55f, 1f);
            var pool = new Place(mix, Pool, 0.7f);
            float before = mix.Over(Usual).Pitch;
            for (int i = 0; i < 600; i++)
            {
                pool.Wanted = i < 300 ? 1f : 0f;
                refuge.Run();
                pool.Run();
                float pitch = mix.Over(Usual).Pitch;
                Assert.That(Mathf.Abs(pitch - before), Is.LessThan(1.5f), $"Frame {i}");
                Assert.That(pitch, Is.InRange(3.9f, 50.1f));
                before = pitch;
                if (i == 299)
                {
                    Assert.That(pitch, Is.EqualTo(27f).Within(0.3f), "Half each.");
                }
            }

            Assert.That(before, Is.EqualTo(4f).Within(0.1f));
        }

        [Test]
        public void OnceItHasFadedAndIsWantedAgain_AViewIsAsGoodAsNew()
        {
            var mix = new OverlookMix();
            var refuge = new Place(mix, Refuge, 0.55f, 1f);
            var pool = new Place(mix, Pool, 0.7f);
            refuge.View.Off = true;
            pool.Wanted = 1f;
            for (int i = 0; i < 400; i++)
            {
                refuge.Run();
                pool.Run();
            }

            pool.View.Off = true;
            pool.View.Share = 0f;
            refuge.View.Off = false;
            refuge.Wanted = 1f;
            refuge.Run();
            Assert.That(mix.Over(Usual).Pitch, Is.EqualTo(Mathf.Lerp(38f, 4f, refuge.View.Share)).Within(0.001f));
        }
    }
}
