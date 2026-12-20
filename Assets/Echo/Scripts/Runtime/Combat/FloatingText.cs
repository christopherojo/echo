using UnityEngine;

namespace Echo.Combat
{
    /// <summary>Placeholder world-space text that rises, faces the camera and disappears. Used for hit feedback.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        const float Lifetime = 0.7f;
        const float RiseSpeed = 1.5f;

        static Font s_font;

        TextMesh _text;
        Color _color;
        float _age;

        public static void Spawn(Vector3 position, string text, Color color)
        {
            if (s_font == null)
            {
                s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var go = new GameObject("Floating Text");
            go.transform.position = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = s_font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.06f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = s_font.material;

            var floating = go.AddComponent<FloatingText>();
            floating._text = mesh;
            floating._color = color;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += Vector3.up * (RiseSpeed * Time.deltaTime);
            Camera view = Camera.main;
            if (view != null)
            {
                transform.rotation = view.transform.rotation;
            }

            Color color = _color;
            color.a = 1f - _age / Lifetime;
            _text.color = color;
        }
    }
}
