using System;
using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Capital
{
    /// <summary>
    /// One of the two places of the last choice, and the thing behind it: a ring and a pool of light on the ground, and the throne or the
    /// tree itself. All of it takes the colour of the cloak of whoever stands there, and half and half with two of them.
    /// </summary>
    public sealed class ChoiceSpot : MonoBehaviour
    {
        const int Points = 40;
        const float Above = 0.07f;

        /// <summary>Nobody there; somebody stands there; they have set their sign.</summary>
        const float Waits = 0.3f, Stands = 0.85f, Signed = 1.5f;

        static readonly int CullId = Shader.PropertyToID("_Cull");

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;

        [Tooltip("The thing itself as a skin of light, its western and its eastern half. Their own z points up: across it they are full of light.")]
        [SerializeField] MeshRenderer[] _halves = Array.Empty<MeshRenderer>();

        [Tooltip("What lights the ground and the thing, west and east.")]
        [SerializeField] Light[] _lamps = Array.Empty<Light>();
        [SerializeField] ParticleSystem _air;

        [Tooltip("Its own colour, while nobody is there.")]
        [SerializeField] Color _own = Color.white;

        [Tooltip("Where its picture hangs, seen from the place (m).")]
        [SerializeField] Vector3 _picture = new Vector3(0f, 4f, 1.2f);

        readonly LineRenderer[] _ring = new LineRenderer[2], _hold = new LineRenderer[2];
        readonly MeshRenderer[] _pool = new MeshRenderer[2];
        readonly Color[] _color = new Color[2];
        readonly float[] _strength = new float[2];
        readonly Vector3[] _points = new Vector3[Points];
        readonly List<Material> _made = new List<Material>();
        MaterialPropertyBlock _block;
        float _radius = 2.3f;
        float _flash;
        bool _wokenUp;

        public Vector3 PictureAt => transform.position + _picture;

        /// <summary>How strongly the thing itself is lit, and in which colour its half is, for tests.</summary>
        public float Strength(int half) => _strength[half];
        public Color ColorOf(int half) => _color[half];

        void Awake() => WakeUp();

        void WakeUp()
        {
            if (_wokenUp)
            {
                return;
            }

            _wokenUp = true;
            _block = new MaterialPropertyBlock();
            Material line = Made(0, 0.5f, 0f), arc = Made(0, 0.7f, 0f), pool = Made(1, 0.05f, 0.35f);

            // Full where it faces us, and brighter still at its edges: both in one colour.
            Material fill = Made(2, 0.02f, 0.2f), edge = Made(3, 0.35f, 0.25f);
            fill.SetFloat(CullId, (float)CullMode.Back);
            for (int i = 0; i < 2; i++)
            {
                _color[i] = _own;
                _ring[i] = KeeperLight.Line(transform, "Ring", line, 0.34f);
                _hold[i] = KeeperLight.Line(transform, "Hold", arc, 0.42f);
                _pool[i] = KeeperLight.Halo(transform, "Pool", pool);
                _pool[i].transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (LineRenderer one in new[] { _ring[i], _hold[i] })
                {
                    one.alignment = LineAlignment.TransformZ;
                    one.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    one.enabled = false;
                }
            }

            foreach (MeshRenderer half in _halves)
            {
                half.sharedMaterials = new[] { fill, edge };
                half.enabled = false;
            }

            foreach (Light lamp in _lamps)
            {
                lamp.intensity = 0f;
            }

            foreach (MeshRenderer one in _pool)
            {
                one.enabled = false;
            }
        }

        Material Made(int shape, float heart, float dust)
        {
            Material made = KeeperLight.Made(_light, shape, heart, dust, 0.7f, 0f);
            _made.Add(made);
            return made;
        }

        void OnDestroy() => _made.ForEach(Destroy);

        /// <summary>A sign was set here.</summary>
        public void Flash() => _flash = 1f;

        /// <summary>Goes on by a frame.</summary>
        /// <param name="there">0: there is nothing to see here yet. 1: the place is open.</param>
        /// <param name="who">The colours of those who stand here or have set their sign here, player 1 first.</param>
        /// <param name="signed">Which of them has set it.</param>
        /// <param name="held">How far each of them has held the button, 0 to 1.</param>
        public void Show(float there, float radius, IReadOnlyList<Color> who, IReadOnlyList<bool> signed, IReadOnlyList<float> held, float dt)
        {
            WakeUp();
            _radius = radius;
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 1.6f);
            float follow = 1f - Mathf.Exp(-9f * dt), breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f);
            int count = Mathf.Min(2, who.Count);
            for (int half = 0; half < 2; half++)
            {
                int whose = count == 0 ? -1 : half % count;
                float wants = whose < 0 ? Waits * (0.65f + 0.35f * breath) : (signed[whose] ? Signed : Stands + 0.4f * held[whose]) + _flash;
                _strength[half] = Mathf.Lerp(_strength[half], wants * there, follow);
                _color[half] = Color.Lerp(_color[half], whose < 0 ? _own : who[whose], follow);
            }

            for (int half = 0; half < 2; half++)
            {
                Present(half, count == 0);
                float full = half < count && !signed[half] ? held[half] : 0f;
                Arc(_hold[half], count < 2 ? 0f : half * Mathf.PI, (count < 2 ? 2f : 1f) * Mathf.PI * full, _radius * 0.86f);
                Paint(_hold[half], half < count ? who[half] : _own, full > 0.01f ? 1.7f * there : 0f);
            }

            ParticleSystem.EmissionModule emission = _air.emission;
            emission.rateOverTimeMultiplier = there <= 0f ? 0f : count == 0 ? 3f : 20f;
            ParticleSystem.MainModule main = _air.main;
            main.startColor = new ParticleSystem.MinMaxGradient(_color[0], _color[1]);
        }

        void Present(int half, bool empty)
        {
            float strength = _strength[half];
            Arc(_ring[half], half * Mathf.PI, Mathf.PI, _radius);
            Paint(_ring[half], _color[half], strength * 1.1f);

            // Two pools, each a little to its own side, so that two colours are two colours.
            _pool[half].transform.position = transform.position + new Vector3(half == 0 ? -0.5f : 0.5f, Above * 0.6f, 0f) * (empty ? 0f : 1f) + Vector3.up * Above * 0.4f;
            _pool[half].transform.localScale = Vector3.one * _radius * 2.7f;
            KeeperLight.Shine(_pool[half], _block, _color[half], Color.Lerp(_color[half], Color.white, 0.3f), empty ? 0f : strength * 0.5f);
            if (half < _halves.Length)
            {
                // Nobody there: the throne and the tree are what they are.
                KeeperLight.Shine(_halves[half], _block, _color[half], Color.Lerp(_color[half], Color.white, 0.45f), empty ? strength * 0.25f : strength * 0.7f);
            }

            if (half < _lamps.Length)
            {
                _lamps[half].color = _color[half];
                _lamps[half].intensity = empty ? 0f : strength * 5f;
            }
        }

        void Paint(LineRenderer line, Color color, float strength) => KeeperLight.Shine(line, _block, color, Color.Lerp(color, Color.white, 0.6f), strength);

        /// <summary>From the south round by the west: the first half is player 1's.</summary>
        void Arc(LineRenderer line, float from, float far, float radius)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(Points * Mathf.Clamp01(far / (2f * Mathf.PI))) + 1);
            count = Mathf.Min(count, Points);
            for (int i = 0; i < count; i++)
            {
                float turn = from + far * i / (count - 1);
                _points[i] = transform.position + new Vector3(-Mathf.Sin(turn) * radius, Above, -Mathf.Cos(turn) * radius);
            }

            line.positionCount = count;
            line.SetPositions(_points);
        }
    }
}
