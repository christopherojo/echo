using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echo.Menus
{
    /// <summary>
    /// One line of the page on which the players choose their own buttons (<see cref="ButtonsPage"/>): in the middle what it is
    /// for, on either side of it the key or the button of a pad. Left and right go from one to the other while one plays alone,
    /// a press begins to listen for a new one.
    /// </summary>
    public sealed class ButtonRow : Selectable, ISubmitHandler, IMenuMark
    {
        /// <summary>Where the two sides stand, as shares of the row; the name has the middle.</summary>
        internal static readonly float[] From = { 0f, 0.66f };
        internal static readonly float[] To = { 0.34f, 1f };
        internal const float MiddleFrom = 0.36f;
        internal const float MiddleTo = 0.64f;

        /// <summary>Kept free on a side's inner edge.</summary>
        internal const float Margin = 34f;

        /// <summary>From there to the middle of the picture, and to where the words begin.</summary>
        const float PictureAt = Margin + 31f;
        const float WordsAt = Margin + 74f;

        internal static readonly Color Wrong = new Color(1f, 0.33f, 0.27f);

        readonly Cell[] _cells = new Cell[ButtonSides.Count];
        ButtonsPage _page;
        Image _under;
        Text _label;
        MenuFlowers _flowers;
        int _who = MenuPair.Everybody;

        public GameButton Button { get; private set; }

        /// <summary>What stands on one side of the row.</summary>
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
            under.rectTransform.anchorMin = new Vector2(MiddleFrom, 0f);
            under.rectTransform.anchorMax = new Vector2(MiddleTo, 1f);
            row._label = InkMenu.Write(item, "Label", label, 30, TextAnchor.MiddleCenter, MiddleFrom, MiddleTo);
            for (int side = 0; side < row._cells.Length; side++)
            {
                row._cells[side] = row.Draw(item, side, height);
            }

            row._flowers = new MenuFlowers(item, 40f);
            row._page = page;
            panel.Add(row);
            return row;
        }

        /// <summary>Away from the middle: to the left on the left, to the right on the right.</summary>
        internal static float Outwards(int side) => side == ButtonSides.Left ? -1f : 1f;

        /// <summary>Words begin at the middle on both sides, beside the name they belong to.</summary>
        internal static TextAnchor Towards(int side) => side == ButtonSides.Left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

        internal static void KeepFree(Text words, int side, float inside)
        {
            const float outside = 14f;
            words.rectTransform.offsetMin = new Vector2(side == ButtonSides.Left ? outside : inside, 0f);
            words.rectTransform.offsetMax = new Vector2(side == ButtonSides.Left ? -inside : -outside, 0f);
        }

        Cell Draw(Transform item, int side, float height)
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            Image place = InkUi.Child<Image>(side == ButtonSides.Left ? "Left" : "Right", item);
            place.color = Color.clear;
            place.rectTransform.anchorMin = new Vector2(From[side], 0f);
            place.rectTransform.anchorMax = new Vector2(To[side], 1f);
            place.rectTransform.offsetMin = place.rectTransform.offsetMax = Vector2.zero;
            place.gameObject.AddComponent<Pointed>().Bind(this, side);
            var cell = new Cell
            {
                Ground = InkUi.Picture("Ground", place.transform, glyphs.Board, InkUi.Gold, 0f, 0f, 0f, 0f),
                New = Inside(InkUi.Picture("New", place.transform, glyphs.Diamond, InkUi.Gold, 0f, 0f, 18f, 18f), side, 14f),
                Listening = Inside(InkUi.Picture("Listening", place.transform, glyphs.Ring, InkUi.Gold, 0f, 0f, height * 1.1f, height * 1.1f), side, PictureAt),
                Picture = Inside(InkUi.Picture("Picture", place.transform, null, InkUi.Cream, 0f, 0f, 62f, height * 0.94f), side, PictureAt),
                Name = PenText.Create("Name", place.transform, string.Empty, 26, Towards(side), InkUi.Cream),
            };
            InkUi.Stretch(cell.Ground);
            cell.Ground.rectTransform.offsetMin = new Vector2(-10f, height * -0.12f);
            cell.Ground.rectTransform.offsetMax = new Vector2(10f, height * 0.12f);
            cell.Picture.preserveAspect = true;
            ((PenText)cell.Name).StaysOnOneLine = true;
            InkUi.Stretch(cell.Name);
            KeepFree(cell.Name, side, WordsAt);
            return cell;
        }

        /// <summary>So far from the edge of its side that lies towards the middle.</summary>
        static Image Inside(Image image, int side, float x)
        {
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(side == ButtonSides.Left ? 1f : 0f, 0.5f);
            image.rectTransform.anchoredPosition = new Vector2(Outwards(side) * x, 0f);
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
            // The one flower of somebody alone is on the side they are on; of two, each has theirs on their own.
            Rect line = ((RectTransform)transform).rect;
            float left = line.xMin - 18f, right = line.xMax + 18f;
            bool goesOver = _who == MenuPair.Everybody && _page.SideOf(0) == ButtonSides.Right;
            _flowers.Place(goesOver ? right : left, right);
            for (int side = 0; side < _cells.Length; side++)
            {
                int by = WhoIsOn(side, here);
                Show(_cells[side], side, by >= 0, _who == MenuPair.Everybody || by < 0 ? InkUi.Gold : MenuFlowers.ColourOf(by), lit);
            }
        }

        public void Mark(int who, int last) => _who = who;

        /// <summary>Which player is in this row and on that side; -1 for nobody.</summary>
        int WhoIsOn(int side, bool chosen)
        {
            for (int i = 0; i < MenuPair.Players; i++)
            {
                if (MenuFlowers.IsHere(i, _who, chosen) && _page.SideOf(i) == side)
                {
                    return i;
                }
            }

            return -1;
        }

        void Show(Cell cell, int side, bool here, Color mark, float lit)
        {
            int column = _page.ColumnAt(side);
            ButtonPlan plan = _page.Draft;
            string path = plan.At(column, Button);
            bool can = ButtonPlan.CanChoose(column, Button), wrong = plan.Clashes(column, Button), listens = _page.ListensFor(this, side);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            // Words stay light on the lit band: in its own colour they would sink into it.
            Color color = wrong ? Wrong : InkUi.Cream;
            Sprite picture = can ? EchoGlyphs.Load().PictureOf(path, _page.MakeAt(side)) : null;
            cell.Picture.sprite = picture;
            cell.Picture.enabled = picture != null && !listens;
            cell.Picture.color = color;
            ButtonsPage.Say(cell.Name, listens ? "..." : can ? ButtonNames.Of(path, _page.MakeAt(side)) + Mouse(column) : "Left stick");
            color.a = can ? 1f : here ? 0.75f : 0.45f;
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
        string Mouse(int column) => ButtonPlan.IsPad(column) ? string.Empty
            : Button == GameButton.Attack ? " / left mouse" : Button == GameButton.HeavyAttack ? " / right mouse" : string.Empty;

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
            {
                _page.GoTo(eventData.moveDir == MoveDirection.Left ? ButtonSides.Left : ButtonSides.Right);
                eventData.Use();
                return;
            }

            base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => _page.Listen(_page.Acting, this, _page.SideOf(_page.Acting));

        /// <summary>The mouse on one of the two: pointing goes there, a click begins to listen. Of two, only on the side of whoever has the mouse.</summary>
        sealed class Pointed : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
        {
            ButtonRow _row;
            int _side;

            public void Bind(ButtonRow row, int side)
            {
                _row = row;
                _side = side;
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (eventData.delta != Vector2.zero)
                {
                    _row._page.GoTo(_side);
                }
            }

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                {
                    EventSystem.current?.SetSelectedGameObject(_row.gameObject);
                    _row._page.GoTo(_side);
                    _row._page.Listen(_row._page.Acting, _row, _side);
                }
            }
        }
    }
}
