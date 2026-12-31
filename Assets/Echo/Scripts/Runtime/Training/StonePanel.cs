using System;
using System.Collections.Generic;
using Echo.Combat;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echo.Training
{
    /// <summary>
    /// A panel that belongs to a stone. Whoever strikes the stone opens it on their side of the screen and steers it alone, with
    /// whatever they play with: stick, keys or mouse. The others go on playing.
    /// </summary>
    public abstract class StonePanel : MonoBehaviour
    {
        /// <summary>Over the game's own signs, under every page and the pause menu.</summary>
        const int Order = 47;

        /// <summary>It hears nothing at first, or the blow that opened it would choose something (s).</summary>
        const float Deaf = 0.25f;
        const float Wide = 640f, Aside = 616f, RowStep = 47f, CellHeight = 42f, GroupGap = 18f, Margin = 22f, ComeTime = 0.18f;
        const float GlowReach = 6f, ShakeTime = 0.3f, StickRests = 0.35f;

        [SerializeField] protected PlayerJoinManager _joinManager;

        [Tooltip("A blow of one's own blade opens the panel.")]
        [SerializeField] StrikePlate _stone;

        protected sealed class Cell
        {
            public RectTransform Root;
            public Image Board;
            public Graphic Words;
            public Action Press;
            public float SinceRefused = float.PositiveInfinity;
        }

        readonly List<Cell> _cells = new List<Cell>();
        readonly StickSteps _steps = new StickSteps();
        StrikeGlow _glow;
        PanelRows _rows;
        Canvas _canvas;
        CanvasGroup _group;
        PlayerController _opener;
        PlayerController _letGo;
        float _time;
        bool _stickRested;

        /// <summary>They moved the mouse last, not the keys: the cell under it counts, and otherwise the lit one, also for a click.</summary>
        bool _points;

        public bool IsOpen => _opener != null;

        /// <summary>Whose it is while it is open; -1 otherwise.</summary>
        public int Opener => IsOpen ? _opener.PlayerIndex : -1;

        /// <summary>The cell they are on.</summary>
        public int Cursor { get; private set; }

        public Vector3 StoneAt => _stone.transform.position;

        /// <summary>The cell they begin on.</summary>
        protected abstract int First { get; }

        /// <summary>Says to <see cref="Lay"/> how many cells there are.</summary>
        protected abstract void Draw();

        /// <summary>What is on a cell, and what a press on it does.</summary>
        protected abstract void Fill(Cell cell, int index, float width);

        /// <summary>It is lit, also when they are somewhere else.</summary>
        protected abstract bool IsChosen(int cell);

        /// <summary>A step to the left or right that changes something on the cell they are on, instead of leaving it.</summary>
        protected virtual bool Sideways(Vector2Int step) => false;

        protected virtual void Awake()
        {
            _glow = new StrikeGlow(transform, _stone.GetComponentsInChildren<Renderer>(), ShardBurst.DefaultMaterial);
            _stone.Struck += OnStone;
        }

        protected virtual void OnDestroy()
        {
            if (_stone != null)
            {
                _stone.Struck -= OnStone;
            }
        }

        void OnDisable()
        {
            Close();
            LetGo();
        }

        void OnStone(StrikePlate stone, HitInfo hit)
        {
            PlayerController player = PracticeNear.Of(_joinManager, hit.AttackerIndex);
            if (!IsOpen && !hit.IsEcho && player != null && !player.IsDead)
            {
                _glow.Burst(stone.transform.position + Vector3.up, null);
                Open(player);
            }
        }

        public void Open(PlayerController player)
        {
            LetGo();
            _opener = player;
            _opener.InputSource.Scripted = Vector2.zero;
            _time = 0f;
            _stickRested = _points = false;
            Cursor = First;
            Draw();
            Present();
            MenuUi.PlayConfirmSfx();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            // They are let go on the next frame: the press that shut it is no blow, and Esc doesn't pause as well.
            _letGo = _opener;
            _opener = null;
            Clear();
        }

        void Clear()
        {
            _cells.Clear();
            Destroy(_canvas.gameObject);
            _canvas = null;
        }

        void LetGo()
        {
            if (_letGo != null && _letGo.InputSource != null && !StageTravel.IsTravelling)
            {
                _letGo.InputSource.Scripted = null;
            }

            _letGo = null;
        }

        protected virtual void Update()
        {
            LetGo();
            bool near = !IsOpen && PracticeNear.Anybody(_joinManager, _stone.transform.position, GlowReach);
            _glow.Tick(Time.deltaTime, near, _stone.transform.position + Vector3.up, 0f, hurry: false);
            if (!IsOpen && _canvas != null)
            {
                // Whoever had it open has left the game.
                Clear();
            }

            if (!IsOpen || GamePause.IsPaused)
            {
                return;
            }

            if (_opener.IsDead || _opener.InputSource == null || StageTravel.IsTravelling)
            {
                Close();
                return;
            }

            _time += Time.deltaTime;
            if (_time >= Deaf)
            {
                Hear(_opener.InputSource.Devices);
            }

            if (IsOpen)
            {
                Present();
            }
        }

        void Hear(IReadOnlyList<InputDevice> devices)
        {
            if (MenuPress.Back(devices))
            {
                MenuUi.PlayBackSfx();
                Close();
                return;
            }

            // Whoever ran up to the stone still holds the stick; that is no step yet.
            Vector2 way = MenuPress.Way(devices);
            _stickRested |= way.magnitude < StickRests;
            Vector2Int step = _stickRested ? _steps.Tick(way, Time.deltaTime) : Vector2Int.zero;
            _points &= step == Vector2Int.zero;
            if (step != Vector2Int.zero && !Sideways(step))
            {
                Go(_rows.Step(Cursor, step));
            }

            if (MenuPress.On(devices))
            {
                Press(Cursor);
                return;
            }

            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Mouse mouse)
                {
                    Point(mouse);
                    return;
                }
            }
        }

        void Point(Mouse mouse)
        {
            bool clicks = mouse.leftButton.wasPressedThisFrame;
            _points |= mouse.delta.ReadValue().sqrMagnitude > LastInputWatch.Moved * LastInputWatch.Moved;
            if (!_points)
            {
                if (clicks)
                {
                    Press(Cursor);
                }

                return;
            }

            Vector2 at = mouse.position.ReadValue();
            for (int i = 0; i < _cells.Count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_cells[i].Root, at, null))
                {
                    Go(i);
                    if (clicks)
                    {
                        Press(i);
                    }

                    return;
                }
            }
        }

        void Go(int cell)
        {
            if (cell != Cursor)
            {
                Cursor = cell;
                MenuUi.PlaySelectSfx();
            }
        }

        public void Press(int cell)
        {
            if (IsOpen && cell >= 0 && cell < _cells.Count)
            {
                Cursor = cell;
                _cells[cell].Press();
            }
        }

        protected void Answer(bool taken)
        {
            if (taken)
            {
                MenuUi.PlayConfirmSfx();
                return;
            }

            // No room for any more of them.
            _cells[Cursor].SinceRefused = 0f;
            MenuUi.PlayBackSfx();
        }

        // ---- What stands on it -------------------------------------------------------------------------------------------

        /// <param name="gaps">Before these rows there is a little room, and a line.</param>
        protected void Lay(string name, int[] cells, int[] columns, HashSet<int> gaps)
        {
            _rows = new PanelRows(cells, columns);
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(transform, false);
            _canvas = InkUi.Screen(root, Order);
            _group = InkUi.Child<CanvasGroup>("Panel", root.transform);
            float high = cells.Length * RowStep + gaps.Count * GroupGap + 2f * Margin;
            InkUi.Place(_group, _opener.PlayerIndex % 2 == 0 ? -Aside : Aside, 0f, Wide, high);
            Image ink = InkUi.Child<Image>("Ink", _group.transform);
            ink.color = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.86f);
            ink.raycastTarget = false;
            InkUi.Stretch(ink);

            EchoGlyphs glyphs = EchoGlyphs.Load();
            float y = high * 0.5f - Margin - RowStep * 0.5f;
            for (int row = 0, index = 0; row < cells.Length; row++)
            {
                if (gaps.Contains(row))
                {
                    InkUi.Picture("Rule", _group.transform, glyphs.Rule, new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.45f), 0f, y + RowStep * 0.5f - GroupGap * 0.5f, Wide - 90f, 12f);
                    y -= GroupGap;
                }

                for (int column = 0; column < cells[row]; column++, index++)
                {
                    float width = (Wide - 2f * Margin) / columns[row] - 8f;
                    var cell = new Cell { Root = InkUi.Child<RectTransform>($"Cell {index}", _group.transform) };
                    InkUi.Place(cell.Root, (_rows.Across(row, column) - 0.5f) * (Wide - 2f * Margin), y, width, CellHeight);
                    cell.Board = InkUi.Picture("Board", cell.Root, glyphs.Board, Color.clear, 0f, 0f, width, CellHeight);
                    Fill(cell, index, width);
                    _cells.Add(cell);
                }

                y -= RowStep;
            }
        }

        protected void FillBack(Cell cell, float width)
        {
            cell.Words = SymbolNames.Write(cell.Root, "Back", InkUi.Cream, 0f, 0f, width - 14f, 25);
            cell.Press = () =>
            {
                MenuUi.PlayBackSfx();
                Close();
            };
        }

        void Present()
        {
            _group.alpha = Mathf.Clamp01(_time / ComeTime);
            Color own = PracticeCheer.ColourOf(_opener.PlayerIndex);
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell cell = _cells[i];
                bool on = i == Cursor, chosen = IsChosen(i);
                Color board = on ? own : InkUi.Cream;
                board.a = on ? 0.62f : chosen ? 0.24f : 0.07f;
                cell.Board.color = board;
                cell.Words.color = chosen ? InkUi.Gold : InkUi.Cream;
                cell.SinceRefused += Time.deltaTime;
                float left = Mathf.Clamp01(1f - cell.SinceRefused / ShakeTime);
                // Never the sine of endlessly long ago: that is no number, and the board wouldn't be drawn at all.
                cell.Board.rectTransform.anchoredPosition = new Vector2(left > 0f ? Mathf.Sin(cell.SinceRefused * 60f) * 7f * left : 0f, 0f);
            }
        }
    }
}
