using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// The buttons and pictures the lessons need beside those of <see cref="Echo.UI.EchoGlyphs"/>. Drawn by
    /// <c>Art/Blender/Claude/TutorialSigns/signs.py</c>, filled in by LessonBuilder.
    /// </summary>
    public sealed class TutorialSigns : ScriptableObject
    {
        public Sprite PadEast;
        public Sprite PadBumper;
        public Sprite PadStick;
        public Sprite KeyL;
        public Sprite KeyQ;

        [Tooltip("W over A, S and D; wider than high.")]
        public Sprite KeysMove;

        [Tooltip("Somebody dives and goes head over heels; wider than high.")]
        public Sprite Roll;

        public Sprite Life;
        public Sprite Flask;

        static TutorialSigns _loaded;

        /// <summary>Never null: without the asset those signs are simply not drawn.</summary>
        public static TutorialSigns Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<TutorialSigns>("TutorialSigns");
                if (_loaded == null)
                {
                    _loaded = CreateInstance<TutorialSigns>();
                }
            }

            return _loaded;
        }
    }
}
