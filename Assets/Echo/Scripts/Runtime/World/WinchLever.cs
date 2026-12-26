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

        /// <summary>It nods this often (s), and so far (degrees).</summary>
        const float NodEvery = 1.5f, NodAngle = 9f;

        Quaternion _up;
        float _thrown;
        float _nod;

        /// <summary>Raised once per swing that reaches it.</summary>
        public event Action<WinchLever> Struck;

        /// <summary>Thrown over, or on its way there.</summary>
        public bool IsDown { get; set; }

        /// <summary>It is this one's turn: it gives a start now and then, as if somebody had already pulled at it.</summary>
        public bool Nods { get; set; }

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
            _nod = Nods && _thrown <= 0f ? (_nod + Time.deltaTime) % NodEvery : 0f;
            float start = NodAngle * Mathf.Sin(_nod * 21f) * Mathf.Clamp01(1f - _nod * 2f);
            _arm.localRotation = _up * Quaternion.Euler(_swing * Mathf.SmoothStep(0f, 1f, _thrown) + start, 0f, 0f);
        }
    }
}
