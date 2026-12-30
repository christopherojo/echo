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
    /// The panel with which one calls foes and bosses into the ring. Whoever strikes the stone at the ring's edge opens it on their side
    /// of the screen and steers it alone, with whatever they play with: stick, keys or mouse. The others go on playing. It stays open
    /// after a foe was called, and shuts once a boss comes.
    /// </summary>
    public sealed class CallPanel : MonoBehaviour
    {
        /// <summary>Over the game's own signs, under every page and the pause menu.</summary>
        const int Order = 47;

        /// <summary>It hears nothing at first, or the blow that opened it would choose something (s).</summary>
        const float Deaf = 0.25f;
        const float Wide = 640f, Aside = 616f, RowStep = 47f, CellHeight = 42f, GroupGap = 18f, Margin = 22f, ComeTime = 0.18f;
        const float GlowReach = 6f, ShakeTime = 0.3f, StickRests = 0.35f;
        const int Columns = 3, MostAtOnce = 5;

        static readonly string[] Tools = { "Send away", "Fill echoes", "All whole" };

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] RingCaller _ring;

        [Tooltip("At the ring's edge; a blow of one's own blade opens the panel.")]
        [SerializeField] StrikePlate _stone;

        sealed class Cell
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
        int _count = 1;

        public bool IsOpen => _opener != null;

        /// <summary>Whose it is while it is open; -1 otherwise.</summary>
        public int Opener => IsOpen ? _opener.PlayerIndex : -1;

        /// <summary>The cell they are on.</summary>
        public int Cursor { get; private set; }

        /// <summary>How many come at one press.</summary>
        public int Count => _count;

        public Vector3 StoneAt => _stone.transform.position;

        /// <summary>For tests: where things stand on it, counted from the top left.</summary>
        public int CellOfFoe(int foe) => MostAtOnce + foe;
        public int CellOfBoss(int boss) => MostAtOnce + _ring.Foes.Count + boss;
        public int CellOfTool(int tool) => MostAtOnce + _ring.Foes.Count + _ring.Bosses.Count + tool;

        void Awake()
        {
            _glow = new StrikeGlow(transform, _stone.GetComponentsInChildren<Renderer>(), ShardBurst.DefaultMaterial);
            _stone.Struck += OnStone;
        }

        void OnDestroy()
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
            _stickRested = false;
            Cursor = _count - 1;
            Draw();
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
            _cells.Clear();
            Destroy(_canvas.gameObject);
        }

        void LetGo()
        {
            if (_letGo != null && _letGo.InputSource != null && !StageTravel.IsTravelling)
            {
                _letGo.InputSource.Scripted = null;
            }

            _letGo = null;
        }

        void Update()
        {
            LetGo();
            bool near = !IsOpen && PracticeNear.Anybody(_joinManager, _stone.transform.position, GlowReach);
            _glow.Tick(Time.deltaTime, near, _stone.transform.position + Vector3.up, 0f, hurry: false);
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
            if (step != Vector2Int.zero)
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
            if (!clicks && mouse.delta.ReadValue().sqrMagnitude < 0.01f)
            {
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

        void Answer(bool taken)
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

        void Choose(int count)
        {
            _count = count;
            Answer(true);
        }

        void CallBoss(int boss)
        {
            Answer(true);
            Close();
            _ring.CallBoss(boss);
        }

        void Use(int tool)
        {
            Answer(true);
            switch (tool)
            {
                case 0:
                    _ring.SendAway();
                    break;
                case 1:
                    _ring.FillEchoes();
                    break;
                default:
                    _ring.MakeWhole();
                    break;
            }
        }

        // ---- What stands on it -------------------------------------------------------------------------------------------

        void Draw()
        {
            int foes = _ring.Foes.Count, bosses = _ring.Bosses.Count;
            var cells = new List<int> { MostAtOnce };
            var columns = new List<int> { MostAtOnce };
            var gaps = new HashSet<int>();
            AddRows(cells, columns, gaps, foes);
            AddRows(cells, columns, gaps, bosses);
            AddRows(cells, columns, gaps, Tools.Length);
            gaps.Add(cells.Count);
            cells.Add(1);
            columns.Add(1);
            _rows = new PanelRows(cells.ToArray(), columns.ToArray());

            var root = new GameObject("Call Panel", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            _canvas = InkUi.Screen(root, Order);
            _group = InkUi.Child<CanvasGroup>("Panel", root.transform);
            float high = cells.Count * RowStep + gaps.Count * GroupGap + 2f * Margin;
            InkUi.Place(_group, _opener.PlayerIndex % 2 == 0 ? -Aside : Aside, 0f, Wide, high);
            Image ink = InkUi.Child<Image>("Ink", _group.transform);
            ink.color = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.86f);
            ink.raycastTarget = false;
            InkUi.Stretch(ink);

            EchoGlyphs glyphs = EchoGlyphs.Load();
            float y = high * 0.5f - Margin - RowStep * 0.5f;
            for (int row = 0, cell = 0; row < cells.Count; row++)
            {
                if (gaps.Contains(row))
                {
                    InkUi.Picture("Rule", _group.transform, glyphs.Rule, new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.45f), 0f, y + RowStep * 0.5f - GroupGap * 0.5f, Wide - 90f, 12f);
                    y -= GroupGap;
                }

                for (int column = 0; column < cells[row]; column++, cell++)
                {
                    float width = (Wide - 2f * Margin) / columns[row];
                    AddCell(glyphs, cell, (_rows.Across(row, column) - 0.5f) * (Wide - 2f * Margin), y, width - 8f);
                }

                y -= RowStep;
            }

            Present();
        }

        static void AddRows(List<int> cells, List<int> columns, HashSet<int> gaps, int count)
        {
            if (count > 0)
            {
                gaps.Add(cells.Count);
            }

            for (int left = count; left > 0; left -= Columns)
            {
                cells.Add(Mathf.Min(left, Columns));
                columns.Add(Columns);
            }
        }

        void AddCell(EchoGlyphs glyphs, int index, float x, float y, float width)
        {
            var cell = new Cell { Root = InkUi.Child<RectTransform>($"Cell {index}", _group.transform) };
            InkUi.Place(cell.Root, x, y, width, CellHeight);
            cell.Board = InkUi.Picture("Board", cell.Root, glyphs.Board, Color.clear, 0f, 0f, width, CellHeight);
            int foe = index - MostAtOnce, boss = foe - _ring.Foes.Count, tool = boss - _ring.Bosses.Count;
            if (foe < 0)
            {
                var number = new TimeNumerals(cell.Root, "Number", 28f);
                number.ShowNumber(index + 1, InkUi.Cream);
                cell.Words = number.Root.GetComponentInChildren<NumeralGraphic>();
                cell.Press = () => Choose(index + 1);
            }
            else
            {
                string words = boss < 0 ? _ring.Foes[foe].Name : tool < 0 ? _ring.Bosses[boss].Title : tool < Tools.Length ? Tools[tool] : "Back";
                cell.Words = SymbolNames.Write(cell.Root, words, InkUi.Cream, 0f, 0f, width - 14f, 25);
                cell.Press = boss < 0 ? () => Answer(_ring.CallFoe(foe, _count) > 0)
                    : tool < 0 ? () => CallBoss(boss)
                    : tool < Tools.Length ? () => Use(tool)
                    : (Action)(() =>
                    {
                        MenuUi.PlayBackSfx();
                        Close();
                    });
            }

            _cells.Add(cell);
        }

        void Present()
        {
            _group.alpha = Mathf.Clamp01(_time / ComeTime);
            Color own = PracticeCheer.ColourOf(_opener.PlayerIndex);
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell cell = _cells[i];
                bool on = i == Cursor, chosen = i == _count - 1;
                Color board = on ? own : InkUi.Cream;
                board.a = on ? 0.62f : chosen ? 0.24f : 0.07f;
                cell.Board.color = board;
                cell.Words.color = chosen ? InkUi.Gold : InkUi.Cream;
                cell.SinceRefused += Time.deltaTime;
                float left = Mathf.Clamp01(1f - cell.SinceRefused / ShakeTime);
                cell.Board.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(cell.SinceRefused * 60f) * 7f * left, 0f);
            }
        }
    }
}
