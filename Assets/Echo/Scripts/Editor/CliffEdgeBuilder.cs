using System.Collections.Generic;
using System.Linq;
using Echo.Enemies;
using Echo.Session;
using Echo.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Echo.Editor.HighmarchSceneBuilder;

namespace Echo.Editor
{
    /// <summary>
    /// Opens the unseen walls round a mountain stage's ground wherever one sees that it drops away, so that one can fall and be
    /// thrown off there. They stay where rock rises behind them, along bridges, and in places that are held; behind a low
    /// parapet they come down to its height.
    /// </summary>
    static class CliffEdgeBuilder
    {
        enum Kind
        {
            Held,
            Low,
            Open,
        }

        sealed class Piece
        {
            public Vector2 A, B;
            public float Foot, Head;
            public Vector2 Inward;
            public Kind Kind;
            public Vector2 Middle => (A + B) * 0.5f;
        }

        /// <summary>The walls begin this far under the ground (build.py of either land).</summary>
        const float Under = 1.4f, ParapetTop = 1f;

        /// <param name="solid">Modules without a collider that still are something one runs into: rock, parapets.</param>
        /// <param name="held">Where the walls stay as they are: x min, z min, width, depth.</param>
        internal static void Open(Transform land, string rail, string[] solid, Rect[] held, PlayerJoinManager joinManager, HighmarchConfig config, GuardPost[] guards, string folder)
        {
            MeshFilter filter = land.Find(rail).GetComponentInChildren<MeshFilter>();
            var railCollider = filter.GetComponent<MeshCollider>();
            var lent = new List<MeshCollider>();
            foreach (MeshFilter part in solid.SelectMany(name => land.Find(name).GetComponentsInChildren<MeshFilter>()).Where(part => part.GetComponent<Collider>() == null))
            {
                var body = part.gameObject.AddComponent<MeshCollider>();
                body.sharedMesh = part.sharedMesh;
                lent.Add(body);
            }

            Physics.SyncTransforms();
            Mesh old = filter.sharedMesh;
            Vector3[] points = old.vertices.Select(p => filter.transform.TransformPoint(p)).ToArray();
            int[] faces = old.triangles;
            var kept = new List<Vector3>();
            var pieces = new Dictionary<(int, int, int, int), Piece>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (Mathf.Abs(normal.normalized.y) > 0.3f)
                {
                    kept.AddRange(new[] { a, b, c }); // a bridge's floor
                    continue;
                }

                // One upright sheet has four triangles, two for each side: they share their two columns.
                Vector2[] columns = new[] { a, b, c }.Select(p => new Vector2(p.x, p.z)).ToArray();
                Vector2 first = columns[0];
                Vector2 second = columns.OrderByDescending(column => (column - first).sqrMagnitude).First();
                if (second.x < first.x || Mathf.Approximately(second.x, first.x) && second.y < first.y)
                {
                    (first, second) = (second, first);
                }

                var key = (Mathf.RoundToInt(first.x * 100f), Mathf.RoundToInt(first.y * 100f), Mathf.RoundToInt(second.x * 100f), Mathf.RoundToInt(second.y * 100f));
                if (!pieces.TryGetValue(key, out Piece piece))
                {
                    pieces[key] = piece = new Piece { A = first, B = second, Foot = float.MaxValue, Head = float.MinValue };
                }

                piece.Foot = Mathf.Min(piece.Foot, a.y, Mathf.Min(b.y, c.y));
                piece.Head = Mathf.Max(piece.Head, a.y, Mathf.Max(b.y, c.y));
            }

            List<Piece> all = pieces.Values.Where(piece => (piece.B - piece.A).sqrMagnitude > 1e-5f).ToList();
            foreach (Piece piece in all)
            {
                piece.Kind = held.Any(area => area.Contains(piece.Middle)) ? Kind.Held : Judge(piece, land, railCollider);
            }

            // A gap of a hand's width is no way over an edge, only something to be caught in.
            List<Kind> judged = all.Select(piece => Around(piece, all)).ToList();
            for (int i = 0; i < all.Count; i++)
            {
                all[i].Kind = judged[i];
            }

            foreach (Piece piece in all.Where(piece => piece.Kind != Kind.Open))
            {
                float head = piece.Kind == Kind.Low ? piece.Foot + Under + ParapetTop : piece.Head;
                Vector3 a = new Vector3(piece.A.x, piece.Foot, piece.A.y), b = new Vector3(piece.B.x, piece.Foot, piece.B.y);
                Vector3 c = new Vector3(piece.B.x, head, piece.B.y), d = new Vector3(piece.A.x, head, piece.A.y);
                kept.AddRange(new[] { a, b, c, a, c, d, a, c, b, a, d, c });
            }

            foreach (MeshCollider body in lent)
            {
                Object.DestroyImmediate(body);
            }

