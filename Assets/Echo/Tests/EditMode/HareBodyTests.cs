using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The Mill Hare is solid: its body, head and planted legs push players out.</summary>
    public class HareBodyTests
    {
        const float PlayerRadius = 0.35f;

        static readonly Vector2[] Paws =
        {
            new Vector2(-0.6f, 1.2f), new Vector2(0.6f, 1.2f), new Vector2(-0.7f, -1f), new Vector2(0.7f, -1f),
        };

        MillHareConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<MillHareConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Clear_IsNotMoved()
        {
            Assert.That(HareBody.PushOut(new Vector2(4f, 0f), PlayerRadius, _config, Paws), Is.EqualTo(Vector2.zero));
            Assert.That(HareBody.PushOut(new Vector2(0f, -4f), PlayerRadius, _config, Paws), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void InsideTheBody_IsPushedOutTheNearSide()
        {
            var at = new Vector2(0.4f, 0f);
            Vector2 push = HareBody.PushOut(at, PlayerRadius, _config, null);
            Assert.That(push.x, Is.GreaterThan(0f));
            Assert.That((at + push).x, Is.EqualTo(_config.BodyRadius + PlayerRadius).Within(1e-3f));
        }

        [Test]
        public void DeadCentre_StillGetsOut()
        {
            Vector2 push = HareBody.PushOut(Vector2.zero, PlayerRadius, _config, Paws);
            Assert.That(push.magnitude, Is.GreaterThanOrEqualTo(_config.BodyRadius + PlayerRadius - 1e-3f));
        }

        [Test]
        public void APlantedPaw_IsSolidOnItsOwn()
        {
            var paw = new Vector2(1.6f, -1.8f);
            Vector2 at = paw + new Vector2(0.1f, -0.1f);
            Vector2 push = HareBody.PushOut(at, PlayerRadius, _config, new[] { paw });
            Assert.That(Vector2.Distance(at + push, paw), Is.EqualTo(_config.PawRadius + PlayerRadius).Within(1e-3f));
            Assert.That(HareBody.PushOut(at, PlayerRadius, _config, null), Is.EqualTo(Vector2.zero), "Lifted, it blocks nothing.");
        }

        /// <summary>A roll straight across it, pushed out every frame, never comes out the other side.</summary>
        [Test]
        public void RunningStraightThroughTheLegs_GoesRoundOrStops_NeverThrough()
        {
            foreach (float z in new[] { -1f, 0f, 1.2f })
            {
                var at = new Vector2(-3f, z);
                for (int i = 0; i < 120; i++)
                {
                    at.x += 11f / 60f;
                    at += Vector2.ClampMagnitude(HareBody.PushOut(at, PlayerRadius, _config, Paws), _config.ShoveSpeed / 60f);
                    var spine = new Vector2(0f, Mathf.Clamp(at.y, -_config.BodyBack, _config.BodyFront));
                    Assert.That(Vector2.Distance(at, spine), Is.GreaterThan(_config.BodyRadius), $"Inside the body at {at}, from z {z}.");
                }
            }
        }
    }
}
