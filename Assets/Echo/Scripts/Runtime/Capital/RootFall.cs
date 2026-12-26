using System.Collections.Generic;
using Echo.Audio;
using Echo.Bosses;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// A root that has let go comes down on the lake: it gives, hangs for a moment and falls. Where its lowest parts strike first the water
    /// leaps up, and the splash runs along it; its middle strikes with a heavy thud. Rings run out over the lake long after it is gone.
    /// </summary>
    public sealed class RootFall : MonoBehaviour
    {
        static readonly Color Spray = new Color(0.97f, 0.95f, 1f), Water = new Color(0.66f, 0.58f, 0.92f);

        /// <summary>How far a ring runs (m) and how long (s), and how high its crest is where it begins (m).</summary>
        const float RingFar = 34f, RingTime = 3.4f, Crest = 1.5f;

        [SerializeField] CapitalConfig _config;

        [Tooltip("The lake's own water and what foams on it.")]
        [SerializeField] Material _water;
        [SerializeField] Material _foam;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] float _level;

        readonly List<Vector3> _line = new List<Vector3>();
        readonly List<(WaterRing ring, Vector2 at, float time, float strong)> _rings = new List<(WaterRing, Vector2, float, float)>();
        readonly Stack<WaterRing> _spare = new Stack<WaterRing>();
        DustCloud _spray;
        int _next, _heavy;
        float _since = -1f;

        /// <summary>Its middle has struck the water.</summary>
        public bool HasStruck { get; private set; }

        /// <summary>Rings on the lake now.</summary>
        public int Rings => _rings.Count;

        /// <summary>How far a root has come down so long after it let go (m): it gives a little, and then it falls.</summary>
        public static float Drop(CapitalConfig config, float since)
        {
            if (since <= config.RootGives)
            {
                return config.RootGives <= 0f ? 0f : 0.4f * Mathf.SmoothStep(0f, 1f, since / config.RootGives);
            }

            float falls = since - config.RootGives;
            return 0.4f + 0.5f * config.RootPull * falls * falls;
        }

        /// <param name="line">Along the root, how high over the water its underside is there.</param>
        public void Begin(IReadOnlyList<Vector3> line)
        {
            _line.Clear();
            _line.AddRange(line);
            _line.Sort((a, b) => a.y.CompareTo(b.y));
            _next = 0;
            _heavy = _line.Count / 2;
            _since = 0f;
            HasStruck = false;
        }

        void Awake() => _spray = new DustCloud(transform, _debrisMaterial, Spray, new Color(0.84f, 0.8f, 1f));

        void OnDestroy()
        {
            foreach ((WaterRing ring, _, _, _) in _rings)
            {
                ring.Destroy();
            }

            foreach (WaterRing ring in _spare)
            {
                ring.Destroy();
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            Run(dt);
            if (_since < 0f)
            {
                return;
            }

            _since += dt;
            float drop = Drop(_config, _since);
            while (_next < _line.Count && _line[_next].y - _level <= drop)
            {
                Strike(_line[_next], _next == _heavy);
                _next++;
            }

            if (_next >= _line.Count)
            {
                _since = -1f;
            }
        }

        void Strike(Vector3 at, bool heavy)
        {
            at.y = _level;
            float strong = heavy ? 1.5f : 1f;
            for (int i = 0; i < (heavy ? 26 : 15); i++)
            {
                // A wall of it goes straight up, and the rest is thrown to the sides.
                Vector3 way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                float out_ = Random.Range(0.5f, 5f), up = Random.Range(2f, 11f) * (1f - out_ / 9f);
                _spray.Throw(at + way * (out_ * 0.4f), at + (way * out_ + Vector3.up * up) * strong, Random.Range(1.4f, 2.7f) * strong, 1.5f);
            }

            ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.4f, Vector3.up, Spray, Water, heavy ? 60 : 26, heavy ? 26f : 18f, heavy ? 0.8f : 0.55f);
            Ring(at, strong);
            if (!heavy)
            {
                CameraShake.Add(0.22f);
                SoundPlayer.PlayCue(lib => lib.WaterSpout, volume: 0.6f, pitchJitter: 0.12f, cooldown: 0.12f, rank: SoundRank.Player, pitch: 0.72f);
                return;
            }

            HasStruck = true;
            Ring(at, 0.8f, -0.5f);
            Ring(at, 0.5f, -1f);
            CameraShake.Add(_config.ThudShake);
            CameraShake.AddImpulse(Vector3.down, 1f);
            // The blow itself, the lake under it, and what comes down again.
            SoundPlayer.PlayCue(lib => lib.StoneSlam, volume: 1f, pitchJitter: 0f, cooldown: 0.2f, duckAmbience: true, rank: SoundRank.BossWarning, pitch: 0.55f);
            SoundPlayer.PlayCue(lib => lib.Breach, volume: 1f, pitchJitter: 0f, cooldown: 0.2f, rank: SoundRank.BossWarning, pitch: 0.7f);
            SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.9f, pitchJitter: 0f, cooldown: 0.2f, rank: SoundRank.Player, pitch: 0.8f);
        }

        /// <param name="time">Below 0 it only begins after so long (s).</param>
        void Ring(Vector3 at, float strong, float time = 0f)
        {
            // Wider than the lake: it never meets an end.
            WaterRing ring;
            if (_spare.Count > 0)
            {
                ring = _spare.Pop();
            }
            else
            {
                ring = new WaterRing(transform, _water, _foam, new Rect(at.x - 200f, at.z - 200f, 400f, 400f), _level, Crest, width: 3.2f);
                CapitalLayers.Move(gameObject, CapitalLayers.NotMirrored); // the lake would show it from below
            }

            _rings.Add((ring, new Vector2(at.x, at.z), time, strong));
        }

        void Run(float dt)
        {
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                (WaterRing ring, Vector2 at, float time, float strong) = _rings[i];
                time += dt;
                _rings[i] = (ring, at, time, strong);
                if (time >= RingTime)
                {
                    ring.Hide();
                    _spare.Push(ring);
                    _rings.RemoveAt(i);
                }
                else if (time > 0f)
                {
                    float u = time / RingTime;
                    ring.Show(at, Mathf.Lerp(2.5f, RingFar * Mathf.Sqrt(strong), 1f - (1f - u) * (1f - u)), strong * (1f - u) * Mathf.Clamp01(u * 12f));
                }
            }
        }
    }
}
