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
        }

        Dictionary<string, AnimationClip> _index;
        Actor _guardActor;
        Actor _assassinActor;
        Renderer[] _guardRenderers;
        Renderer[] _assassinRenderers;
        MaterialPropertyBlock _block;
        int _alphaId;

        public Transform Guard => _guard;
        public Transform Assassin => _assassin;
        public float Fade { get; private set; }
        public string Take { get; private set; }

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
            var actor = new Actor { Graph = PlayableGraph.Create(name) };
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

        /// <summary>Poses both actors at <paramref name="time"/> of a take, with the pair at one origin and facing.</summary>
        public void Show(string take, Vector3 origin, float yaw, float time)
        {
            Take = take;
            transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, yaw, 0f));
            Pose(_guardActor, take + "Guard", time);
            Pose(_assassinActor, take + "Assassin", time);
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
                _block.SetFloat(_alphaId, alpha);
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
