using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// Over him when he is on his knees: the very light that stands over a fallen partner (<see cref="Echo.UI.ReviveIndicator"/>), gold while it
    /// waits and green as it fills. Whoever has helped somebody up all through the game knows what to do.
    /// </summary>
    public sealed class KeeperVigil
    {
        const float Width = 1.35f, Height = 0.16f;
        static readonly Color Waits = new Color(0.95f, 0.78f, 0.35f, 0.85f), Fills = new Color(0.32f, 1f, 0.62f, 0.95f), Behind = new Color(0.08f, 0.06f, 0.12f, 0.78f);

        readonly Transform _root, _fill;
        readonly Material _back, _light;

        public KeeperVigil(Transform owner)
        {
            _root = new GameObject("Vigil").transform;
            _root.SetParent(owner, false);
            Shader shader = Shader.Find("Sprites/Default");
            _back = new Material(shader) { color = Behind, hideFlags = HideFlags.DontSave };
            _light = new Material(shader) { color = Waits, hideFlags = HideFlags.DontSave };
            Part("Back", _back).localScale = new Vector3(Width + 0.08f, Height + 0.06f, 1f);
            _fill = Part("Fill", _light);
            _root.gameObject.SetActive(false);
        }

        Transform Part(string name, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Quad);
            part.name = name;
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(_root, false);
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        /// <param name="share">0 to 1: how long they have stood beside him.</param>
        public void Show(Vector3 at, bool on, float share)
        {
            if (_root.gameObject.activeSelf != on)
            {
                _root.gameObject.SetActive(on);
            }

            if (!on)
            {
                return;
            }

            Camera view = Camera.main;
            _root.SetPositionAndRotation(at, view != null ? view.transform.rotation : Quaternion.identity);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f), width = share > 0f ? Mathf.Max(0.02f, Width * share) : Width * (0.28f + 0.14f * beat);
            _fill.localScale = new Vector3(width, share > 0f ? Height : Height * 0.8f, 1f);
            _fill.localPosition = new Vector3(share > 0f ? (width - Width) * 0.5f : 0f, 0f, -0.01f);
            _light.color = share > 0f ? Fills * (0.85f + 0.15f * Mathf.Sin(Time.time * 12f)) : Color.Lerp(Waits * 0.65f, Waits, beat);
        }
    }
}
