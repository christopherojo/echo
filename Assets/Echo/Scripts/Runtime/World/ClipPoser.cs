using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Echo.World
{
    /// <summary>
    /// Poses a bare Animator at an exact time of any clip, from code: a manual Playables graph, set and evaluated on
    /// request. No controller, no root motion. Reliable in builds (AnimationClip.SampleAnimation isn't). It can fade from
    /// the pose it left.
    /// </summary>
    public sealed class ClipPoser
    {
        PlayableGraph _graph;
        AnimationPlayableOutput _output;
        AnimationMixerPlayable _mixer;
        AnimationClipPlayable _playable;
        AnimationClipPlayable _left;
        AnimationClip _clip;
        float _fade;
        float _fadeLeft;

        public ClipPoser(Animator animator, string name)
        {
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _graph = PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _output = AnimationPlayableOutput.Create(_graph, name, animator);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            _output.SetSourcePlayable(_mixer);
        }

        public AnimationClip Clip => _clip;

        /// <param name="fade">When this changes the clip: blend from the last pose over this long (s).</param>
        /// <param name="deltaTime">Advances a running fade.</param>
        public void Pose(AnimationClip clip, float time, float fade = 0f, float deltaTime = 0f)
        {
            if (clip == null || !_graph.IsValid())
            {
                return;
            }

            if (clip != _clip)
            {
                if (_left.IsValid())
                {
                    _graph.Disconnect(_mixer, 1);
                    _left.Destroy();
                }

                if (_playable.IsValid())
                {
                    _graph.Disconnect(_mixer, 0);
                    if (fade > 0f)
                    {
                        _left = _playable;
                        _graph.Connect(_left, 0, _mixer, 1);
                    }
                    else
                    {
                        _playable.Destroy();
                    }
                }

                _fade = _fadeLeft = _left.IsValid() ? fade : 0f;
                _playable = AnimationClipPlayable.Create(_graph, clip);
                _playable.SetApplyFootIK(false);
                _graph.Connect(_playable, 0, _mixer, 0);
                _clip = clip;
            }

            _fadeLeft = Mathf.Max(0f, _fadeLeft - deltaTime);
            float old = _fade > 0f ? Mathf.SmoothStep(0f, 1f, _fadeLeft / _fade) : 0f;
            _mixer.SetInputWeight(0, 1f - old);
            _mixer.SetInputWeight(1, old);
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
