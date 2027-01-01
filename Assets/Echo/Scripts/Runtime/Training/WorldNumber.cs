using UnityEngine;

namespace Echo.Training
{
    /// <summary>A number that stands at a place in the world and always looks at the camera: a best time, a longest streak.</summary>
    public sealed class WorldNumber : MonoBehaviour
    {
        /// <summary>Points of its canvas to a metre.</summary>
        const float Points = 100f;

        [Tooltip("How high the numerals are (m).")]
        [SerializeField] float _height = 0.7f;

        TimeNumerals _numerals;

        void Make()
        {
            if (_numerals != null)
            {
                return;
            }

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            transform.localScale = Vector3.one / Points;
            _numerals = new TimeNumerals(transform, "Number", _height * Points);
        }

        public void ShowTime(float seconds, Color color)
        {
            Make();
            _numerals.ShowTime(seconds, color);
        }

        public void ShowNumber(int number, Color color)
        {
            Make();
            _numerals.ShowNumber(number, color);
        }

        public void Hide() => _numerals?.Hide();

        void LateUpdate()
        {
            Camera view = Camera.main;
            if (_numerals != null && view != null)
            {
                transform.rotation = view.transform.rotation;
            }
        }
    }
}
