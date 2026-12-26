using UnityEngine;

namespace Echo.Combat
{
    /// <summary>
    /// Placeholder world-space text that rises, faces the camera and disappears. Used for hit feedback. A dark copy just behind
    /// it keeps it readable on pale stone, and it draws over everything else.
    /// </summary>
    public sealed class FloatingText : MonoBehaviour
    {
        const float Lifetime = 0.7f;
        const float RiseSpeed = 1.5f;

        static readonly Color ShadowColor = new Color(0.13f, 0.06f, 0.14f);
        static readonly Vector3 ShadowOffset = new Vector3(0.035f, -0.035f, 0.02f);

        static Font s_font;
        static Material s_material;

        TextMesh _text;
        TextMesh _shadow;
        Color _color;
        float _age;

        /// <param name="damage">A blow's number: the players can switch those off.</param>
        public static void Spawn(Vector3 position, string text, Color color, bool damage = true)
        {
            if (damage && !text.StartsWith("+") && !Menus.SettingsService.Current.DamageNumbers)
            {
                return;
            }

            if (s_font == null)
            {
                s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (s_material == null)
            {
                s_material = new Material(s_font.material) { renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay, hideFlags = HideFlags.DontSave };
            }

            // The font redraws its letters into a new texture when it runs out of room.
            s_material.mainTexture = s_font.material.mainTexture;
            var floating = new GameObject("Floating Text").AddComponent<FloatingText>();
            floating.transform.position = position;
            floating._shadow = Letters(floating.transform, "Shadow", text, ShadowColor, 0);
            floating._shadow.transform.localPosition = ShadowOffset;
            floating._text = Letters(floating.transform, "Words", text, color, 1);
            floating._color = color;
        }

        static TextMesh Letters(Transform parent, string name, string text, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = s_font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.06f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = s_material;
            renderer.sortingOrder = order;
            return mesh;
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

            // Solid while it is read, gone by the end.
            float alpha = Mathf.Clamp01((1f - _age / Lifetime) * 2f);
            _text.color = new Color(_color.r, _color.g, _color.b, alpha);
            _shadow.color = new Color(ShadowColor.r, ShadowColor.g, ShadowColor.b, alpha * 0.85f);
        }
    }
}
