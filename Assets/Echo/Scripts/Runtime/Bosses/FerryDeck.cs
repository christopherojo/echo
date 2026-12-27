using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One piece of the ferry's rail between two posts.</summary>
    public sealed class FerryRail
    {
        public readonly Vector2 From, To;

        /// <summary>Which of the deck's eight sides it stands on, and which way that looks out over the water.</summary>
        public readonly int Side;
        public readonly Vector2 Out;

        /// <summary>A ramp, drawn up. Nobody breaks through it.</summary>
        public readonly bool IsRamp;

        public bool Broken { get; internal set; }
        public Vector2 Middle => (From + To) * 0.5f;

        internal FerryRail(Vector2 from, Vector2 to, int side, Vector2 outward, bool isRamp)
        {
            From = from;
            To = to;
            Side = side;
            Out = outward;
            IsRamp = isRamp;
        }
    }

    /// <summary>
    /// The ferry's deck seen from above, its middle at nought: a long rectangle with its corners cut, a rail in sections round
    /// it, a drawn-up ramp at each end and a mast in the middle. Engine-free but for its vectors.
    /// </summary>
    public sealed class FerryDeck
    {
        /// <summary>Half its length (x) and half its width (y), and how much of each corner is cut away (m).</summary>
        public readonly Vector2 Half;
        public readonly float Cut, MastRadius;

        readonly List<FerryRail> _rails = new List<FerryRail>();
        readonly Vector2[] _out = new Vector2[8];
        readonly float[] _far = new float[8];

        public FerryDeck(Vector2 half, float cut, float mastRadius, float rampWidth = 5f, float railLength = 4.75f)
        {
            Half = half;
            Cut = cut;
            MastRadius = mastRadius;
            float x = half.x, y = half.y;
            // Clockwise as seen from above, from the western end of the northern side.
            var corners = new[]
            {
                new Vector2(cut - x, y), new Vector2(x - cut, y), new Vector2(x, y - cut), new Vector2(x, cut - y),
                new Vector2(x - cut, -y), new Vector2(cut - x, -y), new Vector2(-x, cut - y), new Vector2(-x, y - cut),
            };
            for (int i = 0; i < 8; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % 8], along = (b - a).normalized;
                _out[i] = new Vector2(-along.y, along.x);
                _far[i] = Vector2.Dot(_out[i], a);
                float length = Vector2.Distance(a, b);
                if (i == 2 || i == 6)
                {
                    float beside = (length - rampWidth) * 0.5f;
                    Add(a, a + along * beside, i, false);
                    Add(a + along * beside, b - along * beside, i, true);
                    Add(b - along * beside, b, i, false);
                    continue;
                }

                int pieces = Mathf.Max(1, Mathf.RoundToInt(length / railLength));
                for (int k = 0; k < pieces; k++)
                {
                    Add(Vector2.Lerp(a, b, k / (float)pieces), Vector2.Lerp(a, b, (k + 1f) / pieces), i, false);
                }
            }
        }

        void Add(Vector2 from, Vector2 to, int side, bool ramp) => _rails.Add(new FerryRail(from, to, side, _out[side], ramp));

        public IReadOnlyList<FerryRail> Rails => _rails;

        public void Mend()
        {
            foreach (FerryRail rail in _rails)
            {
                rail.Broken = false;
            }
        }

        /// <summary>How far it still is to the nearest side (m); below nought it is over the water.</summary>
        public float ToEdge(Vector2 at, out int side)
        {
            float least = float.MaxValue;
            side = 0;
            for (int i = 0; i < 8; i++)
            {
                float left = _far[i] - Vector2.Dot(_out[i], at);
                if (left < least)
                {
                    least = left;
                    side = i;
                }
            }

            return least;
        }

        public float ToEdge(Vector2 at) => ToEdge(at, out _);

        /// <summary>The nearest place at least so far from every side (m), and beside the mast rather than in it.</summary>
        public Vector2 Keep(Vector2 at, float margin, float body = 0f)
        {
            for (int again = 0; again < 3; again++)
            {
                for (int i = 0; i < 8; i++)
                {
                    float over = Vector2.Dot(_out[i], at) - (_far[i] - margin);
                    if (over > 0f)
                    {
                        at -= _out[i] * over;
                    }
                }
            }

            float clear = MastRadius + body, off = at.magnitude;
            return body > 0f && off < clear ? (off > 0.001f ? at / off : Vector2.down) * clear : at;
        }

        /// <summary>The piece of rail nearest to a place on one side.</summary>
        public FerryRail RailAt(Vector2 at, int side)
        {
            FerryRail best = null;
            float least = float.MaxValue;
            foreach (FerryRail rail in _rails)
            {
                if (rail.Side != side)
                {
                    continue;
                }

                Vector2 along = rail.To - rail.From;
                float t = Mathf.Clamp01(Vector2.Dot(at - rail.From, along) / along.sqrMagnitude);
                float gap = Vector2.Distance(at, rail.From + along * t);
                if (gap < least)
                {
                    least = gap;
                    best = rail;
                }
            }

            return best;
        }

        /// <summary>How far out a place lies: 1 at the end or at the side of the deck, along each of its two axes.</summary>
        public Vector2 Outness(Vector2 at) => new Vector2(at.x / Half.x, at.y / Half.y);
    }
}
