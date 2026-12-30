using Echo.Level;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// One of the three lessons in the garden, for a party that can't get past it (<see cref="IRiddle"/>). The
    /// <see cref="TutorialDirector"/> makes them, one for each closed way.
    /// </summary>
    public sealed class LessonRiddle : MonoBehaviour, IRiddle
    {
        TutorialDirector _director;

        public Lesson Lesson { get; private set; }

        public void Is(TutorialDirector director, Lesson lesson)
        {
            _director = director;
            Lesson = lesson;
        }

        public bool IsSolved => _director.Progress.IsSeamOpen(Lesson);

        /// <summary>Where the mist hangs across the way.</summary>
        public Vector3 Place => _director.SeamPosition(Lesson);

        public void Solve()
        {
            if (!IsSolved)
            {
                _director.Pass(Lesson);
            }
        }
    }
}
