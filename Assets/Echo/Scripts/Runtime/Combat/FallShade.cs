using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// The shade of something in the air over a place, darkest in the middle: it tells where that will come down and grows as it
    /// does. Drawn as three clear discs over each other, flat on whatever ground lies there.
    /// </summary>
    public sealed class FallShade
    {
        const int Corners = 30;

        /// <summary>Above the ground (m), each disc a little over the last.</summary>
        const float Lift = 0.05f, Step = 0.012f;
        static readonly float[] Sizes = { 1f, 0.8f, 0.55f };
        static Mesh _disc;

        readonly Transform _root;

        public FallShade(Material shade, string name = "Shade")
        {
            _root = new GameObject(name).transform;
            for (int i = 0; i < Sizes.Length; i++)
            {
                var disc = new GameObject("Disc");
                disc.transform.SetParent(_root, false);
                disc.transform.localPosition = Vector3.up * (Step * i);
                disc.transform.localScale = new Vector3(Sizes[i], 1f, Sizes[i]);
                disc.AddComponent<MeshFilter>().sharedMesh = Disc();
                var renderer = disc.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = shade;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            Hide();
        }

        public bool IsShown => _root != null && _root.gameObject.activeSelf;

        /// <summary>Where it lies, and how wide (radius, m).</summary>
        public Vector3 Place => _root.position;
        public float Radius => _root.localScale.x;

        /// <summary>Lays it on the first ground under a point, no further down than <paramref name="reach"/>.</summary>
        /// <returns>False, and hidden, if there is none.</returns>
        public bool Lay(Vector3 from, float reach, float radius)
        {
            if (radius <= 0f || !Ground(from, reach, out RaycastHit ground))
            {
                Hide();
                return false;
            }

            _root.SetPositionAndRotation(ground.point + ground.normal * Lift, Quaternion.FromToRotation(Vector3.up, ground.normal));
            _root.localScale = new Vector3(radius, 1f, radius);
            _root.gameObject.SetActive(true);
            return true;
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        public void Remove()
        {
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
            }
        }

        /// <summary>The nearest ground straight down; people and enemies are none.</summary>
        public static bool Ground(Vector3 from, float reach, out RaycastHit ground)
        {
            ground = default;
            float left = reach;
            for (int i = 0; i < 6 && left > 0f; i++)
            {
                if (!Physics.Raycast(from, Vector3.down, out ground, left, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                if (!(ground.collider is CharacterController))
                {
                    return true;
                }

                left -= ground.distance + 0.02f;
                from = ground.point + Vector3.down * 0.02f;
            }

            return false;
        }

        static Mesh Disc()
        {
            if (_disc != null)
            {
                return _disc;
            }

            var corners = new Vector3[Corners + 1];
            var faces = new int[Corners * 3];
            for (int i = 0; i < Corners; i++)
            {
                float angle = i * Mathf.PI * 2f / Corners;
                corners[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                faces[i * 3] = 0;
                faces[i * 3 + 1] = (i + 1) % Corners + 1;
                faces[i * 3 + 2] = i + 1;
            }

            _disc = new Mesh { name = "Shade", vertices = corners, triangles = faces, hideFlags = HideFlags.DontSave };
            _disc.RecalculateBounds();
            return _disc;
        }
    }
}
