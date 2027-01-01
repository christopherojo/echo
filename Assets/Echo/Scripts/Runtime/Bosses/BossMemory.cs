using System.Collections.Generic;
using Echo.Combat;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// What the world remembers of a boss: copies of its own body made of violet light, for a boss that sends echoes of itself. Made when
    /// the fight is set up, from the body that is there, so no scene has to know them. The boss's brain says where each stands and what
    /// it does; this only shows it. No sword meets them, but an echo of a player does (N427): it breaks them, and a boss whose echo is
    /// broken must not strike with it any more (<see cref="IsBroken"/>) until it sends the next.
    /// </summary>
    public sealed class BossMemory
    {
        /// <summary>It comes and goes this fast at the most, whatever is asked of it (1/s).</summary>
        const float FadeSpeed = 7f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly Color Light = new Color(0.93f, 0.8f, 1f), Violet = new Color(0.7f, 0.36f, 1f);

        sealed class Body
        {
            public Transform Root;
            public Transform[] Parts;
            public Renderer[] Renderers;
            public ClipPoser Poser;
            public StarFlash Glint, Heavy;
            public float Shown, Wanted;
            public MemoryBody Struck;
            public bool Broken;
        }

        readonly List<Body> _copies = new List<Body>();
        readonly Transform[] _original;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        /// <param name="model">The boss's own body (with its Animator, if it has one), as it is before anything is added to it.</param>
        /// <param name="glint">What the parry star is made of; null: these echoes never show one.</param>
        public BossMemory(Transform parent, GameObject model, int count, Material glint = null)
        {
            _original = model.GetComponentsInChildren<Transform>(true);
            Vector2 size = SizeOf(model);
            Material light = Resources.Load<Material>("BossMemory");
            for (int i = 0; i < count; i++)
            {
                var root = new GameObject($"{model.name} Echo {i + 1}").transform;
                root.SetParent(parent, false);
                GameObject body = Object.Instantiate(model, root);
                body.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                body.transform.localScale = model.transform.lossyScale;
                body.SetActive(true);
                foreach (Collider part in body.GetComponentsInChildren<Collider>(true))
                {
                    part.enabled = false;
                    Object.Destroy(part);
                }

                foreach (MonoBehaviour own in body.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    own.enabled = false;
                    Object.Destroy(own);
                }

                var copy = new Body { Root = root, Parts = body.GetComponentsInChildren<Transform>(true), Renderers = body.GetComponentsInChildren<Renderer>(true) };
                foreach (Renderer part in copy.Renderers)
                {
                    var all = new Material[part.sharedMaterials.Length];
                    System.Array.Fill(all, light);
                    part.sharedMaterials = all;
                    part.shadowCastingMode = ShadowCastingMode.Off;
                    part.receiveShadows = false;
                    part.enabled = false;
                }

                var animator = body.GetComponentInChildren<Animator>(true);
                if (animator != null)
                {
                    copy.Poser = new ClipPoser(animator, root.name);
                }

                if (glint != null)
                {
                    copy.Glint = StarFlash.Create(parent, glint, StarHue.Gold);
                    copy.Heavy = StarFlash.Create(parent, glint, StarHue.Ember);
                }

                int index = i;
                copy.Struck = MemoryBody.On(root, size.x, size.y, () => Shatter(index));
                _copies.Add(copy);
            }
        }

        /// <summary>What the splinters of a broken one stick to; null: nothing.</summary>
        public BossStrain Strain { get; set; }

        /// <summary>One of the players' echoes has broken it, and the boss hasn't sent it away or sent the next one yet: it strikes nobody.</summary>
        public bool IsBroken(int index) => _copies[index].Broken;

        void Shatter(int index)
        {
            Break(index);
            _copies[index].Broken = true;
            Strain?.StrikeMemory();
        }

        /// <summary>How thick (radius) and how high a body is, a bit less than it looks.</summary>
        static Vector2 SizeOf(GameObject model)
        {
            Bounds bounds = default;
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                if (bounds.size == Vector3.zero)
                {
                    bounds = part.bounds;
                }
                else
                {
                    bounds.Encapsulate(part.bounds);
                }
            }

            return new Vector2(Mathf.Clamp((bounds.extents.x + bounds.extents.z) * 0.45f, 0.5f, 3f), Mathf.Clamp(bounds.size.y, 1.6f, 6f));
        }

        public int Count => _copies.Count;

        /// <summary>How many of them can be seen now, for tests.</summary>
        public int Shown
        {
            get
            {
                int count = 0;
                foreach (Body copy in _copies)
                {
                    count += copy.Shown > 0.4f ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>The same part of the body in that copy: where its horn, claw or bill is.</summary>
        public Transform Part(int index, Transform ofTheReal) => _copies[index].Parts[System.Array.IndexOf(_original, ofTheReal)];

        public Transform Root(int index) => _copies[index].Root;

        /// <summary>One of them stands there and does that.</summary>
        /// <param name="clip">Null: it keeps the pose it has.</param>
        /// <param name="shown">0 gone, 1 as clear as it gets.</param>
        public void Show(int index, Vector3 at, Quaternion facing, AnimationClip clip, float time, float shown, float fade = 0f, float deltaTime = 0f)
        {
            Body copy = _copies[index];
            copy.Root.SetPositionAndRotation(at, facing);
            copy.Poser?.Pose(clip, time, fade, deltaTime);
            copy.Wanted = copy.Broken ? 0f : Mathf.Clamp01(shown);
        }

        /// <summary>For a body that code poses and no clip: every part as it is on the real one now.</summary>
        public void Mirror(int index, float shown)
        {
            Body copy = _copies[index];
            for (int i = 1; i < copy.Parts.Length && i < _original.Length; i++)
            {
                if (_original[i] != null)
                {
                    copy.Parts[i].SetLocalPositionAndRotation(_original[i].localPosition, _original[i].localRotation);
                }
            }

            copy.Wanted = copy.Broken ? 0f : Mathf.Clamp01(shown);
        }

        /// <summary>The sign for a blow of one of them that can be parried, at the place that strikes (0 s: none).</summary>
        public void ShowParry(int index, Vector3 at, float timeToHit, float lead) => ParryCue.Show(_copies[index].Glint, at, IsBroken(index) ? 0f : timeToHit, lead);

        /// <summary>The sign for a blow of one of them that no blade holds (0 s: none).</summary>
        public void ShowHeavy(int index, Vector3 at, float timeToHit) => ParryCue.ShowHeavy(_copies[index].Heavy, at, IsBroken(index) ? 0f : timeToHit);

        /// <summary>It goes, slowly enough to be seen going. The next time it is a whole one again.</summary>
        public void Hide(int index)
        {
            Go(index);
            _copies[index].Broken = false;
        }

        void Go(int index)
        {
            _copies[index].Wanted = 0f;
            _copies[index].Glint?.Hide();
            _copies[index].Heavy?.Hide();
        }

        /// <summary>Somebody parried or struck it: it flies to pieces.</summary>
        public void Break(int index)
        {
            Body copy = _copies[index];
            if (copy.Shown > 0.05f)
            {
                ShardBurst.Spawn(ShardBurst.DefaultMaterial, copy.Root.position + Vector3.up * 1.4f, Vector3.up, Light, Violet, 34, 8f, 0.2f);
            }

            copy.Shown = 0f;
            Go(index);
        }

        /// <summary>Once a frame, after everything else: it comes and goes softly.</summary>
        public void Tick(float deltaTime)
        {
            foreach (Body copy in _copies)
            {
                copy.Shown = Mathf.MoveTowards(copy.Shown, copy.Wanted, FadeSpeed * deltaTime);
                copy.Struck.IsThere = copy.Shown > 0.4f;
                _block.SetFloat(FadeId, copy.Shown);
                foreach (Renderer part in copy.Renderers)
                {
                    part.enabled = copy.Shown > 0.01f;
                    part.SetPropertyBlock(_block);
                }
            }
        }

        /// <summary>All of them gone at once: a new try, or the end.</summary>
        public void Clear()
        {
            for (int i = 0; i < _copies.Count; i++)
            {
                Hide(i);
                _copies[i].Shown = 0f;
            }

            Tick(0f);
        }

        public void Destroy()
        {
            foreach (Body copy in _copies)
            {
                copy.Poser?.Destroy();
            }
        }
    }
}
