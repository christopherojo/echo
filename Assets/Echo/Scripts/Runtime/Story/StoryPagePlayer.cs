using System.Collections.Generic;
using Echo.Audio;
using Echo.Capital;
using Echo.Menus;
using Echo.Session;
using Echo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.Story
{
    /// <summary>
    /// Shows a stage's comic pages: every panel comes in its own way, its layers move against each other and then keep
    /// drifting a little, until the page is turned. When things come is <see cref="StoryClock"/>'s business.
    /// </summary>
    public sealed class StoryPagePlayer : MonoBehaviour
    {
        const float Wide = 1920f;
        const float High = 1080f;

        // A little smaller than the screen and lifted, so that the buttons have the dark margin below it to themselves.
        const float PageScale = 0.92f;
        const float PageLift = 30f;

        // How strongly the chosen colour lies on the painted cloth (CLOTH in book.py, which shows the same).
        const float Cloth = 0.72f;

        sealed class Cut
        {
            public StoryPageConfig.Panel Config;
            public RectTransform Place;
            public CanvasGroup Group;
            public StoryCut[] Layers;
            public StoryInk Ink;
            public StoryCut Flash;
            public bool Came;
        }

        readonly List<Cut[]> _pages = new List<Cut[]>();
        readonly List<CanvasGroup> _pageGroups = new List<CanvasGroup>();
        readonly List<SoundHandle> _sounds = new List<SoundHandle>();
        StoryPageConfig _config;
        CanvasGroup _group;
        int _players;
        int _left;
        float _time;

        public StoryClock Clock { get; private set; }

        /// <summary>Panels to be seen now.</summary>
        public int Shown => Clock.Shown;

        /// <param name="players">How many play: a third and a fourth figure of a picture are only there if they do. 0: only the two of the story.</param>
        /// <param name="left">Who is in the pictures, as <see cref="WhoIsLeft.Only"/>; null: just that.</param>
        public static StoryPagePlayer Create(Transform parent, StoryPageConfig config, int players = 0, int? left = null)
        {
            StoryPagePlayer player = InkUi.Child<StoryPagePlayer>("Story Page", parent);
            InkUi.Stretch(player);
            player._players = players;
            player._left = left ?? WhoIsLeft.Only;
            player.Build(config);
            return player;
        }

        void Build(StoryPageConfig config)
        {
            _config = config;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Image paper = InkUi.Child<Image>("Paper", transform);
            paper.color = config.Paper;
            paper.raycastTarget = false;
            InkUi.Stretch(paper);

            var seconds = new float[config.Pages.Length][];
            var asks = new bool[config.Pages.Length][];
            for (int p = 0; p < config.Pages.Length; p++)
            {
                StoryPageConfig.Panel[] panels = config.Pages[p].Panels;
                seconds[p] = new float[panels.Length];
                asks[p] = new bool[panels.Length];
                CanvasGroup page = InkUi.Child<CanvasGroup>($"Page {p + 1}", transform);
                InkUi.Place(page, 0f, PageLift, Wide, High).localScale = new Vector3(PageScale, PageScale, 1f);
                page.gameObject.SetActive(p == 0);
                var cuts = new Cut[panels.Length];
                for (int i = 0; i < panels.Length; i++)
                {
                    seconds[p][i] = panels[i].Seconds;
                    asks[p][i] = panels[i].Asks;
                    cuts[i] = Build(page.transform, panels[i], i);
                }

                _pages.Add(cuts);
                _pageGroups.Add(page);
            }

            Clock = new StoryClock(seconds, config.Stand, config.Turn, asks, config.Patience);
        }

        Cut Build(Transform page, StoryPageConfig.Panel panel, int index)
        {
            var shape = new Vector2[panel.Shape.Length];
            var low = new Vector2(float.MaxValue, float.MaxValue);
            var high = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < shape.Length; i++)
            {
                shape[i] = new Vector2((panel.Shape[i].x - 0.5f) * Wide, (panel.Shape[i].y - 0.5f) * High);
                low = Vector2.Min(low, shape[i]);
                high = Vector2.Max(high, shape[i]);
            }

            Rect box = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            CanvasGroup group = InkUi.Child<CanvasGroup>(panel.Name, page);
            var cut = new Cut { Config = panel, Group = group, Place = InkUi.Place(group, 0f, 0f, Wide, High), Layers = new StoryCut[panel.Layers.Length] };
            StoryCut back = Add(group.transform, "Paper", shape, box, null, false);
            back.color = _config.Paper;
            back.Set(Vector3.forward, 1f, 1f);
            int[] cast = StoryCast.For(panel, _left, _players);
            int there = 0;
            for (int i = 0; i < cast.Length; i++)
            {
                there |= cast[i] >= 0 ? 1 << i : 0;
            }

            for (int i = 0; i < panel.Layers.Length; i++)
            {
                cut.Layers[i] = Add(group.transform, "Layer", shape, box, panel.Layers[i].Picture, panel.Layers[i].Adds);
                cut.Layers[i].color = Dyed(panel.Layers[i], cast);
                cut.Layers[i].enabled = panel.Layers[i].Picture != null && panel.Layers[i].IsFor(there);
            }

            cut.Ink = InkUi.Child<StoryInk>("Ink", group.transform);
            InkUi.Stretch(cut.Ink);
            cut.Ink.Init(shape, box, panel.Ink * High, _config.Paper, index * 1.9f, _config.Material);
            cut.Flash = Add(group.transform, "Flash", shape, box, null, false);
            cut.Flash.enabled = false;
            group.gameObject.SetActive(false);
            return cut;
        }

        /// <summary>Those in the pictures wear what those in front of them chose.</summary>
        static Color Dyed(StoryPageConfig.Layer layer, int[] cast)
        {
            if (layer.Dye <= 0)
            {
                return Color.white;
            }

            int seat = cast[layer.Dye - 1];
            Color worn = CloakColours.For(seat >= 0 ? seat : layer.Dye - 1);
            return layer.Adds ? worn : Color.Lerp(Color.white, worn, Cloth);
        }

        StoryCut Add(Transform parent, string name, Vector2[] shape, Rect box, Texture2D picture, bool adds)
        {
            StoryCut cut = InkUi.Child<StoryCut>(name, parent);
            InkUi.Stretch(cut);
            cut.Init(shape, box, picture, adds, _config.Material);
            return cut;
        }

        /// <param name="alpha">How much of the page is there: it comes over the one before and goes into the stage.</param>
        public void Tick(float deltaTime, float alpha, bool running)
        {
            _time += deltaTime;
            _group.alpha = alpha;
            Clock.Speed = SettingsService.Current.PageSpeed;
            if (running)
            {
                Clock.Tick(deltaTime);
            }

            for (int p = 0; p < _pages.Count; p++)
            {
                bool open = p == Clock.Page;
                if (_pageGroups[p].gameObject.activeSelf != open)
                {
                    _pageGroups[p].gameObject.SetActive(open);
                }

                if (!open)
                {
                    continue;
                }

                float turn = InkUi.InOut(Clock.Turn);
                _pageGroups[p].alpha = 1f - turn;
                ((RectTransform)_pageGroups[p].transform).anchoredPosition = new Vector2(-260f * turn * turn, PageLift);
                for (int i = 0; i < Clock.Shown; i++)
                {
                    Move(_pages[p][i], Clock.Since(i));
                }
            }
        }

        void Move(Cut cut, float time)
        {
            StoryPageConfig.Panel panel = cut.Config;
            if (!cut.Came)
            {
                cut.Came = true;
                cut.Group.gameObject.SetActive(true);
                if (panel.Sound != null)
                {
                    _sounds.Add(SoundPlayer.Play(panel.Sound, volume: 0.6f, pitchJitter: 0f, cooldown: 0f));
                }
            }

            float wipe = 1f;
            float seen = 1f;
            Vector2 shift = Vector2.zero;
            float slide = InkUi.Out(InkUi.Part(time, 0f, 0.42f));
            switch (panel.Enter)
            {
                case StoryPageConfig.Enter.Left:
                    shift = new Vector2(-620f * (1f - slide), 0f);
                    seen = InkUi.Part(time, 0f, 0.2f);
                    break;
                case StoryPageConfig.Enter.Right:
                    shift = new Vector2(620f * (1f - slide), 0f);
                    seen = InkUi.Part(time, 0f, 0.2f);
                    break;
                case StoryPageConfig.Enter.Up:
                    shift = new Vector2(0f, -430f * (1f - slide));
                    seen = InkUi.Part(time, 0f, 0.2f);
                    break;
                case StoryPageConfig.Enter.Down:
                    shift = new Vector2(0f, 430f * (1f - slide));
                    seen = InkUi.Part(time, 0f, 0.2f);
                    break;
                case StoryPageConfig.Enter.Fade:
                    seen = InkUi.InOut(InkUi.Part(time, 0f, 0.7f));
                    break;
                case StoryPageConfig.Enter.Ink:
                    wipe = InkUi.InOut(InkUi.Part(time, 0f, 0.85f)) * 0.999f;
                    wipe = time >= 0.85f ? 1f : wipe;
                    break;
            }

            if (panel.Shake > 0f && time < 0.5f)
            {
                float left = 1f - time / 0.5f;
                float force = panel.Shake * 26f * left * left;
                shift += new Vector2(Mathf.Sin(time * 71f), Mathf.Sin(time * 87f + 1.1f)) * force;
            }

            cut.Place.anchoredPosition = shift;
            cut.Group.alpha = seen;
            float seconds = panel.Seconds * Clock.Longer;
            float eased = InkUi.Out(InkUi.Part(time, 0f, seconds));
            float after = Mathf.Max(0f, time - seconds);
            // Never quite still: back toward where it came from and forth again, very slowly.
            float drift = 0.1f * (0.5f - 0.5f * Mathf.Cos(after * 0.45f));
            for (int i = 0; i < cut.Layers.Length; i++)
            {
                StoryPageConfig.Layer layer = panel.Layers[i];
                float alpha = Mathf.Lerp(layer.Alpha.x, layer.Alpha.y, eased);
                if (layer.Adds)
                {
                    alpha *= 0.93f + 0.07f * Mathf.Sin(_time * 1.9f + i * 1.3f);
                }

                float come = layer.Come(time / seconds);
                if (!layer.Drawn)
                {
                    alpha *= InkUi.InOut(come);
                }

                cut.Layers[i].Set(Vector3.Lerp(layer.From, layer.To, eased - drift), come > 0f ? alpha : 0f, layer.Drawn && come < 1f ? Mathf.Min(wipe, come * 0.999f) : wipe);
            }

            cut.Ink.Set(1f, wipe);
            bool flash = panel.Enter == StoryPageConfig.Enter.Cut && time < 0.11f;
            if (cut.Flash.enabled != flash)
            {
                cut.Flash.enabled = flash;
            }

            if (flash)
            {
                cut.Flash.Set(Vector3.forward, 1f - time / 0.11f, 1f);
            }
        }

        void OnDestroy()
        {
            foreach (SoundHandle sound in _sounds)
            {
                sound.Stop();
            }
        }
    }
}
