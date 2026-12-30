using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The border of light round them while they fight each other: a low curtain on the ground, each half of it in the colour of the side that
    /// stands there, or an arc for each of them if everybody fights for themselves. Nobody gets through it; it gives way a little and brings them back.
    /// </summary>
    public sealed class DuelRing : MonoBehaviour
    {
        const int Around = 48;
        const float High = 1.5f;

        readonly Material[] _made = new Material[2];
        MeshRenderer[] _curtain;
        LineRenderer[] _line;
        Color[] _color;

        /// <summary>Where the middle of each arc lies (degrees, 0 in the north, 90 in the east), and how much they have just leant against it.</summary>
        float[] _middles, _touched;
        MaterialPropertyBlock _block;
        Mesh _mesh;
        float _radius;
        float _up;

        /// <param name="colors">One for each arc. All are equally long.</param>
        /// <param name="middles">Where the middle of each arc lies: 0 in the north, 90 in the east.</param>
        public static DuelRing Create(Transform parent, Material light, Vector3 middle, float radius, Color[] colors, float[] middles)
        {
            var ring = new GameObject("Border of Light").AddComponent<DuelRing>();
            ring.transform.SetParent(parent, false);
            ring.transform.position = middle;
            ring._radius = radius;
            ring._color = colors;
            ring._middles = middles;
            ring._touched = new float[colors.Length];
            ring.Build(light);
            return ring;
        }

        void Build(Material light)
        {
            _block = new MaterialPropertyBlock();
            int arcs = _color.Length, steps = Around / arcs;
            _curtain = new MeshRenderer[arcs];
            _line = new LineRenderer[arcs];
            _mesh = Curtain(_radius, steps);
            _made[0] = KeeperLight.Made(light, 0, 0.12f, 0.5f, 0.35f, 0f);
            _made[1] = KeeperLight.Made(light, 0, 0.6f, 0.1f, 0.7f, 0f);
            for (int arc = 0; arc < arcs; arc++)
            {
                _curtain[arc] = KeeperLight.Shape(transform, "Curtain", _made[0], _mesh);
                _curtain[arc].transform.localRotation = Quaternion.Euler(0f, _middles[arc], 0f);
                LineRenderer line = KeeperLight.Line(transform, "Edge", _made[1], 0.3f);
                line.alignment = LineAlignment.TransformZ;
                line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                line.positionCount = steps + 1;
                for (int i = 0; i <= steps; i++)
                {
                    float turn = _middles[arc] * Mathf.Deg2Rad + (i - steps * 0.5f) * Mathf.PI * 2f / Around;
                    line.SetPosition(i, transform.position + new Vector3(Mathf.Sin(turn) * _radius, 0.07f, Mathf.Cos(turn) * _radius));
                }

                _line[arc] = line;
            }

            Present(0f);
        }

        void OnDestroy()
        {
            Destroy(_mesh);
            foreach (Material made in _made)
            {
                Destroy(made);
            }
        }

        /// <summary>An arc in the north: brightest at the ground, gone at the height of a chest.</summary>
        static Mesh Curtain(float radius, int steps)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var faces = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float turn = (i - steps * 0.5f) * Mathf.PI * 2f / Around;
                var at = new Vector3(Mathf.Sin(turn) * radius, 0f, Mathf.Cos(turn) * radius);
                // A ribbon is brightest along its middle: the ground is that middle.
                points.Add(at);
                uvs.Add(new Vector2(0.5f, 0.5f));
                colors.Add(Color.white);
                points.Add(at + Vector3.up * High);
                uvs.Add(new Vector2(0.5f, 1f));
                colors.Add(new Color(1f, 1f, 1f, 0f));
                if (i > 0)
                {
                    int b = points.Count - 2;
                    faces.AddRange(new[] { b - 2, b - 1, b, b, b - 1, b + 1 });
                }
            }

            var mesh = new Mesh { name = "Part of a Border", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Goes on by a frame.</summary>
        /// <param name="on">It stands; otherwise it sinks away.</param>
        /// <param name="keeps">Whom it keeps inside.</param>
        public void Tick(bool on, IReadOnlyList<PlayerController> keeps, float dt)
        {
            _up = Mathf.MoveTowards(_up, on ? 1f : 0f, dt * 2f);
            for (int arc = 0; arc < _touched.Length; arc++)
            {
                _touched[arc] = Mathf.MoveTowards(_touched[arc], 0f, dt * 2.5f);
            }

            for (int i = 0; on && i < keeps.Count; i++)
            {
                Keep(keeps[i]);
            }

            Present(dt);
        }

        void Keep(PlayerController player)
        {
            if (player == null || player.IsDead)
            {
                return;
            }

            Vector3 off = player.transform.position - transform.position;
            float high = off.y;
            off.y = 0f;
            float far = off.magnitude, most = _radius - player.BodyRadius;
            if (far <= most && high > -3f)
            {
                return;
            }

            _touched[ArcAt(off)] = 1f;
            Vector3 inside = far > 0.01f ? off / far * most : Vector3.zero;
            if (far > most + 2.5f || high <= -3f)
            {
                // Far outside, or under it: that isn't somebody who leans against it.
                player.PlaceAt(transform.position + inside * 0.85f);
                return;
            }

            player.Shove(inside - off);
        }

        int ArcAt(Vector3 off)
        {
            float turn = Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg;
            int nearest = 0;
            for (int arc = 1; arc < _middles.Length; arc++)
            {
                nearest = Mathf.Abs(Mathf.DeltaAngle(turn, _middles[arc])) < Mathf.Abs(Mathf.DeltaAngle(turn, _middles[nearest])) ? arc : nearest;
            }

            return nearest;
        }

        void Present(float dt)
        {
            for (int arc = 0; arc < _color.Length; arc++)
            {
                float breath = 0.8f + 0.12f * Mathf.Sin(Time.time * 2.6f + arc * 2f), strength = _up * (breath + _touched[arc]);
                _curtain[arc].transform.localScale = new Vector3(1f, 0.05f + 0.95f * _up, 1f);
                Color pale = Color.Lerp(_color[arc], Color.white, 0.5f);
                KeeperLight.Shine(_curtain[arc], _block, _color[arc], pale, strength * 0.7f);
                KeeperLight.Shine(_line[arc], _block, _color[arc], pale, strength * 1.3f);
            }
        }
    }
}
