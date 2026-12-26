using UnityEngine;

namespace Echo.Player
{
    /// <summary>What the arms and the head are doing on top of whatever the legs do.</summary>
    public enum ArmGesture
    {
        None,

        /// <summary>An arm thrown up: they have called their echo.</summary>
        Call,
        Drink,

        /// <summary>Something heavy before the chest.</summary>
        Carry,

        /// <summary>The lantern, held out in the left hand.</summary>
        Lantern,
    }

    /// <summary>What a player is doing this moment, as far as the gestures care.</summary>
    public struct GestureInput
    {
        /// <summary>Striking, rolling, parrying, struck or down: the whole body is taken.</summary>
        public bool Busy;
        public bool Grounded;

        /// <summary>Over the ground (m/s).</summary>
        public float Speed;

        /// <summary>The echo is called and waits, or watches them.</summary>
        public bool EchoCalled;
        public bool Drinking;

        /// <summary><see cref="ArmGesture.Carry"/>, <see cref="ArmGesture.Lantern"/> or None.</summary>
        public ArmGesture Load;
    }

    /// <summary>
    /// Chooses the small movements that show what a player is about: calling the echo, drinking, carrying, landing, and a look
    /// round when nothing has happened for a while. Only looks: no rule waits for any of them, and every one gives way at once.
    /// </summary>
    public sealed class PlayerGestures
    {
        /// <summary>How long the arm is up for the echo (s).</summary>
        public const float CallTime = 0.42f;

        /// <summary>Standing still this long, they begin to look round (s).</summary>
        public const float RestsAfter = 5f;

        /// <summary>Off the ground for less than this (a kerb, a stair) nobody bends the knees (s).</summary>
        public const float RealFall = 0.24f;

        // How long a landing may still begin (s), and how fast the arms are taken over, given back, and given back in a hurry (per s).
        const float LandingLasts = 0.1f, TakeOver = 14f, GiveBack = 8f, Hurry = 25f;
        const float StandingSpeed = 0.15f;

        bool _wasCalled;
        float _call, _still, _air, _landing;

        /// <summary>The gesture showing. Kept while it fades out.</summary>
        public ArmGesture Arms { get; private set; }

        /// <summary>How much of it shows, 0 to 1.</summary>
        public float Weight { get; private set; }

        /// <summary>They have stood about long enough to look round.</summary>
        public bool Rests { get; private set; }

        /// <summary>They have just come down from a real jump or fall.</summary>
        public bool Lands { get; private set; }

        public void Tick(float deltaTime, in GestureInput now)
        {
            _call = now.EchoCalled && !_wasCalled ? CallTime : now.EchoCalled ? Mathf.Max(0f, _call - deltaTime) : 0f;
            _wasCalled = now.EchoCalled;

            ArmGesture wanted = now.Busy ? ArmGesture.None
                : now.Drinking ? ArmGesture.Drink
                : _call > 0f ? ArmGesture.Call
                : now.Load;
            if (wanted != ArmGesture.None)
            {
                Arms = wanted;
            }

            float rate = wanted != ArmGesture.None ? TakeOver : now.Busy ? Hurry : GiveBack;
            Weight = Mathf.MoveTowards(Weight, wanted != ArmGesture.None ? 1f : 0f, rate * deltaTime);
            if (Weight <= 0f && wanted == ArmGesture.None)
            {
                Arms = ArmGesture.None;
            }

            if (now.Grounded)
            {
                _landing = _air >= RealFall ? LandingLasts : _landing - deltaTime;
                _air = 0f;
            }
            else
            {
                _air += deltaTime;
                _landing = 0f;
            }

            Lands = _landing > 0f && !now.Busy;

            bool still = now.Grounded && !now.Busy && now.Speed < StandingSpeed && Weight <= 0f;
            _still = still ? _still + deltaTime : 0f;
            Rests = _still >= RestsAfter;
        }
    }
}
