using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The lighthouse: volumes of light with dust in them, from the lantern over his head out to the rim. A warm, narrow one lights the way to a
    /// fallen player; that one harms nobody.
    /// </summary>
    public sealed class KeeperBeams
    {
        readonly Transform _root;
        readonly MeshRenderer[] _outer = new MeshRenderer[2], _inner = new MeshRenderer[2];
        readonly ParticleSystem[] _dust = new ParticleSystem[2];
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Material _volume, _heart, _motes;

        public KeeperBeams(Transform owner, Material light)
        {
            _root = new GameObject("Lighthouse").transform;
            _root.SetParent(owner, false);
            _volume = KeeperLight.Made(light, 2, 0.06f, 0.85f, 0.7f);
            _heart = KeeperLight.Made(light, 2, 0.5f, 0.35f, 0.2f);
            _motes = KeeperLight.Made(light, 1, 0.5f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                _outer[i] = KeeperLight.Shape(_root, "Beam", _volume, KeeperLight.Beam);
                _inner[i] = KeeperLight.Shape(_root, "Heart", _heart, KeeperLight.Beam);
                _dust[i] = Dust(_outer[i].transform);
            }

            Hide();
        }

        public void Dispose()
        {
            Object.Destroy(_volume);
            Object.Destroy(_heart);
            Object.Destroy(_motes);
        }

        ParticleSystem Dust(Transform beam)
        {
            var dust = new GameObject("Dust");
            dust.SetActive(false);
            dust.transform.SetParent(_root, false);
            var particles = dust.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.maxParticles = 260;
            // It hangs in the hall; the light only passes over it.
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = false;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 95f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 1.35f, 9.5f);
            shape.scale = new Vector3(1.2f, 2.1f, 17f);
            ParticleSystem.VelocityOverLifetimeModule drift = particles.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = drift.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            drift.y = new ParticleSystem.MinMaxCurve(0.02f, 0.25f);
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.4f, 0.5f), new Keyframe(1f, 0f)));
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _motes;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dust.SetActive(true);
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return particles;
        }

        /// <param name="centre">On the floor under the lantern.</param>
        /// <param name="heading">The way the first one points; the second one points the other way.</param>
        /// <param name="warm">The one that shows the way.</param>
        public void Show(Vector3 centre, float heading, int count, float width, float length, float strength, bool warm)
        {
            Color light = warm ? KeeperLight.Warm : KeeperLight.Violet, heart = warm ? KeeperLight.WarmPale : KeeperLight.Pale;
            for (int i = 0; i < 2; i++)
            {
                bool on = i < count && strength > 0.004f;
                Quaternion way = Quaternion.Euler(0f, heading + 180f * i, 0f);
                _outer[i].transform.SetPositionAndRotation(centre, way);
                _inner[i].transform.SetPositionAndRotation(centre + Vector3.up * 0.42f, way);
                _outer[i].transform.localScale = new Vector3(width, 1f, length);
                _inner[i].transform.localScale = new Vector3(width * 0.45f, 0.72f, length);
                KeeperLight.Shine(_outer[i], _block, light, heart, on ? strength * (warm ? 0.95f : 0.62f) : 0f);
                KeeperLight.Shine(_inner[i], _block, Color.Lerp(light, heart, 0.45f), heart, on ? strength * (warm ? 0.15f : 0.14f) : 0f);
                _dust[i].transform.SetPositionAndRotation(centre, way);
                ParticleSystem.ShapeModule filled = _dust[i].shape;
                filled.position = new Vector3(0f, 1.35f, length * 0.52f);
                filled.scale = new Vector3(width * 0.85f, 2.1f, length * 0.92f);
                if (on && strength > 0.5f)
                {
                    if (!_dust[i].isEmitting)
                    {
                        _dust[i].Play();
                    }
                }
                else if (_dust[i].isEmitting)
                {
                    _dust[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }

        public void Hide() => Show(_root.position, 0f, 0, 1f, 1f, 0f, false);
    }
}
