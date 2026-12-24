using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Slivers of light that fly out of an open part, slow down and go out. One particle system in world space per boss, fed from code.</summary>
    public sealed class LightSlivers
    {
        const float Drag = 3f;
        static Mesh _sliver;
        readonly ParticleSystem _particles;
        readonly Material _material;

        public LightSlivers(Transform owner, Color light)
        {
            var slivers = new GameObject("Slivers");
            slivers.SetActive(false);
            slivers.transform.SetParent(owner, false);
            _particles = slivers.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.playOnAwake = false;
            main.startSpeed = 0f;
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
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 0.8f), new Keyframe(1f, 0f)));

            _material = new Material(Shader.Find("Echo/Glow")) { name = "Slivers", hideFlags = HideFlags.DontSave };
            _material.SetColor("_BaseColor", Color.Lerp(light, Color.white, 0.4f));
            _material.SetFloat("_Strength", 2.4f);
            var renderer = slivers.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.Velocity;
            renderer.mesh = Sliver;
            renderer.sharedMaterial = _material;
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            slivers.SetActive(true);
        }

        /// <summary>One sliver from a point, coming to rest about this far on.</summary>
        public void Throw(Vector3 from, Vector3 flight, float size, float life)
        {
            _particles.Emit(new ParticleSystem.EmitParams
            {
                position = from,
                velocity = flight * Drag,
                startSize = size * Random.Range(0.6f, 1.2f),
                startLifetime = life * Random.Range(0.7f, 1.2f),
            }, 1);
        }

        public void Clear() => _particles.Clear();

        public void Dispose() => Object.Destroy(_material);

        /// <summary>A long thin splinter that points along z, a metre long.</summary>
        static Mesh Sliver
        {
            get
            {
                if (_sliver == null)
                {
                    const float w = 0.13f;
                    _sliver = new Mesh
                    {
                        name = "Sliver",
                        hideFlags = HideFlags.DontSave,
                        vertices = new[] { new Vector3(0f, 0f, 0.6f), new Vector3(w, 0f, 0.1f), new Vector3(0f, w, 0.1f), new Vector3(-w, 0f, 0.1f), new Vector3(0f, -w, 0.1f), new Vector3(0f, 0f, -0.4f) },
                        triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4 },
                    };
                    _sliver.RecalculateNormals();
                    _sliver.RecalculateBounds();
                }

                return _sliver;
            }
        }
    }
}
