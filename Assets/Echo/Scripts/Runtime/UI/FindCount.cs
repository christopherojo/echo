using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>"3 / 7" with the thing's drawing, beside where something was just picked up. It stays with that place and rises a little.</summary>
    public sealed class FindCount : MonoBehaviour
    {
        const float Rise = 46f;
        const float High = 58f;

        Vector3 _at;
        float _lasts;
        float _time;
        RectTransform _place;
        CanvasGroup _group;

        public static FindCount Show(Vector3 at, int got, int total, Sprite picture, Color color, float lasts)
        {
            var root = new GameObject("Find Count");
            InkUi.Screen(root, 30);
            FindCount count = root.AddComponent<FindCount>();
            count._at = at;
            count._lasts = lasts;
            count._group = root.AddComponent<CanvasGroup>();
            count._group.blocksRaycasts = false;
            count._place = InkUi.Child<RectTransform>("Place", root.transform);
            float wide = GotOfTotal.Width(got, total, High);
            Image glow = InkUi.Picture("Dark", count._place, EchoGlyphs.Load().Glow, new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.5f), 0f, 0f, wide + 260f, 190f);
            glow.transform.SetAsFirstSibling();
            InkUi.Picture("Thing", count._place, picture, Color.Lerp(InkUi.Cream, color, 0.35f), -wide * 0.5f - 14f, 0f, 68f, 68f);
            GotOfTotal.Create(count._place, got, total, got >= total ? InkUi.Gold : InkUi.Cream, 40f, 0f, High);
            count.Follow();
            return count;
        }

        void LateUpdate()
        {
            _time += Time.deltaTime;
            if (_time >= _lasts)
            {
                Destroy(gameObject);
                return;
            }

            Follow();
        }

        void Follow()
        {
            Camera view = Camera.main;
            Vector3 on = view != null ? view.WorldToViewportPoint(_at) : new Vector3(0.5f, 0.5f, 1f);
            _group.alpha = on.z <= 0f ? 0f : InkUi.Part(_time, 0f, 0.12f) * (1f - InkUi.Part(_time, _lasts - 0.4f, 0.4f));
            _place.anchorMin = _place.anchorMax = new Vector2(Mathf.Clamp(on.x, 0.08f, 0.92f), Mathf.Clamp(on.y, 0.08f, 0.9f));
            _place.sizeDelta = Vector2.zero;
            _place.anchoredPosition = new Vector2(0f, Rise * InkUi.Out(InkUi.Part(_time, 0f, 0.7f)));
            _place.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, InkUi.OutBack(InkUi.Part(_time, 0f, 0.3f)));
        }
    }
}
