using Echo.UI;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// "It's you the others wait for": a ring at the player's feet from which waves go out, and a soft light round their figure,
    /// all in the colour of their cloak.
    /// </summary>
    public sealed class PupilLight : MonoBehaviour
    {
        const int Points = 48;
        const float Radius = 0.8f;
        const float Reach = 1.9f;
        const float WaveTime = 1.3f;
        const float Above = 0.07f;

        LineRenderer _ring;
        LineRenderer _wave;
        SpriteRenderer _halo;
        Material _line;
        Color _color;
        bool _on;
        float _alpha;
        float _time;

        public bool IsOn => _on;

        public static PupilLight Create(Transform parent, string name)
        {
            var light = new GameObject(name).AddComponent<PupilLight>();
            light.transform.SetParent(parent, false);
            light._line = new Material(Shader.Find("Sprites/Default")) { name = "PupilLight", hideFlags = HideFlags.DontSave };
            light._ring = light.Ring("Ring", 0.075f);
            light._wave = light.Ring("Wave", 0.05f);
            var halo = new GameObject("Halo");
            halo.transform.SetParent(light.transform, false);
            light._halo = halo.AddComponent<SpriteRenderer>();
            light._halo.sprite = EchoGlyphs.Load().Glow;
            light.Draw();
            return light;
        }

        LineRenderer Ring(string name, float wide)
        {
            var ring = new GameObject(name).AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.useWorldSpace = false;
            ring.alignment = LineAlignment.TransformZ;
            ring.loop = true;
            ring.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float turn = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f));
            }

            ring.widthMultiplier = wide;
            ring.sharedMaterial = _line;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            return ring;
        }

        public void Show(Vector3 feet, Color color)
        {
            _time = _on ? _time : 0f;
            _on = true;
            _color = color;
            transform.position = feet + Vector3.up * Above;
        }

        public void Hide() => _on = false;

        void OnDestroy() => Destroy(_line);

        void LateUpdate()
        {
            if (!_on && _alpha <= 0f)
            {
                return;
            }

            _time += Time.deltaTime;
            _alpha = Mathf.MoveTowards(_alpha, _on ? 1f : 0f, Time.deltaTime * 3f);
            Draw();
        }

        void Draw()
        {
            bool seen = _alpha > 0f;
            _ring.enabled = _wave.enabled = _halo.enabled = seen;
            if (!seen)
            {
                return;
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(_time * 5f);
            float wave = _time % WaveTime / WaveTime;
            _ring.transform.localScale = Vector3.one * (Radius + 0.05f * breath);
            _wave.transform.localScale = Vector3.one * Mathf.Lerp(Radius, Reach, 1f - (1f - wave) * (1f - wave));
            Tint(_ring, _alpha * (0.75f + 0.25f * breath));
            Tint(_wave, _alpha * (1f - wave) * 0.8f);

            Color light = Color.Lerp(_color, Color.white, 0.15f);
            light.a = _alpha * (0.4f + 0.2f * breath);
            _halo.color = light;
            Camera view = Camera.main;
            if (view != null && _halo.sprite != null)
            {
                // Behind the figure as the camera sees it, so that it stands in the light.
                Transform halo = _halo.transform;
                halo.rotation = view.transform.rotation;
                halo.position = transform.position + Vector3.up * 0.95f + view.transform.forward * 0.7f;
                halo.localScale = Vector3.one * (3f / Mathf.Max(0.01f, _halo.sprite.bounds.size.y));
            }
        }

        void Tint(LineRenderer line, float alpha)
        {
            Color color = Color.Lerp(_color, Color.white, 0.2f);
            color.a = alpha;
            line.startColor = line.endColor = color;
        }
    }
}
