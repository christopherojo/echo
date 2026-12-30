using System.Collections.Generic;
using System.Linq;
using Echo.Capital;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Whether the large bars of a duel leave the edge at the top to those it belongs to: the players' corners with their life, echoes, flasks and
    /// what waits for them, the party's level, and what each has chosen. Calculated from what is really drawn, for the screens people have, whatever
    /// size the one of the test has: every canvas grows in its own way.
    /// </summary>
    static class ScreenRoom
    {
        static readonly Vector2[] Screens = { new Vector2(1600f, 900f), new Vector2(1920f, 1080f), new Vector2(1728f, 1080f), new Vector2(2560f, 1080f), new Vector2(3440f, 1440f) };
        static readonly string[] AtTheEdge = { "Health Bar P", "Choices P", "Chosen P", "Party Level" };

        /// <summary>A light has faded out so far from its middle, seen from the edge of its picture.</summary>
        const float LightSeen = 0.7f;

        public static void LeavesTheEdgeAlone(DuelBars bars, int players)
        {
            RectTransform[] corners = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(one => AtTheEdge.Any(one.name.StartsWith)).ToArray();
            Assert.That(corners.Count(one => one.name.StartsWith("Health Bar P")), Is.EqualTo(players));
            Assert.That(corners.Any(one => one.name == "Party Level") && corners.Any(one => one.name.StartsWith("Chosen P")), Is.True);
            foreach (Vector2 screen in Screens)
            {
                (string name, Rect at)[] own = Drawn((RectTransform)bars.transform, Vector2.zero, ScaleOf(bars.GetComponent<CanvasScaler>(), screen)).ToArray();
                Assert.That(own.Length, Is.GreaterThan(2));
                Assert.That(own.All(one => Mathf.Abs(one.at.center.x) + one.at.width * 0.5f < screen.x * 0.5f), Is.True, "All of it is on the screen");
                foreach (RectTransform corner in corners)
                {
                    float scale = ScaleOf(corner.GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>(), screen);
                    Vector2 root = Vector2.Scale(corner.anchorMin - Vector2.one * 0.5f, screen) + corner.anchoredPosition * scale;
                    foreach ((string name, Rect at) theirs in Drawn(corner, root, scale))
                    {
                        foreach ((string name, Rect at) one in own)
                        {
                            Assert.That(one.at.Overlaps(theirs.at), Is.False, $"{screen.x} by {screen.y}: {one.name} {one.at} lies over {corner.name}/{theirs.name} {theirs.at}");
                        }
                    }
                }
            }
        }

        /// <summary>As a CanvasScaler does it.</summary>
        static float ScaleOf(CanvasScaler scaler, Vector2 screen)
        {
            Vector2 by = screen / scaler.referenceResolution;
            return scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand ? Mathf.Min(by.x, by.y)
                : scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Shrink ? Mathf.Max(by.x, by.y)
                : Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(by.x, 2f), Mathf.Log(by.y, 2f), scaler.matchWidthOrHeight));
        }

        /// <summary>Everything that is seen below a root, in pixels from the middle of the screen.</summary>
        static IEnumerable<(string name, Rect at)> Drawn(RectTransform root, Vector2 place, float scale)
        {
            foreach (Graphic one in root.GetComponentsInChildren<Graphic>())
            {
                float alpha = one.GetComponentsInParent<CanvasGroup>().Aggregate(one.color.a, (seen, group) => seen * group.alpha);
                if (!one.isActiveAndEnabled || alpha < 0.02f || one is Image image && image.sprite == null)
                {
                    continue;
                }

                Rect at = RectOf(root, one.rectTransform);
                if (one.name.EndsWith("Light") || one.name == "Glow")
                {
                    at = new Rect(at.center - at.size * (0.5f * LightSeen), at.size * LightSeen);
                }

                foreach (RectMask2D window in one.GetComponentsInParent<RectMask2D>())
                {
                    // Outside of it nothing is drawn.
                    Rect open = RectOf(root, window.rectTransform);
                    Vector2 least = Vector2.Max(at.min, open.min), most = Vector2.Min(at.max, open.max);
                    at = new Rect(least, Vector2.Max(most - least, Vector2.zero));
                }

                if (at.width > 0f && at.height > 0f)
                {
                    yield return (one.name, new Rect(at.min * scale + place, at.size * scale));
                }
            }
        }

        /// <summary>Only petals and blots are turned, and those reach no further then.</summary>
        static Rect RectOf(RectTransform root, RectTransform part)
        {
            Vector2 middle = root.InverseTransformPoint(part.TransformPoint(part.rect.center)), grown = part.lossyScale / root.lossyScale.x;
            Vector2 size = Vector2.Scale(part.rect.size, new Vector2(Mathf.Abs(grown.x), Mathf.Abs(grown.y)));
            return new Rect(middle - size * 0.5f, size);
        }
    }
}