            var mesh = new Mesh { name = $"{rail} Open", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = kept.Select(p => filter.transform.InverseTransformPoint(p)).ToArray();
            mesh.triangles = Enumerable.Range(0, kept.Count).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = $"{folder}/{rail} Open.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            filter.sharedMesh = mesh;
            railCollider.sharedMesh = mesh;

            List<Piece> free = all.Where(piece => piece.Kind != Kind.Held).ToList();
            var serialized = new SerializedObject(new GameObject("Cliff Edge").AddComponent<CliffEdge>());
            serialized.FindProperty("_joinManager").objectReferenceValue = joinManager;
            serialized.FindProperty("_config").objectReferenceValue = config;
            Fill(serialized.FindProperty("_guards"), guards);
            Fill(serialized.FindProperty("_middles"), free.Count, (item, i) => item.vector3Value = new Vector3(free[i].Middle.x, free[i].Foot + Under, free[i].Middle.y));
            Fill(serialized.FindProperty("_inward"), free.Count, (item, i) => item.vector2Value = free[i].Inward);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Physics.SyncTransforms();
            Debug.Log($"[Echo] {rail}: {all.Count(piece => piece.Kind == Kind.Open)} pieces of its edge are open, {all.Count(piece => piece.Kind == Kind.Low)} low, {all.Count(piece => piece.Kind == Kind.Held)} held.");
        }

        static Kind Judge(Piece piece, Transform land, Collider rail)
        {
            Vector2 along = (piece.B - piece.A).normalized;
            var across = new Vector2(-along.y, along.x);
            float foot = piece.Foot + Under;
            bool left = StandsAt(piece.Middle + across * 0.7f, foot, land, out bool leftBridge);
            bool right = StandsAt(piece.Middle - across * 0.7f, foot, land, out bool rightBridge);
            // The ground may go on a little beyond the edge: the side where it goes on is inside.
            if (left && right)
            {
                left = Height(piece.Middle + across * 2.6f, foot, land) > Height(piece.Middle - across * 2.6f, foot, land);
                right = !left;
            }

            if (!left && !right || (left ? leftBridge : rightBridge))
            {
                return Kind.Held;
            }

            piece.Inward = left ? across : -across;
            Vector2 outward = -piece.Inward;
            foreach (float step in new[] { 0.5f, 1.1f, 1.8f, 2.6f, 3.4f })
            {
                float height = Height(piece.Middle + outward * step, foot, land);
                float most = step > 3f ? foot - 4.5f : step > 2.2f ? foot - 2f : foot + 0.6f;
                if (height > most)
                {
                    return Kind.Held;
                }
            }

            // What stands along the edge: a parapet one can leap over, or something taller.
            Vector2 start = piece.Middle + piece.Inward * 0.5f;
            bool Blocked(float up) => Physics.RaycastAll(new Vector3(start.x, foot + up, start.y), new Vector3(outward.x, 0f, outward.y), 2.4f)
                .Any(hit => hit.collider != rail && hit.collider.transform.IsChildOf(land));
            return Blocked(1.5f) || Blocked(2.2f) ? Kind.Held : Blocked(0.4f) || Blocked(0.8f) ? Kind.Low : Kind.Open;
        }

        static bool StandsAt(Vector2 at, float foot, Transform land, out bool bridge)
        {
            bridge = false;
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(at.x, foot + 1.5f, at.y), Vector3.down, 2.8f))
            {
                if (hit.normal.y > 0.5f && hit.collider.transform.IsChildOf(land) && hit.point.y > best)
                {
                    best = hit.point.y;
                    bridge = hit.collider.transform.name.Contains("Rail") || hit.collider.transform.parent.name.Contains("Rail");
                }
            }

            return best > foot - 1.2f;
        }

        static float Height(Vector2 at, float foot, Transform land)
        {
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(at.x, foot + 7f, at.y), Vector3.down, 40f))
            {
                if (hit.normal.y > 0.05f && hit.collider.transform.IsChildOf(land) && hit.point.y > best)
                {
                    best = hit.point.y;
                }
            }

            return best;
        }

        /// <summary>What it becomes among its neighbours: an opening narrower than about a metre and a half is closed.</summary>
        static Kind Around(Piece piece, List<Piece> all)
        {
            if (piece.Kind == Kind.Held)
            {
                return Kind.Held;
            }

            int free = 0, held = 0;
            foreach (Piece other in all)
            {
                if (Mathf.Abs(other.Foot - piece.Foot) < 1.5f && (other.Middle - piece.Middle).sqrMagnitude < 0.8f * 0.8f)
                {
                    held += other.Kind == Kind.Held ? 1 : 0;
                    free += other.Kind == Kind.Held ? 0 : 1;
                }
            }

            return held > free ? Kind.Held : piece.Kind;
        }
    }
}
