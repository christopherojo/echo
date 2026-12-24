using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Chips thrown out of an impact: a one-shot burst of small solid pieces that fall and shrink away. The material
    /// must be toon with vertex colour on, so each burst can have its own colours.
    /// </summary>
    public static class ShardBurst
    {
        static Mesh _chip;
        static Material _defaultMaterial;

        /// <summary>Fallback toon vertex-colour material for bursts spawned without a serialized debris material.</summary>
        public static Material DefaultMaterial
        {
            get
            {
                if (_defaultMaterial != null)
                {
                    return _defaultMaterial;
                }

                Shader shader = Shader.Find("Echo/Toon") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    return null;
                }

                _defaultMaterial = new Material(shader) { name = "ShardBurst Default", hideFlags = HideFlags.DontSave };
                if (_defaultMaterial.HasProperty("_ShadowTint"))
                {
                    _defaultMaterial.SetFloat("_ShadowTint", 0.62f);
                }

                if (_defaultMaterial.HasProperty("_UseShade"))
                {
                    _defaultMaterial.SetFloat("_UseShade", 1f);
                }

                return _defaultMaterial;
            }
        }

        /// <summary>A low, wide ring of chips (landings, body slams), or a cone along <paramref name="direction"/>.</summary>
        /// <param name="direction">Where the chips fly; up makes a low ring over the ground.</param>
        /// <param name="settle">They fall to the ground at <paramref name="position"/>, lie there a while, then shrink away.</param>
        public static ParticleSystem Spawn(Material material, Vector3 position, Vector3 direction, Color from, Color to, int count, float speed, float size, bool settle = false)
        {
            if (material == null)
            {
                return null;
            }

            var burst = new GameObject("Shard Burst");
            burst.SetActive(false);
            bool ring = Vector3.Dot(direction.normalized, Vector3.up) > 0.9f;
            burst.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction.sqrMagnitude > 1e-4f ? direction : Vector3.up));
            var particles = burst.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(from, to);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = ring ? 68f : 32f;
            shape.radius = ring ? size * 3f : size;

            ParticleSystem.SizeOverLifetimeModule shrink = particles.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.85f), new Keyframe(1f, 0f)));

            if (settle)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.4f);
                var ground = new GameObject("Ground");
                ground.transform.SetParent(burst.transform, false);
                ground.transform.SetPositionAndRotation(position, Quaternion.identity);
                ParticleSystem.CollisionModule land = particles.collision;
                land.enabled = true;
                land.type = ParticleSystemCollisionType.Planes;
                land.SetPlane(0, ground.transform);
                land.bounce = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
                land.dampen = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                land.radiusScale = 0.5f;
            }

            ParticleSystem.RotationOverLifetimeModule spin = particles.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = settle ? new ParticleSystem.MinMaxCurve(-2.5f, 2.5f) : new ParticleSystem.MinMaxCurve(-9f, 9f);

            var chips = burst.GetComponent<ParticleSystemRenderer>();
            chips.renderMode = ParticleSystemRenderMode.Mesh;
            chips.mesh = Chip;
            chips.sharedMaterial = material;
            // Baked vertices carry each chip's colour to the toon shader; instancing would drop it.
            chips.enableGPUInstancing = false;
            chips.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            burst.SetActive(true);
            particles.Play();
            return particles;
        }

        /// <summary>An uneven tetrahedron: a chip of stone rather than a cube.</summary>
        static Mesh Chip
        {
            get
            {
                if (_chip != null)
                {
                    return _chip;
                }

                Vector3 a = new Vector3(-0.5f, -0.3f, -0.35f), b = new Vector3(0.55f, -0.25f, -0.2f);
                Vector3 c = new Vector3(0f, -0.2f, 0.6f), d = new Vector3(0.05f, 0.5f, 0f);
                Vector3[] corners = { a, c, b, a, b, d, b, c, d, c, a, d };
                var triangles = new int[corners.Length];
                // Bytes, not floats: the particle system reads them that way whatever the mesh holds.
                var white = new Color32[corners.Length];
                for (int i = 0; i < corners.Length; i++)
                {
                    triangles[i] = i;
                    white[i] = Color.white;
                }

                _chip = new Mesh { name = "Chip", vertices = corners, triangles = triangles, colors32 = white, hideFlags = HideFlags.DontSave };
                _chip.RecalculateNormals();
                if (Vector3.Dot(_chip.normals[0], Vector3.down) < 0f)
                {
                    System.Array.Reverse(triangles);
                    _chip.triangles = triangles;
                    _chip.RecalculateNormals();
                }

                return _chip;
            }
        }
    }
}
