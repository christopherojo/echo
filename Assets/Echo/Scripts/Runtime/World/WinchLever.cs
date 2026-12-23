using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>One lever of a <see cref="Winch"/>: a sword, or an echo's sword, throws it over. The winch says when it comes up again.</summary>
    public sealed class WinchLever : MonoBehaviour, IHittable
    {
        [Tooltip("Turns about its local X at the axle.")]
        [SerializeField] Transform _arm;

        [Tooltip("How far it is thrown over (degrees).")]
        [SerializeField] float _swing = 100f;

        [Tooltip("How long that takes (s).")]
        [SerializeField, Min(0.01f)] float _time = 0.22f;

        Quaternion _up;
        float _thrown;

        /// <summary>Raised once per swing that reaches it.</summary>
        public event Action<WinchLever> Struck;

        /// <summary>Thrown over, or on its way there.</summary>
        public bool IsDown { get; set; }

        /// <summary>Not a foe: it earns no echo charge, and an echo keeps to its recorded path beside it.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _up = _arm.localRotation;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            Struck?.Invoke(this);
            return false;
        }

        void Update()
        {
            _thrown = Mathf.MoveTowards(_thrown, IsDown ? 1f : 0f, Time.deltaTime / _time);
            _arm.localRotation = _up * Quaternion.Euler(_swing * Mathf.SmoothStep(0f, 1f, _thrown), 0f, 0f);
        }
    }
}
