using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The avalanche that sweeps top-to-bottom down the mountain (north to south): walls of snow rolling off the Ram's perch
    /// across the whole court. Only the south (downhill) side of a standing cover boulder is sheltered, and a boulder that
    /// sheltered somebody shatters once the snow has swept past it.
    /// </summary>
    public sealed class SnowSlides
    {
        sealed class Slide
        {
            public float Front;
            public readonly HashSet<int> Struck = new HashSet<int>();
            public readonly HashSet<int> Used = new HashSet<int>();
        }

        const float Before = 6f, Beyond = 16f;

        readonly RamConfig _config;
        readonly RamCourt _court;
        readonly List<Slide> _slides = new List<Slide>();
        readonly List<int> _struck = new List<int>();
        readonly List<int> _broken = new List<int>();

        public SnowSlides(RamConfig config, RamCourt court)
        {
            _config = config;
            _court = court;
        }

        public int Count => _slides.Count;

        /// <summary>How far south a slide's leading edge has reached (z, decreasing from north to south).</summary>
        public float Front(int slide) => _slides[slide].Front;
        public float Start => _court.Middle.y + _court.Radius + Before;
        public float End => _court.Middle.y - _court.Radius - Beyond;

        /// <summary>Walls/boulders that shattered in the last tick.</summary>
        public IReadOnlyList<int> Broken => _broken;

        /// <summary>One of them still has people to reach.</summary>
        public bool Crossing
        {
            get
            {
                foreach (Slide slide in _slides)
                {
                    if (slide.Front + _config.SlideDepth > _court.Middle.y - _court.Radius)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void Send() => _slides.Add(new Slide { Front = Start });

        public void Clear()
        {
            _slides.Clear();
            _broken.Clear();
        }

        /// <summary>Moves them downhill (south); returns the ids of the players caught now, each once by each slide.</summary>
        public IReadOnlyList<int> Tick(float deltaTime, IReadOnlyList<BossTarget> players)
        {
            _struck.Clear();
            _broken.Clear();
            for (int i = _slides.Count - 1; i >= 0; i--)
            {
                Slide slide = _slides[i];
                float before = slide.Front;
                slide.Front -= _config.SlideSpeed * deltaTime;
                foreach (BossTarget player in players)
                {
                    float z = player.Position.z;
                    if (!player.Alive || z < slide.Front || z > before + _config.SlideDepth || slide.Struck.Contains(player.Id))
                    {
                        continue;
                    }

                    int wall = _court.Shelter(new Vector2(player.Position.x, z), _config.LeeDepth, _config.LeeMargin, fromNorth: true);
                    if (wall >= 0)
                    {
                        slide.Used.Add(wall);
                    }
                    else
                    {
                        slide.Struck.Add(player.Id);
                        _struck.Add(player.Id);
                    }
                }

                foreach (int wall in slide.Used)
                {
                    // Holds until the snow has swept past whoever sheltered behind its south side.
                    if (slide.Front + _config.SlideDepth < _court.Centre(wall).y - _config.LeeDepth && _court.Break(wall))
                    {
                        _broken.Add(wall);
                    }
                }

                if (slide.Front <= End)
                {
                    _slides.RemoveAt(i);
                }
            }

            return _struck;
        }
    }
}
