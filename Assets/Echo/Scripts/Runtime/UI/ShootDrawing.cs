using System.Collections.Generic;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The green shoot that breaks through the names of the credits: it comes up from below with its neck bent, as a seedling does, presses against
    /// one name until it gives way, then lifts its head and opens its leaves over the lines, from below to above. Plain data, drawn anew for every moment.
    /// All heights and widths in the page's own units.
    /// </summary>
    public sealed class ShootDrawing
    {
        /// <summary>It comes up to the name, presses against it, breaks through and has its height, lifts its head, and all of it is open (s).</summary>
        public const float Reaches = 2.3f, Breaks = 3.1f, Stands = 4f, Lifts = 5f, Grown = 7.4f;

        /// <summary>So far below the middle of the name it comes to rest before it breaks through.</summary>
        const float Under = 40f;

        /// <summary>From one leaf to the next, and how far the neck is long.</summary>
        const float Apart = 84f, Neck = 96f;

        /// <summary>Half as thick as the stem is at its foot and under its head.</summary>
        const float Foot = 11f, Head = 4.6f;

        static readonly Color Ink = new Color(0.02f, 0.075f, 0.055f, 0.95f);
        static readonly Color StemLight = new Color(0.72f, 0.9f, 0.42f), StemDark = new Color(0.2f, 0.47f, 0.22f);

        static readonly LeafPaint Old = new LeafPaint(new Color(0.42f, 0.7f, 0.27f), new Color(0.12f, 0.38f, 0.2f), new Color(0.74f, 0.9f, 0.48f), Ink);
        static readonly LeafPaint Young = new LeafPaint(new Color(0.7f, 0.9f, 0.38f), new Color(0.27f, 0.58f, 0.24f), new Color(0.9f, 1f, 0.66f), Ink);

        readonly float _from;
        readonly float _name;
        readonly float _to;
        readonly List<Vector2> _way = new List<Vector2>();
        readonly List<float> _half = new List<float>();
        readonly List<float> _edge = new List<float>();

        /// <param name="from">Where it comes from, below the screen.</param>
        /// <param name="name">The middle of the name it has to break through.</param>
        /// <param name="to">Where its highest point is once it stands.</param>
        public ShootDrawing(float from, float name, float to)
        {
            _from = from;
            _name = name;
            _to = to;
        }

        /// <summary>The height of its highest point.</summary>
        public float TipAt(float time)
        {
            if (time <= 0f)
            {
                return _from;
            }

            float under = _name - Under;
            if (time < Reaches)
            {
                return Mathf.Lerp(_from, under, 1f - Mathf.Pow(1f - time / Reaches, 2.2f));
            }

            if (time < Breaks)
            {
                // It gives a little, and gives a little more.
                return under + 9f * InkUi.InOut(InkUi.Part(time, Reaches, Breaks - Reaches));
            }

            return Mathf.LerpUnclamped(under + 9f, _to, InkUi.OutBack(InkUi.Part(time, Breaks, Stands - Breaks)));
        }

        /// <summary>How hard it presses against the name, 0 to 1: the name trembles with it.</summary>
        public static float Press(float time) => time < Breaks ? InkUi.InOut(InkUi.Part(time, Reaches - 0.15f, Breaks - Reaches + 0.15f)) : 0f;

        /// <summary>Whether the line at this height is the name it has to break through.</summary>
        public bool IsName(float line) => Mathf.Abs(line - _name) < 1f;

        /// <summary>How far it has pushed the letters of a line apart, 0 to 1.</summary>
        public float Push(float line, float time)
        {
            if (IsName(line))
            {
                return time < Breaks ? 0.09f * Press(time) : Mathf.Max(0.09f, InkUi.OutBack(InkUi.Part(time, Breaks, 0.5f)));
            }

            // As its head passes, and never back.
            return time >= Stands && line < _to - 20f ? 1f : InkUi.InOut(InkUi.Part(TipAt(time), line - 26f, 60f));
        }

        /// <summary>Where the stem goes at a height: it winds a little.</summary>
        public float XAt(float height) => 15f * Mathf.Sin(height / 118f + 0.6f) + 7f * Mathf.Sin(height / 47f + 2f);

        /// <param name="time">Seconds since it began.</param>
        /// <param name="sway">Seconds, for the air that moves it.</param>
        public void Draw(InkMesh mesh, float time, float sway)
        {
            mesh.Clear();
            if (time <= 0f)
            {
                return;
            }

            float lifted = InkUi.InOut(InkUi.Part(time, Stands - 0.2f, Lifts - Stands + 0.2f));
            float bend = Mathf.Lerp(196f, 10f, lifted);
            float neck = Neck * Mathf.Lerp(0.8f, 1f, lifted);
            // How high the bent neck stands over the stem: what is highest is what has come so far.
            float over = Highest(neck, bend);
            float stem = TipAt(time) - over;
            Trace(stem, neck, bend, sway * InkUi.Part(time, Stands, 1f));
            Leaves(mesh, time, stem, sway, behind: true);
            for (int i = 0; i < _way.Count; i++)
            {
                _edge[i] = _half[i] + 2.2f;
            }

            mesh.Stroke(_way, _edge, Ink, Ink);
            mesh.Stroke(_way, _half, StemLight, StemDark);
            Leaves(mesh, time, stem, sway, behind: false);
            Crown(mesh, time, sway);
            // What it came out of: seen once the page has gone on.
            NameGrowth.Hill(mesh, new Vector2(XAt(_from), _from), 130f, 20f);
        }

        static float Highest(float neck, float bend)
        {
            float high = 0f, at = 0f;
            for (int i = 0; i < 24; i++)
            {
                at += Mathf.Cos(Turned(i / 24f, bend) * Mathf.Deg2Rad) * neck / 24f;
                high = Mathf.Max(high, at);
            }

            return high;
        }

        static float Turned(float share, float bend) => bend * Mathf.Pow(share, 1.25f);

        void Trace(float stem, float neck, float bend, float sway)
        {
            _way.Clear();
            _half.Clear();
            _edge.Clear();
            const float step = 11f;
            for (float y = _from; y < stem; y += step)
            {
                Put(new Vector2(XAt(y) + Air(y, sway), y), stem - y + neck);
            }

            var at = new Vector2(XAt(stem) + Air(stem, sway), stem);
            Vector2 along = _way.Count > 0 ? (at - _way[_way.Count - 1]).normalized : Vector2.up;
            float heading = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
            const int pieces = 24;
            for (int i = 0; i <= pieces; i++)
            {
                float share = (float)i / pieces;
                Put(at, neck * (1f - share));
                float turned = (heading * (1f - share * 0.6f) + Turned(share, bend)) * Mathf.Deg2Rad;
                at += new Vector2(Mathf.Sin(turned), Mathf.Cos(turned)) * neck / pieces;
            }
        }

        void Put(Vector2 at, float left)
        {
            _way.Add(at);
            // Young wood is thin: it thickens for some way below the head.
            _half.Add(Mathf.Lerp(Head * 0.72f, Foot, Mathf.Pow(Mathf.Clamp01(left / 620f), 0.7f)));
            _edge.Add(0f);
        }

        float Air(float height, float sway) => 5f * InkUi.Part(height, _from, _to - _from) * Mathf.Sin(sway * 1.1f + height / 260f);

        /// <summary>The leaves on the stem, left and right in turn. Their stalks and the ones on the far side lie behind it.</summary>
        void Leaves(InkMesh mesh, float time, float stem, float sway, bool behind)
        {
            int number = 0;
            for (float y = _to - Neck - 26f; y > _from + 40f; y -= Apart, number++)
            {
                bool far = number % 3 == 1;
                // From below to above, each a little after the one before it.
                float from = Lifts - 0.9f + InkUi.Part(y, _from, _to - _from) * 1.35f;
                float open = InkUi.Part(time, from, 1.15f);
                if (y > stem || open <= 0f)
                {
                    continue;
                }

                float hand = number % 2 == 0 ? 1f : -1f;
                float grown = InkUi.OutBack(open);
                float air = 2.2f * Mathf.Sin(sway * 1.3f + number * 1.7f);
                float up = Mathf.Lerp(82f, 30f + 9f * Mathf.Sin(number * 2.3f), InkUi.Out(open)) + air;
                float length = (104f + 26f * Mathf.Sin(number * 1.9f + 0.7f)) * grown;
                float angle = hand > 0f ? up : 180f - up;
                var at = new Vector2(XAt(y) + Air(y, sway), y);
                var to = at + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * (length * 0.13f);
                if (behind)
                {
                    mesh.Stroke(new[] { at, to }, new[] { 4.6f, 3.6f }, Ink, Ink);
                    mesh.Stroke(new[] { at, to }, new[] { 2.8f, 2f }, StemLight, StemDark);
                }

                if (far != behind)
                {
                    continue;
                }

                mesh.Leaf(to, angle, length, -hand * 34f * InkUi.InOut(open), InkUi.InOut(open), 0.25f, far ? Old : number < 3 ? Young : Between(number));
            }
        }

        static LeafPaint Between(int number)
        {
            float t = Mathf.Clamp01((number - 2) / 6f);
            return new LeafPaint(Color.Lerp(Young.Light, Old.Light, t), Color.Lerp(Young.Dark, Old.Dark, t), Color.Lerp(Young.Rib, Old.Rib, t), Ink);
        }

        /// <summary>Its first two leaves: closed they are the head that pushes, then they open, and between them stands the next pair already.</summary>
        void Crown(InkMesh mesh, float time, float sway)
        {
            Vector2 at = _way[_way.Count - 1];
            Vector2 along = at - _way[_way.Count - 3];
            float heading = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            float open = InkUi.Part(time, Lifts - 0.15f, 1.3f);
            float wide = InkUi.OutBack(open), flat = InkUi.InOut(open), air = 2f * Mathf.Sin(sway * 1.5f);
            float inner = InkUi.InOut(InkUi.Part(time, Lifts + 0.5f, 1.6f));
            for (float hand = -1f; hand <= 1f; hand += 2f)
            {
                mesh.Leaf(at, heading + hand * Mathf.Lerp(3f, 21f, inner), 62f * inner, hand * 16f * inner, 0.3f + 0.4f * inner, 0.2f, Young);
            }

            for (float hand = -1f; hand <= 1f; hand += 2f)
            {
                mesh.Leaf(at, heading + hand * (Mathf.Lerp(4f, 66f, wide) + air), Mathf.Lerp(46f, 98f, flat), -hand * Mathf.Lerp(-10f, 42f, flat), Mathf.Lerp(0.42f, 1f, flat), 0.31f, Young);
            }
        }
    }
}
