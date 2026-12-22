using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Echo.World
{
    /// <summary>
    /// A villager repeating one chore: a bare Animator (no controller, no root motion) playing one clip on loop through a
    /// playable graph. Visual only: no colliders, attacks or camera weight.
    /// </summary>
    public sealed class LoopingActor : MonoBehaviour
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _clip;

        [Tooltip("Start partway through, so neighbours are not in step (0-1).")]
        [SerializeField, Range(0f, 1f)] float _phase;

        PlayableGraph _graph;
        AnimationClipPlayable _playable;

        public AnimationClip Clip => _clip;
        public Animator Animator => _animator;

        public double Time => _playable.IsValid() ? _playable.GetTime() : 0d;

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
            // Loop by wrapping the clip's own time (the clip is imported looping, but wrap explicitly for any import).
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
