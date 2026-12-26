using System;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// The things one chooses in a menu, written by hand on the picture behind them and without boxes. Where one is, a stroke of
    /// ink lies under the words, they turn to gold and a blossom opens beside them.
    /// </summary>
    public static class InkMenu
    {
        /// <summary>A row this low belongs to a long list and is written smaller.</summary>
        const float Low = 50f;

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, float height)
        {
            RectTransform item = CreateItem(parent, label, height, out Image under);
            var button = item.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            bool isBack = label == "Back";
            button.onClick.AddListener(() =>
            {
                if (!isBack)
                {
                    MenuUi.PlayConfirmSfx();
                }

                onClick?.Invoke();
            });
            PenText text = Write(item, "Label", label, height < Low ? 28 : 37, TextAnchor.MiddleCenter, 0f, 1f);
            item.gameObject.AddComponent<InkItem>().Bind(under, text);
            return button;
        }

        public static CycleRow CreateCycleRow(Transform parent, string label, Func<string> value, Action<int> step, float height)
        {
            RectTransform item = CreateItem(parent, label, height, out Image under);
            var row = item.gameObject.AddComponent<CycleRow>();
            row.transition = Selectable.Transition.None;
            int size = height < Low ? 26 : 33;
            PenText text = Write(item, "Label", label, size, TextAnchor.MiddleLeft, 0.02f, 0.54f);
            PenText chosen = Write(item, "Value", string.Empty, size, TextAnchor.MiddleCenter, 0.62f, 0.92f);
            Image left = Arrow(item, "Left Arrow", row, -1, 0.585f);
            Image right = Arrow(item, "Right Arrow", row, 1, 0.955f);
            row.Initialize(chosen, value, step, usesDedicatedArrows: true);
            item.gameObject.AddComponent<InkItem>().Bind(under, text, chosen, left, right);
            return row;
        }

        internal static RectTransform CreateItem(Transform parent, string name, float height, out Image under)
        {
            var item = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            item.SetParent(parent, false);
            // Nothing to see, but something to point at.
            item.gameObject.AddComponent<Image>().color = Color.clear;
            item.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            item.gameObject.AddComponent<SelectOnHover>();
            under = InkUi.Picture("Ink", item, EchoGlyphs.Load().Board, InkUi.Night, 0f, 0f, 0f, 0f);
            under.rectTransform.anchorMin = Vector2.zero;
            under.rectTransform.anchorMax = Vector2.one;
            under.rectTransform.offsetMin = new Vector2(-34f, height * -0.3f);
            under.rectTransform.offsetMax = new Vector2(34f, height * 0.3f);
            return item;
        }

        internal static PenText Write(Transform item, string name, string words, int size, TextAnchor alignment, float from, float to)
        {
            PenText text = PenText.Create(name, item, words, size, alignment, InkUi.Cream);
            text.StaysOnOneLine = true;
            text.rectTransform.anchorMin = new Vector2(from, 0f);
            text.rectTransform.anchorMax = new Vector2(to, 1f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return text;
        }

        static Image Arrow(Transform item, string name, CycleRow row, int direction, float at)
        {
            var place = InkUi.Child<Image>(name, item);
            place.color = Color.clear;
            place.rectTransform.anchorMin = new Vector2(at - 0.035f, 0f);
            place.rectTransform.anchorMax = new Vector2(at + 0.035f, 1f);
            place.rectTransform.offsetMin = place.rectTransform.offsetMax = Vector2.zero;
            place.gameObject.AddComponent<InkArrow>().Bind(row, direction);
            Image arrow = InkUi.Picture("Arrow", place.transform, EchoGlyphs.Load().Arrow, InkUi.Cream, 0f, 0f, 28f, 28f);
            arrow.transform.localScale = new Vector3(direction, 1f, 1f);
            return arrow;
        }

        /// <summary>How a line of the menu looks, chosen or not.</summary>
        sealed class InkItem : MonoBehaviour, ISelectHandler, IDeselectHandler, IMenuMark
        {
            Image _under;
            Graphic[] _drawn;
            Text _label;
            MenuFlowers _flowers;
            bool _chosen;
            int _who = MenuPair.Everybody;
            float _lit;

            public void Bind(Image under, Text label, params Graphic[] others)
            {
                _under = under;
                _label = label;
                _drawn = new Graphic[others.Length + 1];
                _drawn[0] = label;
                others.CopyTo(_drawn, 1);
                _flowers = new MenuFlowers(transform, 44f);
                Apply();
            }

            void OnEnable()
            {
                _chosen = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
                _who = _who == MenuPair.Everybody ? _who : 0;
                if (_drawn != null)
                {
                    // All at once.
                    _flowers.Tick(_who, _chosen, 1f);
                    Apply();
                }
            }

            public void Mark(int who, int last) => _who = who;

            public void OnSelect(BaseEventData eventData)
            {
                if (!_chosen)
                {
                    MenuUi.PlaySelectSfx();
                }

                _chosen = true;
            }

            public void OnDeselect(BaseEventData eventData) => _chosen = false;

            void LateUpdate()
            {
                _flowers.Tick(_who, _chosen, Time.unscaledDeltaTime);
                if (_lit != _flowers.Lit)
                {
                    Apply();
                }

                if (_lit > 0f)
                {
                    PlaceFlowers();
                }
            }

            void Apply()
            {
                _lit = _flowers.Lit;
                float lit = InkUi.Out(_lit);
                InkUi.Fade(_under, 0.84f * lit);
                _under.transform.localScale = new Vector3(Mathf.Lerp(0.75f, 1f, lit), Mathf.Lerp(0.6f, 1f, lit), 1f);
                Color color = Color.Lerp(InkUi.Cream, InkUi.Gold, lit);
                color.a = Mathf.Lerp(0.88f, 1f, lit);
                foreach (Graphic one in _drawn)
                {
                    one.color = color;
                }

                PlaceFlowers();
            }

            /// <summary>Before the first letter, wherever that is, and as far behind the last or at the end of the line.</summary>
            void PlaceFlowers()
            {
                bool left = (int)_label.alignment % 3 == 0;
                Rect line = ((RectTransform)transform).rect;
                float half = Mathf.Min(_label.preferredWidth, line.width) * 0.5f + 44f;
                _flowers.Place(left ? line.xMin - 18f : -half, left ? line.xMax + 18f : Mathf.Min(half, line.xMax + 14f));
            }
        }

        /// <summary>One of the two arrows of a row: pointing at it lights it, clicking it steps that way.</summary>
        sealed class InkArrow : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
        {
            CycleRow _row;
            int _direction;

            public void Bind(CycleRow row, int direction)
            {
                _row = row;
                _direction = direction;
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left)
                {
                    return;
                }

                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(_row.gameObject);
                }

                _row.Step(_direction);
                eventData.Use();
            }

            public void OnPointerEnter(PointerEventData eventData) => transform.localScale = Vector3.one * 1.3f;

            public void OnPointerExit(PointerEventData eventData) => transform.localScale = Vector3.one;
        }
    }
}
