using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Echo.Tutorial
{
    /// <summary>
    /// The remembered guard and assassin, as a visual replay only: no PlayerController, colliders, hits, charges,
    /// cloth or camera weight. Both models sit at the same transform under one parent with the same axis correction;
    /// the clips carry their offset and facing. Each model has a bare Animator (no controller, no root motion) driven by
    /// a manual playable graph, so both are posed from one clock (the caller's time), never looped, in the Editor and in
    /// builds alike.
    /// </summary>
    public sealed class MemoryReplay : MonoBehaviour
    {
        [SerializeField] Transform _guard;
        [SerializeField] Transform _assassin;

        [Tooltip("Clips named <Take>Guard and <Take>Assassin.")]
        [SerializeField] AnimationClip[] _clips;

        [SerializeField] string _alphaProperty = "_Alpha";

        [Tooltip("Alpha of the guard and the assassin when fully shown.")]
        [SerializeField] float _guardAlpha = 0.75f;
        [SerializeField] float _assassinAlpha = 0.8f;

        sealed class Actor
        {
            public PlayableGraph Graph;
            public AnimationPlayableOutput Output;
            public AnimationClipPlayable Playable;
            public AnimationClip Clip;

            /// <summary>The wrapper that is lifted, and the bone that says where on the land the figure is.</summary>
            public Transform Stand;
            public Transform Hips;
        }

        static readonly RaycastHit[] Below = new RaycastHit[16];

        Dictionary<string, AnimationClip> _index;
        Actor _guardActor;
        Actor _assassinActor;
        Renderer[] _guardRenderers;
        Renderer[] _assassinRenderers;
        MaterialPropertyBlock _block;
        int _alphaId;
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        public Transform Guard => _guard;
        public Transform Assassin => _assassin;
        public float Fade { get; private set; }
        public string Take { get; private set; }

        /// <summary>Where a beat of the take being shown happens.</summary>
        public Vector3 PlaceOf(MemoryBeat beat) => transform.position + transform.rotation * beat.At;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _alphaId = Shader.PropertyToID(_alphaProperty);

            _guardActor = CreateActor(_guard, "Remembered Guard");
            _assassinActor = CreateActor(_assassin, "Remembered Assassin");
            _guardRenderers = _guard != null ? _guard.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _assassinRenderers = _assassin != null ? _assassin.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            SetFade(0f);
        }

        void OnDestroy()
        {
            foreach (Actor actor in new[] { _guardActor, _assassinActor })
            {
                if (actor != null && actor.Graph.IsValid())
                {
                    actor.Graph.Destroy();
                }
            }
        }

        static Actor CreateActor(Transform model, string name)
        {
            if (model == null)
            {
                return null;
            }

            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                animator = model.gameObject.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var actor = new Actor { Graph = PlayableGraph.Create(name), Stand = model.parent };
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "pelvis")
                {
                    actor.Hips = bone;
                }
            }

            actor.Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            actor.Output = AnimationPlayableOutput.Create(actor.Graph, name, animator);
            return actor;
        }

        /// <summary>
        /// The clips by name, built on first use: other components ask for lengths in their own Awake, which may run
        /// before this one's (an early lookup used to miss and fall back to 2 s, cutting every memory at frame 60).
        /// </summary>
        Dictionary<string, AnimationClip> ByName
        {
            get
            {
                if (_index == null)
                {
                    _index = new Dictionary<string, AnimationClip>();
                    foreach (AnimationClip clip in _clips)
                    {
                        if (clip != null)
                        {
                            _index[clip.name] = clip;
                        }
                    }
                }

                return _index;
            }
        }

        /// <summary>Length of a take (s), the longer of its two clips; 0 if missing.</summary>
        public float LengthOf(string take)
        {
            float guard = ByName.TryGetValue(take + "Guard", out AnimationClip a) ? a.length : 0f;
            float assassin = ByName.TryGetValue(take + "Assassin", out AnimationClip b) ? b.length : 0f;
            return Mathf.Max(guard, assassin);
        }

        public bool Has(string take) => ByName.ContainsKey(take + "Guard") && ByName.ContainsKey(take + "Assassin");

        /// <summary>
        /// Poses both actors at <paramref name="time"/> of a take, with the pair at one origin and facing. The takes were made on
        /// level ground: with <paramref name="followGround"/> each of them is lifted onto the land it runs over.
        /// </summary>
        public void Show(string take, Vector3 origin, float yaw, float time, bool followGround = false)
        {
            Take = take;
            transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, yaw, 0f));
            Pose(_guardActor, take + "Guard", time);
            Pose(_assassinActor, take + "Assassin", time);
            Lift(_guardActor, followGround);
            Lift(_assassinActor, followGround);
        }

        void Pose(Actor actor, string clipName, float time)
        {
            if (actor == null || !ByName.TryGetValue(clipName, out AnimationClip clip))
            {
                return;
            }

            if (actor.Clip != clip)
            {
                if (actor.Playable.IsValid())
                {
                    actor.Playable.Destroy();
                }

                actor.Clip = clip;
                actor.Playable = AnimationClipPlayable.Create(actor.Graph, clip);
                actor.Playable.SetApplyFootIK(false);
                actor.Playable.SetApplyPlayableIK(false);
                actor.Output.SetSourcePlayable(actor.Playable);
            }

            actor.Playable.SetTime(Mathf.Clamp(time, 0f, clip.length));
            actor.Graph.Evaluate(0f);
        }

        /// <summary>The land is a mesh; whatever stands on it (the hurdle they leap) is a box, and those don't count.</summary>
        void Lift(Actor actor, bool followGround)
        {
            if (actor == null || actor.Stand == null || actor.Stand == transform)
            {
                return;
            }

            float height = transform.position.y;
            if (followGround && actor.Hips != null)
            {
                Vector3 from = new Vector3(actor.Hips.position.x, transform.position.y + 3f, actor.Hips.position.z);
                int count = Physics.RaycastNonAlloc(from, Vector3.down, Below, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float highest = float.MinValue;
                for (int i = 0; i < count; i++)
                {
                    if (Below[i].collider is MeshCollider && Below[i].normal.y > 0.5f)
                    {
                        highest = Mathf.Max(highest, Below[i].point.y);
                    }
                }

                height = highest > float.MinValue ? highest : height;
            }

            Vector3 at = actor.Stand.position;
            actor.Stand.position = new Vector3(at.x, height, at.z);
        }

        public void FadeTowards(float target, float speed, float deltaTime)
        {
            SetFade(Mathf.MoveTowards(Fade, target, speed * deltaTime));
        }

        public void SetFade(float fade)
        {
            Fade = Mathf.Clamp01(fade);
            // The assassin is a broken silhouette: it flickers a little.
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0.3f);
            Apply(_guardRenderers, _guardAlpha * Fade);
            Apply(_assassinRenderers, _assassinAlpha * Fade * flicker);
        }

        void Apply(Renderer[] renderers, float alpha)
        {
            bool visible = alpha > 0.001f;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                renderer.enabled = visible;
                renderer.GetPropertyBlock(_block);
                // A figure of light with a line round it (Echo/Remembered) fades as a whole, and is as solid as its material says.
                bool whole = renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(FadeId);
                _block.SetFloat(whole ? FadeId : _alphaId, whole ? Fade : alpha);
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
