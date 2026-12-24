using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The round court the Belfry Stag is fought in, engine-free and seen from above (x, z): its edge, and the round posts that
    /// stand in it until the stag tears them out.
    /// </summary>
    public sealed class StagCourt
    {
        public readonly Vector2 Middle;
        public readonly float Radius;
        public readonly float PostRadius;

        readonly Vector2[] _posts;
        readonly bool[] _standing;

        public StagCourt(Vector2 middle, float radius, IReadOnlyList<Vector2> posts, float postRadius)
        {
            Middle = middle;
            Radius = radius;
            PostRadius = postRadius;
            _posts = new Vector2[posts.Count];
            _standing = new bool[posts.Count];
            for (int i = 0; i < posts.Count; i++)
            {
                _posts[i] = posts[i];
                _standing[i] = true;
            }
        }

        public int Posts => _posts.Length;
        public Vector2 Post(int index) => _posts[index];
        public bool IsStanding(int index) => _standing[index];
        public void Tear(int index) => _standing[index] = false;
        public void RaiseAll() => System.Array.Fill(_standing, true);

        /// <summary>The first standing post that something this wide runs into.</summary>
        /// <param name="distance">How far it gets until it touches it.</param>
        /// <returns>-1 for none.</returns>
        public int Ahead(Vector2 from, Vector2 way, float halfWidth, float length, out float distance)
        {
            int first = -1;
            distance = length;
            for (int i = 0; i < _posts.Length; i++)
            {
                Vector2 off = _posts[i] - from;
                float along = Vector2.Dot(off, way);
                float aside = Mathf.Abs(off.x * way.y - off.y * way.x);
                float reached = along - PostRadius;
                if (_standing[i] && along > 0f && aside < halfWidth + PostRadius && reached < distance)
                {
                    first = i;
                    distance = Mathf.Max(0f, reached);
                }
            }

            return first;
        }

        /// <summary>A standing post is in the way from one point to the other, for something this wide.</summary>
        public bool Between(Vector2 a, Vector2 b, float halfWidth)
        {
            Vector2 way = b - a;
            float far = way.magnitude;
            return far > 0.01f && Ahead(a, way / far, halfWidth, far, out _) >= 0;
        }

        /// <summary>Moves a round body out of the standing posts and back inside the court.</summary>
        public Vector2 KeepOut(Vector2 point, float fromPosts, float fromEdge)
        {
            float least = fromPosts + PostRadius;
            for (int i = 0; i < _posts.Length; i++)
            {
                Vector2 off = point - _posts[i];
                if (_standing[i] && off.sqrMagnitude < least * least)
                {
                    point = _posts[i] + (off.sqrMagnitude > 0.0001f ? off.normalized : (Middle - _posts[i]).normalized) * least;
                }
            }

            return Inside(point, fromEdge);
        }

        public Vector2 Inside(Vector2 point, float fromEdge) => Middle + Vector2.ClampMagnitude(point - Middle, Mathf.Max(0f, Radius - fromEdge));

        /// <summary>How far one can go in a direction before being this near the edge.</summary>
        public float ToEdge(Vector2 from, Vector2 way, float fromEdge)
        {
            Vector2 off = from - Middle;
            float half = Vector2.Dot(off, way);
            float reach = Radius - fromEdge;
            float inner = half * half - off.sqrMagnitude + reach * reach;
            return inner <= 0f ? 0f : Mathf.Max(0f, Mathf.Sqrt(inner) - half);
        }
    }
}
