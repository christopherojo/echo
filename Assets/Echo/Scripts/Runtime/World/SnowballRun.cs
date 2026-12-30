using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// The snowballs on the gale road, engine-free: when one breaks loose on the slope to the left, where it crosses the road
    /// near the wagon, and that it goes over the edge on the right.
    /// </summary>
    public sealed class SnowballRun
    {
        /// <summary>The road is this wide to either side; the slope rises beside it, and beyond the edge there is nothing (m).</summary>
        const float RoadLeft = -4.2f, RoadRight = 4.8f, Top = -9f, GoneAt = 13f;

        public sealed class Ball
        {
            public float Along { get; internal set; }

            /// <summary>From the middle of the road: negative on the left.</summary>
            public float Aside { get; internal set; }

            /// <summary>Until it rolls (s).</summary>
            public float Wait { get; internal set; }
            public bool Rolls => Wait <= 0f;
            public bool IsGone { get; internal set; }

            /// <summary>Cut, or broken on something.</summary>
            public void Break() => IsGone = true;

            /// <summary>Above the road (m).</summary>
            public float Height
            {
                get
                {
                    if (Aside < RoadLeft)
                    {
                        return (RoadLeft - Aside) * 1.05f;
                    }

                    float over = Aside - RoadRight;
                    return over > 0f ? -0.7f * over * over : 0.35f * Mathf.Abs(Mathf.Sin((Aside - RoadLeft) * 1.1f)) * Mathf.InverseLerp(RoadRight, RoadLeft, Aside);
                }
            }
        }

        readonly GaleConfig _config;
        readonly GaleRoad _road;
        readonly System.Random _random;
        readonly List<Ball> _balls = new List<Ball>();
        float _next;

        public SnowballRun(GaleConfig config, GaleRoad road, int seed)
        {
            _config = config;
            _road = road;
            _random = new System.Random(seed);
            _next = 0.5f;
        }

        public IReadOnlyList<Ball> Balls => _balls;

        public Vector3 At(Ball ball)
        {
            Vector3 at = _road.At(ball.Along, out Vector3 way);
            return at + Vector3.Cross(Vector3.up, way) * ball.Aside + Vector3.up * (ball.Height + _config.SnowballRadius);
        }

        /// <summary>How many break loose together: with three and four some have nothing else to do than to keep them off the wagon.</summary>
        public int Together(int players)
        {
            int balls = _road.Share >= _config.SnowballPairsFrom || players > 2 ? 2 : 1;
            return players > 3 && _road.Share >= _config.SnowballThreesFrom ? 3 : balls;
        }

        /// <param name="wanted">New ones may break loose; those on their way go on in any case.</param>
        public void Tick(float dt, bool wanted, int players = 2)
        {
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                Ball ball = _balls[i];
                if (!ball.Rolls)
                {
                    ball.Wait -= dt;
                }
                else
                {
                    ball.Aside += _config.SnowballSpeed * dt;
                    ball.Along = Mathf.Max(0f, ball.Along - 1.1f * dt);
                }

                ball.IsGone |= ball.Aside > GoneAt;
                if (ball.IsGone)
                {
                    _balls.RemoveAt(i);
                }
            }

            if (!wanted || _road.HasArrived || _road.Share < _config.SnowballsFrom || (_next -= dt) > 0f)
            {
                return;
            }

            _next = _config.SnowballEvery * Between(0.8f, 1.2f);
            // Anywhere from the end of the lee to a little ahead of the wagon, so staying behind it is no answer.
            float at = _road.Wagon + Between(-_config.HalfLength - _config.LeeLength, 4.5f);
            Loosen(at, 0f);
            int more = Together(players) - 1;
            float side = more > 0 && _random.Next(2) == 0 ? -1f : 1f;
            for (int i = 1; i <= more; i++)
            {
                // One to each side of the first, one after the other.
                Loosen(at + (i % 2 == 1 ? side : -side) * Between(3f, 4.5f), Between(0.35f, 0.8f) * i);
            }
        }

        void Loosen(float along, float later)
        {
            _balls.Add(new Ball { Along = Mathf.Clamp(along, 1f, _road.Length - 1f), Aside = Top, Wait = _config.SnowballWarn + later });
        }

        float Between(float a, float b) => a + (b - a) * (float)_random.NextDouble();
    }
}
