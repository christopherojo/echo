using Echo.Capital;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// A courier of old times as the road remembers them: a violet figure that runs, leaps, rolls and strikes along its
    /// <see cref="CourierPath"/>, and its own echo that comes up behind it where a jump needs a push. It touches nobody.
    /// </summary>
    public sealed class Courier : MonoBehaviour
    {
        /// <summary>What the running clip was made for (m/s), and how far from it it may be played.</summary>
        const float RunClipSpeed = 7f, Slowest = 0.7f, Fastest = 1.5f;

        /// <summary>The echo shows in this part of a pushed jump, behind and a little below.</summary>
        const float PushFrom = 0.3f, PushTo = 0.72f, Behind = 1.1f, Below = 0.35f;
        const float TurnsIn = 12f;

        [SerializeField] NightFigure _figure;
        [SerializeField] NightFigure _echo;
        [SerializeField] AnimationClip _run;
        [SerializeField] AnimationClip _air;
        [SerializeField] AnimationClip _roll;
        [SerializeField] AnimationClip _strike;
        [SerializeField] AnimationClip _stand;

        bool _isOut;

        public Vector3 At => _figure.transform.position;
        public bool IsOut => _isOut;

        /// <summary>Is there now.</summary>
        /// <param name="pace">How many times as fast as the path's own times.</param>
        /// <param name="fade">0 to 1.</param>
        public void Show(in CourierPose pose, float pace, float fade, float deltaTime)
        {
            Quaternion way = Quaternion.LookRotation(pose.Way);
            Transform body = _figure.transform;
            body.SetPositionAndRotation(pose.At, _isOut ? Quaternion.Slerp(body.rotation, way, 1f - Mathf.Exp(-TurnsIn * deltaTime)) : way);
            _isOut = true;
            _figure.Show(fade);
            switch (pose.Move)
            {
                case CourierMove.Jump:
                case CourierMove.Pushed:
                    _figure.Loop(_air, deltaTime);
                    break;
                case CourierMove.Roll:
                    _figure.At(_roll, pose.Share, deltaTime);
                    break;
                case CourierMove.Strike:
                    _figure.At(_strike, pose.Share, deltaTime);
                    break;
                case CourierMove.Stand:
                    _figure.Loop(_stand, deltaTime);
                    break;
                default:
                    _figure.Loop(_run, deltaTime, Mathf.Clamp(pose.Speed * pace / RunClipSpeed, Slowest, Fastest));
                    break;
            }

            bool pushes = pose.Move == CourierMove.Pushed && pose.Share >= PushFrom && pose.Share <= PushTo;
            float push = pushes ? Mathf.InverseLerp(PushFrom, PushTo, pose.Share) : 0f;
            _echo.Show(pushes ? fade * 0.75f * Mathf.Sin(push * Mathf.PI) : 0f);
            if (pushes)
            {
                _echo.transform.SetPositionAndRotation(pose.At - pose.Way * Behind + Vector3.down * Below, way);
                _echo.At(_strike, 0.35f + 0.5f * push, deltaTime);
            }
        }

        public void Hide()
        {
            _isOut = false;
            _figure.Show(0f);
            _echo.Show(0f);
        }
    }
}
