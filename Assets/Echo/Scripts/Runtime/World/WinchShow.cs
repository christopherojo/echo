using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// What one sees of a <see cref="Winch"/> at work, all of it on the thing itself: two weights go up beside the wheel as it is wound
    /// and sink as it runs back, the snow on the beam over it trembles at every stroke, half of it comes down half way and the rest at
    /// the end, the leaves of its gate give a little, and the knob of the lever that is next shines.
    /// </summary>
    public sealed class WinchShow : MonoBehaviour
    {
        [Tooltip("They hang on their chains and go up by so much (m).")]
        [SerializeField] Transform[] _weights = new Transform[0];
        [SerializeField] float _rise = 2.6f;

        [Tooltip("The snow on the beam, in the order in which it comes down, and the height of the floor under it.")]
        [SerializeField] Transform[] _loads = new Transform[0];
        [SerializeField] float _floor;

        [Tooltip("The end of each lever: left, right.")]
        [SerializeField] Transform[] _knobs = new Transform[0];

        [Tooltip("Optional: what each leaf of the gate hangs in (left, right), and how far it gives before the gate opens (m).")]
        [SerializeField] Transform[] _leaves = new Transform[0];
        [SerializeField] float _give = 0.3f;
        [SerializeField] Material _glow;
        [SerializeField] Material _debrisMaterial;

        const float ShakeTime = 0.7f, JoltTime = 0.45f, Gravity = 15f, Forward = 1.5f, Light = 0.62f;

        static readonly Color Snow = new Color(0.95f, 0.97f, 1f), SnowShade = new Color(0.72f, 0.82f, 0.96f);

        CallLight[] _lights;
        DustCloud _snow;
        Vector3[] _weightRest, _loadRest, _leafRest;
        float[] _falling;
        bool[] _lies;
        float _shake, _strength, _jolt;
        int _down;

        /// <summary>How far up the weights are (0 to 1).</summary>
        public float Shown { get; private set; }

        /// <summary>So many loads of snow have come down, or are on their way.</summary>
        public int LoadsDown => _down;

        /// <summary>This lever's knob shines: it is its turn.</summary>
        public bool Calls(int lever) => _lights != null && _lights[lever].IsOn;

        void Awake()
        {
            _lights = System.Array.ConvertAll(_knobs, knob => new CallLight(transform, _glow, _debrisMaterial, Light));
            _snow = new DustCloud(transform, _debrisMaterial, Snow, SnowShade, 360);
            _weightRest = System.Array.ConvertAll(_weights, one => one.localPosition);
            _loadRest = System.Array.ConvertAll(_loads, one => one.localPosition);
            _leafRest = System.Array.ConvertAll(_leaves, one => one.localPosition);
            _falling = new float[_loads.Length];
            _lies = new bool[_loads.Length];
        }

        /// <summary>It was wound up long ago: the snow lies before the wheel.</summary>
        public void Finish()
        {
            for (int i = _down; i < _loads.Length; i++)
            {
                Lie(i);
            }

            _down = _loads.Length;
        }

        /// <summary>A stroke that counted: everything on it gets a jerk, the harder the further it is wound.</summary>
        public void Stroke(float share)
        {
            _shake = ShakeTime;
            _jolt = JoltTime;
            _strength = Mathf.Lerp(0.35f, 1f, share);
            CameraShake.Add(0.06f + 0.12f * share);
            for (int i = _down; i < _loads.Length; i++)
            {
                for (int k = Mathf.CeilToInt(Mathf.Lerp(5f, 18f, share)); k > 0; k--)
                {
                    Crumb(_loads[i], 0.34f);
                }
            }
        }

        /// <param name="shown">How far the wheel is seen to be wound (0 to 1).</param>
        /// <param name="loads">So many loads have come loose by now.</param>
        /// <param name="next">Whether each lever is the one to strike, and somebody is there to do it.</param>
        /// <param name="urgent">It is about to run back.</param>
        public void Tick(float dt, float shown, int loads, bool[] next, bool urgent)
        {
            Shown = shown;
            _shake = Mathf.Max(0f, _shake - dt);
            _jolt = Mathf.Max(0f, _jolt - dt);
            float jerk = 0.12f * Mathf.Sin(_jolt / JoltTime * Mathf.PI * 3f) * (_jolt / JoltTime);
            for (int i = 0; i < _weights.Length; i++)
            {
                _weights[i].localPosition = _weightRest[i] + Vector3.up * (_rise * shown + jerk);
                _weights[i].localRotation = Quaternion.Euler(0f, 0f, 30f * jerk * (i % 2 == 0 ? 1f : -1f));
            }

            for (int i = 0; i < _leaves.Length; i++)
            {
                _leaves[i].localPosition = _leafRest[i] + (i == 0 ? Vector3.left : Vector3.right) * (_give * shown);
            }

            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i].Tick(dt, next[i], _knobs[i].position, urgent);
            }

            while (_down < Mathf.Min(loads, _loads.Length))
            {
                _down++;
                SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: _loads[_down - 1].position);
            }

            for (int i = 0; i < _loads.Length; i++)
            {
                if (i < _down)
                {
                    Fall(i, dt);
                    continue;
                }

                float tremble = _strength * _shake / ShakeTime;
                _loads[i].localPosition = _loadRest[i] + new Vector3(0.05f * Mathf.Sin(_shake * 71f + i), 0.03f * Mathf.Abs(Mathf.Sin(_shake * 53f)), 0f) * tremble;
                if (tremble > 0.25f && Random.value < dt * 30f * tremble)
                {
                    Crumb(_loads[i], 0.24f);
                }
            }
        }

        /// <summary>It tips off the beam and bursts on the floor before the wheel. A low heap of it stays.</summary>
        void Fall(int i, float dt)
        {
            if (_lies[i])
            {
                return;
            }

            _falling[i] += dt;
            Transform load = _loads[i];
            float time = _falling[i];
            Vector3 start = StartOf(i);
            float height = start.y - 0.5f * Gravity * time * time;
            Vector3 at = start + Vector3.back * (Forward * Mathf.Clamp01(time / 0.5f));
            load.rotation = Quaternion.Euler(-40f * Mathf.Clamp01(time / 0.6f), 0f, 0f);
            if (height > _floor)
            {
                at.y = height;
                load.position = at;
                Crumb(load, 0.3f);
                return;
            }

            at = Lie(i);
            _snow.Ring(at, 2.4f, 40, 0.6f);
            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.3f, Vector3.up, Snow, SnowShade, 18, 5f, 0.2f);
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
            CameraShake.Add(0.35f);
        }

        Vector3 StartOf(int i) => _loads[i].parent != null ? _loads[i].parent.TransformPoint(_loadRest[i]) : _loadRest[i];

        /// <summary>The low heap it is once it has come down. Returns where.</summary>
        Vector3 Lie(int i)
        {
            Vector3 at = StartOf(i) + Vector3.back * Forward;
            at.y = _floor;
            _lies[i] = true;
            _loads[i].SetPositionAndRotation(at, Quaternion.identity);
            _loads[i].localScale = Vector3.Scale(_loads[i].localScale, new Vector3(1.05f, 0.42f, 1.5f));
            return at;
        }

        /// <summary>A little of it comes off the edge.</summary>
        void Crumb(Transform load, float size)
        {
            Vector3 from = load.position + new Vector3(Random.Range(-1.2f, 1.2f), 0f, -Random.Range(0.3f, 0.5f));
            _snow.Throw(from, from + new Vector3(Random.Range(-0.15f, 0.15f), -Random.Range(1.2f, 3f), -Random.Range(0f, 0.3f)), size, Random.Range(0.6f, 1f));
        }
    }
}
