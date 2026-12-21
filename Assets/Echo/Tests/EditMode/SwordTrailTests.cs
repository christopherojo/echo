using System.Collections.Generic;
using Echo.Combat;
using Echo.Player;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class SwordTrailTests
    {
        static ComboState Combo(out ComboConfig config)
        {
            config = ScriptableObject.CreateInstance<ComboConfig>();
            return new ComboState(config);
        }

        static void Tick(ComboState combo, float seconds, bool light = false)
        {
            combo.Tick(seconds, new ComboInput(light, false, true, false, 0f, Vector2.zero, Vector2.up));
        }

        [Test]
        public void NoAttack_NoTrail()
        {
            ComboState combo = Combo(out _);
            Tick(combo, 0.02f);
            Assert.That(SwordTrailBuffer.ShouldEmit(combo), Is.False);
        }

        [Test]
        public void LightSwing_TrailsOnlyAroundItsCut()
        {
            ComboState combo = Combo(out ComboConfig config);
            AttackStep step = config.Steps[0];
            Tick(combo, 0.01f, light: true);
            Assert.That(SwordTrailBuffer.ShouldEmit(combo), Is.False, "Not during the early wind-up.");

            Tick(combo, step.Startup + step.Active * 0.5f - 0.01f);
            Assert.That(SwordTrailBuffer.ShouldEmit(combo), Is.True, "During the cut.");

            Tick(combo, step.Active * 0.5f + SwordTrailBuffer.Tail + 0.05f);
            Assert.That(SwordTrailBuffer.ShouldEmit(combo), Is.False, "Not through the whole recovery.");
        }

        [Test]
        public void OldSamples_FadeAndDrop()
        {
            var buffer = new SwordTrailBuffer(0.2f);
            buffer.Add(Vector3.zero, Vector3.up, 0f);
            buffer.Add(Vector3.right, Vector3.right + Vector3.up, 0.1f);
            var bases = new List<Vector3>();
            var tips = new List<Vector3>();
            var alphas = new List<float>();

            int rows = buffer.Build(0.1f, bases, tips, alphas);
            Assert.That(rows, Is.EqualTo(SwordTrailBuffer.Subdivisions + 1));
            Assert.That(alphas[0], Is.EqualTo(0.5f).Within(0.001f), "Oldest row is half way through its life.");
            Assert.That(alphas[rows - 1], Is.EqualTo(1f).Within(0.001f), "Newest row is fresh.");

            buffer.Prune(0.25f);
            Assert.That(buffer.Count, Is.EqualTo(1));
            buffer.Prune(0.3f);
            Assert.That(buffer.Count, Is.EqualTo(0));
        }

        [Test]
        public void Ribbon_PassesThroughEverySample()
        {
            var buffer = new SwordTrailBuffer(1f);
            buffer.Add(new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 0f), 0f);
            buffer.Add(new Vector3(1f, 0f, 1f), new Vector3(1f, 1f, 1f), 0.02f);
            buffer.Add(new Vector3(2f, 0f, 0f), new Vector3(2f, 1f, 0f), 0.04f);
            var bases = new List<Vector3>();
            var tips = new List<Vector3>();
            var alphas = new List<float>();

            buffer.Build(0.04f, bases, tips, alphas);
            Assert.That(Vector3.Distance(tips[SwordTrailBuffer.Subdivisions], new Vector3(1f, 1f, 1f)), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(tips[tips.Count - 1], new Vector3(2f, 1f, 0f)), Is.LessThan(0.001f));
        }
    }
}
