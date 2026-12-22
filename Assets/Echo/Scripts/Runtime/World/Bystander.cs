using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Someone of Saltcoast going about the day: a loop at work until the party comes by, one reaction, then a loop watching
    /// them. Never speaks or takes control away, and looks up once per scene.
    /// </summary>
    public sealed class Bystander : MonoBehaviour
    {
        /// <summary>Seconds the reaction takes to grow out of wherever the working loop was.</summary>
        const float BlendTime = 0.2f;

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _work;

        [Tooltip("Played once when the party comes by. None: never looks up.")]
        [SerializeField] AnimationClip _react;

        [SerializeField] AnimationClip _after;

        [Tooltip("Notices when a living player crosses this Z.")]
        [SerializeField] float _triggerZ;

        ClipPoser _poser;
        Transform[] _bones;
        Vector3[] _positions;
        Quaternion[] _rotations;
        float _time;

        public bool Noticed { get; private set; }
        public int Reactions { get; private set; }

        void Start()
        {
            _poser = new ClipPoser(_animator, name);
            Pose();
        }

        void OnDestroy()
        {
            _poser?.Destroy();
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            if (!Noticed && _react != null)
            {
                PlayerController first = SentryCue.Foremost(_joinManager);
                if (first != null && first.transform.position.z >= _triggerZ)
                {
                    Notice();
                }
            }

            Pose();
        }

        void Notice()
        {
            Noticed = true;
            Reactions++;
            _time = 0f;
            _bones = _animator.GetComponentsInChildren<Transform>();
            _positions = new Vector3[_bones.Length];
            _rotations = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
            {
                _positions[i] = _bones[i].localPosition;
                _rotations[i] = _bones[i].localRotation;
            }
        }

        void Pose()
        {
            if (!Noticed)
            {
                _poser.Pose(_work, Mathf.Repeat(_time, _work.length));
                return;
            }

            if (_time >= _react.length)
            {
                _poser.Pose(_after, Mathf.Repeat(_time - _react.length, _after.length));
                return;
            }

            _poser.Pose(_react, _time);
            if (_time < BlendTime)
            {
                float share = _time / BlendTime;
                for (int i = 0; i < _bones.Length; i++)
                {
                    _bones[i].localPosition = Vector3.Lerp(_positions[i], _bones[i].localPosition, share);
                    _bones[i].localRotation = Quaternion.Slerp(_rotations[i], _bones[i].localRotation, share);
                }
            }
        }
    }
}
