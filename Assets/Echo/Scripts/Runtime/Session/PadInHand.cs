using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Echo.Session
{
    /// <summary>What stands on the buttons of a pad.</summary>
    public enum PadMake
    {
        /// <summary>An Xbox pad, and every pad the game doesn't know.</summary>
        Usual,

        /// <summary>A DualShock or a DualSense: cross, circle, square and triangle, L1 to R3.</summary>
        PlayStation,
    }

    /// <summary>
    /// Whether to draw a pad's buttons for somebody, and of which make (<see cref="LastInput.InHand"/>). It is taken for a plain yes
    /// or no wherever that is enough. Made from a plain one, for a hint that is for everybody, it is of the make of the pad that was
    /// used last.
    /// </summary>
    public readonly struct PadInHand : IEquatable<PadInHand>
    {
        public PadInHand(bool isUsed, PadMake make)
        {
            IsUsed = isUsed;
            Make = isUsed ? make : PadMake.Usual;
        }

        public bool IsUsed { get; }

        public PadMake Make { get; }

        public static PadMake MakeOf(InputDevice device) => device is DualShockGamepad ? PadMake.PlayStation : PadMake.Usual;

        public static implicit operator bool(PadInHand pad) => pad.IsUsed;

        public static implicit operator PadInHand(bool isUsed) => new PadInHand(isUsed, LastInput.LastMake);

        public static bool operator ==(PadInHand a, PadInHand b) => a.Equals(b);

        public static bool operator !=(PadInHand a, PadInHand b) => !a.Equals(b);

        public bool Equals(PadInHand other) => IsUsed == other.IsUsed && Make == other.Make;

        public override bool Equals(object other) => other is PadInHand pad && Equals(pad);

        public override int GetHashCode() => IsUsed ? 1 + (int)Make : 0;

        public override string ToString() => IsUsed ? $"Pad, {Make}" : "Keys";
    }
}
