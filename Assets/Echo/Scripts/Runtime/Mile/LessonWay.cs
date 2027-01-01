using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// What a lesson of the couriers' road bars the way with, and what opens it. Those of the same kind that stand on the course open nothing:
    /// they only cost time.
    /// </summary>
    public abstract class LessonWay : MonoBehaviour
    {
        [Tooltip("It belongs to the course and bars nothing.")]
        [SerializeField] bool _onCourse;

        public bool IsOnCourse => _onCourse;

        /// <summary>Nobody has to do anything here any more.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Where it stands in the way.</summary>
        public abstract Vector3 Place { get; }

        /// <summary>Opens now, for all to see.</summary>
        public void Open()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                OnOpened(atOnce: false);
            }
        }

        /// <summary>Is open at once, without a scene: it was opened before the last checkpoint.</summary>
        public void OpenAtOnce()
        {
            IsOpen = true;
            OnOpened(atOnce: true);
        }

        protected abstract void OnOpened(bool atOnce);
    }
}
