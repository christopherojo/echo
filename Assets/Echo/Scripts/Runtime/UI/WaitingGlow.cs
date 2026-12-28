using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.UI
{
    /// <summary>
    /// "You can choose something": at the player's feet a gold dot slowly grows into a ring and fades out, over and over (N324, N326).
    /// Quiet enough to fight in; only somebody who has never chosen anything gets the stronger one after a while (N323).
    /// </summary>
    public sealed class WaitingGlow : MonoBehaviour
    {
        const int Points = 48;

        /// <summary>How far it grows; the player's own ring has 0.55 m.</summary>
        const float Radius = 1.05f, Above = 0.05f;

        /// <summary>How long one ring takes to grow and fade, and how long nothing is there before the next (s).</summary>
        const float Grows = 2.2f, Rests = 0.7f;

        static readonly Color Gold = new Color(1f, 0.84f, 0.42f);

        LineRenderer _ring;
        SpriteRenderer _light;
        Material _line;
        float _alpha, _strong, _time;
        bool _on, _isStrong;

        /// <summary>Whether it is there, or on its way.</summary>
        public bool IsOn => _on;
        public bool IsStrong => _on && _isStrong;

        public static WaitingGlow Create(string name)
        {
            var glow = new GameObject(name).AddComponent<WaitingGlow>();
            glow._line = new Material(Shader.Find("Sprites/Default")) { name = "WaitingGlow", hideFlags = HideFlags.DontSave };
            glow._ring = glow.gameObject.AddComponent<LineRenderer>();
            LineRenderer ring = glow._ring;
            ring.useWorldSpace = false;
            ring.alignment = LineAlignment.TransformZ;
            ring.loop = true;
            ring.positionCount = Points;
            ring.sharedMaterial = glow._line;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            glow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var light = new GameObject("Light");
            light.transform.SetParent(glow.transform, false);
            glow._light = light.AddComponent<SpriteRenderer>();
            glow._light.sprite = EchoGlyphs.Load().Glow;
            glow.Draw();
            return glow;
        }

        /// <param name="strong">They have never chosen, and it has been waiting for long.</param>
        public void Show(Vector3 feet, bool strong)
        {
            if (!_on && _alpha <= 0f)
            {
                _time = 0f;
            }

            _on = true;
            _isStrong = strong;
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

            // Whoever has let it wait for long sees one ring after the other.
            _time = (_time + Time.deltaTime * Mathf.Lerp(1f, 1.4f, _strong)) % (Grows + Mathf.Lerp(Rests, 0f, _strong));
            _alpha = Mathf.MoveTowards(_alpha, _on ? 1f : 0f, Time.deltaTime * 1.5f);
            _strong = Mathf.MoveTowards(_strong, _isStrong ? 1f : 0f, Time.deltaTime);
            Draw();
        }

        void Draw()
        {
            _ring.enabled = _alpha > 0f;
            _light.enabled = _alpha > 0f && _light.sprite != null;
            if (_alpha <= 0f)
            {
                return;
            }

            float grown = Mathf.Clamp01(_time / Grows);
            float radius = Radius * Mathf.Lerp(0.03f, 1f, 1f - (1f - grown) * (1f - grown));
            for (int i = 0; i < Points; i++)
            {
                float turn = i * Mathf.PI * 2f / Points;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * radius);
            }

            float there = _alpha * Mathf.Clamp01(grown * 8f) * (1f - grown * grown);
            Color line = Gold;
            line.a = there * Mathf.Lerp(0.8f, 1f, _strong);
            _ring.startColor = _ring.endColor = line;
            _ring.widthMultiplier = Mathf.Lerp(0.045f, 0.07f, _strong);
            Color light = Gold;
            light.a = there * Mathf.Lerp(0.2f, 0.75f, _strong);
            _light.color = light;
            if (_light.sprite != null)
            {
                _light.transform.localScale = Vector3.one * (Mathf.Lerp(2.2f, 3.4f, _strong) / Mathf.Max(0.01f, _light.sprite.bounds.size.y));
            }
        }
    }
}
