using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The border of light round the two while they fight each other: a low curtain on the ground, each half of it in the colour of whoever
    /// stands for that side. Nobody gets through it; it gives way a little and brings them back.
    /// </summary>
    public sealed class DuelRing : MonoBehaviour
    {
        const int Around = 48;
        const float High = 1.5f;

        readonly MeshRenderer[] _curtain = new MeshRenderer[2];
        readonly LineRenderer[] _line = new LineRenderer[2];
        readonly Color[] _color = new Color[2];
        readonly Material[] _made = new Material[2];
        readonly float[] _touched = new float[2];
        MaterialPropertyBlock _block;
        Mesh _mesh;
        float _radius;
        float _up;

        /// <param name="west">The colour of the side of the throne, and then of the tree's.</param>
        public static DuelRing Create(Transform parent, Material light, Vector3 middle, float radius, Color west, Color east)
        {
            var ring = new GameObject("Border of Light").AddComponent<DuelRing>();
            ring.transform.SetParent(parent, false);
            ring.transform.position = middle;
            ring._radius = radius;
            ring._color[0] = west;
            ring._color[1] = east;
            ring.Build(light);
            return ring;
        }

        void Build(Material light)
        {
            _block = new MaterialPropertyBlock();
            _mesh = Half(_radius);
            _made[0] = KeeperLight.Made(light, 0, 0.12f, 0.5f, 0.35f, 0f);
            _made[1] = KeeperLight.Made(light, 0, 0.6f, 0.1f, 0.7f, 0f);
            for (int side = 0; side < 2; side++)
            {
                _curtain[side] = KeeperLight.Shape(transform, "Curtain", _made[0], _mesh);
                _curtain[side].transform.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
                LineRenderer line = KeeperLight.Line(transform, "Edge", _made[1], 0.3f);
                line.alignment = LineAlignment.TransformZ;
                line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                line.positionCount = Around / 2 + 1;
                for (int i = 0; i <= Around / 2; i++)
                {
                    float turn = Mathf.PI + side * Mathf.PI + i * Mathf.PI * 2f / Around;
                    line.SetPosition(i, transform.position + new Vector3(Mathf.Sin(turn) * _radius, 0.07f, Mathf.Cos(turn) * _radius));
                }

                _line[side] = line;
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

        /// <summary>The western half: brightest at the ground, gone at the height of a chest.</summary>
        static Mesh Half(float radius)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var faces = new List<int>();
            for (int i = 0; i <= Around / 2; i++)
            {
                float turn = Mathf.PI + i * Mathf.PI * 2f / Around;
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

            var mesh = new Mesh { name = "Half a Border", hideFlags = HideFlags.DontSave };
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
            for (int side = 0; side < 2; side++)
            {
                _touched[side] = Mathf.MoveTowards(_touched[side], 0f, dt * 2.5f);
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

            _touched[off.x < 0f ? 0 : 1] = 1f;
            Vector3 inside = far > 0.01f ? off / far * most : Vector3.zero;
            if (far > most + 2.5f || high <= -3f)
            {
                // Far outside, or under it: that isn't somebody who leans against it.
                player.PlaceAt(transform.position + inside * 0.85f);
                return;
            }

            player.Shove(inside - off);
        }

        void Present(float dt)
        {
            for (int side = 0; side < 2; side++)
            {
                float breath = 0.8f + 0.12f * Mathf.Sin(Time.time * 2.6f + side * 2f), strength = _up * (breath + _touched[side]);
                _curtain[side].transform.localScale = new Vector3(1f, 0.05f + 0.95f * _up, 1f);
                Color pale = Color.Lerp(_color[side], Color.white, 0.5f);
                KeeperLight.Shine(_curtain[side], _block, _color[side], pale, strength * 0.7f);
                KeeperLight.Shine(_line[side], _block, _color[side], pale, strength * 1.3f);
            }
        }
    }
}
