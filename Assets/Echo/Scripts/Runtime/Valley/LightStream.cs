using System.Collections.Generic;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>What is left of somebody: motes of light that rise and drift to where they are needed.</summary>
    public sealed class LightStream
    {
        struct Mote
        {
            public Vector3 From, To, Swing;
            public float Wait, Time, Size;
            public Color Color;
        }

        readonly ParticleSystem _system;
        readonly List<Mote> _motes = new List<Mote>();
        readonly ParticleSystem.Particle[] _drawn;
        float _clock;

        public LightStream(Transform owner, Material material, int most)
        {
            _drawn = new ParticleSystem.Particle[most];
            _system = new GameObject("Light Stream").AddComponent<ParticleSystem>();
            _system.transform.SetParent(owner, false);
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = most;
            ParticleSystem.EmissionModule emission = _system.emission;
            emission.enabled = false;
            var renderer = _system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Diamond();
            renderer.sharedMaterial = material;
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public bool Flows => _motes.Count > 0;

        /// <param name="time">The first arrives after about half of this, the last one at its end (s).</param>
        public void Flow(Vector3 from, float spread, Vector3 to, float width, float time, int count, Color one, Color other)
        {
            for (int i = 0; i < count && _motes.Count < _drawn.Length; i++)
            {
                float wait = Random.value * time * 0.45f;
                _motes.Add(new Mote
                {
                    From = from + Vector3.Scale(Random.insideUnitSphere, new Vector3(spread, spread * 1.6f, spread)),
                    To = to + Random.insideUnitSphere * width,
                    Swing = new Vector3(Random.Range(-3f, 3f), Random.Range(2.5f, 7f), Random.Range(-3f, 3f)),
                    Wait = _clock + wait,
                    Time = time - wait,
                    Size = Random.Range(0.09f, 0.24f),
                    Color = Color.Lerp(one, other, Random.value),
                });
            }
        }

        public void Tick(float dt)
        {
            _clock += dt;
            if (_motes.Count == 0)
            {
                return;
            }

            int shown = 0;
            for (int i = _motes.Count - 1; i >= 0; i--)
            {
                Mote mote = _motes[i];
                float t = (_clock - mote.Wait) / mote.Time;
                if (t >= 1f)
                {
                    _motes[i] = _motes[_motes.Count - 1];
                    _motes.RemoveAt(_motes.Count - 1);
                    continue;
                }

                if (t <= 0f)
                {
                    continue;
                }

                // They linger, then hurry.
                float way = t * t * (3f - 2f * t);
                float size = mote.Size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.02f));
                _drawn[shown++] = new ParticleSystem.Particle
                {
                    position = Vector3.LerpUnclamped(mote.From, mote.To, way) + mote.Swing * (4f * way * (1f - way) * 0.6f),
                    startSize = Mathf.Max(0.02f, size * 1.5f),
                    startColor = mote.Color,
                    rotation3D = new Vector3(0f, t * 400f, 0f),
                    startLifetime = 1f,
                    remainingLifetime = 1f,
                };
            }

            _system.SetParticles(_drawn, shown);
        }

        static Mesh _diamond;

        static Mesh Diamond()
        {
            if (_diamond == null)
            {
                Vector3[] tips = { Vector3.up * 0.7f, Vector3.right * 0.35f, Vector3.forward * 0.35f, Vector3.left * 0.35f, Vector3.back * 0.35f, Vector3.down * 0.7f };
                _diamond = new Mesh
                {
                    name = "Mote",
                    vertices = tips,
                    triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 },
                    colors32 = new Color32[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white },
                };
                _diamond.RecalculateNormals();
            }

            return _diamond;
        }
    }
}
