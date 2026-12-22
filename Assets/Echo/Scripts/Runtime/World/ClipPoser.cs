using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Echo.World
{
    /// <summary>
    /// Poses a bare Animator at an exact time of any clip, from code: a manual Playables graph, set and evaluated on
    /// request. No controller, no root motion. Reliable in builds (AnimationClip.SampleAnimation isn't).
    /// </summary>
    public sealed class ClipPoser
    {
        PlayableGraph _graph;
        AnimationPlayableOutput _output;
        AnimationClipPlayable _playable;
        AnimationClip _clip;

        public ClipPoser(Animator animator, string name)
        {
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _graph = PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _output = AnimationPlayableOutput.Create(_graph, name, animator);
        }

        public AnimationClip Clip => _clip;

        public void Pose(AnimationClip clip, float time)
        {
            if (clip == null || !_graph.IsValid())
            {
                return;
            }

            if (clip != _clip)
            {
                if (_playable.IsValid())
                {
                    _playable.Destroy();
                }

                _playable = AnimationClipPlayable.Create(_graph, clip);
                _playable.SetApplyFootIK(false);
                _output.SetSourcePlayable(_playable);
                _clip = clip;
            }

            _playable.SetTime(Mathf.Clamp(time, 0f, clip.length));
            _graph.Evaluate(0f);
        }

        public void Destroy()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
