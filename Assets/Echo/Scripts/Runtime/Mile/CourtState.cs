using System;

namespace Echo.Mile
{
    public enum CourtStep
    {
        None,
        CallFirst,
        CallSecond,
        Opens,
    }

    /// <summary>The two fights in the court of the post house: the second comes a breath after the first, and then the way on opens.</summary>
    public sealed class CourtState
    {
        enum Phase
        {
            Waiting,
            First,
            Breath,
            Second,
            Open,
        }

        readonly float _breath;
        Phase _phase;
        float _time;

        /// <param name="breath">Between the two (s).</param>
        public CourtState(float breath)
        {
            _breath = Math.Max(0f, breath);
        }

        public bool IsOpen => _phase == Phase.Open;
        public bool IsFighting => _phase != Phase.Waiting && _phase != Phase.Open;

        /// <param name="somebodyIn">Somebody living is well inside the court.</param>
        /// <param name="beaten">Nobody stands of those who were called last.</param>
        /// <param name="lights">How many of the lights that only an echo puts out still burn.</param>
        public CourtStep Tick(float deltaTime, bool somebodyIn, bool beaten, int lights)
        {
            _time += deltaTime;
            switch (_phase)
            {
                case Phase.Waiting when somebodyIn:
                    return Go(Phase.First, CourtStep.CallFirst);
                case Phase.First when beaten:
                    return Go(Phase.Breath, CourtStep.None);
                case Phase.Breath when _time >= _breath:
                    return Go(Phase.Second, CourtStep.CallSecond);
                case Phase.Second when beaten && lights == 0:
                    return Go(Phase.Open, CourtStep.Opens);
                default:
                    return CourtStep.None;
            }
        }

        /// <summary>A new try: the court waits for them again, if it wasn't won.</summary>
        public void GoBack()
        {
            if (!IsOpen)
            {
                Go(Phase.Waiting, CourtStep.None);
            }
        }

        public void Open() => Go(Phase.Open, CourtStep.None);

        CourtStep Go(Phase phase, CourtStep step)
        {
            _phase = phase;
            _time = 0f;
            return step;
        }
    }
}
