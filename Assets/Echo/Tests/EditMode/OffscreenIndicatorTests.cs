using Echo.UI;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class OffscreenIndicatorTests
    {
        static readonly Vector2 Margin = new Vector2(0.05f, 0.05f);
        const float Aspect = 16f / 9f;

        [Test]
        public void OnScreen_NoIndicator()
        {
            Assert.That(OffscreenIndicator.TryGetEdgePosition(new Vector3(0.3f, 0.7f, 10f), Margin, Aspect, out _, out _), Is.False);
        }

        [Test]
        public void OnScreenEdge_NoIndicator()
        {
            Assert.That(OffscreenIndicator.TryGetEdgePosition(new Vector3(1f, 0f, 10f), Margin, Aspect, out _, out _), Is.False);
        }

        [Test]
        public void RightOfScreen_PinnedToRightEdgePointingRight()
        {
            bool shown = OffscreenIndicator.TryGetEdgePosition(new Vector3(1.6f, 0.5f, 10f), Margin, Aspect, out Vector2 edge, out float angle);

            Assert.That(shown, Is.True);
            Assert.That(edge.x, Is.EqualTo(0.95f).Within(1e-4f));
            Assert.That(edge.y, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(angle, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void BelowScreen_PinnedToBottomEdgePointingDown()
        {
            OffscreenIndicator.TryGetEdgePosition(new Vector3(0.5f, -2f, 10f), Margin, Aspect, out Vector2 edge, out float angle);

            Assert.That(edge.y, Is.EqualTo(0.05f).Within(1e-4f));
            Assert.That(angle, Is.EqualTo(-90f).Within(1e-3f));
        }

        [Test]
        public void FarCorner_StaysInsideMargins()
        {
            OffscreenIndicator.TryGetEdgePosition(new Vector3(5f, 3f, 10f), Margin, Aspect, out Vector2 edge, out _);

            Assert.That(edge.x, Is.InRange(0.05f - 1e-4f, 0.95f + 1e-4f));
            Assert.That(edge.y, Is.InRange(0.05f - 1e-4f, 0.95f + 1e-4f));
            Assert.That(Mathf.Max(edge.x, edge.y), Is.EqualTo(0.95f).Within(1e-4f), "Should touch the nearest edge.");
        }

        [Test]
        public void BehindCamera_AlwaysShownAndMirrored()
        {
            bool shown = OffscreenIndicator.TryGetEdgePosition(new Vector3(0.3f, 0.5f, -5f), Margin, Aspect, out Vector2 edge, out _);

            Assert.That(shown, Is.True);
            Assert.That(edge.x, Is.EqualTo(0.95f).Within(1e-4f), "A point behind-left projects to the right.");
        }
    }
}
