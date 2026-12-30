using System;
using System.Collections.Generic;

namespace Echo.UI
{
    /// <summary>
    /// When the pictures beside the credits come: in the story's order, left and right in turn, never two on one side. Each comes with a
    /// soft light, and between two of those lie at least <see cref="FlareGap"/> seconds, however fast the page is made to go: what it
    /// has gone past by then is left out.
    /// </summary>
    public sealed class CreditsReel
    {
        /// <summary>Seconds from one light to the next, at least.</summary>
        public const float FlareGap = 2f;

        /// <summary>No picture stays longer than this (s).</summary>
        public const float LongestStay = 5.4f;

        /// <summary>From one picture to the next where they are spread anew (s), as in the music.</summary>
        const float Apart = 3.2f;

        /// <summary>Between a picture that goes and the next one on its side (s).</summary>
        const float Breath = 0.08f;

        readonly List<ReelPicture> _pictures = new List<ReelPicture>();
        readonly float[] _left = new float[2];
        readonly float _until;
        float _sinceFlare = FlareGap;
        int _shown;

        /// <param name="ending">The story page that ended the journey: pictures of another ending are left out.</param>
        /// <param name="until">When the thanks stand there: from then on none comes.</param>
        /// <param name="from">If they only begin later: from here on (s) come as many as there is time for, evenly from the whole story. 0: each at its own time.</param>
        public CreditsReel(IEnumerable<ReelPicture> pictures, string ending, float until, float from = 0f)
        {
            foreach (ReelPicture picture in pictures)
            {
                if (string.IsNullOrEmpty(picture.Ending) || picture.Ending == ending)
                {
                    _pictures.Add(picture);
                }
            }

            _until = until;
            if (from > 0f)
            {
                Spread(from);
            }
        }

        /// <summary>The ending's own pictures keep their time; before them the way there is told in fewer.</summary>
        void Spread(float from)
        {
            int own = _pictures.FindIndex(picture => !string.IsNullOrEmpty(picture.Ending));
            int common = own >= 0 ? own : _pictures.Count;
            float to = (own >= 0 ? _pictures[own].At : _until - LongestStay) - Apart;
            int room = Math.Min(common, 1 + (int)Math.Floor(Math.Max(0f, to - from) / Apart));
            var some = new List<ReelPicture>();
            for (int i = 0; i < room; i++)
            {
                float share = room > 1 ? (float)i / (room - 1) : 0f;
                ReelPicture picture = _pictures[(int)Math.Round(share * (common - 1))];
                picture.At = from + share * (to - from);
                some.Add(picture);
            }

            some.AddRange(_pictures.GetRange(common, _pictures.Count - common));
            _pictures.Clear();
            _pictures.AddRange(some);
        }

        public IReadOnlyList<ReelPicture> Pictures => _pictures;

        /// <summary>The first that hasn't come yet.</summary>
        public int Next { get; private set; }

        /// <summary>The side of the picture that came last: -1 left, 1 right.</summary>
        public int Side => _shown % 2 == 1 ? -1 : 1;

        /// <summary>None is up any more, and another light may come.</summary>
        public bool IsQuiet => _left[0] <= 0f && _left[1] <= 0f && _sinceFlare >= FlareGap;

        /// <summary>How long a picture stays (s): until the next but one, which needs its place.</summary>
        public float Stay(int index)
        {
            float room = index + 2 < _pictures.Count ? _pictures[index + 2].At - _pictures[index].At - Breath : LongestStay;
            return Math.Min(LongestStay, room);
        }

        /// <param name="deltaTime">Real time.</param>
        /// <param name="clock">Where the page is (s): runs faster while somebody presses.</param>
        /// <param name="isThere">Whether a picture is in memory; they come into it in their order.</param>
        /// <returns>The picture that comes now, or -1.</returns>
        public int Tick(float deltaTime, float clock, Func<int, bool> isThere)
        {
            _sinceFlare += deltaTime;
            _left[0] -= deltaTime;
            _left[1] -= deltaTime;
            if (clock >= _until || _sinceFlare < FlareGap || _left[_shown % 2] > 0f)
            {
                return -1;
            }

            int due = -1;
            for (int i = Next; i < _pictures.Count && _pictures[i].At <= clock && isThere(i); i++)
            {
                due = i;
            }

            if (due < 0)
            {
                return -1;
            }

            _left[_shown % 2] = Stay(due);
            _shown++;
            _sinceFlare = 0f;
            Next = due + 1;
            return due;
        }

        /// <summary>How far up the page has come, 0 to 1, for a share of its time: it gathers way and comes to rest softly.</summary>
        public static float Way(float t)
        {
            const float ramp = 0.02f, full = 1f / (1f - ramp);
            t = Math.Min(1f, Math.Max(0f, t));
            if (t < ramp)
            {
                return full * t * t / (2f * ramp);
            }

            float left = 1f - t;
            return left < ramp ? 1f - full * left * left / (2f * ramp) : full * (t - ramp * 0.5f);
        }
    }
}
