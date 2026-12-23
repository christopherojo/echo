using UnityEngine;

namespace Echo.World
{
    /// <summary>Fills everything below a height with mist, for as long as it is in the scene. The toon shader draws it.</summary>
    [ExecuteAlways]
    public sealed class GorgeMist : MonoBehaviour
    {
        static readonly int MistColor = Shader.PropertyToID("_EchoMistColor");
        static readonly int Mist = Shader.PropertyToID("_EchoMist");

        [SerializeField] Color _color = new Color(0.68f, 0.79f, 0.94f);

        [Tooltip("The mist begins at this height (m).")]
        [SerializeField] float _top = -5.5f;

        [Tooltip("This much lower it hides everything (m).")]
        [SerializeField, Min(0.1f)] float _depth = 7f;

        void OnEnable()
        {
            Shader.SetGlobalColor(MistColor, _color);
            Shader.SetGlobalVector(Mist, new Vector4(_top, _depth));
        }

        void OnDisable() => Shader.SetGlobalVector(Mist, Vector4.zero);
    }
}
