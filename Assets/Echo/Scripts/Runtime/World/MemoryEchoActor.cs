using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Echo.World
{
    /// <summary>
    /// A looping visual-only echo actor in tangled zones (such as Awakening Plaza's past townsfolk and creatures).
    /// Separate from <see cref="LoopingActor"/> so village villager counts remain distinct from ambient plaza memories.
    /// </summary>
    public sealed class MemoryEchoActor : MonoBehaviour
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _clip;
        [SerializeField, Range(0f, 1f)] float _phase;

        PlayableGraph _graph;
        AnimationClipPlayable _playable;

        public AnimationClip Clip => _clip;

        void OnEnable()
        {
            if (_animator == null || _clip == null)
            {
                return;
            }

            _animator.applyRootMotion = false;
            _graph = PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(_graph, name, _animator);
            _playable = AnimationClipPlayable.Create(_graph, _clip);
            _playable.SetApplyFootIK(false);
            _playable.SetTime(_phase * _clip.length);
            output.SetSourcePlayable(_playable);
            _graph.Play();
        }

        void Update()
        {
            if (_playable.IsValid() && _clip.length > 0f && _playable.GetTime() >= _clip.length)
            {
                _playable.SetTime(_playable.GetTime() % _clip.length);
            }
        }

        void OnDisable()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
