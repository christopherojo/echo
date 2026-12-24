using UnityEngine;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// Full-screen painted menu backdrop with gentle unscaled breathing motion and drifting pear-blossom / echo motes
    /// matching the menu studies in docs/gameplay/menus/.
    /// </summary>
    public sealed class MenuBackdrop : MonoBehaviour
    {
        const int MoteCount = 18;

        RectTransform _artRect;
        RectTransform[] _motes;
        Vector2[] _moteStarts;
        Vector2[] _moteVel;
        float[] _motePhase;
        Image[] _moteImages;

        public static MenuBackdrop Attach(Transform parent, string resourceName, string objectName = "Menu Backdrop")
        {
            Texture2D art = Resources.Load<Texture2D>($"Menus/{resourceName}");
            if (art == null)
            {
                return null;
            }

            var root = new GameObject(objectName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.SetAsFirstSibling();
            var rootRect = (RectTransform)root.transform;
            MenuUi.Stretch(rootRect, 0f);

            var mask = root.AddComponent<RectMask2D>();
            mask.padding = Vector4.zero;

            var artGo = new GameObject("Artwork", typeof(RectTransform));
            artGo.transform.SetParent(root.transform, false);
            var artRect = (RectTransform)artGo.transform;
            MenuUi.Stretch(artRect, 0f);
            var raw = artGo.AddComponent<RawImage>();
            raw.texture = art;
            raw.color = Color.white;
            raw.raycastTarget = false;
            var fitter = artGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)art.width / Mathf.Max(1, art.height);

            // Soft center readability band matching the calm navy center of the paintings.
            var band = new GameObject("Center Scrim", typeof(RectTransform)).AddComponent<Image>();
            band.transform.SetParent(root.transform, false);
            band.color = new Color(0.024f, 0.059f, 0.106f, 0.22f);
            band.raycastTarget = false;
            MenuUi.Stretch(band.rectTransform, 0f);

            var backdrop = root.AddComponent<MenuBackdrop>();
            backdrop._artRect = artRect;
            backdrop.BuildMotes(root.transform);
            return backdrop;
        }

        void BuildMotes(Transform parent)
        {
            _motes = new RectTransform[MoteCount];
            _moteStarts = new Vector2[MoteCount];
            _moteVel = new Vector2[MoteCount];
            _motePhase = new float[MoteCount];
            _moteImages = new Image[MoteCount];

            Color petal = new Color(1f, 0.91f, 0.76f, 0.45f);
            Color echo = new Color(0.47f, 0.93f, 0.98f, 0.42f);

            for (int i = 0; i < MoteCount; i++)
            {
                bool rightSide = i >= MoteCount / 2;
                float u = (i * 0.371f) % 1f;
                float v = ((i * 0.619f) + 0.17f) % 1f;
                float size = 4f + (i % 4) * 2.2f;

                var go = new GameObject($"Mote {i}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(size, size);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);

                var img = go.AddComponent<Image>();
                img.color = rightSide ? echo : petal;
                img.raycastTarget = false;

                float x = rightSide ? Mathf.Lerp(260f, 920f, u) : Mathf.Lerp(-920f, -260f, u);
                float y = Mathf.Lerp(-500f, 500f, v);
                _motes[i] = rect;
                _moteStarts[i] = new Vector2(x, y);
                _moteVel[i] = rightSide ? new Vector2(-10f - (i % 3) * 4f, 16f + (i % 4) * 5f) : new Vector2(14f + (i % 3) * 5f, -14f - (i % 4) * 4f);
                _motePhase[i] = i * 1.13f;
                _moteImages[i] = img;
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (_artRect != null)
            {
                float scale = 1.022f + 0.012f * Mathf.Sin(t * 0.28f);
                _artRect.localScale = new Vector3(scale, scale, 1f);
                _artRect.anchoredPosition = new Vector2(Mathf.Sin(t * 0.19f) * 9f, Mathf.Cos(t * 0.15f) * 5f);
            }

            if (_motes == null)
            {
                return;
            }

            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null)
                {
                    continue;
                }

                float phase = _motePhase[i];
                Vector2 pos = _moteStarts[i] + _moteVel[i] * ((t + phase * 3f) % 18f);
                pos.x += Mathf.Sin(t * 0.9f + phase) * 18f;
                if (pos.y > 540f) pos.y -= 1080f;
                if (pos.y < -540f) pos.y += 1080f;
                _motes[i].anchoredPosition = pos;

                Color c = _moteImages[i].color;
                c.a = 0.18f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f + phase));
                _moteImages[i].color = c;
            }
        }
    }
}
