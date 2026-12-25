using System.Collections.Generic;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A guard's body with a sword that takes any pose: the double itself, its pale picture and its echoes.</summary>
    public sealed class DoubleFigure : MonoBehaviour
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];

        [Tooltip("What holds the sword, and its two ends in that space.")]
        [SerializeField] Transform _sword;
        [SerializeField] Vector3 _grip;
        [SerializeField] Vector3 _tip;
        [SerializeField] DoubleTrail _trail;

        // The ground speeds its gaits were drawn for (m/s), as in the players' own animator.
        const float WalkClip = 1.5f, JogClip = 4.5f, SprintClip = 7f;

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        ClipPoser _poser;
        float _stride;

        public GameObject Model => _animator.gameObject;
        public Vector3 Grip => _sword.TransformPoint(_grip);
        public Vector3 Tip => _sword.TransformPoint(_tip);
        public DoubleTrail Trail => _trail;

        void Ready()
        {
            if (_poser != null)
            {
                return;
            }

            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            _poser = new ClipPoser(_animator, name);
        }

        void OnDestroy() => _poser?.Destroy();

        public AnimationClip Clip(string clip)
        {
            Ready();
            return _byName.TryGetValue(clip, out AnimationClip found) ? found : null;
        }

        public void Stand(Vector3 at, float heading) => transform.SetPositionAndRotation(at, Quaternion.Euler(0f, heading, 0f));

        /// <summary>Tips its whole body over, towards a way in the world (degrees).</summary>
        public void Lean(Vector2 way, float degrees)
        {
            if (degrees > 0f && way.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.AngleAxis(degrees, new Vector3(way.y, 0f, -way.x)) * transform.rotation;
            }
        }

        public void Pose(in DoublePose pose, float dt, bool fades = true)
        {
            Ready();
            _poser.Pose(Clip(pose.Clip), pose.Time, fades ? pose.Fade : 0f, dt);
        }

        /// <summary>On its feet at some pace, with your walk.</summary>
        public void Go(float speed, float dt)
        {
            (string clip, float drawn) = speed > 5.6f ? ("Sprint_Loop", SprintClip) : speed > 2.9f ? ("Jog_Fwd_Loop", JogClip) : speed > 0.35f ? ("Walk_Loop", WalkClip) : ("Guard_Idle", 1f);
            float length = Clip(clip).length;
            _stride = (_stride + dt * (speed > 0.35f ? speed / drawn : 1f) / length) % 1f;
            Pose(new DoublePose(clip, _stride * length, 0.12f), dt);
        }
    }
}
