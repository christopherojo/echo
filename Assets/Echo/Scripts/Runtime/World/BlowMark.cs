using Echo.Progression;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// One blow that a bell or a disc waits for, over it: a sword for one of a blade, the echo's diamond for one of an echo, on a blot
    /// of ink. The colour never says which of the two it is, only whose: the cloak's (N403). Dim while the blow is missing, bright once
    /// it has struck; then a ring closes in on it, and closed it has died away.
    /// </summary>
    public sealed class BlowMark
    {
        const float FillSpeed = 9f, ShowSpeed = 4f, PictureSize = 0.66f, GlowSize = 2.3f, RingFrom = 1.4f, Waiting = 0.72f, Swell = 0.22f;

        readonly Transform _root;
        readonly SpriteRenderer _glow, _blot, _ring, _picture;
        readonly float _size;
        readonly Sprite _blade, _echo;
        float _shown, _lit;

        /// <param name="size">How wide the blot is (m).</param>
        public BlowMark(Transform parent, float size)
        {
            _size = size;
            EchoGlyphs glyphs = EchoGlyphs.Load();
            _blade = glyphs.GainOf(UpgradeKind.SwordDamage);
            _echo = glyphs.Diamond;
            _root = new GameObject("Blow Mark").transform;
            _root.SetParent(parent, false);
            _glow = Part("Glow", glyphs.Glow, 0);
            _blot = Part("Blot", glyphs.Blot, 1);
            _ring = Part("Ring", glyphs.Ring, 2);
            _picture = Part("Picture", _blade, 3);
            _root.gameObject.SetActive(false);
        }

        /// <summary>It can be seen.</summary>
        public bool IsShown => _root.gameObject.activeSelf;

        /// <summary>Its blow sounds.</summary>
        public bool IsLit { get; private set; }

        /// <summary>It stands for an echo's blow, not for a blade's.</summary>
        public bool IsEchos => _picture.sprite == _echo;

        /// <summary>At a disc that is nobody's: neutral, and in their colour while it rings from somebody's blow.</summary>
        public static Color Of(int player, float sounding) => sounding > 0f && player >= 0 ? CloakColours.For(player) : InkUi.Cream;

        /// <param name="echo">An echo's blow.</param>
        /// <param name="sounding">How much of the blow is left (1 just struck, 0 silent).</param>
        public void Tick(float deltaTime, bool shows, Vector3 at, bool echo, Color cloak, float sounding)
        {
            _shown = Mathf.MoveTowards(_shown, shows ? 1f : 0f, deltaTime * ShowSpeed);
            IsLit = sounding > 0f;
            _lit = Mathf.MoveTowards(_lit, IsLit ? 1f : 0f, deltaTime * FillSpeed);
            Camera view = Camera.main;
            bool on = _shown > 0f && view != null;
            if (_root.gameObject.activeSelf != on)
            {
                _root.gameObject.SetActive(on);
            }

            if (!on)
            {
                return;
            }

            _picture.sprite = echo ? _echo : _blade;
            float swell = 1f + Swell * Mathf.Clamp01((sounding - 0.7f) / 0.3f);
            _root.SetPositionAndRotation(at, view.transform.rotation);
            _root.localScale = Vector3.one * (_size * Mathf.SmoothStep(0f, 1f, _shown) * swell / Mathf.Max(0.01f, _root.parent.lossyScale.x));

            Color bright = Color.Lerp(cloak, Color.white, 0.25f);
            Draw(_glow, GlowSize, cloak, 0.75f * _lit);
            Draw(_blot, 1f, InkUi.Night, Mathf.Lerp(0.8f, 0.92f, _lit));
            Draw(_ring, Mathf.Lerp(1.02f, RingFrom, sounding), bright, IsLit ? 0.95f : 0f);
            Draw(_picture, PictureSize, Color.Lerp(cloak, bright, _lit), Mathf.Lerp(Waiting, 1f, _lit));
        }

        void Draw(SpriteRenderer part, float wide, Color color, float alpha)
        {
            color.a = alpha * _shown;
            part.color = color;
            part.enabled = color.a > 0f && part.sprite != null;
            if (part.enabled)
            {
                part.transform.localScale = Vector3.one * (wide / Mathf.Max(0.01f, part.sprite.bounds.size.y));
            }
        }

        SpriteRenderer Part(string name, Sprite sprite, int order)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.transform.SetParent(_root, false);
            part.sprite = sprite;
            part.sortingOrder = order;
            return part;
        }
    }
}
