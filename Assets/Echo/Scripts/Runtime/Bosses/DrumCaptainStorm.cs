using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Echo.Bosses
{
    /// <summary>
    /// The weather in the Drum Captain's court, to be seen and felt: streaks of snow that fly with her gale while it pushes everybody, and the
    /// crowd's snowballs with the dark they throw on the ground. A sword that meets one tells the <see cref="DrumCaptainBrain"/>.
    /// </summary>
    public sealed class DrumCaptainStorm
    {
        /// <summary>So many streaks a second in the full gale, how fast they fly (m/s), and how high at the most (m).</summary>
        const float Streaks = 110f, StreakSpeed = 20f, StreaksHigh = 2.8f;

        static readonly Color White = new Color(0.97f, 0.99f, 1f), Shaded = new Color(0.72f, 0.82f, 0.97f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        static Mesh _streak, _ball;
        static Material _soft;

        sealed class Seen
        {
            public DrumSnowball Ball;
            public GaleSnowball Body;
            public FallShade Shade;
            public Vector3 Spin;
        }

        readonly List<Seen> _seen = new List<Seen>();
        readonly Stack<Seen> _spare = new Stack<Seen>();
        readonly DrumCaptainBrain _brain;
        readonly DrumCaptainConfig _config;
        readonly DrumSounds _sounds;
        readonly Transform _parent;
        readonly Material _snow, _shade;
        readonly DustCloud _dust;
        readonly ParticleSystem _streaks;
        readonly StarFlash _glint;
        readonly Vector3 _middle;
        readonly float _radius;
        float _toBlow;

        /// <param name="shade">What the dark under a ball is made of; null: none is laid.</param>
        public DrumCaptainStorm(DrumCaptainBrain brain, DrumCaptainConfig config, DrumSounds sounds, Transform parent, Vector3 middle, float radius, DustCloud dust, Material snow, Material shade, Material glint)
        {
            _brain = brain;
            _config = config;
            _sounds = sounds;
            _parent = parent;
            _middle = middle;
            _radius = radius;
            _dust = dust;
            _snow = snow;
            _shade = shade;
            _streaks = MakeStreaks();
            _glint = StarFlash.Create(parent, glint, StarHue.Gold);
        }

        // ---- the gale -----------------------------------------------------------------------------------------------------------

        /// <summary>Everybody on her ground is pushed.</summary>
        public void Push(IReadOnlyList<PlayerController> players, float deltaTime)
        {
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead || _brain.Gale <= 0f)
                {
                    continue;
                }

                Vector3 at = player.transform.position;
                Vector2 push = _brain.PushAt(new Vector2(at.x, at.z));
                player.Shove(new Vector3(push.x, 0f, push.y) * deltaTime);
            }
        }

        /// <summary>She has let it loose: a wall of snow leaves her.</summary>
        public void Burst(Vector3 here)
        {
            var way = new Vector3(_brain.Wind.x, 0f, _brain.Wind.y);
            _dust.Fan(here + Vector3.up * 0.8f, way, 55f, 8f, 40, 0.6f);
            _sounds.Play(DrumSound.Gust, here + Vector3.up * 2f, rank: SoundRank.BossWarning);
            CameraShake.Add(0.35f);
        }

        /// <summary>With every beat it swells again.</summary>
        public void Swell()
        {
            if (_brain.Gale > 0f)
            {
                _sounds.Play(DrumSound.Gust, _middle + Vector3.up * 2f, 0.6f * _brain.Gale, 0.88f, SoundRank.Usual);
            }
        }

        void Blow(float dt)
        {
            float gale = _brain.Gale;
            _toBlow += Streaks * gale * dt;
            var way = new Vector3(_brain.Wind.x, 0f, _brain.Wind.y);
            Vector3 across = Vector3.Cross(Vector3.up, way);
            for (; _toBlow >= 1f; _toBlow -= 1f)
            {
                // From the windward side over the whole court, low and high.
                float size = Random.Range(0.5f, 1f);
                Vector3 at = _middle - way * Random.Range(-_radius * 0.6f, _radius * 1.1f) + across * Random.Range(-_radius, _radius) + Vector3.up * (0.15f + StreaksHigh * Random.value * Random.value);
                _streaks.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = way * (StreakSpeed * Random.Range(0.8f, 1.2f)) + Vector3.up * Random.Range(-0.5f, 0.5f),
                    startSize3D = new Vector3(0.05f, 0.05f, 1.9f) * size,
                    startLifetime = Random.Range(0.35f, 0.7f),
                    startColor = Color.Lerp(White, Shaded, Random.value),
                    rotation3D = new Vector3(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f),
                }, 1);
            }
        }

        /// <summary>While the beater goes round over her head the snow is drawn to her.</summary>
        /// <param name="near">0 as it begins, 1 as the gale breaks loose.</param>
        public void DrawIn(Vector3 here, float near, float dt) => _dust.DrawIn(here, 4.5f, near, dt);

        ParticleSystem MakeStreaks()
        {
            var blown = new GameObject("Gale");
            blown.SetActive(false);
            blown.transform.SetParent(_parent, false);
            var particles = blown.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startRotation3D = true;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.25f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            var renderer = blown.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.mesh = Streak();
            if (_soft == null)
            {
                // Without the ink line, which would be thicker than they are.
                _soft = new Material(_snow) { name = "Snow Streak", hideFlags = HideFlags.DontSave };
                _soft.SetFloat("_OutlineWidth", 0f);
            }

            renderer.sharedMaterial = _soft;
            // Baked vertices carry the colour to the toon shader; instancing would drop it.
            renderer.enableGPUInstancing = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            blown.SetActive(true);
            return particles;
        }

        // ---- the snowballs --------------------------------------------------------------------------------------------------------

        Vector3 InWorld(Vector3 onGround) => new Vector3(onGround.x, _middle.y + onGround.y, onGround.z);

        /// <summary>Once a frame, after the brain.</summary>
        /// <param name="tell">What the boss's clock is slowed for (<see cref="BossNumbers.RealTime"/>).</param>
        public void Show(IReadOnlyList<BossTarget> targets, float tell, float dt)
        {
            Blow(dt);
            for (int i = _seen.Count - 1; i >= 0; i--)
            {
                if (!Flies(_seen[i].Ball))
                {
                    Burst(_seen[i].Body.transform.position, 12);
                    Leave(_seen[i]);
                    _seen.RemoveAt(i);
                }
            }

            foreach (DrumSnowball ball in _brain.Snowballs)
            {
                Seen seen = _seen.Find(one => one.Ball == ball) ?? Take(ball);
                Transform body = seen.Body.transform;
                body.position = InWorld(ball.Place);
                body.Rotate(seen.Spin * dt, Space.World);
                float near = 1f - Mathf.Clamp01(ball.Left / ball.Flight);
                if (seen.Shade != null && !ball.GoesBack)
                {
                    // Small and faint while it is high, and as wide as it bursts when it is there.
                    seen.Shade.Lay(InWorld(new Vector3(ball.To.x, 1.2f, ball.To.y)), 3f, _config.SnowballBurst * Mathf.Lerp(0.35f, 1f, near));
                }
                else
                {
                    seen.Shade?.Hide();
                }
            }

            ShowSign(targets, tell);
        }

        bool Flies(DrumSnowball ball)
        {
            foreach (DrumSnowball one in _brain.Snowballs)
            {
                if (one == ball)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The gold star, on whichever comes down on somebody next.</summary>
        void ShowSign(IReadOnlyList<BossTarget> targets, float tell)
        {
            float soonest = 0f;
            Vector3 at = Vector3.zero;
            foreach (BossTarget target in targets)
            {
                float left = _brain.TimeToBall(target, out DrumSnowball ball);
                if (left > 0f && (soonest <= 0f || left < soonest))
                {
                    soonest = left;
                    at = InWorld(ball.Place);
                }
            }

            ParryCue.Show(_glint, at, BossNumbers.RealTime(soonest, tell));
        }

        Seen Take(DrumSnowball ball)
        {
            Seen seen = _spare.Count > 0 ? _spare.Pop() : Make();
            seen.Ball = ball;
            seen.Spin = Random.onUnitSphere * Random.Range(180f, 320f);
            seen.Body.transform.position = InWorld(ball.Place);
            seen.Body.gameObject.SetActive(true);
            _seen.Add(seen);
            _sounds.Play(DrumSound.SnowThrow, InWorld(ball.Place), 0.9f, rank: SoundRank.Usual);
            return seen;
        }

        Seen Make()
        {
            var body = new GameObject("Snowball", typeof(MeshFilter), typeof(MeshRenderer));
            body.SetActive(false);
            body.transform.SetParent(_parent, false);
            body.transform.localScale = Vector3.one * _config.SnowballRadius;
            body.GetComponent<MeshFilter>().sharedMesh = Ball();
            body.GetComponent<MeshRenderer>().sharedMaterial = _snow;
            var touch = body.AddComponent<SphereCollider>();
            touch.isTrigger = true;
            touch.radius = 1.1f;
            var moves = body.AddComponent<Rigidbody>();
            moves.isKinematic = true;
            moves.useGravity = false;
            var seen = new Seen { Body = body.AddComponent<GaleSnowball>(), Shade = _shade != null ? new FallShade(_shade, "Snowball Shade") : null };
            seen.Body.Cut += _ => OnCut(seen);
            return seen;
        }

        void OnCut(Seen seen)
        {
            Vector3 at = seen.Body.transform.position;
            bool was = seen.Ball.GoesBack;
            if (!_brain.CutBall(seen.Ball))
            {
                _sounds.Play(DrumSound.SnowBurst, at, 0.7f, 1.12f, SoundRank.Usual);
                return;
            }

            if (!was)
            {
                SentBack(at);
            }
        }

        /// <summary>It flies back at her: that has to be seen.</summary>
        public void SentBack(Vector3 at)
        {
            ShardBurst.Spawn(_snow, at, Vector3.up, Gold, White, 16, 7f, 0.16f);
            _sounds.Play(DrumSound.SnowBack, at);
            CameraShake.Add(0.12f);
        }

        public Vector3 PlaceOf(DrumSnowball ball) => InWorld(ball.Place);

        void Burst(Vector3 at, int chips)
        {
            _dust.Ring(new Vector3(at.x, _middle.y + 0.05f, at.z), _config.SnowballBurst, 10, 0.42f);
            ShardBurst.Spawn(_snow, at, Vector3.up, White, Shaded, chips, 5f, 0.24f);
            _sounds.Play(DrumSound.SnowBurst, at, 0.9f, rank: SoundRank.Usual);
        }

        void Leave(Seen seen)
        {
            seen.Body.gameObject.SetActive(false);
            seen.Shade?.Hide();
            seen.Ball = null;
            _spare.Push(seen);
        }

        /// <summary>A new try: the air is clear.</summary>
        public void Clear()
        {
            foreach (Seen seen in _seen)
            {
                Leave(seen);
            }

            _seen.Clear();
            _streaks.Clear();
            _glint.Hide();
        }

        public void Destroy()
        {
            Clear();
            foreach (Seen seen in _spare)
            {
                seen.Shade?.Remove();
                if (seen.Body != null)
                {
                    Object.Destroy(seen.Body.gameObject);
                }
            }
        }

        // ---- shapes ----------------------------------------------------------------------------------------------------------------

        /// <summary>A thin splinter along its way, 1 m long and thick.</summary>
        static Mesh Streak() => _streak != null ? _streak : _streak = Shape("Snow Streak",
            new[] { new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, -0.25f, 0f), new Vector3(-0.45f, -0.25f, 0f), new Vector3(0f, 0f, -0.5f) },
            new[] { 0, 1, 2, 0, 2, 3, 0, 3, 1, 4, 2, 1, 4, 3, 2, 4, 1, 3 });

        /// <summary>A ball pressed together by hand: round, with flat places (radius 1).</summary>
        static Mesh Ball()
        {
            if (_ball != null)
            {
                return _ball;
            }

            const int rings = 6, around = 9;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float down = Mathf.PI * ring / rings;
                for (int i = 0; i < around; i++)
                {
                    float angle = Mathf.PI * 2f * (i + 0.5f * (ring % 2)) / around;
                    float bump = 1f + 0.09f * Mathf.Sin(ring * 2.3f + i * 4.1f) * Mathf.Sin(down);
                    points.Add(new Vector3(Mathf.Sin(down) * Mathf.Cos(angle), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(angle)) * bump);
                }
            }

            for (int ring = 0; ring < rings; ring++)
            {
                for (int i = 0; i < around; i++)
                {
                    int a = ring * around + i, b = ring * around + (i + 1) % around, c = a + around, d = b + around;
                    faces.AddRange(new[] { a, b, c, b, d, c });
                }
            }

            return _ball = Shape("Snowball", points.ToArray(), faces.ToArray());
        }

        /// <summary>Flat faces, white, looking outwards.</summary>
        static Mesh Shape(string name, Vector3[] points, int[] faces)
        {
            var corners = new Vector3[faces.Length];
            var order = new int[faces.Length];
            var white = new Color32[faces.Length];
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]];
                bool inward = Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f;
                (corners[i], corners[i + 1], corners[i + 2]) = inward ? (a, c, b) : (a, b, c);
            }

            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
                white[i] = Color.white;
            }

            var mesh = new Mesh { name = name, vertices = corners, triangles = order, colors32 = white, hideFlags = HideFlags.DontSave };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
