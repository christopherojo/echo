using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The Clockhorn Ram's wind, to be seen: streaks of snow that fly wherever <see cref="RamBrain.Drift"/> pushes a player, the same way,
    /// and none where it doesn't. So the still air behind a wall shows by itself. Made from code; no scene has to know it.
    /// </summary>
    public sealed class RamGust
    {
        /// <summary>How far round the ram they fly (m), and how many a second as it draws and as it lets go.</summary>
        const float Reach = 13f, Drawn = 260f, Thrown = 700f;

        static readonly Color Pale = new Color(0.72f, 0.7f, 1f);
        static Material _thin;

        readonly ParticleSystem _streaks;
        float _due;

        /// <param name="material">A toon material that shows vertex colours.</param>
        public RamGust(Transform owner, Material material)
        {
            var gust = new GameObject("Ram Gust");
            gust.SetActive(false);
            gust.transform.SetParent(owner, false);
            _streaks = gust.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _streaks.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            ParticleSystem.EmissionModule emission = _streaks.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _streaks.shape;
            shape.enabled = false;

            var renderer = gust.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0.11f;
            renderer.sharedMaterial = Thin(material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            gust.SetActive(true);
        }

        /// <summary>The same material without its ink line and its shade.</summary>
        static Material Thin(Material material)
        {
            if (_thin == null)
            {
                _thin = new Material(material) { name = "Ram Gust", hideFlags = HideFlags.DontSave };
                _thin.SetFloat("_OutlineWidth", 0f);
                _thin.SetFloat("_ShadowTint", 0.95f);
            }

            return _thin;
        }

        /// <summary>Every frame.</summary>
        public void Tick(RamBrain brain, float floor, float dt)
        {
            float draws = brain.Draws, throws = brain.Throws;
            _due = draws > 0f || throws > 0f ? _due + (draws * Drawn + throws * Thrown) * dt : 0f;
            for (; _due >= 1f; _due--)
            {
                Vector2 at = brain.Position + Random.insideUnitCircle * Reach, wind = brain.Drift(at);
                if (wind.sqrMagnitude < 0.01f)
                {
                    continue;
                }

                float speed = Random.Range(16f, 24f), far = (at - brain.Position).magnitude;
                _streaks.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(at.x, floor + Random.Range(0.2f, 3f), at.y),
                    velocity = new Vector3(wind.x, 0f, wind.y).normalized * speed + Vector3.up * Random.Range(-0.4f, 0.8f),
                    startSize = Random.Range(0.06f, 0.13f),
                    startLifetime = draws > 0f ? Mathf.Min(0.45f, far / speed) : Random.Range(0.25f, 0.45f), // none flies through the ram
                    startColor = Random.value < 0.6f ? Color.white : Pale,
                }, 1);
            }
        }
    }
}
