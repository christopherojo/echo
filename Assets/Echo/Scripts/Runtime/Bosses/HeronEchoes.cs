using System.Collections.Generic;
using Echo.Combat;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The Lantern Heron's echo: the same bird made of nothing but light. It stands where the real one stood, draws back as that did,
    /// and strikes in the old place once more. Up to four at a time; each fades as soon as its strike is over, or when somebody
    /// brings light to where it aims. No sword meets it, but an echo of the players breaks it before it strikes (N427).
    /// </summary>
    public sealed class HeronEchoes
    {
        /// <summary>One for each of its blows: it strikes at everybody who plays.</summary>
        public const int Most = PlayerDeviceRoster.MaxPlayers;

        /// <summary>It comes this fast, is seen this long after its strike, and then fades; one that is driven off fades faster (s).</summary>
        const float ComeTime = 0.22f, StayTime = 0.2f, FadeTime = 0.45f, DrivenTime = 0.18f;

        /// <summary>As it shows itself for the first time it steps out of the real one: so far to its side, for so long (m, s).</summary>
        const float StepAside = 5.5f, StepTime = 1.7f;

        /// <summary>What can be struck of it: its legs, so far round its middle and so high (m); and only once so much of it can be seen (share).</summary>
        const float LegsReach = 1.2f, LegsHeight = 5f, StruckFrom = 0.4f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Light = new Color(0.93f, 0.8f, 1f), Violet = new Color(0.7f, 0.36f, 1f);

        sealed class Bird
        {
            public Transform Root, Bill;
            public Renderer[] Parts;
            public ClipPoser Poser;
            public StarFlash Glint;
            public MemoryBody Legs;

            /// <summary>The strike it is here for; null: it is free.</summary>
            public HeronRepeat For;

            /// <summary>Seconds since its bill came down (-1: not yet), and since it stepped out of the real one (-1: it doesn't).</summary>
            public float Since = -1f, Steps = -1f;

            /// <summary>Somebody parried it, or light drove it off.</summary>
            public bool Driven;
            public Vector3 From;
            public float Shown;
        }

        readonly List<Bird> _birds = new List<Bird>();
        readonly System.Action<HeronRepeat> _broken;
        readonly HeronConfig _config;
        readonly AnimationClip _spear, _wake;
        readonly Material _debris;
        readonly float _floor;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="model">The real one's body, as it is before anything is added to it.</param>
        /// <param name="bill">The tip of its bill, somewhere under that.</param>
        /// <param name="light">What its echo is made of (Echo/Memory).</param>
        /// <param name="broken">An echo of the players has broken the one that stood there for this strike.</param>
        public HeronEchoes(Transform parent, GameObject model, Transform bill, AnimationClip spear, AnimationClip wake, HeronConfig config, float floor, Material light, Material glint, Material debris,
            System.Action<HeronRepeat> broken)
        {
            _broken = broken;
            _config = config;
            _spear = spear;
            _wake = wake;
            _floor = floor;
            _debris = debris;
            int tip = System.Array.IndexOf(model.GetComponentsInChildren<Transform>(true), bill);
            for (int i = 0; i < Most; i++)
            {
                var root = new GameObject($"Heron Echo {i + 1}").transform;
                root.SetParent(parent, false);
                GameObject body = Object.Instantiate(model, root);
                var bird = new Bird { Root = root, Bill = body.GetComponentsInChildren<Transform>(true)[tip], Parts = body.GetComponentsInChildren<Renderer>(true) };
                foreach (Collider part in body.GetComponentsInChildren<Collider>(true))
                {
                    // No sword meets it.
                    part.enabled = false;
                    Object.Destroy(part);
                }

                foreach (Renderer part in bird.Parts)
                {
                    var all = new Material[part.sharedMaterials.Length];
                    System.Array.Fill(all, light);
                    part.sharedMaterials = all;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    part.receiveShadows = false;
                    part.enabled = false;
                }

                // Its bill has to be where it strikes, also while it can't be seen yet.
                var animator = body.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                bird.Poser = new ClipPoser(animator, root.name);
                bird.Glint = StarFlash.Create(parent, glint, StarHue.Gold);
                bird.Legs = MemoryBody.On(root, LegsReach, LegsHeight, () => Struck(bird));
                _birds.Add(bird);
            }
        }

        /// <summary>How many of them can be seen now, for tests.</summary>
        public int Shown
        {
            get
            {
                int count = 0;
                foreach (Bird bird in _birds)
                {
                    count += bird.Shown > 0.5f ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>The first time: it steps out of the real one's side, opens its wings, and is gone again.</summary>
        public void StepOut(Vector3 from, float heading)
        {
            Bird bird = Free();
            if (bird != null)
            {
                bird.For = null;
                bird.Since = -1f;
                bird.Steps = bird.Shown = 0f;
                bird.Driven = false;
                bird.From = from;
                bird.Root.SetPositionAndRotation(from, Quaternion.Euler(0f, heading, 0f));
            }
        }

        /// <param name="targets">Whom it could catch: a glint on its bill says when to parry.</param>
        public void Show(HeronBrain brain, IReadOnlyList<BossTarget> targets, float dt)
        {
            foreach (HeronRepeat repeat in brain.Repeats)
            {
                if (_birds.Find(bird => bird.For == repeat) == null)
                {
                    Take(repeat);
                }
            }

            foreach (Bird bird in _birds)
            {
                if (bird.Steps >= 0f)
                {
                    Step(bird, dt);
                }
                else if (bird.For != null)
                {
                    Strike(bird, IsComing(bird.For, brain.Repeats), targets, dt, brain.Tell);
                }
            }
        }

        static bool IsComing(HeronRepeat one, IReadOnlyList<HeronRepeat> all)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == one)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>One that isn't here, or else the palest whose strike is over.</summary>
        Bird Free()
        {
            Bird best = null;
            foreach (Bird bird in _birds)
            {
                bool busy = bird.For != null && bird.Since < 0f && !bird.Driven;
                if (!busy && (best == null || bird.Shown < best.Shown))
                {
                    best = bird;
                }
            }

            return best;
        }

        void Take(HeronRepeat repeat)
        {
            Bird bird = Free();
            if (bird == null)
            {
                return;
            }

            bird.For = repeat;
            bird.Since = bird.Steps = -1f;
            bird.Shown = 0f;
            bird.Driven = false;
            bird.Root.SetPositionAndRotation(new Vector3(repeat.Stand.x, _floor, repeat.Stand.y), Quaternion.Euler(0f, repeat.Heading, 0f));
        }

        void Strike(Bird bird, bool coming, IReadOnlyList<BossTarget> targets, float dt, float tell)
        {
            HeronRepeat one = bird.For;
            if (coming)
            {
                bird.Shown = Mathf.MoveTowards(bird.Shown, 1f, dt / ComeTime);
                bird.Poser.Pose(_spear, LanternHeron.SpearTime(one.Whole - one.Left, one.Left, first: true));
                ParryCue.Show(bird.Glint, bird.Bill.position, BossNumbers.RealTime(TimeToBlow(one, targets), tell), _config.ParryCueTime);
            }
            else
            {
                bird.Glint.Hide();
                if (bird.Since < 0f && one.Left > 0f)
                {
                    bird.Driven = true;
                }
                else
                {
                    bird.Since = Mathf.Max(0f, bird.Since) + dt;
                    bird.Poser.Pose(_spear, LanternHeron.AfterSpear(bird.Since));
                }

                if (bird.Driven || bird.Since > StayTime)
                {
                    bird.Shown = Mathf.MoveTowards(bird.Shown, 0f, dt / (bird.Driven ? DrivenTime : FadeTime));
                }

                if (bird.Shown <= 0f)
                {
                    bird.For = null;
                }
            }

            Fade(bird);
        }

        void Step(Bird bird, float dt)
        {
            bird.Steps += dt;
            float u = Mathf.Clamp01(bird.Steps / StepTime);
            bird.Root.position = bird.From + bird.Root.right * (StepAside * Mathf.SmoothStep(0f, 1f, u * 1.6f));
            bird.Poser.Pose(_wake, HeronBrain.WakesAt - 0.3f + bird.Steps);
            bird.Shown = Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 4f));
            if (u >= 1f)
            {
                bird.Steps = -1f;
            }

            Fade(bird);
        }

        /// <summary>How soon it reaches the first of them; 0 for nobody.</summary>
        float TimeToBlow(HeronRepeat one, IReadOnlyList<BossTarget> targets)
        {
            foreach (BossTarget target in targets)
            {
                if (target.Alive && (new Vector2(target.Position.x, target.Position.z) - one.At).magnitude < _config.RepeatRadius + 0.3f)
                {
                    return one.Left;
                }
            }

            return 0f;
        }

        /// <summary>Where the one stands that has just struck at this place.</summary>
        public Vector3 StandsFor(Vector3 struck) => Nearest(struck) is Bird bird ? bird.Root.position : struck;

        /// <summary>Somebody there parried it: it flies to pieces.</summary>
        public void Break(Vector3 struck)
        {
            if (Nearest(struck) is Bird bird)
            {
                bird.Since = 0f;
                Shatter(bird);
            }
        }

        /// <summary>One of the players' echoes met it on its feet: it strikes nobody any more.</summary>
        void Struck(Bird bird)
        {
            if (bird.For == null || bird.Driven || bird.Since >= 0f)
            {
                return;
            }

            Shatter(bird);
            bird.Legs.IsThere = false;
            _broken(bird.For);
        }

        void Shatter(Bird bird)
        {
            bird.Driven = true;
            ShardBurst.Spawn(_debris, bird.Bill.position, Vector3.up, Light, Violet, 26, 8f, 0.2f);
            ShardBurst.Spawn(_debris, bird.Root.position + Vector3.up * 4f, Vector3.up, Light, Violet, 30, 7f, 0.24f);
        }

        Bird Nearest(Vector3 struck)
        {
            Bird best = null;
            float near = float.MaxValue;
            foreach (Bird bird in _birds)
            {
                if (bird.For != null && bird.For.Left <= 0f && !bird.Driven && bird.Since <= 0f)
                {
                    float far = (new Vector2(struck.x, struck.z) - bird.For.At).sqrMagnitude;
                    if (far < near)
                    {
                        near = far;
                        best = bird;
                    }
                }
            }

            return best;
        }

        void Fade(Bird bird)
        {
            bool there = bird.Shown > 0.01f;
            bird.Legs.IsThere = bird.For != null && !bird.Driven && bird.Since < 0f && bird.Shown > StruckFrom;
            _block.SetFloat(FadeId, bird.Shown);
            foreach (Renderer part in bird.Parts)
            {
                part.enabled = there;
                part.SetPropertyBlock(_block);
            }
        }

        public void Clear()
        {
            foreach (Bird bird in _birds)
            {
                bird.For = null;
                bird.Steps = bird.Since = -1f;
                bird.Shown = 0f;
                bird.Glint.Hide();
                Fade(bird);
            }
        }

        public void Destroy()
        {
            foreach (Bird bird in _birds)
            {
                bird.Poser.Destroy();
            }
        }
    }
}
