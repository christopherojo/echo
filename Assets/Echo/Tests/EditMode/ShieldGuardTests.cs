using Echo.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class ShieldGuardTests
    {
        static readonly Vector2 Facing = Vector2.up;
        static readonly Vector2 Front = Vector2.down;
        static readonly Vector2 Behind = Vector2.up;

        ShieldConfig _config;
        ShieldGuard _guard;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ShieldConfig>();
            _guard = new ShieldGuard(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void ThreeHeavies_BreakIt_AndTheNextBlowGetsThrough()
        {
            Assert.That(_guard.Take(Facing, Front, heavy: true), Is.EqualTo(GuardResult.Cracked));
            Assert.That(_guard.Take(Facing, Front, heavy: true), Is.EqualTo(GuardResult.Cracked));
            Assert.That(_guard.Take(Facing, Front, heavy: true), Is.EqualTo(GuardResult.Broken));
            Assert.That(_guard.IsBroken, Is.True);
            Assert.That(_guard.Take(Facing, Front, heavy: false), Is.EqualTo(GuardResult.Through));
        }

        [Test]
        public void LightBlows_NeverWearItDown()
        {
            for (int i = 0; i < 20; i++)
            {
                Assert.That(_guard.Take(Facing, Front, heavy: false), Is.EqualTo(GuardResult.Blocked));
            }

            Assert.That(_guard.Damage, Is.Zero);
        }

        [Test]
        public void BlowsFromBehind_GetThrough_WithoutCrackingIt()
        {
            Assert.That(_guard.Take(Facing, Behind, heavy: true), Is.EqualTo(GuardResult.Through));
            Assert.That(_guard.Cracks, Is.Zero);
        }

        [Test]
        public void ItIsWholeAgain_AfterItsTime()
        {
            _guard.Break();
            _guard.Tick(_config.BrokenTime - 0.1f);
            Assert.That(_guard.IsBroken, Is.True);
            _guard.Tick(0.2f);
            Assert.That(_guard.IsBroken, Is.False);
            Assert.That(_guard.Take(Facing, Front, heavy: true), Is.EqualTo(GuardResult.Cracked), "It takes the full number again.");
        }
    }
}
