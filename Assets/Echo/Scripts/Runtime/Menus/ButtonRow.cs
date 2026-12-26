using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// One line of the page on which the players choose their own buttons (<see cref="ButtonsPage"/>): what it is for, the key and
    /// the button of a pad. Left and right go from one to the other, a press begins to listen for a new one.
    /// </summary>
    public sealed class ButtonRow : Selectable, ISubmitHandler, IMenuMark
    {
        /// <summary>Where the two columns stand, as shares of the row.</summary>
        internal static readonly float[] From = { 0.36f, 0.71f };
        internal static readonly float[] To = { 0.68f, 1f };

        internal static readonly Color Wrong = new Color(1f, 0.33f, 0.27f);

        readonly Cell[] _cells = new Cell[ButtonPlan.Columns];
        ButtonsPage _page;
        Image _under;
        Text _label;
        MenuFlowers _flowers;
        int _who = MenuPair.Everybody;

        public GameButton Button { get; private set; }

        /// <summary>One of the two places in the row.</summary>
        sealed class Cell
        {
            public Image Ground;
            public Image Picture;
            public Image Listening;
            public Image New;
            public Text Name;
        }

        internal static ButtonRow Create(MenuPanel panel, ButtonsPage page, GameButton button, string label, float height)
        {
            RectTransform item = InkMenu.CreateItem(panel.Column, label, height, out Image under);
            var row = item.gameObject.AddComponent<ButtonRow>();
            row.transition = Transition.None;
            row.Button = button;
            row._under = under;
            row._label = InkMenu.Write(item, "Label", label, 30, TextAnchor.MiddleLeft, 0.02f, 0.34f);
            row._flowers = new MenuFlowers(item, 40f);
            for (int column = 0; column < ButtonPlan.Columns; column++)
            {
                row._cells[column] = row.Draw(item, column, height);
            }

            row._page = page;
            panel.Add(row);
            return row;
        }

        Cell Draw(Transform item, int column, float height)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Image place = InkUi.Child<Image>(column == ButtonPlan.Keys ? "Key" : "Pad", item);
            place.color = Color.clear;
            place.rectTransform.anchorMin = new Vector2(From[column], 0f);
            place.rectTransform.anchorMax = new Vector2(To[column], 1f);
            place.rectTransform.offsetMin = place.rectTransform.offsetMax = Vector2.zero;
            place.gameObject.AddComponent<Pointed>().Bind(this, column);
            var cell = new Cell
            {
                Ground = AtLeft(InkUi.Picture("Ground", place.transform, glyphs.Board, InkUi.Gold, 0f, 0f, 330f, height * 1.25f), 130f),
                New = AtLeft(InkUi.Picture("New", place.transform, glyphs.Diamond, InkUi.Gold, 0f, 0f, 18f, 18f), -14f),
                Listening = AtLeft(InkUi.Picture("Listening", place.transform, glyphs.Ring, InkUi.Gold, 0f, 0f, height * 1.1f, height * 1.1f), 30f),
                Picture = AtLeft(InkUi.Picture("Picture", place.transform, null, InkUi.Cream, 0f, 0f, 62f, height * 0.94f), 30f),
                Name = PenText.Create("Name", place.transform, string.Empty, 26, TextAnchor.MiddleLeft, InkUi.Cream),
            };
            cell.Picture.preserveAspect = true;
            ((PenText)cell.Name).StaysOnOneLine = true;
            InkUi.Stretch(cell.Name);
            cell.Name.rectTransform.offsetMin = new Vector2(74f, 0f);
            return cell;
        }

        static Image AtLeft(Image image, float x)
        {
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(x, 0f);
            return image;
        }

        void Update()
        {
            if (_page == null)
            {
                // In the Editor a Selectable is awake outside the game, too.
                return;
            }

            bool here = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _flowers.Tick(_who, here, Time.unscaledDeltaTime);
            float lit = InkUi.Out(_flowers.Lit);
            InkUi.Fade(_under, 0.84f * lit);
            _label.color = Color.Lerp(InkUi.Cream, InkUi.Gold, lit);
            Rect line = ((RectTransform)transform).rect;
            _flowers.Place(line.xMin - 18f, line.xMax + 18f);
            for (int column = 0; column < _cells.Length; column++)
            {
                int by = WhoIsIn(column, here);
                Show(_cells[column], column, by >= 0, _who == MenuPair.Everybody || by < 0 ? InkUi.Gold : MenuFlowers.ColourOf(by), lit);
            }
        }

        public void Mark(int who, int last)
        {
            _who = who;
            _page.By(last);
        }

        /// <summary>Which player is in this row and that column; -1 for nobody.</summary>
        int WhoIsIn(int column, bool chosen)
        {
            for (int i = 0; i < MenuPair.Players; i++)
            {
                if (MenuFlowers.IsHere(i, _who, chosen) && _page.ColumnOf(i) == column)
                {
                    return i;
                }
            }

            return -1;
        }

        void Show(Cell cell, int column, bool here, Color mark, float lit)
        {
            ButtonPlan plan = _page.Draft;
            string path = plan.At(column, Button);
            bool can = ButtonPlan.CanChoose(column, Button), wrong = plan.Clashes(column, Button), listens = _page.ListensFor(this, column);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            Color color = wrong ? Wrong : here ? mark : InkUi.Cream;
            Sprite picture = can ? EchoGlyphs.Load().PictureOf(path) : null;
            cell.Picture.sprite = picture;
            cell.Picture.enabled = picture != null && !listens;
            cell.Picture.color = color;
            string words = listens ? "..." : can ? ButtonNames.Of(path) + Mouse(column) : "Left stick, D-pad";
            if (cell.Name.text != words)
            {
                cell.Name.text = words;
            }

            color.a = can ? 1f : 0.45f;
            cell.Name.color = color;
            cell.New.enabled = can && !listens && path != OwnButtons.Current.At(column, Button);
            cell.New.color = wrong ? Wrong : InkUi.Gold;
            cell.Listening.enabled = listens;
            InkUi.Fade(cell.Listening, 0.4f + 0.6f * beat);
            cell.Listening.transform.localScale = Vector3.one * (1f + 0.1f * beat);
            Color ground = wrong ? Wrong : mark;
            ground.a = here ? 0.26f * lit : wrong ? 0.12f + 0.08f * beat : 0f;
            cell.Ground.color = ground;
        }

        /// <summary>The mouse strikes as well, whatever is chosen.</summary>
        string Mouse(int column) => column != ButtonPlan.Keys ? string.Empty
            : Button == GameButton.Attack ? " / left mouse" : Button == GameButton.HeavyAttack ? " / right mouse" : string.Empty;

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
            {
                _page.GoTo(eventData.moveDir == MoveDirection.Left ? ButtonPlan.Keys : ButtonPlan.Pad);
                eventData.Use();
                return;
            }

            base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => _page.Listen(this, _page.Column);

        /// <summary>The mouse on one of the two: pointing goes there, a click begins to listen.</summary>
        sealed class Pointed : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
        {
            ButtonRow _row;
            int _column;

            public void Bind(ButtonRow row, int column)
            {
                _row = row;
                _column = column;
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (eventData.delta != Vector2.zero)
                {
                    _row._page.By(0);
                    _row._page.GoTo(_column);
                }
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                {
                    EventSystem.current?.SetSelectedGameObject(_row.gameObject);
                    _row._page.By(0);
                    _row._page.GoTo(_column);
                    _row._page.Listen(_row, _column);
                }
            }
        }
    }
}
