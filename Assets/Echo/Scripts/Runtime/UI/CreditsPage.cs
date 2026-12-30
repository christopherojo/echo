using System.Collections.Generic;
using Echo.Audio;
using Echo.Capital;
using Echo.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The credits after the last page: the game's name, who did what, and thanks to whoever played. They go up and end by themselves,
    /// in the time of their own music, and beside them the story passes once more, with everybody they met, in pictures
    /// (<see cref="CreditsReel"/>). At the thanks stand the two who did it. After an ending that ends in black they begin in the dark and in
    /// silence, and in their middle a green shoot breaks through the names (<see cref="ShootDrawing"/>); from there on they are green.
    /// </summary>
    public sealed class CreditsPage : MonoBehaviour
    {
        const string Folder = "CreditsReel/";

        const float Fade = 0.7f;

        /// <summary>If nothing is told in the middle, the dark turns green within this time (s).</summary>
        const float Greens = 2.4f;

        /// <summary>The names keep this to both sides of the middle; the pictures begin there.</summary>
        const float Inner = 280f;
        const float Border = 24f;
        const float Widest = 760f;

        /// <summary>How many pictures are fetched before their time.</summary>
        const int Ahead = 3;

        /// <summary>The shoot breaks through the name nearest to this height, and stands so much higher in the end (px).</summary>
        const float ShootMiddle = 45f, ShootAbove = 213f;

        /// <summary>It comes from below here if there is no gap in the names (px).</summary>
        const float ShootBelow = -620f;

        /// <summary>What did a thing, in the dark and on green.</summary>
        const float RoleSeen = 0.66f, RoleOnGreen = 0.92f;

        /// <summary>Plants and houses begin to grow once their name has come up to here (px).</summary>
        const float GrowsFrom = -470f;

        /// <summary>Further from the middle than this nothing is on the screen, whatever its shape (px).</summary>
        const float Outside = 900f;

        /// <summary>The black in which those endings end.</summary>
        static readonly Color Black = new Color(0.027f, 0.02f, 0.047f);
        static readonly Color GreenHigh = new Color(0.4f, 0.62f, 0.3f), GreenLow = new Color(0.1f, 0.3f, 0.19f), Sun = new Color(1f, 0.93f, 0.6f);

        /// <summary>How high the pictures come, in turn. The last of an ending comes high: the thanks are already on their way up.</summary>
        static readonly float[] Heights = { 120f, 150f, -150f, -110f, 30f, -30f };

        /// <summary>One line of the page.</summary>
        sealed class Written
        {
            public PenText Text;
            public float Y;
            public bool IsName;
            public bool IsHeading;
            public bool IsRole;
            public CrackedLine Cracked;
            public InkDrawing Growth;
            public float Grown;
        }

        readonly List<Written> _lines = new List<Written>();
        readonly Dictionary<int, Texture2D[]> _there = new Dictionary<int, Texture2D[]>();
        readonly List<(CreditsFlash Flash, Texture2D[] Picture)> _up = new List<(CreditsFlash, Texture2D[])>();
        CreditsConfig _config;
        CanvasGroup _group;
        RectTransform _beside;
        RectTransform _column;
        CreditsReel _reel;
        CreditsCourse _course;
        Ending _ending;
        ShootDrawing _shoot;
        InkDrawing _shootDrawing;
        CanvasGroup _green;
        CreditsFlash _two;
        Texture2D[] _twoPicture;
        ResourceRequest _asked;
        Texture2D[] _coming;
        int _part;
        int _fetch;
        int _came;
        bool _sealed;
        int _left;
        float _long;
        float _time;
        float _turning = -1f;
        float _shootFrom;
        bool _broken;

        /// <summary>The thanks have stood until the music is over.</summary>
        public bool AtEnd => _course.AtEnd;

        /// <summary>Where they are: whether the shoot is still to come, and whether it has come and waits for what is told now.</summary>
        public CreditsCourse Course => _course;

        /// <summary>Every picture has been fetched that will be needed.</summary>
        public bool HasAll => _sealed || _twoPicture != null;

        /// <summary>How many pictures are up beside the names.</summary>
        public int PicturesUp => _up.Count;

        /// <param name="ending">How the journey ended (<see cref="Endings.Of"/>).</param>
        /// <param name="left">Who is in the pictures of that ending (<see cref="StoryCast.AtTheEnd"/>).</param>
        public static CreditsPage Create(Transform parent, CreditsConfig config, Ending ending, int left)
        {
            CreditsPage page = InkUi.Child<CreditsPage>("Credits", parent);
            InkUi.Stretch(page);
            page._config = config;
            page._ending = ending;
            page._left = left;
            bool dark = ending.EndsInBlack;
            page._course = new CreditsCourse(dark ? config.ShootAt : (float?)null, config.ThanksAt, config.Length);
            page._reel = new CreditsReel(config.Reel, ending.Page, config.ThanksAt, dark ? config.ShootAt + 2f : 0f);
            page._group = page.gameObject.AddComponent<CanvasGroup>();
            page._group.blocksRaycasts = false;
            page._group.alpha = 0f;
            Image ground = InkUi.Child<Image>("Dark", page.transform);
            ground.color = dark ? Black : new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.93f);
            ground.raycastTarget = false;
            InkUi.Stretch(ground);
            page._beside = InkUi.Child<RectTransform>("Pictures", page.transform);
            InkUi.Stretch(page._beside);
            page._column = InkUi.Child<RectTransform>("Column", page.transform);
            InkUi.Place(page._column, 0f, 0f, 0f, 0f);
            page.Write();
            SoundPlayer.ClearForCredits(CreditsCourse.Before * 0.9f);
            return page;
        }

        void Write()
        {
            EchoGlyphs glyphs = EchoGlyphs.Load();
            float y = 60f;
            if (glyphs.Title != null)
            {
                Color echo = InkUi.Gold;
                echo.a = 0.5f;
                InkUi.Picture("Title Echo", _column, glyphs.TitleEcho, echo, 14f, y - 10f, 920f, 260f);
                InkUi.Picture("Title", _column, glyphs.Title, InkUi.Cream, 0f, y, 920f, 260f);
            }
            else
            {
                Line("Echo", ref y, 120, InkUi.Cream, 0f);
            }

            y -= 200f;
            Color role = InkUi.Cream;
            role.a = RoleSeen;
            foreach (Department department in _config.Departments)
            {
                bool first = string.IsNullOrEmpty(department.Name);
                if (!first)
                {
                    InkUi.Picture("Twig", _column, glyphs.Twig, InkUi.Gold, 0f, y - 6f, 300f, 74f);
                    y -= 72f;
                    Line(department.Name, ref y, 50, InkUi.Gold, 24f).IsHeading = true;
                }

                // What they did, and under it their names.
                foreach (Credit credit in department.Credits)
                {
                    Line(credit.Role, ref y, first ? 40 : 30, first ? InkUi.Gold : role, first ? 10f : 4f).IsRole = !first;
                    foreach (string name in credit.Names)
                    {
                        Line(name, ref y, first ? 78 : 44, InkUi.Cream, first ? 14f : 0f).IsName = true;
                    }

                    y -= 20f;
                }

                y -= 50f;
            }

            // The last names are off the screen by the time the thanks come to stand under the picture of the two.
            y -= 700f;
            _long = Mathf.Max(0f, -y - 110f);
            Line(_config.Fans, ref y, 84, InkUi.Gold, 30f);
            foreach (string more in _config.FansMore)
            {
                Line(more, ref y, 38, InkUi.Cream, 12f);
            }
        }

        Written Line(string words, ref float y, int size, Color color, float gap)
        {
            var written = new Written { Y = y };
            if (string.IsNullOrWhiteSpace(words))
            {
                return written;
            }

            written.Text = PenText.Create("Line", _column, words, size, TextAnchor.MiddleCenter, color);
            InkUi.Place(written.Text, 0f, y, 1600f, size * 1.2f);
            _lines.Add(written);
            y -= size * 1.2f + gap;
            return written;
        }

        /// <summary>Somebody wants it to go faster for a while.</summary>
        public void Hurry() => _course.Hurry();

        /// <summary>The second half: green, and at every name something grows.</summary>
        /// <param name="covered">A page lies over it now, so that nobody sees the dark turn green.</param>
        public void GoOn(bool covered)
        {
            if (_course.IsPastShoot)
            {
                return;
            }

            _course.GoOn();
            if (_course.Music < 0f)
            {
                SoundPlayer.EndCredits(CreditsCourse.Before * 0.5f);
            }

            _turning = covered ? Greens : 0f;
            _green = InkUi.Child<CanvasGroup>("Green", transform);
            InkUi.Stretch(_green);
            _green.transform.SetSiblingIndex(1);
            _green.alpha = 0f;
            InkDrawing meadow = InkDrawing.Create("Meadow", _green.transform, 0f, 0f);
            meadow.Mesh.Shape(GreenLow, GreenHigh, new Vector2(-1300f, -Outside), new Vector2(1300f, -Outside), new Vector2(1300f, Outside), new Vector2(-1300f, Outside));
            Color sun = Sun;
            sun.a = 0.3f;
            InkUi.Picture("Sun", _green.transform, EchoGlyphs.Load().Glow, sun, -420f, 420f, 2300f, 1700f);
        }

        /// <summary>From now on nothing is fetched or put away: the next scene is waiting at the door, and asking for anything else would stop the game.</summary>
        public void Seal() => _sealed = true;

        /// <param name="fade">0 to 1: the page goes again.</param>
        public void Tick(float deltaTime, float fade = 0f)
        {
            _time += deltaTime;
            _course.Tick(deltaTime);
            if (_course.MusicBegins)
            {
                SoundPlayer.PlayCredits();
            }

            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, Fade)) * (1f - InkUi.InOut(fade));
            float way = CreditsReel.Way(InkUi.Part(_course.Clock, _config.Stand, _config.ThanksAt - _config.Stand));
            _column.anchoredPosition = new Vector2(0f, way * _long);
            Fetch();
            if (_course.Shoot > 0f)
            {
                Break();
            }

            if (_course.IsPastShoot)
            {
                Show(deltaTime);
            }

            if (_green != null)
            {
                _turning += deltaTime;
                Grow(deltaTime);
            }
        }

        /// <summary>The shoot comes up through the lines, and they break.</summary>
        void Break()
        {
            float up = _column.anchoredPosition.y;
            if (_shoot == null)
            {
                Plant(up);
            }

            // It goes up with the names, and once it is off the screen nothing of it is drawn any more.
            bool seen = up + _shootDrawing.rectTransform.anchoredPosition.y + _shootFrom < Outside;
            _shootDrawing.enabled = seen;
            if (!seen)
            {
                return;
            }

            float time = _course.Shoot;
            _shoot.Draw(_shootDrawing.Mesh, time, time);
            _shootDrawing.SetVerticesDirty();
            float tremble = ShootDrawing.Press(time);
            foreach (Written line in _lines)
            {
                if (line.Cracked != null)
                {
                    float y = line.Y - _shootDrawing.rectTransform.anchoredPosition.y;
                    line.Cracked.Push(_shoot.Push(y, time));
                    line.Cracked.rectTransform.anchoredPosition = new Vector2(_shoot.IsName(y) ? tremble * 1.6f * Mathf.Sin(time * 71f) : 0f, line.Y);
                }
            }

            if (!_broken && time >= ShootDrawing.Breaks)
            {
                _broken = true;
                SoundPlayer.PlayCue(lib => lib.ShieldCrack, volume: 0.4f, pitchJitter: 0f, cooldown: 0f);
            }
        }

        void Plant(float up)
        {
            Written name = null;
            _shootFrom = ShootBelow - 100f;
            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                float y = up + _lines[i].Y;
                if (_lines[i].IsName && (name == null || Mathf.Abs(y - ShootMiddle) < Mathf.Abs(up + name.Y - ShootMiddle)))
                {
                    name = _lines[i];
                }

                // Out of the gap over the next heading.
                if (_lines[i].IsHeading && y < ShootBelow - 130f)
                {
                    _shootFrom = y + 130f;
                }
            }

            float middle = name != null ? up + name.Y : ShootMiddle;
            _shoot = new ShootDrawing(_shootFrom, middle, middle + ShootAbove);
            _shootDrawing = InkDrawing.Create("Shoot", _column, 0f, -up);
            foreach (Written line in _lines)
            {
                float y = up + line.Y;
                if (y > _shootFrom && y < middle + ShootAbove + 40f)
                {
                    line.Cracked = CrackedLine.Instead(line.Text, _shoot.XAt(y));
                }
            }

            SoundPlayer.PlayCue(lib => lib.WoodLash, volume: 0.3f, pitchJitter: 0f, cooldown: 0f);
        }

        /// <summary>The dark is green, and beside every name that comes up now a plant grows, or a house.</summary>
        void Grow(float deltaTime)
        {
            float green = InkUi.InOut(InkUi.Part(_turning, 0f, Greens));
            _green.alpha = green;
            float up = _column.anchoredPosition.y;
            int number = 0;
            for (int i = 0; i < _lines.Count; i++)
            {
                Written line = _lines[i];
                float y = up + line.Y;
                if (line.IsRole)
                {
                    Graphic text = line.Cracked != null ? line.Cracked : (Graphic)line.Text;
                    InkUi.Fade(text, Mathf.Lerp(RoleSeen, RoleOnGreen, green));
                }

                if (!line.IsName || line.Y - _shootDrawing.rectTransform.anchoredPosition.y > _shootFrom)
                {
                    continue;
                }

                number++;
                bool seen = y > GrowsFrom && y < Outside;
                if (line.Growth == null)
                {
                    if (!seen)
                    {
                        continue;
                    }

                    float size = line.Text.fontSize * CrackedLetters.CellOfSize;
                    line.Growth = InkDrawing.Create("Growth", _column, Hand(number) * (HalfOf(i) + 4f), line.Y - Handwriting.Capital * 0.5f * size);
                    // Behind the words: they stay legible whatever grows there.
                    line.Growth.transform.SetAsFirstSibling();
                }

                line.Growth.enabled = seen;
                if (seen)
                {
                    line.Grown += deltaTime;
                    line.Growth.Mesh.Clear();
                    NameGrowth.Draw(line.Growth.Mesh, _ending.Grows, number, Hand(number), line.Grown, _time);
                    line.Growth.SetVerticesDirty();
                }
            }
        }

        static float Hand(int number) => number % 2 == 0 ? -1f : 1f;

        /// <summary>Half as wide as a name and what stands close over it: what grows beside it needs that place too.</summary>
        float HalfOf(int index)
        {
            float wide = 0f;
            for (int i = index; i >= 0 && _lines[i].Y - _lines[index].Y < 80f; i--)
            {
                wide = Mathf.Max(wide, _lines[i].Text.preferredWidth * 0.5f);
            }

            return wide;
        }

        void Show(float deltaTime)
        {
            for (int i = _up.Count - 1; i >= 0; i--)
            {
                _up[i].Flash.Tick(deltaTime);
                if (_up[i].Flash.IsOver)
                {
                    Destroy(_up[i].Flash.gameObject);
                    PutAway(_up[i].Picture);
                    _up.RemoveAt(i);
                }
            }

            int before = _reel.Next;
            int now = _reel.Tick(deltaTime, _course.Clock, _there.ContainsKey);
            if (now >= 0)
            {
                for (int i = before; i < now; i++)
                {
                    PutAway(_there[i]);
                    _there.Remove(i);
                }

                Texture2D[] picture = _there[now];
                _there.Remove(now);
                if (picture[0] != null)
                {
                    float room = Mathf.Max(960f, ((RectTransform)transform).rect.width * 0.5f) - Inner - Border;
                    var at = new Vector2(_reel.Side * (Inner + room * 0.5f), Heights[_came++ % Heights.Length]);
                    _up.Add((CreditsFlash.Create(_beside, picture, _config.Paint, at, Mathf.Min(room, Widest), _reel.Side, _reel.Stay(now), LeftIn(_reel.Pictures[now])), picture));
                }
            }

            if (_course.Clock < _config.ThanksAt)
            {
                return;
            }

            if (_two != null)
            {
                _two.Tick(deltaTime);
            }
            else if (_twoPicture != null && _twoPicture[0] != null && _reel.IsQuiet && LeftInPicture(WhoIsLeft.Only) == 0)
            {
                _two = CreditsFlash.Create(_beside, _twoPicture, _config.Paint, new Vector2(0f, 248f), 720f, 0, float.PositiveInfinity, WhoIsLeft.Only);
            }
        }

        /// <summary>One picture after the other comes into memory, shortly before its time; the last is that of the two.</summary>
        void Fetch()
        {
            if (HasAll || (_asked != null && !_asked.isDone))
            {
                return;
            }

            if (_asked != null)
            {
                _coming[_part++] = _asked.asset as Texture2D;
                _asked = null;
                if (_part < _coming.Length && WithCloaks(_fetch))
                {
                    _asked = Resources.LoadAsync<Texture2D>($"{Folder}{NameOf(_fetch)}_{_part}");
                    return;
                }

                if (_fetch < _reel.Pictures.Count)
                {
                    _there[_fetch++] = _coming;
                }
                else
                {
                    _twoPicture = _coming;
                    return;
                }
            }

            if (_course.Clock >= _config.ThanksAt)
            {
                _fetch = _reel.Pictures.Count;
            }

            if (_fetch < _reel.Pictures.Count && _fetch > _reel.Next + Ahead)
            {
                return;
            }

            _part = 0;
            _coming = new Texture2D[3];
            _asked = Resources.LoadAsync<Texture2D>(Folder + NameOf(_fetch));
        }

        string NameOf(int index)
        {
            if (index >= _reel.Pictures.Count)
            {
                return _config.Two;
            }

            ReelPicture picture = _reel.Pictures[index];
            int left = LeftInPicture(_left);
            return picture.Alone && left != 0 ? $"{picture.Picture}_alone{left}" : picture.Picture;
        }

        /// <summary>In the pictures of the ending is who is in it; in those of the way there the two of the story, as on its pages.</summary>
        int LeftIn(ReelPicture picture) => picture.Alone ? _left : WhoIsLeft.Only;

        /// <summary>The pictures are of two. 0: both places are taken; 1 or 2: only that one.</summary>
        static int LeftInPicture(int left)
        {
            int[] cast = StoryCast.Of(StoryCast.Usual, left, 0);
            return cast[0] >= 0 && cast[1] >= 0 ? 0 : cast[0] >= 0 ? 1 : 2;
        }

        bool WithCloaks(int index) => index >= _reel.Pictures.Count || _reel.Pictures[index].Cloaks;

        void PutAway(Texture2D[] picture)
        {
            if (_sealed)
            {
                return;
            }

            foreach (Texture2D part in picture)
            {
                if (part != null)
                {
                    Resources.UnloadAsset(part);
                }
            }
        }
    }
}
