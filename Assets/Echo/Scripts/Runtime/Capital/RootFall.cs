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
    /// The isle itself comes down here as well, and its rings run over the whole lake (N255).
    /// </summary>
    public sealed class RootFall : MonoBehaviour
    {
        static readonly Color Spray = new Color(0.97f, 0.95f, 1f), Water = new Color(0.66f, 0.58f, 0.92f);

        /// <summary>How far a ring runs (m) and how long (s), and how high its crest is where it begins (m).</summary>
        const float RingFar = 34f, RingTime = 3.4f, Crest = 1.5f;

        /// <summary>The isle's own: out to the shores, and so long.</summary>
        const float WaveFar = 170f, WaveTime = 9f;

        [SerializeField] CapitalConfig _config;

        [Tooltip("The lake's own water and what foams on it.")]
        [SerializeField] Material _water;
        [SerializeField] Material _foam;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] float _level;

        readonly List<Vector3> _line = new List<Vector3>();
        struct Wave
        {
            public WaterRing Ring;
            public Vector2 At;
            public float Time, Strong, From, Far, Lasts;
        }

        readonly List<Wave> _rings = new List<Wave>();
        readonly Stack<WaterRing> _spare = new Stack<WaterRing>(), _spareWide = new Stack<WaterRing>();
        DustCloud _spray, _wall;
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
            foreach (Wave wave in _rings)
            {
                wave.Ring.Destroy();
            }

            foreach (Stack<WaterRing> spare in new[] { _spare, _spareWide })
            {
                foreach (WaterRing ring in spare)
                {
                    ring.Destroy();
                }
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

        /// <summary>The isle strikes the lake: a wall of spray leaps up all round its shore, and great rings run out from it, one behind the other.</summary>
        /// <param name="reach">Half its width and half its length (m).</param>
        public void Land(Vector3 middle, Vector2 reach)
        {
            middle.y = _level;
            _wall ??= new DustCloud(transform, _debrisMaterial, Spray, new Color(0.84f, 0.8f, 1f), 900);
            const int round = 40;
            for (int i = 0; i < round; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / round, 0f) * Vector3.forward, foot = middle + new Vector3(way.x * reach.x, 0f, way.z * reach.y);
                for (int k = 0; k < 14; k++)
                {
                    // The wall itself, and in front of it what is thrown out over the lake.
                    bool high = k % 3 != 0;
                    float out_ = high ? Random.Range(0.5f, 5f) : Random.Range(5f, 15f), up = high ? Random.Range(5f, 19f) : Random.Range(1f, 6f);
                    Vector3 aside = Vector3.Cross(Vector3.up, way) * Random.Range(-3f, 3f);
                    _wall.Throw(foot + aside + way * (out_ * 0.3f), foot + aside + way * out_ + Vector3.up * up, Random.Range(2.8f, 5.4f), high ? 2.6f : 1.8f);
                }

                if (i % 2 == 0)
                {
                    ShardBurst.Spawn(_debrisMaterial, foot + Vector3.up * 0.5f, way * 0.5f + Vector3.up, Spray, Water, 16, 27f, 0.8f);
                }
            }

            float shore = Mathf.Min(reach.x, reach.y);
            for (int i = 0; i < 5; i++)
            {
                Ring(middle, 2.3f - 0.35f * i, -0.85f * i, shore, WaveFar, WaveTime, true);
            }

            SoundPlayer.PlayCue(lib => lib.Surge, volume: 0.8f, pitchJitter: 0f, cooldown: 0.2f, rank: SoundRank.Player, pitch: 0.6f);
        }

        /// <summary>It lies still: one last, low ring runs away from it.</summary>
        public void Settle(Vector3 middle, Vector2 reach)
        {
            Ring(middle, 0.9f, 0f, Mathf.Min(reach.x, reach.y), WaveFar * 0.7f, WaveTime * 0.8f, true);
            for (int i = 0; i < 30; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 12f, 0f) * Vector3.forward, foot = middle + new Vector3(way.x * reach.x, 0f, way.z * reach.y);
                _wall?.Throw(foot, foot + way * 4f + Vector3.up * Random.Range(0.5f, 2f), Random.Range(1.4f, 2.4f), 1.4f);
            }
        }

        void Ring(Vector3 at, float strong, float time = 0f) => Ring(at, strong, time, 2.5f, RingFar * Mathf.Sqrt(strong), RingTime, false);

        /// <param name="time">Below 0 it only begins after so long (s).</param>
        /// <param name="wide">A swell and no ripple: only those of the isle.</param>
        void Ring(Vector3 at, float strong, float time, float from, float far, float lasts, bool wide)
        {
            // Wider than the lake: it never meets an end.
            Stack<WaterRing> spare = wide ? _spareWide : _spare;
            WaterRing ring;
            if (spare.Count > 0)
            {
                ring = spare.Pop();
            }
            else
            {
                ring = new WaterRing(transform, _water, _foam, new Rect(at.x - 200f, at.z - 200f, 400f, 400f), _level, Crest, width: wide ? 6f : 3.2f);
                CapitalLayers.Move(gameObject, CapitalLayers.NotMirrored); // the lake would show it from below
            }

            _rings.Add(new Wave { Ring = ring, At = new Vector2(at.x, at.z), Time = time, Strong = strong, From = from, Far = far, Lasts = lasts });
        }

        void Run(float dt)
        {
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                Wave wave = _rings[i];
                wave.Time += dt;
                _rings[i] = wave;
                if (wave.Time >= wave.Lasts)
                {
                    wave.Ring.Hide();
                    (wave.Lasts > RingTime ? _spareWide : _spare).Push(wave.Ring);
                    _rings.RemoveAt(i);
                }
                else if (wave.Time > 0f)
                {
                    float u = wave.Time / wave.Lasts;
                    wave.Ring.Show(wave.At, Mathf.Lerp(wave.From, wave.Far, 1f - (1f - u) * (1f - u)), wave.Strong * (1f - u) * Mathf.Clamp01(u * 12f));
                }
            }
        }
    }
}
