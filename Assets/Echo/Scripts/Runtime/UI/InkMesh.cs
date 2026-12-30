using System.Collections.Generic;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// A small drawing of strokes and patches, each with a soft edge of its own, so that it stays smooth without anti-aliasing. Plain data;
    /// <see cref="InkDrawing"/> brings it onto a page.
    /// </summary>
    public sealed class InkMesh
    {
        /// <summary>How wide an edge fades (px).</summary>
        const float Soft = 1.3f;

        public readonly List<Vector2> At = new List<Vector2>();
        public readonly List<Color> Tint = new List<Color>();
        public readonly List<int> Corners = new List<int>();

        public void Clear()
        {
            At.Clear();
            Tint.Clear();
            Corners.Clear();
        }

        int Add(Vector2 at, Color tint)
        {
            At.Add(at);
            Tint.Add(tint);
            return At.Count - 1;
        }

        void Triangle(int a, int b, int c)
        {
            Corners.Add(a);
            Corners.Add(b);
            Corners.Add(c);
        }

        static Color Clear(Color tint) => new Color(tint.r, tint.g, tint.b, 0f);

        /// <summary>A line that swells and thins as a brush draws it, with a light side and a dark one.</summary>
        /// <param name="half">Half as wide as it is at each point.</param>
        /// <param name="left">Its colour on the left of the way it goes.</param>
        public void Stroke(IReadOnlyList<Vector2> way, IReadOnlyList<float> half, Color left, Color right)
        {
            if (way.Count < 2)
            {
                return;
            }

            Color middle = Color.Lerp(left, right, 0.45f);
            int before = -1;
            for (int i = 0; i < way.Count; i++)
            {
                Vector2 along = way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)];
                along = along.normalized;
                var side = new Vector2(-along.y, along.x);
                float wide = half[i];
                int first = Add(way[i] + side * (wide + Soft), Clear(left));
                Add(way[i] + side * wide, left);
                Add(way[i] + side * (wide * 0.1f), middle);
                Add(way[i] - side * wide, right);
                Add(way[i] - side * (wide + Soft), Clear(right));
                for (int k = 0; before >= 0 && k < 4; k++)
                {
                    Triangle(before + k, first + k, first + k + 1);
                    Triangle(before + k, first + k + 1, before + k + 1);
                }

                before = first;
            }
        }

        /// <summary>The same in one colour and width; closed, it goes back to where it began.</summary>
        public void Line(IReadOnlyList<Vector2> way, float half, Color tint, bool closed = false)
        {
            var round = new List<Vector2>(way);
            if (closed)
            {
                round.Add(way[0]);
                round.Add(way[1 % way.Count]);
            }

            var wide = new float[round.Count];
            for (int i = 0; i < wide.Length; i++)
            {
                wide[i] = half;
            }

            Stroke(round, wide, tint, tint);
        }

        /// <summary>A patch round a point from which one sees all of its edge.</summary>
        /// <param name="outline">Counter-clockwise.</param>
        public void Patch(IReadOnlyList<Vector2> outline, Vector2 centre, Color middle, Color edge)
        {
            int heart = Add(centre, middle);
            int count = outline.Count;
            int first = At.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2 along = (outline[(i + 1) % count] - outline[(i + count - 1) % count]).normalized;
                Add(outline[i], edge);
                Add(outline[i] + new Vector2(along.y, -along.x) * Soft, Clear(edge));
            }

            for (int i = 0; i < count; i++)
            {
                int here = first + i * 2;
                int next = first + (i + 1) % count * 2;
                Triangle(heart, here, next);
                Triangle(here, here + 1, next + 1);
                Triangle(here, next + 1, next);
            }
        }

        /// <summary>A patch with straight sides, from below to above in two shades.</summary>
        public void Shape(Color low, Color high, params Vector2[] outline)
        {
            float bottom = float.MaxValue, top = float.MinValue;
            Vector2 centre = Vector2.zero;
            foreach (Vector2 at in outline)
            {
                bottom = Mathf.Min(bottom, at.y);
                top = Mathf.Max(top, at.y);
                centre += at / outline.Length;
            }

            int heart = Add(centre, Color.Lerp(low, high, (centre.y - bottom) / Mathf.Max(0.01f, top - bottom)));
            int first = At.Count;
            int count = outline.Length;
            for (int i = 0; i < count; i++)
            {
                Color shade = Color.Lerp(low, high, (outline[i].y - bottom) / Mathf.Max(0.01f, top - bottom));
                Vector2 before = (outline[i] - outline[(i + count - 1) % count]).normalized, after = (outline[(i + 1) % count] - outline[i]).normalized;
                Vector2 out1 = new Vector2(before.y, -before.x), out2 = new Vector2(after.y, -after.x);
                Add(outline[i], shade);
                Add(outline[i] + (out1 + out2) / Mathf.Max(0.4f, 1f + Vector2.Dot(out1, out2)) * Soft, Clear(shade));
            }

            for (int i = 0; i < count; i++)
            {
                int here = first + i * 2;
                int next = first + (i + 1) % count * 2;
                Triangle(heart, here, next);
                Triangle(here, here + 1, next + 1);
                Triangle(here, next + 1, next);
            }
        }

        /// <summary>
        /// A leaf from its stalk to its tip, painted: the ink round it, a light half and a dark one, the rib between them and a few veins.
        /// </summary>
        /// <param name="angle">Where its tip points (degrees, 0 to the right, 90 up).</param>
        /// <param name="bend">How far it bends on its way (degrees).</param>
        /// <param name="open">0: folded together, 1: flat.</param>
        /// <param name="broad">Half its width against its length.</param>
        public void Leaf(Vector2 from, float angle, float length, float bend, float open, float broad, LeafPaint paint)
        {
            const int steps = 14;
            if (length <= 1f)
            {
                return;
            }

            var rib = new Vector2[steps + 1];
            var half = new float[steps + 1];
            Vector2 at = from;
            for (int i = 0; i <= steps; i++)
            {
                float s = (float)i / steps;
                float turned = (angle + bend * (s - 0.35f)) * Mathf.Deg2Rad;
                rib[i] = at;
                at += new Vector2(Mathf.Cos(turned), Mathf.Sin(turned)) * (length / steps);
                // Broadest before its middle, and drawn out to a tip.
                half[i] = length * broad * Mathf.Lerp(0.16f, 1f, open) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Max(0.0001f, s), 0.78f)), 0.85f);
                if (i == steps)
                {
                    half[i] = 0f;
                }
            }

            Half(rib, half, 1f, 2.1f, paint.Ink, paint.Ink);
            Half(rib, half, -1f, 2.1f, paint.Ink, paint.Ink);
            Half(rib, half, 1f, 0f, paint.Light, Color.Lerp(paint.Light, paint.Dark, 0.35f));
            Half(rib, half, -1f, 0f, Color.Lerp(paint.Light, paint.Dark, 0.6f), paint.Dark);
            float thin = Mathf.Clamp(length * 0.011f, 0.5f, 1.6f);
            for (int i = 3; i < steps - 2; i += 2)
            {
                Vector2 on = (rib[i + 1] - rib[i]).normalized;
                var side = new Vector2(-on.y, on.x);
                for (float hand = -1f; hand <= 1f; hand += 2f)
                {
                    Vector2 to = rib[i] + on * half[i] * 0.55f + side * (hand * half[i] * 0.72f);
                    Stroke(new[] { rib[i], Vector2.Lerp(rib[i], to, 0.55f) + on * (-half[i] * 0.06f), to }, new[] { thin * 0.6f, thin * 0.45f, 0.1f }, paint.Vein, paint.Vein);
                }
            }

            var wide = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                wide[i] = thin * Mathf.Lerp(1.35f, 0.2f, (float)i / steps);
            }

            Stroke(rib, wide, paint.Rib, paint.Rib);
        }

        /// <summary>One side of a leaf, from its rib outwards.</summary>
        void Half(Vector2[] rib, float[] half, float hand, float more, Color inner, Color outer)
        {
            int before = -1;
            for (int i = 0; i < rib.Length; i++)
            {
                Vector2 along = (rib[Mathf.Min(i + 1, rib.Length - 1)] - rib[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 side = new Vector2(-along.y, along.x) * hand;
                Vector2 on = more > 0f && i == rib.Length - 1 ? along * more : Vector2.zero;
                int first = Add(rib[i] + on, inner);
                Add(rib[i] + on + side * (half[i] + more), outer);
                Add(rib[i] + on * 1.6f + side * (half[i] + more + Soft), Clear(outer));
                for (int k = 0; before >= 0 && k < 2; k++)
                {
                    Triangle(before + k, first + k, first + k + 1);
                    Triangle(before + k, first + k + 1, before + k + 1);
                }

                before = first;
            }
        }
    }
}
