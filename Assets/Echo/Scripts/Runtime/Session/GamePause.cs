using UnityEngine;

namespace Echo.Session
{
    /// <summary>
    /// Whether the whole game is paused. Game-wide, not per player: either player can pause, and it stops everyone.
    /// </summary>
    public static class GamePause
    {
        static int _resumedFrame = -1;

        public static bool IsPaused { get; private set; }

        /// <summary>True while paused and on the frame play resumes, so the press that resumed is not also an attack.</summary>
        public static bool BlocksGameplayInput => IsPaused || Time.frameCount == _resumedFrame;

        public static void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
        }

        public static void Resume()
        {
            if (IsPaused)
            {
                _resumedFrame = Time.frameCount;
            }

            IsPaused = false;
            Time.timeScale = 1f;
        }

        /// <summary>
        /// The stage they are leaving stands still behind the pages between two stages, however long those are read. Not a
        /// pause: nothing says so, and nobody can end it.
        /// </summary>
        public static void HoldStage(bool held)
        {
            Time.timeScale = held || IsPaused ? 0f : 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            IsPaused = false;
            _resumedFrame = -1;
            Time.timeScale = 1f;
        }
    }
}
