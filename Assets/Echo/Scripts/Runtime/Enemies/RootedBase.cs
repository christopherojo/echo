using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Keeps the part of a rooted enemy that is in the ground as it was planted, while the rest of it turns to its target.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class RootedBase : MonoBehaviour
    {
        [Tooltip("The bone that carries its roots.")]
        [SerializeField] Transform _roots;

        Quaternion _planted;

        void Awake()
        {
            _planted = _roots.rotation;
        }

        /// <summary>After the animation has posed the bones this frame.</summary>
        void LateUpdate()
        {
            _roots.rotation = _planted;
        }
    }
}
