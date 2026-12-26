using System.Collections.Generic;
using Echo.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The credits after the last page: the game's name, who did what, and thanks to whoever played. They go up and end by themselves,
    /// in the time of their own music, and beside them the story passes once more, with everybody they met, in pictures
    /// (<see cref="CreditsReel"/>). At the thanks stand the two who did it.
    /// </summary>
    public sealed class CreditsPage : MonoBehaviour
    {
        const string Folder = "CreditsReel/";

        /// <summary>Silence before the first note (s); the page's clock is that of the music.</summary>
        const float Before = 1f;
        const float Fade = 0.7f;

        /// <summary>A press makes the page go this much faster, for so long (s).</summary>
        const float Faster = 4f;
        const float FasterFor = 2.5f;

        /// <summary>However fast they went: so long the thanks stand (s).</summary>
        const float ThanksAtLeast = 5f;

        /// <summary>The names keep this to both sides of the middle; the pictures begin there.</summary>
        const float Inner = 280f;
        const float Border = 24f;
        const float Widest = 760f;

        /// <summary>How many pictures are fetched before their time.</summary>
        const int Ahead = 3;

        /// <summary>How high the pictures come, in turn. The last of an ending comes high: the thanks are already on their way up.</summary>
        static readonly float[] Heights = { 120f, 150f, -150f, -110f, 30f, -30f };

        readonly Dictionary<int, Texture2D[]> _there = new Dictionary<int, Texture2D[]>();
        readonly List<(CreditsFlash Flash, Texture2D[] Picture)> _up = new List<(CreditsFlash, Texture2D[])>();
        CreditsConfig _config;
        CanvasGroup _group;
        RectTransform _beside;
        RectTransform _column;
        CreditsReel _reel;
        CreditsFlash _two;
        Texture2D[] _twoPicture;
        ResourceRequest _asked;
        Texture2D[] _coming;
        int _part;
        int _fetch;
        int _came;
        bool _sealed;
        bool _playing;
        float _long;
        float _time;
        float _clock = -Before;
        float _pace = 1f;
        float _faster;
        float _thanked;

        /// <summary>The thanks have stood until the music is over.</summary>
        public bool AtEnd => _clock >= _config.Length && _thanked >= ThanksAtLeast;

        /// <summary>Every picture has been fetched that will be needed.</summary>
        public bool HasAll => _sealed || _twoPicture != null;

        /// <summary>How many pictures are up beside the names.</summary>
        public int PicturesUp => _up.Count;

        /// <param name="ending">The story page that ended the journey (optional).</param>
        public static CreditsPage Create(Transform parent, CreditsConfig config, string ending)
        {
            CreditsPage page = InkUi.Child<CreditsPage>("Credits", parent);
            InkUi.Stretch(page);
            page._config = config;
            page._reel = new CreditsReel(config.Reel, ending, config.ThanksAt);
            page._group = page.gameObject.AddComponent<CanvasGroup>();
            page._group.blocksRaycasts = false;
            page._group.alpha = 0f;
            Image dark = InkUi.Child<Image>("Dark", page.transform);
            dark.color = new Color(InkUi.Night.r, InkUi.Night.g, InkUi.Night.b, 0.93f);
            dark.raycastTarget = false;
            InkUi.Stretch(dark);
            page._beside = InkUi.Child<RectTransform>("Pictures", page.transform);
            InkUi.Stretch(page._beside);
            page._column = InkUi.Child<RectTransform>("Column", page.transform);
            InkUi.Place(page._column, 0f, 0f, 0f, 0f);
            page.Write();
            SoundPlayer.ClearForCredits(Before * 0.9f);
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
            role.a = 0.66f;
            foreach (Department department in _config.Departments)
            {
                bool first = string.IsNullOrEmpty(department.Name);
                if (!first)
                {
                    InkUi.Picture("Twig", _column, glyphs.Twig, InkUi.Gold, 0f, y - 6f, 300f, 74f);
                    y -= 72f;
                    Line(department.Name, ref y, 50, InkUi.Gold, 24f);
                }

                // What they did, and under it their names.
                foreach (Credit credit in department.Credits)
                {
                    Line(credit.Role, ref y, first ? 40 : 30, first ? InkUi.Gold : role, first ? 10f : 4f);
                    foreach (string name in credit.Names)
                    {
                        Line(name, ref y, first ? 78 : 44, InkUi.Cream, first ? 14f : 0f);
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

        void Line(string words, ref float y, int size, Color color, float gap)
        {
            if (string.IsNullOrWhiteSpace(words))
            {
                return;
            }

            PenText line = PenText.Create("Line", _column, words, size, TextAnchor.MiddleCenter, color);
            InkUi.Place(line, 0f, y, 1600f, size * 1.2f);
            y -= size * 1.2f + gap;
        }

        /// <summary>Somebody wants it to go faster for a while.</summary>
        public void Hurry() => _faster = FasterFor;

        /// <summary>From now on nothing is fetched or put away: the next scene is waiting at the door, and asking for anything else would stop the game.</summary>
        public void Seal() => _sealed = true;

        /// <param name="fade">0 to 1: the page goes again.</param>
        public void Tick(float deltaTime, float fade = 0f)
        {
            _time += deltaTime;
            _faster -= deltaTime;
            _pace = Mathf.MoveTowards(_pace, _faster > 0f ? Faster : 1f, deltaTime * 8f);
            _clock += deltaTime * (_clock < 0f ? 1f : _pace);
            if (!_playing && _clock >= 0f)
            {
                _playing = true;
                SoundPlayer.PlayCredits();
            }

            _group.alpha = InkUi.InOut(InkUi.Part(_time, 0f, Fade)) * (1f - InkUi.InOut(fade));
            float way = CreditsReel.Way(InkUi.Part(_clock, _config.Stand, _config.ThanksAt - _config.Stand));
            _column.anchoredPosition = new Vector2(0f, way * _long);
            Fetch();
            Show(deltaTime);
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
            int now = _reel.Tick(deltaTime, _clock, _there.ContainsKey);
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
                    _up.Add((CreditsFlash.Create(_beside, picture, _config.Paint, at, Mathf.Min(room, Widest), _reel.Side, _reel.Stay(now)), picture));
                }
            }

            if (_clock < _config.ThanksAt)
            {
                return;
            }

            _thanked += deltaTime;
            if (_two != null)
            {
                _two.Tick(deltaTime);
            }
            else if (_twoPicture != null && _twoPicture[0] != null && _reel.IsQuiet && Capital.WhoIsLeft.Only == 0)
            {
                _two = CreditsFlash.Create(_beside, _twoPicture, _config.Paint, new Vector2(0f, 248f), 720f, 0, float.PositiveInfinity);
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

            if (_clock >= _config.ThanksAt)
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
            return picture.Alone && Capital.WhoIsLeft.Only != 0 ? $"{picture.Picture}_alone{Capital.WhoIsLeft.Only}" : picture.Picture;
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
