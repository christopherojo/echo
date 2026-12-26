using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>From where the end of the lost battle is seen close: never with a player's back before it.</summary>
    public sealed class CloseShotTests
    {
        static readonly Vector3 Memory = new Vector3(-4.5f, 0f, 85.9f);
        static readonly Func<Vector3, Vector3, bool> Open = (_, _) => false;

        readonly CloseShot _south = new CloseShot(0f, 0.8f, -4f, 0f, 1f, 0f, 34f);
        readonly CloseShot _north = new CloseShot(0f, 0.8f, 4f, 0f, 1f, 0f, 34f);

        [Test]
        public void WhoeverStandsBeforeIt_HidesIt_ButNotBesideOrBehindTheTwo()
        {
            Assert.That(_south.IsHiddenBy(Memory + new Vector3(0.3f, 0f, -2f), Memory), Is.True, "In the way.");
            Assert.That(_south.IsHiddenBy(Memory + new Vector3(0.5f, 0f, -4.4f), Memory), Is.True, "On the camera.");
            Assert.That(_south.IsHiddenBy(Memory + new Vector3(3f, 0f, -2f), Memory), Is.False, "Beside.");
            Assert.That(_south.IsHiddenBy(Memory + new Vector3(0f, 0f, 2f), Memory), Is.False, "Behind the two.");
            Assert.That(_south.IsHiddenBy(Memory + new Vector3(0f, 0f, -6f), Memory), Is.False, "Behind the camera.");
        }

        [Test]
        public void TheFirstClearOneIsTaken_AndNoneIfNoneIs()
        {
            var shots = new[] { _south, _north };
            var before = new List<Vector3> { Memory + Vector3.back * 2f };
            Assert.That(CloseShot.FirstClear(shots, Memory, new List<Vector3>(), Open), Is.EqualTo(0));
            Assert.That(CloseShot.FirstClear(shots, Memory, before, Open), Is.EqualTo(1));
            Assert.That(CloseShot.FirstClear(shots, Memory, before, (from, _) => from.z > Memory.z), Is.EqualTo(-1), "A wall in the north.");
        }

        [Test]
        public void TheConfigsShots_AreLow_AndSeeBothFightersWhereTheyMeet()
        {
            var config = ScriptableObject.CreateInstance<TutorialConfig>();
            Assert.That(config.DeathCloseFrom, Is.LessThan(config.DeathCloseCut));
            Assert.That(config.DeathCloseCut, Is.LessThan(config.DeathBlow.Frame), "The thrust itself is in the second picture.");
            Assert.That(config.DeathCloseUntil, Is.GreaterThan(config.DeathBlow.Frame + 60), "And the fall.");
            Assert.That(config.DeathCloseUntil, Is.LessThan(430), "Not longer than the battle.");
            foreach (CloseShot shot in config.DeathCharge.Concat(config.DeathThrust))
            {
                Assert.That(shot.From.y, Is.InRange(0.5f, 1.3f));
                Assert.That(Vector3.Distance(shot.From, shot.Aim), Is.InRange(3f, 6f), "Large in the picture.");
            }
        }
    }
}
