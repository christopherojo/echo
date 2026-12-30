using System;
using Echo.Audio;
using Echo.Combat;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A bell that a sword, or an echo's sword, can ring. Swings away from the blow and settles.</summary>
    public sealed class StrikeBell : MonoBehaviour, IHittable
    {
        [Tooltip("Turns about its local X at the axle.")]
        [SerializeField] Transform _bell;

        [Tooltip("First swing after a strike (degrees).")]
        [SerializeField] float _swing = 26f;

        [Tooltip("Swings per second.")]
        [SerializeField] float _rate = 1.5f;

        [Tooltip("How long until it hangs still (s).")]
        [SerializeField] float _settleTime = 2.2f;

        Quaternion _rest;
        float _sinceStrike = float.MaxValue;
        float _side = 1f;

        /// <summary>Raised once per swing that reaches it.</summary>
        public event Action<StrikeBell> Struck;

        public int Strikes { get; private set; }

        /// <summary>Index of the player whose blow, or whose echo's blow, rang it last.</summary>
        public int LastStriker { get; private set; } = -1;

        /// <summary>The last blow came from an echo, not from a player's own blade.</summary>
        public bool LastWasEcho { get; private set; }

        /// <summary>It swings by itself, as if somebody pulled its rope.</summary>
        public bool Tolling { get; set; }

        /// <summary>Selects the East (A4) pitch instead of West (D4) when struck.</summary>
        public bool IsEastBell { get; set; }

        /// <summary>So much higher or lower than that, where more than two hang together.</summary>
        public float Pitch { get; set; } = 1f;

        /// <summary>Not a foe: it earns no echo charge, and an echo keeps to its recorded path beside it.</summary>
        public bool IsFoe => false;

        void Awake()
        {
            _rest = _bell.localRotation;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            Strikes++;
            LastStriker = hit.AttackerIndex;
            LastWasEcho = hit.IsEcho;
            _sinceStrike = 0f;
            _side = Vector3.Dot(hit.Direction, transform.forward) >= 0f ? -1f : 1f;
            bool east = IsEastBell;
            SoundPlayer.PlayCue(lib => east ? lib.BellEast : lib.BellWest, volume: 0.95f, pitchJitter: 0f, cooldown: 0.04f, worldPos: transform.position, duckAmbience: true, pitch: Pitch);
            Struck?.Invoke(this);
            return false;
        }

        void Update()
        {
            if (Tolling)
            {
                _bell.localRotation = _rest * Quaternion.Euler(_swing * Mathf.Sin(Time.time * _rate * Mathf.PI * 2f), 0f, 0f);
                _sinceStrike = Mathf.Min(_sinceStrike, _settleTime * 0.5f); // settles once it stops
                return;
            }

            if (_sinceStrike >= _settleTime)
            {
                return;
            }

            _sinceStrike += Time.deltaTime;
            float left = Mathf.Clamp01(1f - _sinceStrike / _settleTime);
            float angle = _side * _swing * left * left * Mathf.Sin(_sinceStrike * _rate * Mathf.PI * 2f);
            _bell.localRotation = _rest * Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
