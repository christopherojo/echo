using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// How a chain hangs, falls and drags, engine-free: a row of places, each as far from the next as the chain is long there. Its weight pulls
    /// it down, it lies on the floor and is slow to slide there, and it comes after the two ends that hold it. It moves in short steps, and only
    /// so many in one frame, so that a long frame can't tear it apart.
    /// </summary>
    public sealed class KeeperRope
    {
        public const int Points = 20;

        /// <summary>No step is longer (s), and there are never more of them in a frame: after a long one it is simply a little behind.</summary>
        const float Step = 1f / 90f;
        const int MostSteps = 5;

        /// <summary>So often in each step the places are drawn back to where the chain allows them.</summary>
        const int Passes = 10;

        /// <summary>Iron falls heavily (m/s²), loses a little of its swing (1/s), and much of it on the floor.</summary>
        const float Weight = 24f, Loses = 1.1f, Rubs = 9f;

        /// <summary>Nothing of it is faster (m/s). An end that is suddenly so far away (m) has been put there: it is laid anew.</summary>
        const float Fastest = 30f, Jump = 4f;

        /// <summary>Pushed together it gives way, link into link: this share of it is made good at once.</summary>
        const float Bunches = 0.3f;

        readonly Vector3[] _at = new Vector3[Points], _before = new Vector3[Points], _speed = new Vector3[Points];
        bool _isLaid;

        /// <summary>It is stretched from end to end and doesn't hang.</summary>
        public bool IsTight { get; private set; }

        /// <summary>Where it is: 0 the end in the hand, the last one what hangs on it.</summary>
        public Vector3 Place(int index) => _at[index];

        /// <summary>From end to end along all of it (m).</summary>
        public float Length => LengthOf(_at, Points);

        /// <summary>It isn't there any more: the next time it is laid anew.</summary>
        public void Forget() => _isLaid = false;

        /// <summary>One frame.</summary>
        /// <param name="length">How long it is (m); no longer than the way between its ends it is tight.</param>
        /// <param name="floor">Nothing of it gets lower.</param>
        public void Move(Vector3 a, Vector3 b, float length, float floor, float deltaTime)
        {
            float far = (b - a).magnitude;
            IsTight = length <= far * 1.002f;
            if (IsTight)
            {
                for (int i = 0; i < Points; i++)
                {
                    _at[i] = Vector3.Lerp(a, b, i / (Points - 1f));
                    _speed[i] = Vector3.zero;
                }

                _isLaid = true;
                return;
            }

            if (!_isLaid || (_at[0] - a).sqrMagnitude > Jump * Jump || (_at[Points - 1] - b).sqrMagnitude > Jump * Jump)
            {
                Lay(a, b, length, far, floor);
            }

            Vector3 fromA = _at[0], fromB = _at[Points - 1];
            int steps = Mathf.Clamp(Mathf.CeilToInt(deltaTime / Step), 0, MostSteps);
            float takes = steps > 0 ? Mathf.Min(Step, deltaTime / steps) : 0f;
            for (int i = 1; i <= steps && takes > 1e-5f; i++)
            {
                float share = i / (float)steps;
                Go(Vector3.Lerp(fromA, a, share), Vector3.Lerp(fromB, b, share), length / (Points - 1), floor, takes);
            }

            _at[0] = a;
            _at[Points - 1] = b;
        }

        void Go(Vector3 a, Vector3 b, float each, float floor, float takes)
        {
            float keeps = Mathf.Exp(-Loses * takes), slides = Mathf.Exp(-Rubs * takes);
            for (int i = 1; i < Points - 1; i++)
            {
                _before[i] = _at[i];
                Vector3 speed = _speed[i] * keeps;
                if (_at[i].y <= floor + 0.01f)
                {
                    speed.x *= slides;
                    speed.z *= slides;
                }

                speed.y -= Weight * takes;
                _at[i] += speed * takes;
            }

            _at[0] = a;
            _at[Points - 1] = b;
            for (int pass = 0; pass < Passes; pass++)
            {
                // Once from this end and once from the other, or it would hang askew.
                for (int k = 0; k < Points - 1; k++)
                {
                    Join(pass % 2 == 0 ? k : Points - 2 - k, each);
                }
            }

            for (int i = 1; i < Points - 1; i++)
            {
                // No place is further from an end than the chain between them is long.
                Vector3 at = a + Vector3.ClampMagnitude(_at[i] - a, each * i);
                at = b + Vector3.ClampMagnitude(at - b, each * (Points - 1 - i));
                at.y = Mathf.Max(floor, at.y);
                _at[i] = at;
                _speed[i] = Vector3.ClampMagnitude((at - _before[i]) / takes, Fastest);
            }
        }

        /// <summary>Two neighbours, as far apart as they belong. The ends are held.</summary>
        void Join(int i, float each)
        {
            Vector3 way = _at[i + 1] - _at[i];
            float far = way.magnitude;
            if (far < 1e-5f)
            {
                return;
            }

            float off = (far - each) * (far > each ? 1f : Bunches);
            bool first = i == 0, last = i == Points - 2;
            Vector3 by = way * (off / far * (first || last ? 1f : 0.5f));
            if (!first)
            {
                _at[i] += by;
            }

            if (!last)
            {
                _at[i + 1] -= by;
            }
        }

        /// <summary>As it would hang there, and not all of it in one line: what lies on the floor lies in a bow.</summary>
        void Lay(Vector3 a, Vector3 b, float length, float far, float floor)
        {
            float sag = Mathf.Sqrt(0.375f * Mathf.Max(0.2f, far) * (length - far));
            Vector3 way = b - a, aside = new Vector3(way.z, 0f, -way.x).normalized;
            float deep = Mathf.Max(0f, sag - Mathf.Max(0f, (a.y + b.y) * 0.5f - floor));
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f), hangs = 4f * t * (1f - t);
                Vector3 at = a + way * t + aside * (deep * 0.6f * Mathf.Sin(t * Mathf.PI * 2f) * hangs);
                at.y = Mathf.Max(floor, at.y - sag * hangs);
                _at[i] = at;
                _speed[i] = Vector3.zero;
            }

            _isLaid = true;
        }

        static float LengthOf(Vector3[] way, int points)
        {
            float sum = 0f;
            for (int i = 1; i < points; i++)
            {
                sum += (way[i] - way[i - 1]).magnitude;
            }

            return sum;
        }

        /// <summary>Where its links meet, the first at the end that is thrown, so that no link wanders along it when it grows longer.</summary>
        /// <param name="every">So long is a link (m); longer if there would be more than fit.</param>
        /// <returns>How many places there are.</returns>
        public int Links(float every, Vector3[] into) => Spread(_at, Points, every, into, fromEnd: true);

        /// <summary>The same for any way.</summary>
        public static int Spread(Vector3[] way, int points, float every, Vector3[] into, bool fromEnd = false)
        {
            every = Mathf.Max(every, LengthOf(way, points) / (into.Length - 2));
            int count = 0;
            float left = 0f;
            Vector3 before = way[fromEnd ? points - 1 : 0];
            into[count++] = before;
            for (int i = 1; i < points; i++)
            {
                Vector3 next = way[fromEnd ? points - 1 - i : i], along = next - before;
                float far = along.magnitude, gone = every - left;
                for (; gone <= far && count < into.Length - 1; gone += every)
                {
                    into[count++] = before + along * (gone / Mathf.Max(1e-6f, far));
                }

                left = far - (gone - every);
                before = next;
            }

            // What is left of the last link.
            if (left > every * 0.35f)
            {
                into[count++] = before;
            }

            return count;
        }
    }
}
