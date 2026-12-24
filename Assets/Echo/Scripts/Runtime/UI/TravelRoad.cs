using System.Collections.Generic;
using Echo.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    /// <summary>
    /// The painted road between two stages: the party runs a short way on it and then stands and breathes, and the
    /// view goes in to them to make room for the page that comes above.
    /// </summary>
    public sealed class TravelRoad : MonoBehaviour
    {
        const float Zoom = 1.24f;
        const float RestHeight = 0.185f;

        sealed class Runner
        {
            public Image Light;
            public Image Shadow;
            public RawImage Now;
            public RawImage Next;
            public float Phase;
        }

        readonly List<Runner> _runners = new List<Runner>();
        StageTravelConfig _config;
        CanvasGroup _group;
        RectTransform _road;
        float _time;
        float _near;

        public float Alpha { get => _group.alpha; set => _group.alpha = value; }

        public static TravelRoad Create(Transform parent, StageTravelConfig config, IReadOnlyList<Color> party)
        {
            TravelRoad road = InkUi.Child<TravelRoad>("Picture", parent);
            InkUi.Stretch(road);
            road._config = config;
            road._group = road.gameObject.AddComponent<CanvasGroup>();
            road._group.alpha = 0f;
            if (config.Picture == null)
            {
                return road;
            }

            RawImage picture = InkUi.Child<RawImage>("Road", road.transform);
            picture.texture = config.Picture;
            picture.raycastTarget = false;
            road._road = picture.rectTransform;
            for (int i = 0; config.Runner.Length > 0 && config.Path.Length > 1 && i < party.Count; i++)
            {
                // In the guard's own colours with a touch of the player's, which also lies round the shadow at their feet.
                Color tint = Color.Lerp(Color.white, party[i], 0.12f);
                road._runners.Add(new Runner
                {
                    Light = Ground(picture.transform, party[i], 0.75f),
                    Shadow = Ground(picture.transform, InkUi.Night, 0.85f),
                    Now = Add(picture.transform, tint),
                    Next = Add(picture.transform, tint),
                    Phase = i * 1.7f,
                });
            }

            road.Tick(0f, false);
            return road;
        }

        static Image Ground(Transform road, Color color, float strength)
        {
            color.a = strength;
            return InkUi.Picture("Ground", road, EchoGlyphs.Load().Glow, color, 0f, 0f, 0f, 0f);
        }

        static RawImage Add(Transform road, Color tint)
        {
            RawImage runner = InkUi.Child<RawImage>("Runner", road);
            runner.raycastTarget = false;
            runner.color = tint;
            return runner;
        }

        /// <param name="near">The view goes in to where they stand.</param>
        public void Tick(float deltaTime, bool near)
        {
            _time += deltaTime;
            _near = Mathf.MoveTowards(_near, near ? 1f : 0f, deltaTime / 1.3f);
            if (_road == null)
            {
                return;
            }

            // Fills the screen whatever its shape, and never shows an edge of the picture.
            Vector2 screen = ((RectTransform)transform).rect.size;
            float aspect = (float)_config.Picture.width / _config.Picture.height;
            Vector2 size = screen.x > screen.y * aspect ? new Vector2(screen.x, screen.x / aspect) : new Vector2(screen.y * aspect, screen.y);
            float eased = InkUi.InOut(_near);
            size *= Mathf.Lerp(1f, Zoom, eased);
            Vector2 at = Vector2.zero;
            if (_config.Path.Length > 1)
            {
                Vector3 rest = _config.RunAt(float.MaxValue, 0, 1);
                Vector2 free = (size - screen) * 0.5f;
                at = new Vector2((0.5f - rest.x) * size.x, (0.5f - rest.y) * size.y + (RestHeight - 0.5f) * screen.y) * eased;
                at = new Vector2(Mathf.Clamp(at.x, -free.x, free.x), Mathf.Clamp(at.y, -free.y, free.y));
            }

            _road.sizeDelta = size;
            _road.anchoredPosition = at;
            for (int i = 0; i < _runners.Count; i++)
            {
                Move(_runners[i], i);
            }
        }

        void Move(Runner runner, int place)
        {
            Vector3 at = _config.RunAt(_time, place, _runners.Count);
            Lay(runner.Light, at, 1.7f);
            Lay(runner.Shadow, at, 1f);
            bool stands = _config.Standing.Length > 0;
            // The last steps melt into the stand.
            float stand = stands ? InkUi.Part(_time, _config.CardTime * 0.86f, 0.22f) : 0f;
            Texture2D run = _config.Runner[(int)((_time + runner.Phase) * _config.RunnerFrameRate) % _config.Runner.Length];
            if (!stands && _time >= _config.CardTime)
            {
                run = _config.Runner[0];
            }

            Put(runner.Now, run, at, 1f - stand);
            if (stands)
            {
                Put(runner.Next, _config.Standing[(int)((_time + runner.Phase) * _config.StandingFrameRate) % _config.Standing.Length], at, stand);
            }
            else
            {
                runner.Next.enabled = false;
            }
        }

        /// <summary>Flat on the road under the feet, which are a tenth of the frame above its lower edge.</summary>
        void Lay(Image image, Vector3 at, float wide)
        {
            float tall = _road.sizeDelta.y * at.z;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(at.x, at.y);
            rect.anchoredPosition = new Vector2(0f, tall * 0.1f);
            rect.sizeDelta = new Vector2(tall * wide, tall * wide * 0.36f);
        }

        void Put(RawImage image, Texture2D frame, Vector3 at, float alpha)
        {
            image.enabled = alpha > 0f;
            if (!image.enabled)
            {
                return;
            }

            image.texture = frame;
            InkUi.Fade(image, alpha);
            RectTransform rect = image.rectTransform;
            float height = _road.sizeDelta.y * at.z;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchorMin = rect.anchorMax = new Vector2(at.x, at.y);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(height * frame.width / frame.height, height);
        }
    }
}
