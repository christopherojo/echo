using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// One lever of a <see cref="Winch"/>: a sword, or an echo's sword, throws it over. The winch says when it comes up again, and
    /// whose turn it is: that one glows yellow (<see cref="StrikeGlow"/>).
    /// </summary>
    public sealed class WinchLever : MonoBehaviour, IHittable
    {
        [Tooltip("Turns about its local X at the axle.")]
        [SerializeField] Transform _arm;

        [Tooltip("How far it is thrown over (degrees).")]
        [SerializeField] float _swing = 100f;

        [Tooltip("How long that takes (s).")]
        [SerializeField, Min(0.01f)] float _time = 0.22f;

        [Tooltip("Optional: the end of its arm, where the light sits. Without it the arm's own middle.")]
        [SerializeField] Transform _knob;

        [Tooltip("Optional: what the sparks of its light are made of.")]
        [SerializeField] Material _sparks;

        [Tooltip("When it is struck, its light takes so long to run over to the next one (s).")]
        [SerializeField, Min(0.01f)] float _runTime = 0.26f;

        /// <summary>While it glows it gives a start this often (s), and so far (degrees).</summary>
        const float NodEvery = 1.5f, NodAngle = 9f;

        StrikeGlow _glow;
        Quaternion _up;
        float _thrown;
        float _nod;

        /// <summary>Raised once per swing that reaches it.</summary>
        public event Action<WinchLever> Struck;

        /// <summary>Thrown over, or on its way there.</summary>
        public bool IsDown { get; set; }

        /// <summary>It is this one's turn, and it can be struck: it glows yellow, and gives a start now and then as if somebody pulled at it.</summary>
        public bool Glows { get; set; }

        /// <summary>What it did is about to be undone: its light beats faster.</summary>
        public bool Hurries { get; set; }

        /// <summary>Its light is on its way to the next one.</summary>
        public bool PassesOn => _glow.IsRunning;

        /// <summary>Where its light sits.</summary>
        public Vector3 Knob => _knob != null ? _knob.position : _arm.position;

        /// <summary>Not a foe: it earns no echo charge, and an echo keeps to its recorded path beside it.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _up = _arm.localRotation;
            _glow = new StrikeGlow(transform, _arm.GetComponentsInChildren<Renderer>(true), _sparks);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            Struck?.Invoke(this);
            return false;
        }

        /// <summary>That blow counted: its light goes out with a burst, and runs over to the next one if there is one.</summary>
        public void PutOut(WinchLever next)
        {
            Glows = false;
            _glow.Burst(Knob, next != null ? next.Knob : (Vector3?)null);
        }

        /// <summary>Another one was struck, and it was this one's turn: it flares up and jerks.</summary>
        public void Flare()
        {
            _glow.Flare();
            _nod = 0f;
        }

        void Update()
        {
            _thrown = Mathf.MoveTowards(_thrown, IsDown ? 1f : 0f, Time.deltaTime / _time);
            _nod = Glows && _thrown <= 0f ? (_nod + Time.deltaTime) % NodEvery : 0f;
            float start = NodAngle * Mathf.Sin(_nod * 21f) * Mathf.Clamp01(1f - _nod * 2f);
            _arm.localRotation = _up * Quaternion.Euler(_swing * Mathf.SmoothStep(0f, 1f, _thrown) + start, 0f, 0f);
            _glow.Tick(Time.deltaTime, Glows, Knob, _runTime, Hurries);
        }
    }
}
