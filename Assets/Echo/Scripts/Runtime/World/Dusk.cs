using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The light of a town at dusk: everything lies in a blue half dark, and lamps push it back. Lamps belong to quarters, which are dark
    /// until somebody lights them; fires and the party's lantern shine by themselves. The shaders know only a few lamps at a time, so
    /// it gives them those nearest to what the camera looks at.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class Dusk : MonoBehaviour
    {
        /// <summary>As many as Echo/Toon holds.</summary>
        const int MostLamps = 24;

        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int CountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps");
        static readonly int LightId = Shader.PropertyToID("_EchoLampLight");
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");

        [Tooltip("What is left of the light where no lamp reaches, and how much of the dusk there is.")]
        [SerializeField] Color _gloom = new Color(0.54f, 0.6f, 0.86f);
        [SerializeField, Range(0f, 1f)] float _share = 0.9f;

        [Tooltip("The same in the deepest night.")]
        [SerializeField] Color _night = new Color(0.2f, 0.23f, 0.46f);
        [SerializeField, ColorUsage(false, true)] Color _lamp = new Color(1.75f, 0.92f, 0.34f);
        [SerializeField, ColorUsage(false, true)] Color _fire = new Color(2.3f, 1.15f, 0.42f);

        [Tooltip("Where each lamp hangs, how far it reaches (w), and whose it is.")]
        [SerializeField] Vector4[] _lamps = Array.Empty<Vector4>();
        [SerializeField] int[] _quarters = Array.Empty<int>();

        [Tooltip("What shines: paper and windows, whose each is, and their colour when lit and when dark.")]
        [SerializeField] Renderer[] _papers = Array.Empty<Renderer>();
        [SerializeField] int[] _paperQuarters = Array.Empty<int>();
        [SerializeField, ColorUsage(false, true)] Color _lit = new Color(1.35f, 0.94f, 0.62f);
        [SerializeField] Color _dark = new Color(0.2f, 0.22f, 0.4f);
        [SerializeField] bool[] _burning = { true, false, false, false };

        [Tooltip("A quarter lights up in this long (s).")]
        [SerializeField, Min(0.01f)] float _lightTime = 2.2f;
        [SerializeField] Camera _camera;
        [SerializeField] Flame _flame;

        [Tooltip("The height of the ground it looks at.")]
        [SerializeField] float _level = 1f;

        readonly Vector4[] _places = new Vector4[MostLamps], _light = new Vector4[MostLamps];
        readonly List<(float Far, Vector4 Place, Color Light)> _near = new List<(float, Vector4, Color)>();
        MaterialPropertyBlock _block;
        float[] _glow;

        /// <summary>0 dark, 1 lit.</summary>
        public float Glow(int quarter) => _glow[quarter];
        public bool IsLit(int quarter) => _burning[quarter];

        /// <summary>0 dusk, 1 night: what is left of the light where no lamp reaches.</summary>
        public float Night { get; set; }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _glow = Array.ConvertAll(_burning, on => on ? 1f : 0f);
        }

        public void LightUp(int quarter) => _burning[quarter] = true;

        /// <summary>That quarter has been lit for long.</summary>
        public void BeLit(int quarter)
        {
            _burning[quarter] = true;
            _glow[quarter] = 1f;
        }

        void OnDisable() => Shader.SetGlobalVector(GloomId, Vector4.zero);

        void LateUpdate()
        {
            for (int i = 0; i < _glow.Length; i++)
            {
                _glow[i] = Mathf.MoveTowards(_glow[i], _burning[i] ? 1f : 0f, Time.deltaTime / _lightTime);
            }

            for (int i = 0; i < _papers.Length; i++)
            {
                // It flickers on.
                float glow = _glow[_paperQuarters[i]];
                float on = glow >= 1f ? 1f : glow * (0.75f + 0.25f * Mathf.Sin(Time.time * 31f + i));
                _block.SetColor(AlbedoId, Color.LerpUnclamped(_dark, _lit, on));
                _papers[i].SetPropertyBlock(_block);
            }

            Shine();
        }

        void Shine()
        {
            Transform eye = _camera.transform;
            float down = Mathf.Max(0.2f, -eye.forward.y);
            Vector3 looksAt = eye.position + eye.forward * Mathf.Clamp((eye.position.y - _level) / down, 4f, 60f);
            _near.Clear();
            if (_flame != null && _flame.Shines)
            {
                Add(looksAt, _flame.Position, _flame.Reach, _fire * (0.4f + 0.6f * _flame.Work.Life));
            }

            foreach (FireSpot spot in FireSpot.Everywhere)
            {
                if (spot.Glow > 0f)
                {
                    Add(looksAt, spot.Heart, spot.Reach, _fire * spot.Glow);
                }
            }

            foreach (SmallLight small in SmallLight.Everywhere)
            {
                if (small.Glow > 0f)
                {
                    Add(looksAt, small.transform.position, small.Reach, small.Color * small.Glow);
                }
            }

            for (int i = 0; i < _lamps.Length; i++)
            {
                float glow = _glow[_quarters[i]];
                if (glow > 0f)
                {
                    Add(looksAt, _lamps[i], _lamps[i].w, _lamp * glow);
                }
            }

            _near.Sort((a, b) => a.Far.CompareTo(b.Far));
            int count = Mathf.Min(MostLamps, _near.Count);
            float edge = _near.Count > MostLamps ? _near[MostLamps].Far : float.MaxValue; // the last ones fade, so that none pops up
            for (int i = 0; i < count; i++)
            {
                _places[i] = _near[i].Place;
                _light[i] = _near[i].Light * Mathf.Clamp01((edge - _near[i].Far) / 4f);
            }

            Color gloom = Color.Lerp(_gloom, _night, Night).linear;
            Shader.SetGlobalVector(GloomId, new Vector4(gloom.r, gloom.g, gloom.b, _share));
            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalVectorArray(LampsId, _places);
            Shader.SetGlobalVectorArray(LightId, _light);
        }

        void Add(Vector3 looksAt, Vector3 at, float reach, Color light)
        {
            var off = new Vector2(at.x - looksAt.x, at.z - looksAt.z);
            _near.Add((off.magnitude, new Vector4(at.x, at.y, at.z, reach), light));
        }
    }
}
