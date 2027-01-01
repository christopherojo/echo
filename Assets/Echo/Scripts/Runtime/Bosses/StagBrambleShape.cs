using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Puts one bramble together for <see cref="StagBriars"/>: round canes with thorns, and leaves on them. Its foot is at the origin.</summary>
    sealed class StagBrambleShape
    {
        const int Rings = 9, Sides = 5;

        readonly System.Random _dice;
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Color> _colours = new List<Color>();
        readonly List<int> _faces = new List<int>();
        readonly List<Vector3> _tops = new List<Vector3>();

        public StagBrambleShape(int seed) => _dice = new System.Random(seed);

        public float Between(float least, float most) => Mathf.Lerp(least, most, (float)_dice.NextDouble());

        /// <summary>One cane that arches up and comes down outside.</summary>
        /// <param name="angle">Which way (radians).</param>
        /// <param name="wide">How far out it comes down, and how high it gets on the way (m).</param>
        public void Cane(float angle, float wide, float tall, Color bark, Color light, Color thorn)
        {
            float bend = angle + Between(-0.7f, 0.7f);
            var out0 = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var out1 = new Vector3(Mathf.Cos(bend), 0f, Mathf.Sin(bend));
            Vector3 foot = out0 * 0.12f + Vector3.down * 0.25f, crown = out0 * (wide * 0.35f) + Vector3.up * (tall * 1.85f), tip = out1 * (wide * Between(0.95f, 1.2f)) + Vector3.up * (tall * Between(0.15f, 0.45f));
            Vector3 On(float t) => (1f - t) * (1f - t) * foot + 2f * t * (1f - t) * crown + t * t * tip;

            // The cane itself first, ring after ring, for its faces count on that; then what grows on it.
            int first = _points.Count;
            var grows = new (Vector3 at, Vector3 along, Vector3 aside, Vector3 over, float thick)[Rings];
            for (int i = 0; i < Rings; i++)
            {
                float t = i / (Rings - 1f);
                Vector3 at = On(t), along = (On(Mathf.Min(1f, t + 0.05f)) - On(Mathf.Max(0f, t - 0.05f))).normalized;
                Vector3 aside = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, over = Vector3.Cross(aside, along);
                float thick = Mathf.Lerp(0.065f, 0.018f, t);
                grows[i] = (at, along, aside, over, thick);
                for (int k = 0; k < Sides; k++)
                {
                    float round = k * Mathf.PI * 2f / Sides;
                    Vector3 normal = aside * Mathf.Cos(round) + over * Mathf.Sin(round);
                    Add(at + normal * thick, normal, Color.Lerp(bark, light, t * 0.8f + (k == 0 ? 0.2f : 0f)));
                }

                for (int k = 0; i > 0 && k < Sides; k++)
                {
                    int here = first + i * Sides, next = (k + 1) % Sides;
                    Face(here + k, here + next, here - Sides + k);
                    Face(here + next, here - Sides + next, here - Sides + k);
                }
            }

            for (int i = 1; i < Rings - 1; i++)
            {
                (Vector3 at, Vector3 along, Vector3 aside, Vector3 over, float thick) = grows[i];
                float turn = i * 2.4f + angle;
                Spine(at, aside * Mathf.Cos(turn) + over * Mathf.Sin(turn), along, thick, light, thorn);
                Spine(at, aside * Mathf.Cos(turn + 2.6f) + over * Mathf.Sin(turn + 2.6f), along, thick, light, thorn);
                _tops.Add(at);
            }
        }

        /// <summary>A thorn that leans back along its cane.</summary>
        void Spine(Vector3 at, Vector3 out3, Vector3 along, float thick, Color root, Color point)
        {
            Vector3 way = (out3 - along * 0.35f).normalized, aside = Vector3.Cross(way, along).normalized, over = Vector3.Cross(aside, way);
            Vector3 tip = at + way * (thick + Between(0.13f, 0.24f));
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = aside * Mathf.Cos(k * 2.094f) + over * Mathf.Sin(k * 2.094f), b = aside * Mathf.Cos((k + 1) * 2.094f) + over * Mathf.Sin((k + 1) * 2.094f);
                Vector3 normal = (a + b).normalized;
                int first = _points.Count;
                Add(at + way * (thick * 0.6f) + a * 0.034f, normal, root);
                Add(at + way * (thick * 0.6f) + b * 0.034f, normal, root);
                Add(tip, normal, point);
                Face(first, first + 1, first + 2);
            }
        }

        /// <summary>A small leaf on one of the canes that are there, seen from both sides.</summary>
        public void Leaf(Color colour)
        {
            Vector3 at = _tops[_dice.Next(_tops.Count)];
            float turn = Between(0f, 6.28f), size = Between(0.12f, 0.2f);
            Vector3 way = new Vector3(Mathf.Cos(turn), Between(-0.2f, 0.7f), Mathf.Sin(turn)).normalized, aside = Vector3.Cross(way, Vector3.up).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 normal = Vector3.Cross(aside, way).normalized * side;
                int first = _points.Count;
                Add(at, normal, colour);
                Add(at + way * (size * 0.5f) + aside * (size * 0.34f), normal, colour);
                Add(at + way * size, normal, colour);
                Add(at + way * (size * 0.5f) - aside * (size * 0.34f), normal, colour);
                Face(first, first + 1, first + 2);
                Face(first, first + 2, first + 3);
            }
        }

        public Mesh Make(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        void Add(Vector3 at, Vector3 normal, Color colour)
        {
            _points.Add(at);
            _normals.Add(normal);
            _colours.Add(colour.linear); // the shader takes a mesh's colours as they are
        }

        /// <summary>Whichever way round it is seen from the side its normals point to.</summary>
        void Face(int a, int b, int c)
        {
            bool turned = Vector3.Dot(Vector3.Cross(_points[b] - _points[a], _points[c] - _points[a]), _normals[a] + _normals[b] + _normals[c]) < 0f;
            _faces.Add(a);
            _faces.Add(turned ? c : b);
            _faces.Add(turned ? b : c);
        }
    }
}
