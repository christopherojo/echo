using UnityEngine;

namespace Echo.Bosses
{
    public enum PinState
    {
        /// <summary>In its hand or on its belt.</summary>
        Held,
        Flying,

        /// <summary>In the ground, and can be hammered deeper.</summary>
        Stuck,

        /// <summary>So deep that it can't be pulled.</summary>
        Nailed,

        /// <summary>On its way home over the ground.</summary>
        Dragged,

        /// <summary>In somebody else's hand, who holds the other end of the line.</summary>
        Caught,
    }

    /// <summary>One of the Cablewright's bridge pins, the other end of its line. Engine-free for tests.</summary>
    public sealed class WrightPin
    {
        public PinState State { get; private set; } = PinState.Held;
        public Vector2 Position { get; private set; }

        /// <summary>The way it was thrown.</summary>
        public Vector2 Way { get; private set; } = Vector2.up;

        /// <summary>Notches it has gone in, of <see cref="Needed"/>.</summary>
        public int Notches { get; private set; }
        public int Needed { get; private set; } = 1;

        /// <summary>0: just stuck. 1: nailed fast.</summary>
        public float Depth => Mathf.Clamp01((float)Notches / Needed);

        /// <summary>There is a line between it and the thrower.</summary>
        public bool IsOut => State != PinState.Held;

        /// <summary>It holds in the ground.</summary>
        public bool Holds => State == PinState.Stuck || State == PinState.Nailed;

        /// <summary>How far it still flies (m).</summary>
        public float Left { get; private set; }

        public void TakeUp(Vector2 at)
        {
            State = PinState.Held;
            Position = at;
            Notches = 0;
        }

        public void Throw(Vector2 from, Vector2 way, float distance, int needed)
        {
            State = PinState.Flying;
            Position = from;
            Way = way;
            Left = distance;
            Notches = 0;
            Needed = Mathf.Max(1, needed);
        }

        /// <returns>True as it sticks.</returns>
        public bool Fly(float step)
        {
            step = Mathf.Min(step, Left);
            Position += Way * step;
            Left -= step;
            if (Left > 0.0001f)
            {
                return false;
            }

            State = PinState.Stuck;
            return true;
        }

        /// <returns>True with the blow that nails it fast.</returns>
        public bool Hammer(int notches)
        {
            if (State != PinState.Stuck)
            {
                return false;
            }

            Notches = Mathf.Min(Needed, Notches + Mathf.Max(0, notches));
            if (Notches < Needed)
            {
                return false;
            }

            State = PinState.Nailed;
            return true;
        }

        /// <summary>Something wrenches at it: it comes up again, even if it was nailed fast.</summary>
        public void Loosen(int notches)
        {
            if (Holds)
            {
                Notches = Mathf.Max(0, Notches - Mathf.Max(0, notches));
                State = Notches < Needed ? PinState.Stuck : PinState.Nailed;
            }
        }

        public void Tear() => State = PinState.Dragged;

        /// <summary>Somebody at the other end has it.</summary>
        public void Catch() => State = PinState.Caught;

        /// <summary>Whoever has caught it goes there with it.</summary>
        public void Carry(Vector2 at) => Position = at;

        /// <returns>True once it is home.</returns>
        public bool Drag(Vector2 home, float step)
        {
            Position = Vector2.MoveTowards(Position, home, step);
            return (Position - home).sqrMagnitude < 0.01f;
        }
    }
}
