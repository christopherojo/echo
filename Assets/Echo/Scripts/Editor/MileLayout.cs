using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// What docs/gameplay/tangled-mile/layout.json says, as far as the scene needs it. The names are the file's own (LAYOUT.md tells what
    /// they mean). JsonUtility knows no lists of lists, so every row of numbers in the file is read as a <see cref="Spot"/>.
    /// </summary>
    [Serializable]
    public sealed class MileLayout
    {
        public const string Path = "docs/gameplay/tangled-mile/layout.json";

        static readonly Regex Numbers = new Regex(@"\[\s*(-?\d[\d.eE+-]*(?:\s*,\s*-?\d[\d.eE+-]*)*)\s*\]");

        [Serializable]
        public sealed class Spot
        {
            public float[] v;

            public Vector3 At => new Vector3(v[0], v[1], v[2]);

            /// <summary>Two numbers: east and north, or wide and deep.</summary>
            public Vector2 Flat => new Vector2(v[0], v[1]);
        }

        /// <summary>Anything that stands somewhere; what an entry of the file doesn't have stays empty.</summary>
        [Serializable]
        public sealed class Thing
        {
            public string name, fbx;
            public Spot at, from, to, size, left, right;
            public float yaw, radius, wide, tall, sinks, seconds, @long;
        }

        /// <summary>A place on the course; on which ways it lies.</summary>
        [Serializable]
        public sealed class CoursePlace
        {
            public string name;
            public Spot at;
            public bool @short, @long;
        }

        [Serializable]
        public sealed class Arrival
        {
            public Spot at;
            public float yaw;
        }

        [Serializable]
        public sealed class Leap
        {
            public int from, pushed, lands;
        }

        [Serializable]
        public sealed class Hollow
        {
            public Spot at;
            public Spot[] courier;
            public Leap courier_jump;
            public float starts_when_within;
        }

        [Serializable]
        public sealed class Ledge
        {
            public Spot at, spring;
        }

        [Serializable]
        public sealed class Gap
        {
            public Spot near, far, spring, sign;
            public float width;
            public Thing done;
            public Ledge side_ledge;
        }

        [Serializable]
        public sealed class Snatchers
        {
            public float half_width;
            public Thing[] pairs;
            public Spot spring, sign;
            public Thing done;
        }

        [Serializable]
        public sealed class Knot
        {
            public Spot at, spring, sign;
            public float yaw;
            public Thing solid, done;
        }

        [Serializable]
        public sealed class Hammers
        {
            public Spot plate, spring, sign;
            public float plate_radius, up_degrees, down_degrees;
            public Thing[] pair;
            public Thing gate;
        }

        [Serializable]
        public sealed class CourtWays
        {
            public Thing @in, on;
        }

        [Serializable]
        public sealed class Court
        {
            public Spot middle;
            public float radius;
            public Thing begins;
            public Spot[] foes_stand;
            public Thing[] foes_from;
            public Spot spring;
            public CourtWays ways;
        }

        [Serializable]
        public sealed class Start
        {
            public Thing area, gate;
            public Spot[] waits_at, lamps;
            public Spot spring, mark_post;
        }

        [Serializable]
        public sealed class Clock
        {
            public Spot main, at_bell;
            public Spot[] along;
        }

        [Serializable]
        public sealed class Ways
        {
            public Spot[] @short, @long;
        }

        [Serializable]
        public sealed class Bell
        {
            public Spot at;
        }

        [Serializable]
        public sealed class Slide
        {
            public Spot[] path;
            public Thing on;
        }

        [Serializable]
        public sealed class Course
        {
            public Start start;
            public Clock clock;
            public CoursePlace[] places;
            public Ways ways;
            public Thing[] moving, snatchers, hurdles, gaps;
            public Knot knot;
            public Spot[] springs;
            public Bell bell;
            public Slide slide;
        }

        [Serializable]
        public sealed class Exit
        {
            public Thing gate, trigger;
            public Thing[] seals;
        }

        [Serializable]
        public sealed class View
        {
            public string name;
            public Spot at;
            public float pitch, distance, below, inner, outer;
        }

        [Serializable]
        public sealed class Farther
        {
            public Spot min, max;
            public float distance;
        }

        [Serializable]
        public sealed class Views
        {
            public View[] views;
            public Farther[] pull_back;
        }

        [Serializable]
        public sealed class Rest
        {
            public string name;
            public Spot at;
            public float yaw;

            /// <summary>Whoever steps on this has passed it.</summary>
            public Thing area;
        }

        [Serializable]
        public sealed class Box
        {
            public Spot min, max;
            public float y;
        }

        [Serializable]
        public sealed class Falls
        {
            public Box[] boxes;
        }

        [Serializable]
        public sealed class Lamps
        {
            public Spot[] warm, violet;
        }

        public Arrival arrival;
        public Rest[] checkpoints;
        public Hollow hollow;
        public Gap gap;
        public Snatchers snatchers;
        public Knot knot;
        public Hammers hammers;
        public Court court;
        public Course course;
        public Exit exit;
        public Views camera;
        public Falls falls;
        public Thing[] seals_to_find;
        public Lamps lamps;

        public static MileLayout Load() => JsonUtility.FromJson<MileLayout>(Numbers.Replace(File.ReadAllText(Path), "{\"v\":[$1]}"));

        public static Vector3[] All(Spot[] spots) => spots.Select(spot => spot.At).ToArray();
    }
}
