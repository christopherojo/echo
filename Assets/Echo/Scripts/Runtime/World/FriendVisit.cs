namespace Echo.World
{
    public enum VisitPhase
    {
        Waits,
        Rises,
        Greets,
        Helps,
        Stays,
    }

    /// <summary>
    /// How one meeting with the friend goes: he waits until somebody is near and no fight is, gets ready, greets, helps, and stays. Each
    /// of it once in a stage, whoever comes back later and however often somebody falls.
    /// </summary>
    public sealed class FriendVisit
    {
        readonly bool _helpsFirst;

        /// <param name="helpsFirst">Where the help is what lets them by: he greets when it is done.</param>
        public FriendVisit(bool helpsFirst = false) => _helpsFirst = helpsFirst;

        public VisitPhase Phase { get; private set; }

        /// <summary>How long he is in this phase (s).</summary>
        public float Time { get; private set; }

        /// <summary>He has given his help; it is not given again.</summary>
        public bool HasHelped { get; private set; }

        /// <param name="nearest">How far the nearest living player is (m).</param>
        /// <param name="near">From here on he greets.</param>
        /// <param name="veryNear">So near he does it even beside a fight.</param>
        /// <param name="isDone">What he does in this phase has come to its end.</param>
        /// <returns>True in the tick in which a new phase begins.</returns>
        public bool Tick(float dt, float nearest, float near, float veryNear, bool isFight, bool isDone)
        {
            Time += dt;
            switch (Phase)
            {
                case VisitPhase.Waits:
                    return (nearest <= veryNear || nearest <= near && !isFight) && Enter(VisitPhase.Rises);
                case VisitPhase.Rises:
                    return isDone && Enter(_helpsFirst ? VisitPhase.Helps : VisitPhase.Greets);
                case VisitPhase.Greets:
                    return isDone && Enter(_helpsFirst ? VisitPhase.Stays : VisitPhase.Helps);
                case VisitPhase.Helps:
                    return isDone && Enter(_helpsFirst ? VisitPhase.Greets : VisitPhase.Stays);
                default:
                    return false;
            }
        }

        /// <summary>All of it was long ago.</summary>
        public void Finish()
        {
            HasHelped = true;
            Phase = VisitPhase.Stays;
            Time = 0f;
        }

        bool Enter(VisitPhase next)
        {
            HasHelped |= Phase == VisitPhase.Helps;
            Phase = next;
            Time = 0f;
            return true;
        }
    }
}
