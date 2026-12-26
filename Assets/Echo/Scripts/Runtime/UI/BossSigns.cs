using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// The boss of every stage as a small round picture, and the cross that goes over it for whoever gave the last blow. Rendered
    /// from the bosses' own models by <c>Art/Blender/Claude/BossSigns</c>, put in by InterfaceKitBuilder (<c>Resources/BossSigns</c>).
    /// </summary>
    public sealed class BossSigns : ScriptableObject
    {
        [Serializable]
        public struct Sign
        {
            public string Scene;
            public Sprite Picture;
        }

        public Sign[] Signs = Array.Empty<Sign>();
        public Sprite Cross;

        [Tooltip("The same a little fatter, dark below it.")]
        public Sprite CrossEdge;

        static BossSigns _loaded;

        /// <summary>Null as long as it has not been made.</summary>
        public static BossSigns Load() => _loaded != null ? _loaded : _loaded = Resources.Load<BossSigns>("BossSigns");

        /// <summary>Null for a stage without a boss.</summary>
        public Sprite Of(string scene) => Array.Find(Signs, sign => sign.Scene == scene).Picture;
    }
}
