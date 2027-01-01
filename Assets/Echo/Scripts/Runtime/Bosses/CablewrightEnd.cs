using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>Where one of the cables that hold the Cablewright up is fixed in the ground. Struck often enough it comes loose for a moment, then it grips again.</summary>
    public sealed class CablewrightEnd
    {
        public CablewrightEnd(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }

        /// <summary>Notches it has been struck loose since it last had a grip.</summary>
        public int Struck { get; private set; }

        /// <summary>How long it still stays loose (s).</summary>
        public float Left { get; private set; }
        public bool IsLoose => Left > 0f;

        /// <summary>Whoever strikes on keeps it loose.</summary>
        /// <param name="needed">So many notches it takes now.</param>
        /// <param name="loose">Then it stays loose for this long (s).</param>
        /// <returns>True with the blow that brings it loose.</returns>
        public bool Strike(int notches, int needed, float loose)
        {
            bool was = IsLoose;
            Struck += Mathf.Max(0, notches);
            if (Struck < needed && !was)
            {
                return false;
            }

            Left = Mathf.Max(Left, loose);
            return !was;
        }

        /// <returns>True as it grips again.</returns>
        public bool Tick(float deltaTime)
        {
            if (!IsLoose)
            {
                return false;
            }

            Left -= deltaTime;
            if (IsLoose)
            {
                return false;
            }

            Left = 0f;
            Struck = 0;
            return true;
        }
    }
}
