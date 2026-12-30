using System.Collections.Generic;
using Echo.Story;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// What grows at a name in the second half of the credits, once the shoot has broken through them: small plants after one ending, after the
    /// other small houses. It stands on the line the letters stand on, beside the first or the last of them. Plain data, drawn anew while it grows.
    /// </summary>
    public static class NameGrowth
    {
        /// <summary>How many different ones there are of each.</summary>
        public const int Kinds = 5;

        /// <summary>It has grown after so long (s).</summary>
        public const float Grown = 2.2f;

        static readonly Color Ink = new Color(0.035f, 0.075f, 0.075f, 0.95f);
        static readonly Color StemLight = new Color(0.68f, 0.86f, 0.4f), StemDark = new Color(0.16f, 0.4f, 0.2f);
        static readonly LeafPaint Leaf = new LeafPaint(new Color(0.66f, 0.88f, 0.38f), new Color(0.2f, 0.5f, 0.22f), new Color(0.88f, 1f, 0.62f), Ink);
        static readonly LeafPaint Deep = new LeafPaint(new Color(0.42f, 0.72f, 0.36f), new Color(0.1f, 0.36f, 0.24f), new Color(0.72f, 0.92f, 0.56f), Ink);
        static readonly Color Pear = new Color(1f, 0.96f, 0.9f), Rose = new Color(0.98f, 0.66f, 0.66f), Gold = new Color(1f, 0.79f, 0.36f), Bell = new Color(0.62f, 0.7f, 1f);

        static readonly Color Plaster = new Color(0.97f, 0.9f, 0.76f), PlasterLow = new Color(0.78f, 0.68f, 0.55f), Wood = new Color(0.36f, 0.22f, 0.14f), WoodLight = new Color(0.62f, 0.42f, 0.26f);
        static readonly Color Tile = new Color(0.86f, 0.4f, 0.26f), TileLow = new Color(0.6f, 0.22f, 0.17f), Straw = new Color(0.95f, 0.77f, 0.42f), StrawLow = new Color(0.7f, 0.48f, 0.22f);
        static readonly Color Slate = new Color(0.42f, 0.55f, 0.66f), SlateLow = new Color(0.22f, 0.32f, 0.44f), Canvas = new Color(0.98f, 0.9f, 0.74f), CanvasLow = new Color(0.8f, 0.6f, 0.42f);
        static readonly Color Lit = new Color(1f, 0.86f, 0.42f), Unlit = new Color(0.2f, 0.16f, 0.18f), Turf = new Color(0.55f, 0.78f, 0.34f), TurfLow = new Color(0.2f, 0.45f, 0.22f);

        /// <param name="number">The how manieth name it is: which kind it gets, and how that one looks.</param>
        /// <param name="hand">1: it leans to the right, -1: to the left.</param>
        /// <param name="time">Seconds since it began.</param>
        /// <param name="sway">Seconds, for the air.</param>
        public static void Draw(InkMesh mesh, Growth what, int number, float hand, float time, float sway)
        {
            if (time <= 0f || what == Growth.None)
            {
                return;
            }

            int kind = number % Kinds;
            if (what == Growth.Houses)
            {
                House(mesh, kind, number, hand, time, sway);
            }
            else
            {
                Plant(mesh, kind, number, hand, time, sway);
            }
        }

        // ---- Plants ---------------------------------------------------------------------------------------------------------

        static void Plant(InkMesh mesh, int kind, int number, float hand, float time, float sway)
        {
            var root = new Vector2(hand * 34f, -2f);
            float ground = InkUi.OutBack(InkUi.Part(time, 0f, 0.5f));
            Hill(mesh, new Vector2(root.x, 0f), 27f * ground, 8f * ground);
            switch (kind)
            {
                case 0:
                    Sprig(mesh, root, hand, 92f, 30f, 6, Leaf, time, sway, number);
                    Blossom(mesh, End(root, hand, 92f, 30f, sway, number), 15f, Pear, Gold, InkUi.Part(time, 1.3f, 0.8f), sway * 6f);
                    break;
                case 1:
                    Tuft(mesh, root, hand, time, sway);
                    Stalk(mesh, root + new Vector2(hand * 8f, 0f), hand, 62f, 20f, time, sway, 1);
                    Blossom(mesh, End(root + new Vector2(hand * 8f, 0f), hand, 62f, 20f, sway, 1), 12f, Gold, Wood, InkUi.Part(time, 1.1f, 0.7f), 20f);
                    Stalk(mesh, root + new Vector2(hand * -6f, 0f), hand, 44f, -10f, time - 0.2f, sway, 2);
                    Blossom(mesh, End(root + new Vector2(hand * -6f, 0f), hand, 44f, -10f, sway, 2), 10f, Pear, Gold, InkUi.Part(time, 1.4f, 0.7f), 50f);
                    break;
                case 2:
                    Bells(mesh, root, hand, time, sway);
                    break;
                case 3:
                    // Broad leaves close to the ground, and one bud.
                    for (int i = 0; i < 5; i++)
                    {
                        float open = InkUi.Part(time, 0.12f * i, 1f);
                        float angle = 90f - hand * (-58f + 29f * i) + 1.5f * Mathf.Sin(sway * 1.2f + i);
                        mesh.Leaf(root, angle, (54f - 6f * Mathf.Abs(i - 2)) * InkUi.OutBack(open), 0f, InkUi.InOut(open), 0.27f, i % 2 == 0 ? Leaf : Deep);
                    }

                    Stalk(mesh, root, hand, 72f, 12f, time - 0.4f, sway, 3);
                    Blossom(mesh, End(root, hand, 72f, 12f, sway, 3), 13f, Rose, Gold, InkUi.Part(time, 1.4f, 0.8f), 10f);
                    break;
                default:
                    Sprig(mesh, root, hand, 74f, 46f, 5, Deep, time, sway, number);
                    Sprig(mesh, root + new Vector2(hand * 5f, 0f), -hand, 52f, 18f, 4, Leaf, time - 0.35f, sway, number + 3);
                    break;
            }
        }

        /// <summary>The end of a stalk as tall as this that leans so far to the side.</summary>
        static Vector2 End(Vector2 from, float hand, float tall, float lean, float sway, int number) => On(from, hand, tall, lean, sway, number, 1f);

        static Vector2 On(Vector2 from, float hand, float tall, float lean, float sway, int number, float share) =>
            from + new Vector2(hand * lean * share * share + 2.4f * share * Mathf.Sin(sway * 1.2f + number), tall * share * (1f - 0.08f * share));

        static void Stalk(InkMesh mesh, Vector2 from, float hand, float tall, float lean, float time, float sway, int number)
        {
            const int pieces = 12;
            float come = InkUi.Out(InkUi.Part(time, 0f, 1.1f));
            if (come <= 0f)
            {
                return;
            }

            var way = new Vector2[pieces + 1];
            var half = new float[pieces + 1];
            var edge = new float[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                way[i] = On(from, hand, tall, lean, sway, number, come * i / pieces);
                half[i] = Mathf.Lerp(2.5f, 1.2f, (float)i / pieces);
                edge[i] = half[i] + 1.5f;
            }

            mesh.Stroke(way, edge, Ink, Ink);
            mesh.Stroke(way, half, StemLight, StemDark);
        }

        /// <summary>A twig with leaves left and right in turn.</summary>
        static void Sprig(InkMesh mesh, Vector2 from, float hand, float tall, float lean, int leaves, LeafPaint paint, float time, float sway, int number)
        {
            for (int i = 0; i < leaves; i++)
            {
                float share = 0.22f + 0.74f * i / Mathf.Max(1, leaves - 1);
                float open = InkUi.Part(time, 0.25f + share * 0.75f, 0.8f);
                if (open <= 0f)
                {
                    continue;
                }

                Vector2 at = On(from, hand, tall, lean, sway, number, share);
                float side = i % 2 == 0 ? hand : -hand;
                float up = Mathf.Lerp(84f, 34f, InkUi.Out(open)) + 2f * Mathf.Sin(sway * 1.4f + i);
                float angle = side > 0f ? up : 180f - up;
                mesh.Leaf(at, angle, Mathf.Lerp(38f, 24f, share) * InkUi.OutBack(open), -side * 26f, InkUi.InOut(open), 0.26f, paint);
            }

            Stalk(mesh, from, hand, tall, lean, time, sway, number);
        }

        static void Tuft(InkMesh mesh, Vector2 from, float hand, float time, float sway)
        {
            for (int i = 0; i < 7; i++)
            {
                float open = InkUi.Part(time, 0.07f * i, 0.9f);
                float angle = 90f + (-54f + 18f * i) + 2.5f * Mathf.Sin(sway * 1.3f + i);
                mesh.Leaf(from + new Vector2(hand * (i - 3) * 2.5f, 0f), angle, (30f + 9f * Mathf.Sin(i * 2.1f)) * InkUi.OutBack(open), (i - 3) * -8f, 1f, 0.1f, i % 2 == 0 ? Leaf : Deep);
            }
        }

        /// <summary>A bent stalk with little bells.</summary>
        static void Bells(InkMesh mesh, Vector2 from, float hand, float time, float sway)
        {
            mesh.Leaf(from, 90f + hand * 34f, 52f * InkUi.OutBack(InkUi.Part(time, 0.1f, 0.9f)), hand * 18f, 1f, 0.17f, Deep);
            mesh.Leaf(from, 90f - hand * 52f, 46f * InkUi.OutBack(InkUi.Part(time, 0.3f, 0.9f)), hand * -22f, 1f, 0.18f, Leaf);
            Stalk(mesh, from, hand, 84f, 44f, time, sway, 5);
            for (int i = 0; i < 4; i++)
            {
                float come = InkUi.OutBack(InkUi.Part(time, 1f + 0.16f * i, 0.6f));
                if (come <= 0f)
                {
                    continue;
                }

                Vector2 at = On(from, hand, 84f, 44f, sway, 5, 0.5f + 0.165f * i) + new Vector2(hand * 5f, -5f);
                float size = (12f - i * 1.4f) * come, swing = 1.6f * Mathf.Sin(sway * 1.7f + i);
                var outline = new List<Vector2>();
                for (int k = 0; k <= 14; k++)
                {
                    // Round above, wide and toothed below.
                    float turn = Mathf.PI * k / 14f;
                    outline.Add(at + new Vector2(Mathf.Cos(turn) * size * 0.62f, Mathf.Sin(turn) * size * 0.7f));
                }

                outline.Add(at + new Vector2(-size * 0.8f + swing, -size * 0.95f));
                outline.Add(at + new Vector2(-size * 0.4f + swing, -size * 0.7f));
                outline.Add(at + new Vector2(swing, -size * 1.05f));
                outline.Add(at + new Vector2(size * 0.4f + swing, -size * 0.7f));
                outline.Add(at + new Vector2(size * 0.8f + swing, -size * 0.95f));
                mesh.Patch(outline, at, Color.Lerp(Bell, Color.white, 0.45f), Bell);
                mesh.Line(outline, 0.9f, Ink, closed: true);
            }
        }

        /// <summary>Five petals round a heart, opening.</summary>
        static void Blossom(InkMesh mesh, Vector2 at, float size, Color petal, Color heart, float open, float turned)
        {
            if (open <= 0f)
            {
                return;
            }

            float wide = InkUi.OutBack(open);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = (90f + 72f * i + turned * 0.1f) * Mathf.Deg2Rad;
                    var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float round = size * 0.5f * wide + (pass == 0 ? 1.8f : 0f);
                    Vector2 centre = at + way * (size * 0.58f * wide);
                    Round(mesh, centre, round, round * 0.86f, pass == 0 ? Ink : Color.Lerp(petal, Color.white, 0.4f), pass == 0 ? Ink : petal, angle);
                }
            }

            Round(mesh, at, size * 0.3f * wide, size * 0.3f * wide, heart, heart, 0f);
        }

        static void Round(InkMesh mesh, Vector2 at, float along, float across, Color middle, Color edge, float turned)
        {
            var outline = new Vector2[16];
            float cos = Mathf.Cos(turned), sin = Mathf.Sin(turned);
            for (int i = 0; i < outline.Length; i++)
            {
                float turn = Mathf.PI * 2f * i / outline.Length;
                float x = Mathf.Cos(turn) * along, y = Mathf.Sin(turn) * across;
                outline[i] = at + new Vector2(x * cos - y * sin, x * sin + y * cos);
            }

            mesh.Patch(outline, at, middle, edge);
        }

        // ---- Houses ---------------------------------------------------------------------------------------------------------

        static void House(InkMesh mesh, int kind, int number, float hand, float time, float sway)
        {
            // The ground swells first, then the walls rise out of it, then the roof comes down on them, and somebody lights a lamp.
            float ground = InkUi.OutBack(InkUi.Part(time, 0f, 0.5f)), walls = InkUi.OutBack(InkUi.Part(time, 0.2f, 0.6f));
            float roof = InkUi.OutBack(InkUi.Part(time, 0.65f, 0.55f)), light = InkUi.Part(time, 1.4f, 0.5f);
            float middle = hand * 44f;
            Hill(mesh, new Vector2(middle, 0f), 50f * ground, 11f * ground);
            if (walls <= 0f)
            {
                return;
            }

            switch (kind)
            {
                case 0:
                    Tent(mesh, middle, walls, sway);
                    break;
                case 1:
                    Walls(mesh, middle, 25f, 27f * walls, WoodLight, Wood, light, number, planks: true);
                    Gable(mesh, middle, 34f, 27f, 33f, roof, Straw, StrawLow);
                    break;
                case 2:
                    Walls(mesh, middle, 22f, 52f * walls, Plaster, PlasterLow, light, number, planks: false);
                    Gable(mesh, middle, 29f, 52f, 34f, roof, Tile, TileLow);
                    Smoke(mesh, new Vector2(middle + 13f, 84f), light, sway);
                    break;
                case 3:
                    Stall(mesh, middle, walls, roof);
                    break;
                default:
                    // Two that lean on each other.
                    Walls(mesh, middle + 17f, 17f, 34f * walls, WoodLight, Wood, light, number + 1, planks: true);
                    Gable(mesh, middle + 17f, 23f, 34f, 24f, roof, Straw, StrawLow);
                    Walls(mesh, middle - 13f, 17f, 62f * walls, Plaster, PlasterLow, light, number, planks: false);
                    Gable(mesh, middle - 13f, 23f, 62f, 38f, roof, Slate, SlateLow);
                    break;
            }
        }

        /// <summary>A little ground to stand on.</summary>
        public static void Hill(InkMesh mesh, Vector2 at, float wide, float tall)
        {
            if (wide <= 1f)
            {
                return;
            }

            var outline = new List<Vector2>();
            for (int i = 0; i <= 14; i++)
            {
                float turn = Mathf.PI * i / 14f;
                outline.Add(at + new Vector2(Mathf.Cos(turn) * wide, -5f + Mathf.Sin(turn) * tall));
            }

            outline.Add(at + new Vector2(-wide * 0.6f, -10f));
            outline.Add(at + new Vector2(wide * 0.6f, -10f));
            mesh.Patch(outline, at + new Vector2(0f, -4f), Turf, TurfLow);
        }

        static void Walls(InkMesh mesh, float x, float half, float tall, Color high, Color low, float light, int number, bool planks)
        {
            var corners = new[] { new Vector2(x - half, 0f), new Vector2(x + half, 0f), new Vector2(x + half, tall), new Vector2(x - half, tall) };
            mesh.Shape(low, high, corners);
            if (planks)
            {
                for (float at = x - half + 8f; at < x + half - 2f; at += 9f)
                {
                    mesh.Line(new[] { new Vector2(at, 1f), new Vector2(at + 0.6f, tall - 1f) }, 0.5f, new Color(Ink.r, Ink.g, Ink.b, 0.45f));
                }
            }
            else if (tall > 30f)
            {
                // Timber in the plaster.
                float beam = tall * 0.5f;
                mesh.Line(new[] { new Vector2(x - half, beam), new Vector2(x + half, beam) }, 1.7f, Wood);
                mesh.Line(new[] { new Vector2(x - half + 2f, beam), new Vector2(x - half * 0.35f, tall - 1f) }, 1.4f, Wood);
                mesh.Line(new[] { new Vector2(x + half - 2f, beam), new Vector2(x + half * 0.35f, tall - 1f) }, 1.4f, Wood);
            }

            mesh.Line(corners, 1.3f, Ink, closed: true);
            Color lamp = Color.Lerp(Unlit, Lit, InkUi.InOut(light));
            if (tall > 18f)
            {
                float door = half * 0.3f, side = number % 2 == 0 ? -1f : 1f;
                float at = x + side * half * 0.38f;
                float height = Mathf.Min(17f, tall * 0.62f);
                Opening(mesh, at, 0f, door, height, Wood, Color.Lerp(Wood, Unlit, 0.5f));
                Opening(mesh, x - side * half * 0.42f, Mathf.Min(9f, tall * 0.3f), half * 0.24f, 9f, lamp, lamp);
                if (tall > 40f)
                {
                    Opening(mesh, x, tall * 0.64f, half * 0.26f, 10f, lamp, lamp);
                }
            }
        }

        /// <summary>A door or a window, round above.</summary>
        static void Opening(InkMesh mesh, float x, float y, float half, float tall, Color high, Color low)
        {
            var corners = new[]
            {
                new Vector2(x - half, y), new Vector2(x + half, y), new Vector2(x + half, y + tall * 0.72f), new Vector2(x + half * 0.55f, y + tall * 0.95f),
                new Vector2(x, y + tall), new Vector2(x - half * 0.55f, y + tall * 0.95f), new Vector2(x - half, y + tall * 0.72f),
            };
            mesh.Shape(low, high, corners);
            mesh.Line(corners, 0.9f, Ink, closed: true);
        }

        static void Gable(InkMesh mesh, float x, float half, float on, float tall, float come, Color high, Color low)
        {
            if (come <= 0f)
            {
                return;
            }

            // It comes down from a little above, and settles.
            float y = on - 3f + (1f - Mathf.Min(1f, come)) * 26f;
            tall *= Mathf.Lerp(0.5f, 1f, come);
            var corners = new[] { new Vector2(x - half, y), new Vector2(x + half, y), new Vector2(x + half * 0.42f, y + tall * 0.62f), new Vector2(x, y + tall), new Vector2(x - half * 0.42f, y + tall * 0.62f) };
            mesh.Shape(low, high, corners);
            for (int row = 1; row < 4; row++)
            {
                // Rows of tiles, or bundles of straw.
                float up = row * 0.21f;
                float wide = half * Mathf.Lerp(1f, 0.42f, up / 0.62f) - 2f;
                if (wide > 4f)
                {
                    mesh.Line(new[] { new Vector2(x - wide, y + tall * up), new Vector2(x, y + tall * up - 2f), new Vector2(x + wide, y + tall * up) }, 0.7f, new Color(low.r * 0.6f, low.g * 0.6f, low.b * 0.6f, 0.8f));
                }
            }

            mesh.Line(corners, 1.5f, Ink, closed: true);
        }

        static void Tent(InkMesh mesh, float x, float come, float sway)
        {
            float tall = 56f * come;
            var left = new[] { new Vector2(x - 38f, 0f), new Vector2(x - 7f, 0f), new Vector2(x, tall), new Vector2(x - 14f, tall * 0.52f) };
            var right = new[] { new Vector2(x + 7f, 0f), new Vector2(x + 38f, 0f), new Vector2(x + 14f, tall * 0.52f), new Vector2(x, tall) };
            mesh.Shape(Unlit, Wood, new Vector2(x - 8f, 0f), new Vector2(x + 8f, 0f), new Vector2(x, tall * 0.96f));
            mesh.Shape(CanvasLow, Canvas, left);
            mesh.Shape(Color.Lerp(CanvasLow, Wood, 0.2f), Color.Lerp(Canvas, CanvasLow, 0.35f), right);
            mesh.Line(left, 1.3f, Ink, closed: true);
            mesh.Line(right, 1.3f, Ink, closed: true);
            mesh.Line(new[] { new Vector2(x, tall), new Vector2(x, tall + 13f * come) }, 1.3f, Ink);
            float air = 2.5f * Mathf.Sin(sway * 2.6f);
            var flag = new[] { new Vector2(x + 1f, tall + 4f * come), new Vector2(x + 19f * come, tall + 9f * come + air), new Vector2(x + 1f, tall + 14f * come) };
            mesh.Shape(TileLow, Tile, flag);
            mesh.Line(flag, 0.9f, Ink, closed: true);
        }

        /// <summary>A stall on the market: two posts, a counter with fruit on it, a striped cloth over it.</summary>
        static void Stall(InkMesh mesh, float x, float walls, float roof)
        {
            const float half = 31f;
            float tall = 40f * walls;
            mesh.Line(new[] { new Vector2(x - half + 3f, 0f), new Vector2(x - half + 3f, tall) }, 2.2f, Ink);
            mesh.Line(new[] { new Vector2(x + half - 3f, 0f), new Vector2(x + half - 3f, tall) }, 2.2f, Ink);
            var counter = new[] { new Vector2(x - half + 1f, 0f), new Vector2(x + half - 1f, 0f), new Vector2(x + half - 1f, 15f * walls), new Vector2(x - half + 1f, 15f * walls) };
            for (int i = 0; i < 5; i++)
            {
                Round(mesh, new Vector2(x - 20f + i * 10f, 17f * walls + 2f), 6.2f * walls, 6.2f * walls, Ink, Ink, 0f);
                Round(mesh, new Vector2(x - 20f + i * 10f, 17f * walls + 2f), 4.7f * walls, 4.7f * walls, i % 2 == 0 ? Gold : Tile, i % 2 == 0 ? StrawLow : TileLow, 0f);
            }

            mesh.Shape(Wood, WoodLight, counter);
            mesh.Line(counter, 1.3f, Ink, closed: true);
            if (roof <= 0f)
            {
                return;
            }

            const int stripes = 6;
            float wide = (half * 2f + 10f) / stripes, y = tall + (1f - Mathf.Min(1f, roof)) * 20f;
            for (int i = 0; i < stripes; i++)
            {
                float from = x - half - 5f + i * wide;
                float high = Mathf.Lerp(from, x, 0.22f), highTo = Mathf.Lerp(from + wide, x, 0.22f);
                var cloth = new[]
                {
                    new Vector2(from, y - 3f), new Vector2(from + wide * 0.5f, y - 8f), new Vector2(from + wide, y - 3f), new Vector2(highTo, y + 20f * roof), new Vector2(high, y + 20f * roof),
                };
                mesh.Shape(i % 2 == 0 ? TileLow : CanvasLow, i % 2 == 0 ? Tile : Canvas, cloth);
                mesh.Line(cloth, 1f, Ink, closed: true);
            }
        }

        static void Smoke(InkMesh mesh, Vector2 from, float light, float sway)
        {
            for (int i = 0; i < 3 && light > 0f; i++)
            {
                float way = Mathf.Repeat(sway * 0.35f + i / 3f, 1f);
                float seen = light * 0.55f * Mathf.Sin(way * Mathf.PI);
                Color grey = new Color(1f, 0.97f, 0.92f, seen);
                float size = Mathf.Lerp(3f, 9f, way);
                Round(mesh, from + new Vector2(8f * way * way + 3f * Mathf.Sin(way * 6f), 34f * way), size, size * 0.8f, grey, new Color(grey.r, grey.g, grey.b, seen * 0.4f), 0f);
            }
        }
    }
}
