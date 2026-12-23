using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Dust that attacks move, instead of marks on the ground (D49). Each puff is thrown so that it comes to rest where the
    /// blow ends: a ring of dust stops at the edge of a landing, a sweep's dust along the hook's path. One particle system in
    /// world space per owner, fed from code.
    /// </summary>
    public sealed class DustCloud
    {
        // Air drag stops a puff after speed / Drag metres.
        const float Drag = 6f;
        static Mesh _puff;
        static Material _soft;

        readonly ParticleSystem _particles;
        readonly Color _light;
        readonly Color _dark;
        float _gust;

        /// <param name="material">A toon material that shows vertex colours.</param>
        public DustCloud(Transform owner, Material material, Color light, Color dark, int most = 400)
        {
            _light = light;
            _dark = dark;
            var cloud = new GameObject("Dust");
            cloud.SetActive(false);
            cloud.transform.SetParent(owner, false);
            _particles = cloud.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.gravityModifier = -0.02f; // hangs and lifts a little
            ParticleSystem.EmissionModule emission = _particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _particles.shape;
            shape.enabled = false;

            ParticleSystem.LimitVelocityOverLifetimeModule drag = _particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1000f;
            drag.dampen = 0f;
            drag.drag = Drag;
            drag.multiplyDragByParticleSize = false;
            drag.multiplyDragByParticleVelocity = false;

            ParticleSystem.SizeOverLifetimeModule size = _particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f, 0f, 6f), new Keyframe(0.22f, 1f), new Keyframe(0.55f, 0.85f), new Keyframe(1f, 0f)));

            var renderer = cloud.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Puff;
            renderer.sharedMaterial = Soft(material);
            // Baked vertices carry each puff's colour to the toon shader; instancing would drop it.
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cloud.SetActive(true);
        }

        public int Count => _particles.particleCount;

        /// <summary>One puff that starts at a point and comes to rest at another.</summary>
        public void Throw(Vector3 from, Vector3 to, float size, float life)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = from,
                velocity = (to - from) * Drag,
                startSize = size * Random.Range(0.7f, 1.2f),
                startLifetime = life * Random.Range(0.8f, 1.2f),
                startColor = Color.Lerp(_light, _dark, Random.value),
                rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f),
            };
            _particles.Emit(emit, 1);
        }

        /// <summary>A few puffs that stay about where they are.</summary>
        public void Scuff(Vector3 at, float spread, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Throw(at, at + Around(spread) + Vector3.up * Random.Range(0.05f, 0.25f), size, 0.55f);
            }
        }

        /// <summary>A blow on the ground: dust races out from the middle and stops at its edge.</summary>
        public void Ring(Vector3 centre, float radius, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value) * Mathf.PI * 2f / count;
                var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                bool edge = i % 4 != 0;
                Throw(centre + out_ * (radius * 0.2f), centre + out_ * (radius * (edge ? Random.Range(0.92f, 1f) : Random.Range(0.4f, 0.8f))) + Vector3.up * Random.Range(0.08f, 0.3f),
                    size * (edge ? 1f : 0.7f), edge ? 0.9f : 0.6f);
            }
        }

        /// <summary>Dust thrown along a line, thickest at its end.</summary>
        public void Line(Vector3 from, Vector3 to, float halfWidth, int count, float size)
        {
            Vector3 across = Vector3.Cross(Vector3.up, (to - from).normalized) * halfWidth;
            for (int i = 0; i < count; i++)
            {
                float along = Mathf.Sqrt((i + Random.value) / count);
                Vector3 end = Vector3.Lerp(from, to, along) + across * Random.Range(-1f, 1f) + Vector3.up * Random.Range(0.05f, 0.25f);
                Throw(Vector3.Lerp(from, end, 0.35f), end, size, 0.7f);
            }
        }

        /// <summary>A kick or a swing: dust thrown out over a slice of ground, to its edge.</summary>
        /// <param name="halfAngle">Either side of <paramref name="ahead"/> (degrees).</param>
        public void Fan(Vector3 from, Vector3 ahead, float halfAngle, float radius, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 way = Quaternion.AngleAxis(Mathf.Lerp(-halfAngle, halfAngle, (i + Random.value) / count), Vector3.up) * ahead;
                float reach = radius * (i % 3 == 0 ? Random.Range(0.4f, 0.8f) : Random.Range(0.9f, 1f));
                Throw(from + way * (reach * 0.25f), from + way * reach + Vector3.up * Random.Range(0.08f, 0.35f), size, 0.8f);
            }
        }

        /// <summary>
        /// Every frame while something heavy comes down here: the air it pushes ahead of it rolls dust out to the edge of the
        /// coming blow, thicker as <paramref name="near"/> goes from 0 to 1.
        /// </summary>
        public void Gust(Vector3 centre, float radius, float near, float deltaTime)
        {
            _gust += deltaTime * Mathf.Lerp(50f, 130f, near);
            for (; _gust >= 1f; _gust -= 1f)
            {
                float angle = Random.value * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Throw(centre + way * (radius * 0.55f), centre + way * radius + Vector3.up * 0.08f, radius * Mathf.Lerp(0.12f, 0.22f, near), 0.5f);
            }
        }

        /// <summary>The other way round: motes drawn in from the edge toward the middle, for something about to happen there.</summary>
        public void DrawIn(Vector3 centre, float radius, float near, float deltaTime)
        {
            _gust += deltaTime * Mathf.Lerp(40f, 110f, near);
            for (; _gust >= 1f; _gust -= 1f)
            {
                float angle = Random.value * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Throw(centre + way * radius + Vector3.up * 0.1f, centre + way * (radius * 0.35f) + Vector3.up * 0.5f, radius * Mathf.Lerp(0.08f, 0.14f, near), 0.5f);
            }
        }

        public void Clear() => _particles.Clear();

        static Vector3 Around(float spread)
        {
            Vector2 flat = Random.insideUnitCircle * spread;
            return new Vector3(flat.x, 0f, flat.y);
        }

        /// <summary>A lumpy ball of twenty faces, a metre across.</summary>
        /// <summary>The same material without its ink line and with paler shade: lumps that melt together into a cloud, not pebbles.</summary>
        static Material Soft(Material material)
        {
            if (_soft == null)
            {
                _soft = new Material(material) { name = "Dust", hideFlags = HideFlags.DontSave };
                _soft.SetFloat("_OutlineWidth", 0f);
                _soft.SetFloat("_ShadowTint", 0.82f);
            }

            return _soft;
        }

        static Mesh Puff
        {
            get
            {
                if (_puff != null)
                {
                    return _puff;
                }

                float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
                Vector3[] corners =
                {
                    new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                    new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
                };
                int[] faces =
                {
                    0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                    3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
                };
                for (int i = 0; i < corners.Length; i++)
                {
                    corners[i] = corners[i].normalized * (i % 3 == 0 ? 0.5f : 0.42f);
                }

                // Smooth normals: a soft lump, not a cut stone.
                var normals = new Vector3[corners.Length];
                // Bytes, not floats: the particle system reads them that way whatever the mesh holds.
                var white = new Color32[corners.Length];
                for (int i = 0; i < corners.Length; i++)
                {
                    normals[i] = corners[i].normalized;
                    white[i] = Color.white;
                }

                _puff = new Mesh { name = "Dust Puff", vertices = corners, normals = normals, colors32 = white, triangles = faces, hideFlags = HideFlags.DontSave };
                _puff.RecalculateBounds();
                return _puff;
            }
        }
    }
}
