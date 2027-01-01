namespace Echo.Mile
{
    public enum LessonPhase
    {
        /// <summary>Nobody has come to its spring: the move isn't there yet.</summary>
        Closed,

        /// <summary>The move is theirs; the way is still barred.</summary>
        Taught,

        /// <summary>The way is open and stays so.</summary>
        Solved,
    }

    /// <summary>How far one lesson of the couriers' road is. It only ever goes forward.</summary>
    public sealed class LessonState
    {
        public LessonPhase Phase { get; private set; }

        /// <summary>Since the last step forward (s).</summary>
        public float Since { get; private set; } = 3600f;

        public void Tick(float deltaTime) => Since += deltaTime;

        /// <summary>Somebody is at the spring. True if that opens the move now.</summary>
        public bool Teach() => Go(LessonPhase.Taught);

        /// <summary>True if the way opens now.</summary>
        public bool Solve() => Go(LessonPhase.Solved);

        /// <summary>Is at once as far as a save says.</summary>
        public void PutAt(int phase)
        {
            Phase = phase >= (int)LessonPhase.Solved ? LessonPhase.Solved : phase == (int)LessonPhase.Taught ? LessonPhase.Taught : LessonPhase.Closed;
            Since = 3600f;
        }

        bool Go(LessonPhase to)
        {
            if (Phase >= to)
            {
                return false;
            }

            Phase = to;
            Since = 0f;
            return true;
        }
    }
}
