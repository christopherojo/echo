using System;
using Echo.Combat;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Drum Captain's lost company: snow in the shape of a watchman with a level lance. One blow breaks it.</summary>
    public sealed class DrumGhost : MonoBehaviour, IHittable
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip _march, _stand;
        [SerializeField] Collider _touchable;

        ClipPoser _poser;
        Action<HitInfo> _struck;

        void OnDestroy() => _poser?.Destroy();

        public bool IsShown => gameObject.activeSelf;

        public void Show(Action<HitInfo> struck)
        {
            _struck = struck;
            gameObject.SetActive(true);
            _poser ??= new ClipPoser(_animator, "Lost Company");
        }

        public void Hide() => gameObject.SetActive(false);

        public bool ReceiveHit(in HitInfo hit)
        {
            _struck?.Invoke(hit);
            return false;
        }

        /// <param name="up">How far it has stood up out of the snow (0 to 1).</param>
        /// <param name="stride">Which part of its step (0 to 1); below 0 it stands.</param>
        public void Pose(Vector3 at, Vector3 way, float up, float stride, float deltaTime)
        {
            float high = Mathf.SmoothStep(0f, 1f, up);
            transform.SetPositionAndRotation(at + Vector3.down * (2f * (1f - high)), Quaternion.LookRotation(way));
            _touchable.enabled = up > 0.6f;
            if (stride < 0f)
            {
                _poser.Pose(_stand, Mathf.Repeat(Time.time, _stand.length), 0.12f, deltaTime);
            }
            else
            {
                _poser.Pose(_march, stride * _march.length, 0.1f, deltaTime);
            }
        }
    }
}
